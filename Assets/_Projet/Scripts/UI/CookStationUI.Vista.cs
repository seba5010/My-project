using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;
using K = VillaDelChef.UI.KitchenReferenceLayout;

namespace VillaDelChef.UI
{
    public partial class CookStationUI
    {
        private const int IngredientRowHeight = 92;
        private const int IngredientViewportHeight = 384;
        private const float EntryDuration = 0.25f;
        private const float DishBounceDuration = 0.22f;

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
        private static Sprite s_iconCoin, s_iconStar, s_iconHeart, s_bgKitchen, s_clockSprite, s_mentorPortrait;

        private RectTransform leftPanelRoot, rightPanelRoot, shelfRoot;
        private Image stationHeaderImage, dishGlowImage;
        private RectTransform dishRect;
        private readonly Image[] steamWisps = new Image[3];
        private readonly RectTransform[] steamRects = new RectTransform[3];
        private bool showSteam;

        private Button prevRecipesBtn, nextRecipesBtn;
        private Image prevRecipesImg, nextRecipesImg;

        private Image chefCardFrame, helperCardFrame, chefPortraitImg, helperPortraitImg;
        private Text chefStatusText, helperStatusText, helperEmptyPlusText;
        private Image startBtnImg;

        private readonly List<RectTransform> recipeCardRects = new List<RectTransform>();
        private readonly List<Image> recipeCardGlows = new List<Image>();
        private readonly List<Image> recipeCardBorders = new List<Image>();

        private float entryTimer = -1f;
        private float dishBounceTimer = -1f;
        private bool lastCanCookPulse;

        private static int IngredientRowHeightForCount(int count) =>
            count > 0 && count <= 3 ? Mathf.RoundToInt(IngredientRowHeight * 1.30f) : IngredientRowHeight;

        private static int IngredientContentHeight(int count) =>
            Mathf.Max(IngredientViewportHeight, count * IngredientRowHeightForCount(count));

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
            if (s_iconHeart == null) s_iconHeart = Resources.Load<Sprite>("UI/Icons/ui_icon_heart_3d");
            if (s_bgKitchen == null) s_bgKitchen = VsPiezas.Una("fondo_cocina");
            if (s_clockSprite == null) s_clockSprite = VsPiezas.Una("reloj");
            if (s_mentorPortrait == null) s_mentorPortrait = Resources.Load<Sprite>("UI/chef_mentor_portrait");
        }

        private void BuildReferenceView()
        {
            var legacy = panelRoot;
            try
            {
                EnsureSpritesLoaded();
                view = new GameObject("CookingReferenceOverlay", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                var canvas = overlayCanvas = view.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10000;
                var scaler = overlayScaler = view.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1350, 727);
                scaler.matchWidthOrHeight = 0.5f;

                // Fondo de cocina a pantalla completa oscurecido y cálido; tocar fuera cierra.
                var shade = K.Shape(view.transform, "RestaurantDim", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0.08f, 0.04f, 0.02f, 1f));
                var shadeRect = shade.rectTransform;
                shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one;
                shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
                shade.radius = 0; shade.raycastTarget = true;
                var shadeBtn = shade.gameObject.AddComponent<Button>();
                shadeBtn.navigation = new Navigation { mode = Navigation.Mode.None };
                shadeBtn.targetGraphic = shade;
                shadeBtn.onClick.AddListener(Close);

                var bgKitchen = CreateFullscreenImage(view.transform, "KitchenBackdrop", s_bgKitchen, new Color(0.88f, 0.78f, 0.68f, 1f));
                if (bgKitchen != null && s_bgKitchen != null)
                {
                    var fitter = bgKitchen.gameObject.AddComponent<AspectRatioFitter>();
                    fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                    fitter.aspectRatio = s_bgKitchen.rect.width / Mathf.Max(1f, s_bgKitchen.rect.height);
                }

                var warmTint = K.Shape(view.transform, "WarmDimTint", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0.10f, 0.05f, 0.02f, 0.62f));
                var wtRt = warmTint.rectTransform;
                wtRt.anchorMin = Vector2.zero; wtRt.anchorMax = Vector2.one;
                wtRt.offsetMin = wtRt.offsetMax = Vector2.zero;
                warmTint.radius = 0; warmTint.raycastTarget = false;

                BuildEdgeShadow(view.transform);

                artboard = K.Rect(view.transform, "ReferenceComposition", 0, 0, 1350, 727);
                artboard.anchorMin = artboard.anchorMax = new Vector2(0.5f, 0.5f);
                artboard.anchoredPosition = Vector2.zero;

                var boardHit = K.Shape(artboard, "CookbookBackground", 675, 363.5f, 1350, 727, KitchenGlyph.Rounded, Color.clear);
                boardHit.radius = 0; boardHit.raycastTarget = true;

                BuildHeader();
                BuildGuide();
                BuildLeftPanel();
                BuildCenterStage();
                BuildRightPanel();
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

        private static void BuildEdgeShadow(Transform parent)
        {
            var top = K.Shape(parent, "ShadowTop", 0, 0, 1, 1, KitchenGlyph.Rounded, new Color(0.03f, 0.01f, 0.01f, 0.72f), Color.clear);
            top.rectTransform.anchorMin = new Vector2(0f, 0.86f); top.rectTransform.anchorMax = Vector2.one;
            top.rectTransform.offsetMin = top.rectTransform.offsetMax = Vector2.zero; top.radius = 0;

            var bottom = K.Shape(parent, "ShadowBottom", 0, 0, 1, 1, KitchenGlyph.Rounded, Color.clear, new Color(0.03f, 0.01f, 0.01f, 0.78f));
            bottom.rectTransform.anchorMin = Vector2.zero; bottom.rectTransform.anchorMax = new Vector2(1f, 0.16f);
            bottom.rectTransform.offsetMin = bottom.rectTransform.offsetMax = Vector2.zero; bottom.radius = 0;
        }

