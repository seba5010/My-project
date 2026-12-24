using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Preservation;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;

namespace VillaDelChef.Workers
{
    /// <summary>
    /// Planificador de producción autónoma del ayudante (IA de cocina).
    /// Traduce un pedido en espera bloqueado en UN paso físico concreto usando solo lo que ya
    /// existe en el almacenamiento del restaurante: inventario, refrigerador/congelador,
    /// conversiones de variantes (lavar/congelar/descongelar), elaboraciones de electrodomésticos
    /// y recetas de cocina intermedia. Cada paso se ejecuta por el canal físico compartido
    /// (KitchenActor) sin teletransportes, respetando reservas, consumos transaccionales y
    /// bloqueos de ruta. Un plan por ciclo: las cadenas largas se resuelven paso a paso.
    /// </summary>
    public static class WorkerProductionPlanner
    {
        private const int MaxDepth = 3;

        private static IngredientSO[] cachedIngredients;
        private static Dictionary<string, IngredientSO> cachedIngredientsById;
        private static List<CraftingRecipeSO> cachedCrafts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedIngredients = null;
            cachedIngredientsById = null;
            cachedCrafts = null;
        }

        /// <summary>
        /// Intenta iniciar un único paso físico que acerque los pedidos en espera a poder cocinarse.
        /// Devuelve true cuando el actor recibió una tarea (cocina, electrodoméstico o retiro del frío).
        /// </summary>
        public static bool TryAdvanceWaitingOrders(KitchenActor actor, List<RecipeSO> waitingRecipes)
        {
            if (actor == null || waitingRecipes == null || waitingRecipes.Count == 0) return false;
            var inventory = InventoryManager.Instance;
            if (inventory == null) return false;

            foreach (var recipe in waitingRecipes)
            {
                if (recipe == null || !ProductionRecipeValidation.Valid(recipe)) continue;
                if (IsOrderCovered(recipe, waitingRecipes)) continue;

                // Ruta A: elaborar el plato del pedido en un electrodoméstico (bebidas, panes, café...).
                if (TryCraftDish(actor, recipe, 0, new HashSet<string>())) return true;

                // Ruta B: conseguir físicamente los ingredientes que faltan.
                if (recipe.requiredIngredients == null) continue;
                foreach (var requirement in recipe.requiredIngredients)
                {
                    if (requirement == null || requirement.ingredient == null || requirement.amount <= 0) continue;
                    if (inventory.GetItemCount(requirement.ingredient.ingredientID) >= requirement.amount) continue;
                    if (TryObtainIngredient(actor, requirement.ingredient.ingredientID, 0, new HashSet<string>())) return true;
                }
            }
            return false;
        }

        // --- Resolución de un ingrediente faltante ---------------------------------------------

        private static bool TryObtainIngredient(KitchenActor actor, string ingredientId, int depth, HashSet<string> visited)
        {
            if (string.IsNullOrEmpty(ingredientId) || depth > MaxDepth) return false;
            if (visited == null) visited = new HashSet<string>();
            if (!visited.Add(ingredientId)) return false;
            if (IsOutputAlreadyInProduction(ingredientId)) return false;

            // 1. Ya existe en el almacenamiento en frío: caminar a la unidad y retirarlo.
            if (TryDispatchColdStorageFetch(actor, ingredientId)) return true;

            // 2. Convertir una variante que ya está en inventario (lavar, congelar, descongelar).
            if (TryDispatchVariantConversion(actor, ingredientId)) return true;

            // 3. Elaborar en electrodoméstico (picar, moler, amasar, prensar, mezclar, batir...).
            foreach (var craft in GetCraftRecipes())
            {
                if (craft == null || craft.outputKind != CraftOutputKind.Ingredient || craft.resultIngredient == null) continue;
                if (craft.resultIngredient.ingredientID != ingredientId) continue;
                if (TryDispatchCraft(actor, craft, depth, visited)) return true;
            }

            // 4. Cocinar una preparación intermedia (asar, cocer, freír, hervir...).
            return TryDispatchPrepCook(actor, ingredientId, depth, visited);
        }

        // --- Retiro físico del almacenamiento en frío ------------------------------------------

        private static bool TryDispatchColdStorageFetch(KitchenActor actor, string ingredientId)
        {
            var preservation = PreservationManager.Instance;
            if (preservation == null) return false;
            var ingredient = GetIngredientById(ingredientId);
            if (ingredient == null || ingredient.ingredientID != ingredientId) return false;

            bool hasUnfrozen = false, hasFrozen = false;
            var entries = preservation.GetColdStorageItems();
            if (entries != null)
            {
                foreach (var entry in entries)
                {
                    if (entry == null || entry.itemID != ingredientId || entry.amount <= 0) continue;
                    if (entry.isFrozen) hasFrozen = true;
                    else hasUnfrozen = true;
                }
            }

            if (hasUnfrozen && TryDispatchColdRetrieve(actor, ingredient, false)) return true;
            if (hasFrozen && TryDispatchColdRetrieve(actor, ingredient, true)) return true;
            return false;
        }

