using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Pantalla de experimentación culinaria en estación física.
    /// Mismo lenguaje visual de madera, pergamino, cintas y botones 9-slice de CookStationUI.
    /// </summary>
    public sealed partial class RecipeExperimentUI : MonoBehaviour
    {
        private static RecipeExperimentUI instance;
        public static RecipeExperimentUI Instance => instance;
        internal static bool IsVisible => instance != null && instance.isActiveAndEnabled;

        private const int MaxTrayUnits = 8;
        private const string ReducedMotionPrefKey = "VDC_ReducedMotion";

        private Component targetStationComponent;
        private CookStationUI returnTo;

        private readonly Dictionary<string, int> selected = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Dictionary<string, IngredientSO> allIngredients = new Dictionary<string, IngredientSO>(StringComparer.Ordinal);
        private readonly List<IngredientSO> availableIngredients = new List<IngredientSO>();
        private readonly List<RecipeSO> secretRecipes = new List<RecipeSO>();

        private RecipeSO selectedSecretRecipe;
        private CookingMethod selectedMethod = CookingMethod.Ninguno;
        private readonly List<CookingMethod> allowedMethods = new List<CookingMethod>();

        private bool built;
        private bool navigationDirty;
        private Button initialFocus;
        private string lastFeedbackMessage;

        private static readonly CookingMethod[] AllMethods =
        {
            CookingMethod.Ninguno,
            CookingMethod.Cocido,
            CookingMethod.Asado,
            CookingMethod.Frito,
            CookingMethod.Horneado
        };

        public static void Open() => OpenForStation(null);

        public static void OpenForStation(Component station)
        {
            if (instance != null)
            {
                instance.InitStation(station);
                instance.gameObject.SetActive(true);
                return;
            }

            var go = new GameObject("RecipeExperimentCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10000;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1350, 727);
            scaler.matchWidthOrHeight = 0.5f;

            var comp = go.AddComponent<RecipeExperimentUI>();
            comp.InitStation(station);
        }

        internal static void ReturnToCookbook(CookStationUI cookbook)
        {
            if (instance != null) instance.returnTo = cookbook;
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            LoadIngredientCatalog();
            EnsureBuilt();
        }

        private void OnEnable()
        {
            GameEvents.OnInventoryUpdated += HandleInventoryOrLevelChanged;
            GameEvents.OnLevelUp += HandleLevelChanged;
        }

        private void OnDisable()
        {
            GameEvents.OnInventoryUpdated -= HandleInventoryOrLevelChanged;
            GameEvents.OnLevelUp -= HandleLevelChanged;
            EscapeRouter.Unregister(this);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            if (instance == this) instance = null;
        }

        private void HandleInventoryOrLevelChanged(string _id, int _amount)
        {
            if (isActiveAndEnabled && built) RefreshAll(preserveScroll: true);
        }

        private void HandleLevelChanged(int _level)
        {
            if (isActiveAndEnabled && built) RefreshAll(preserveScroll: true);
        }

        private void LoadIngredientCatalog()
        {
            allIngredients.Clear();
            foreach (var ing in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if (ing != null && !string.IsNullOrEmpty(ing.ingredientID) && !allIngredients.ContainsKey(ing.ingredientID))
                    allIngredients.Add(ing.ingredientID, ing);
            }
        }

        public void InitStation(Component station)
        {
            EnsureBuilt();
            targetStationComponent = station;
            selected.Clear();
            lastFeedbackMessage = null;
            HideDiscoveryOverlay();
            ResolveAllowedMethods();
            BuildSecretRecipeList();
            SelectDefaultSecretRecipe();
            RefreshStationHeader();
            RefreshAll(preserveScroll: false);
            FitToSafeArea();
            EscapeRouter.Register(this, HandleBackAction);
        }

        private void HandleBackAction()
        {
            if (IsDiscoveryOverlayOpen())
            {
                HideDiscoveryOverlay();
                return;
            }
            Close();
        }

        public void Close()
        {
            UIInputFocusGuard.KitchenClosed();
            EscapeRouter.Unregister(this);
            gameObject.SetActive(false);
            if (instance == this) instance = null;
            if (returnTo != null)
            {
                if (targetStationComponent is CookingStation station && station != null)
                    returnTo.OpenForStation(station);
                else if (targetStationComponent is ApplianceWorkstation appliance && appliance != null)
                    returnTo.OpenForAppliance(appliance);
            }
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }

        private void Update()
        {
            if (UIInputFocusGuard.KitchenBackPressed)
            {
                HandleBackAction();
                return;
            }
            FitToSafeArea();
            TickAnimations();
        }

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null || artboard == null) return;
            if (navigationDirty)
            {
                Transform focusRoot = IsDiscoveryOverlayOpen() ? (Transform)discoveryRoot : artboard;
                string preferred = IsDiscoveryOverlayOpen() ? "BtnSeguirProbando" : "BtnTry";
                initialFocus = UIInputFocusGuard.BindKitchenButtons(focusRoot, preferred);
                navigationDirty = false;
            }
            var current = events.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy || !current.transform.IsChildOf(transform))
                initialFocus?.Select();
            else if (current.TryGetComponent<Button>(out var btn))
                UIInputFocusGuard.MoveKitchenFocus(btn);
        }

        private void ResolveAllowedMethods()
        {
            allowedMethods.Clear();
            foreach (var m in AllMethods)
            {
                if (targetStationComponent == null || RecipeExperimentService.IsTechniqueAllowedForStation(m, targetStationComponent, out _))
                    allowedMethods.Add(m);
            }
            if (allowedMethods.Count == 0)
                allowedMethods.Add(CookingMethod.Ninguno);
            if (!allowedMethods.Contains(selectedMethod))
                selectedMethod = allowedMethods[0];
        }

        private void BuildSecretRecipeList()
        {
            secretRecipes.Clear();
            var rm = RecipeManager.Instance;
            IEnumerable<RecipeSO> source = rm != null && rm.allRecipes != null && rm.allRecipes.Count > 0
                ? rm.allRecipes
                : Resources.LoadAll<RecipeSO>("Recipes");

            foreach (var r in source)
            {
                if (r == null || string.IsNullOrEmpty(r.recipeID) || r.outputIngredient != null || r.hiddenInV1)
                    continue;
                if (r.discoveryMode == RecipeDiscoveryMode.Automatico)
                    continue;
                secretRecipes.Add(r);
            }

            secretRecipes.Sort((a, b) =>
            {
                bool aStation = MatchesCurrentStation(a);
                bool bStation = MatchesCurrentStation(b);
                if (aStation != bStation) return bStation.CompareTo(aStation);
                bool aUnlocked = IsRecipeUnlocked(a);
                bool bUnlocked = IsRecipeUnlocked(b);
                if (aUnlocked != bUnlocked) return aUnlocked.CompareTo(bUnlocked);
                int lvl = Math.Max(1, a.unlockLevel).CompareTo(Math.Max(1, b.unlockLevel));
                return lvl != 0 ? lvl : string.CompareOrdinal(a.recipeID, b.recipeID);
            });
        }

        private void SelectDefaultSecretRecipe()
        {
            selectedSecretRecipe = null;
            for (int i = 0; i < secretRecipes.Count; i++)
            {
                var r = secretRecipes[i];
                if (!IsRecipeUnlocked(r) && MatchesCurrentStation(r) && r.discoveryMode != RecipeDiscoveryMode.Fragmentos)
                {
                    selectedSecretRecipe = r;
                    return;
                }
            }
            for (int i = 0; i < secretRecipes.Count; i++)
            {
                if (!IsRecipeUnlocked(secretRecipes[i]))
                {
                    selectedSecretRecipe = secretRecipes[i];
                    return;
                }
            }
            if (secretRecipes.Count > 0)
                selectedSecretRecipe = secretRecipes[0];
        }

        private bool MatchesCurrentStation(RecipeSO recipe)
        {
            if (recipe == null || targetStationComponent == null) return true;
            if (targetStationComponent is CookingStation cs)
                return ProductionProfiles.CanCook(cs.stationType, recipe.requiredStation);
            if (targetStationComponent is ApplianceWorkstation aw)
                return aw.Action == ProductionProfiles.ForCooking(recipe.requiredStation);
            return false;
        }

        private static bool IsRecipeUnlocked(RecipeSO recipe)
        {
            if (recipe == null) return false;
            return RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);
        }

        private static int GetPlayerLevel()
        {
            if (ProgressionManager.Instance != null) return ProgressionManager.Instance.CurrentLevel;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            return save != null ? Math.Max(1, save.level) : 1;
        }

        private static RecipeExperimentSaveEntry GetRecordFor(string recipeID)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || save.experimentRecords == null || string.IsNullOrEmpty(recipeID)) return null;
            var rec = save.experimentRecords.Find(x => x != null && x.recipeID == recipeID);
            rec?.EnsureLists();
            return rec;
        }

        private bool AreAllExperimentRecipesDiscovered()
        {
            bool anyExperimental = false;
            for (int i = 0; i < secretRecipes.Count; i++)
            {
                var r = secretRecipes[i];
                if (r.discoveryMode == RecipeDiscoveryMode.Experimentacion ||
                    r.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos)
                {
                    anyExperimental = true;
                    if (!IsRecipeUnlocked(r)) return false;
                }
            }
            return anyExperimental;
        }

        private int TotalTrayUnits()
        {
            int sum = 0;
            foreach (var v in selected.Values) sum += v;
            return sum;
        }

        public void AddIngredient(IngredientSO ingredient)
        {
            if (ingredient == null || string.IsNullOrEmpty(ingredient.ingredientID)) return;
            var inv = InventoryManager.Instance;
            if (inv == null) return;
            int stock = inv.GetItemCount(ingredient.ingredientID);
            int current = selected.TryGetValue(ingredient.ingredientID, out int n) ? n : 0;
            if (TotalTrayUnits() >= MaxTrayUnits || current >= stock) return;

            selected[ingredient.ingredientID] = current + 1;
            AudioManager.ExistingInstance?.PlayTouchPop();
            RefreshInteractiveState();
        }

        public void RemoveOneIngredient(string ingredientID)
        {
            if (string.IsNullOrEmpty(ingredientID)) return;
            if (!selected.TryGetValue(ingredientID, out int current) || current <= 0) return;
            if (current <= 1) selected.Remove(ingredientID);
            else selected[ingredientID] = current - 1;
            AudioManager.ExistingInstance?.PlayTouchPop();
            RefreshInteractiveState();
        }

        public void ClearTray()
        {
            if (selected.Count == 0) return;
            selected.Clear();
            AudioManager.ExistingInstance?.PlayButtonClick();
            RefreshInteractiveState();
        }

        public void SelectTechnique(CookingMethod method)
        {
            if (!allowedMethods.Contains(method)) return;
            selectedMethod = method;
            AudioManager.ExistingInstance?.PlayButtonClick();
            RefreshTechniquesView();
        }

        public void SelectSecretPage(RecipeSO recipe)
        {
            if (recipe == null) return;
            selectedSecretRecipe = recipe;
            AudioManager.ExistingInstance?.PlayButtonClick();
            RefreshAll(preserveScroll: true);
        }

        public void OpenShopFromEmptyPantry()
        {
            AudioManager.ExistingInstance?.PlayButtonClick();
            var phone = PhoneUIController.Instance;
            Close();
            if (phone != null)
            {
                if (!phone.BlocksWorldInput) phone.TogglePhone();
                phone.ShowShop();
            }
        }

        public void AttemptExperiment()
        {
            if (selectedSecretRecipe != null && selectedSecretRecipe.discoveryMode == RecipeDiscoveryMode.Fragmentos)
            {
                lastFeedbackMessage = "Esta receta se descubre buscando sus hojas escondidas.";
                UpdateChefBubble();
                return;
            }

            if (targetStationComponent == null)
            {
                lastFeedbackMessage = "Acércate a un equipo de cocina físico para experimentar.";
                UpdateChefBubble();
                return;
            }

            var service = RecipeExperimentService.Instance;
            if (service == null)
            {
                lastFeedbackMessage = "El servicio de experimentación aún no está listo.";
                UpdateChefBubble();
                return;
            }

            var offered = new List<IngredientRequirement>();
            foreach (var pair in selected)
            {
                if (pair.Value > 0 && allIngredients.TryGetValue(pair.Key, out var ing))
                    offered.Add(new IngredientRequirement { ingredient = ing, amount = pair.Value });
            }

            ExperimentEvaluation result = service.TryExperiment(offered, selectedMethod, targetStationComponent, selectedSecretRecipe);
            lastFeedbackMessage = result.feedback + (result.gainedXP ? " (+2 XP)" : string.Empty);

            if (result.consumed)
            {
                selected.Clear();
                if (result.recipe != null && !IsRecipeUnlocked(result.recipe) &&
                    (selectedSecretRecipe == null || selectedSecretRecipe == result.recipe))
                {
                    selectedSecretRecipe = result.recipe;
                }
            }

            if (result.outcome == ExperimentOutcome.Descubierta && result.recipe != null)
            {
                selectedSecretRecipe = result.recipe;
                AudioManager.ExistingInstance?.PlayLevelUp();
                RefreshAll(preserveScroll: true);
                ShowDiscoveryOverlay(result.recipe);
                return;
            }

            Sprite resultSprite = result.outcome == ExperimentOutcome.Quemado || result.outcome == ExperimentOutcome.Podrido
                ? Resources.Load<Sprite>(result.spritePath)
                : null;
            if (resultSprite != null)
            {
                TriggerResultJump(resultSprite);
            }
            else if (resultJumpIcon != null)
            {
                resultJumpTimer = -1f;
                resultJumpIcon.enabled = false;
            }
            if (result.consumed) TriggerConfirmedPulse();
            AudioManager.ExistingInstance?.PlayButtonClick();
            RefreshAll(preserveScroll: true);
        }

        private void CookDiscoveredRecipeNow()
        {
            var discovered = discoveryRecipe;
            if (discovered == null) return;
            if (!MatchesCurrentStation(discovered))
            {
                if (discoveryNoticeText != null)
                    discoveryNoticeText.text = "Se prepara en: " + StationDisplayName(discovered.requiredStation);
                return;
            }

            AudioManager.ExistingInstance?.PlayButtonClick();
            var cookUI = returnTo != null ? returnTo : CookStationUI.Instance;
            var station = targetStationComponent;
            returnTo = null;
            HideDiscoveryOverlay();
            Close();

            if (cookUI != null)
            {
                if (station is CookingStation cs) cookUI.OpenForStation(cs);
                else if (station is ApplianceWorkstation aw) cookUI.OpenForAppliance(aw);
                cookUI.SelectRecipe(discovered.recipeID);
            }
        }

        private static bool IsReducedMotionEnabled() =>
            PlayerPrefs.GetInt(ReducedMotionPrefKey, 0) == 1;
    }
}
