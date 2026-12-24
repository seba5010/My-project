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
    public class CookStationUI : MonoBehaviour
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
            if (closeButton == null)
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
        private void BuildReferenceView()
        {
            var legacy = panelRoot;
            try
            {
                // The new Canvas is independent so a hidden old dialog cannot disable it through a CanvasGroup.
                view = new GameObject("CookingReferenceOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = overlayCanvas = view.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10000;
                var scaler = overlayScaler = view.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1350, 727); scaler.matchWidthOrHeight = 0.5f;
                // Shade dim que cierra el panel al tocar fuera (shadeBtn). raycastTarget=true es INTENCIONAL:
                // intercepta toques fuera del panel para invocar Close(), tal como está diseñado en AGENTS.md §4.6.1.
                // Si cambiáramos a false, el cierre por toque exterior dejaría de funcionar.
                var shade = K.Shape(view.transform, "RestaurantDim", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0, 0, 0, 0.70f));
                var shadeRect = shade.rectTransform; shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one; shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero; shade.raycastTarget = true; shade.radius = 0;
                var shadeBtn = shade.gameObject.AddComponent<Button>(); shadeBtn.navigation = new Navigation { mode = Navigation.Mode.None }; shadeBtn.targetGraphic = shade; shadeBtn.onClick.AddListener(Close);
                artboard = K.Rect(view.transform, "ReferenceComposition", 0, 0, 1350, 727); artboard.anchorMin = artboard.anchorMax = new Vector2(0.5f, 0.5f); artboard.anchoredPosition = Vector2.zero;
                // Fondo opaco y paneles de lectura: la composición original quedaba
                // directamente sobre el mundo y mezclaba recetas, piso y HUD.
                var background = K.Shape(artboard, "CookbookBackground", 675, 363.5f, 1350, 727, KitchenGlyph.Rounded,
                    new Color(0.16f, 0.20f, 0.20f, 1f), new Color(0.08f, 0.11f, 0.12f, 1f));
                background.radius = 0;
                background.raycastTarget = true;
                K.Shape(artboard, "IngredientsPanel", 225, 365, 430, 500, KitchenGlyph.Rounded,
                    new Color(0.25f, 0.31f, 0.30f, 1f), new Color(0.13f, 0.18f, 0.18f, 1f)).radius = 18;
                K.Shape(artboard, "DishPanel", 675, 365, 430, 500, KitchenGlyph.Rounded,
                    new Color(0.25f, 0.34f, 0.31f, 1f), new Color(0.12f, 0.20f, 0.18f, 1f)).radius = 18;
                K.Shape(artboard, "MasteryPanel", 1125, 365, 430, 500, KitchenGlyph.Rounded,
                    new Color(0.34f, 0.25f, 0.20f, 1f), new Color(0.18f, 0.12f, 0.10f, 1f)).radius = 18;
                BuildHeader(); BuildGuide();
                ingredients = K.Rect(artboard, "IngredientsLeft", 675, 363.5f, 1350, 727);
                // The existing station sprite is shown behind the large finished dish, as in the capture.
                K.Shape(artboard, "ApplianceShadow", 660, 466, 350, 58, KitchenGlyph.Disc, new Color(0, 0, 0, 0.3f));
                stationImage = K.Image(artboard, "SelectedAppliance", 667, 400, 360, 270, null);
                K.Shape(artboard, "DishPlatePedestal", 675, 335, 130, 24, KitchenGlyph.Disc, new Color(0, 0, 0, 0.35f));
                dishImage = K.Image(artboard, "LargeFinishedDish", 675, 275, 140, 140, null);
                var output = K.Shape(artboard, "OutputArrow", 888, 375, 90, 54, KitchenGlyph.Arrow, new Color(0.67f, 0.86f, 0.94f), new Color(0.33f, 0.57f, 0.7f)); output.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
                recipeDetail = K.Rect(artboard, "MasteryAndRewardsRight", 675, 363.5f, 1350, 727);
                var down = K.Shape(artboard, "StartArrow", 730, 452, 60, 36, KitchenGlyph.Arrow, K.Gold, new Color(1, 0.67f, 0.12f)); down.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                
                // Reloj con posición calibrada para no colisionar con el botón
                K.Shape(artboard, "ClockDarkRim", 525, 514, 66, 66, KitchenGlyph.Disc, new Color(0.16f, 0.19f, 0.2f));
                K.Shape(artboard, "ClockSilverRim", 525, 514, 58, 58, KitchenGlyph.Disc, new Color(0.94f, 0.98f, 0.97f));
                K.Shape(artboard, "ClockFace", 525, 514, 50, 50, KitchenGlyph.Disc, new Color(0.23f, 0.52f, 0.68f), new Color(0.03f, 0.17f, 0.31f));
                var hand = K.Shape(artboard, "ClockHand1", 525, 506, 3, 18, KitchenGlyph.Rounded, Color.white); hand.radius = 0;
                K.Shape(artboard, "ClockHand2", 531, 514, 14, 3, KitchenGlyph.Rounded, Color.white).radius = 0;
                clock = K.Text(artboard, "CookDuration", 525, 556, 110, 26, "", 18, new Color(0.76f, 0.92f, 1));
                
                // Botón comenzar armonizado sin solapamientos
                K.Shape(artboard, "StartGoldRim", 730, 514, 296, 68, KitchenGlyph.Rounded, K.Gold, new Color(0.92f, 0.65f, 0.12f)).radius = 20;
                K.Shape(artboard, "StartLightRim", 730, 512, 286, 58, KitchenGlyph.Rounded, new Color(0.93f, 1, 0.57f)).radius = 16;
                start = K.Button(artboard, "StartRecipe", 730, 514, 276, 52, "", BeginSelected, new Color(0.77f, 0.94f, 0.4f), new Color(0.52f, 0.76f, 0.25f));
                startLabel = K.Text(start.transform, "StartLabel", 138, 26, 260, 48, "¡Comenzar!", 30, new Color(0.25f, 0.39f, 0.1f), false);

                // Botón físico de Experimentar en la estación (debajo de Efficiency en MasteryPanel para evitar solapamiento)
                var expBtn = K.Button(artboard, "ExperimentButton", 1125, 576, 220, 48, "🧪 Experimentar", OpenStationExperiment, new Color(0.22f, 0.55f, 0.75f), new Color(0.12f, 0.35f, 0.50f), textColor: Color.white);
                UIFontHelper.SetupButton(expBtn);
                
                var chooseChefBtn = K.Button(artboard, "ChooseChef", 655, 571, 140, 44, "Chef", () => SelectActor(false), new Color(0.96f, 0.94f, 0.8f), new Color(0.73f, 0.72f, 0.59f));
                AddTouchHitZone(chooseChefBtn, 140f, 44f);
                var chooseHelperBtn = K.Button(artboard, "ChooseHelper", 810, 571, 140, 44, "Ayudante", () => SelectActor(true), new Color(0.96f, 0.94f, 0.8f), new Color(0.73f, 0.72f, 0.59f));
                AddTouchHitZone(chooseHelperBtn, 140f, 44f);
                selectionText = K.Text(artboard, "ActorSelection", 675, 604, 426, 20, "", 15, K.Cream, false);
                BuildRecipeStrip();
                BuildMobileView();
                VillaDelChef.UIEnhancement.KitchenVisualOverlayAddon.Install(view, artboard);
                if (closeButton != null) closeButton.transform.SetAsLastSibling();
                if (legacy != null)
                {
                    if (legacy == gameObject || transform.IsChildOf(legacy.transform))
                    {
                        var group = legacy.GetComponent<CanvasGroup>();
                        if (group == null) group = legacy.AddComponent<CanvasGroup>();
                        group.alpha = 0; group.blocksRaycasts = false; group.interactable = false;
                    }
                    else legacy.SetActive(false);
                }
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[CookStationUI] Error al inicializar panel de cocina: {ex}", this);
            }
            finally
            {
                panelRoot = view;
                if (view != null) view.SetActive(false);
            }
        }
        private void BuildHeader()
        {
            K.Shape(artboard,"GrillHeaderShadow",654,65,746,110,KitchenGlyph.Rounded,new Color(0.12f,0.1f,0.09f)).radius=8;
            K.Shape(artboard,"CopperHeaderFrame",650,57,740,103,KitchenGlyph.Rounded,new Color(0.8f,0.59f,0.43f),new Color(0.36f,0.23f,0.17f)).radius=7;
            K.Shape(artboard,"DarkGrillInterior",650,57,708,78,KitchenGlyph.Rounded,new Color(0.19f,0.18f,0.17f),new Color(0.36f,0.33f,0.29f)).radius=0;
            for(int i=0;i<14;i++)K.Shape(artboard,"GrillBar_"+i,312+i*51,57,18,81,KitchenGlyph.Rounded,new Color(0.7f,0.71f,0.66f),new Color(0.25f,0.26f,0.25f)).radius=0;
            stationTitleText=K.Text(artboard,"StationName",650,61,600,70,"",44,K.Cream);
            
            // Botón de cierre 'X' integrado limpiamente en la esquina superior derecha del marco de la cocina
            var closeGO = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(artboard, false);
            var closeRt = (RectTransform)closeGO.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0, 1);
            closeRt.pivot = new Vector2(0.5f, 0.5f);
            closeRt.sizeDelta = new Vector2(48, 48);
            closeRt.anchoredPosition = new Vector2(988, -57);
            var closeImg = closeGO.GetComponent<Image>();
            closeImg.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef && spriteRef != null ? spriteRef 
                           : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger"));
            if (closeImg.sprite != null) closeImg.type = Image.Type.Sliced;
            closeImg.color = new Color(0.92f, 0.22f, 0.18f);
            closeImg.raycastTarget = true;
            closeButton = closeGO.GetComponent<Button>();
            closeButton.targetGraphic = closeImg;
            closeButton.onClick.AddListener(Close);
            UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
            
            var closeTxt = K.Text(closeGO.transform, "Cross", 24, 24, 48, 48, "✕", 24, Color.white, true);
            closeTxt.raycastTarget = false;
            closeGO.transform.SetAsLastSibling();
        }
        private static void AddTouchHitZone(Button button, float width, float height)
        {
            if (button == null) return;
            var hitText = button.GetComponentInChildren<Text>(true);
            if (hitText != null)
            {
                hitText.fontSize = UIFontHelper.ScaleFontSize(19, 14);
                UIFontHelper.RegisterScaledText(hitText, 19, 14);
            }
            var hitGo = new GameObject("TouchHitZone", typeof(RectTransform), typeof(Image));
            hitGo.transform.SetParent(button.transform, false);
            var rt = hitGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(width, height);
            var img = hitGo.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
            hitGo.transform.SetAsFirstSibling();
        }
        private void BuildGuide()
        {
            guide=K.Rect(artboard,"Guide",675,363.5f,1350,727);
            K.Shape(guide,"SpeechShadow",1070,178,490,137,KitchenGlyph.Rounded,new Color(0.13f,0.24f,0.27f)).radius=22;
            K.Shape(guide,"SpeechPaper",1067,172,485,132,KitchenGlyph.Rounded,new Color(0.94f,0.99f,1),new Color(0.8f,0.91f,0.93f)).radius=20;
            var tail=K.Shape(guide,"SpeechTail",809,193,44,39,KitchenGlyph.Arrow,new Color(0.86f,0.94f,0.95f));tail.rectTransform.localRotation=Quaternion.Euler(0,0,180);
            guideText=K.Text(guide,"GuideWords",1067,172,445,104,"Elige una receta. Luego prepara sus ingredientes sobre la estación.",23,new Color(0.18f,0.34f,0.39f),false);
            K.Shape(guide,"PortraitRim",755,162,117,117,KitchenGlyph.Disc,new Color(0.99f,0.95f,0.77f));
            var disc=K.Shape(guide,"PortraitMask",755,162,102,102,KitchenGlyph.Disc,new Color(0.3f,0.46f,0.44f));
            if (disc.gameObject.GetComponent<CanvasRenderer>() == null) disc.gameObject.AddComponent<CanvasRenderer>();
            var mask=disc.gameObject.AddComponent<Mask>();mask.showMaskGraphic=true;
            portrait=K.Image(disc.transform,"Portrait",51,51,102,102,null);
            portraitFallback=K.Text(disc.transform,"PortraitFallback",51,51,96,72,"Chef",22,K.Cream).transform;
        }
        private void BuildRecipeStrip()
        {
            K.Shape(artboard,"RecipeStripShadow",675,674,1260,116,KitchenGlyph.Rounded,new Color(0.06f,0.05f,0.04f,0.95f)).radius=16;
            K.Shape(artboard,"RecipeStripWood",675,671,1250,112,KitchenGlyph.Rounded,new Color(0.24f,0.16f,0.12f,1f),new Color(0.14f,0.09f,0.07f,1f)).radius=14;
            K.Shape(artboard,"RecipeStripBorder",675,671,1242,104,KitchenGlyph.Rounded,new Color(0.38f,0.28f,0.20f,0.85f),new Color(0.18f,0.12f,0.09f,0.85f)).radius=10;
            var viewport=K.Rect(artboard,"DishCarousel",675,671,1190,112);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher=viewport.gameObject.AddComponent<Image>();catcher.color=new Color(0,0,0,0.001f);
            strip=viewport.gameObject.AddComponent<ScrollRect>();strip.horizontal=true;strip.vertical=false;strip.movementType=ScrollRect.MovementType.Clamped;
            var content=K.Rect(viewport,"Content",0,0,1190,112);content.anchorMin=content.anchorMax=new Vector2(0,1);content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;
            strip.content=content;strip.viewport=viewport;stripContent=content;recipeListContainer=content;
            K.Button(artboard,"PreviousRecipes",35,672,50,64,"‹",()=>Page(-1),new Color(0.33f,0.34f,0.3f,0.75f),new Color(0.15f,0.17f,0.17f,0.75f),Color.white);
            K.Button(artboard,"NextRecipes",1315,672,50,64,"›",()=>Page(1),new Color(0.33f,0.34f,0.3f,0.75f),new Color(0.15f,0.17f,0.17f,0.75f),Color.white);
        }
        private void Page(int direction){if(strip!=null)strip.horizontalNormalizedPosition=Mathf.Clamp01(strip.horizontalNormalizedPosition+direction*0.35f);}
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
            BuildStripItems(appliance);RenderSelectedRecipe();view.SetActive(true);RecordOpenPlayerPosition();EscapeRouter.Register(this,Close);VillaDelChef.UIEnhancement.KitchenVisualOverlayAddon.Show(view, station.stationType);FitToSafeArea();UpdatePortrait();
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
            BuildStripItems(appliance.ApplianceSprite);RenderSelectedRecipe();view.SetActive(true);RecordOpenPlayerPosition();EscapeRouter.Register(this,Close);VillaDelChef.UIEnhancement.KitchenVisualOverlayAddon.Show(view, VillaDelChef.ScriptableObjects.StationType.None, appliance.Title);FitToSafeArea();UpdatePortrait();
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
        public void Close(){EscapeRouter.Unregister(this);if(view!=null && view.activeSelf){UIInputFocusGuard.KitchenClosed();view.SetActive(false);}targetStation=null;targetAppliance=null;selectedRecipe=null;operations.Clear();cachedStationColliderResolved=false;}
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
            portrait.sprite=character!=null?character.portrait:null;portrait.enabled=portrait.sprite!=null;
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

        private void SortMenu()
        {
            var clock = WorldClockManager.Instance;
            favorites = RecipeMenuOrdering.LoadFavorites();
            recipes.Clear();
            recipes.AddRange(RecipeMenuOrdering.Order(menuSource, favorites,
                clock != null ? clock.CurrentInterval : MealTimeInterval.Almuerzo,
                clock != null ? clock.GetRecommendedRecipesForCurrentInterval() : null));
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

        private void AddFavorite(RectTransform tile, RecipeSO recipe)
        {
            if (targetAppliance != null || string.IsNullOrEmpty(recipe.recipeID)) return;
            bool pinned = favorites != null && favorites.Contains(recipe.recipeID);
            var disc = K.Shape(tile, "Favorite", tile.sizeDelta.x - 22, 22, 44, 44,
                KitchenGlyph.Disc, new Color(0.14f, 0.09f, 0.06f, 0.95f));
            disc.raycastTarget = true;
            K.Shape(disc.transform, "Star", 22, 22, 30, 30, KitchenGlyph.Star,
                pinned ? new Color(1f, 0.77f, 0.15f) : new Color(0.65f, 0.65f, 0.65f));
            var button = disc.gameObject.AddComponent<Button>();
            button.targetGraphic = disc;
            button.onClick.AddListener(() =>
            {
                RecipeMenuOrdering.Toggle(recipe.recipeID);
                SortMenu();
                selectedIndex = recipes.IndexOf(selectedRecipe);
                BuildStripItems(stationImage.sprite);
                RenderSelectedRecipe();
            });
        }

        private void BuildStripItems(Sprite appliance)
        {
            K.Clear(stripContent);recipeHalos.Clear();recipeHaloIDs.Clear();

            // Separar recetas desbloqueadas y bloqueadas: las desbloqueadas primero, las bloqueadas al final
            var unlockedRecipes = new List<RecipeSO>();
            var blockedRecipes = new List<RecipeSO>();
            foreach (var r in recipes)
            {
                if (r == null) continue;
                bool unlk = Unlocked(r);
                if (unlk) unlockedRecipes.Add(r);
                else blockedRecipes.Add(r);
            }

            // Total de recetas para calcular el ancho del strip
            int totalCount = unlockedRecipes.Count + blockedRecipes.Count;
            ((RectTransform)stripContent).sizeDelta = new Vector2(Mathf.Max(1190, totalCount * 184), 112);

            // Renderizar recetas desbloqueadas (primero)
            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                var recipe = unlockedRecipes[i];
                int stripIndex = i; // índice en la lista renderizada
                float x = 92 + stripIndex * 184;
                var tile = K.Rect(stripContent, "Recipe_" + recipe.recipeID, x, 56, 180, 110);
                var halo = K.Shape(tile, "SelectedHalo", 90, 55, 150, 66, KitchenGlyph.Disc, new Color(0.77f, 1, 0.31f, 0.35f));
                recipeHalos.Add(halo);recipeHaloIDs.Add(recipe.recipeID);
                K.Image(tile, "ApplianceMotif", 90, 73, 60, 54, appliance).color = new Color(0.3f, 0.3f, 0.3f, 0.7f);
                bool unlocked = Unlocked(recipe);
                Image dishCard = K.Image(tile, "Dish", 90, 44, 138, 85, recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
                if (!unlocked) dishCard.color = new Color(0.62f, 0.62f, 0.60f, 0.88f);
                var hit = tile.gameObject.AddComponent<Image>(); hit.color = unlocked ? Color.clear : new Color(0.42f, 0.42f, 0.42f, 0.30f);
                var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = hit;
                // El hit transparente no muestra el tinte de selección del mando.
                if (dishCard.enabled) button.targetGraphic = dishCard;
                var colors = button.colors;
                colors.selectedColor = K.Gold;
                button.colors = colors;
                // Índice en el array original de recipes para selección
                int originalIndex = recipes.IndexOf(recipe);
                button.onClick.AddListener(() => { if (originalIndex >= 0) { selectedIndex = originalIndex; selectedRecipe = recipes[originalIndex]; RenderSelectedRecipe(); } });
                string duration = K.Duration(TimeFor(recipe));
                K.Shape(tile, "TinyClock", 29, 96, 18, 18, KitchenGlyph.Disc, new Color(0.7f, 0.88f, 0.96f));
                K.Shape(tile, "TinyClockFace", 29, 96, 13, 13, KitchenGlyph.Disc, new Color(0.08f, 0.27f, 0.4f));
                K.Shape(tile, "TinyClockHand", 29, 93, 1.6f, 7, KitchenGlyph.Rounded, Color.white).radius = 0;
                TrackThaw(recipe, K.Text(tile, "Duration", 102, 96, 146, 26, unlocked ? duration : $"Nivel {recipe.unlockLevel}", 19, new Color(0.75f, 0.91f, 0.98f)));
                AddFavorite(tile, recipe);
            }

            // Renderizar recetas bloqueadas al final
            for (int i = 0; i < blockedRecipes.Count; i++)
            {
                var recipe = blockedRecipes[i];
                int stripIndex = unlockedRecipes.Count + i; // posición en el strip (después de las desbloqueadas)
                float x = 92 + stripIndex * 184;
                var tile = K.Rect(stripContent, "RecipeBlocked_" + recipe.recipeID, x, 56, 180, 110);
                var halo = K.Shape(tile, "SelectedHalo", 90, 55, 150, 66, KitchenGlyph.Disc, new Color(0.77f, 1, 0.31f, 0.35f)); recipeHalos.Add(halo);recipeHaloIDs.Add(recipe.recipeID);
                K.Image(tile, "ApplianceMotif", 90, 73, 60, 54, appliance).color = new Color(0.3f, 0.3f, 0.3f, 0.7f);
                bool unlocked = Unlocked(recipe); // will be false
                Image dishCard = K.Image(tile, "Dish", 90, 44, 138, 85, recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
                if (!unlocked) dishCard.color = new Color(0.62f, 0.62f, 0.60f, 0.88f);
                var hit = tile.gameObject.AddComponent<Image>(); hit.color = unlocked ? Color.clear : new Color(0.42f, 0.42f, 0.42f, 0.30f);
                var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = hit;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                // Bloqueadas: no seleccionables. Al hacer clic no cambia la receta seleccionada.
                button.onClick.AddListener(() => { /* bloqueada, no hacer nada */ });
                // Desaturated overlay and locked label
                var desaturation = K.Shape(tile, "LockedDesaturation", 90, 44, 142, 88, KitchenGlyph.Rounded, new Color(0.31f, 0.33f, 0.32f, 0.52f));
                desaturation.radius = 12; desaturation.raycastTarget = false;
                K.Shape(tile, "LockedOverlay", 90, 52, 160, 96, KitchenGlyph.Rounded, new Color(0.08f, 0.09f, 0.09f, 0.78f)).radius = 12;
                K.Text(tile, "LockedLabel", 90, 48, 150, 34, "BLOQUEADA", 17, new Color(1f, 0.78f, 0.35f), true);
                var tooltip = tile.gameObject.AddComponent<RecipeLockTooltip>();
                tooltip.Configure($"Receta bloqueada. Sube al nivel {recipe.unlockLevel} para prepararla.");
                string duration = K.Duration(TimeFor(recipe));
                K.Shape(tile, "TinyClock", 29, 96, 18, 18, KitchenGlyph.Disc, new Color(0.7f, 0.88f, 0.96f));
                K.Shape(tile, "TinyClockFace", 29, 96, 13, 13, KitchenGlyph.Disc, new Color(0.08f, 0.27f, 0.4f));
                K.Shape(tile, "TinyClockHand", 29, 93, 1.6f, 7, KitchenGlyph.Rounded, Color.white).radius = 0;
                K.Text(tile, "Duration", 102, 96, 146, 26, $"Nivel {recipe.unlockLevel}", 19, new Color(0.75f, 0.91f, 0.98f));
                AddFavorite(tile, recipe);
            }

            strip.horizontalNormalizedPosition = 0;
        }

        private const int IngredientRowHeight = 188;
        private static int IngredientContentHeight(int count) => Mathf.Max(330, count * IngredientRowHeight);

        private void RenderSelectedRecipe()
        {
            navigationDirty = true;
            K.Clear(ingredients);K.Clear(recipeDetail);
            thawLabels.Remove(clock);
            if (expiredCount > 0 || discardedCount > 0)
            {
                var discard = K.Button(ingredients, "DiscardExpired", 225, 562, 394, 70,
                    DiscardCaption, DiscardExpired, K.Gold, K.Gold);
                var discardTxt = discard.GetComponentInChildren<Text>(true);
                if (discardTxt != null)
                {
                    discardTxt.fontSize = UIFontHelper.ScaleFontSize(19, 14);
                    UIFontHelper.RegisterScaledText(discardTxt, 19, 14);
                }
                discard.interactable = expiredCount > 0;
            }
            // H-18: alinear el halo por recipeID con el orden realmente renderizado.
            string selectedID=selectedRecipe!=null?selectedRecipe.recipeID:null;
            for(int i=0;i<recipeHalos.Count;i++)recipeHalos[i].gameObject.SetActive(i<recipeHaloIDs.Count&&recipeHaloIDs[i]==selectedID);
            if(selectedRecipe==null){dishImage.enabled=false;start.interactable=false;startLabel.text="Sin recetas";clock.text="";RefreshMobileContent();return;}
            var recipe=selectedRecipe;bool preparing=targetStation!=null&&targetStation.currentState==StationState.Preparing;
            string preparingName=targetStation!=null&&targetStation.currentRecipe!=null?targetStation.currentRecipe.recipeName:recipe.recipeName;
            guideText.text=preparing?$"Preparación en curso de {preparingName}. Cierra el panel para tocar los pasos sobre la estación.":$"{PrepareLine(recipe.recipeName)}. Revisa los ingredientes y toca ¡Comenzar!";dishImage.sprite=recipe.finishedDishSprite!=null?recipe.finishedDishSprite:recipe.icon;dishImage.enabled=dishImage.sprite!=null;
            int count=recipe.requiredIngredients!=null?recipe.requiredIngredients.Count:0;
            // Scroll keeps every ingredient reachable without compressing circles into illegible dots.
            var viewport=K.Rect(ingredients,"IngredientViewport",245,326,400,330);viewport.gameObject.AddComponent<RectMask2D>();
            var catcher=viewport.gameObject.AddComponent<Image>();catcher.color=new Color(0,0,0,0.001f);
            var scroller=viewport.gameObject.AddComponent<ScrollRect>();scroller.horizontal=false;scroller.vertical=true;scroller.movementType=ScrollRect.MovementType.Clamped;
            var content=K.Rect(viewport,"IngredientContent",0,0,400,IngredientContentHeight(count));content.pivot=new Vector2(0,1);content.anchoredPosition=Vector2.zero;scroller.viewport=viewport;scroller.content=content;
            for(int i=0;i<count;i++)
            {
                var req=recipe.requiredIngredients[i];if(req==null||req.ingredient==null)continue;
                int stock=InventoryManager.Instance!=null?InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID):0;bool enough=stock>=req.amount;
                float y=80+i*IngredientRowHeight;
                var circle=K.CircleButton(content,"Ingredient_"+i,117,y,140,()=>ShowIngredient(req),enough?new Color(0.48f,0.76f,0.18f):new Color(0.85f,0.32f,0.24f));circle.transition=Selectable.Transition.None;
                K.Image(circle.transform,"IngredientIcon",70,70,112,112,ResolveIngredientIcon(req.ingredient));
                K.Text(content,"Quantity_"+i,248,y+49,112,45,$"{stock}/{req.amount}",32,enough?new Color(0.59f,0.9f,0.26f):new Color(1,0.58f,0.42f));
                K.Text(content,"IngredientName_"+i,135,y+86,260,28,req.ingredient.ingredientName,16,K.Cream);
                if(enough)K.Shape(content,"Check_"+i,188,y+35,51,51,KitchenGlyph.Check,new Color(0.5f,0.85f,0.17f));
                var arrow=K.Shape(content,"IngredientArrow_"+i,320,y+4,160,47,KitchenGlyph.Arrow,new Color(0.67f,0.84f,0.92f),new Color(0.34f,0.56f,0.68f));
                arrow.rectTransform.localRotation=Quaternion.Euler(0,0,count<=2?(i==0?-22:12):0);
            }
            if(IngredientContentHeight(count)>330)K.Text(ingredients,"MoreIngredients",220,506,350,27,$"{count} ingredientes · Desliza para ver todos",15,K.Cream);
            var recipeNameText = K.Text(recipeDetail,"RecipeName",1100,268,350,60,recipe.recipeName,30,K.Cream);
            recipeNameText.resizeTextForBestFit = true;
            recipeNameText.resizeTextMinSize = 16;
            recipeNameText.resizeTextMaxSize = recipeNameText.fontSize;
            int stars=Stars(recipe);
            ApplianceOperation selectedOperation=null;if(targetAppliance!=null)operations.TryGetValue(recipe,out selectedOperation);
            bool hasMastery=selectedOperation==null||selectedOperation.kind==ApplianceOperationKind.Craft;
            for(int i=0;i<(hasMastery?3:0);i++)
            {
                K.Shape(recipeDetail,"StarRim_"+i,1038+i*62,318,58,58,KitchenGlyph.Star,new Color(0.61f,0.62f,0.58f));
                K.Shape(recipeDetail,"Star_"+i,1038+i*62,318,45,45,KitchenGlyph.Star,i<stars?K.Gold:new Color(0.2f,0.23f,0.22f));
            }
            int batches=hasMastery&&RecipeManager.Instance!=null?RecipeManager.Instance.GetCompletedBatches(recipe.recipeID):0;
            string mastery=!hasMastery?ProductionProfiles.Verb(selectedOperation.action):stars>=3?"¡Receta dominada!":$"{(targetAppliance!=null?"Elabora y recoge":"Cocina y entrega")} {Mathf.Max(0,CookingRules.NextMasteryGoal(batches)-batches)} veces más para la próxima estrella";
            K.Text(recipeDetail,"MasteryProgress",1100,374,330,70,mastery,21,new Color(1,0.88f,0.48f));
            K.Shape(recipeDetail,"ServingsPlate",991,435,37,15,KitchenGlyph.Disc,Color.white);
            K.Text(recipeDetail,"Servings",1117,435,250,35,selectedOperation!=null?$"{selectedOperation.amount} · {selectedOperation.Destination}":recipe.outputIngredient!=null?$"{recipe.outputAmount} · Inventario de insumos":"1 plato por tanda",selectedOperation!=null?17:22,K.Cream);
            K.Shape(recipeDetail,"Coin",990,475,28,28,KitchenGlyph.Disc,K.Gold,new Color(0.85f,0.55f,0.12f));
            K.Text(recipeDetail,"SaleReward",1117,475,250,35,selectedOperation!=null?(selectedOperation.craft!=null?$"+{selectedOperation.craft.experienceReward} XP":"Transferencia sin energía"):recipe.outputIngredient!=null?$"+{recipe.experienceReward} XP":VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice),selectedOperation!=null?18:24,new Color(1,0.88f,0.47f));
            K.Text(recipeDetail,"Efficiency",1100,517,305,30,hasMastery?$"Maestría: elaboración −{stars*5}%":"Conservación / almacenamiento",17,K.Cream);
            clock.text=recipe.cookTimeSeconds<=0?"Acción directa":K.Duration(TimeFor(recipe));
            string reason="Sin operación disponible";
            bool thawing = thawDeadlines.ContainsKey(recipe);
            if (thawing)
            {
                TrackThaw(recipe, clock);
                guideText.text = recipe.recipeName + ". Espera a que termine para recalentar.";
                reason = "Descongelando…";
            }
            bool canCook=!thawing&&!preparing&&(targetAppliance!=null?selectedOperation!=null&&targetAppliance.Check(selectedOperation,out reason):targetStation!=null&&targetStation.CanCook(recipe,out reason));start.interactable=canCook;
            startLabel.text=preparing?"Preparando…":canCook?"¡Comenzar!":!Unlocked(recipe)?$"Nivel {recipe.unlockLevel}":reason;
            int startBaseSize = canCook ? 38 : 24;
            startLabel.fontSize = UIFontHelper.ScaleFontSize(startBaseSize, 14);
            UIFontHelper.RegisterScaledText(startLabel, startBaseSize, 14);
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            RefreshMobileContent();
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

        private void BuildMobileView()
        {
            mobilePanelSprite=Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            mobileCardSprite=Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            mobileButtonSprite=Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            mobileSuccessSprite=Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");
            mobileRoot=MobileRect(view.transform,"PortraitCooking",0,0,1,1);
            mobileRoot.anchorMin=mobileRoot.anchorMax=mobileRoot.pivot=new Vector2(0.5f,0.5f);
            MobileSkin(mobileRoot,mobilePanelSprite,true);
            mobileStationTitle=MobileText(mobileRoot,"Station",20,true);
            mobileClose=MobileButton(mobileRoot,"CloseCooking","✕",Close,Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice"));
            var closeTxt=mobileClose.GetComponentInChildren<Text>();
            if(closeTxt!=null){closeTxt.text="✕";closeTxt.fontSize=UIFontHelper.ScaleFontSize(24, 14);UIFontHelper.RegisterScaledText(closeTxt, 24, 14);closeTxt.fontStyle=FontStyle.Bold;closeTxt.color=Color.white;}
            if(mobileClose!=null)mobileClose.transform.SetAsLastSibling();
            mobileActorStatus=MobileText(mobileRoot,"ActorStatus",14);
            mobileChef=MobileButton(mobileRoot,"ChooseChef","Chef",()=>SelectActor(false),mobileButtonSprite);
            mobileHelper=MobileButton(mobileRoot,"ChooseHelper","Ayudante",()=>SelectActor(true),mobileButtonSprite);
            mobileExperiment=MobileButton(mobileRoot,"OpenExperiment","🧪",OpenStationExperiment,mobileButtonSprite);
            var expTxt=mobileExperiment.GetComponentInChildren<Text>();
            if(expTxt!=null){expTxt.text="🧪";expTxt.fontSize=UIFontHelper.ScaleFontSize(20, 14);UIFontHelper.RegisterScaledText(expTxt, 20, 14);}
            mobileStart=MobileButton(mobileRoot,"StartCooking","¡Comenzar!",BeginSelected,mobileSuccessSprite);
            mobileStartLabel=mobileStart.GetComponentInChildren<Text>();
            mobileViewport=MobileRect(mobileRoot,"BodyViewport",0,0,1,1);
            var hit=mobileViewport.gameObject.AddComponent<Image>();hit.color=new Color(1,1,1,0.001f);
            mobileViewport.gameObject.AddComponent<RectMask2D>();
            mobileScroll=mobileViewport.gameObject.AddComponent<ScrollRect>();mobileScroll.horizontal=false;mobileScroll.vertical=true;
            mobileScroll.movementType=ScrollRect.MovementType.Clamped;mobileScroll.scrollSensitivity=36;
            mobileContent=MobileRect(mobileViewport,"BodyContent",0,0,1,1);
            mobileContent.anchorMin=new Vector2(0,1);mobileContent.anchorMax=new Vector2(1,1);mobileContent.pivot=new Vector2(0,1);
            var layout=mobileContent.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=10;
            layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
            layout.padding=new RectOffset(0,0,0,12);
            mobileContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            mobileScroll.content=mobileContent;mobileScroll.viewport=mobileViewport;
            mobileRoot.gameObject.SetActive(false);
        }

        private void LayoutMobileView()
        {
            mobileRoot.sizeDelta=new Vector2(mobileWidth,mobileHeight);
            MobilePlace(mobileStationTitle.rectTransform,16,12,mobileWidth-120,56);
            MobilePlace(mobileClose.transform as RectTransform,mobileWidth-96,16,80,48);
            if(mobileClose!=null)mobileClose.transform.SetAsLastSibling();
            MobilePlace(mobileViewport,16,82,mobileWidth-32,Mathf.Max(48,mobileHeight-260));
            mobileContent.sizeDelta=new Vector2(0,mobileContent.sizeDelta.y);
            MobilePlace(mobileActorStatus.rectTransform,16,mobileHeight-166,mobileWidth-32,34);
            float actorWidth=(mobileWidth-40)/2;
            MobilePlace(mobileChef.transform as RectTransform,16,mobileHeight-124,actorWidth,48);
            MobilePlace(mobileHelper.transform as RectTransform,24+actorWidth,mobileHeight-124,actorWidth,48);
            MobilePlace(mobileExperiment.transform as RectTransform,16,mobileHeight-68,56,52);
            MobilePlace(mobileStart.transform as RectTransform,80,mobileHeight-68,mobileWidth-96,52);
        }

        private void RefreshMobileContent()
        {
            if(mobileContent==null||mobileWidth<=0)return;
            float position=mobileScroll.verticalNormalizedPosition;
            string id=selectedRecipe!=null?selectedRecipe.recipeID:"";
            bool changed=mobileRecipeID!=id;mobileRecipeID=id;
            navigationDirty = true;
            if (thawDeadlines.Count > 0)
            {
                foreach (var text in mobileContent.GetComponentsInChildren<Text>(true)) thawLabels.Remove(text);
            }
            K.Clear(mobileContent);
            mobileStationTitle.text=stationTitleText.text;
            mobileActorStatus.text=selectionText.text;
            mobileStart.interactable=start.interactable;
            mobileStartLabel.text=start.interactable?"¡Comenzar!":selectedRecipe==null?"Sin recetas":"No disponible";
            float width=mobileWidth-32;
            if (expiredCount > 0 || discardedCount > 0)
            {
                var label = MobileTextCard("DiscardExpired", DiscardCaption, 17, 64, true);
                var discard = label.transform.parent.gameObject.AddComponent<Button>();
                discard.targetGraphic = discard.GetComponent<Image>();
                discard.interactable = expiredCount > 0;
                discard.onClick.AddListener(DiscardExpired);
            }
            if(selectedRecipe==null){MobileTextCard("EmptyRecipes","No hay recetas disponibles para esta estación.",16,64);return;}

            var recipe=selectedRecipe;
            var hero=MobileCard("SelectedRecipe",132);
            MobileImage(hero,"Dish",12,14,104,104,dishImage.sprite);
            MobileImage(hero,"Appliance",124,22,80,88,stationImage.sprite);
            var name=MobileText(hero,"RecipeName",20,true);name.text=recipe.recipeName;
            float nameWidth=Mathf.Max(80,width-226);
            MobilePlace(name.rectTransform,214,12,nameWidth,56);
            float nameHeight=Mathf.Max(50,Mathf.Ceil(name.preferredHeight)+4);
            MobilePlace(name.rectTransform,214,12,nameWidth,nameHeight);
            var duration=MobileText(hero,"Duration",16);duration.text="Tiempo: "+clock.text;TrackThaw(recipe,duration);
            MobilePlace(duration.rectTransform,214,18+nameHeight,nameWidth,46);
            hero.GetComponent<LayoutElement>().preferredHeight=Mathf.Max(132,nameHeight+76);
            MobileTextCard("RecipeGuide",guideText.text,16,64);
            if(!start.interactable)MobileTextCard("RecipeBlock","No disponible: "+startLabel.text,16,56);

            MobileTextCard("IngredientsHeading","Ingredientes · disponible / necesario",18,42,true);
            int count=0;
            if(recipe.requiredIngredients!=null)foreach(var requirement in recipe.requiredIngredients)
            {
                if(requirement==null||requirement.ingredient==null)continue;
                var req=requirement;
                int stock=InventoryManager.Instance!=null?InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID):0;
                var row=MobileCard("Ingredient_"+count,76);
                MobileImage(row,"Icon",10,10,56,56,ResolveIngredientIcon(req.ingredient));
                var caption=MobileText(row,"IngredientName",17,true);caption.text=req.ingredient.ingredientName;
                MobilePlace(caption.rectTransform,80,10,width-216,56);
                float rowHeight=Mathf.Max(76,Mathf.Ceil(caption.preferredHeight)+20);
                row.GetComponent<LayoutElement>().preferredHeight=rowHeight;
                MobilePlace(caption.rectTransform,80,10,width-216,rowHeight-20);
                var quantity=MobileText(row,"Stock",18,true);quantity.text=$"{stock} / {req.amount}";
                quantity.color=stock>=req.amount?new Color(0.17f,0.35f,0.10f):new Color(0.64f,0.13f,0.09f);
                MobilePlace(quantity.rectTransform,width-126,10,114,rowHeight-20);quantity.alignment=TextAnchor.MiddleCenter;
                var button=row.gameObject.AddComponent<Button>();button.targetGraphic=row.GetComponent<Image>();
                button.onClick.AddListener(()=>ShowIngredient(req));UIFontHelper.SetupButton(button);count++;
            }
            if(count==0)MobileTextCard("NoIngredients","Esta operación no registra ingredientes adicionales.",16,56);

            int stars=Stars(recipe);
            ApplianceOperation op=null;if(targetAppliance!=null)operations.TryGetValue(recipe,out op);
            bool mastery=op==null||op.kind==ApplianceOperationKind.Craft;
            int batches=mastery&&RecipeManager.Instance!=null?RecipeManager.Instance.GetCompletedBatches(recipe.recipeID):0;
            string progress=!mastery?ProductionProfiles.Verb(op.action):stars>=3?"¡Receta dominada!":$"Faltan {Mathf.Max(0,CookingRules.NextMasteryGoal(batches)-batches)} tandas para la próxima estrella.";
            string serving=op!=null?$"{op.amount} · {op.Destination}":recipe.outputIngredient!=null?$"{recipe.outputAmount} · Inventario de insumos":"1 plato por tanda";
            string reward=op!=null?(op.craft!=null?$"{op.craft.experienceReward} XP":"Transferencia sin energía"):recipe.outputIngredient!=null?$"{recipe.experienceReward} XP":VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice);
            MobileTextCard("MasteryAndOutput",(mastery?$"Maestría: {stars} estrellas\n":"")+progress+"\n"+serving+"\nRecompensa: "+reward+(mastery?$"\nElaboración: −{stars*5}%":""),16,104);
            MobileTextCard("RecipesHeading","Recetas · desliza para elegir",18,42,true);
            BuildMobileRecipes(width);
            LayoutRebuilder.ForceRebuildLayoutImmediate(mobileContent);
            mobileScroll.StopMovement();mobileScroll.verticalNormalizedPosition=changed?1:position;
        }

        private void BuildMobileRecipes(float width)
        {
            var viewport=MobileCard("RecipeCarousel",158);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.horizontal=true;scroll.vertical=false;
            scroll.movementType=ScrollRect.MovementType.Clamped;
            var content=MobileRect(viewport,"Recipes",0,0,Mathf.Max(width,recipes.Count*156f-8),158);
            scroll.viewport=viewport;scroll.content=content;
            float tileHeight=158;
            for(int i=0;i<recipes.Count;i++)
            {
                int index=i;var recipe=recipes[i];
                var tile=MobileRect(content,"Recipe_"+recipe.recipeID,i*156,0,148,158);
                MobileSkin(tile,i==selectedIndex?PrimaryButtonSprite():mobileCardSprite,true);
                MobileImage(tile,"Dish",30,8,88,76,recipe.finishedDishSprite!=null?recipe.finishedDishSprite:recipe.icon);
                var name=MobileText(tile,"Name",14,true);name.text=recipe.recipeName;
                MobilePlace(name.rectTransform,8,88,132,44);name.alignment=TextAnchor.MiddleCenter;
                float titleHeight=Mathf.Max(44,Mathf.Ceil(name.preferredHeight)+4);
                MobilePlace(name.rectTransform,8,88,132,titleHeight);
                var time=MobileText(tile,"TimeOrLevel",14);time.text=Unlocked(recipe)?K.Duration(TimeFor(recipe)):$"Nivel {recipe.unlockLevel}";
                TrackThaw(recipe,time);MobilePlace(time.rectTransform,8,92+titleHeight,132,22);time.alignment=TextAnchor.MiddleCenter;
                tileHeight=Mathf.Max(tileHeight,122+titleHeight);
                var button=tile.gameObject.AddComponent<Button>();button.targetGraphic=tile.GetComponent<Image>();
                button.onClick.AddListener(()=>{selectedIndex=index;selectedRecipe=recipes[index];RenderSelectedRecipe();});UIFontHelper.SetupButton(button);
                AddFavorite(tile, recipe);
            }
            viewport.GetComponent<LayoutElement>().preferredHeight=tileHeight;
            content.sizeDelta=new Vector2(content.sizeDelta.x,tileHeight);
            foreach(Transform child in content){var tile=child as RectTransform;tile.sizeDelta=new Vector2(tile.sizeDelta.x,tileHeight);}
            scroll.horizontalNormalizedPosition=recipes.Count>1?(float)selectedIndex/(recipes.Count-1):0;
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
