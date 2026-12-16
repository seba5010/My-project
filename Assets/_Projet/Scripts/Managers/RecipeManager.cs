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
                ClearRecentTableOrders();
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
                    if (recipe != null && !recipe.hiddenInV1 && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && CanUnlockRecipe(recipe, out _) && recipe.unlockLevel <= 1)
                    {
                        unlockedRecipeIDs.Add(recipe.recipeID);
                    }
                }
                SyncToSave();
            }
            // Solo recetas automáticas; no saltar maestría ni revelar secretos al cargar.
            foreach (var recipe in allRecipes)
                if (recipe != null && !recipe.hiddenInV1 && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && CanUnlockRecipe(recipe, out _))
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
                if (recipe != null && !recipe.hiddenInV1 && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && !unlockedRecipeIDs.Contains(recipe.recipeID))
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
                if (recipe != null && !recipe.hiddenInV1 && recipe.discoveryMode == RecipeDiscoveryMode.Automatico && !unlockedRecipeIDs.Contains(recipe.recipeID))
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

        // Recetario V1 (VDC-L3-09): las recetas ocultas no se desbloquean solas ni entran en pedidos.
        // Las partidas que ya las tenían desbloqueadas las conservan en el guardado.
        public static bool IsHiddenInV1(RecipeSO recipe) => recipe != null && recipe.hiddenInV1;

        public static List<RecipeSO> ExcludeHiddenInV1(IEnumerable<RecipeSO> recipes)
        {
            var list = new List<RecipeSO>();
            if (recipes == null) return list;
            foreach (var recipe in recipes)
                if (recipe != null && !recipe.hiddenInV1) list.Add(recipe);
            return list;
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
            if (recipe == null || recipe.hiddenInV1 || string.IsNullOrEmpty(recipe.recipeID) || recipe.outputIngredient != null || !IsRecipeUnlocked(recipe.recipeID)) return false;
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

        #region Table Cohesion & Rotation State
        private readonly List<string> recentTableOrderIDs = new List<string>();
        private const int MAX_RECENT_TABLE_ORDERS = 5;

        public void RecordTableOrder(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return;
            recentTableOrderIDs.Remove(recipeID);
            recentTableOrderIDs.Insert(0, recipeID);
            if (recentTableOrderIDs.Count > MAX_RECENT_TABLE_ORDERS)
            {
                recentTableOrderIDs.RemoveAt(recentTableOrderIDs.Count - 1);
            }
        }

        public void ClearRecentTableOrders()
        {
            recentTableOrderIDs.Clear();
        }

        public IReadOnlyList<string> RecentTableOrderIDs => recentTableOrderIDs;

        private static bool IsOnceMealRecipe(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;
            string lower = recipeID.ToLowerInvariant();
            return lower.Contains("completo") ||
                   lower.Contains("churrasco") ||
                   lower.Contains("sopaipilla") ||
                   lower.Contains("empanada") ||
                   lower.Contains("pan_amasado") ||
                   lower.Contains("hallulla") ||
                   lower.Contains("dobladita") ||
                   lower.Contains("ave_palta") ||
                   lower.Contains("mote_huesillo") ||
                   lower.Contains("queque") ||
                   lower.Contains("kuchen") ||
                   lower.Contains("leche_asada") ||
                   lower.Contains("te") ||
                   lower.Contains("cafe");
        }

        private static bool IsBreakfastRecipe(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;
            string lower = recipeID.ToLowerInvariant();
            return lower.Contains("pan_amasado") ||
                   lower.Contains("hallulla") ||
                   lower.Contains("dobladita") ||
                   lower.Contains("ave_palta") ||
                   lower.Contains("huevo_frito") ||
                   lower.Contains("te") ||
                   lower.Contains("cafe");
        }
        #endregion

        public static float BandDemand(RecipeSO recipe, MealTimeInterval interval, ICollection<string> recommended)
        {
            float weight = 1.0f;

            // --- FACTOR A: CATEGORIA Y FRANJA HORARIA ---
            switch (interval)
            {
                case MealTimeInterval.Almuerzo:
                case MealTimeInterval.Cena:
                    if (recipe.category == RecipeCategory.PlatoPrincipal)
                    {
                        weight *= 4.0f;
                    }
                    else if (recipe.category == RecipeCategory.Postre)
                    {
                        weight *= 0.05f; // Postres fuertemente despriorizados como plato unico de almuerzo/cena
                    }
                    else if (recipe.category == RecipeCategory.Acompanamiento)
                    {
                        weight *= 1.2f;
                    }
                    else if (recipe.category == RecipeCategory.Bebida)
                    {
                        weight *= 0.8f;
                    }
                    break;

                case MealTimeInterval.Once:
                    if (recipe.category == RecipeCategory.Postre)
                    {
                        weight *= 3.0f;
                    }
                    else if (recipe.category == RecipeCategory.Bebida)
                    {
                        weight *= 2.0f;
                    }
                    else if (recipe.category == RecipeCategory.PlatoPrincipal)
                    {
                        if (IsOnceMealRecipe(recipe.recipeID))
                        {
                            weight *= 3.5f;
                        }
                        else
                        {
                            weight *= 0.35f;
                        }
                    }
                    break;

                case MealTimeInterval.Desayuno:
                    if (IsBreakfastRecipe(recipe.recipeID))
                    {
                        weight *= 4.0f;
                    }
                    else if (recipe.category == RecipeCategory.PlatoPrincipal)
                    {
                        weight *= 0.3f;
                    }
                    else if (recipe.category == RecipeCategory.Postre)
                    {
                        weight *= 0.6f;
                    }
                    break;

                case MealTimeInterval.Prealmuerzo:
                    if (recipe.category == RecipeCategory.PlatoPrincipal || IsOnceMealRecipe(recipe.recipeID))
                    {
                        weight *= 2.5f;
                    }
                    else if (recipe.category == RecipeCategory.Postre)
                    {
                        weight *= 0.2f;
                    }
                    break;

                default:
                    if (recipe.category == RecipeCategory.PlatoPrincipal)
                    {
                        weight *= 2.5f;
                    }
                    break;
            }

            // --- FACTOR B: RECOMENDADOS DEL RELOJ Y ESPECIALES DEL DIA ---
            if (recommended != null && recommended.Contains(recipe.recipeID))
            {
                weight += 2.0f;
            }
            return weight;
        }

        public RecipeSO ChooseOrderRecipe(IList<RecipeSO> candidates, RecipeSO tableCompanionDish = null, bool isNewTableLead = false)
        {
            if (candidates == null || candidates.Count == 0) return null;
            var clock = WorldClockManager.Instance;
            clock?.EnsureDailyMenuSpecials();
            var recommended = clock != null ? clock.GetRecommendedRecipesForCurrentInterval() : null;
            MealTimeInterval interval = clock != null ? clock.CurrentInterval : MealTimeInterval.Almuerzo;

            // 1. Si hay un companero de mesa y pidio un plato disponible entre los candidatos:
            // Dar alta probabilidad (35%) de pedir exactamente lo mismo ("Dos pizzas", "Dos cazuelas")
            if (tableCompanionDish != null && IsRecipeOrderable(tableCompanionDish))
            {
                foreach (var r in candidates)
                {
                    if (r != null && r.recipeID == tableCompanionDish.recipeID)
                    {
                        if (Random.value < 0.35f)
                        {
                            return r;
                        }
                        break;
                    }
                }
            }

            var valid = new List<RecipeSO>();
            var weights = new List<float>();
            var ids = new HashSet<string>();
            float total = 0f;

            foreach (var recipe in candidates)
            {
                if (recipe == null || !IsRecipeOrderable(recipe) || !ids.Add(recipe.recipeID)) continue;

                float weight = BandDemand(recipe, interval, recommended);
                if (clock != null && clock.IsDailySpecial(recipe.recipeID))
                {
                    weight += 2.5f;
                }

                // --- FACTOR C: ARMONIZACION DE MESA ("Pedidos en Conjunto") ---
                if (tableCompanionDish != null)
                {
                    if (tableCompanionDish.category == RecipeCategory.PlatoPrincipal)
                    {
                        if (recipe.category == RecipeCategory.PlatoPrincipal)
                        {
                            weight *= 4.0f;
                        }
                        else if (recipe.category == RecipeCategory.Postre)
                        {
                            weight *= 0.01f; // Practicamente anulado para no pedir queque/chocolate al lado de pizza/cazuela
                        }
                    }
                    else if (tableCompanionDish.category == RecipeCategory.Postre)
                    {
                        if (recipe.category == RecipeCategory.Postre)
                        {
                            weight *= 3.5f;
                        }
                        else if (recipe.category == RecipeCategory.Bebida)
                        {
                            weight *= 2.5f;
                        }
                        else if (recipe.category == RecipeCategory.PlatoPrincipal)
                        {
                            if (IsOnceMealRecipe(recipe.recipeID))
                            {
                                weight *= 1.5f;
                            }
                            else
                            {
                                weight *= 0.05f;
                            }
                        }
                    }
                }

                // --- FACTOR D: ROTACION ENTRE MESAS ("Que Vaya Variando") ---
                if (tableCompanionDish == null || isNewTableLead)
                {
                    if (recentTableOrderIDs.Count > 0 && recipe.recipeID == recentTableOrderIDs[0])
                    {
                        weight *= 0.30f; // Penalizar el plato de la mesa inmediatamente anterior
                    }
                    else if (recentTableOrderIDs.Count > 1 && recipe.recipeID == recentTableOrderIDs[1])
                    {
                        weight *= 0.60f; // Penalizar el plato de hace 2 mesas
                    }
                }

                weight = Mathf.Max(0.001f, weight);
                valid.Add(recipe);
                weights.Add(weight);
                total += weight;
            }

            if (valid.Count == 0) return null;
            if (valid.Count == 1) return valid[0];

            if (total <= 0.0001f)
            {
                return valid[Random.Range(0, valid.Count)];
            }

            float pick = Random.value * total;
            for (int i = 0; i < valid.Count; i++)
            {
                pick -= weights[i];
                if (pick <= 0f) return valid[i];
            }
            return valid[valid.Count - 1];
        }

        public RecipeSO GetRandomUnlockedRecipe(RecipeSO tableCompanionDish = null, bool isNewTableLead = false)
        {
            return ChooseOrderRecipe(GetAvailableMenuRecipes(), tableCompanionDish, isNewTableLead);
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