        private void BuildHeader()
        {
            // Letrero de madera lisa 700x92 arriba al centro-izquierda con remaches (sin franja clara del 9-slice).
            var sign = CreateWoodBoard(artboard, "HeaderSign", 390, 58, 700, 92, true);
            AddRivets(sign.rectTransform, 700, 92);

            var iconSlot = CreatePlaca(sign.rectTransform, "StationIconSlot", -294, 0, 68, 68, ColorWoodDark);
            stationHeaderImage = CreateSpriteImage(iconSlot.rectTransform, "HeaderStationIcon", 0, 0, 56, 56, null);

            stationTitleText = CreateStyledText(sign.rectTransform, "StationName", 40, 0, 576, 68, "", 34, ColorGold, TextAnchor.MiddleCenter, true, true, 18, 36);
            AddOutline(stationTitleText, ColorWoodDark, 2.5f);

            // X roja en esquina superior derecha de la pantalla, sobre todo.
            var closeGO = new GameObject("CloseBtn", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            closeGO.transform.SetParent(artboard, false);
            var closeRt = (RectTransform)closeGO.transform;
            closeRt.anchorMin = closeRt.anchorMax = new Vector2(0, 1);
            closeRt.pivot = new Vector2(0.5f, 0.5f);
            closeRt.anchoredPosition = new Vector2(1304, -46);
            closeRt.sizeDelta = new Vector2(54, 54);
            var closeImg = closeGO.GetComponent<Image>();
            closeImg.sprite = s_btnDanger;
            if (closeImg.sprite != null) closeImg.type = Image.Type.Sliced;
            else closeImg.color = ColorBadgeRed;
            closeImg.raycastTarget = true;
            closeButton = closeGO.GetComponent<Button>();
            closeButton.targetGraphic = closeImg;
            closeButton.onClick.AddListener(Close);
            UIFontHelper.SetupButton(closeButton, 1.08f, 0.92f);

            var closeTxt = CreateStyledText(closeGO.transform, "Cross", 0, 0, 48, 48, "✕", 26, Color.white, TextAnchor.MiddleCenter, false, false);
            AddOutline(closeTxt, ColorWoodDark, 2f);
            closeGO.transform.SetAsLastSibling();
        }

        private void BuildGuide()
        {
            guide = K.Rect(artboard, "Guide", 675, 363.5f, 1350, 727);

            // Retrato en marco redondo dorado a la derecha del título (acercado a la cara ~2/3 del cuadro).
            K.Shape(guide, "PortraitShadow", 804, 62, 88, 88, KitchenGlyph.Disc, new Color(0f, 0f, 0f, 0.42f));
            K.Shape(guide, "PortraitRim", 804, 59, 86, 86, KitchenGlyph.Disc, ColorGold, new Color(0.74f, 0.52f, 0.14f));
            var disc = K.Shape(guide, "PortraitMask", 804, 59, 74, 74, KitchenGlyph.Disc, new Color(0.24f, 0.36f, 0.34f));
            if (disc.gameObject.GetComponent<CanvasRenderer>() == null) disc.gameObject.AddComponent<CanvasRenderer>();
            var mask = disc.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            portrait = K.Image(disc.transform, "Portrait", 37, 96, 224, 224, null);
            portraitFallback = K.Text(disc.transform, "PortraitFallback", 37, 37, 68, 48, "Chef", 16, ColorCream).transform;

            // Globo de pergamino sin montarse sobre el panel derecho ni la X.
            var bubble = CreateNineSlice(guide, "SpeechPaper", 1054, 59, 416, 88, s_parchmentPanel, Color.white);
            guideText = CreateStyledText(bubble.rectTransform, "GuideWords", 0, 0, 386, 72,
                "Elige una receta. Luego prepara sus ingredientes sobre la estación.", 18, ColorInk, TextAnchor.MiddleCenter, false, true, 14, 20);
        }

        private void BuildLeftPanel()
        {
            leftPanelRoot = K.Rect(artboard, "LeftPanelRoot", 228, 354, 420, 468);
            CreatePlaca(leftPanelRoot, "IngredientsShadow", 4, -6, 420, 468, new Color(0f, 0f, 0f, 0.48f));
            CreateNineSliceCenter(leftPanelRoot, "IngredientsPanel", 0, 0, 420, 468, s_woodPanel, Color.white);
            CreateNineSliceCenter(leftPanelRoot, "IngredientsParchment", 0, -6, 392, 434, s_parchmentPanel, Color.white);
            CreateRibbon(leftPanelRoot, "IngredientsRibbon", 0, 224, 344, 44, ColorGreenRibbon, "INGREDIENTES");

            ingredients = K.Rect(leftPanelRoot, "IngredientsLeft", 210, 234, 420, 468);
        }

        private void BuildCenterStage()
        {
            // Marcador DishPanel detrás del escenario para compatibilidad con KitchenVisualOverlayAddon.
            var dishPanelMarker = K.Rect(artboard, "DishPanel", 675, 354, 420, 468);
            dishPanelMarker.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var stage = K.Rect(artboard, "CenterStage", 675, 354, 450, 468);

            // Ventana con marco dorado y pared de cocina de fondo.
            CreatePlaca(stage, "WindowShadow", 4, 82, 426, 282, new Color(0f, 0f, 0f, 0.48f));
            CreatePlaca(stage, "WindowOuterFrame", 0, 88, 426, 282, ColorWoodDark);
            CreatePlaca(stage, "WindowGoldFrame", 0, 88, 414, 270, ColorGold);
            var windowMask = CreatePlaca(stage, "WindowMask", 0, 88, 400, 256, new Color(0.18f, 0.12f, 0.09f, 1f));
            windowMask.gameObject.AddComponent<RectMask2D>();

            var wall = CreateSpriteImage(windowMask.rectTransform, "WindowKitchenWall", 0, 12, 460, 290, s_bgKitchen);
            if (wall != null) wall.color = new Color(0.82f, 0.75f, 0.68f, 1f);
            CreatePlaca(windowMask.rectTransform, "WindowFloor", 0, -96, 400, 66, new Color(0.24f, 0.15f, 0.10f, 0.85f));

            // Reloj arriba a la izquierda de la ventana.
            var clockBadge = CreatePlaca(stage, "ClockBadge", -124, 186, 136, 44, new Color(0.14f, 0.08f, 0.05f, 0.92f));
            CreateSpriteImage(clockBadge.rectTransform, "ClockIcon", -44, 0, 32, 32, s_clockSprite);
            clock = CreateStyledText(clockBadge.rectTransform, "CookDuration", 16, 0, 86, 36, "", 18, ColorCream, TextAnchor.MiddleCenter, false, true, 14, 18);

            // Estación grande apoyada en el piso con sombra.
            var appShadow = K.Shape(stage, "ApplianceShadow", 225, 226, 210, 34, KitchenGlyph.Disc, new Color(0f, 0f, 0f, 0.42f));
            appShadow.rectTransform.anchorMin = appShadow.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            appShadow.rectTransform.anchoredPosition = new Vector2(0, 2);
            stationImage = CreateSpriteImage(stage, "SelectedAppliance", 0, 44, 210, 152, null);

            // Luz cálida detrás del plato + vapor + plato con leve flotación.
            dishGlowImage = CreateSpriteImage(stage, "DishWarmGlow", 0, 118, 176, 176, VsEfectos.Brillo);
            if (dishGlowImage != null) dishGlowImage.color = new Color(1f, 0.82f, 0.36f, 0.55f);

            for (int i = 0; i < steamWisps.Length; i++)
            {
                var wisp = CreateSpriteImage(stage, "SteamWisp_" + i, (i - 1) * 20f, 152f, 26f, 44f, VsEfectos.Brillo);
                if (wisp != null)
                {
                    wisp.color = new Color(1f, 0.98f, 0.92f, 0f);
                    wisp.enabled = false;
                }
                steamWisps[i] = wisp;
                steamRects[i] = wisp != null ? wisp.rectTransform : null;
            }

            dishImage = CreateSpriteImage(stage, "LargeFinishedDish", 0, 118, 128, 128, null);
            dishRect = dishImage != null ? dishImage.rectTransform : null;

            // Botón ¡COMENZAR! grande con ui_button_success_9slice.
            var startGo = new GameObject("StartRecipe", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            startGo.transform.SetParent(stage, false);
            var startRt = (RectTransform)startGo.transform;
            startRt.anchoredPosition = new Vector2(0, -96);
            startRt.sizeDelta = new Vector2(344, 64);
            startBtnImg = startGo.GetComponent<Image>();
            startBtnImg.sprite = s_btnSuccess;
            if (startBtnImg.sprite != null) startBtnImg.type = Image.Type.Sliced;
            startBtnImg.raycastTarget = true;
            start = startGo.GetComponent<Button>();
            start.targetGraphic = startBtnImg;
            start.onClick.AddListener(BeginSelected);
            UIFontHelper.SetupButton(start, 1.04f, 0.96f);
            startLabel = CreateStyledText(startGo.transform, "StartLabel", 0, 0, 320, 52, "¡Comenzar!", 28, Color.white, TextAnchor.MiddleCenter, true, true, 14, 30);
            AddOutline(startLabel, ColorWoodDark, 2.5f);

            // Tarjetas para elegir Chef o Ayudante.
            BuildActorCard(stage, "ChooseChef", -104, -180, false, out chefCardFrame, out chefPortraitImg, out chefStatusText);
            BuildActorCard(stage, "ChooseHelper", 104, -180, true, out helperCardFrame, out helperPortraitImg, out helperStatusText);

            selectionText = CreateStyledText(stage, "ActorSelection", 0, -225, 420, 18, "", 14, ColorCream, TextAnchor.MiddleCenter, false, false);
            selectionText.gameObject.SetActive(false);
        }

        private void BuildActorCard(Transform parent, string name, float x, float y, bool helper, out Image frame, out Image cardPortrait, out Text status)
        {
            var holder = new GameObject(name + "_Wrap", typeof(RectTransform));
            holder.transform.SetParent(parent, false);
            var hRt = (RectTransform)holder.transform;
            hRt.anchoredPosition = new Vector2(x, y);
            hRt.sizeDelta = new Vector2(198, 72);

            frame = CreatePlaca(holder.transform, "GoldFrame", 0, 0, 206, 80, ColorGold);

            var cardGo = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            cardGo.transform.SetParent(holder.transform, false);
            var cRt = (RectTransform)cardGo.transform;
            cRt.sizeDelta = new Vector2(196, 70);
            var bg = cardGo.GetComponent<Image>();
            bg.sprite = s_parchmentPanel;
            if (bg.sprite != null) bg.type = Image.Type.Sliced;
            else bg.color = ColorPlaque;
            bg.raycastTarget = true;

            var btn = cardGo.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(() => SelectActor(helper));
            UIFontHelper.SetupButton(btn, 1.04f, 0.96f);

            var slot = CreatePlaca(cardGo.transform, "PortraitSlot", -64, 0, 50, 50, ColorWoodFrame);
            slot.gameObject.AddComponent<RectMask2D>();
            cardPortrait = CreateSpriteImage(slot.rectTransform, "ActorPortrait", 0, -38, 158, 158, null);
            if (helper)
            {
                helperEmptyPlusText = CreateStyledText(slot.rectTransform, "EmptyHelperPlus", 0, 0, 44, 44, "+", 28, ColorGold, TextAnchor.MiddleCenter, false, false);
                helperEmptyPlusText.gameObject.SetActive(false);
            }

            CreateStyledText(cardGo.transform, "Role", 24, 14, 122, 26, helper ? "Ayudante" : "Chef", 18, ColorInk, TextAnchor.MiddleLeft, false, true, 14, 19);
            status = CreateStyledText(cardGo.transform, "Status", 24, -14, 122, 24, helper ? "Sin contratar" : "Listo", 14, new Color(0.35f, 0.24f, 0.14f, 1f), TextAnchor.MiddleLeft, false, true, 14, 15);
        }

        private void BuildRightPanel()
        {
            rightPanelRoot = K.Rect(artboard, "RightPanelRoot", 1122, 354, 420, 468);
            CreatePlaca(rightPanelRoot, "MasteryShadow", 4, -6, 420, 468, new Color(0f, 0f, 0f, 0.48f));
            CreateNineSliceCenter(rightPanelRoot, "MasteryPanel", 0, 0, 420, 468, s_woodPanel, Color.white);
            CreateNineSliceCenter(rightPanelRoot, "MasteryParchment", 0, -6, 392, 434, s_parchmentPanel, Color.white);
            CreateRibbon(rightPanelRoot, "MasteryRibbon", 0, 224, 344, 44, ColorOrangeRibbon, "LA RECETA");

            recipeDetail = K.Rect(rightPanelRoot, "MasteryAndRewardsRight", 210, 234, 420, 468);
        }

        private void BuildRecipeStrip()
        {
            shelfRoot = K.Rect(artboard, "RecipeShelfRoot", 675, 656, 1310, 134);
            CreatePlaca(shelfRoot, "RecipeStripShadow", 0, -6, 1310, 134, new Color(0f, 0f, 0f, 0.55f));
            CreateWoodBoardCenter(shelfRoot, "RecipeStripWood", 0, 0, 1310, 134);

            var viewport = new GameObject("DishCarousel", typeof(RectTransform), typeof(RectMask2D), typeof(Image), typeof(ScrollRect));
            viewport.transform.SetParent(shelfRoot, false);
            var vpRt = (RectTransform)viewport.transform;
            vpRt.sizeDelta = new Vector2(1140, 130);
            viewport.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);

            strip = viewport.GetComponent<ScrollRect>();
            strip.horizontal = true;
            strip.vertical = false;
            strip.movementType = ScrollRect.MovementType.Clamped;
            strip.onValueChanged.AddListener(_ => UpdateArrowButtons());

            var content = new GameObject("Content", typeof(RectTransform));
            content.transform.SetParent(vpRt, false);
            var cRt = (RectTransform)content.transform;
            cRt.anchorMin = cRt.anchorMax = new Vector2(0, 1);
            cRt.pivot = new Vector2(0, 1);
            cRt.sizeDelta = new Vector2(1140, 130);

            strip.content = cRt;
            strip.viewport = vpRt;
            stripContent = cRt;
            recipeListContainer = cRt;

            prevRecipesBtn = CreateShelfArrow(shelfRoot, "PreviousRecipes", -612, "‹", () => Page(-1), out prevRecipesImg);
            nextRecipesBtn = CreateShelfArrow(shelfRoot, "NextRecipes", 612, "›", () => Page(1), out nextRecipesImg);
        }

        private Button CreateShelfArrow(Transform parent, string name, float x, string glyph, UnityEngine.Events.UnityAction action, out Image img)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, 0);
            rt.sizeDelta = new Vector2(64, 96);
            img = go.GetComponent<Image>();
            img.sprite = s_btnSecondary;
            if (img.sprite != null) img.type = Image.Type.Sliced;
            img.raycastTarget = true;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(action);
            UIFontHelper.SetupButton(btn, 1.06f, 0.94f);
            var txt = CreateStyledText(go.transform, "ArrowGlyph", 0, 0, 56, 84, glyph, 34, ColorCream, TextAnchor.MiddleCenter, false, false);
            AddOutline(txt, ColorWoodDark, 2f);
            return btn;
        }

        private void Page(int direction)
        {
            if (strip == null) return;
            strip.horizontalNormalizedPosition = Mathf.Clamp01(strip.horizontalNormalizedPosition + direction * 0.35f);
            UpdateArrowButtons();
        }

        private void UpdateArrowButtons()
        {
            if (strip == null || strip.content == null || strip.viewport == null) return;
            bool scrollable = strip.content.rect.width > strip.viewport.rect.width + 4f;
            float pos = strip.horizontalNormalizedPosition;
            bool canPrev = scrollable && pos > 0.01f;
            bool canNext = scrollable && pos < 0.99f;
            if (prevRecipesBtn != null)
            {
                prevRecipesBtn.gameObject.SetActive(canPrev);
                prevRecipesBtn.interactable = canPrev;
            }
            if (nextRecipesBtn != null)
            {
                nextRecipesBtn.gameObject.SetActive(canNext);
                nextRecipesBtn.interactable = canNext;
            }

            float leftEdge = canPrev ? -570f : -640f;
            float rightEdge = canNext ? 570f : 640f;
            float newWidth = rightEdge - leftEdge;
            float newCenterX = (leftEdge + rightEdge) * 0.5f;
            if (!Mathf.Approximately(strip.viewport.sizeDelta.x, newWidth) ||
                !Mathf.Approximately(strip.viewport.anchoredPosition.x, newCenterX))
            {
                strip.viewport.anchoredPosition = new Vector2(newCenterX, 0f);
                strip.viewport.sizeDelta = new Vector2(newWidth, 130f);
            }
        }

        private void AddFavorite(RectTransform tile, RecipeSO recipe)
        {
            if (targetAppliance != null || string.IsNullOrEmpty(recipe.recipeID)) return;
            bool pinned = favorites != null && favorites.Contains(recipe.recipeID);

            var go = new GameObject("Favorite", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(tile, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(tile.sizeDelta.x - 22, -22);
            rt.sizeDelta = new Vector2(44, 44);
            var hit = go.GetComponent<Image>();
            hit.color = new Color(0, 0, 0, 0.001f);
            hit.raycastTarget = true;

            var star = CreateSpriteImage(go.transform, "Star", 0, 0, 26, 26, s_iconStar);
            if (star != null) star.color = pinned ? Color.white : new Color(0.38f, 0.34f, 0.30f, 0.65f);

            var button = go.GetComponent<Button>();
            button.targetGraphic = hit;
            button.onClick.AddListener(() =>
            {
                RecipeMenuOrdering.Toggle(recipe.recipeID);
                SortMenu();
                selectedIndex = recipes.IndexOf(selectedRecipe);
                BuildStripItems(stationImage != null ? stationImage.sprite : null);
                RenderSelectedRecipe();
            });
        }

        private void BuildStripItems(Sprite appliance)
        {
            EnsureSpritesLoaded();
            K.Clear(stripContent);
            recipeHalos.Clear();
            recipeHaloIDs.Clear();
            recipeCardRects.Clear();
            recipeCardGlows.Clear();
            recipeCardBorders.Clear();

            var unlockedRecipes = new List<RecipeSO>();
            var blockedRecipes = new List<RecipeSO>();
            foreach (var r in recipes)
            {
                if (r == null) continue;
                if (Unlocked(r)) unlockedRecipes.Add(r);
                else blockedRecipes.Add(r);
            }

            int totalCount = unlockedRecipes.Count + blockedRecipes.Count;
            ((RectTransform)stripContent).sizeDelta = new Vector2(Mathf.Max(1140, totalCount * 178 + 16), 130);

            var subtitles = BuildDuplicateSubtitles(recipes);
            for (int i = 0; i < unlockedRecipes.Count; i++)
            {
                subtitles.TryGetValue(unlockedRecipes[i], out string sub);
                CreateShelfRecipeCard(unlockedRecipes[i], i, true, sub);
            }

            for (int i = 0; i < blockedRecipes.Count; i++)
            {
                subtitles.TryGetValue(blockedRecipes[i], out string sub);
                CreateShelfRecipeCard(blockedRecipes[i], unlockedRecipes.Count + i, false, sub);
            }

            strip.horizontalNormalizedPosition = 0;
            UpdateArrowButtons();
        }

        /// <summary>
        /// Cuando dos o más recetas comparten el mismo título visible, devuelve un subtítulo corto
        /// ("con &lt;ingrediente&gt;") usando el primer ingrediente que las distingue.
        /// </summary>
        public static Dictionary<RecipeSO, string> BuildDuplicateSubtitles(IList<RecipeSO> list)
        {
            var result = new Dictionary<RecipeSO, string>();
            if (list == null || list.Count < 2) return result;

            var byTitle = new Dictionary<string, List<RecipeSO>>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < list.Count; i++)
            {
                var r = list[i];
                if (r == null) continue;
                string title = string.IsNullOrEmpty(r.recipeName) ? r.recipeID : DishTitle(r.recipeName);
                if (string.IsNullOrEmpty(title)) continue;
                if (!byTitle.TryGetValue(title, out var group))
                {
                    group = new List<RecipeSO>();
                    byTitle[title] = group;
                }
                group.Add(r);
            }

            foreach (var group in byTitle.Values)
            {
                if (group.Count < 2) continue;
                for (int i = 0; i < group.Count; i++)
                {
                    var r = group[i];
                    string ingName = FindDistinguishingIngredientName(r, group);
                    if (!string.IsNullOrEmpty(ingName))
                        result[r] = "con " + ingName.ToLowerInvariant();
                }
            }
            return result;
        }

        private static string FindDistinguishingIngredientName(RecipeSO target, List<RecipeSO> group)
        {
            if (target == null || target.requiredIngredients == null) return null;
            for (int i = 0; i < target.requiredIngredients.Count; i++)
            {
                var req = target.requiredIngredients[i];
                if (req == null || req.ingredient == null) continue;
                string id = req.ingredient.ingredientID ?? req.ingredient.ingredientName;
                bool sharedByAll = true;
                for (int j = 0; j < group.Count; j++)
                {
                    var other = group[j];
                    if (other == null || other == target) continue;
                    bool otherHas = false;
                    if (other.requiredIngredients != null)
                    {
                        for (int k = 0; k < other.requiredIngredients.Count; k++)
                        {
                            var oReq = other.requiredIngredients[k];
                            if (oReq != null && oReq.ingredient != null &&
                                (oReq.ingredient.ingredientID ?? oReq.ingredient.ingredientName) == id)
                            {
                                otherHas = true;
                                break;
                            }
                        }
                    }
                    if (!otherHas) { sharedByAll = false; break; }
                }
                if (!sharedByAll) return req.ingredient.ingredientName;
            }
            return target.requiredIngredients.Count > 0 && target.requiredIngredients[0]?.ingredient != null
                ? target.requiredIngredients[0].ingredient.ingredientName
                : null;
        }

        private void CreateShelfRecipeCard(RecipeSO recipe, int stripIndex, bool unlocked, string duplicateSubtitle = null)
        {
            float x = 92 + stripIndex * 178;
            string prefix = unlocked ? "Recipe_" : "RecipeBlocked_";
            var tile = K.Rect(stripContent, prefix + recipe.recipeID, x, 65, 168, 122);

            var glow = CreateSpriteImage(tile, "SelectedGlow", 0, 0, 212, 152, VsEfectos.Brillo);
            if (glow != null) { glow.color = new Color(1f, 0.80f, 0.25f, 0.72f); glow.enabled = false; }

            var border = CreatePlaca(tile, "SelectedGoldBorder", 0, 0, 176, 130, ColorGold);
            border.enabled = false;

            var cardBg = tile.gameObject.AddComponent<Image>();
            cardBg.sprite = s_parchmentPanel;
            if (cardBg.sprite != null) cardBg.type = Image.Type.Sliced;
            cardBg.color = unlocked ? Color.white : new Color(0.45f, 0.42f, 0.40f, 0.92f);
            cardBg.raycastTarget = true;

            bool isOrdered = unlocked && !string.IsNullOrEmpty(recipe.recipeID) && orderedRecipeIDs.Contains(recipe.recipeID);
            var dishSprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
            var dishCard = CreateSpriteImage(tile, "Dish", isOrdered ? 18 : 10, isOrdered ? 10 : 18, isOrdered ? 60 : 66, isOrdered ? 46 : 52, dishSprite);
            if (dishCard != null && !unlocked) dishCard.color = new Color(0.42f, 0.42f, 0.42f, 0.85f);

            // Tiempo chico a la izquierda (debajo de la cinta PEDIDO si existe).
            var timePlaque = CreatePlaca(tile, "TimePlaque", -46, isOrdered ? 12 : 26, 66, 22, unlocked ? new Color(0.24f, 0.14f, 0.08f, 0.92f) : new Color(0.14f, 0.10f, 0.08f, 0.95f));
            if (unlocked && s_clockSprite != null)
                CreateSpriteImage(timePlaque.rectTransform, "ClockMini", -22, 0, 14, 14, s_clockSprite);
            var timeTxt = CreateStyledText(timePlaque.rectTransform, "Duration", unlocked ? 8 : 0, 0, unlocked ? 46 : 62, 20,
                unlocked ? K.Duration(TimeFor(recipe)) : $"Nv.{recipe.unlockLevel}", 14, ColorCream, TextAnchor.MiddleCenter, false, true, 14, 14);
            if (unlocked) TrackThaw(recipe, timeTxt);

            // Nombre de la receta (y subtítulo chico cuando hay recetas homónimas).
            string shortTitle = string.IsNullOrEmpty(recipe.recipeName) ? recipe.recipeID : DishTitle(recipe.recipeName);
            bool hasSub = !string.IsNullOrEmpty(duplicateSubtitle);
            var nameTxt = CreateStyledText(tile, "RecipeName", 0, hasSub ? -23 : -34, 156, hasSub ? 24 : 40, shortTitle, 14,
                unlocked ? ColorInk : ColorCream, TextAnchor.MiddleCenter, false, true, 14, 15);
            nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            nameTxt.verticalOverflow = VerticalWrapMode.Truncate;
            if (hasSub)
            {
                var subTxt = CreateStyledText(tile, "RecipeSubtitle", 0, -44, 156, 18, duplicateSubtitle, 14,
                    unlocked ? new Color(0.36f, 0.24f, 0.12f, 1f) : ColorCream, TextAnchor.MiddleCenter, false, true, 12, 14);
                subTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                subTxt.verticalOverflow = VerticalWrapMode.Truncate;
            }

            // Cinta roja PEDIDO arriba al centro sin tapar el reloj.
            if (isOrdered)
            {
                var ribbon = CreatePlaca(tile, "OrderRibbon", 0, 48, 92, 26, ColorBadgeRed);
                var ribTxt = CreateStyledText(ribbon.rectTransform, "OrderLabel", 0, 0, 88, 24, "PEDIDO", 14, Color.white, TextAnchor.MiddleCenter, false, false);
                ribTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                ribTxt.verticalOverflow = VerticalWrapMode.Overflow;
                AddOutline(ribTxt, ColorWoodDark, 1.5f);
            }

            var button = tile.gameObject.AddComponent<Button>();
            button.targetGraphic = cardBg;
            if (unlocked)
            {
                int originalIndex = recipes.IndexOf(recipe);
                button.onClick.AddListener(() =>
                {
                    if (originalIndex >= 0)
                    {
                        selectedIndex = originalIndex;
                        selectedRecipe = recipes[originalIndex];
                        TriggerDishBounce();
                        RenderSelectedRecipe();
                    }
                });
            }
            else
            {
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => { });
                DrawPadlockIcon(tile, -52, 30);
                var tooltip = tile.gameObject.AddComponent<RecipeLockTooltip>();
                tooltip.Configure($"Receta bloqueada. Sube al nivel {recipe.unlockLevel} para prepararla.");
            }

            recipeHaloIDs.Add(recipe.recipeID);
            recipeCardRects.Add(tile);
            recipeCardGlows.Add(glow);
            recipeCardBorders.Add(border);

            AddFavorite(tile, recipe);
        }

        private static void DrawPadlockIcon(Transform parent, float x, float y)
        {
            var lockRoot = new GameObject("Padlock", typeof(RectTransform));
            lockRoot.transform.SetParent(parent, false);
            var rt = (RectTransform)lockRoot.transform;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(22, 24);
            CreatePlaca(rt, "Shackle", 0, 6, 14, 12, new Color(0.85f, 0.85f, 0.88f, 1f));
            CreatePlaca(rt, "Body", 0, -3, 18, 14, ColorGold);
        }

        private void RenderSelectedRecipe()
        {
            EnsureSpritesLoaded();
            navigationDirty = true;
            K.Clear(ingredients);
            K.Clear(recipeDetail);
            thawLabels.Remove(clock);

            if (expiredCount > 0 || discardedCount > 0)
            {
                var discard = K.Button(ingredients, "DiscardExpired", 210, 82, 368, 52,
                    DiscardCaption, DiscardExpired, K.Gold, K.Gold);
                var discardTxt = discard.GetComponentInChildren<Text>(true);
                if (discardTxt != null)
                {
                    discardTxt.fontSize = UIFontHelper.ScaleFontSize(16, 14);
                    UIFontHelper.RegisterScaledText(discardTxt, 16, 14);
                }
                discard.interactable = expiredCount > 0;
            }

            string selectedID = selectedRecipe != null ? selectedRecipe.recipeID : null;
            for (int i = 0; i < recipeCardRects.Count; i++)
            {
                bool active = i < recipeHaloIDs.Count && recipeHaloIDs[i] == selectedID;
                if (recipeCardGlows[i] != null) recipeCardGlows[i].enabled = active;
                if (recipeCardBorders[i] != null) recipeCardBorders[i].enabled = active;
                if (recipeCardRects[i] != null)
                {
                    var pos = recipeCardRects[i].anchoredPosition;
                    recipeCardRects[i].anchoredPosition = new Vector2(pos.x, active ? -58f : -65f);
                }
            }

            if (stationHeaderImage != null && stationImage != null)
            {
                stationHeaderImage.sprite = stationImage.sprite;
                stationHeaderImage.enabled = stationImage.sprite != null;
            }

            if (selectedRecipe == null)
            {
                if (dishImage != null) dishImage.enabled = false;
                if (dishGlowImage != null) dishGlowImage.enabled = false;
                showSteam = false;
                UpdateSteamVisuals(false);
                start.interactable = false;
                startLabel.text = "Sin recetas";
                clock.text = "";
                UpdateStartButtonVisual(false, false);
                RefreshMobileContent();
                return;
            }

            var recipe = selectedRecipe;
            bool preparing = targetStation != null && targetStation.currentState == StationState.Preparing;
            string preparingName = targetStation != null && targetStation.currentRecipe != null ? targetStation.currentRecipe.recipeName : recipe.recipeName;
            guideText.text = preparing
                ? $"Preparación en curso de {preparingName}. Cierra el panel para tocar los pasos sobre la estación."
                : $"{PrepareLine(recipe.recipeName)}. Revisa los ingredientes y toca ¡Comenzar!";

            dishImage.sprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
            dishImage.enabled = dishImage.sprite != null;
            if (dishGlowImage != null) dishGlowImage.enabled = dishImage.enabled;

            StationType activeStationType = targetStation != null ? targetStation.stationType : recipe.requiredStation;
            showSteam = dishImage.enabled && IsHotRecipe(recipe, activeStationType);
            UpdateSteamVisuals(showSteam);

            RenderIngredientsList(recipe);
            RenderRightRecipeDetails(recipe);

            clock.text = recipe.cookTimeSeconds <= 0 ? "Acción directa" : K.Duration(TimeFor(recipe));
            string reason = "Sin operación disponible";
            bool thawing = thawDeadlines.ContainsKey(recipe);
            if (thawing)
            {
                TrackThaw(recipe, clock);
                guideText.text = recipe.recipeName + ". Espera a que termine para recalentar.";
                reason = "Descongelando…";
            }

            ApplianceOperation selectedOperation = null;
            if (targetAppliance != null) operations.TryGetValue(recipe, out selectedOperation);
            bool canCook = !thawing && !preparing && (targetAppliance != null
                ? selectedOperation != null && targetAppliance.Check(selectedOperation, out reason)
                : targetStation != null && targetStation.CanCook(recipe, out reason));

            start.interactable = canCook;
            startLabel.text = preparing ? "Preparando…" : canCook ? "¡Comenzar!" : !Unlocked(recipe) ? $"Nivel {recipe.unlockLevel}" : reason;
            int startBaseSize = canCook ? 28 : 20;
            startLabel.fontSize = UIFontHelper.ScaleFontSize(startBaseSize, 14);
            UIFontHelper.RegisterScaledText(startLabel, startBaseSize, 14);
            UpdateStartButtonVisual(canCook, preparing);
            UpdateActorCardsVisual();

            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            RefreshMobileContent();
        }

        private void RenderIngredientsList(RecipeSO recipe)
        {
            int count = recipe.requiredIngredients != null ? recipe.requiredIngredients.Count : 0;
            bool hasDiscardBanner = expiredCount > 0 || discardedCount > 0;
            float vpTop = hasDiscardBanner ? 116f : 60f;
            float vpHeight = hasDiscardBanner ? 316f : IngredientViewportHeight;

            var viewport = K.Rect(ingredients, "IngredientViewport", 210, vpTop + vpHeight * 0.5f, 384, vpHeight);
            viewport.gameObject.AddComponent<RectMask2D>();
            var catcher = viewport.gameObject.AddComponent<Image>();
            catcher.color = new Color(0, 0, 0, 0.001f);
            var scroller = viewport.gameObject.AddComponent<ScrollRect>();
            scroller.horizontal = false;
            scroller.vertical = true;
            scroller.movementType = ScrollRect.MovementType.Clamped;

            var content = K.Rect(viewport, "IngredientContent", 0, 0, 384, IngredientContentHeight(count));
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            scroller.viewport = viewport;
            scroller.content = content;

            int rowHeight = IngredientRowHeightForCount(count);
            for (int i = 0; i < count; i++)
            {
                var req = recipe.requiredIngredients[i];
                if (req == null || req.ingredient == null) continue;
                int stock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID) : 0;
                bool enough = stock >= req.amount;
                float yCenter = rowHeight * 0.5f + i * rowHeight;

                var rowRect = K.Rect(content, "Ingredient_" + i, 192, yCenter, 374, rowHeight - 6);
                var rowBg = rowRect.gameObject.AddComponent<Image>();
                rowBg.sprite = VsEfectos.Casilla;
                rowBg.type = Image.Type.Sliced;
                rowBg.color = enough ? new Color(0.97f, 0.93f, 0.80f, 1f) : new Color(0.98f, 0.88f, 0.84f, 1f);
                rowBg.raycastTarget = true;

                var rowBtn = rowRect.gameObject.AddComponent<Button>();
                rowBtn.targetGraphic = rowBg;
                rowBtn.onClick.AddListener(() => ShowIngredient(req));
                UIFontHelper.SetupButton(rowBtn, 1.02f, 0.98f);

                // Casilla hundida con marco y dibujo grande (76 px).
                CreatePlaca(rowRect, "SlotFrame", -140, 0, 80, 80, ColorWoodFrame);
                CreatePlaca(rowRect, "SlotInner", -140, 0, 74, 74, ColorRecess);
                CreateSpriteImage(rowRect, "IngredientIcon", -140, 0, 76, 76, ResolveIngredientIcon(req.ingredient));

                var nameTxt = CreateStyledText(rowRect, "IngredientName_" + i, -4, 14, 178, 44, req.ingredient.ingredientName, 21, ColorInk, TextAnchor.MiddleLeft, false, true, 14, 22);
                nameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                nameTxt.verticalOverflow = VerticalWrapMode.Truncate;

                var qtyTxt = CreateStyledText(rowRect, "Quantity_" + i, -4, -24, 178, 24, $"Tienes {stock} · Usas {req.amount}", 14,
                    enough ? new Color(0.18f, 0.42f, 0.14f, 1f) : new Color(0.62f, 0.14f, 0.10f, 1f), TextAnchor.MiddleLeft, false, true, 14, 15);

                if (enough)
                {
                    var stamp = CreatePlaca(rowRect, "Check_" + i, 140, 0, 46, 46, ColorBadgeGreen);
                    K.Shape(stamp.transform, "CheckMark", 23, 23, 26, 26, KitchenGlyph.Check, Color.white);
                }
                else
                {
                    var miss = CreatePlaca(rowRect, "MissingBadge_" + i, 132, 0, 88, 38, ColorBadgeRed);
                    CreateStyledText(miss.rectTransform, "MissingText", 0, 0, 80, 32, $"Faltan {req.amount - stock}", 14, Color.white, TextAnchor.MiddleCenter, false, true, 14, 15);
                }
            }

            if (IngredientContentHeight(count) > vpHeight)
            {
                CreateStyledText(ingredients, "MoreIngredients", 210, 446, 360, 24,
                    $"Desliza para ver más ({count} ingredientes)", 14, new Color(0.36f, 0.22f, 0.11f, 1f), TextAnchor.MiddleCenter, false, true, 14, 15);
            }
        }

        private void RenderRightRecipeDetails(RecipeSO recipe)
        {
            var recipeNameText = CreateStyledText(recipeDetail, "RecipeName", 0, 156, 366, 58, recipe.recipeName, 30, ColorInk, TextAnchor.MiddleCenter, false, true, 14, 32);
            recipeNameText.horizontalOverflow = HorizontalWrapMode.Wrap;

            int stars = Stars(recipe);
            ApplianceOperation selectedOperation = null;
            if (targetAppliance != null) operations.TryGetValue(recipe, out selectedOperation);
            bool hasMastery = selectedOperation == null || selectedOperation.kind == ApplianceOperationKind.Craft;

            if (hasMastery)
            {
                for (int i = 0; i < 3; i++)
                {
                    float sx = (i - 1) * 62f;
                    var starShadow = CreateSpriteImage(recipeDetail, "StarShadow_" + i, sx + 2f, 101f, 48, 48, s_iconStar);
                    if (starShadow != null) starShadow.color = new Color(0.15f, 0.08f, 0.04f, 0.45f);
                    var starImg = CreateSpriteImage(recipeDetail, "Star_" + i, sx, 104f, 44, 44, s_iconStar);
                    if (starImg != null) starImg.color = i < stars ? Color.white : new Color(0.30f, 0.25f, 0.20f, 0.50f);
                }

                int batches = RecipeManager.Instance != null ? RecipeManager.Instance.GetCompletedBatches(recipe.recipeID) : 0;
                int goal = CookingRules.NextMasteryGoal(batches);
                int prevGoal = stars == 0 ? 0 : stars == 1 ? 3 : 8;
                float fill = stars >= 3 ? 1f : Mathf.Clamp01((batches - prevGoal) / (float)Mathf.Max(1, goal - prevGoal));

                var barFrame = CreatePlaca(recipeDetail, "MasteryBarFrame", -32, 66, 276, 20, ColorWoodFrame);
                var barBg = CreatePlaca(barFrame.rectTransform, "MasteryBarBg", 0, 0, 270, 14, new Color(0.88f, 0.82f, 0.68f, 1f));
                if (fill > 0.01f)
                {
                    CreatePlaca(barBg.rectTransform, "MasteryBarFill", -(266f * (1f - fill)) * 0.5f, 0, Mathf.Max(10f, 266f * fill), 10, ColorGold);
                }
                string barRatioText = stars >= 3 ? $"{batches}/{batches}" : $"{batches} / {goal}";
                CreateStyledText(recipeDetail, "MasteryCount", 136, 66, 72, 24, barRatioText, 15, ColorInk, TextAnchor.MiddleCenter, false, true, 14, 16);

                string mastery = stars >= 3 ? "¡Receta dominada!" : $"Faltan {Mathf.Max(0, goal - batches)} para la próxima estrella";
                CreateStyledText(recipeDetail, "MasteryProgress", 0, 36, 356, 36, mastery, 16, ColorInk, TextAnchor.MiddleCenter, false, true, 14, 17);
            }
            else
            {
                CreateStyledText(recipeDetail, "MasteryProgress", 0, 64, 356, 40, ProductionProfiles.Verb(selectedOperation.action), 20, ColorInk, TextAnchor.MiddleCenter, false, true, 14, 22);
            }

            // Placas de información: precio, platos por tanda y rebaja solo si > 0.
            string rewardText = selectedOperation != null
                ? (selectedOperation.craft != null ? $"+{selectedOperation.craft.experienceReward} XP" : "Transferencia sin energía")
                : recipe.outputIngredient != null
                    ? $"+{recipe.experienceReward} XP"
                    : VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice);

            var pricePlaque = CreatePlaca(recipeDetail, "PricePlaque", 0, -18, 344, 42, ColorPlaque);
            CreateSpriteImage(pricePlaque.rectTransform, "CoinIcon", -142, 0, 28, 28, s_iconCoin);
            CreateStyledText(pricePlaque.rectTransform, "SaleReward", 18, 0, 280, 34, rewardText, 20, ColorInk, TextAnchor.MiddleLeft, false, true, 14, 22);

            string servingText = selectedOperation != null
                ? $"{selectedOperation.amount} · {selectedOperation.Destination}"
                : recipe.outputIngredient != null
                    ? $"{recipe.outputAmount} · Inventario de insumos"
                    : "1 plato por tanda";

            var servPlaque = CreatePlaca(recipeDetail, "ServingsPlaque", 0, -68, 344, 42, ColorPlaque);
            CreateSpriteImage(servPlaque.rectTransform, "ServingsIcon", -142, 0, 26, 26, dishImage != null ? dishImage.sprite : s_iconHeart);
            CreateStyledText(servPlaque.rectTransform, "Servings", 18, 0, 280, 34, servingText, 17, ColorInk, TextAnchor.MiddleLeft, false, true, 14, 18);

            if (hasMastery && stars > 0)
            {
                var effPlaque = CreatePlaca(recipeDetail, "EfficiencyPlaque", 0, -116, 344, 38, new Color(0.86f, 0.94f, 0.78f, 1f));
                CreateSpriteImage(effPlaque.rectTransform, "ClockSmall", -142, 0, 24, 24, s_clockSprite);
                CreateStyledText(effPlaque.rectTransform, "Efficiency", 18, 0, 280, 32, $"Maestría: −{stars * 5}% tiempo", 16, ColorBadgeGreen, TextAnchor.MiddleLeft, false, true, 14, 17);
            }

            // Botón Experimentar con ui_button_primary_9slice, sin emoji.
            var expGo = new GameObject("ExperimentButton", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            expGo.transform.SetParent(recipeDetail, false);
            var expRt = (RectTransform)expGo.transform;
            expRt.anchoredPosition = new Vector2(0, -176);
            expRt.sizeDelta = new Vector2(280, 50);
            var expImg = expGo.GetComponent<Image>();
            expImg.sprite = s_btnPrimary;
            if (expImg.sprite != null) expImg.type = Image.Type.Sliced;
            expImg.raycastTarget = true;
            var expBtn = expGo.GetComponent<Button>();
            expBtn.targetGraphic = expImg;
            expBtn.onClick.AddListener(OpenStationExperiment);
            UIFontHelper.SetupButton(expBtn, 1.04f, 0.96f);
            var expTxt = CreateStyledText(expGo.transform, "ExperimentLabel", 0, 0, 260, 42, "Experimentar", 20, Color.white, TextAnchor.MiddleCenter, true, true, 14, 22);
            AddOutline(expTxt, ColorWoodDark, 2f);
        }

        private void UpdateStartButtonVisual(bool canCook, bool preparing)
        {
            lastCanCookPulse = canCook;
            if (startBtnImg != null)
                startBtnImg.color = canCook ? Color.white : new Color(0.54f, 0.54f, 0.54f, 0.92f);
            if (!canCook && start != null)
                start.transform.localScale = Vector3.one;
        }

        private void UpdateActorCardsVisual()
        {
            var selected = ResolveDefaultActorCached();
            bool helperSelected = selected != null && selected.IsHelper;
            bool hasHelper = false;
            Sprite chefSprite = null, helperSprite = null;

            foreach (var actor in KitchenActor.ActiveActors)
            {
                if (actor == null) continue;
                if (actor.IsHelper)
                {
                    hasHelper = true;
                    if (helperSprite == null) helperSprite = ResolveActorPortrait(actor);
                }
                else if (chefSprite == null)
                {
                    chefSprite = ResolveActorPortrait(actor);
                }
            }

            if (chefPortraitImg != null)
            {
                chefPortraitImg.sprite = chefSprite != null ? chefSprite : s_mentorPortrait;
                chefPortraitImg.enabled = chefPortraitImg.sprite != null;
            }
            if (helperPortraitImg != null)
            {
                helperPortraitImg.sprite = helperSprite;
                helperPortraitImg.enabled = helperSprite != null;
            }
            if (helperEmptyPlusText != null)
            {
                helperEmptyPlusText.gameObject.SetActive(!hasHelper || helperSprite == null);
            }
            if (chefCardFrame != null) chefCardFrame.enabled = !helperSelected;
            if (helperCardFrame != null) helperCardFrame.enabled = hasHelper && helperSelected;
            if (chefStatusText != null) chefStatusText.text = !helperSelected ? "Seleccionado" : "Disponible";
            if (helperStatusText != null)
            {
                helperStatusText.text = !hasHelper ? "Sin contratar" : helperSelected ? "Seleccionado" : "Disponible";
                helperStatusText.color = hasHelper ? new Color(0.35f, 0.24f, 0.14f, 1f) : new Color(0.50f, 0.45f, 0.40f, 1f);
            }
            if (helperCardFrame != null && helperCardFrame.transform.parent != null)
            {
                var helperBtn = helperCardFrame.transform.parent.Find("ChooseHelper")?.GetComponent<Image>();
                if (helperBtn != null) helperBtn.color = hasHelper ? Color.white : new Color(0.68f, 0.65f, 0.60f, 0.85f);
            }
        }

        private static Sprite ResolveActorPortrait(KitchenActor actor)
        {
            if (actor == null) return null;
            var save = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
            string id = actor.IsHelper ? save?.selectedHelperCharacterID : save?.selectedPlayerCharacterID;
            var ch = LoadCharacterCached(id);
            return ch != null ? ch.portrait : null;
        }

        private static bool IsHotRecipe(RecipeSO recipe, StationType stationType)
        {
            if (recipe == null || recipe.category == RecipeCategory.Bebida) return false;
            string name = (recipe.recipeName ?? string.Empty).ToLowerInvariant();
            if (name.Contains("ensalada") || name.Contains("helado") || name.Contains("jugo") || name.Contains("mote"))
                return false;
            StationType st = stationType != StationType.None ? stationType : recipe.requiredStation;
            return st == StationType.Cocina || st == StationType.Parrilla ||
                   st == StationType.Horno || st == StationType.HornoIndustrial ||
                   st == StationType.Freidora;
        }

        private void UpdateSteamVisuals(bool visible)
        {
            for (int i = 0; i < steamWisps.Length; i++)
            {
                if (steamWisps[i] != null) steamWisps[i].enabled = visible;
            }
        }

        private void StartEntryAnimation()
        {
            entryTimer = 0f;
            ApplyEntryProgress(0f);
        }

        private void ResetEntryAnimation()
        {
            entryTimer = -1f;
            dishBounceTimer = -1f;
            ApplyEntryProgress(1f);
        }

        private void TriggerDishBounce()
        {
            dishBounceTimer = 0f;
        }

        private void ApplyEntryProgress(float t)
        {
            float ease = 1f - Mathf.Pow(1f - Mathf.Clamp01(t), 3f);
            if (leftPanelRoot != null) leftPanelRoot.anchoredPosition = new Vector2(Mathf.Lerp(-240f, 228f, ease), -354f);
            if (rightPanelRoot != null) rightPanelRoot.anchoredPosition = new Vector2(Mathf.Lerp(1590f, 1122f, ease), -354f);
            if (shelfRoot != null) shelfRoot.anchoredPosition = new Vector2(675f, Mathf.Lerp(-800f, -656f, ease));
        }

        private void TickVisualAnimations()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            float now = Time.unscaledTime;

            if (entryTimer >= 0f)
            {
                entryTimer += dt;
                float t = Mathf.Clamp01(entryTimer / EntryDuration);
                ApplyEntryProgress(t);
                if (t >= 1f) entryTimer = -1f;
            }

            if (dishGlowImage != null && dishGlowImage.enabled)
            {
                dishGlowImage.rectTransform.Rotate(0f, 0f, dt * 18f);
            }

            if (dishRect != null && dishImage != null && dishImage.enabled)
            {
                float floatY = Mathf.Sin(now * 2.4f) * 4f;
                dishRect.anchoredPosition = new Vector2(0f, 118f + floatY);

                if (dishBounceTimer >= 0f)
                {
                    dishBounceTimer += dt;
                    float bt = Mathf.Clamp01(dishBounceTimer / DishBounceDuration);
                    float scale = 1f + 0.16f * Mathf.Sin(bt * Mathf.PI);
                    dishRect.localScale = new Vector3(scale, scale, 1f);
                    if (bt >= 1f)
                    {
                        dishBounceTimer = -1f;
                        dishRect.localScale = Vector3.one;
                    }
                }
            }

            if (showSteam)
            {
                for (int i = 0; i < steamRects.Length; i++)
                {
                    if (steamRects[i] == null || steamWisps[i] == null) continue;
                    float phase = Mathf.Repeat(now * 0.55f + i * 0.33f, 1f);
                    steamRects[i].anchoredPosition = new Vector2((i - 1) * 18f + Mathf.Sin(now * 2f + i) * 5f, 146f + phase * 42f);
                    float alpha = Mathf.Sin(phase * Mathf.PI) * 0.45f;
                    steamWisps[i].color = new Color(1f, 0.98f, 0.92f, alpha);
                }
            }

            if (lastCanCookPulse && start != null)
            {
                float pulse = 1f + 0.028f * (0.5f + 0.5f * Mathf.Sin(now * 3.6f));
                start.transform.localScale = new Vector3(pulse, pulse, 1f);
            }
        }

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

        private static Image CreatePlaca(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var img = Junta3UI.Placa(name, parent, color, new Vector2(x, y), new Vector2(w, h));
            img.raycastTarget = false;
            return img;
        }

        private static Image CreateWoodBoard(Transform parent, string name, float x, float y, float w, float h, bool withBevel = false)
        {
            var outer = CreatePlaca(parent, name, 0, 0, w, h, ColorWoodDark);
            outer.rectTransform.anchorMin = outer.rectTransform.anchorMax = new Vector2(0, 1);
            outer.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            outer.rectTransform.anchoredPosition = new Vector2(x, -y);
            CreatePlaca(outer.rectTransform, "WoodFill", 0, 0, w - 10f, h - 10f, ColorWoodFrame);
            if (withBevel)
                CreatePlaca(outer.rectTransform, "WoodHighlight", 0, (h - 14f) * 0.25f, w - 18f, (h - 14f) * 0.35f, new Color(1f, 0.88f, 0.70f, 0.08f));
            return outer;
        }

        private static Image CreateWoodBoardCenter(Transform parent, string name, float x, float y, float w, float h)
        {
            var outer = CreatePlaca(parent, name, x, y, w, h, ColorWoodDark);
            CreatePlaca(outer.rectTransform, "WoodFill", 0, 0, w - 10f, h - 10f, ColorWoodFrame);
            CreatePlaca(outer.rectTransform, "WoodHighlight", 0, (h - 14f) * 0.30f, w - 18f, 10f, new Color(1f, 0.88f, 0.70f, 0.08f));
            return outer;
        }

        private static Image CreateNineSlice(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color tint)
        {
            var rt = K.Rect(parent, name, x, y, w, h);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = tint; img.raycastTarget = false; img.enabled = sprite != null;
            return img;
        }

        private static Image CreateNineSliceCenter(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color tint)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
            img.color = tint; img.raycastTarget = false; img.enabled = sprite != null;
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
            var ribbon = CreatePlaca(parent, name, x, y, w, h, color);
            CreatePlaca(ribbon.rectTransform, "Highlight", 0, h * 0.22f, w - 20f, h * 0.34f, new Color(1f, 1f, 1f, 0.16f));
            var txt = CreateStyledText(ribbon.rectTransform, "Title", 0, 0, w - 24f, h - 6f, title, 22, Color.white, TextAnchor.MiddleCenter, true, true, 14, 24);
            AddOutline(txt, ColorWoodDark, 2f);
        }

        private static void AddRivets(Transform parent, float w, float h)
        {
            float rx = w * 0.5f - 18f, ry = h * 0.5f - 16f;
            CreatePlaca(parent, "RivetTL", -rx, ry, 10, 10, ColorGold);
            CreatePlaca(parent, "RivetTR", rx, ry, 10, 10, ColorGold);
            CreatePlaca(parent, "RivetBL", -rx, -ry, 10, 10, ColorGold);
            CreatePlaca(parent, "RivetBR", rx, -ry, 10, 10, ColorGold);
        }

        private static Text CreateStyledText(Transform parent, string name, float x, float y, float w, float h, string value, int size, Color color, TextAnchor align, bool shadow, bool bestFit, int minSize = 14, int maxSize = 36)
        {
            int baseSize = Mathf.Max(14, size);
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            var t = go.GetComponent<Text>();
            t.font = UIFontHelper.GetCozyFont();
            t.text = value;
            t.fontSize = UIFontHelper.ScaleFontSize(baseSize, 14);
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = align;
            t.raycastTarget = false;
            if (bestFit)
            {
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = Mathf.Max(14, minSize);
                t.resizeTextMaxSize = Mathf.Max(t.resizeTextMinSize, UIFontHelper.ScaleFontSize(maxSize, 14));
            }
            UIFontHelper.RegisterScaledText(t, baseSize, 14);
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

        private void BuildMobileView()
        {
            EnsureSpritesLoaded();
            mobilePanelSprite = s_woodPanel;
            mobileCardSprite = s_parchmentPanel != null ? s_parchmentPanel : Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            mobileButtonSprite = s_btnSecondary;
            mobileSuccessSprite = s_btnSuccess;
            mobileRoot = MobileRect(view.transform, "PortraitCooking", 0, 0, 1, 1);
            mobileRoot.anchorMin = mobileRoot.anchorMax = mobileRoot.pivot = new Vector2(0.5f, 0.5f);
            MobileSkin(mobileRoot, mobilePanelSprite, true);
            mobileStationTitle = MobileText(mobileRoot, "Station", 22, true);
            mobileStationTitle.color = ColorGold;
            AddOutline(mobileStationTitle, ColorWoodDark, 2f);
            mobileClose = MobileButton(mobileRoot, "CloseCooking", "✕", Close, s_btnDanger);
            var closeTxt = mobileClose.GetComponentInChildren<Text>();
            if (closeTxt != null) { closeTxt.text = "✕"; closeTxt.fontSize = UIFontHelper.ScaleFontSize(24, 14); UIFontHelper.RegisterScaledText(closeTxt, 24, 14); closeTxt.fontStyle = FontStyle.Bold; closeTxt.color = Color.white; }
            if (mobileClose != null) mobileClose.transform.SetAsLastSibling();
            mobileActorStatus = MobileText(mobileRoot, "ActorStatus", 14);
            mobileActorStatus.color = ColorCream;
            mobileChef = MobileButton(mobileRoot, "ChooseChef", "Chef", () => SelectActor(false), mobileButtonSprite);
            mobileHelper = MobileButton(mobileRoot, "ChooseHelper", "Ayudante", () => SelectActor(true), mobileButtonSprite);
            mobileExperiment = MobileButton(mobileRoot, "OpenExperiment", "Experim.", OpenStationExperiment, PrimaryButtonSprite());
            var expTxt = mobileExperiment.GetComponentInChildren<Text>();
            if (expTxt != null) { expTxt.text = "Experim."; expTxt.fontSize = UIFontHelper.ScaleFontSize(14, 14); UIFontHelper.RegisterScaledText(expTxt, 14, 14); expTxt.color = Color.white; }
            mobileStart = MobileButton(mobileRoot, "StartCooking", "¡Comenzar!", BeginSelected, mobileSuccessSprite);
            mobileStartLabel = mobileStart.GetComponentInChildren<Text>();
            mobileViewport = MobileRect(mobileRoot, "BodyViewport", 0, 0, 1, 1);
            var hit = mobileViewport.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0.001f);
            mobileViewport.gameObject.AddComponent<RectMask2D>();
            mobileScroll = mobileViewport.gameObject.AddComponent<ScrollRect>(); mobileScroll.horizontal = false; mobileScroll.vertical = true;
            mobileScroll.movementType = ScrollRect.MovementType.Clamped; mobileScroll.scrollSensitivity = 36;
            mobileContent = MobileRect(mobileViewport, "BodyContent", 0, 0, 1, 1);
            mobileContent.anchorMin = new Vector2(0, 1); mobileContent.anchorMax = new Vector2(1, 1); mobileContent.pivot = new Vector2(0, 1);
            var layout = mobileContent.gameObject.AddComponent<VerticalLayoutGroup>(); layout.spacing = 10;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            layout.padding = new RectOffset(0, 0, 0, 12);
            mobileContent.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            mobileScroll.content = mobileContent; mobileScroll.viewport = mobileViewport;
            mobileRoot.gameObject.SetActive(false);
        }

        private void LayoutMobileView()
        {
            mobileRoot.sizeDelta = new Vector2(mobileWidth, mobileHeight);
            MobilePlace(mobileStationTitle.rectTransform, 16, 12, mobileWidth - 104, 56);
            MobilePlace(mobileClose.transform as RectTransform, mobileWidth - 72, 14, 54, 54);
            if (mobileClose != null) mobileClose.transform.SetAsLastSibling();
            MobilePlace(mobileViewport, 16, 82, mobileWidth - 32, Mathf.Max(48, mobileHeight - 260));
            mobileContent.sizeDelta = new Vector2(0, mobileContent.sizeDelta.y);
            MobilePlace(mobileActorStatus.rectTransform, 16, mobileHeight - 166, mobileWidth - 32, 34);
            float actorWidth = (mobileWidth - 40) / 2;
            MobilePlace(mobileChef.transform as RectTransform, 16, mobileHeight - 124, actorWidth, 48);
            MobilePlace(mobileHelper.transform as RectTransform, 24 + actorWidth, mobileHeight - 124, actorWidth, 48);
            MobilePlace(mobileExperiment.transform as RectTransform, 16, mobileHeight - 68, 96, 52);
            MobilePlace(mobileStart.transform as RectTransform, 120, mobileHeight - 68, mobileWidth - 136, 52);
        }

        private void RefreshMobileContent()
        {
            if (mobileContent == null || mobileWidth <= 0) return;
            EnsureSpritesLoaded();
            float position = mobileScroll.verticalNormalizedPosition;
            string id = selectedRecipe != null ? selectedRecipe.recipeID : "";
            bool changed = mobileRecipeID != id; mobileRecipeID = id;
            navigationDirty = true;
            if (thawDeadlines.Count > 0)
            {
                foreach (var text in mobileContent.GetComponentsInChildren<Text>(true)) thawLabels.Remove(text);
            }
            K.Clear(mobileContent);
            mobileStationTitle.text = stationTitleText.text;
            mobileActorStatus.text = selectionText.text;
            mobileStart.interactable = start.interactable;
            mobileStartLabel.text = start.interactable ? "¡Comenzar!" : selectedRecipe == null ? "Sin recetas" : startLabel.text;
            float width = mobileWidth - 32;
            if (expiredCount > 0 || discardedCount > 0)
            {
                var label = MobileTextCard("DiscardExpired", DiscardCaption, 17, 64, true);
                var discard = label.transform.parent.gameObject.AddComponent<Button>();
                discard.targetGraphic = discard.GetComponent<Image>();
                discard.interactable = expiredCount > 0;
                discard.onClick.AddListener(DiscardExpired);
            }
            if (selectedRecipe == null) { MobileTextCard("EmptyRecipes", "No hay recetas disponibles para esta estación.", 16, 64); return; }

            var recipe = selectedRecipe;
            var hero = MobileCard("SelectedRecipe", 132);
            MobileImage(hero, "Dish", 12, 14, 104, 104, dishImage.sprite);
            MobileImage(hero, "Appliance", 124, 22, 80, 88, stationImage.sprite);
            var name = MobileText(hero, "RecipeName", 20, true); name.text = recipe.recipeName;
            float nameWidth = Mathf.Max(80, width - 226);
            MobilePlace(name.rectTransform, 214, 12, nameWidth, 56);
            float nameHeight = Mathf.Max(50, Mathf.Ceil(name.preferredHeight) + 4);
            MobilePlace(name.rectTransform, 214, 12, nameWidth, nameHeight);
            var duration = MobileText(hero, "Duration", 16); duration.text = "Tiempo: " + clock.text; TrackThaw(recipe, duration);
            MobilePlace(duration.rectTransform, 214, 18 + nameHeight, nameWidth, 46);
            hero.GetComponent<LayoutElement>().preferredHeight = Mathf.Max(132, nameHeight + 76);
            MobileTextCard("RecipeGuide", guideText.text, 16, 64);
            if (!start.interactable) MobileTextCard("RecipeBlock", "No disponible: " + startLabel.text, 16, 56);

            MobileTextCard("IngredientsHeading", "Ingredientes", 18, 42, true);
            int count = 0;
            if (recipe.requiredIngredients != null) foreach (var requirement in recipe.requiredIngredients)
            {
                if (requirement == null || requirement.ingredient == null) continue;
                var req = requirement;
                int stock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID) : 0;
                bool enough = stock >= req.amount;
                var row = MobileCard("Ingredient_" + count, 84);
                MobileImage(row, "Icon", 10, 10, 64, 64, ResolveIngredientIcon(req.ingredient));
                var caption = MobileText(row, "IngredientName", 17, true); caption.text = req.ingredient.ingredientName;
                MobilePlace(caption.rectTransform, 84, 8, width - 210, 38);
                float rowHeight = Mathf.Max(84, Mathf.Ceil(caption.preferredHeight) + 42);
                row.GetComponent<LayoutElement>().preferredHeight = rowHeight;
                var sub = MobileText(row, "Stock", 14); sub.text = $"Tienes {stock} · Usas {req.amount}";
                MobilePlace(sub.rectTransform, 84, 46, width - 210, 26);
                var badge = MobileText(row, "StatusBadge", 14, true);
                badge.text = enough ? "Listo" : $"Faltan {req.amount - stock}";
                badge.color = enough ? ColorBadgeGreen : ColorBadgeRed;
                MobilePlace(badge.rectTransform, width - 118, 10, 106, rowHeight - 20); badge.alignment = TextAnchor.MiddleCenter;
                var button = row.gameObject.AddComponent<Button>(); button.targetGraphic = row.GetComponent<Image>();
                button.onClick.AddListener(() => ShowIngredient(req)); UIFontHelper.SetupButton(button); count++;
            }
            if (count == 0) MobileTextCard("NoIngredients", "Esta operación no registra ingredientes adicionales.", 16, 56);

            int stars = Stars(recipe);
            ApplianceOperation op = null; if (targetAppliance != null) operations.TryGetValue(recipe, out op);
            bool mastery = op == null || op.kind == ApplianceOperationKind.Craft;
            int batches = mastery && RecipeManager.Instance != null ? RecipeManager.Instance.GetCompletedBatches(recipe.recipeID) : 0;
            string progress = !mastery ? ProductionProfiles.Verb(op.action) : stars >= 3 ? "¡Receta dominada!" : $"Faltan {Mathf.Max(0, CookingRules.NextMasteryGoal(batches) - batches)} para la próxima estrella.";
            string serving = op != null ? $"{op.amount} · {op.Destination}" : recipe.outputIngredient != null ? $"{recipe.outputAmount} · Inventario de insumos" : "1 plato por tanda";
            string reward = op != null ? (op.craft != null ? $"{op.craft.experienceReward} XP" : "Transferencia sin energía") : recipe.outputIngredient != null ? $"{recipe.experienceReward} XP" : VillaDelChef.Economy.ChileanCurrency.Format(recipe.sellPrice);
            string effLine = mastery && stars > 0 ? $"\nMaestría: −{stars * 5}% tiempo" : "";
            MobileTextCard("MasteryAndOutput", (mastery ? $"Maestría: {stars}/3 estrellas\n" : "") + progress + "\n" + serving + "\nRecompensa: " + reward + effLine, 16, 104);
            MobileTextCard("RecipesHeading", "Recetas · desliza para elegir", 18, 42, true);
            BuildMobileRecipes(width);
            LayoutRebuilder.ForceRebuildLayoutImmediate(mobileContent);
            mobileScroll.StopMovement(); mobileScroll.verticalNormalizedPosition = changed ? 1 : position;
        }

        private void BuildMobileRecipes(float width)
        {
            var viewport = MobileCard("RecipeCarousel", 158);
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = true; scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var content = MobileRect(viewport, "Recipes", 0, 0, Mathf.Max(width, recipes.Count * 156f - 8), 158);
            scroll.viewport = viewport; scroll.content = content;
            float tileHeight = 158;
            for (int i = 0; i < recipes.Count; i++)
            {
                int index = i; var recipe = recipes[i];
                bool unlocked = Unlocked(recipe);
                string prefix = unlocked ? "Recipe_" : "RecipeBlocked_";
                var tile = MobileRect(content, prefix + recipe.recipeID, i * 156, 0, 148, 158);
                var img = MobileSkin(tile, i == selectedIndex ? PrimaryButtonSprite() : mobileCardSprite, true);
                if (!unlocked) img.color = new Color(0.45f, 0.42f, 0.40f, 0.92f);
                MobileImage(tile, "Dish", 30, 8, 88, 76, recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
                var name = MobileText(tile, "Name", 14, true); name.text = recipe.recipeName;
                MobilePlace(name.rectTransform, 8, 88, 132, 44); name.alignment = TextAnchor.MiddleCenter;
                float titleHeight = Mathf.Max(44, Mathf.Ceil(name.preferredHeight) + 4);
                MobilePlace(name.rectTransform, 8, 88, 132, titleHeight);
                var time = MobileText(tile, "TimeOrLevel", 14); time.text = unlocked ? K.Duration(TimeFor(recipe)) : $"Nivel {recipe.unlockLevel}";
                if (unlocked) TrackThaw(recipe, time);
                MobilePlace(time.rectTransform, 8, 92 + titleHeight, 132, 22); time.alignment = TextAnchor.MiddleCenter;
                tileHeight = Mathf.Max(tileHeight, 122 + titleHeight);
                var button = tile.gameObject.AddComponent<Button>(); button.targetGraphic = img;
                if (unlocked)
                {
                    button.onClick.AddListener(() => { selectedIndex = index; selectedRecipe = recipes[index]; TriggerDishBounce(); RenderSelectedRecipe(); });
                    UIFontHelper.SetupButton(button);
                }
                else
                {
                    button.navigation = new Navigation { mode = Navigation.Mode.None };
                    button.onClick.AddListener(() => { });
                    DrawPadlockIcon(tile, -52, 54);
                }
                AddFavorite(tile, recipe);
            }
            viewport.GetComponent<LayoutElement>().preferredHeight = tileHeight;
            content.sizeDelta = new Vector2(content.sizeDelta.x, tileHeight);
            foreach (Transform child in content) { var tile = child as RectTransform; tile.sizeDelta = new Vector2(tile.sizeDelta.x, tileHeight); }
            scroll.horizontalNormalizedPosition = recipes.Count > 1 ? (float)selectedIndex / (recipes.Count - 1) : 0;
        }
    }
}
