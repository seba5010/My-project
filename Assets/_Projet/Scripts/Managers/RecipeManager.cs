using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class RecipeManager : MonoBehaviour
    {
        private static RecipeManager _instance;
        public static RecipeManager Instance
        {
            get
            {
                if (_instance == null) _instance = UnityEngine.Object.FindAnyObjectByType<RecipeManager>();
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Recipe Database")]
        public List<RecipeSO> allRecipes = new List<RecipeSO>();
        public bool IsInitialized { get; private set; }

        private HashSet<string> unlockedRecipeIDs = new HashSet<string>();

        private void Awake()
        {
            // Usar el campo privado: el getter de Instance hace FindAnyObjectByType
            // y puede asignar este mismo componente antes de que Awake se ejecute.
            // Eso hacía que el manager se considerara duplicado y destruyera
            // el GameObject compartido "--- GAME SYSTEMS ---".
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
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
            IsInitialized = true;
            GameEvents.OnLevelUp += OnPlayerLevelUp;
        }

        private void OnDestroy()
        {
            GameEvents.OnLevelUp -= OnPlayerLevelUp;
            if (_instance == this) _instance = null;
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
                    if (recipe != null && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && CanUnlockRecipe(recipe, out _) && recipe.unlockLevel <= 1)
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                    }
                }
                SyncToSave();
            }
            // Solo recetas automáticas; no saltar maestría ni revelar secretos al cargar.
            foreach (var recipe in allRecipes)
                if (recipe != null && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && CanUnlockRecipe(recipe, out _))
                    unlockedRecipeIDs.Add(recipe.recipeID);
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
                if (recipe != null && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && !unlockedRecipeIDs.Contains(recipe.recipeID))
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
                if (recipe != null && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && !unlockedRecipeIDs.Contains(recipe.recipeID))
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
                if (IsRecipeOrderable(r))
                {
                    list.Add(r);
                }
            }
            return list;
        }

        // Order eligibility differs from CanCook: occupied equipment and missing ingredients
        // do not remove a recipe that the player can prepare or buy supplies for later.
        public bool IsRecipeOrderable(RecipeSO recipe, bool includePreparedCounter = true)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID) || recipe.outputIngredient != null || !IsRecipeUnlocked(recipe.recipeID)) return false;
            var counter = DeliveryCounter.Instance;
            if (includePreparedCounter && counter != null && counter.isActiveAndEnabled && counter.readyDishes != null)
                foreach (var dish in counter.readyDishes)
                    if (dish != null && dish.isCooked && !dish.isReserved && dish.recipeData != null && dish.recipeData.recipeID == recipe.recipeID) return true;

            foreach (var station in CookingStation.allActiveStations)
                if (station != null && station.isActiveAndEnabled && !station.AwaitingSurface && ProductionProfiles.CanCook(station.stationType, recipe.requiredStation)) return true;

            // Craft appliances produce their authored resultDish, not every RecipeSO whose
            // station enum resembles theirs. A microwave alone cannot produce a fresh meal.
            if (ApplianceWorkstation.Active.Count == 0) return false;
            var manager = CraftingManager.Instance;
            IEnumerable<CraftingRecipeSO> crafts = manager != null ? manager.allCraftRecipes : Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            if (crafts == null) return false;
            int level = Progression.ProgressionManager.Instance != null ? Progression.ProgressionManager.Instance.CurrentLevel : SaveManager.Instance?.CurrentSave?.level ?? 1;
            foreach (var craft in crafts)
            {
                if (craft == null || !craft.availableInRecipeBook || craft.outputKind != CraftOutputKind.PreparedDish ||
                    craft.resultDish == null || craft.resultDish.recipeID != recipe.recipeID || craft.requiredPlayerLevel > level || !ProductionRecipeValidation.Valid(craft)) continue;
                foreach (var appliance in ApplianceWorkstation.Active)
                    if (appliance != null && appliance.isActiveAndEnabled && appliance.Object != null && appliance.Object.isActiveAndEnabled && !appliance.Object.AwaitingSurface &&
                        (appliance.Craft == null || appliance.Craft.isActiveAndEnabled) && appliance.AcceptsCraft(craft)) return true;
            }
            return false;
        }

        public RecipeSO ChooseOrderRecipe(IList<RecipeSO> candidates)
        {
            if (candidates == null) return null;
            var clock = WorldClockManager.Instance;
            clock?.EnsureDailyMenuSpecials();
            var recommended = clock != null ? clock.GetRecommendedRecipesForCurrentInterval() : null;
            var valid = new List<RecipeSO>(); var weights = new List<float>(); var ids = new HashSet<string>();
            float total = 0f;
            foreach (var recipe in candidates)
            {
                if (!IsRecipeOrderable(recipe) || !ids.Add(recipe.recipeID)) continue;
                float weight = 1f;
                if (recommended != null && recommended.Contains(recipe.recipeID)) weight += 1f;
                if (clock != null && clock.CurrentInterval == MealTimeInterval.Almuerzo && clock.IsDailySpecial(recipe.recipeID)) weight += 1f;
                valid.Add(recipe); weights.Add(weight); total += weight;
            }
            if (valid.Count == 0) return null;
            float pick = Random.value * total;
            for (int i = 0; i < valid.Count; i++) { pick -= weights[i]; if (pick < 0f) return valid[i]; }
            return valid[valid.Count - 1];
        }

        public RecipeSO GetRandomUnlockedRecipe()
        {
            return ChooseOrderRecipe(GetAvailableMenuRecipes());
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

