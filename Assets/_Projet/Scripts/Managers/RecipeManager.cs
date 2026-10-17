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
            if(allRecipes==null)allRecipes=new List<RecipeSO>();
            foreach(var r in Resources.LoadAll<RecipeSO>("Recipes"))
                if(r!=null&&!allRecipes.Exists(old=>old!=null&&old.recipeID==r.recipeID))allRecipes.Add(r);
            LoadUnlockedRecipes();
            GameEvents.OnLevelUp += OnPlayerLevelUp;
        }

        private void OnDestroy()
        {
            GameEvents.OnLevelUp -= OnPlayerLevelUp;
        }

        private void LoadUnlockedRecipes()
        {
            unlockedRecipeIDs.Clear();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null && SaveManager.Instance.CurrentSave.unlockedRecipes.Count > 0)
            {
                foreach (var id in SaveManager.Instance.CurrentSave.unlockedRecipes)
                {
                    unlockedRecipeIDs.Add(id);
                }
            }
            else
            {
                // Unlock level 1 recipes initially
                foreach (var recipe in allRecipes)
                {
                    if (recipe != null && recipe.unlockLevel <= 1)
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                    }
                }
                SyncToSave();
            }
            int level=Progression.ProgressionManager.Instance!=null?Progression.ProgressionManager.Instance.CurrentLevel:SaveManager.Instance?.CurrentSave?.level??1;
            foreach(var recipe in allRecipes)if(recipe!=null&&recipe.unlockLevel<=level)unlockedRecipeIDs.Add(recipe.recipeID);
            SyncToSave();
        }

        public bool CanUnlockRecipe(RecipeSO recipe, out string reason)
        {
            reason = string.Empty;
            if (recipe == null) return false;

            int currentLevel = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : (SaveManager.Instance?.CurrentSave?.level ?? 1);
            if (currentLevel < recipe.unlockLevel)
            {
                reason = $"Requiere Nivel {recipe.unlockLevel} (Nivel actual: {currentLevel}).";
                return false;
            }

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

        private void OnPlayerLevelUp(int newLevel)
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
                        Debug.Log($"[RecipeManager] New recipe unlocked: {recipe.recipeName}!");
                    }
                }
            }
            if (anyUnlocked) SyncToSave();
        }

        private readonly Dictionary<string, int> sessionMastery = new Dictionary<string, int>();
        public int GetCompletedBatches(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            var entries = SaveManager.Instance?.CurrentSave?.recipeMastery;
            if (entries != null) return entries.Find(e => e != null && e.recipeID == recipeID)?.completedBatches ?? 0;
            return sessionMastery.TryGetValue(recipeID, out int count) ? count : 0;
        }
        public int GetMasteryStars(string recipeID) => Cooking.CookingRules.MasteryStars(GetCompletedBatches(recipeID));
        public void RecordKitchenBatch(Cooking.DishInstance dish)
        {
            if (dish == null || dish.recipeData == null || dish.kitchenMasteryCredited || !dish.isCooked) return;
            dish.kitchenMasteryCredited = true;
            RecordProductionBatch(dish.recipeData.recipeID);
        }
        public void RecordProductionBatch(string id)
        {
            if(string.IsNullOrEmpty(id))return;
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

        public int GetPreparationCount(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipeID) : GetCompletedBatches(recipeID);
        public float GetMasteryTipBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTipBonusMultiplier(recipeID) : 0f;
        public float GetMasteryGoldBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetCoinBonusMultiplier(recipeID) : 0f;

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
            if (anyUnlocked) SyncToSave();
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
                Debug.Log($"[RecipeManager] Receta desbloqueada: {recipeID}");
                SyncToSave();
            }
        }

        public List<RecipeSO> GetRecipesForStation(StationType stationType)
        {
            List<RecipeSO> list = new List<RecipeSO>();
            foreach (var recipe in allRecipes)
            {
                if (recipe != null && Cooking.ProductionProfiles.CanCook(stationType,recipe.requiredStation) && IsRecipeUnlocked(recipe.recipeID))
                {
                    list.Add(recipe);
                }
            }
            return list;
        }

        public RecipeSO GetRecipeByID(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return null;
            return allRecipes.Find(r => r != null && r.recipeID == recipeID) ?? Resources.Load<RecipeSO>($"Recipes/{recipeID}");
        }

        public List<RecipeSO> GetAvailableMenuRecipes()
        {
            List<RecipeSO> list = new List<RecipeSO>();
            foreach (var r in allRecipes)
            {
                if (r != null && r.outputIngredient == null && IsRecipeUnlocked(r.recipeID))
                {
                    list.Add(r);
                }
            }
            return list;
        }

        public RecipeSO GetRandomUnlockedRecipe()
        {
            List<RecipeSO> unlocked = GetAvailableMenuRecipes();
            if (unlocked.Count > 0)
            {
                return unlocked[Random.Range(0, unlocked.Count)];
            }
            return null;
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.unlockedRecipes = new List<string>(unlockedRecipeIDs);
            }
        }
    }
}

