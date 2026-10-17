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

        private void OnPlayerLevelUp(int newLevel)
        {
            foreach (var recipe in allRecipes)
            {
                if (recipe != null && recipe.unlockLevel <= newLevel && !unlockedRecipeIDs.Contains(recipe.recipeID))
                {
                    unlockedRecipeIDs.Add(recipe.recipeID);
                    Debug.Log($"[RecipeManager] New recipe unlocked: {recipe.recipeName}!");
                }
            }
            SyncToSave();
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
                SaveManager.Instance.MarkDirty();
            }
            else sessionMastery[id] = GetCompletedBatches(id) + 1;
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

        public RecipeSO GetRandomUnlockedRecipe()
        {
            List<RecipeSO> unlocked = new List<RecipeSO>();
            foreach (var r in allRecipes)
            {
                if (r != null && r.outputIngredient==null && IsRecipeUnlocked(r.recipeID))
                {
                    unlocked.Add(r);
                }
            }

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

