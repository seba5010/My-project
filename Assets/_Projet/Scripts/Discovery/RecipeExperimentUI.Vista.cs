using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.Discovery
{
    public sealed partial class RecipeExperimentUI
    {
        private static readonly Color ColorWoodFrame = new Color(0.32f, 0.20f, 0.11f, 1f);
        private static readonly Color ColorWoodDark = new Color(0.18f, 0.10f, 0.05f, 1f);
        private static readonly Color ColorGold = new Color(1f, 0.83f, 0.42f, 1f);
        private static readonly Color ColorInk = UIDesignTheme.ColorTextDark;
        private static readonly Color ColorCream = new Color(1f, 0.96f, 0.84f, 1f);
        private static readonly Color ColorGreenRibbon = new Color(0.20f, 0.50f, 0.22f, 1f);
        private static readonly Color ColorOrangeRibbon = new Color(0.82f, 0.42f, 0.10f, 1f);
        private static readonly Color ColorBadgeGreen = new Color(0.22f, 0.58f, 0.22f, 1f);
        private static readonly Color ColorBadgeRed = new Color(0.76f, 0.20f, 0.16f, 1f);
        private static readonly Color ColorRecess = new Color(0.84f, 0.76f, 0.60f, 1f);
        private static readonly Color ColorPlaque = new Color(0.95f, 0.89f, 0.74f, 1f);

        private static Sprite s_woodPanel, s_parchmentPanel, s_btnPrimary, s_btnSecondary, s_btnSuccess, s_btnDanger;
        private static Sprite s_iconCoin, s_iconStar, s_bgKitchen, s_mentorPortrait;

        private Canvas overlayCanvas;
        private CanvasScaler overlayScaler;
        private RectTransform artboard;
        private Button closeButton;

        // Cabecera y guía
        private Image stationHeaderImage;
        private Text stationTitleText;
        private Image portraitImg;
        private Text guideText;

        // Izquierda: Tu Despensa
        private ScrollRect pantryScroll;
        private RectTransform pantryContent;
        private GameObject emptyPantryRoot;
        private Text emptyPantryText;
        private GameObject pantryMoreHint;
        private readonly Dictionary<string, PantryCardSlot> pantrySlots = new Dictionary<string, PantryCardSlot>(StringComparer.Ordinal);
        private readonly List<string> pantryOrder = new List<string>();

        // Centro: Equipo, bandeja, técnicas y acciones
        private Image stationCenterImage;
        private RectTransform trayContainer;
        private Text trayEmptyPromptText;
        private Text trayCounterText;
        private RectTransform techniquesContainer;
        private GameObject singleTechniquePlaque;
        private Text singleTechniqueLabel;
        private Button tryButton;
        private Image tryButtonImg;
        private Outline tryButtonOutline;
        private Text tryButtonLabel;
        private Button clearButton;
        private Text tryWarningText;
        private Image resultJumpIcon;
        private RectTransform resultJumpRect;
        private float resultJumpTimer = -1f;

        // Derecha: La Receta Secreta
        private Image secretDishImage;
        private Text secretNameText;
        private Text secretRiddleText;
        private RectTransform secretSlotsContainer;
        private Text secretTechText;
        private Text secretLevelText;
        private Text secretStationText;
        private Text secretFragmentsText;
        private readonly List<RectTransform> confirmedSlotRects = new List<RectTransform>();
        private float confirmedPulseTimer = -1f;

        // Abajo: Tira de páginas
        private ScrollRect stripScroll;
        private RectTransform stripContent;
        private Button prevStripBtn, nextStripBtn;
        private readonly List<StripCardSlot> stripCards = new List<StripCardSlot>();

        // Capa de Descubrimiento
        private RectTransform discoveryRoot;
        private Image discoveryRaysImg;
        private Image discoveryDishImg;
        private RectTransform discoveryDishRect;
        private Text discoveryTitleText;
        private Text discoveryPriceText;
        private Text discoveryNoticeText;
        private Button discoveryCookBtn;
        private Button discoveryContinueBtn;
        private RecipeSO discoveryRecipe;
        private float discoveryAnimTimer = -1f;

        private Rect lastFitSafeArea;
        private int lastFitScreenW = -1, lastFitScreenH = -1;
        private float lastFitScale = -1f;

        private sealed class PantryCardSlot
        {
            public string ingredientID;
            public GameObject root;
            public Image bg;
            public Image icon;
            public Text nameText;
            public Text countText;
            public GameObject confirmedMark;
            public GameObject discardedMark;
            public Button button;
        }

        private sealed class StripCardSlot
        {
            public RecipeSO recipe;
            public RectTransform root;
            public Image bg;
            public Image border;
            public Image icon;
            public Text titleText;
            public Text progressText;
            public GameObject lockBadge;
            public Text lockLevelText;
        }

        private static void EnsureSpritesLoaded()
        {
            if (s_woodPanel == null) s_woodPanel = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (s_parchmentPanel == null) s_parchmentPanel = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (s_btnPrimary == null) s_btnPrimary = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            if (s_btnSecondary == null) s_btnSecondary = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (s_btnSuccess == null) s_btnSuccess = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");
            if (s_btnDanger == null) s_btnDanger = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
            if (s_iconCoin == null) s_iconCoin = Resources.Load<Sprite>("UI/Icons/ui_icon_coin_3d");
            if (s_iconStar == null) s_iconStar = Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d");
            if (s_bgKitchen == null) s_bgKitchen = VsPiezas.Una("fondo_cocina");
            if (s_mentorPortrait == null) s_mentorPortrait = Resources.Load<Sprite>("UI/chef_mentor_portrait");
        }

        private void EnsureBuilt()
        {
            if (built) return;
            built = true;
            EnsureSpritesLoaded();

            overlayCanvas = GetComponent<Canvas>();
            overlayScaler = GetComponent<CanvasScaler>();

            // Fondo oscurecido interactivo para cerrar al tocar fuera
            var shade = CreateCasilla(transform, "RestaurantDim", 0, 0, 1, 1, new Color(0.08f, 0.04f, 0.02f, 0.92f));
            var shadeRt = shade.rectTransform;
            shadeRt.anchorMin = Vector2.zero;
            shadeRt.anchorMax = Vector2.one;
            shadeRt.offsetMin = shadeRt.offsetMax = Vector2.zero;
            shade.raycastTarget = true;
            var shadeBtn = shade.gameObject.AddComponent<Button>();
            shadeBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            shadeBtn.targetGraphic = shade;
            shadeBtn.onClick.AddListener(Close);

            var bgKitchen = CreateFullscreenImage(transform, "KitchenBackdrop", s_bgKitchen, new Color(0.88f, 0.78f, 0.68f, 1f));
            if (bgKitchen != null && s_bgKitchen != null)
            {
                var fitter = bgKitchen.gameObject.AddComponent<AspectRatioFitter>();
                fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio = s_bgKitchen.rect.width / Mathf.Max(1f, s_bgKitchen.rect.height);
            }

            var warmTint = K.Shape(transform, "WarmDimTint", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0.10f, 0.05f, 0.02f, 0.62f));
            warmTint.rectTransform.anchorMin = Vector2.zero;
            warmTint.rectTransform.anchorMax = Vector2.one;
            warmTint.rectTransform.offsetMin = warmTint.rectTransform.offsetMax = Vector2.zero;
            warmTint.radius = 0;
            warmTint.raycastTarget = false;

            artboard = K.Rect(transform, "ExperimentComposition", 0, 0, 1350, 727);
            artboard.anchorMin = artboard.anchorMax = new Vector2(0.5f, 0.5f);
            artboard.anchoredPosition = Vector2.zero;

            var boardHit = K.Shape(artboard, "BoardHit", 675, 363.5f, 1350, 727, KitchenGlyph.Rounded, Color.clear);
            boardHit.radius = 0;
            boardHit.raycastTarget = true;

            BuildHeader();
            BuildGuide();
            BuildLeftPantryPanel();
            BuildCenterStage();
            BuildRightSecretPanel();
            BuildBottomStrip();
            BuildDiscoveryOverlay();

            if (closeButton != null) closeButton.transform.SetAsLastSibling();
        }

        private void BuildHeader()
        {
            var sign = CreateWoodBoard(artboard, "HeaderSign", 386, 56, 700, 90);
            AddRivets(sign.rectTransform, 700, 90);

            var iconSlot = CreateCasillaCenter(sign.rectTransform, "StationIconSlot", -294, 0, 68, 68, ColorWoodDark);
            stationHeaderImage = CreateSpriteImage(iconSlot.rectTransform, "HeaderStationIcon", 0, 0, 56, 56, null);

            stationTitleText = CreateStyledText(sign.rectTransform, "StationName", 40, 0, 576, 66,
                "Experimentar: Cocina", 30, ColorGold, TextAnchor.MiddleCenter, true, true, 16, 32);
            AddOutline(stationTitleText, ColorWoodDark, 2.5f);

            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGo.transform.SetParent(artboard, false);
            var closeRt = (RectTransform)closeGo.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0, 1);
            closeRt.pivot = new Vector2(0.5f, 0.5f);
            closeRt.anchoredPosition = new Vector2(1304, -46);
            closeRt.sizeDelta = new Vector2(54, 54);
            var closeImg = closeGo.GetComponent<Image>();
            closeImg.sprite = s_btnDanger != null ? s_btnDanger : VsEfectos.Casilla;
            closeImg.type = Image.Type.Sliced;
            if (s_btnDanger == null) closeImg.color = ColorBadgeRed;
            closeImg.raycastTarget = true;
            closeButton = closeGo.GetComponent<Button>();
            closeButton.targetGraphic = closeImg;
            closeButton.onClick.AddListener(Close);
            UIFontHelper.SetupButton(closeButton, 1.08f, 0.92f);

            var closeTxt = CreateStyledText(closeGo.transform, "Cross", 0, 0, 48, 48, "X", 24, Color.white, TextAnchor.MiddleCenter, false, false, 16, 24);
            AddOutline(closeTxt, ColorWoodDark, 2f);
        }

        private void BuildGuide()
        {
            var guide = K.Rect(artboard, "Guide", 675, 363.5f, 1350, 727);
            K.Shape(guide, "PortraitShadow", 796, 60, 86, 86, KitchenGlyph.Disc, new Color(0f, 0f, 0f, 0.42f));
            K.Shape(guide, "PortraitRim", 796, 57, 84, 84, KitchenGlyph.Disc, ColorGold, new Color(0.74f, 0.52f, 0.14f));
            var disc = K.Shape(guide, "PortraitMask", 796, 57, 72, 72, KitchenGlyph.Disc, new Color(0.24f, 0.36f, 0.34f));
            var mask = disc.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            portraitImg = K.Image(disc.transform, "Portrait", 36, 36, 76, 76, s_mentorPortrait);

            var bubble = CreateNineSlice(guide, "SpeechPaper", 1054, 57, 420, 88, s_parchmentPanel, Color.white);
            guideText = CreateStyledText(bubble.rectTransform, "GuideWords", 0, 0, 390, 74,
                "Combina ingredientes para descubrir recetas secretas.", 18, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 20);
            guideText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void BuildLeftPantryPanel()
        {
            var leftRoot = K.Rect(artboard, "LeftPanelRoot", 228, 348, 420, 456);
            CreateCasillaCenter(leftRoot, "PantryShadow", 4, -6, 420, 456, new Color(0f, 0f, 0f, 0.48f));
            CreateNineSliceCenter(leftRoot, "PantryWood", 0, 0, 420, 456, s_woodPanel, Color.white);
            CreateNineSliceCenter(leftRoot, "PantryParchment", 0, -6, 392, 422, s_parchmentPanel, Color.white);
            CreateRibbon(leftRoot, "PantryRibbon", 0, 218, 344, 44, ColorGreenRibbon, "TU DESPENSA");

            var vpGo = new GameObject("PantryViewport", typeof(RectTransform), typeof(Image), typeof(RectMask2D), typeof(ScrollRect));
            vpGo.transform.SetParent(leftRoot, false);
            var vpRt = (RectTransform)vpGo.transform;
            vpRt.anchoredPosition = new Vector2(0, -10);
            vpRt.sizeDelta = new Vector2(380, 380);
            var vpImg = vpGo.GetComponent<Image>();
            vpImg.sprite = VsEfectos.Casilla;
            vpImg.type = Image.Type.Sliced;
            vpImg.color = new Color(0f, 0f, 0f, 0.001f);

            pantryScroll = vpGo.GetComponent<ScrollRect>();
            pantryScroll.horizontal = false;
            pantryScroll.vertical = true;
            pantryScroll.movementType = ScrollRect.MovementType.Clamped;
            pantryScroll.scrollSensitivity = 28f;
            pantryScroll.onValueChanged.AddListener(_ => UpdatePantryScrollHint());

            var contentGo = new GameObject("PantryContent", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(vpRt, false);
            pantryContent = (RectTransform)contentGo.transform;
            pantryContent.anchorMin = pantryContent.anchorMax = new Vector2(0, 1);
            pantryContent.pivot = new Vector2(0, 1);
            pantryContent.sizeDelta = new Vector2(380, 380);

            var grid = contentGo.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(118, 120);
            grid.spacing = new Vector2(8, 6);
            grid.padding = new RectOffset(5, 5, 4, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            var fitter = contentGo.GetComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            pantryScroll.viewport = vpRt;
            pantryScroll.content = pantryContent;

            var hintPlaque = CreateCasillaCenter(leftRoot, "PantryMoreHint", 0, -210, 240, 24, new Color(0.14f, 0.08f, 0.05f, 0.90f));
            CreateStyledText(hintPlaque.rectTransform, "Text", 0, 0, 232, 22,
                "▼ Más ingredientes abajo", 14, ColorCream, TextAnchor.MiddleCenter, false, true, 14, 15);
            pantryMoreHint = hintPlaque.gameObject;
            pantryMoreHint.SetActive(false);

            // Estado sin despensa
            emptyPantryRoot = new GameObject("EmptyPantry", typeof(RectTransform));
            emptyPantryRoot.transform.SetParent(leftRoot, false);
            var emptyRt = (RectTransform)emptyPantryRoot.transform;
            emptyRt.anchoredPosition = new Vector2(0, -14);
            emptyRt.sizeDelta = new Vector2(360, 320);

            emptyPantryText = CreateStyledText(emptyRt, "EmptyText", 0, 40, 340, 160,
                "Tu despensa está vacía. Compra ingredientes en la tienda del teléfono o cosecha en el huerto.",
                18, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 20);
            emptyPantryText.horizontalOverflow = HorizontalWrapMode.Wrap;

            CreateStyledButton(emptyRt, "BtnGoShop", 0, -90, 260, 52, "Ir a la tienda",
                s_btnPrimary, ColorBadgeGreen, OpenShopFromEmptyPantry, 18);
            emptyPantryRoot.SetActive(false);
        }

        private void BuildCenterStage()
        {
            var stage = K.Rect(artboard, "CenterStage", 675, 348, 450, 456);

            // Ventana de cocina
            CreateCasillaCenter(stage, "WindowShadow", 4, 96, 424, 240, new Color(0f, 0f, 0f, 0.48f));
            CreateCasillaCenter(stage, "WindowOuterFrame", 0, 102, 424, 240, ColorWoodDark);
            CreateCasillaCenter(stage, "WindowGoldFrame", 0, 102, 412, 228, ColorGold);
            var windowMask = CreateCasillaCenter(stage, "WindowMask", 0, 102, 398, 214, new Color(0.18f, 0.12f, 0.09f, 1f));
            windowMask.gameObject.AddComponent<RectMask2D>();

            var wall = CreateSpriteImage(windowMask.rectTransform, "WindowKitchenWall", 0, 12, 450, 260, s_bgKitchen);
            if (wall != null) wall.color = new Color(0.82f, 0.75f, 0.68f, 1f);
            CreateCasillaCenter(windowMask.rectTransform, "WindowFloor", 0, -82, 398, 56, new Color(0.24f, 0.15f, 0.10f, 0.85f));

            stationCenterImage = CreateSpriteImage(stage, "SelectedAppliance", 0, 36, 156, 112, null);

            // Bandeja de madera oscura sobre el equipo (8 casillas fijas >= 44 px)
            var trayBg = CreateCasillaCenter(stage, "MixTray", 0, 158, 394, 84, ColorWoodDark);
            CreateCasillaCenter(trayBg.rectTransform, "MixTrayInner", 0, 0, 386, 76, new Color(0.24f, 0.14f, 0.08f, 0.94f));
            trayEmptyPromptText = CreateStyledText(trayBg.rectTransform, "TrayEmptyPrompt", -46, 28, 276, 22,
                "Toca un ingrediente de tu despensa", 14, ColorCream, TextAnchor.MiddleCenter, false, true, 14, 15);

            trayContainer = K.Rect(stage, "TrayItems", 225, 81, 382, 54);
            var trayLayout = trayContainer.gameObject.AddComponent<GridLayoutGroup>();
            trayLayout.cellSize = new Vector2(44, 48);
            trayLayout.spacing = new Vector2(4, 4);
            trayLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            trayLayout.constraintCount = 8;
            trayLayout.childAlignment = TextAnchor.MiddleCenter;

            var countBadge = CreateCasillaCenter(stage, "TrayCountBadge", 144, 186, 88, 22, new Color(0.14f, 0.08f, 0.05f, 0.92f));
            trayCounterText = CreateStyledText(countBadge.rectTransform, "TrayCounter", 0, 0, 80, 20,
                "0 de 8", 15, ColorCream, TextAnchor.MiddleCenter, false, true, 14, 16);

            // Icono de resultado que salta desde el equipo sin tapar las casillas
            resultJumpIcon = CreateSpriteImage(stage, "ResultJumpIcon", 0, 62, 64, 64, null);
            resultJumpRect = resultJumpIcon != null ? resultJumpIcon.rectTransform : null;
            if (resultJumpIcon != null) resultJumpIcon.enabled = false;

            // Técnicas permitidas (separadas del marco dorado)
            techniquesContainer = K.Rect(stage, "TechniquesGroup", 225, 266, 420, 44);
            var techLayout = techniquesContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            techLayout.spacing = 10;
            techLayout.childAlignment = TextAnchor.MiddleCenter;
            techLayout.childControlWidth = false;
            techLayout.childControlHeight = false;

            var techPlaque = CreateCasillaCenter(stage, "TechniquePlaque", 0, -38, 250, 32, new Color(0.10f, 0.06f, 0.04f, 0.78f));
            singleTechniquePlaque = techPlaque.gameObject;
            singleTechniqueLabel = CreateStyledText(techPlaque.rectTransform, "TechniqueLabel", 0, 0, 236, 30,
                "", 18, ColorCream, TextAnchor.MiddleCenter, true, true, 16, 20);
            singleTechniquePlaque.SetActive(false);

            // Botones PROBAR (verde o gris café visible si está apagado) y VACIAR (chico)
            tryButton = CreateStyledButton(stage, "BtnTry", -58, -94, 260, 56, "PROBAR",
                s_btnSuccess, ColorBadgeGreen, AttemptExperiment, 24);
            tryButtonImg = tryButton.GetComponent<Image>();
            tryButtonLabel = tryButton.GetComponentInChildren<Text>(true);
            var tryCb = tryButton.colors;
            tryCb.disabledColor = Color.white;
            tryButton.colors = tryCb;
            tryButtonOutline = tryButton.gameObject.AddComponent<Outline>();
            tryButtonOutline.effectColor = new Color(0.58f, 0.48f, 0.36f, 0.90f);
            tryButtonOutline.effectDistance = new Vector2(2f, -2f);
            tryButtonOutline.enabled = false;

            clearButton = CreateStyledButton(stage, "BtnClear", 142, -94, 118, 52, "VACIAR",
                s_btnSecondary, ColorWoodFrame, ClearTray, 18);

            var warnPlaque = CreateCasillaCenter(stage, "LossWarningPlaque", 0, -148, 360, 28, new Color(0.10f, 0.06f, 0.04f, 0.78f));
            tryWarningText = CreateStyledText(warnPlaque.rectTransform, "LossWarning", 0, 0, 348, 26,
                "Si no resulta, pierdes lo que pusiste.", 16, ColorCream, TextAnchor.MiddleCenter, true, true, 16, 16);
        }

        private void BuildRightSecretPanel()
        {
            var rightRoot = K.Rect(artboard, "RightPanelRoot", 1122, 348, 420, 456);
            CreateCasillaCenter(rightRoot, "SecretShadow", 4, -6, 420, 456, new Color(0f, 0f, 0f, 0.48f));
            CreateNineSliceCenter(rightRoot, "SecretWood", 0, 0, 420, 456, s_woodPanel, Color.white);
            CreateNineSliceCenter(rightRoot, "SecretParchment", 0, -6, 392, 422, s_parchmentPanel, Color.white);
            CreateRibbon(rightRoot, "SecretRibbon", 0, 218, 344, 44, ColorOrangeRibbon, "LA RECETA SECRETA");

            var detail = K.Rect(rightRoot, "SecretDetail", 210, 228, 390, 420);

            secretDishImage = CreateSpriteImage(detail, "SecretDish", 0, 134, 88, 88, null);

            secretNameText = CreateStyledText(detail, "SecretName", 0, 74, 366, 40,
                "???", 22, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 24);
            secretNameText.horizontalOverflow = HorizontalWrapMode.Wrap;

            secretRiddleText = CreateStyledText(detail, "SecretRiddle", 0, 22, 360, 62,
                "", 16, new Color(0.28f, 0.18f, 0.10f, 1f), TextAnchor.MiddleCenter, false, true, 16, 17);
            secretRiddleText.horizontalOverflow = HorizontalWrapMode.Wrap;

            secretSlotsContainer = K.Rect(detail, "IngredientSlots", 195, 250, 360, 62);
            var slotLayout = secretSlotsContainer.gameObject.AddComponent<HorizontalLayoutGroup>();
            slotLayout.spacing = 8;
            slotLayout.childAlignment = TextAnchor.MiddleCenter;
            slotLayout.childControlWidth = false;
            slotLayout.childControlHeight = false;

            secretTechText = CreateStyledText(detail, "SecretTech", 0, -82, 356, 30,
                "Técnica: ?", 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 18);

            secretLevelText = CreateStyledText(detail, "SecretLevel", 0, -114, 356, 28,
                "Nivel mínimo: 1", 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 18);

            secretStationText = CreateStyledText(detail, "SecretStation", 0, -146, 356, 30,
                "", 16, ColorBadgeRed, TextAnchor.MiddleCenter, false, true, 16, 18);

            secretFragmentsText = CreateStyledText(detail, "SecretFragments", 0, -180, 356, 48,
                "", 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 16);
            secretFragmentsText.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void BuildBottomStrip()
        {
            var shelf = K.Rect(artboard, "SecretShelfRoot", 675, 654, 1310, 130);
            CreateCasillaCenter(shelf, "ShelfShadow", 0, -6, 1310, 130, new Color(0f, 0f, 0f, 0.55f));
            CreateWoodBoardCenter(shelf, "ShelfWood", 0, 0, 1310, 130);

            var vpGo = new GameObject("SecretCarousel", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            vpGo.transform.SetParent(shelf, false);
            var vpRt = (RectTransform)vpGo.transform;
            vpRt.sizeDelta = new Vector2(1140, 122);
            var vpImg = vpGo.GetComponent<Image>();
            vpImg.sprite = VsEfectos.Casilla;
            vpImg.type = Image.Type.Sliced;
            vpImg.color = new Color(0f, 0f, 0f, 0.001f);

            stripScroll = vpGo.GetComponent<ScrollRect>();
            stripScroll.horizontal = true;
            stripScroll.vertical = false;
            stripScroll.movementType = ScrollRect.MovementType.Clamped;
            stripScroll.onValueChanged.AddListener(_ => UpdateStripArrows());

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(vpRt, false);
            stripContent = (RectTransform)contentGo.transform;
            stripContent.anchorMin = stripContent.anchorMax = new Vector2(0, 1);
            stripContent.pivot = new Vector2(0, 1);
            stripContent.sizeDelta = new Vector2(1140, 122);

            stripScroll.viewport = vpRt;
            stripScroll.content = stripContent;

            prevStripBtn = CreateShelfArrow(shelf, "PrevStrip", -612, "<", () => PageStrip(-1));
            nextStripBtn = CreateShelfArrow(shelf, "NextStrip", 612, ">", () => PageStrip(1));
        }

        private void BuildDiscoveryOverlay()
        {
            var ovGo = new GameObject("DiscoveryOverlay", typeof(RectTransform));
            ovGo.transform.SetParent(artboard, false);
            discoveryRoot = (RectTransform)ovGo.transform;
            discoveryRoot.anchorMin = Vector2.zero;
            discoveryRoot.anchorMax = Vector2.one;
            discoveryRoot.offsetMin = discoveryRoot.offsetMax = Vector2.zero;

            var veil = CreateCasillaCenter(discoveryRoot, "DiscoveryVeil", 0, 0, 1400, 800, new Color(0.05f, 0.03f, 0.02f, 0.84f));
            veil.raycastTarget = true;

            var card = CreateNineSliceCenter(discoveryRoot, "DiscoveryCard", 0, 0, 620, 480, s_woodPanel, Color.white);
            CreateNineSliceCenter(card.rectTransform, "DiscoveryInner", 0, 0, 588, 448, s_parchmentPanel, Color.white);
            CreateRibbon(card.rectTransform, "DiscoveryRibbon", 0, 224, 380, 48, ColorOrangeRibbon, "RECETA NUEVA");

            discoveryRaysImg = CreateSpriteImage(card.rectTransform, "GoldenRays", 0, 56, 230, 230, VsEfectos.Brillo);
            if (discoveryRaysImg != null) discoveryRaysImg.color = new Color(1f, 0.84f, 0.25f, 0.85f);

            discoveryDishImg = CreateSpriteImage(card.rectTransform, "DiscoveredDish", 0, 56, 136, 136, null);
            discoveryDishRect = discoveryDishImg != null ? discoveryDishImg.rectTransform : null;

            discoveryTitleText = CreateStyledText(card.rectTransform, "DiscoveredName", 0, -48, 520, 48,
                "", 28, ColorInk, TextAnchor.MiddleCenter, false, true, 18, 30);

            var pricePlaque = CreateCasillaCenter(card.rectTransform, "PricePlaque", 0, -96, 260, 40, ColorPlaque);
            CreateSpriteImage(pricePlaque.rectTransform, "CoinIcon", -96, 0, 28, 28, s_iconCoin);
            discoveryPriceText = CreateStyledText(pricePlaque.rectTransform, "PriceValue", 16, 0, 180, 34,
                "", 20, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 22);

            discoveryNoticeText = CreateStyledText(card.rectTransform, "DiscoveryNotice", 0, -134, 520, 30,
                "", 16, ColorBadgeRed, TextAnchor.MiddleCenter, false, true, 16, 18);

            discoveryCookBtn = CreateStyledButton(card.rectTransform, "BtnCookNow", -138, -182, 248, 54,
                "COCINARLA AHORA", s_btnSuccess, ColorBadgeGreen, CookDiscoveredRecipeNow, 18);

            discoveryContinueBtn = CreateStyledButton(card.rectTransform, "BtnSeguirProbando", 138, -182, 248, 54,
                "SEGUIR PROBANDO", s_btnPrimary, ColorWoodFrame, HideDiscoveryOverlay, 18);

            discoveryRoot.gameObject.SetActive(false);
        }

        private bool IsDiscoveryOverlayOpen() => discoveryRoot != null && discoveryRoot.gameObject.activeSelf;

        private void ShowDiscoveryOverlay(RecipeSO recipe)
        {
            if (discoveryRoot == null || recipe == null) return;
            discoveryRecipe = recipe;

            Sprite dishSprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
            if (discoveryDishImg != null)
            {
                discoveryDishImg.sprite = dishSprite;
                discoveryDishImg.enabled = dishSprite != null;
                discoveryDishImg.color = Color.black;
            }
            if (discoveryTitleText != null) discoveryTitleText.text = recipe.recipeName;
            if (discoveryPriceText != null) discoveryPriceText.text = ChileanCurrency.Format(recipe.sellPrice);
            if (discoveryNoticeText != null)
            {
                discoveryNoticeText.text = MatchesCurrentStation(recipe)
                    ? string.Empty
                    : "Se prepara en: " + StationDisplayName(recipe.requiredStation);
            }

            discoveryRoot.gameObject.SetActive(true);
            discoveryRoot.SetAsLastSibling();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();

            discoveryAnimTimer = IsReducedMotionEnabled() ? 0.7f : 0f;
            ApplyDiscoveryAnim(discoveryAnimTimer / 0.7f);
            navigationDirty = true;
        }

        private void HideDiscoveryOverlay()
        {
            if (discoveryRoot == null) return;
            discoveryRoot.gameObject.SetActive(false);
            discoveryRecipe = null;
            discoveryAnimTimer = -1f;
            navigationDirty = true;
        }

        private void RefreshStationHeader()
        {
            string stationName = GetStationDisplayName();
            if (stationTitleText != null)
                stationTitleText.text = "Experimentar: " + stationName;

            Sprite stationSprite = GetStationSprite();
            if (stationHeaderImage != null)
            {
                stationHeaderImage.sprite = stationSprite;
                stationHeaderImage.enabled = stationSprite != null;
            }
            if (stationCenterImage != null)
            {
                stationCenterImage.sprite = stationSprite;
                stationCenterImage.enabled = stationSprite != null;
            }
        }

        private void RefreshAll(bool preserveScroll)
        {
            RefreshPantryView(preserveScroll);
            RefreshInteractiveState();
            RefreshSecretPanel();
            RefreshStrip();
            UpdateChefBubble();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            navigationDirty = true;
        }

        private void RefreshInteractiveState()
        {
            RefreshPantryHighlights();
            RefreshTrayView();
            RefreshTechniquesView();
            RefreshTryButtonState();
        }

        private void RefreshPantryView(bool preserveScroll)
        {
            float savedScroll = preserveScroll && pantryScroll != null ? pantryScroll.verticalNormalizedPosition : 1f;

            var inv = InventoryManager.Instance;
            availableIngredients.Clear();
            if (inv != null)
            {
                foreach (var ing in allIngredients.Values)
                {
                    if (inv.GetItemCount(ing.ingredientID) > 0)
                        availableIngredients.Add(ing);
                }
            }
            availableIngredients.Sort((a, b) => string.CompareOrdinal(a.ingredientName, b.ingredientName));

            bool isEmpty = availableIngredients.Count == 0;
            if (emptyPantryRoot != null) emptyPantryRoot.SetActive(isEmpty);
            if (pantryScroll != null) pantryScroll.gameObject.SetActive(!isEmpty);
            if (isEmpty)
            {
                if (pantryMoreHint != null) pantryMoreHint.SetActive(false);
                return;
            }

            var neededIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < availableIngredients.Count; i++)
                neededIds.Add(availableIngredients[i].ingredientID);

            foreach (var pair in pantrySlots)
            {
                if (!neededIds.Contains(pair.Key) && pair.Value.root != null)
                    pair.Value.root.SetActive(false);
            }

            pantryOrder.Clear();
            for (int i = 0; i < availableIngredients.Count; i++)
            {
                var ing = availableIngredients[i];
                pantryOrder.Add(ing.ingredientID);
                if (!pantrySlots.TryGetValue(ing.ingredientID, out var slot) || slot.root == null)
                {
                    slot = CreatePantrySlot(ing);
                    pantrySlots[ing.ingredientID] = slot;
                }
                slot.root.SetActive(true);
                slot.root.transform.SetSiblingIndex(i);
            }

            RefreshPantryHighlights();
            Canvas.ForceUpdateCanvases();
            if (pantryScroll != null)
                pantryScroll.verticalNormalizedPosition = Mathf.Clamp01(savedScroll);
            UpdatePantryScrollHint();
        }

        private void UpdatePantryScrollHint()
        {
            if (pantryMoreHint == null) return;
            if (pantryScroll == null || pantryScroll.content == null || pantryScroll.viewport == null || !pantryScroll.gameObject.activeSelf)
            {
                pantryMoreHint.SetActive(false);
                return;
            }
            bool canScroll = pantryScroll.content.rect.height > pantryScroll.viewport.rect.height + 4f;
            pantryMoreHint.SetActive(canScroll && pantryScroll.verticalNormalizedPosition > 0.02f);
        }

        private PantryCardSlot CreatePantrySlot(IngredientSO ing)
        {
            var cardGo = new GameObject("Pantry_" + ing.ingredientID, typeof(RectTransform), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(pantryContent, false);
            var bg = cardGo.GetComponent<Image>();
            bg.sprite = VsEfectos.Casilla;
            bg.type = Image.Type.Sliced;
            bg.raycastTarget = true;

            var btn = cardGo.GetComponent<Button>();
            btn.targetGraphic = bg;
            var captured = ing;
            btn.onClick.AddListener(() => AddIngredient(captured));
            UIFontHelper.SetupButton(btn, 1.03f, 0.97f);

            var icon = CreateSpriteImage(cardGo.transform, "Icon", 0, 22, 48, 48, ing.icon);
            var nameTxt = CreateStyledText(cardGo.transform, "Name", 0, -20, 110, 40,
                ing.ingredientName, 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 16);
            nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameTxt.verticalOverflow = VerticalWrapMode.Truncate;

            var countTxt = CreateStyledText(cardGo.transform, "Count", 0, -46, 108, 22,
                "1", 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 16);

            var confirmed = CreateCasillaCenter(cardGo.transform, "ConfirmedMark", 40, 44, 24, 24, ColorBadgeGreen);
            K.Shape(confirmed.transform, "Check", 12, 12, 16, 16, KitchenGlyph.Check, Color.white);
            confirmed.gameObject.SetActive(false);

            var discarded = CreateCasillaCenter(cardGo.transform, "DiscardedMark", 40, 44, 24, 24, ColorBadgeRed);
            CreateStyledText(discarded.rectTransform, "Cross", 0, 0, 22, 22, "X", 16, Color.white, TextAnchor.MiddleCenter, false, false, 16, 16);
            discarded.gameObject.SetActive(false);

            return new PantryCardSlot
            {
                ingredientID = ing.ingredientID,
                root = cardGo,
                bg = bg,
                icon = icon,
                nameText = nameTxt,
                countText = countTxt,
                confirmedMark = confirmed.gameObject,
                discardedMark = discarded.gameObject,
                button = btn
            };
        }

        private void RefreshPantryHighlights()
        {
            var inv = InventoryManager.Instance;
            var rec = selectedSecretRecipe != null ? GetRecordFor(selectedSecretRecipe.recipeID) : null;

            for (int i = 0; i < pantryOrder.Count; i++)
            {
                string id = pantryOrder[i];
                if (!pantrySlots.TryGetValue(id, out var slot) || !slot.root.activeSelf) continue;

                int stock = inv != null ? inv.GetItemCount(id) : 0;
                int used = selected.TryGetValue(id, out int n) ? n : 0;
                int remaining = Mathf.Max(0, stock - used);

                bool isConfirmed = rec != null && rec.confirmedIngredients != null && rec.confirmedIngredients.Contains(id);
                bool isDiscarded = !isConfirmed && rec != null && rec.discardedIngredients != null && rec.discardedIngredients.Contains(id);

                slot.countText.text = used > 0 ? $"{remaining} (-{used})" : remaining.ToString();
                slot.confirmedMark.SetActive(isConfirmed);
                slot.discardedMark.SetActive(isDiscarded);

                if (used > 0)
                    slot.bg.color = new Color(0.84f, 0.96f, 0.74f, 1f);
                else if (isDiscarded)
                    slot.bg.color = new Color(0.72f, 0.68f, 0.64f, 0.85f);
                else
                    slot.bg.color = new Color(0.97f, 0.93f, 0.82f, 1f);

                if (slot.icon != null)
                    slot.icon.color = isDiscarded ? new Color(0.55f, 0.55f, 0.55f, 0.75f) : Color.white;
            }
        }

        private void RefreshTrayView()
        {
            K.Clear(trayContainer);
            int total = TotalTrayUnits();
            if (trayCounterText != null)
                trayCounterText.text = $"{total} de {MaxTrayUnits}";
            if (trayEmptyPromptText != null)
                trayEmptyPromptText.gameObject.SetActive(total == 0);

            var entries = new List<(string id, IngredientSO ing, int count)>();
            foreach (var pair in selected)
            {
                if (pair.Value > 0 && allIngredients.TryGetValue(pair.Key, out var ing))
                    entries.Add((pair.Key, ing, pair.Value));
            }

            for (int i = 0; i < MaxTrayUnits; i++)
            {
                if (i < entries.Count)
                {
                    var entry = entries[i];
                    string capturedId = entry.id;
                    var slot = CreateCasillaCenter(trayContainer, "Tray_" + capturedId, 0, 0, 44, 48, new Color(0.55f, 0.36f, 0.18f, 1f));
                    slot.raycastTarget = true;
                    CreateCasillaCenter(slot.rectTransform, "Inner", 0, 0, 40, 44, new Color(0.18f, 0.11f, 0.06f, 0.96f));

                    var btn = slot.gameObject.AddComponent<Button>();
                    btn.targetGraphic = slot;
                    btn.onClick.AddListener(() => RemoveOneIngredient(capturedId));
                    UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

                    CreateSpriteImage(slot.transform, "Icon", 0, 6, 32, 32, entry.ing.icon);
                    var qty = CreateStyledText(slot.transform, "Qty", 0, -14, 40, 18, "x" + entry.count,
                        14, ColorCream, TextAnchor.MiddleCenter, true, false, 14, 15);
                    AddOutline(qty, ColorWoodDark, 1.5f);
                }
                else
                {
                    var empty = CreateCasillaCenter(trayContainer, "TrayEmpty_" + i, 0, 0, 44, 48, new Color(0.38f, 0.24f, 0.12f, 0.85f));
                    CreateCasillaCenter(empty.rectTransform, "Inner", 0, 0, 40, 44, new Color(0.14f, 0.08f, 0.04f, 0.90f));
                    CreateStyledText(empty.transform, "Plus", 0, 0, 36, 36, "+",
                        18, new Color(0.95f, 0.88f, 0.72f, 0.45f), TextAnchor.MiddleCenter, false, false, 16, 18);
                }
            }
        }

        private void RefreshTechniquesView()
        {
            K.Clear(techniquesContainer);
            bool single = allowedMethods.Count <= 1;
            techniquesContainer.gameObject.SetActive(!single);
            if (singleTechniquePlaque != null) singleTechniquePlaque.SetActive(single);

            if (single)
            {
                var only = allowedMethods.Count > 0 ? allowedMethods[0] : CookingMethod.Ninguno;
                singleTechniqueLabel.text = "Técnica: " + PistasExperimento.NombreTecnica(only);
                return;
            }

            for (int i = 0; i < allowedMethods.Count; i++)
            {
                var method = allowedMethods[i];
                bool active = method == selectedMethod;
                var btn = CreateStyledButton(techniquesContainer, "Technique_" + i, 0, 0, 140, 42,
                    PistasExperimento.NombreTecnica(method),
                    active ? s_btnSuccess : s_btnSecondary,
                    active ? ColorBadgeGreen : ColorPlaque,
                    () => SelectTechnique(method), 18);
                var rt = (RectTransform)btn.transform;
                rt.sizeDelta = new Vector2(140, 42);
            }
        }

        private void RefreshTryButtonState()
        {
            if (tryButton == null) return;
            bool isFragmentOnly = selectedSecretRecipe != null && selectedSecretRecipe.discoveryMode == RecipeDiscoveryMode.Fragmentos;
            bool hasSelection = TotalTrayUnits() > 0;
            bool canTry = !isFragmentOnly && hasSelection;

            tryButton.interactable = canTry;
            if (tryButtonImg != null)
            {
                if (canTry)
                {
                    tryButtonImg.sprite = s_btnSuccess != null ? s_btnSuccess : VsEfectos.Casilla;
                    tryButtonImg.color = s_btnSuccess != null ? Color.white : ColorBadgeGreen;
                }
                else
                {
                    tryButtonImg.sprite = VsEfectos.Casilla;
                    tryButtonImg.color = new Color(0.32f, 0.27f, 0.23f, 1f);
                }
            }
            if (tryButtonOutline != null)
                tryButtonOutline.enabled = !canTry;
            if (tryButtonLabel != null)
            {
                tryButtonLabel.text = isFragmentOnly ? "SOLO POR HOJAS" : "PROBAR";
                tryButtonLabel.color = canTry ? Color.white : new Color(1f, 0.96f, 0.88f, 0.70f);
            }
        }

        private void RefreshSecretPanel()
        {
            var r = selectedSecretRecipe;
            K.Clear(secretSlotsContainer);
            confirmedSlotRects.Clear();

            if (r == null)
            {
                if (secretDishImage != null) secretDishImage.enabled = false;
                if (secretNameText != null) secretNameText.text = "Sin recetas secretas";
                if (secretRiddleText != null) secretRiddleText.text = string.Empty;
                if (secretTechText != null) secretTechText.text = string.Empty;
                if (secretLevelText != null) secretLevelText.text = string.Empty;
                if (secretStationText != null) secretStationText.text = string.Empty;
                if (secretFragmentsText != null) secretFragmentsText.text = string.Empty;
                return;
            }

            bool unlocked = IsRecipeUnlocked(r);
            var record = GetRecordFor(r.recipeID);
            Sprite dishSprite = r.finishedDishSprite != null ? r.finishedDishSprite : r.icon;
            if (secretDishImage != null)
            {
                secretDishImage.sprite = dishSprite;
                secretDishImage.enabled = dishSprite != null;
                secretDishImage.color = unlocked ? Color.white : new Color(0.10f, 0.08f, 0.08f, 0.92f);
            }

            if (secretNameText != null)
                secretNameText.text = unlocked ? r.recipeName : "???";

            if (secretRiddleText != null)
                secretRiddleText.text = PistasExperimento.Adivinanza(r);

            var distinctIds = new List<string>();
            var ingById = new Dictionary<string, IngredientSO>(StringComparer.Ordinal);
            if (r.requiredIngredients != null)
            {
                for (int i = 0; i < r.requiredIngredients.Count; i++)
                {
                    var req = r.requiredIngredients[i];
                    if (req == null || req.ingredient == null || string.IsNullOrEmpty(req.ingredient.ingredientID)) continue;
                    string id = req.ingredient.ingredientID;
                    if (!ingById.ContainsKey(id))
                    {
                        distinctIds.Add(id);
                        ingById[id] = req.ingredient;
                    }
                }
            }

            bool allConfirmed = distinctIds.Count > 0;
            for (int i = 0; i < distinctIds.Count; i++)
            {
                string id = distinctIds[i];
                bool confirmed = unlocked || (record != null && record.confirmedIngredients != null && record.confirmedIngredients.Contains(id));
                if (!confirmed) allConfirmed = false;

                var slotBg = CreateCasillaCenter(secretSlotsContainer, "Slot_" + i, 0, 0, 54, 54,
                    confirmed ? new Color(0.84f, 0.95f, 0.74f, 1f) : ColorRecess);
                slotBg.rectTransform.sizeDelta = new Vector2(54, 54);
                confirmedSlotRects.Add(slotBg.rectTransform);

                if (confirmed && ingById.TryGetValue(id, out var ing) && ing.icon != null)
                {
                    CreateSpriteImage(slotBg.rectTransform, "Icon", 0, 0, 44, 44, ing.icon);
                }
                else
                {
                    CreateStyledText(slotBg.rectTransform, "Question", 0, 0, 44, 44, "?", 22, ColorInk, TextAnchor.MiddleCenter, false, false, 16, 22);
                }
            }

            bool isFragmentRecipe = r.discoveryMode == RecipeDiscoveryMode.Fragmentos;
            if (secretTechText != null)
            {
                bool showTech = !isFragmentRecipe && (unlocked || allConfirmed);
                secretTechText.text = isFragmentRecipe
                    ? "Método: Hojas escondidas"
                    : "Técnica: " + (showTech ? PistasExperimento.NombreTecnica(r.experimentMethod) : "?");
            }

            int reqLevel = Math.Max(1, Math.Max(r.unlockLevel, r.minExperimentLevel));
            if (secretLevelText != null)
                secretLevelText.text = $"Nivel mínimo: {reqLevel}";

            if (secretStationText != null)
            {
                bool otherStation = !MatchesCurrentStation(r);
                secretStationText.text = otherStation
                    ? "Se prepara en: " + StationDisplayName(r.requiredStation)
                    : string.Empty;
            }

            if (secretFragmentsText != null)
            {
                if (isFragmentRecipe || r.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos)
                {
                    int found = CountCollectedFragments(r.recipeID);
                    int needed = Math.Max(1, r.requiredDiscoveryFragments);
                    secretFragmentsText.text = $"Hojas encontradas: {found} de {needed}";
                }
                else
                {
                    secretFragmentsText.text = string.Empty;
                }
            }
        }

        private void RefreshStrip()
        {
            K.Clear(stripContent);
            stripCards.Clear();

            int count = secretRecipes.Count;
            stripContent.sizeDelta = new Vector2(Mathf.Max(1140, count * 178 + 16), 122);
            int playerLevel = GetPlayerLevel();

            for (int i = 0; i < count; i++)
            {
                var r = secretRecipes[i];
                bool unlocked = IsRecipeUnlocked(r);
                int reqLevel = Math.Max(1, Math.Max(r.unlockLevel, r.minExperimentLevel));
                bool levelLocked = !unlocked && playerLevel < reqLevel;
                bool isSelected = r == selectedSecretRecipe;

                float x = 92 + i * 178;
                var tile = K.Rect(stripContent, "Page_" + r.recipeID, x, 61, 168, 114);

                var border = CreateCasillaCenter(tile, "SelectedBorder", 0, 0, 174, 120, ColorGold);
                border.enabled = isSelected;

                var bg = tile.gameObject.AddComponent<Image>();
                bg.sprite = s_parchmentPanel != null ? s_parchmentPanel : VsEfectos.Casilla;
                bg.type = Image.Type.Sliced;
                bg.color = unlocked ? Color.white : new Color(0.88f, 0.84f, 0.76f, 0.95f);
                bg.raycastTarget = true;

                Sprite dishSprite = r.finishedDishSprite != null ? r.finishedDishSprite : r.icon;
                var dishImg = CreateSpriteImage(tile, "Dish", 0, 18, 56, 48, dishSprite);
                if (dishImg != null)
                    dishImg.color = unlocked ? Color.white : new Color(0.10f, 0.08f, 0.08f, 0.90f);

                string title = unlocked ? r.recipeName : "???";
                var nameTxt = CreateStyledText(tile, "Name", 0, -17, 154, 24,
                    title, 16, ColorInk, TextAnchor.MiddleCenter, false, true, 16, 16);

                string prog;
                if (unlocked)
                    prog = "Descubierta";
                else if (r.discoveryMode == RecipeDiscoveryMode.Fragmentos)
                    prog = $"{CountCollectedFragments(r.recipeID)} de {Math.Max(1, r.requiredDiscoveryFragments)}";
                else
                    prog = $"{CountConfirmedDistinct(r)} de {CountRequiredDistinct(r)}";

                var progTxt = CreateStyledText(tile, "Progress", 0, -38, 154, 22,
                    prog, 16, unlocked ? ColorBadgeGreen : ColorInk, TextAnchor.MiddleCenter, false, true, 16, 16);

                GameObject lockGo = null;
                Text lockTxt = null;
                if (levelLocked)
                {
                    var lockBadge = CreateCasillaCenter(tile, "Padlock", -50, 34, 58, 24, ColorWoodDark);
                    lockGo = lockBadge.gameObject;
                    lockTxt = CreateStyledText(lockBadge.rectTransform, "Level", 0, 0, 54, 22,
                        $"Nv.{reqLevel}", 16, ColorGold, TextAnchor.MiddleCenter, false, false, 16, 16);
                }

                var btn = tile.gameObject.AddComponent<Button>();
                btn.targetGraphic = bg;
                var captured = r;
                btn.onClick.AddListener(() => SelectSecretPage(captured));
                UIFontHelper.SetupButton(btn, 1.03f, 0.97f);

                stripCards.Add(new StripCardSlot
                {
                    recipe = r,
                    root = tile,
                    bg = bg,
                    border = border,
                    icon = dishImg,
                    titleText = nameTxt,
                    progressText = progTxt,
                    lockBadge = lockGo,
                    lockLevelText = lockTxt
                });
            }

            UpdateStripArrows();
        }

        private void UpdateChefBubble()
        {
            if (guideText == null) return;
            if (!string.IsNullOrEmpty(lastFeedbackMessage))
            {
                guideText.text = lastFeedbackMessage;
                return;
            }
            if (AreAllExperimentRecipesDiscovered())
            {
                guideText.text = "Ya conoces todos los secretos de esta cocina. Puedes seguir mezclando libre.";
                return;
            }
            if (selectedSecretRecipe != null && selectedSecretRecipe.discoveryMode == RecipeDiscoveryMode.Fragmentos)
            {
                guideText.text = "Esta receta se arma buscando sus hojas escondidas.";
                return;
            }
            guideText.text = "Elige ingredientes de tu despensa, selecciona la técnica y toca PROBAR.";
        }

        private void TriggerResultJump(Sprite sprite)
        {
            if (resultJumpIcon == null || sprite == null) return;
            resultJumpIcon.sprite = sprite;
            resultJumpIcon.enabled = true;
            resultJumpTimer = IsReducedMotionEnabled() ? 0.95f : 0f;
        }

        private void TriggerConfirmedPulse()
        {
            confirmedPulseTimer = IsReducedMotionEnabled() ? -1f : 0f;
        }

        private void TickAnimations()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (resultJumpTimer >= 0f && resultJumpRect != null && resultJumpIcon != null)
            {
                resultJumpTimer += dt;
                float t = Mathf.Clamp01(resultJumpTimer / 1.0f);
                float arc = Mathf.Sin(t * Mathf.PI);
                resultJumpRect.anchoredPosition = new Vector2(0f, 62f + arc * 30f);
                float scale = 1f + arc * 0.25f;
                resultJumpRect.localScale = new Vector3(scale, scale, 1f);
                if (t >= 1f)
                {
                    resultJumpTimer = -1f;
                    resultJumpIcon.enabled = false;
                    resultJumpRect.localScale = Vector3.one;
                }
            }

            if (confirmedPulseTimer >= 0f)
            {
                confirmedPulseTimer += dt;
                float t = Mathf.Clamp01(confirmedPulseTimer / 0.6f);
                float s = 1f + Mathf.Sin(t * Mathf.PI) * 0.14f;
                for (int i = 0; i < confirmedSlotRects.Count; i++)
                {
                    if (confirmedSlotRects[i] != null)
                        confirmedSlotRects[i].localScale = new Vector3(s, s, 1f);
                }
                if (t >= 1f)
                {
                    confirmedPulseTimer = -1f;
                    for (int i = 0; i < confirmedSlotRects.Count; i++)
                        if (confirmedSlotRects[i] != null) confirmedSlotRects[i].localScale = Vector3.one;
                }
            }

            if (IsDiscoveryOverlayOpen())
            {
                if (discoveryRaysImg != null && !IsReducedMotionEnabled())
                    discoveryRaysImg.rectTransform.Rotate(0f, 0f, dt * 32f);

                if (discoveryAnimTimer >= 0f && discoveryAnimTimer < 0.7f)
                {
                    discoveryAnimTimer += dt;
                    ApplyDiscoveryAnim(Mathf.Clamp01(discoveryAnimTimer / 0.7f));
                }
            }
        }

        private void ApplyDiscoveryAnim(float t)
        {
            if (discoveryDishImg != null)
                discoveryDishImg.color = Color.Lerp(Color.black, Color.white, t);
            if (discoveryDishRect != null)
            {
                float angle = (1f - t) * 360f;
                discoveryDishRect.localRotation = Quaternion.Euler(0f, angle, 0f);
                float s = Mathf.Lerp(0.75f, 1.0f, t);
                discoveryDishRect.localScale = new Vector3(s, s, 1f);
            }
        }

        private void PageStrip(int dir)
        {
            if (stripScroll == null) return;
            stripScroll.horizontalNormalizedPosition = Mathf.Clamp01(stripScroll.horizontalNormalizedPosition + dir * 0.35f);
            UpdateStripArrows();
        }

        private void UpdateStripArrows()
        {
            if (stripScroll == null || stripScroll.content == null || stripScroll.viewport == null) return;
            bool scrollable = stripScroll.content.rect.width > stripScroll.viewport.rect.width + 4f;
            float pos = stripScroll.horizontalNormalizedPosition;
            if (prevStripBtn != null) prevStripBtn.gameObject.SetActive(scrollable && pos > 0.01f);
            if (nextStripBtn != null) nextStripBtn.gameObject.SetActive(scrollable && pos < 0.99f);
        }

        private void FitToSafeArea()
        {
            if (artboard == null) return;
            Rect safe = Screen.safeArea;
            float scaleFactor = overlayCanvas != null ? overlayCanvas.scaleFactor : 1f;
            if (safe == lastFitSafeArea && Screen.width == lastFitScreenW &&
                Screen.height == lastFitScreenH && Mathf.Approximately(scaleFactor, lastFitScale))
                return;

            lastFitSafeArea = safe;
            lastFitScreenW = Screen.width;
            lastFitScreenH = Screen.height;
            lastFitScale = scaleFactor;

            var canvasRect = (RectTransform)transform;
            float pixelsPerUnit = Screen.height / Mathf.Max(1f, canvasRect.rect.height);
            float w = safe.width / Math.Max(0.001f, pixelsPerUnit);
            float h = safe.height / Math.Max(0.001f, pixelsPerUnit);
            float scale = Mathf.Min(w / 1350f, h / 727f);
            artboard.localScale = Vector3.one * scale;
            artboard.anchoredPosition = (safe.center - new Vector2(Screen.width, Screen.height) * 0.5f) / Math.Max(0.001f, pixelsPerUnit);
        }

        private string GetStationDisplayName()
        {
            if (targetStationComponent is CookingStation cs)
                return cs.stationData != null ? cs.stationData.stationName : StationDisplayName(cs.stationType);
            if (targetStationComponent is ApplianceWorkstation aw) return aw.Title;
            if (targetStationComponent is Crafting.CraftingStation craft) return craft.stationName;
            return "Cocina General";
        }

        private Sprite GetStationSprite()
        {
            if (targetStationComponent is CookingStation cs)
            {
                if (cs.stationData != null && cs.stationData.spriteFront != null) return cs.stationData.spriteFront;
                if (cs.stationData != null && cs.stationData.icon != null) return cs.stationData.icon;
                var sr = cs.GetComponent<SpriteRenderer>();
                return sr != null ? sr.sprite : null;
            }
            if (targetStationComponent is ApplianceWorkstation aw) return aw.ApplianceSprite;
            if (targetStationComponent is Crafting.CraftingStation craft)
            {
                var sr = craft.GetComponent<SpriteRenderer>();
                return sr != null ? sr.sprite : null;
            }
            return null;
        }

        private static string StationDisplayName(StationType st)
        {
            switch (st)
            {
                case StationType.Cocina: return "Cocina a gas";
                case StationType.Parrilla: return "Parrilla";
                case StationType.Horno: return "Horno";
                case StationType.HornoIndustrial: return "Horno industrial";
                case StationType.Freidora: return "Freidora";
                case StationType.MesaPreparacion: return "Mesa de preparación";
                default: return st.ToString();
            }
        }

        private static int CountRequiredDistinct(RecipeSO recipe)
        {
            if (recipe == null || recipe.requiredIngredients == null) return 0;
            var ids = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < recipe.requiredIngredients.Count; i++)
            {
                var req = recipe.requiredIngredients[i];
                if (req != null && req.ingredient != null && !string.IsNullOrEmpty(req.ingredient.ingredientID))
                    ids.Add(req.ingredient.ingredientID);
            }
            return ids.Count;
        }

        private static int CountConfirmedDistinct(RecipeSO recipe)
        {
            if (recipe == null) return 0;
            var rec = GetRecordFor(recipe.recipeID);
            return rec != null && rec.confirmedIngredients != null ? rec.confirmedIngredients.Count : 0;
        }

        private static int CountCollectedFragments(string recipeID)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || save.discoveredRecipeFragments == null || string.IsNullOrEmpty(recipeID)) return 0;
            var entry = save.discoveredRecipeFragments.Find(x => x != null && x.recipeID == recipeID);
            return entry != null && entry.collectedFragmentIDs != null ? entry.collectedFragmentIDs.Count : 0;
        }

        // Helpers visuales reutilizables (sin placeholders blancos sin sprite)
        private static Image CreateFullscreenImage(Transform parent, string name, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = tint; img.raycastTarget = false; img.enabled = sprite != null;
            return img;
        }

        private static Image CreateCasilla(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rt = K.Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = VsEfectos.Casilla;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateCasillaCenter(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = VsEfectos.Casilla;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateWoodBoard(Transform parent, string name, float x, float y, float w, float h)
        {
            var outer = CreateCasilla(parent, name, x, y, w, h, ColorWoodDark);
            CreateCasillaCenter(outer.rectTransform, "WoodFill", 0, 0, w - 10f, h - 10f, ColorWoodFrame);
            CreateCasillaCenter(outer.rectTransform, "WoodHighlight", 0, (h - 14f) * 0.25f, w - 18f, (h - 14f) * 0.35f, new Color(1f, 0.88f, 0.70f, 0.08f));
            return outer;
        }

        private static Image CreateWoodBoardCenter(Transform parent, string name, float x, float y, float w, float h)
        {
            var outer = CreateCasillaCenter(parent, name, x, y, w, h, ColorWoodDark);
            CreateCasillaCenter(outer.rectTransform, "WoodFill", 0, 0, w - 10f, h - 10f, ColorWoodFrame);
            CreateCasillaCenter(outer.rectTransform, "WoodHighlight", 0, (h - 14f) * 0.30f, w - 18f, 10f, new Color(1f, 0.88f, 0.70f, 0.08f));
            return outer;
        }

        private static Image CreateNineSlice(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color tint)
        {
            var rt = K.Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : VsEfectos.Casilla;
            img.type = Image.Type.Sliced;
            img.color = tint; img.raycastTarget = false;
            return img;
        }

        private static Image CreateNineSliceCenter(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : VsEfectos.Casilla;
            img.type = Image.Type.Sliced;
            img.color = tint; img.raycastTarget = false;
            return img;
        }

        private static Image CreateSpriteImage(Transform parent, string name, float x, float y, float w, float h, Sprite sprite)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false; img.enabled = sprite != null;
            return img;
        }

        private static void CreateRibbon(Transform parent, string name, float x, float y, float w, float h, Color color, string title)
        {
            var ribbon = CreateCasillaCenter(parent, name, x, y, w, h, color);
            CreateCasillaCenter(ribbon.rectTransform, "Highlight", 0, h * 0.22f, w - 20f, h * 0.34f, new Color(1f, 1f, 1f, 0.16f));
            var txt = CreateStyledText(ribbon.rectTransform, "Title", 0, 0, w - 24f, h - 6f, title, 20, Color.white, TextAnchor.MiddleCenter, true, true, 16, 22);
            AddOutline(txt, ColorWoodDark, 2f);
        }

        private static void AddRivets(Transform parent, float w, float h)
        {
            float rx = w * 0.5f - 18f, ry = h * 0.5f - 16f;
            CreateCasillaCenter(parent, "RivetTL", -rx, ry, 10, 10, ColorGold);
            CreateCasillaCenter(parent, "RivetTR", rx, ry, 10, 10, ColorGold);
            CreateCasillaCenter(parent, "RivetBL", -rx, -ry, 10, 10, ColorGold);
            CreateCasillaCenter(parent, "RivetBR", rx, -ry, 10, 10, ColorGold);
        }

        private static Button CreateStyledButton(Transform parent, string name, float x, float y, float w, float h,
            string label, Sprite sprite, Color fallbackColor, UnityEngine.Events.UnityAction onClick, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite != null ? sprite : VsEfectos.Casilla;
            img.type = Image.Type.Sliced;
            if (sprite == null) img.color = fallbackColor;
            img.raycastTarget = true;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(btn, 1.04f, 0.96f);

            var txt = CreateStyledText(go.transform, "Label", 0, 0, w - 16f, h - 8f,
                label, fontSize, Color.white, TextAnchor.MiddleCenter, true, true, 16, fontSize);
            AddOutline(txt, ColorWoodDark, 2f);
            return btn;
        }

        private Button CreateShelfArrow(Transform parent, string name, float x, string glyph, UnityEngine.Events.UnityAction action)
        {
            return CreateStyledButton(parent, name, x, 0, 60, 92, glyph, s_btnSecondary, ColorWoodFrame, action, 28);
        }

        private static Text CreateStyledText(Transform parent, string name, float x, float y, float w, float h,
            string value, int size, Color color, TextAnchor align, bool shadow, bool bestFit, int minSize = 16, int maxSize = 36)
        {
            int baseSize = Mathf.Max(16, size);
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var t = go.GetComponent<Text>();
            t.font = UIFontHelper.GetCozyFont();
            t.text = value;
            t.fontSize = UIFontHelper.ScaleFontSize(baseSize, 16);
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            if (bestFit)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Max(16, minSize);
                t.resizeTextMaxSize = Mathf.Max(t.resizeTextMinSize, UIFontHelper.ScaleFontSize(maxSize, 16));
            }
            UIFontHelper.RegisterScaledText(t, baseSize, 16);
            if (shadow)
            {
                var s = go.AddComponent<Shadow>();
                s.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.85f);
                s.effectDistance = new Vector2(2, -2);
            }
            return t;
        }

        private static void AddOutline(Text t, Color color, float dist)
        {
            if (t == null) return;
            var o = t.gameObject.AddComponent<Outline>();
            o.effectColor = color;
            o.effectDistance = new Vector2(dist, -dist);
        }
    }
}
