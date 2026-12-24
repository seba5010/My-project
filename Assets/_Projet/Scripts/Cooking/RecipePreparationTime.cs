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
        private static readonly Dictionary<RecipeSO, HashSet<string>> cachedChains = new Dictionary<RecipeSO, HashSet<string>>();

        /// <summary>
        /// Trabajo real de un pedido: segundos de cocción y elaboración, más la cantidad de
        /// etapas previas que el jugador debe ir a buscar, tocar y recoger una por una.
        /// </summary>
        public readonly struct ServiceEstimate
        {
            public readonly float seconds;
            public readonly int stages;
            public ServiceEstimate(float seconds, int stages) { this.seconds = seconds; this.stages = stages; }
        }

        private sealed class Tally
        {
            public readonly HashSet<string> seen = new HashSet<string>();
            public int stages;
            /// <summary>Tandas extra cuando el plato pide más unidades que las que rinde una elaboración.</summary>
            public float repeatedSeconds;

            public void AddBatches(int needed, int yield, float seconds)
            {
                int batches = Mathf.Max(1, Mathf.CeilToInt(needed / (float)Mathf.Max(1, yield)));
                stages += batches;
                repeatedSeconds += (batches - 1) * Mathf.Max(0f, seconds);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            cachedRecipes = null;
            cachedCrafts = null;
            cachedIngredients = null;
            cachedChains.Clear();
        }

        /// <summary>
        /// Tiempo real de preparación usando los assets de <c>Resources/Recipes</c> y
        /// <c>Resources/CraftingRecipes</c> como catálogo.
        /// </summary>
        public static float ComputeSeconds(RecipeSO recipe) => Live(recipe, out _);

        /// <summary>Segundos y etapas que faltan de verdad para este plato con la despensa actual.</summary>
        public static ServiceEstimate EstimateService(RecipeSO recipe)
        {
            float seconds = Live(recipe, out Tally tally);
            return new ServiceEstimate(seconds + (tally != null ? tally.repeatedSeconds : 0f), tally != null ? tally.stages : 0);
        }

        public static ServiceEstimate EstimateService(RecipeSO recipe, IList<RecipeSO> knownRecipes, IList<CraftingRecipeSO> knownCrafts)
        {
            float seconds = Estimate(recipe, knownRecipes, knownCrafts, null, out Tally tally);
            return new ServiceEstimate(seconds + (tally != null ? tally.repeatedSeconds : 0f), tally != null ? tally.stages : 0);
        }

        /// <summary>El insumo forma parte de la preparación de este plato (directo o en una etapa previa).</summary>
        public static bool UsesIngredient(RecipeSO recipe, IngredientSO ingredient)
        {
            if (recipe == null || ingredient == null || string.IsNullOrEmpty(ingredient.ingredientID)) return false;
            if (!cachedChains.TryGetValue(recipe, out HashSet<string> chain))
            {
                LoadCatalog();
                Estimate(recipe, cachedRecipes, cachedCrafts, null, out Tally tally);
                chain = tally != null ? tally.seen : new HashSet<string>();
                cachedChains[recipe] = chain;
            }
            return chain.Contains(ingredient.ingredientID);
        }

        private static void LoadCatalog()
        {
            if (cachedRecipes == null) cachedRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            if (cachedCrafts == null) cachedCrafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
        }

        private static float Live(RecipeSO recipe, out Tally tally)
        {
            tally = null;
            if (recipe == null) return 0f;
            LoadCatalog();
            var inventory = InventoryManager.Instance;
            var preservation = PreservationManager.Instance;
            if (inventory == null && preservation == null)
                return Estimate(recipe, cachedRecipes, cachedCrafts, null, out tally);
            if (cachedIngredients == null) cachedIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            return Estimate(recipe, cachedRecipes, cachedCrafts, new Stock(cachedIngredients,
                inventory != null ? inventory.GetAllItems() : null,
                preservation != null ? preservation.GetColdStorageItems() : null), out tally);
        }

        /// <summary>
        /// Variante pura: el catálogo de recetas y elaboraciones se entrega explícitamente.
        /// Cada etapa distinta se cuenta una sola vez (preparación por lotes); los ciclos se
        /// cortan por identificador de ingrediente y por <see cref="MaxChainDepth"/>.
        /// </summary>
        public static float ComputeSeconds(RecipeSO recipe, IList<RecipeSO> knownRecipes, IList<CraftingRecipeSO> knownCrafts)
            => Estimate(recipe, knownRecipes, knownCrafts, null, out _);

        public static float ComputeSeconds(RecipeSO recipe, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, IList<IngredientSO> ingredients,
            IReadOnlyDictionary<string, int> inventory, IReadOnlyList<ColdStorageItemEntry> cold)
            => Estimate(recipe, knownRecipes, knownCrafts, new Stock(ingredients, inventory, cold), out _);

        private static float Estimate(RecipeSO recipe, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, Stock stock, out Tally tally)
        {
            tally = null;
            if (recipe == null) return 0f;

            tally = new Tally();
            float total = Mathf.Max(0f, recipe.cookTimeSeconds);

            // El plato también puede elaborarse en un electrodoméstico (CraftOutputKind.PreparedDish).
            CraftingRecipeSO dishCraft = FindCraftForDish(knownCrafts, recipe);
            if (dishCraft != null)
            {
                total = Mathf.Max(total, Mathf.Max(0f, dishCraft.craftTimeSeconds));
                total += RequirementsSeconds(dishCraft.requiredIngredients, knownRecipes, knownCrafts, 0, tally, stock);
            }

            total += RequirementsSeconds(recipe.requiredIngredients, knownRecipes, knownCrafts, 0, tally, stock);
            return total;
        }

        private static float RequirementsSeconds(List<IngredientRequirement> requirements, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, int depth, Tally tally, Stock stock)
        {
            if (requirements == null) return 0f;

            float seconds = 0f;
            foreach (IngredientRequirement requirement in requirements)
            {
                if (requirement == null || requirement.ingredient == null || requirement.amount <= 0) continue;
                seconds += IngredientChainSeconds(requirement, knownRecipes, knownCrafts, depth, tally, stock);
            }
            return seconds;
        }

        private static float IngredientChainSeconds(IngredientRequirement requirement, IList<RecipeSO> knownRecipes,
            IList<CraftingRecipeSO> knownCrafts, int depth, Tally tally, Stock stock)
        {
            var ingredient = requirement.ingredient;
            if (ingredient == null || depth > MaxChainDepth) return 0f;

            string id = ingredient.ingredientID;
            // Un insumo ya listo no agota la etapa de preparación si otra rama pide más.
            int needed = requirement.amount;
            if (stock != null && stock.TakeReady(id, ref needed)) return 0f;
            if (!string.IsNullOrEmpty(id) && !tally.seen.Add(id)) return 0f;

            float seconds = 0f;

            CraftingRecipeSO craft = FindCraft(knownCrafts, ingredient);
            if (stock != null)
            {
                bool supplied = stock.TrySupply(id, needed, craft, out seconds, out int steps);
                tally.stages += steps;
                if (supplied) return seconds;
            }
            else
            {
                // Sin inventario se conserva la estimación de catálogo.
                if (ingredient.preservationState == PreservationState.Congelado)
                {
                    seconds += DefrostSeconds;
                    tally.stages++;
                }
                if (ingredient.preservationState != PreservationState.Lavado &&
                    ingredient.washedVariant != null && ingredient.washedVariant != ingredient)
                {
                    seconds += WashSeconds;
                    tally.stages++;
                }
            }

            // Elaboración en electrodoméstico que produce este insumo.
            if (craft != null)
            {
                seconds += Mathf.Max(0f, craft.craftTimeSeconds);
                tally.AddBatches(needed, craft.resultAmount, craft.craftTimeSeconds);
                seconds += RequirementsSeconds(craft.requiredIngredients, knownRecipes, knownCrafts, depth + 1, tally, stock);
                return seconds;
            }

            // Cocción intermedia que produce este insumo.
            RecipeSO intermediate = FindIntermediate(knownRecipes, ingredient);
            if (intermediate != null)
            {
                seconds += Mathf.Max(0f, intermediate.cookTimeSeconds);
                tally.AddBatches(needed, intermediate.outputAmount, intermediate.cookTimeSeconds);
                seconds += RequirementsSeconds(intermediate.requiredIngredients, knownRecipes, knownCrafts, depth + 1, tally, stock);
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

            public bool TrySupply(string id, int needed, CraftingRecipeSO craft, out float seconds, out int steps)
            {
                seconds = 0f;
                steps = 0;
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
                steps = (needsThaw ? 1 : 0) + (washTime > 0f ? 1 : 0);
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
