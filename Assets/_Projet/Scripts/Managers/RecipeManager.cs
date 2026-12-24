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
        private SaveManager boundSaveManager;

        // Cache de elegibilidad por frame (solo en PlayMode). Evita repetir el recorrido
        // recursivo de ingredientes/estaciones cuando se evalúan muchas recetas por pedido.
        private int _orderableCacheFrame = -1;
        private readonly Dictionary<string, bool> _ingredientsObtainableCache = new Dictionary<string, bool>();
        private readonly Dictionary<string, bool> _stationAvailableCache = new Dictionary<string, bool>();

        private void InvalidateOrderableCache()
        {
            _orderableCacheFrame = -1;
            _ingredientsObtainableCache.Clear();
            _stationAvailableCache.Clear();
        }

        private void HandleInventoryUpdated(string itemID, int count)
        {
            InvalidateOrderableCache();
        }

        private bool CanUseOrderableCache()
        {
            return Application.isPlaying;
        }

        private void EnsureOrderableCacheFrame()
        {
            if (!CanUseOrderableCache()) return;
            int frame = Time.frameCount;
            if (_orderableCacheFrame == frame) return;
            _orderableCacheFrame = frame;
            _ingredientsObtainableCache.Clear();
            _stationAvailableCache.Clear();
        }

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
                GameEvents.OnLevelUp -= OnPlayerLevelUp;
                GameEvents.OnLevelUp += OnPlayerLevelUp;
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
            BindSaveManager();
            GameEvents.OnLevelUp -= OnPlayerLevelUp;
            GameEvents.OnLevelUp += OnPlayerLevelUp;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            GameEvents.OnLevelUp -= OnPlayerLevelUp;
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            if (_instance == this) _instance = null;
        }

        private static SaveManager ResolveSaveManager()
        {
            SaveManager manager = SaveManager.ExistingInstance;
            if (manager == null) manager = SaveManager.Instance;
            return manager;
        }

        private void BindSaveManager()
        {
            UnbindSaveManager();
            boundSaveManager = ResolveSaveManager();
            if (boundSaveManager != null) boundSaveManager.OnLoadGame += HandleSaveLoaded;
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null) boundSaveManager.OnLoadGame -= HandleSaveLoaded;
            boundSaveManager = null;
        }

        private void HandleSaveLoaded(SaveData save)
        {
            if (!IsInitialized) return;
            // OnLoadGame no garantiza que maestría ya haya recibido esta partida.
            RecipeMasteryManager.Instance.HydrateRecords(save);
            LoadUnlockedRecipes();
        }

        /// <summary>
        /// R8/QG-13: el orden de Start entre RecipeManager y ProgressionManager no está
        /// garantizado. Se toma el mayor nivel entre el guardado y ProgressionManager,
        /// igual que QuestManager.GetPlayerLevel.
        /// </summary>
        private static int GetEffectivePlayerLevel()
        {
            int level = 1;
            SaveManager saveManager = ResolveSaveManager();
            SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            if (save != null) level = Mathf.Max(level, save.level);
            if (Progression.ProgressionManager.Instance != null)
                level = Mathf.Max(level, Progression.ProgressionManager.Instance.CurrentLevel);
            return level;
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
            InvalidateOrderableCache();
            IsInitialized = true;
        }

        public bool CanUnlockRecipe(RecipeSO recipe, out string reason)
        {
            reason = string.Empty;
            if (recipe == null) return false;

            int currentLevel = GetEffectivePlayerLevel();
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
            if (anyUnlocked)
            {
                SyncToSave();
                InvalidateOrderableCache();
                NotifyRecipeCatalogChanged();
            }
        }

        private readonly Dictionary<string, int> sessionMastery = new Dictionary<string, int>();
        public int GetCompletedBatches(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            var entries = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.recipeMastery : null);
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
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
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
            GameEvents.TriggerProductionBatchRecorded(id);
        }

        public int GetPreparationCount(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetServings(recipeID) : GetCompletedBatches(recipeID);
        public float GetMasteryTipBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTipBonusMultiplier(recipeID) : 0f;
        public float GetMasteryGoldBonusMultiplier(string recipeID) => RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetCoinBonusMultiplier(recipeID) : 0f;

        public void EvaluateMasteryUnlocks(bool announce = true)
        {
            if (!IsInitialized) return;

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
                        if (announce && VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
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
                InvalidateOrderableCache();
                NotifyRecipeCatalogChanged();
            }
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
                InvalidateOrderableCache();
                NotifyRecipeCatalogChanged();
            }
        }

        private static void NotifyRecipeCatalogChanged()
        {
            if (VillaDelChef.UI.RecipeMasteryUI.Instance != null && VillaDelChef.UI.RecipeMasteryUI.Instance.IsOpen)
            {
                VillaDelChef.UI.RecipeMasteryUI.Instance.RefreshUI();
            }
            if (VillaDelChef.UI.PhoneUIController.Instance != null)
            {
                VillaDelChef.UI.PhoneUIController.Instance.RefreshRecipeViewsIfOpen();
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
            return (allRecipes.Find(r => r != null && r.recipeID == recipeID) is var recipeSORef && recipeSORef != null ? recipeSORef : Resources.Load<RecipeSO>($"Recipes/{recipeID}"));
        }

        public List<RecipeSO> GetAvailableMenuRecipes()
        {
            List<RecipeSO> list = new List<RecipeSO>();
            HashSet<string> readyDishRecipeIDs = BuildReadyDishRecipeIDSet();
            foreach (var r in allRecipes)
            {
                if (IsRecipeOrderable(r, true, readyDishRecipeIDs))
                {
                    list.Add(r);
                }
            }
            return list;
        }

        // Order eligibility differs from CanCook: occupied equipment and missing ingredients
        // do not remove a recipe that the player can prepare or buy supplies for later,
        // as long as every required ingredient (or its intermediate chain) can be bought,
        // is already in inventory, or can be produced on an active station.
        public bool IsRecipeOrderable(RecipeSO recipe, bool includePreparedCounter = true)
        {
            return IsRecipeOrderable(recipe, includePreparedCounter, null);
        }

        private bool IsRecipeOrderable(RecipeSO recipe, bool includePreparedCounter, HashSet<string> readyDishRecipeIDs)
        {
            if (recipe == null || recipe.hiddenInV1 || string.IsNullOrEmpty(recipe.recipeID) || recipe.outputIngredient != null || !IsRecipeUnlocked(recipe.recipeID)) return false;
            if (includePreparedCounter && IsReadyDishAvailable(recipe.recipeID, readyDishRecipeIDs)) return true;
            if (!HasAvailableStationForCached(recipe)) return false;
            return AreIngredientsObtainableCached(recipe);
        }

        internal static bool IsReadyForOrder(DishInstance dish) =>
            dish != null && dish.isCooked && !dish.isReserved && dish.recipeData != null &&
            !string.IsNullOrEmpty(dish.recipeData.recipeID) && dish.IsSafeToServe();

        private static HashSet<string> BuildReadyDishRecipeIDSet()
        {
            var counter = DeliveryCounter.Instance;
            if (counter == null || !counter.isActiveAndEnabled || counter.readyDishes == null) return null;

            HashSet<string> ids = null;
            foreach (var dish in counter.readyDishes)
            {
                if (!IsReadyForOrder(dish)) continue;
                if (ids == null) ids = new HashSet<string>();
                ids.Add(dish.recipeData.recipeID);
            }
            return ids;
        }

        private static bool IsReadyDishAvailable(string recipeID, HashSet<string> readyDishRecipeIDs)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;
            if (readyDishRecipeIDs != null) return readyDishRecipeIDs.Contains(recipeID);

            var counter = DeliveryCounter.Instance;
            if (counter == null || !counter.isActiveAndEnabled || counter.readyDishes == null) return false;
            foreach (var dish in counter.readyDishes)
            {
                if (IsReadyForOrder(dish) && dish.recipeData.recipeID == recipeID) return true;
            }
            return false;
        }

        private bool HasAvailableStationForCached(RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) return HasAvailableStationFor(recipe);
            if (!CanUseOrderableCache()) return HasAvailableStationFor(recipe);

            EnsureOrderableCacheFrame();
            if (_stationAvailableCache.TryGetValue(recipe.recipeID, out bool cached)) return cached;

            bool available = HasAvailableStationFor(recipe);
            _stationAvailableCache[recipe.recipeID] = available;
            return available;
        }

        private bool AreIngredientsObtainableCached(RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) return AreIngredientsObtainable(recipe != null ? recipe.requiredIngredients : null, new HashSet<string>());
            if (!CanUseOrderableCache()) return AreIngredientsObtainable(recipe.requiredIngredients, new HashSet<string>());

            EnsureOrderableCacheFrame();
            if (_ingredientsObtainableCache.TryGetValue(recipe.recipeID, out bool cached)) return cached;

            bool obtainable = AreIngredientsObtainable(recipe.requiredIngredients, new HashSet<string>());
            _ingredientsObtainableCache[recipe.recipeID] = obtainable;
            return obtainable;
        }

        private bool AreIngredientsObtainable(IList<IngredientRequirement> requirements, HashSet<string> visitedIngredientIDs)
        {
            if (requirements == null || requirements.Count == 0) return true;
            foreach (var req in requirements)
            {
                if (req == null || req.ingredient == null || req.amount <= 0) continue;
                if (!CanObtainOrProduceIngredient(req.ingredient, req.amount, visitedIngredientIDs)) return false;
            }
            return true;
        }

        private bool CanObtainOrProduceIngredient(IngredientSO ingredient, int requiredAmount, HashSet<string> visitedIngredientIDs)
        {
            if (ingredient == null || string.IsNullOrEmpty(ingredient.ingredientID)) return false;
            if (ingredient.buyPrice > 0 && ingredient.preservationState != PreservationState.Descompuesto) return true;

            var inv = Inventory.InventoryManager.Instance;
            if (inv != null && inv.GetItemCount(ingredient.ingredientID) >= requiredAmount) return true;

            if (!visitedIngredientIDs.Add(ingredient.ingredientID)) return false;

            if (allRecipes != null)
            {
                foreach (var prep in allRecipes)
                {
                    if (prep == null || prep.hiddenInV1 || prep.outputIngredient == null) continue;
                    if (prep.outputIngredient.ingredientID != ingredient.ingredientID) continue;
                    if (!IsRecipeUnlocked(prep.recipeID) || !HasAvailableStationFor(prep)) continue;
                    if (AreIngredientsObtainable(prep.requiredIngredients, visitedIngredientIDs))
                    {
                        visitedIngredientIDs.Remove(ingredient.ingredientID);
                        return true;
                    }
                }
            }

            if (ApplianceWorkstation.Active.Count > 0)
            {
                var manager = CraftingManager.Instance;
                IEnumerable<CraftingRecipeSO> crafts = manager != null ? manager.allCraftRecipes : Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
                if (crafts != null)
                {
                    int level = GetEffectivePlayerLevel();
                    foreach (var craft in crafts)
                    {
                        if (craft == null || !craft.availableInRecipeBook || craft.outputKind != CraftOutputKind.Ingredient ||
                            craft.resultIngredient == null || craft.resultIngredient.ingredientID != ingredient.ingredientID ||
                            craft.requiredPlayerLevel > level || !ProductionRecipeValidation.Valid(craft)) continue;

                        bool hasAppliance = false;
                        foreach (var appliance in ApplianceWorkstation.Active)
                        {
                            if (appliance != null && appliance.isActiveAndEnabled && appliance.Object != null && appliance.Object.isActiveAndEnabled &&
                                !appliance.Object.AwaitingSurface && (appliance.Craft == null || appliance.Craft.isActiveAndEnabled) &&
                                appliance.AcceptsCraft(craft))
                            {
                                hasAppliance = true;
                                break;
                            }
                        }

                        if (hasAppliance && AreIngredientsObtainable(craft.requiredIngredients, visitedIngredientIDs))
                        {
                            visitedIngredientIDs.Remove(ingredient.ingredientID);
                            return true;
                        }
                    }
                }
            }

            visitedIngredientIDs.Remove(ingredient.ingredientID);
            return false;
        }

        /// <summary>
        /// True when an active cooking station or craft appliance can produce this recipe.
        /// Shared with IsRecipeOrderable so the recipe book hint and order filtering never
        /// diverge; Horno Industrial still covers Horno through ProductionProfiles.CanCook.
        /// </summary>
        public bool HasAvailableStationFor(RecipeSO recipe)
        {
            if (recipe == null) return false;
            foreach (var station in CookingStation.allActiveStations)
                if (station != null && station.isActiveAndEnabled && !station.AwaitingSurface && ProductionProfiles.CanCook(station.stationType, recipe.requiredStation)) return true;

            // Craft appliances produce their authored resultDish, not every RecipeSO whose
            // station enum resembles theirs. A microwave alone cannot produce a fresh meal.
            if (ApplianceWorkstation.Active.Count == 0) return false;
            if (ApplianceWorkstation.IsTablePreparation(recipe))
            {
                foreach (var appliance in ApplianceWorkstation.Active)
                    if (appliance != null && appliance.isActiveAndEnabled && appliance.Craft != null &&
                        appliance.Craft.isActiveAndEnabled && !appliance.Craft.AwaitingSurface &&
                        appliance.Craft.stationType == CraftingStationType.MesaAmasado) return true;
                return false;
            }
            var manager = CraftingManager.Instance;
            IEnumerable<CraftingRecipeSO> crafts = manager != null ? manager.allCraftRecipes : Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            if (crafts == null) return false;
            int level = GetEffectivePlayerLevel();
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

        // Coincidencia por token exacto del ID: "te" no debe marcar pastel/lentejas/mote/steak.
        private static bool HasIDToken(string lowerID, string token)
        {
            if (string.IsNullOrEmpty(lowerID) || string.IsNullOrEmpty(token)) return false;
            return ("_" + lowerID + "_").Contains("_" + token + "_");
        }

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
                   HasIDToken(lower, "te") ||
                   HasIDToken(lower, "cafe");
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
                   HasIDToken(lower, "te") ||
                   HasIDToken(lower, "cafe");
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
            if (clock != null) clock.EnsureDailyMenuSpecials();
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
                            weight *= 4.0f;
                        }
                        else if (recipe.category == RecipeCategory.Bebida)
                        {
                            weight *= 3.0f;
                        }
                        else if (recipe.category == RecipeCategory.PlatoPrincipal)
                        {
                            if (IsOnceMealRecipe(recipe.recipeID))
                            {
                                weight *= 1.5f;
                            }
                            else
                            {
                                weight *= 0.005f; // En mesa de once/postre, suprimir platos fuertes pesados (cazuela/guisos)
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