        private static bool TryDispatchColdRetrieve(KitchenActor actor, IngredientSO ingredient, bool frozen)
        {
            var operation = new ApplianceOperation
            {
                id = "auto:retrieve:" + ingredient.ingredientID + ":" + frozen,
                name = "Retirar " + ingredient.ingredientName,
                kind = ApplianceOperationKind.RetrieveIngredient,
                action = ProductionAction.Retrieve,
                input = ingredient,
                output = ingredient,
                frozen = frozen,
                seconds = 0f
            };

            if (TryDispatchApplianceOperation(actor, operation,
                a => a.Object != null && a.Object.GetComponent<ColdStorageStation>() != null && a.IsFreezer == frozen)) return true;

            // El stock es compartido por el backend de preservación; si la unidad montada es del otro
            // tipo, el Check del electrodoméstico vuelve a validar la bandera antes de obrar.
            return TryDispatchApplianceOperation(actor, operation,
                a => a.Object != null && a.Object.GetComponent<ColdStorageStation>() != null);
        }

        // --- Conversiones de variantes (lavar / congelar / descongelar) -------------------------

        private static bool TryDispatchVariantConversion(KitchenActor actor, string ingredientId)
        {
            var inventory = InventoryManager.Instance;
            if (inventory == null) return false;
            var ingredients = GetAllIngredients();
            if (ingredients == null) return false;

            foreach (var ingredient in ingredients)
            {
                if (ingredient == null || string.IsNullOrEmpty(ingredient.ingredientID)) continue;
                if (inventory.GetItemCount(ingredient.ingredientID) <= 0) continue;

                var washed = ingredient.washedVariant;
                if (washed != null && washed != ingredient && washed.ingredientID == ingredientId)
                {
                    var wash = ConversionOperation("auto:wash:" + ingredient.ingredientID, ProductionAction.Wash,
                        ApplianceOperationKind.Wash, ingredient, washed, RecipePreparationTime.WashSeconds);
                    if (TryDispatchApplianceOperation(actor, wash,
                        a => a.Object != null && a.Object.GetComponent<WashStation>() != null)) return true;
                }

                var thawed = ingredient.thawedVariant != null ? ingredient.thawedVariant : ingredient.previousStage;
                if (ingredient.preservationState == PreservationState.Congelado && thawed != null && thawed.ingredientID == ingredientId)
                {
                    var defrost = ConversionOperation("auto:defrost:" + ingredient.ingredientID, ProductionAction.Defrost,
                        ApplianceOperationKind.Defrost, ingredient, thawed, RecipePreparationTime.DefrostSeconds);
                    if (TryDispatchApplianceOperation(actor, defrost, a => a.Object != null &&
                        (a.Object.GetComponent<MicrowaveStation>() != null || a.Object.GetComponent<ColdStorageStation>() != null && a.IsFreezer))) return true;
                }

                var frozen = ingredient.frozenVariant;
                if (ingredient.preservationState != PreservationState.Congelado && frozen != null && frozen != ingredient &&
                    frozen.ingredientID == ingredientId)
                {
                    var freeze = ConversionOperation("auto:freeze:" + ingredient.ingredientID, ProductionAction.Freeze,
                        ApplianceOperationKind.Freeze, ingredient, frozen, 8f);
                    if (TryDispatchApplianceOperation(actor, freeze,
                        a => a.Object != null && a.Object.GetComponent<ColdStorageStation>() != null && a.IsFreezer)) return true;
                }
            }
            return false;
        }

        private static ApplianceOperation ConversionOperation(string id, ProductionAction action, ApplianceOperationKind kind,
            IngredientSO input, IngredientSO output, float seconds)
        {
            return new ApplianceOperation
            {
                id = id,
                name = ProductionProfiles.Verb(action) + " " + input.ingredientName,
                kind = kind,
                action = action,
                input = input,
                output = output,
                seconds = seconds,
                level = Mathf.Max(input.unlockLevel, output.unlockLevel),
                requirements = new List<IngredientRequirement> { new IngredientRequirement { ingredient = input, amount = 1 } }
            };
        }

        // --- Elaboraciones de electrodomésticos (CraftingRecipeSO) ------------------------------

