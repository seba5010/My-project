using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Qué falta comprar para cumplir los pedidos que ya están en sala. Un cliente puede pedir un plato
    /// sin stock si sus insumos se venden, así que el juego debe decir qué falta y dejar comprarlo.
    /// Lo que el jugador puede preparar con lo que ya tiene no se considera faltante.
    /// </summary>
    public static class OrderShopping
    {
        public sealed class Item
        {
            public IngredientSO ingredient;
            public int amount;
        }

        public sealed class Plan
        {
            public readonly List<Item> items = new List<Item>();
            /// <summary>Platos pedidos que no se pueden cocinar sin comprar.</summary>
            public readonly HashSet<RecipeSO> blocked = new HashSet<RecipeSO>();
            /// <summary>Insumos que ni se venden ni se pueden preparar ahora.</summary>
            public readonly List<IngredientSO> unavailable = new List<IngredientSO>();

            public string Signature
            {
                get
                {
                    var text = new System.Text.StringBuilder();
                    foreach (Item item in items) text.Append(item.ingredient.ingredientID).Append(':').Append(item.amount).Append(';');
                    foreach (IngredientSO item in unavailable) text.Append('!').Append(item.ingredientID).Append(';');
                    return text.ToString();
                }
            }
        }

        /// <summary>Datos de la partida que usa el cálculo; separados para poder probarlo sin escena.</summary>
        public sealed class Context
        {
            public Dictionary<string, int> stock = new Dictionary<string, int>();
            public IList<IngredientSO> ingredients;
            public IList<RecipeSO> recipes;
            public IList<CraftingRecipeSO> crafts;
            public Func<RecipeSO, bool> canCook = _ => true;
            public Func<CraftingRecipeSO, bool> canCraft = _ => true;
            public int level = 1;

            public void Store(string id, int amount)
            {
                if (string.IsNullOrEmpty(id) || amount <= 0) return;
                string key = InventoryManager.NormalizeItemID(id);
                stock.TryGetValue(key, out int count);
                stock[key] = count + amount;
            }
        }

        private const int MaxDepth = RecipePreparationTime.MaxChainDepth;
        private const float RefreshSeconds = 0.5f;
        private static readonly Plan Empty = new Plan();
        private static readonly List<RecipeSO> Waiting = new List<RecipeSO>();
        private static Plan current = Empty;
        private static float nextRefresh;
        private static IngredientSO[] cachedIngredients;
        private static CraftingRecipeSO[] cachedCrafts;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = Empty;
            nextRefresh = 0f;
            cachedIngredients = null;
            cachedCrafts = null;
            Waiting.Clear();
        }

        /// <summary>Lista vigente; se recalcula como mucho dos veces por segundo.</summary>
        public static Plan Current
        {
            get
            {
                if (!Application.isPlaying) return Empty;
                if (Time.unscaledTime >= nextRefresh)
                {
                    nextRefresh = Time.unscaledTime + RefreshSeconds;
                    current = Compute();
                }
                return current;
            }
        }

        private static Plan Compute()
        {
            var inventory = InventoryManager.Instance;
            var manager = RecipeManager.Instance;
            if (inventory == null || manager == null) return Empty;

            Waiting.Clear();
            foreach (Table table in Table.ActiveTables)
            {
                if (table == null || table.pendingDinerOrders == null) continue;
                foreach (var order in table.pendingDinerOrders)
                    if (order != null && !order.isServed && !order.isDeliveryReserved && order.recipe != null &&
                        order.customer != null && order.customer.isActiveAndEnabled && order.customer.assignedTable == table &&
                        order.customer.currentState == Customers.CustomerState.WaitingForFood) Waiting.Add(order.recipe);
            }
            if (Waiting.Count == 0) return Empty;

            // Los platos listos o en el fuego ya tienen dueño.
            var ready = new Dictionary<string, int>();
            for (int i = Waiting.Count - 1; i >= 0; i--)
            {
                RecipeSO recipe = Waiting[i];
                if (!ready.TryGetValue(recipe.recipeID, out int count)) count = WorkerProductionPlanner.CountDishesInProgress(recipe);
                if (count > 0) Waiting.RemoveAt(i);
                ready[recipe.recipeID] = Mathf.Max(0, count - 1);
            }
            if (Waiting.Count == 0) return Empty;

            if (cachedIngredients == null) cachedIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            if (cachedCrafts == null) cachedCrafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            var context = new Context
            {
                ingredients = cachedIngredients,
                recipes = manager.allRecipes,
                crafts = cachedCrafts,
                level = PhoneShopService.GetEffectivePlayerLevel(),
                canCook = recipe => manager.IsRecipeUnlocked(recipe.recipeID) && manager.HasAvailableStationFor(recipe),
                canCraft = HasAppliance
            };
            foreach (var pair in inventory.GetAllItems()) context.Store(pair.Key, pair.Value);
            if (PreservationManager.Instance != null)
                foreach (var entry in PreservationManager.Instance.GetColdStorageItems())
                    if (entry != null) context.Store(entry.itemID, entry.amount);
            StoreProduction(context);
            return Build(Waiting, context);
        }

        // Lo que se está elaborando llega solo: comprarlo sería pagar dos veces.
        private static void StoreProduction(Context context)
        {
            foreach (CookingStation station in CookingStation.allActiveStations)
            {
                RecipeSO recipe = station != null ? station.currentRecipe : null;
                if (recipe == null || recipe.outputIngredient == null) continue;
                if (station.currentState == StationState.Preparing || station.currentState == StationState.Cooking ||
                    station.currentState == StationState.DishReady)
                    context.Store(recipe.outputIngredient.ingredientID, Mathf.Max(1, recipe.outputAmount));
            }
            foreach (ApplianceWorkstation appliance in ApplianceWorkstation.Active)
            {
                if (appliance == null || appliance.State == StationState.Idle || appliance.State == StationState.Burnt) continue;
                var operation = appliance.CurrentOperation;
                if (operation != null && operation.output != null)
                    context.Store(operation.output.ingredientID, Mathf.Max(1, operation.amount));
            }
        }

        private static bool HasAppliance(CraftingRecipeSO craft)
        {
            foreach (ApplianceWorkstation appliance in ApplianceWorkstation.Active)
                if (appliance != null && appliance.isActiveAndEnabled && appliance.AcceptsCraft(craft)) return true;
            return false;
        }

        /// <summary>Recorre los pedidos en orden de llegada y reparte entre ellos la despensa.</summary>
        public static Plan Build(IEnumerable<RecipeSO> orders, Context context)
        {
            var plan = new Plan();
            foreach (RecipeSO recipe in orders)
            {
                if (recipe == null || recipe.requiredIngredients == null) continue;
                int before = plan.unavailable.Count;
                bool bought = false;
                foreach (IngredientRequirement need in recipe.requiredIngredients)
                    if (need != null && need.ingredient != null && need.amount > 0)
                        bought |= Obtain(need.ingredient, need.amount, 0, context, plan);
                if (bought || plan.unavailable.Count > before) plan.blocked.Add(recipe);
            }
            return plan;
        }

        /// <summary>Devuelve true si hubo que comprar algo.</summary>
        private static bool Obtain(IngredientSO ingredient, int amount, int depth, Context context, Plan plan)
        {
            if (Supply(ingredient, ref amount, depth, context)) return false;

            if (ingredient.IsPurchasable && ingredient.unlockLevel <= context.level)
            {
                Item item = plan.items.Find(i => i.ingredient == ingredient);
                if (item == null) plan.items.Add(item = new Item { ingredient = ingredient });
                item.amount += amount;
                return true;
            }

            if (depth < MaxDepth && TryFindSource(ingredient, context, out var needs, out int yield))
            {
                int batches = Mathf.CeilToInt(amount / (float)yield);
                bool bought = false;
                foreach (IngredientRequirement need in needs)
                    if (need != null && need.ingredient != null && need.amount > 0)
                        bought |= Obtain(need.ingredient, need.amount * batches, depth + 1, context, plan);
                return bought;
            }

            plan.unavailable.Add(ingredient);
            return false;
        }

        /// <summary>Saca el insumo de la despensa, tal cual o preparándolo con lo que ya hay.</summary>
        private static bool Supply(IngredientSO ingredient, ref int amount, int depth, Context context)
        {
            string id = ingredient.ingredientID;
            Take(id, ref amount, context);
            if (amount <= 0) return true;

            // Congelado o sin lavar: sigue siendo el mismo insumo.
            if (context.ingredients != null)
                foreach (IngredientSO source in context.ingredients)
                {
                    if (source == null || source.ingredientID == id) continue;
                    IngredientSO raw = source;
                    if (source.preservationState == PreservationState.Congelado)
                        raw = source.thawedVariant != null ? source.thawedVariant : source.previousStage;
                    if (raw == null) continue;
                    if (raw.ingredientID != id && (raw.washedVariant == null || raw.washedVariant.ingredientID != id)) continue;
                    Take(source.ingredientID, ref amount, context);
                    if (amount <= 0) return true;
                }

            if (depth >= MaxDepth || !TryFindSource(ingredient, context, out var needs, out int yield)) return false;

            int batches = Mathf.CeilToInt(amount / (float)yield);
            var snapshot = new Dictionary<string, int>(context.stock);
            foreach (IngredientRequirement need in needs)
            {
                if (need == null || need.ingredient == null || need.amount <= 0) continue;
                int required = need.amount * batches;
                if (Supply(need.ingredient, ref required, depth + 1, context)) continue;
                context.stock = snapshot;
                return false;
            }
            context.Store(id, batches * yield - amount);
            amount = 0;
            return true;
        }

        private static void Take(string id, ref int amount, Context context)
        {
            string key = InventoryManager.NormalizeItemID(id);
            if (!context.stock.TryGetValue(key, out int count) || count <= 0) return;
            int taken = Mathf.Min(count, amount);
            context.stock[key] = count - taken;
            amount -= taken;
        }

        private static bool TryFindSource(IngredientSO ingredient, Context context, out List<IngredientRequirement> needs, out int yield)
        {
            if (context.crafts != null)
                foreach (CraftingRecipeSO craft in context.crafts)
                {
                    if (craft == null || !craft.availableInRecipeBook || craft.outputKind != CraftOutputKind.Ingredient ||
                        craft.resultIngredient != ingredient || craft.requiredPlayerLevel > context.level ||
                        !ProductionRecipeValidation.Valid(craft) || !context.canCraft(craft)) continue;
                    needs = craft.requiredIngredients;
                    yield = Mathf.Max(1, craft.resultAmount);
                    return true;
                }
            if (context.recipes != null)
                foreach (RecipeSO recipe in context.recipes)
                {
                    if (recipe == null || recipe.hiddenInV1 || recipe.outputIngredient != ingredient ||
                        !ProductionRecipeValidation.Valid(recipe) || !context.canCook(recipe)) continue;
                    needs = recipe.requiredIngredients;
                    yield = Mathf.Max(1, recipe.outputAmount);
                    return true;
                }
            needs = null;
            yield = 1;
            return false;
        }

        // ------------------------------------------------------------- compra

        /// <summary>Costo con entrega inmediata, o -1 si algún producto no tiene precio válido.</summary>
        public static long Cost(Plan plan, int portions)
        {
            long total = 0;
            foreach (Item item in plan.items)
            {
                if (!PhoneShopPricing.TryGetTotal(PhoneMerchantPricing.GetEffectiveUnitPrice(item.ingredient),
                        Quantity(item, portions), PhoneDeliveryMode.Directo, out int cost)) return -1;
                total += cost;
            }
            return total;
        }

        private static int Quantity(Item item, int portions) =>
            Mathf.Clamp(item.amount * Mathf.Max(1, portions), 1, PhoneShopPricing.MaxQuantity);

        public static bool TryBuy(Plan plan, int portions, out string message)
        {
            message = "La tienda aún no está disponible.";
            PhoneShopService shop = PhoneShopService.Instance;
            if (shop == null || plan == null || plan.items.Count == 0) return false;
            var lines = new List<PhoneCartLine>();
            foreach (Item item in plan.items) lines.Add(new PhoneCartLine(item.ingredient.ingredientID, Quantity(item, portions)));
            bool bought = shop.TryBuyNow(lines, out message);
            nextRefresh = 0f;
            return bought;
        }
    }
}
