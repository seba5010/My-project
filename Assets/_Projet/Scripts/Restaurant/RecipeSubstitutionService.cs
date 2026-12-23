using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Servicio para encontrar recetas sustitutas viables cuando falta un ingrediente.
    /// Criterios: mismo tipo de plato (RecipeCategory), ingredientes disponibles en inventario,
    /// estación compatible (ProductionProfiles.CanCook), nivel de desbloqueo ≤ nivel actual del jugador.
    /// </summary>
    public class RecipeSubstitutionService : MonoBehaviour
    {
        public static RecipeSubstitutionService Instance { get; private set; }

        [Header("Configuration")]
        public bool requireSameCategory = true;
        public bool requireStationCompatibility = true;
        public bool requireUnlocked = true;
        public bool requireIngredientsInInventory = true;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Obtiene lista de recetas sustitutas viables para una receta original.
        /// </summary>
        /// <param name="original">Receta original que no se puede completar</param>
        /// <param name="inventory">Inventario del jugador (puede ser null para usar InventoryManager.Instance)</param>
        /// <returns>Lista de RecipeSO viables, ordenadas por prioridad (misma categoría > misma estación > nivel menor)</returns>
        public List<RecipeSO> GetSubstituteRecipes(RecipeSO original, InventoryManager inventory = null)
        {
            if (original == null) return new List<RecipeSO>();

            var inv = (inventory != null ? inventory : InventoryManager.Instance);
            if (inv == null) return new List<RecipeSO>();

            var recipeManager = RecipeManager.Instance;
            if (recipeManager == null) return new List<RecipeSO>();

            var allRecipes = recipeManager.allRecipes;
            if (allRecipes == null || allRecipes.Count == 0) return new List<RecipeSO>();

            int currentLevel = GetCurrentPlayerLevel();
            var candidates = new List<SubstituteCandidate>();

            foreach (var recipe in allRecipes)
            {
                if (recipe == null || recipe == original) continue;
                if (recipe.outputIngredient != null) continue; // Solo platos finales, no ingredientes intermedios
                if (recipe.hiddenInV1) continue; // Recetario V1: no proponer recetas ocultas

                // 1. Mismo tipo de plato (RecipeCategory)
                if (requireSameCategory && recipe.category != original.category) continue;

                // 2. Receta desbloqueada y ordenable
                if (requireUnlocked)
                {
                    if (!recipeManager.IsRecipeUnlocked(recipe.recipeID)) continue;
                }

                // 3. Estación compatible
                if (requireStationCompatibility)
                {
                    if (!ProductionProfiles.CanCook(original.requiredStation, recipe.requiredStation) &&
                        !ProductionProfiles.CanCook(recipe.requiredStation, original.requiredStation))
                    {
                        // Permitir si la estación original puede cocinar la receta sustituta O viceversa
                        continue;
                    }
                }

                // 4. Nivel de desbloqueo ≤ nivel actual
                if (recipe.unlockLevel > currentLevel) continue;

                // 5. Ingredientes disponibles en inventario
                if (requireIngredientsInInventory)
                {
                    if (!inv.HasIngredients(recipe.requiredIngredients)) continue;
                }

                // Calcular score de prioridad
                float score = CalculateSubstituteScore(original, recipe, inv);
                candidates.Add(new SubstituteCandidate { recipe = recipe, score = score });
            }

            // Ordenar por score descendente (mejor score primero)
            candidates.Sort((a, b) => b.score.CompareTo(a.score));

            return candidates.Select(c => c.recipe).ToList();
        }

        /// <summary>
        /// Calcula un score de prioridad para una receta sustituta.
        /// Mayor score = mejor sustituto.
        /// </summary>
        private float CalculateSubstituteScore(RecipeSO original, RecipeSO candidate, InventoryManager inventory)
        {
            float score = 0f;

            // Bonus por misma categoría (factor principal)
            if (candidate.category == original.category) score += 100f;

            // Bonus por misma estación exacta
            if (candidate.requiredStation == original.requiredStation) score += 50f;

            // Bonus por estación compatible (industrial oven puede hornear recetas de horno normal)
            if (ProductionProfiles.CanCook(original.requiredStation, candidate.requiredStation)) score += 25f;

            // Bonus por ingredientes que SÍ tenemos (vs los que faltan)
            int availableIngredients = 0;
            int totalIngredients = candidate.requiredIngredients?.Count ?? 0;
            if (candidate.requiredIngredients != null)
            {
                foreach (var req in candidate.requiredIngredients)
                {
                    if (req?.ingredient != null && inventory.GetItemCount(req.ingredient.ingredientID) >= req.amount)
                    {
                        availableIngredients++;
                    }
                }
            }
            if (totalIngredients > 0)
            {
                score += (availableIngredients / (float)totalIngredients) * 30f;
            }

            // Penalización por nivel de desbloqueo alto (preferir recetas accesibles)
            score -= (candidate.unlockLevel - 1) * 2f;

            // Bonus por tiempo de cocción similar (menos disruptivo)
            float timeDiff = Mathf.Abs(candidate.cookTimeSeconds - original.cookTimeSeconds);
            score -= timeDiff * 0.5f;

            // Bonus por precio de venta similar
            float priceDiff = Mathf.Abs(candidate.sellPrice - original.sellPrice);
            score -= priceDiff * 0.01f;

            return score;
        }

        /// <summary>
        /// Obtiene el nivel actual del jugador desde ProgressionManager o SaveManager.
        /// </summary>
        private int GetCurrentPlayerLevel()
        {
            if (Progression.ProgressionManager.Instance != null)
            {
                return Progression.ProgressionManager.Instance.CurrentLevel;
            }
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) != null)
            {
                return SaveManager.Instance.CurrentSave.level;
            }
            return 1;
        }

        /// <summary>
        /// Verifica si una receta específica puede ser sustituto viable de otra.
        /// </summary>
        public bool IsViableSubstitute(RecipeSO original, RecipeSO candidate, InventoryManager inventory = null)
        {
            var substitutes = GetSubstituteRecipes(original, inventory);
            return substitutes.Contains(candidate);
        }

        /// <summary>
        /// Obtiene la mejor receta sustituta única (la de mayor score).
        /// </summary>
        public RecipeSO GetBestSubstitute(RecipeSO original, InventoryManager inventory = null)
        {
            var substitutes = GetSubstituteRecipes(original, inventory);
            return substitutes.Count > 0 ? substitutes[0] : null;
        }

        /// <summary>
        /// Obtiene sustitutos agrupados por categoría para UI de selección múltiple.
        /// </summary>
        public Dictionary<RecipeCategory, List<RecipeSO>> GetSubstitutesByCategory(RecipeSO original, InventoryManager inventory = null)
        {
            var substitutes = GetSubstituteRecipes(original, inventory);
            var grouped = new Dictionary<RecipeCategory, List<RecipeSO>>();

            foreach (var recipe in substitutes)
            {
                if (!grouped.ContainsKey(recipe.category))
                {
                    grouped[recipe.category] = new List<RecipeSO>();
                }
                grouped[recipe.category].Add(recipe);
            }

            return grouped;
        }

        // ==================== INTERNAL CLASSES ====================

        private class SubstituteCandidate
        {
            public RecipeSO recipe;
            public float score;
        }
    }
}