        private static bool TryDispatchCraft(KitchenActor actor, CraftingRecipeSO craft, int depth, HashSet<string> visited)
        {
            if (craft == null || !craft.availableInRecipeBook || !ProductionRecipeValidation.Valid(craft)) return false;
            var inventory = InventoryManager.Instance;
            if (inventory == null) return false;

            if (!inventory.HasIngredients(craft.requiredIngredients))
            {
                // Antes de poder elaborarlo, conseguir físicamente sus insumos faltantes.
                if (craft.requiredIngredients == null) return false;
                foreach (var requirement in craft.requiredIngredients)
                {
                    if (requirement == null || requirement.ingredient == null || requirement.amount <= 0) continue;
                    if (inventory.GetItemCount(requirement.ingredient.ingredientID) >= requirement.amount) continue;
                    if (TryObtainIngredient(actor, requirement.ingredient.ingredientID, depth + 1, visited)) return true;
                }
                return false;
            }

            var operation = ApplianceWorkstation.FromCraft(craft);
            return TryDispatchApplianceOperation(actor, operation, a => a.AcceptsCraft(craft));
        }

        private static bool TryCraftDish(KitchenActor actor, RecipeSO dish, int depth, HashSet<string> visited)
        {
            if (dish == null || depth > MaxDepth) return false;
            foreach (var craft in GetCraftRecipes())
            {
                if (craft == null || craft.outputKind != CraftOutputKind.PreparedDish || craft.resultDish == null) continue;
                if (craft.resultDish.recipeID != dish.recipeID) continue;
                if (TryDispatchCraft(actor, craft, depth, visited)) return true;
            }
            return false;
        }

        // --- Cocina intermedia en estaciones (RecipeSO con outputIngredient) --------------------

        private static bool TryDispatchPrepCook(KitchenActor actor, string ingredientId, int depth, HashSet<string> visited)
        {
            var recipes = RecipeManager.Instance;
            var inventory = InventoryManager.Instance;
            if (recipes == null || recipes.allRecipes == null || inventory == null) return false;

            foreach (var recipe in recipes.allRecipes)
            {
                if (recipe == null || recipe.outputIngredient == null || recipe.outputIngredient.ingredientID != ingredientId) continue;
                if (!ProductionRecipeValidation.Valid(recipe) || !recipes.IsRecipeUnlocked(recipe.recipeID)) continue;

                if (!inventory.HasIngredients(recipe.requiredIngredients))
                {
                    if (recipe.requiredIngredients == null) continue;
                    foreach (var requirement in recipe.requiredIngredients)
                    {
                        if (requirement == null || requirement.ingredient == null || requirement.amount <= 0) continue;
                        if (inventory.GetItemCount(requirement.ingredient.ingredientID) >= requirement.amount) continue;
                        if (TryObtainIngredient(actor, requirement.ingredient.ingredientID, depth + 1, visited)) return true;
                    }
                    continue;
                }

                var station = FindFreeStationFor(actor, recipe);
                if (station != null && actor.RequestCook(station, recipe)) return true;
            }
            return false;
        }

        private static CookingStation FindFreeStationFor(KitchenActor actor, RecipeSO recipe)
        {
            if (CookingStation.allActiveStations == null) return null;
            foreach (var station in CookingStation.allActiveStations)
            {
                if (station == null || !station.isActiveAndEnabled) continue;
                if (station.currentState != StationState.Idle || station.TaskOwner != null || station.AwaitingSurface) continue;
                if (!IsReachable(actor, station)) continue;
                if (station.CanCook(recipe, out _)) return station;
            }
            return null;
        }

        // --- Despacho compartido de operaciones físicas -----------------------------------------

        private static bool TryDispatchApplianceOperation(KitchenActor actor, ApplianceOperation operation, Func<ApplianceWorkstation, bool> filter)
        {
            if (operation == null || ApplianceWorkstation.Active == null) return false;
            foreach (var appliance in ApplianceWorkstation.Active)
            {
                if (appliance == null || !appliance.isActiveAndEnabled || appliance.Object == null || !appliance.Object.isActiveAndEnabled) continue;
                if (filter != null && !filter(appliance)) continue;
                if (!IsReachable(actor, appliance.Object)) continue;
                if (!appliance.Check(operation, out _)) continue;
                if (actor.RequestAppliance(appliance, operation)) return true;
            }
            return false;
        }

        private static bool IsReachable(KitchenActor actor, GridObject target)
        {
            var grid = GridManager.Instance;
            if (actor == null || grid == null || target == null) return false;
            return GridPathfinding.FindPath(grid.WorldToGrid(actor.transform.position), target) != null;
        }

        // --- Consultas de estado ----------------------------------------------------------------

