using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class RecipeManager : MonoBehaviour
    {
        public static RecipeManager Instance { get; private set; }

        [Header("Recipe Database")]
        public List<RecipeSO> allRecipes = new List<RecipeSO>();

        private HashSet<string> unlockedRecipeIDs = new HashSet<string>();
        private Dictionary<string, RecipeMasteryEntry> masteryEntries = new Dictionary<string, RecipeMasteryEntry>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (allRecipes == null || allRecipes.Count == 0)
            {
                allRecipes = new List<RecipeSO>(Resources.LoadAll<RecipeSO>("Recipes"));
            }
            LoadUnlockedRecipes();
            GameEvents.OnLevelUp += OnPlayerLevelUp;
            GameEvents.OnRecipeMasteryUpgraded += OnRecipeMasteryUpgradedCallback;
        }

        private void OnDestroy()
        {
            GameEvents.OnLevelUp -= OnPlayerLevelUp;
            GameEvents.OnRecipeMasteryUpgraded -= OnRecipeMasteryUpgradedCallback;
        }

        private void OnRecipeMasteryUpgradedCallback(string recipeID, int stars)
        {
            EvaluateMasteryUnlocks();
        }

        private void LoadUnlockedRecipes()
        {
            unlockedRecipeIDs.Clear();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                if (save.unlockedRecipes != null && save.unlockedRecipes.Count > 0)
                {
                    foreach (var id in save.unlockedRecipes)
                    {
                        if (string.IsNullOrEmpty(id)) continue;
                        string cleanId = id.Trim();
                        // Normalizar IDs legacy (ej. "burger" -> "rec_burger")
                        if (!cleanId.StartsWith("rec_"))
                        {
                            string candidate = "rec_" + cleanId;
                            if (allRecipes.Exists(r => r != null && r.recipeID == candidate))
                            {
                                cleanId = candidate;
                            }
                        }
                        if (allRecipes.Exists(r => r != null && r.recipeID == cleanId))
                        {
                            unlockedRecipeIDs.Add(cleanId);
                        }
                    }
                }
            }

            // Si no hay ninguna receta válida desbloqueada o faltan las iniciales, desbloquear recetas de nivel 1
            if (unlockedRecipeIDs.Count == 0)
            {
                foreach (var recipe in allRecipes)
                {
                    if (recipe != null && CanUnlockRecipe(recipe, out _))
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                    }
                }
            }

            // Garantizar siempre el plato canónico chileno "Completo Italiano" si existe
            if (allRecipes.Exists(r => r != null && r.recipeID == "rec_completo_italiano"))
            {
                unlockedRecipeIDs.Add("rec_completo_italiano");
            }

            SyncToSave();
        }

        /// <summary>
        /// Evalúa si una receta cumple todas las condiciones para desbloquearse (nivel + maestría).
        /// </summary>
        public bool CanUnlockRecipe(RecipeSO recipe, out string reason)
        {
            reason = string.Empty;
            if (recipe == null)
            {
                reason = "Receta no especificada.";
                return false;
            }

            // 1. Requisito de Nivel del Chef
            int currentLevel = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : 1;
            if (currentLevel < recipe.unlockLevel)
            {
                reason = $"Requiere Nivel {recipe.unlockLevel} de Chef (Nivel actual: {currentLevel}).";
                return false;
            }

            // 2. Requisito de Dominio de Receta Prerrequisito
            if (!string.IsNullOrEmpty(recipe.requiredMasteryRecipeID) && recipe.requiredMasteryStars > 0)
            {
                int currentStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetStars(recipe.requiredMasteryRecipeID) : 0;
                if (currentStars < recipe.requiredMasteryStars)
                {
                    RecipeSO prereqRecipe = GetRecipeByID(recipe.requiredMasteryRecipeID);
                    string prereqName = prereqRecipe != null ? prereqRecipe.recipeName : recipe.requiredMasteryRecipeID;
                    reason = $"Requiere dominar '{prereqName}' con {recipe.requiredMasteryStars}★ (Tienes {currentStars}★).";
                    return false;
                }
            }

            // 3. Requisito de Estrellas Totales Acumuladas
            if (recipe.requiredTotalMasteryStars > 0)
            {
                int totalStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTotalMasteryStars() : 0;
                if (totalStars < recipe.requiredTotalMasteryStars)
                {
                    reason = $"Requiere {recipe.requiredTotalMasteryStars} estrellas de maestría culinaria acumuladas (Tienes {totalStars}).";
                    return false;
                }
            }

            return true;
        }

        public void EvaluateMasteryUnlocks()
        {
            bool anyUnlocked = false;
            foreach (var recipe in allRecipes)
            {
                if (recipe != null && !unlockedRecipeIDs.Contains(recipe.recipeID))
                {
                    if (CanUnlockRecipe(recipe, out _))
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                        anyUnlocked = true;
                        Debug.Log($"[RecipeManager] ¡Nueva receta desbloqueada por maestría culinaria: {recipe.recipeName}!");
                        VillaDelChef.UI.FloatingTextManager.Instance?.Show(
                            $"📖 ¡Nueva Receta Desbloqueada!\n{recipe.recipeName}",
                            Vector3.up * 1.8f,
                            new Color(0.4f, 0.9f, 1f)
                        );
                    }
                }
            }

            if (anyUnlocked)
            {
                SyncToSave();
            }
        }

        private readonly Dictionary<string, int> sessionMastery = new Dictionary<string, int>();

        public int GetCompletedBatches(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            var entries = SaveManager.Instance?.CurrentSave?.recipeMastery;
            if (entries != null) return entries.Find(e => e != null && e.recipeID == recipeID)?.completedBatches ?? 0;
            return sessionMastery.TryGetValue(recipeID, out int count) ? count : 0;
        }

        public void RecordKitchenBatch(Cooking.DishInstance dish)
        {
            if (dish == null || dish.recipeData == null || dish.kitchenMasteryCredited || !dish.isCooked) return;
            dish.kitchenMasteryCredited = true;
            string id = dish.recipeData.recipeID;
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                if (save.recipeMastery == null) save.recipeMastery = new List<RecipeMasteryEntry>();
                var entry = save.recipeMastery.Find(e => e != null && e.recipeID == id);
                if (entry == null) { entry = new RecipeMasteryEntry { recipeID = id }; save.recipeMastery.Add(entry); }
                entry.completedBatches++;
                entry.preparationCount++;
                SaveManager.Instance.MarkDirty();
            }
            else sessionMastery[id] = GetCompletedBatches(id) + 1;

            if (RecipeMasteryManager.Instance != null)
            {
                RecipeMasteryManager.Instance.RecordDishPrepared(id);
            }
        }

        // Métodos de compatibilidad y delegación directa al RecipeMasteryManager
        public int GetPreparationCount(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipeID) : GetCompletedBatches(recipeID);
        public int GetMasteryStars(string recipeID)
        {
            if (RecipeMasteryManager.Instance != null)
            {
                int s = RecipeMasteryManager.Instance.GetStars(recipeID);
                if (s > 0) return s;
            }
            return Cooking.CookingRules.MasteryStars(GetCompletedBatches(recipeID));
        }
        public float GetMasteryTipBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTipBonusMultiplier(recipeID) : 0f;
        public float GetMasteryGoldBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetCoinBonusMultiplier(recipeID) : 0f;

        public RecipeSO GetRecipeByID(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return null;
            return allRecipes.Find(r => r != null && r.recipeID == recipeID) ?? Resources.Load<RecipeSO>($"Recipes/{recipeID}");
        }

        private void OnPlayerLevelUp(int newLevel)
        {
            bool anyUnlocked = false;
            foreach (var recipe in allRecipes)
            {
                if (recipe != null && !unlockedRecipeIDs.Contains(recipe.recipeID))
                {
                    // No saltar requisitos de maestría: validar todas las condiciones
                    if (CanUnlockRecipe(recipe, out _))
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                        anyUnlocked = true;
                        Debug.Log($"[RecipeManager] Nueva receta desbloqueada por nivel {newLevel}: {recipe.recipeName}!");
                    }
                }
            }

            if (anyUnlocked)
            {
                SyncToSave();
            }
        }

        public bool IsRecipeUnlocked(string recipeID)
        {
            return unlockedRecipeIDs.Contains(recipeID);
        }

        public void UnlockRecipe(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return;
            if (!unlockedRecipeIDs.Contains(recipeID))
            {
                unlockedRecipeIDs.Add(recipeID);
                Debug.Log($"[RecipeManager] Receta desbloqueada manualmente: {recipeID}");
                SyncToSave();
            }
        }

        public List<RecipeSO> GetRecipesForStation(StationType stationType)
        {
            List<RecipeSO> list = new List<RecipeSO>();
            foreach (var recipe in allRecipes)
            {
                if (recipe != null && recipe.requiredStation == stationType && IsRecipeUnlocked(recipe.recipeID))
                {
                    list.Add(recipe);
                }
            }
            return list;
        }

        public List<RecipeSO> GetAvailableMenuRecipes()
        {
            List<RecipeSO> unlocked = new List<RecipeSO>();
            foreach (var r in allRecipes)
            {
                if (r != null && IsRecipeUnlocked(r.recipeID))
                {
                    unlocked.Add(r);
                }
            }
            return unlocked;
        }

        public RecipeSO GetRandomUnlockedRecipe()
        {
            List<RecipeSO> unlocked = GetAvailableMenuRecipes();
            if (unlocked.Count > 0)
            {
                return unlocked[Random.Range(0, unlocked.Count)];
            }
            return allRecipes.Count > 0 ? allRecipes[0] : null;
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.unlockedRecipes = new List<string>(unlockedRecipeIDs);
                SaveManager.Instance.MarkDirty();
            }
        }
    }
}
