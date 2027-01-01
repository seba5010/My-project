using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.UI
{
    public partial class CookStationUI : MonoBehaviour
    {
        private static CookStationUI _instance;
        internal static bool IsVisible => _instance != null && _instance.view != null && _instance.view.activeInHierarchy;
        private bool navigationDirty;
        private Button initialFocus;
        private GameObject lastFocus;
        public static CookStationUI Instance { get { if(_instance==null)_instance=Object.FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);return _instance;} }
        // Preserve serialized fields used by existing scenes/editor tooling. Runtime view replaces their old layout.
        public GameObject panelRoot;
        public Text stationTitleText;
        public Transform recipeListContainer;
        public GameObject recipeCardPrefab;
        public Button closeButton;
        private GameObject view;
        private RectTransform artboard;
        private Transform ingredients;
        private Transform recipeDetail;
        private Transform guide;
        private Text guideText;
        private Transform stripContent;
        private ScrollRect strip;
        private Button start;
        private Text startLabel;
        private Text clock;
        private Text selectionText;
        private Canvas overlayCanvas;
        private CanvasScaler overlayScaler;
        private Button focusedButton;
        private string lastRole, lastStatus, actorLabel;
        private Image stationImage;
        private Image dishImage;
        private Image portrait;
        private Transform portraitFallback;
        private CookingStation targetStation;
        private ApplianceWorkstation targetAppliance;
        private readonly Dictionary<RecipeSO,ApplianceOperation> operations=new Dictionary<RecipeSO,ApplianceOperation>();
        private RecipeSO selectedRecipe;
        private readonly List<RecipeSO> recipes=new List<RecipeSO>();
        private int selectedIndex;
        private bool refreshPending;
        private readonly Dictionary<RecipeSO, long> thawDeadlines = new Dictionary<RecipeSO, long>();
        private readonly Dictionary<Text, long> thawLabels = new Dictionary<Text, long>();
        private long lastColdSecond, nextColdExpiry;
        private int expiredCount, confirmedCount, discardedCount;
        private readonly List<KitchenReferenceGraphic> recipeHalos=new List<KitchenReferenceGraphic>();
        // H-18: los halos se dibujan en orden (desbloqueadas y luego bloqueadas), distinto al
        // orden de la lista lógica de recetas; se guarda el recipeID de cada halo para alinear.
        private readonly List<string> recipeHaloIDs=new List<string>();
        private RectTransform mobileRoot, mobileViewport, mobileContent;
        private ScrollRect mobileScroll;
        private Text mobileStationTitle, mobileActorStatus, mobileStartLabel;
        private Button mobileClose, mobileChef, mobileHelper, mobileStart, mobileExperiment;
        private Sprite mobilePanelSprite, mobileCardSprite, mobileButtonSprite, mobileSuccessSprite, mobilePrimaryButtonSprite;
        // Cache de personajes y del sprite primario: evita Resources.Load por cliente/abertura.
        private static readonly Dictionary<string, CharacterSO> characterCache = new Dictionary<string, CharacterSO>();
        private static readonly Dictionary<string, Sprite> ingredientIconCache = new Dictionary<string, Sprite>();
        private float mobileWidth, mobileHeight;
        private string mobileRecipeID;
        private Vector2 openPlayerPosition;
        private bool hasOpenPlayerPosition;
        private Characters.PlayerController cachedPlayer;
        private Transform cachedPlayerTransform;
        private KitchenActor cachedDefaultActor;
        private Transform cachedStationColliderTransform;
        private Collider2D cachedStationCollider;
        private bool cachedStationColliderResolved;
        private bool cachedStationHadCollider;
        private const float MaxStationDistance = 4.5f;
        private const float MinPlayerMoveAwayDistance = 2.0f;

        private void Awake(){if(_instance==null)_instance=this;else if(_instance!=this)Destroy(this);}
        private void OnEnable(){Core.GameEvents.OnInventoryUpdated+=StockChanged;Core.GameEvents.OnLevelUp+=LevelChanged;Core.GameEvents.OnColdStorageUpdated+=ColdChanged;Core.GameEvents.OnMealIntervalChanged+=MealIntervalChanged;UIFontHelper.OnTextScaleChanged-=HandleTextScaleChanged;UIFontHelper.OnTextScaleChanged+=HandleTextScaleChanged;}
        private void OnDisable(){Core.GameEvents.OnInventoryUpdated-=StockChanged;Core.GameEvents.OnLevelUp-=LevelChanged;Core.GameEvents.OnColdStorageUpdated-=ColdChanged;Core.GameEvents.OnMealIntervalChanged-=MealIntervalChanged;UIFontHelper.OnTextScaleChanged-=HandleTextScaleChanged;EscapeRouter.Unregister(this);if(view!=null)view.SetActive(false);}
        private void HandleTextScaleChanged(float _){if(view!=null&&view.activeSelf){UIFontHelper.RefreshTrackedTexts();RefreshMobileContent();}}
        private void OnDestroy(){EscapeRouter.Unregister(this);if(view!=null){if(Application.isPlaying)Destroy(view);else DestroyImmediate(view);}if(_instance==this)_instance=null;}
        private void StockChanged(string id,int amount)=>refreshPending=true;
        private void LevelChanged(int level)=>refreshPending=true;
        private void ColdChanged(){confirmedCount = 0; refreshPending = true;}
        private void Start()
        {
            EnsureLayoutIntegrity();
            // A scene may keep this component inactive until its first Open call.
            // Start then runs on the following frame, after that request was accepted.
            if (targetStation == null && targetAppliance == null) Close();
        }
        public void EnsureLayoutIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }
            if (closeButton == null && artboard != null)
            {
                closeButton = (artboard.Find("CloseBtn") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<Button>() : null);
            }
            // Sin ventana propia (la ciudad) el boton quedaria suelto en medio de la pantalla: la vista que se arma al jugar trae el suyo.
            if (closeButton == null && (panelRoot != null || !Application.isPlaying))
            {
                GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeBtnObj.transform.SetParent(root, false);
                Image fallbackCloseImg = closeBtnObj.GetComponent<Image>();
                if (fallbackCloseImg != null) fallbackCloseImg.color = new Color(0.92f, 0.25f, 0.25f, 1f);
                closeButton = closeBtnObj.GetComponent<Button>();
                closeButton.onClick.AddListener(Close);
                
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null)
                {
                    closeRt.anchorMin = Vector2.one;
                    closeRt.anchorMax = Vector2.one;
                    closeRt.pivot = Vector2.one;
                    closeRt.sizeDelta = new Vector2(48f, 48f);
                    closeRt.anchoredPosition = new Vector2(-14f, -14f);
                }
                closeButton.transform.SetAsLastSibling();
            }

            // Evitar botón CloseBtn huérfano flotando sobre el Canvas raíz de pantalla completa
            if (view != null && artboard != null)
            {
                Transform rogue = view.transform.Find("CloseBtn");
                if (rogue != null && rogue.gameObject != (closeButton != null ? closeButton.gameObject : null))
                {
                    if(Application.isPlaying) Destroy(rogue.gameObject); else DestroyImmediate(rogue.gameObject);
                }
            }

            if (Application.isPlaying && view == null) BuildReferenceView();
            if (view != null && targetStation == null && targetAppliance == null) view.SetActive(false);
        }
        public void OpenForStation(CookingStation station)
        {
            if(station==null)return;
            // H-16: en Preparing el panel se reabre como vista de progreso; antes solo se admitía Idle.
            bool preparing=station.currentState==StationState.Preparing;
            if(station.currentState!=StationState.Idle&&!preparing)return;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();
            if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible) DaySummaryUI.Instance.Hide();
            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy) OrderBoardUI.Instance.Close();
            gameObject.SetActive(true);EnsureLayoutIntegrity();targetStation=station;targetAppliance=null;operations.Clear();cachedStationColliderResolved=false;ResetColdView();
            stationTitleText.text=station.stationData!=null?station.stationData.stationName:station.stationType.ToString();
            Sprite appliance=station.stationData!=null?(station.stationData.spriteFront!=null?station.stationData.spriteFront:station.stationData.icon):null;
            if(appliance==null){var renderer=station.GetComponent<SpriteRenderer>();if(renderer!=null)appliance=renderer.sprite;}
            stationImage.sprite=appliance;stationImage.enabled=appliance!=null;
            recipes.Clear();
            if(RecipeManager.Instance!=null)
            {
                var matched=RecipeManager.Instance.allRecipes.FindAll(r=>r!=null&&ProductionProfiles.CanCook(station.stationType,r.requiredStation)&&(!r.hiddenInV1||RecipeManager.Instance.IsRecipeUnlocked(r.recipeID)));// Recetario V1: ocultas solo si no estaban ya desbloqueadas
                menuSource = matched;
                SortMenu();
            }
            // En preparación se preselecciona la receta que ya está en curso.
            selectedIndex=preparing&&station.currentRecipe!=null?recipes.FindIndex(r=>r!=null&&r.recipeID==station.currentRecipe.recipeID):-1;
            if(selectedIndex<0)selectedIndex=recipes.FindIndex(r=>RecipeManager.Instance!=null&&RecipeManager.Instance.IsRecipeUnlocked(r.recipeID));if(selectedIndex<0)selectedIndex=0;
            selectedRecipe=recipes.Count>0?recipes[selectedIndex]:null;
            BuildStripItems(appliance);RenderSelectedRecipe();view.SetActive(true);StartEntryAnimation();RecordOpenPlayerPosition();EscapeRouter.Register(this,Close);VillaDelChef.UIEnhancement.KitchenVisualOverlayAddon.Show(view, station.stationType);FitToSafeArea();UpdatePortrait();
        }
        public bool SelectRecipe(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID) || recipes == null) return false;
            int idx = recipes.FindIndex(r => r != null && r.recipeID == recipeID);
            if (idx < 0) return false;
            selectedIndex = idx;
            selectedRecipe = recipes[idx];
            RenderSelectedRecipe();
            return true;
        }
        /// <summary>
        /// H-16: un toque sobre la estación en preparación reabre el panel, ya que
        /// CookingStation.OnInteract solo lo abre en Idle y no puede modificarse aquí.
        /// </summary>
        public static bool TryReopenPreparation(CookingStation station)
        {
            if(station==null||station.currentState!=StationState.Preparing)return false;
            var ui=Instance;if(ui==null)return false;
            ui.OpenForStation(station);return true;
        }
        public void OpenForAppliance(ApplianceWorkstation appliance)
        {
            if(appliance==null||appliance.State!=StationState.Idle)return;
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();
            if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible) DaySummaryUI.Instance.Hide();
            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy) OrderBoardUI.Instance.Close();
            gameObject.SetActive(true);EnsureLayoutIntegrity();targetStation=null;targetAppliance=appliance;operations.Clear();cachedStationColliderResolved=false;recipes.Clear();
            stationTitleText.text=appliance.Title;stationImage.sprite=appliance.ApplianceSprite;stationImage.enabled=stationImage.sprite!=null;
            ResetColdView();
            var cold = PreservationManager.Instance;
            bool microwave = appliance.GetComponent<MicrowaveStation>() != null;
            if (cold != null && (microwave || appliance.GetComponent<Preservation.ColdStorageStation>() != null))
            {
                // Una sola consulta al singleton por apertura en lugar de una por plato almacenado.
                var recipeManager = RecipeManager.Instance;
                foreach (var entry in cold.GetStoredDishes())
                {
                    if (entry.preservationState == Save.PreparedDishState.Expired)
                    {
                        if (!microwave) expiredCount++;
                        continue;
                    }
                    long expiry = entry.expiresAtTimestampSeconds;
                    if (expiry > 0 && (nextColdExpiry == 0 || expiry < nextColdExpiry)) nextColdExpiry = expiry;
                    if (!microwave || entry.preservationState != Save.PreparedDishState.Thawing) continue;
                    var dish = recipeManager != null
                        ? recipeManager.GetRecipeByID(entry.recipeID)
                        : Resources.Load<RecipeSO>("Recipes/" + entry.recipeID);
                    if (dish == null) continue;
                    // Solo presentación. Operations() debe seguir excluyendo porciones en espera.
                    var info = new ApplianceOperation {
                        id = "thawing:" + entry.storageID, storedDishID = entry.storageID,
                        name = "Descongelando " + dish.recipeName, dishRecipe = dish,
                        kind = ApplianceOperationKind.ThawDish, action = ProductionAction.Defrost, seconds = 0
                    };
                    var preview = appliance.Preview(info);
                    thawDeadlines[preview] = entry.stateChangedTimestampSeconds + PreservationManager.ThawingDurationSeconds;
                    operations[preview] = info;
                    recipes.Add(preview);
                }
            }
            // The adapter catalog is already filtered by exact backend, station type and transformation direction.
            foreach(var op in appliance.Operations()){var recipe=appliance.Preview(op);operations[recipe]=op;recipes.Add(recipe);}
            recipes.Sort((a,b)=>
            {
                bool unA=Unlocked(a);
                bool unB=Unlocked(b);
                if(unA!=unB)return unB.CompareTo(unA);
                return a.unlockLevel.CompareTo(b.unlockLevel);
            });
            selectedIndex=recipes.FindIndex(Unlocked);if(selectedIndex<0)selectedIndex=0;selectedRecipe=recipes.Count>0?recipes[selectedIndex]:null;
            BuildStripItems(appliance.ApplianceSprite);RenderSelectedRecipe();view.SetActive(true);StartEntryAnimation();RecordOpenPlayerPosition();EscapeRouter.Register(this,Close);VillaDelChef.UIEnhancement.KitchenVisualOverlayAddon.Show(view, VillaDelChef.ScriptableObjects.StationType.None, appliance.Title);FitToSafeArea();UpdatePortrait();
        }
        private void ResetColdView()
        {
            thawDeadlines.Clear();
            thawLabels.Clear();
            lastColdSecond = nextColdExpiry = 0;
            expiredCount = confirmedCount = discardedCount = 0;
        }

        private static long UtcNow => System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        private void TrackThaw(RecipeSO recipe, Text label)
        {
            if (!thawDeadlines.TryGetValue(recipe, out long deadline)) return;
            thawLabels[label] = deadline;
            label.text = K.Duration(Mathf.Max(0, deadline - UtcNow));
        }

        private void TickColdView(long now)
        {
            if (now == lastColdSecond) return;
            lastColdSecond = now;
            if (nextColdExpiry > 0 && now >= nextColdExpiry) refreshPending = true;
            foreach (long deadline in thawDeadlines.Values)
                if (now >= deadline) refreshPending = true;
            foreach (var pair in thawLabels)
                if (pair.Key != null) pair.Key.text = K.Duration(Mathf.Max(0, pair.Value - now));
        }

        private string DiscardCaption => expiredCount == 0 ? $"Porciones descartadas: {discardedCount}" :
            confirmedCount == expiredCount ? $"Confirmar descarte de {expiredCount} porciones caducadas" :
            $"Descartar todos los caducados ({expiredCount})";

        private void DiscardExpired()
        {
            var cold = PreservationManager.Instance;
            if (cold == null || expiredCount <= 0) return;
            long now = UtcNow;
            int count = 0;
            foreach (var entry in cold.GetStoredDishes())
                if (entry.preservationState == Save.PreparedDishState.Expired) count++;
            if (count != expiredCount || refreshPending) { refreshPending = true; return; }
            if (confirmedCount != count) confirmedCount = count;
            else
            {
                discardedCount = cold.DiscardExpiredPreparedDishes(now);
                confirmedCount = expiredCount = 0;
            }
            RenderSelectedRecipe();
        }

        private bool Unlocked(RecipeSO recipe)=>targetAppliance!=null&&operations.TryGetValue(recipe,out var op)?targetAppliance.Unlocked(op):RecipeManager.Instance!=null&&RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);
        private int Stars(RecipeSO recipe)=>targetAppliance!=null&&operations.TryGetValue(recipe,out var op)?targetAppliance.Stars(op):RecipeManager.Instance!=null?RecipeManager.Instance.GetMasteryStars(recipe.recipeID):0;
        private float TimeFor(RecipeSO recipe)=>CookingRules.EffectiveCookTime(recipe.cookTimeSeconds,Stars(recipe));
        private void RecordOpenPlayerPosition()
        {
            var player = Characters.PlayerController.Instance;
            if (player != null)
            {
                openPlayerPosition = player.transform.position;
                hasOpenPlayerPosition = true;
            }
            else
            {
                openPlayerPosition = default;
                hasOpenPlayerPosition = false;
            }
        }
        public static void VaciarCache()
        {
            characterCache.Clear();
            ingredientIconCache.Clear();
        }

        private Characters.PlayerController ResolveCachedPlayer()
        {
            if (cachedPlayer == null)
            {
                cachedPlayer = Characters.PlayerController.Instance;
                cachedPlayerTransform = cachedPlayer != null ? cachedPlayer.transform : null;
            }
            else if (cachedPlayerTransform == null)
            {
                cachedPlayerTransform = cachedPlayer.transform;
            }
            return cachedPlayer;
        }
        private Collider2D ResolveStationCollider(Transform stationTr)
        {
            if (stationTr == null) return null;
            bool colliderDestroyed = cachedStationHadCollider && cachedStationCollider == null;
            if (!cachedStationColliderResolved || cachedStationColliderTransform != stationTr || colliderDestroyed)
            {
                cachedStationColliderTransform = stationTr;
                cachedStationCollider = stationTr.GetComponent<Collider2D>();
                cachedStationHadCollider = cachedStationCollider != null;
                cachedStationColliderResolved = true;
            }
            return cachedStationCollider;
        }
        private KitchenActor ResolveDefaultActorCached()
        {
            var selected = KitchenActor.Selected;
            if (selected != null && selected.isActiveAndEnabled) return selected;
            if (cachedDefaultActor == null || !cachedDefaultActor.isActiveAndEnabled ||
                (cachedPlayer != null && cachedPlayerTransform != null && cachedDefaultActor.gameObject != cachedPlayer.gameObject))
            {
                cachedDefaultActor = KitchenActor.DefaultActor;
            }
            return cachedDefaultActor;
        }
        private static float DistanceToStation(Transform stationTr, Vector2 playerPos, Collider2D col)
        {
            if (stationTr == null) return float.MaxValue;
            if (col != null && col.enabled)
                return Vector2.Distance(playerPos, col.ClosestPoint(playerPos));
            return Vector2.Distance(playerPos, (Vector2)stationTr.position);
        }
        private static Sprite ResolveIngredientIcon(IngredientSO ingredient)
        {
            if (ingredient == null) return null;
            if (ingredient.icon != null) return ingredient.icon;
            if (string.IsNullOrEmpty(ingredient.ingredientID)) return null;
            if (ingredientIconCache.TryGetValue(ingredient.ingredientID, out var cached) && cached != null) return cached;
            var canonical = Resources.Load<IngredientSO>("Ingredients/" + ingredient.ingredientID);
            var icon = canonical != null ? canonical.icon : null;
            if (icon != null) ingredientIconCache[ingredient.ingredientID] = icon;
            return icon;
        }
        public void Close(){EscapeRouter.Unregister(this);ResetEntryAnimation();if(view!=null && view.activeSelf){UIInputFocusGuard.KitchenClosed();view.SetActive(false);}targetStation=null;targetAppliance=null;selectedRecipe=null;operations.Clear();cachedStationColliderResolved=false;}
        private void Update()
        {
            if(view!=null&&view.activeSelf&&UIInputFocusGuard.KitchenBackPressed){Close();return;}
            if(view==null||!view.activeSelf)return;
            if(UIInputFocusGuard.IsPhoneBlockingWorld){Close();return;}
            if(targetStation==null&&targetAppliance==null){Close();return;}
            var player = ResolveCachedPlayer();
            if (player != null)
            {
                Transform stationTr = targetStation != null ? targetStation.transform : targetAppliance.transform;
                if (stationTr != null && cachedPlayerTransform != null)
                {
                    Vector2 playerPos = cachedPlayerTransform.position;
                    Collider2D stationCollider = ResolveStationCollider(stationTr);
                    bool farFromStation = DistanceToStation(stationTr, playerPos, stationCollider) > MaxStationDistance;
                    bool movedAway = !hasOpenPlayerPosition || Vector2.Distance(playerPos, openPlayerPosition) > MinPlayerMoveAwayDistance;
                    if (farFromStation && movedAway)
                    {
                        Close();
                        return;
                    }
                }
            }
            // H-16: el panel de progreso puede permanecer abierto durante la preparación.
            if(targetAppliance!=null?targetAppliance.State!=StationState.Idle:targetStation.currentState!=StationState.Idle&&targetStation.currentState!=StationState.Preparing){Close();return;}
            FitToSafeArea();
            TickVisualAnimations();
            if (nextColdExpiry > 0 || thawDeadlines.Count > 0) TickColdView(UtcNow);
            if(refreshPending)
            {
                refreshPending=false;
                if(targetAppliance!=null)
                {
                    string selectedID=selectedRecipe!=null?selectedRecipe.recipeID:"";
                    string reheatID = selectedRecipe != null && thawDeadlines.ContainsKey(selectedRecipe)
                        ? "reheat:" + operations[selectedRecipe].storedDishID : null;
                    int removed = discardedCount;
                    var target=targetAppliance;OpenForAppliance(target);
                    discardedCount = removed;
                    int index=recipes.FindIndex(r=>r.recipeID==selectedID || (reheatID != null && r.recipeID == reheatID));
                    if(index>=0){selectedIndex=index;selectedRecipe=recipes[index];}
                }
                else if (targetStation != null && menuSource != null)
                {
                    var prevSelected = selectedRecipe;
                    int prevIndex = selectedIndex;
                    SortMenu();
                    selectedIndex = RecipeMenuOrdering.ResolveSelectionIndex(recipes, prevSelected, prevIndex);
                    selectedRecipe = selectedIndex >= 0 && selectedIndex < recipes.Count ? recipes[selectedIndex] : null;
                    if (stripContent != null)
                    {
                        BuildStripItems(stationImage != null ? stationImage.sprite : null);
                    }
                }
                RenderSelectedRecipe();
            }
            var actor = ResolveDefaultActorCached();
            string role = actor != null ? actor.Role : null;
            string status = actor != null ? actor.Status : null;
            if (actorLabel == null || role != lastRole || status != lastStatus)
            {
                lastRole = role;
                lastStatus = status;
                actorLabel = actor != null ? $"{role} seleccionado · {status}" : "Selecciona chef o ayudante";
            }
            if (selectionText.text != actorLabel) selectionText.text = actorLabel;
            if (mobileActorStatus != null && mobileActorStatus.text != actorLabel) mobileActorStatus.text = actorLabel;
        }
        private void LateUpdate()
        {
            var events = UnityEngine.EventSystems.EventSystem.current;
            if (view == null || !view.activeInHierarchy || events == null) return;
            bool mobile = mobileRoot.gameObject.activeSelf;
            Transform panel = mobile ? mobileRoot : artboard;
            if (navigationDirty)
            {
                initialFocus = UIInputFocusGuard.BindKitchenButtons(panel,
                    confirmedCount > 0 ? "DiscardExpired" : selectedRecipe != null ? "Recipe_" + selectedRecipe.recipeID : "CloseBtn",
                    mobile ? mobileStart : start);
                navigationDirty = false;
            }
            var current = events.currentSelectedGameObject;
            if (current == null || !current.activeInHierarchy || !current.transform.IsChildOf(panel) ||
                ((focusedButton == null || focusedButton.gameObject != current) && !current.TryGetComponent(out focusedButton)) ||
                !focusedButton.IsInteractable())
            {
                if (initialFocus != null) initialFocus.Select();
            }
            else UIInputFocusGuard.MoveKitchenFocus(focusedButton);
            current = events.currentSelectedGameObject;
            if (current == null || current == lastFocus) return;
            lastFocus = current;
            if (!current.name.StartsWith("Recipe_")) return;
            var scroll = mobile ? current.GetComponentInParent<ScrollRect>() : strip;
            if (scroll == null) return;
            // No desplazar el detalle al abrir en vertical o al renovar la tarjeta tras un toque.
            if (mobile && initialFocus != null && current != initialFocus.gameObject) mobileScroll.verticalNormalizedPosition = 0;
            var tile = (RectTransform)current.transform;
            float overflow = scroll.content.rect.width - scroll.viewport.rect.width;
            if (overflow > 0)
                scroll.horizontalNormalizedPosition = Mathf.Clamp01((tile.anchoredPosition.x + (0.5f - tile.pivot.x) * tile.rect.width - scroll.viewport.rect.width / 2) / overflow);
        }

        private Rect _lastFitSafeArea;
        private int _lastFitScreenWidth = -1;
        private int _lastFitScreenHeight = -1;
        private float _lastFitScaleFactor = -1f;

        private void FitToSafeArea()
        {
            Rect safe=Screen.safeArea;
            if (overlayScaler == null) overlayScaler = view.GetComponent<CanvasScaler>();
            if (overlayCanvas == null) overlayCanvas = view.GetComponent<Canvas>();
            var scaler = overlayScaler;
            var canvas = overlayCanvas;
            float currentScaleFactor = canvas != null ? canvas.scaleFactor : 1f;
            if (safe == _lastFitSafeArea && Screen.width == _lastFitScreenWidth &&
                Screen.height == _lastFitScreenHeight && Mathf.Approximately(currentScaleFactor, _lastFitScaleFactor))
            {
                return;
            }
            bool vertical=safe.height>safe.width;
            // Only this independent overlay changes scale mode. The landscape reference stays intact.
            if(vertical&&scaler.uiScaleMode!=CanvasScaler.ScaleMode.ConstantPixelSize)
            {
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ConstantPixelSize;scaler.scaleFactor=1;
                canvas.scaleFactor=1;Canvas.ForceUpdateCanvases();
            }
            else if(!vertical&&scaler.uiScaleMode!=CanvasScaler.ScaleMode.ScaleWithScreenSize)
            {
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                canvas.scaleFactor=Mathf.Sqrt(Screen.width/1350f*Screen.height/727f);Canvas.ForceUpdateCanvases();
            }
            _lastFitSafeArea = safe;
            _lastFitScreenWidth = Screen.width;
            _lastFitScreenHeight = Screen.height;
            _lastFitScaleFactor = canvas != null ? canvas.scaleFactor : 1f;
            if (mobileRoot.gameObject.activeSelf != vertical) navigationDirty = true;
            artboard.gameObject.SetActive(!vertical);
            mobileRoot.gameObject.SetActive(vertical);
            if(vertical)
            {
                mobileRoot.anchoredPosition=safe.center-new Vector2(Screen.width,Screen.height)*0.5f;
                float width=Mathf.Max(1,safe.width-16),height=Mathf.Max(1,safe.height-16);
                if(!Mathf.Approximately(width,mobileWidth)||!Mathf.Approximately(height,mobileHeight))
                {
                    mobileWidth=width;mobileHeight=height;LayoutMobileView();RefreshMobileContent();
                }
                return;
            }
            var canvasRect=(RectTransform)view.transform;
            float pixelsPerUnit=Screen.height/Mathf.Max(1,canvasRect.rect.height);
            float w=safe.width/Mathf.Max(0.001f,pixelsPerUnit),h=safe.height/Mathf.Max(0.001f,pixelsPerUnit);
            float scale=Mathf.Min(w/1350f,h/727f);artboard.localScale=Vector3.one*scale;
            artboard.anchoredPosition=(safe.center-new Vector2(Screen.width,Screen.height)*0.5f)/Mathf.Max(0.001f,pixelsPerUnit);
        }
        private void SelectActor(bool helper)
        {
            foreach(var actor in KitchenActor.ActiveActors)
                if(actor!=null&&(actor.GetComponent<Workers.WorkerController>()!=null)==helper){actor.Select();return;}
            if(targetStation!=null||targetAppliance!=null){ if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("No hay ayudante contratado",(targetAppliance!=null?targetAppliance.transform.position:targetStation.transform.position)+Vector3.up); }
        }
        private void UpdatePortrait()
        {
            var save=(Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            string id=save!=null?save.selectedHelperCharacterID:"";
            if(string.IsNullOrEmpty(id)&&save!=null)id=save.selectedPlayerCharacterID;
            var character=LoadCharacterCached(id);
            Sprite p = character!=null?character.portrait:null;
            if (p == null) { EnsureSpritesLoaded(); p = s_mentorPortrait; }
            portrait.sprite=p;portrait.enabled=portrait.sprite!=null;
            portraitFallback.gameObject.SetActive(portrait.sprite==null);
        }
        private static CharacterSO LoadCharacterCached(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            // Un asset puede descargarse; la comprobación == null de Unity obliga a recargar.
            if (characterCache.TryGetValue(id, out var cached) && cached != null) return cached;
            var loaded = Resources.Load<CharacterSO>("Characters/"+id);
            if (loaded != null) characterCache[id] = loaded;
            else characterCache.Remove(id);
            return loaded;
        }
        private List<RecipeSO> menuSource;
        private HashSet<string> favorites = new HashSet<string>();
        private readonly HashSet<string> orderedRecipeIDs = new HashSet<string>();

        private void CollectOrderedRecipeIDs()
        {
            orderedRecipeIDs.Clear();
            var cm = CustomerManager.Instance;
            if (cm != null && cm.activeCustomers != null)
            {
                for (int i = 0; i < cm.activeCustomers.Count; i++)
                {
                    var c = cm.activeCustomers[i];
                    if (c == null || !c.isActiveAndEnabled) continue;
                    if (c.currentState != Customers.CustomerState.WaitingForFood &&
                        c.currentState != Customers.CustomerState.WaitingForOrderTaking) continue;
                    if (c.orderedDish != null && !string.IsNullOrEmpty(c.orderedDish.recipeID))
                        orderedRecipeIDs.Add(c.orderedDish.recipeID);
                }
            }
        }

        /// <summary>
        /// Pone primero las recetas que algún cliente espera ahora, preservando el orden relativo de favoritos entre sí.
        /// </summary>
        public static List<RecipeSO> PrioritizeOrderedRecipes(IList<RecipeSO> orderedSource, ICollection<string> activeOrderedIds)
        {
            var result = new List<RecipeSO>();
            if (orderedSource == null) return result;
            if (activeOrderedIds == null || activeOrderedIds.Count == 0)
            {
                result.AddRange(orderedSource);
                return result;
            }
            for (int i = 0; i < orderedSource.Count; i++)
            {
                var r = orderedSource[i];
                if (r != null && !string.IsNullOrEmpty(r.recipeID) && activeOrderedIds.Contains(r.recipeID))
                    result.Add(r);
            }
            for (int i = 0; i < orderedSource.Count; i++)
            {
                var r = orderedSource[i];
                if (r != null && (string.IsNullOrEmpty(r.recipeID) || !activeOrderedIds.Contains(r.recipeID)))
                    result.Add(r);
            }
            return result;
        }

        private void SortMenu()
        {
            var clock = WorldClockManager.Instance;
            favorites = RecipeMenuOrdering.LoadFavorites();
            CollectOrderedRecipeIDs();
            var baseOrdered = RecipeMenuOrdering.Order(menuSource, favorites,
                clock != null ? clock.CurrentInterval : MealTimeInterval.Almuerzo,
                clock != null ? clock.GetRecommendedRecipesForCurrentInterval() : null);
            recipes.Clear();
            recipes.AddRange(PrioritizeOrderedRecipes(baseOrdered, orderedRecipeIDs));
        }

        // R45.2/R49: al cruzar de franja el panel abierto se reordena en vivo sin tocar la demanda de clientes.
        private void MealIntervalChanged(string intervalName)
        {
            if(targetStation==null||menuSource==null||view==null||!view.activeInHierarchy||stationImage==null)return;
            SortMenu();
            selectedIndex=RecipeMenuOrdering.ResolveSelectionIndex(recipes,selectedRecipe,selectedIndex);
            selectedRecipe=selectedIndex>=0?recipes[selectedIndex]:null;
            BuildStripItems(stationImage.sprite);
            RenderSelectedRecipe();
        }

        private void ShowIngredient(IngredientRequirement req)
        {
            if(req?.ingredient==null)return;
            int stock=InventoryManager.Instance!=null?InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID):0;
            guideText.text=stock>=req.amount?$"{req.ingredient.ingredientName}: tienes {stock} y necesitas {req.amount}. ¡Todo listo!":$"Te faltan {req.amount-stock} de {req.ingredient.ingredientName}. Consíguelos en tus cultivos o proveedores antes de comenzar.";
            if(mobileRoot!=null&&mobileRoot.gameObject.activeSelf)RefreshMobileContent();
        }
        private void BeginSelected(){if(selectedRecipe==null || thawDeadlines.ContainsKey(selectedRecipe))return;if(targetAppliance!=null){if(operations.TryGetValue(selectedRecipe,out var op)&&targetAppliance.RequestStart(op))Close();}else if(targetStation!=null&&targetStation.StartCooking(selectedRecipe))Close();}

        private void OpenStationExperiment()
        {
            Component stationComp = ((Component)targetStation is var componentRef && componentRef != null ? componentRef : (Component)targetAppliance);
            VillaDelChef.Discovery.RecipeExperimentUI.OpenForStation(stationComp);
            VillaDelChef.Discovery.RecipeExperimentUI.ReturnToCookbook(this);
            Close();
        }
        private Sprite PrimaryButtonSprite()
        {
            // Se carga una sola vez; si el asset se descarga, == null fuerza a recargarlo.
            if (mobilePrimaryButtonSprite == null)
                mobilePrimaryButtonSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            return mobilePrimaryButtonSprite;
        }

        private RectTransform MobileCard(string name,float height)
        {
            var rect=MobileRect(mobileContent,name,0,0,mobileWidth-32,height);MobileSkin(rect,mobileCardSprite,true);
            var size=rect.gameObject.AddComponent<LayoutElement>();size.layoutPriority=1;size.minHeight=height;size.preferredHeight=height;size.flexibleHeight=0;
            return rect;
        }
        /// <summary>Evita "Vamos a preparar Preparar Chicharrón": hay recetas que ya empiezan con verbo.</summary>
        private static readonly string[] PrepareVerbs =
            { "preparar", "amasar", "asar", "cocer", "cortar", "dorar", "guisar", "partir", "freír", "hornear" };

        /// <summary>Nombre del plato sin el verbo de la receta: "Preparar Chicharrón" → "Chicharrón".</summary>
        public static string DishTitle(string recipeName)
        {
            string name = (recipeName ?? string.Empty).Trim();
            int space = name.IndexOf(' ');
            if (space <= 0 || System.Array.IndexOf(PrepareVerbs, name.Substring(0, space).ToLowerInvariant()) < 0) return name;
            name = name.Substring(space + 1).Trim();
            return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : name;
        }

        public static string PrepareLine(string recipeName)
        {
            string name = (recipeName ?? string.Empty).Trim();
            int space = name.IndexOf(' ');
            string first = space > 0 ? name.Substring(0, space).ToLowerInvariant() : string.Empty;
            bool verb = System.Array.IndexOf(PrepareVerbs, first) >= 0;
            return verb ? "Vamos a " + char.ToLowerInvariant(name[0]) + name.Substring(1) : "Vamos a preparar " + name;
        }

        private Text MobileTextCard(string name,string caption,int size,float minHeight,bool title=false)
        {
            var card=MobileCard(name,minHeight);var text=MobileText(card,"Label",size,title);text.text=caption;
            MobilePlace(text.rectTransform,12,8,mobileWidth-56,minHeight-16);
            float height=Mathf.Max(minHeight,Mathf.Ceil(text.preferredHeight)+16);
            card.GetComponent<LayoutElement>().preferredHeight=height;MobilePlace(text.rectTransform,12,8,mobileWidth-56,height-16);
            return text;
        }
        private Button MobileButton(Transform parent,string name,string caption,UnityEngine.Events.UnityAction action,Sprite sprite)
        {
            var rect=MobileRect(parent,name,0,0,100,48);var image=MobileSkin(rect,sprite,true);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.onClick.AddListener(action);
            var text=MobileText(rect,"Label",16,true);text.text=caption;text.color=UIDesignTheme.TextOn(sprite);text.alignment=TextAnchor.MiddleCenter;
            text.rectTransform.anchorMin=Vector2.zero;text.rectTransform.anchorMax=Vector2.one;
            text.rectTransform.offsetMin=new Vector2(10,6);text.rectTransform.offsetMax=new Vector2(-10,-6);
            UIFontHelper.SetupButton(button);return button;
        }
        private static RectTransform MobileRect(Transform parent,string name,float x,float y,float width,float height)
        {
            var go=new GameObject(name,typeof(RectTransform));go.transform.SetParent(parent,false);
            var rect=go.GetComponent<RectTransform>();MobilePlace(rect,x,y,width,height);return rect;
        }
        private static void MobilePlace(RectTransform rect,float x,float y,float width,float height)
        {
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
        }
        private static Text MobileText(Transform parent,string name,int size,bool title=false)
        {
            int baseSize = Mathf.Max(14, size);
            var text=MobileRect(parent,name,0,0,100,30).gameObject.AddComponent<Text>();
            text.font=title?UIFontHelper.GetCozyFont():UIFontHelper.GetModernFont();text.fontSize=UIFontHelper.ScaleFontSize(baseSize, 14);
            UIFontHelper.RegisterScaledText(text, baseSize, 14);
            text.color=UIDesignTheme.ColorTextDark;text.alignment=TextAnchor.MiddleLeft;text.raycastTarget=false;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
            return text;
        }
        private static Image MobileSkin(RectTransform rect,Sprite sprite,bool hit)
        {
            var image=rect.gameObject.AddComponent<Image>();image.sprite=sprite;image.type=Image.Type.Sliced;image.raycastTarget=hit;
            image.enabled=sprite!=null;
            if(sprite!=null)image.pixelsPerUnitMultiplier=100f/Mathf.Max(1,sprite.pixelsPerUnit);return image;
        }
        private static void MobileImage(Transform parent,string name,float x,float y,float width,float height,Sprite sprite)
        {
            var image=MobileRect(parent,name,x,y,width,height).gameObject.AddComponent<Image>();image.sprite=sprite;
            image.preserveAspect=true;image.raycastTarget=false;image.enabled=sprite!=null;
        }
    }
}