        /// <summary>Los platos listos o en marcha alcanzan para todos los que pidieron esta receta.</summary>
        internal static bool IsOrderCovered(RecipeSO dish, List<RecipeSO> waitingRecipes)
        {
            int requested = 0;
            foreach (var recipe in waitingRecipes)
                if (recipe != null && recipe.recipeID == dish.recipeID) requested++;
            return CountDishesInProgress(dish) >= Mathf.Max(1, requested);
        }

        internal static int CountDishesInProgress(RecipeSO dish)
        {
            int count = 0;
            var counter = DeliveryCounter.Instance;
            if (counter != null) count += counter.CountServable(dish);
            // Entre la cocina y el mesón el plato va en las manos: también cuenta.
            foreach (var actor in KitchenActor.ActiveActors)
                if (actor != null && actor.CarriedDish != null && actor.CarriedDish.targetCustomer == null &&
                    actor.CarriedDish.recipeData != null && actor.CarriedDish.recipeData.recipeID == dish.recipeID) count++;

            if (CookingStation.allActiveStations != null)
            {
                foreach (var station in CookingStation.allActiveStations)
                {
                    if (station == null || station.currentRecipe == null || station.currentRecipe.recipeID != dish.recipeID) continue;
                    if (station.currentState == StationState.Preparing || station.currentState == StationState.Cooking ||
                        station.currentState == StationState.DishReady) count++;
                }
            }

            if (ApplianceWorkstation.Active != null)
            {
                foreach (var appliance in ApplianceWorkstation.Active)
                {
                    if (appliance == null || appliance.State == StationState.Idle || appliance.State == StationState.Burnt) continue;
                    var operation = appliance.CurrentOperation;
                    if (operation != null && operation.dishRecipe != null && operation.dishRecipe.recipeID == dish.recipeID) count++;
                }
            }
            return count;
        }

        private static bool IsOutputAlreadyInProduction(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId)) return false;

            if (CookingStation.allActiveStations != null)
            {
                foreach (var station in CookingStation.allActiveStations)
                {
                    if (station == null || station.currentRecipe == null || station.currentRecipe.outputIngredient == null) continue;
                    if (station.currentRecipe.outputIngredient.ingredientID != ingredientId) continue;
                    if (station.currentState == StationState.Preparing || station.currentState == StationState.Cooking ||
                        station.currentState == StationState.DishReady) return true;
                }
            }

            if (ApplianceWorkstation.Active != null)
            {
                foreach (var appliance in ApplianceWorkstation.Active)
                {
                    if (appliance == null || appliance.State == StationState.Idle || appliance.State == StationState.Burnt) continue;
                    var operation = appliance.CurrentOperation;
                    if (operation != null && operation.output != null && operation.output.ingredientID == ingredientId) return true;
                }
            }
            return false;
        }

        // --- Cachés de datos --------------------------------------------------------------------

        private static List<CraftingRecipeSO> GetCraftRecipes()
        {
            if (cachedCrafts == null || cachedCrafts.Count == 0)
            {
                var loaded = new List<CraftingRecipeSO>();
                var manager = CraftingManager.Instance;
                if (manager != null && manager.allCraftRecipes != null && manager.allCraftRecipes.Count > 0)
                {
                    loaded.AddRange(manager.allCraftRecipes);
                }
                else
                {
                    loaded.AddRange(Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes"));
                }
                cachedCrafts = loaded;
            }
            return cachedCrafts;
        }

        private static IngredientSO[] GetAllIngredients()
        {
            if (cachedIngredients == null || cachedIngredients.Length == 0)
            {
                cachedIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            }
            return cachedIngredients;
        }

        private static IngredientSO GetIngredientById(string ingredientId)
        {
            if (string.IsNullOrEmpty(ingredientId)) return null;
            if (cachedIngredientsById == null)
            {
                cachedIngredientsById = new Dictionary<string, IngredientSO>(StringComparer.Ordinal);
                var all = GetAllIngredients();
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        var ingredient = all[i];
                        if (ingredient != null && !string.IsNullOrEmpty(ingredient.ingredientID))
                            cachedIngredientsById[ingredient.ingredientID] = ingredient;
                    }
                }
            }

            if (cachedIngredientsById.TryGetValue(ingredientId, out var cached) && cached != null)
                return cached;

            // Fallback puntual: cubre assets descargados o IDs no presentes en el cache.
            var loaded = Resources.Load<IngredientSO>("Ingredients/" + ingredientId);
            if (loaded != null && loaded.ingredientID == ingredientId)
                cachedIngredientsById[ingredientId] = loaded;
            else
                cachedIngredientsById.Remove(ingredientId);
            return loaded;
        }
    }
}
