using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Cooking
{
    /// <summary>
    /// Tiempo real de preparación de una receta sin ayudante (UAT-018).
    /// Suma la cocción final de la receta más las etapas previas que exige el pipeline de
    /// preparación para cada insumo: descongelado, lavado, elaboraciones en electrodoméstico
    /// (<see cref="CraftingRecipeSO"/>) y cocciones intermedias (<see cref="RecipeSO"/> con
    /// <c>outputIngredient</c>). Solo la entrada de juego consulta los gestores.
    /// Las duraciones de conversión son las canónicas del pipeline (ver
    /// <c>ApplianceWorkstation.Operations</c>).
    /// </summary>
    public static class RecipePreparationTime
    {
        /// <summary>Duración canónica de lavar una variante en el fregadero.</summary>
        public const float WashSeconds = 3f;
        /// <summary>Duración de descongelado conservador (congelador; el microondas tarda menos).</summary>
        public const float DefrostSeconds = 8f;
        /// <summary>Profundidad máxima de cadenas de elaboraciones para cortar ciclos o datos corruptos.</summary>
        public const int MaxChainDepth = 4;

        private static RecipeSO[] cachedRecipes;
        private static CraftingRecipeSO[] cachedCrafts;
        private static IngredientSO[] cachedIngredients;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedRecipes = null;
            cachedCrafts = null;
            cachedIngredients = null;
        }

        /// <summary>
        /// Tiempo real de preparación usando los assets de <c>Resources/Recipes</c> y
        /// <c>Resources/CraftingRecipes</c> como catálogo.
        /// </summary>
        public static float ComputeSeconds(RecipeSO recipe)
        {
            if (recipe == null) return 0f;
            if (cachedRecipes == null) cachedRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            if (cachedCrafts == null) cachedCrafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            var inventory = InventoryManager.Instance;
            var preservation = PreservationManager.Instance;
            if (inventory == null && preservation == null)
                return ComputeSeconds(recipe, cachedRecipes, cachedCrafts);
            if (cachedIngredients == null) cachedIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            return ComputeSeconds(recipe, cachedRecipes, cachedCrafts, cachedIngredients,
                inventory != null ? inventory.GetAllItems() : null,
                preservation != null ? preservation.GetColdStorageItems() : null);
        }

        /// <summary>
        /// Variante pura: el catálogo de recetas y elaboraciones se entrega explícitamente.
        /// Cada etapa distinta se cuenta una sola vez (preparación por lotes); los ciclos se
        /// cortan por identificador de ingrediente y por <see cref="MaxChainDepth"/>.
        /// </summary>
        public static float ComputeSeconds(RecipeSO recipe, IList<RecipeSO> knownRecipes, IList<CraftingRecipeSO> knownCrafts)
            => Estimate(recipe, knownRecipes, knownCrafts, null);

        public static float ComputeSeconds(RecipeSO recipe, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, IList<IngredientSO> ingredients,
            IReadOnlyDictionary<string, int> inventory, IReadOnlyList<ColdStorageItemEntry> cold)
            => Estimate(recipe, knownRecipes, knownCrafts, new Stock(ingredients, inventory, cold));

        private static float Estimate(RecipeSO recipe, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, Stock stock)
        {
            if (recipe == null) return 0f;

            var countedIngredients = new HashSet<string>();
            float total = Mathf.Max(0f, recipe.cookTimeSeconds);

            // El plato también puede elaborarse en un electrodoméstico (CraftOutputKind.PreparedDish).
            CraftingRecipeSO dishCraft = FindCraftForDish(knownCrafts, recipe);
            if (dishCraft != null)
            {
                total = Mathf.Max(total, Mathf.Max(0f, dishCraft.craftTimeSeconds));
                total += RequirementsSeconds(dishCraft.requiredIngredients, knownRecipes, knownCrafts, 0, countedIngredients, stock);
            }

            total += RequirementsSeconds(recipe.requiredIngredients, knownRecipes, knownCrafts, 0, countedIngredients, stock);
            return total;
        }

        private static float RequirementsSeconds(List<IngredientRequirement> requirements, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, int depth, HashSet<string> countedIngredients, Stock stock)
        {
            if (requirements == null) return 0f;

            float seconds = 0f;
            foreach (IngredientRequirement requirement in requirements)
            {
                if (requirement == null || requirement.ingredient == null || requirement.amount <= 0) continue;
                seconds += IngredientChainSeconds(requirement, knownRecipes, knownCrafts, depth, countedIngredients, stock);
            }
            return seconds;
        }

        private static float IngredientChainSeconds(IngredientRequirement requirement, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, int depth, HashSet<string> countedIngredients, Stock stock)
        {
            var ingredient = requirement.ingredient;
            if (ingredient == null || depth > MaxChainDepth) return 0f;

            string id = ingredient.ingredientID;
            // Un insumo ya listo no agota la etapa de preparación si otra rama pide más.
            int needed = requirement.amount;
            if (stock != null && stock.TakeReady(id, ref needed)) return 0f;
            if (!string.IsNullOrEmpty(id) && !countedIngredients.Add(id)) return 0f;

            float seconds = 0f;

            CraftingRecipeSO craft = FindCraft(knownCrafts, ingredient);
            if (stock != null)
            {
                if (stock.TrySupply(id, needed, craft, out seconds)) return seconds;
            }
            else
            {
                // Sin inventario se conserva la estimación de catálogo.
                if (ingredient.preservationState == PreservationState.Congelado) seconds += DefrostSeconds;
                if (ingredient.preservationState != PreservationState.Lavado &&
                    ingredient.washedVariant != null && ingredient.washedVariant != ingredient)
                    seconds += WashSeconds;
            }

            // Elaboración en electrodoméstico que produce este insumo.
            if (craft != null)
            {
                seconds += Mathf.Max(0f, craft.craftTimeSeconds);
                seconds += RequirementsSeconds(craft.requiredIngredients, knownRecipes, knownCrafts, depth + 1, countedIngredients, stock);
                return seconds;
            }

            // Cocción intermedia que produce este insumo.
            RecipeSO intermediate = FindIntermediate(knownRecipes, ingredient);
            if (intermediate != null)
            {
                seconds += Mathf.Max(0f, intermediate.cookTimeSeconds);
                seconds += RequirementsSeconds(intermediate.requiredIngredients, knownRecipes, knownCrafts, depth + 1, countedIngredients, stock);
            }

            return seconds;
        }

        // Copia por pedido. Un lote reservado para una variante no puede surtir otra rama.
        private sealed class Stock
        {
            private readonly Dictionary<(string id, bool frozen), int> remaining = new();
            private readonly IList<IngredientSO> ingredients;

            public Stock(IList<IngredientSO> ingredients, IReadOnlyDictionary<string, int> inventory,
                IReadOnlyList<ColdStorageItemEntry> cold)
            {
                this.ingredients = ingredients;
                if (inventory != null)
                    foreach (var pair in inventory)
                        Store(pair.Key, false, pair.Value);
                if (cold == null) return;
                foreach (var entry in cold)
                {
                    if (entry != null) Store(entry.itemID, entry.isFrozen, entry.amount);
                }
            }

            private void Store(string id, bool frozen, int amount)
            {
                if (amount <= 0 || string.IsNullOrEmpty(id)) return;
                var key = (InventoryManager.NormalizeItemID(id), frozen);
                remaining.TryGetValue(key, out int count);
                remaining[key] = count + Mathf.Min(int.MaxValue - count, amount);
            }

            public bool TakeReady(string id, ref int needed)
            {
                var key = (InventoryManager.NormalizeItemID(id), false);
                if (!remaining.TryGetValue(key, out int ready)) return false;
                int taken = Mathf.Min(ready, needed);
                remaining[key] -= taken;
                needed -= taken;
                return needed == 0;
            }

            public bool TrySupply(string id, int needed, CraftingRecipeSO craft, out float seconds)
            {
                seconds = 0f;
                if (string.IsNullOrEmpty(id)) return false;

                // Seguir las variantes desde el origen disponible hacia el insumo solicitado.
                var options = new List<((string id, bool frozen) key, bool thaw, float wash)>();
                void Add(string source, bool frozen, bool thaw, float wash)
                {
                    var key = (InventoryManager.NormalizeItemID(source), frozen);
                    if (remaining.TryGetValue(key, out int count) && count > 0)
                        options.Add((key, thaw, wash));
                }

                Add(id, true, true, 0f);
                if (ingredients != null)
                {
                    foreach (var source in ingredients)
                    {
                        if (source == null || source.ingredientID == id) continue;
                        bool frozen = source.preservationState == PreservationState.Congelado;
                        var raw = frozen ? (source.thawedVariant != null ? source.thawedVariant : source.previousStage) : source;
                        if (raw == null) continue;
                        float wash = 0f;
                        if (raw.ingredientID != id)
                        {
                            if (raw.washedVariant == null || raw.washedVariant.ingredientID != id) continue;
                            // El fregadero sustituye la conversión genérica si existe la receta exacta.
                            bool explicitWash = craft != null && craft.requiredStation == CraftingStationType.FregaderoLavado &&
                                craft.availableInRecipeBook && craft.requiredIngredients?.Count == 1 &&
                                craft.requiredIngredients[0]?.ingredient == raw;
                            wash = explicitWash ? Mathf.Max(0f, craft.craftTimeSeconds) : WashSeconds;
                        }
                        Add(source.ingredientID, false, frozen, wash);
                        Add(source.ingredientID, true, true, wash);
                    }
                }

                options.Sort((a, b) => ((a.thaw ? DefrostSeconds : 0f) + a.wash)
                    .CompareTo((b.thaw ? DefrostSeconds : 0f) + b.wash));
                bool needsThaw = false;
                float washTime = 0f;
                foreach (var option in options)
                {
                    int taken = Mathf.Min(remaining[option.key], needed);
                    if (taken == 0) continue;
                    remaining[option.key] -= taken;
                    needed -= taken;
                    needsThaw |= option.thaw;
                    washTime = Mathf.Max(washTime, option.wash);
                    if (needed == 0) break;
                }
                seconds = (needsThaw ? DefrostSeconds : 0f) + washTime;
                // Si falta stock para completar el lote, no repetir el mismo lavado como elaboración.
                return needed == 0 || (washTime > 0f && craft != null &&
                    craft.requiredStation == CraftingStationType.FregaderoLavado);
            }
        }

        private static CraftingRecipeSO FindCraft(IList<CraftingRecipeSO> knownCrafts, IngredientSO ingredient)
        {
            if (knownCrafts == null || ingredient == null) return null;
            foreach (CraftingRecipeSO craft in knownCrafts)
            {
                if (craft == null || craft.outputKind != CraftOutputKind.Ingredient || craft.resultIngredient != ingredient) continue;
                return craft;
            }
            return null;
        }

        private static CraftingRecipeSO FindCraftForDish(IList<CraftingRecipeSO> knownCrafts, RecipeSO recipe)
        {
            if (knownCrafts == null || recipe == null) return null;
            foreach (CraftingRecipeSO craft in knownCrafts)
            {
                if (craft == null || craft.outputKind != CraftOutputKind.PreparedDish || craft.resultDish != recipe) continue;
                return craft;
            }
            return null;
        }

        private static RecipeSO FindIntermediate(IList<RecipeSO> knownRecipes, IngredientSO ingredient)
        {
            if (knownRecipes == null || ingredient == null) return null;
            foreach (RecipeSO candidate in knownRecipes)
            {
                if (candidate == null || candidate.outputIngredient != ingredient) continue;
                return candidate;
            }
            return null;
        }
    }
}
