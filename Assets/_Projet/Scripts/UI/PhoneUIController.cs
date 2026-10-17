using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Interfaz del Teléfono de la Villa — Versión Fidelidad Canónica 2.0.
    /// Diseñada según la maqueta aprobada '01_Vista_Interfaces_Telefono.png':
    /// 1. Acceso Rápido (HUD con placa de madera y smartphone iluminado).
    /// 2. Inicio del Teléfono (Carcasa con notch, status bar, cuadrícula de apps y banner casona).
    /// 3. Tienda Online (Pestañas de categorías, tarjetas de productos con stock y selector de entrega).
    /// 4. Música (Reproductor Spotify con carátula 'Café y Amigos', controles circulares, YouTube y Radio Local).
    /// 5. Chat Social (Lista de contactos con avatares, hilos de burbujas incoming/outgoing y perfil de comensal).
    /// </summary>
    public sealed class PhoneUIController : MonoBehaviour
    {
        private enum View { Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil }
        private enum MusicTab { Spotify, YouTube, RadioLocal }
        private enum ShopCategory { Todos, Verduras, Carnes, Despensa, Semillas, Decoracion }

        private static PhoneUIController active;
        private PhoneShopService shop;
        private PhoneShopService Shop => EnsureShop();
        private RectTransform panel;
        private CanvasGroup panelGroup;
        private RectTransform phoneTab;
        private RectTransform screenContent;
        private Text heading;
        private Text phoneTabText;

        private View currentView = View.Inicio;
        private MusicTab currentMusicTab = MusicTab.Spotify;
        private ShopCategory currentCategory = ShopCategory.Todos;
        private PhoneDeliveryMode currentDeliveryMode = PhoneDeliveryMode.Directo;

        private enum ChatSubtab { Conversaciones, Amigos }
        private ChatSubtab currentChatSubtab = ChatSubtab.Conversaciones;
        private string activeChatContact = "Sofía";
        private float localVolume = 0.7f;
        private string activeChefTitle = "Chef Artesanal del Elqui";
        private bool isShuffleActive = false;
        private bool isRepeatActive = false;

        private IngredientSO selectedItem;
        private int quantity = 1;
        private bool opened;
        private float refreshTimer;

        // Fuentes y Recursos Visuales
        private Font uiFont;
        private Font titleFont;
        private Sprite phoneChassis;
        private Sprite hudTabSprite;
        private Sprite cardSprite;
        private Sprite pillActiveSprite;
        private Sprite pillInactiveSprite;
        private Sprite bubbleInSprite;
        private Sprite bubbleOutSprite;
        private Sprite homeBannerSprite;
        private Sprite albumCafeSprite;
        private Sprite spotifyLogo;
        private Sprite youtubeLogo;
        private Sprite radioLogo;

        // Sprites de Iconos de Apps
        private Sprite iconShop;
        private Sprite iconParcels;
        private Sprite iconMusic;
        private Sprite iconChat;
        private Sprite iconProfile;

        // Sprites de Avatares
        private Sprite avatarSofia;
        private Sprite avatarMarco;
        private Sprite avatarElena;
        private Sprite avatarLucas;
        private Sprite avatarChef;

        // Paleta Cromática Canónica (Mockup 'Villa del Chef')
        private static readonly Color PhoneBezelColor = new Color(0.09f, 0.11f, 0.14f, 1f);
        private static readonly Color ScreenCreamColor = new Color(0.965f, 0.949f, 0.922f, 1f);
        private static readonly Color ScreenDarkColor = new Color(0.078f, 0.086f, 0.102f, 1f);
        private static readonly Color EmeraldGreen = new Color(0.18f, 0.49f, 0.20f, 1f);
        private static readonly Color EmeraldGreenHover = new Color(0.22f, 0.58f, 0.24f, 1f);
        private static readonly Color SageLight = new Color(0.863f, 0.973f, 0.776f, 1f);
        private static readonly Color WarmAmber = new Color(0.85f, 0.65f, 0.25f, 1f);
        private static readonly Color GoldenTitle = new Color(0.94f, 0.78f, 0.35f, 1f);
        private static readonly Color DarkText = new Color(0.13f, 0.15f, 0.18f, 1f);
        private static readonly Color MutedText = new Color(0.48f, 0.52f, 0.56f, 1f);
        private static readonly Color SpotifyDark = new Color(0.078f, 0.086f, 0.102f, 1f);
        private static readonly Color SpotifyGreen = new Color(0.12f, 0.84f, 0.38f, 1f);

        private const float PanelWidth = 430f;
        private const float PanelHeight = 840f;
        private const float ClosedOffset = PanelWidth + 70f;
        private float openOffset = -24f;
        private float bottomOffset = 60f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if ((scene.name != "02_Restaurant" && scene.name != "Restaurant") || active != null) return;
            GameObject go = new GameObject("VillaPhone_Runtime");
            go.AddComponent<PhoneShopService>();
            go.AddComponent<CustomRadioManager>();
            go.AddComponent<SpotifyRemoteBridge>();
            go.AddComponent<PhoneUIController>();
        }

        private void Awake()
        {
            if (active != null && active != this) { Destroy(gameObject); return; }
            active = this;
            shop = GetComponent<PhoneShopService>();
            if (GetComponent<CustomRadioManager>() == null) gameObject.AddComponent<CustomRadioManager>();
            if (GetComponent<SpotifyRemoteBridge>() == null) gameObject.AddComponent<SpotifyRemoteBridge>();

            LoadResources();
            BuildUI();
            ApplySafeArea();
        }

        private void OnDestroy()
        {
            if (active == this) active = null;
        }

        private void LoadResources()
        {
            uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                     ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
            titleFont = uiFont;

            phoneChassis = Resources.Load<Sprite>("UI/Phone/phone_chassis_frame");
            hudTabSprite = Resources.Load<Sprite>("UI/Phone/phone_hud_tab");
            cardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            pillActiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_active_9slice");
            pillInactiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_inactive_9slice");
            bubbleInSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
            bubbleOutSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_out_9slice");
            homeBannerSprite = Resources.Load<Sprite>("UI/Phone/phone_home_banner");
            albumCafeSprite = Resources.Load<Sprite>("UI/Phone/phone_album_cafe");
            spotifyLogo = Resources.Load<Sprite>("UI/Phone/icon_spotify");
            youtubeLogo = Resources.Load<Sprite>("UI/Phone/icon_youtube");
            radioLogo = Resources.Load<Sprite>("UI/Phone/icon_retro_radio");

            iconShop = Resources.Load<Sprite>("UI/Phone/icon_app_shop");
            iconParcels = Resources.Load<Sprite>("UI/Phone/icon_app_parcels");
            iconMusic = Resources.Load<Sprite>("UI/Phone/icon_app_music");
            iconChat = Resources.Load<Sprite>("UI/Phone/icon_app_chat");
            iconProfile = Resources.Load<Sprite>("UI/Phone/icon_app_profile");

            avatarSofia = Resources.Load<Sprite>("UI/Phone/avatar_sofia");
            avatarMarco = Resources.Load<Sprite>("UI/Phone/avatar_marco");
            avatarElena = Resources.Load<Sprite>("UI/Phone/avatar_elena");
            avatarLucas = Resources.Load<Sprite>("UI/Phone/avatar_lucas");
            avatarChef = Resources.Load<Sprite>("UI/Phone/avatar_chef");
        }

        private void ApplySafeArea()
        {
            if (panel == null || phoneTab == null) return;
            Canvas c = panel.GetComponentInParent<Canvas>();
            float scale = c != null && c.scaleFactor > 0 ? c.scaleFactor : 1f;
            Rect safe = Screen.safeArea;
            float right = Mathf.Max(0, Screen.width - safe.xMax) / scale;
            float bottom = Mathf.Max(0, safe.yMin) / scale;
            openOffset = -24f - right;
            bottomOffset = 60f + bottom;
            panel.anchoredPosition = new Vector2(opened ? openOffset : ClosedOffset, bottomOffset);
            phoneTab.anchoredPosition = new Vector2(-24f - right, 22f + bottom);
        }

        private void OnRectTransformDimensionsChange()
        {
            if (panel != null && phoneTab != null) ApplySafeArea();
        }

        private void Update()
        {
            if (panel == null) return;

            // Animación suave de apertura y cierre (Slide In / Out)
            float targetX = opened ? openOffset : ClosedOffset;
            Vector2 cur = panel.anchoredPosition;
            if (Mathf.Abs(cur.x - targetX) > 0.5f)
            {
                panel.anchoredPosition = new Vector2(Mathf.Lerp(cur.x, targetX, Time.unscaledDeltaTime * 14f), bottomOffset);
            }

            if (panelGroup != null)
            {
                if (opened)
                {
                    panelGroup.blocksRaycasts = true;
                    panelGroup.interactable = true;
                }
                else if (Mathf.Abs(cur.x - ClosedOffset) < 5f)
                {
                    panelGroup.blocksRaycasts = false;
                    panelGroup.interactable = false;
                }
            }

            // Atajo de teclado 'P' (Phone) o Escape para volver / cerrar
            if (Input.GetKeyDown(KeyCode.P)) TogglePhone();
            if (opened && Input.GetKeyDown(KeyCode.Escape))
            {
                if (currentView != View.Inicio) ShowHome();
                else TogglePhone();
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 1f)
            {
                refreshTimer = 0f;
                RefreshBadge();
            }
        }

        // =========================================================================
        // CONSTRUCCIÓN DEL TELÉFONO Y HUD
        // =========================================================================
        private void BuildUI()
        {
            Canvas canvas = FindOrCreateRootCanvas();
            if (canvas == null) return;

            // 1. Acceso Rápido: Pestaña en esquina inferior derecha
            phoneTab = NewUIObject("PhoneTab", canvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(phoneTab, 180f, 62f, new Vector2(-24f, 22f));
            Button tabBtn = phoneTab.gameObject.AddComponent<Button>();
            Image tabImg = phoneTab.gameObject.AddComponent<Image>();
            ApplySprite(tabImg, hudTabSprite, new Color(0.25f, 0.17f, 0.11f, 1f));
            tabBtn.targetGraphic = tabImg;
            tabBtn.onClick.AddListener(TogglePhone);
            phoneTabText = AddText(phoneTab, "TELÉFONO", 20, TextAnchor.MiddleRight, new Color(1f, 0.94f, 0.82f, 1f), true);
            phoneTabText.rectTransform.offsetMax = new Vector2(-16, 0);

            // 2. Chasis del Teléfono (Smartphone Sleek Bezel)
            panel = NewUIObject("SlidingSmartphone", canvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(panel, PanelWidth, PanelHeight, new Vector2(ClosedOffset, bottomOffset));
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelGroup.blocksRaycasts = false;
            panelGroup.interactable = false;
            Image bezelImg = panel.gameObject.AddComponent<Image>();
            ApplySprite(bezelImg, phoneChassis, PhoneBezelColor);

            // 3. Pantalla Interior (Screen Area recortada dentro del marco)
            RectTransform screenArea = NewUIObject("ScreenArea", panel).GetComponent<RectTransform>();
            screenArea.anchorMin = Vector2.zero;
            screenArea.anchorMax = Vector2.one;
            screenArea.offsetMin = new Vector2(14f, 18f);
            screenArea.offsetMax = new Vector2(-14f, -32f);
            Image screenBg = screenArea.gameObject.AddComponent<Image>();
            screenBg.color = ScreenCreamColor;
            screenArea.gameObject.AddComponent<RectMask2D>();

            // 4. Cabecera y Barra de Estado Superior
            BuildTopBar(screenArea);

            // 5. Scroll Viewport de Contenido Dinámico
            RectTransform viewport = NewUIObject("Viewport", screenArea).GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(10f, 12f);
            viewport.offsetMax = new Vector2(-10f, -74f);
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 40f;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport = viewport;

            screenContent = NewUIObject("ScreenContent", viewport).GetComponent<RectTransform>();
            screenContent.anchorMin = new Vector2(0, 1);
            screenContent.anchorMax = new Vector2(1, 1);
            screenContent.pivot = new Vector2(0.5f, 1f);
            screenContent.offsetMin = Vector2.zero;
            screenContent.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = screenContent.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 10f;
            vlg.padding = new RectOffset(6, 6, 8, 16);
            ContentSizeFitter csf = screenContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = screenContent;

            RefreshBadge();
            ShowHome();
        }

        private Canvas FindOrCreateRootCanvas()
        {
#if UNITY_2023_1_OR_NEWER
            Canvas canvas = FindObjectsByType<Canvas>().FirstOrDefault(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"));
#else
            Canvas canvas = FindObjectsOfType<Canvas>().FirstOrDefault(c => c.isRootCanvas && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"));
#endif
            if (canvas == null)
            {
                GameObject canvasObj = new GameObject("PhoneCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasObj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 900;
                CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
            }
            return canvas;
        }

        private void BuildTopBar(RectTransform parent)
        {
            // Barra de Estado (Signal, 10:30, Batería)
            RectTransform statusBar = NewUIObject("StatusBar", parent).GetComponent<RectTransform>();
            statusBar.anchorMin = new Vector2(0, 1);
            statusBar.anchorMax = new Vector2(1, 1);
            statusBar.pivot = new Vector2(0.5f, 1);
            statusBar.sizeDelta = new Vector2(0, 24f);
            statusBar.anchoredPosition = new Vector2(0, -6f);

            Text signal = AddText(statusBar, "lll  WiFi", 12, TextAnchor.MiddleLeft, DarkText);
            signal.rectTransform.offsetMin = new Vector2(16, 0);
            Text clock = AddText(statusBar, "10:30", 13, TextAnchor.MiddleCenter, DarkText, true);
            Text battery = AddText(statusBar, "[|||] 100%", 12, TextAnchor.MiddleRight, new Color(0.15f, 0.55f, 0.2f, 1f));
            battery.rectTransform.offsetMax = new Vector2(-16, 0);

            // Barra de Navegación de App (Botón Atrás, Título, Botón Cerrar)
            RectTransform navBar = NewUIObject("NavBar", parent).GetComponent<RectTransform>();
            navBar.anchorMin = new Vector2(0, 1);
            navBar.anchorMax = new Vector2(1, 1);
            navBar.pivot = new Vector2(0.5f, 1);
            navBar.sizeDelta = new Vector2(0, 44f);
            navBar.anchoredPosition = new Vector2(0, -28f);

            MakeIconButton(navBar, "‹", new Vector2(0, 0.5f), new Vector2(24, 0), () =>
            {
                if (currentView != View.Inicio) ShowHome();
                else TogglePhone();
            });

            heading = AddText(navBar, "INICIO", 20, TextAnchor.MiddleCenter, DarkText, true);
            heading.rectTransform.offsetMin = new Vector2(56, 0);
            heading.rectTransform.offsetMax = new Vector2(-56, 0);

            MakeIconButton(navBar, "✕", new Vector2(1, 0.5f), new Vector2(-24, 0), TogglePhone);
        }

        private void MakeIconButton(RectTransform parent, string symbol, Vector2 anchor, Vector2 pos, UnityAction action)
        {
            RectTransform btnObj = NewUIObject("Btn_" + symbol, parent).GetComponent<RectTransform>();
            btnObj.anchorMin = btnObj.anchorMax = anchor;
            btnObj.pivot = new Vector2(0.5f, 0.5f);
            btnObj.sizeDelta = new Vector2(36, 36);
            btnObj.anchoredPosition = pos;
            Image img = btnObj.gameObject.AddComponent<Image>();
            ApplySprite(img, cardSprite, new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = btnObj.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(action);
            AddText(btnObj, symbol, 22, TextAnchor.MiddleCenter, DarkText, true);
        }

        public void TogglePhone()
        {
            opened = !opened;
            if (opened) RefreshBadge();
        }

        private void RefreshBadge()
        {
            if (phoneTabText == null) return;
            int ready = Shop != null ? Shop.ReadyParcelCount() : 0;
            phoneTabText.text = ready > 0 ? "TELÉFONO (" + ready + ")" : "TELÉFONO";
        }

        private void ClearContent()
        {
            if (screenContent == null) return;
            for (int i = screenContent.childCount - 1; i >= 0; i--)
            {
                Destroy(screenContent.GetChild(i).gameObject);
            }
        }

        private void BeginScreen(View view, string title)
        {
            currentView = view;
            if (heading != null) heading.text = title;
            ClearContent();
        }

        // =========================================================================
        // PANTALLA 2: INICIO DEL TELÉFONO (Mockup 'Inicio del teléfono')
        // =========================================================================
        public void ShowHome()
        {
            BeginScreen(View.Inicio, "TELÉFONO");

            // Logo 'Villa del Chef'
            RectTransform logoCard = AddCard("LogoCard", 68);
            Text logo = AddText(logoCard, "👨‍🍳 Villa del Chef", 24, TextAnchor.MiddleCenter, GoldenTitle, true);
            logo.rectTransform.offsetMin = new Vector2(8, 18);
            Text subtitle = AddText(logoCard, "Tu restaurante, más cerca de ti.", 13, TextAnchor.MiddleCenter, new Color(0.9f, 0.82f, 0.65f, 0.9f));
            subtitle.rectTransform.offsetMax = new Vector2(-8, -34);

            // Cuadrícula 3x2 de Iconos de Apps (Cards redondeadas con sombreado)
            RectTransform gridContainer = AddCard("AppGridContainer", 230);
            GridLayoutGroup glg = gridContainer.gameObject.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(104, 102);
            glg.spacing = new Vector2(12, 10);
            glg.startCorner = GridLayoutGroup.Corner.UpperLeft;
            glg.childAlignment = TextAnchor.MiddleCenter;

            CreateAppTile(gridContainer, "Tienda", iconShop, () => ShowShop());
            CreateAppTile(gridContainer, "Paquetes", iconParcels, () => ShowPaquetes());
            CreateAppTile(gridContainer, "Música", iconMusic, () => ShowMusic());
            CreateAppTile(gridContainer, "Chat", iconChat, () => ShowChat(), 3);
            CreateAppTile(gridContainer, "Mi perfil", iconProfile, () => ShowProfile());

            // Banner Ilustrado Casona ("Buena comida, mejores historias")
            RectTransform bannerRow = AddCard("HomeBanner", 185);
            Image bannerImg = bannerRow.gameObject.AddComponent<Image>();
            ApplySprite(bannerImg, homeBannerSprite, Color.white);
            bannerImg.preserveAspect = false;

            // Saldo actual en pie de página
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            AddInfoText("Monedas de la Villa: " + ChileanCurrency.Format(coins), 36);
        }

        private void CreateAppTile(Transform parent, string caption, Sprite icon, UnityAction click, int badgeCount = 0)
        {
            RectTransform tile = NewUIObject("Tile_" + caption, parent).GetComponent<RectTransform>();
            Image bg = tile.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, new Color(0.99f, 0.97f, 0.94f, 1f));
            Button btn = tile.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(click);

            // Icono central
            RectTransform irt = NewUIObject("Icon", tile).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.62f);
            irt.sizeDelta = new Vector2(58, 58);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, icon, Color.white);
            img.preserveAspect = true;

            // Texto pie de icono
            Text label = AddText(tile, caption, 14, TextAnchor.LowerCenter, DarkText, true);
            label.rectTransform.offsetMin = new Vector2(4, 6);

            // Badge numérico rojo si aplica
            if (badgeCount > 0)
            {
                RectTransform badge = NewUIObject("Badge", tile).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(-12f, -12f);
                badge.sizeDelta = new Vector2(22, 22);
                Image bImg = badge.gameObject.AddComponent<Image>();
                bImg.color = new Color(0.9f, 0.18f, 0.18f, 1f);
                AddText(badge, badgeCount.ToString(), 12, TextAnchor.MiddleCenter, Color.white, true);
            }
        }

        // =========================================================================
        // PANTALLA 3: TIENDA ONLINE (Mockup 'Tienda online')
        // =========================================================================
        public void ShowShop()
        {
            BeginScreen(View.Tienda, "TIENDA");

            // Barra de Saldo y Monedas (Pill Dorado)
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            RectTransform coinRow = AddCard("CoinHeader", 42);
            AddText(coinRow, "🛒 Catálogo de Ingredientes", 15, TextAnchor.MiddleLeft, DarkText, true);
            RectTransform coinPill = NewUIObject("CoinPill", coinRow).GetComponent<RectTransform>();
            coinPill.anchorMin = coinPill.anchorMax = new Vector2(1f, 0.5f);
            coinPill.sizeDelta = new Vector2(130, 32);
            coinPill.anchoredPosition = new Vector2(-12, 0);
            Image cpImg = coinPill.gameObject.AddComponent<Image>();
            ApplySprite(cpImg, pillInactiveSprite, new Color(0.96f, 0.90f, 0.78f, 1f));
            AddText(coinPill, "🪙 " + ChileanCurrency.Format(coins), 14, TextAnchor.MiddleCenter, DarkText, true);

            // Pestañas de Categorías (Pills Horizontales)
            RectTransform categoryRow = AddCard("CategoryRow", 40);
            HorizontalLayoutGroup hlg = categoryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;

            CreateCategoryPill(categoryRow, ShopCategory.Todos, "Todos");
            CreateCategoryPill(categoryRow, ShopCategory.Verduras, "Verduras");
            CreateCategoryPill(categoryRow, ShopCategory.Carnes, "Carnes");
            CreateCategoryPill(categoryRow, ShopCategory.Despensa, "Despensa");

            AddInfoText("❄️ CADENA DE FRÍO: Carnes y verduras frescas se envían congeladas. ¡Descongélalas en el Microondas en 1.4s antes de cocinar!", 36);

            EnsureShop();
            IReadOnlyList<IngredientSO> products = shop != null ? shop.GetCatalog() : Array.Empty<IngredientSO>();
            var filtered = FilterProducts(products, currentCategory);

            RectTransform prodGrid = AddCard("ProductGrid", Mathf.Ceil(filtered.Count / 2f) * 150f + 16f);
            GridLayoutGroup pglg = prodGrid.gameObject.AddComponent<GridLayoutGroup>();
            pglg.cellSize = new Vector2(182, 142);
            pglg.spacing = new Vector2(10, 10);
            pglg.childAlignment = TextAnchor.UpperCenter;

            foreach (IngredientSO item in filtered.Take(24))
            {
                CreateProductCard(prodGrid, item);
            }

            // Selector de Modo de Entrega (Entrega inmediata vs Enviar como paquete)
            AddInfoText("MODO DE ENTREGA:", 26);
            RectTransform deliveryRow = AddCard("DeliveryOptions", 76);
            HorizontalLayoutGroup dhlg = deliveryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 10;
            dhlg.childControlWidth = true;
            dhlg.childForceExpandWidth = true;

            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Directo, "🛵 Entrega inmediata", "Recibe al instante (+25%)");
            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "📦 Enviar como paquete", "Llega al buzón (+5 🪙)");

            // Controles interactivos de cantidad y compra si hay producto seleccionado
            if (selectedItem != null)
            {
                // Barra interactiva de selector de cantidad: [-] [1 un.] [5 un.] [10 un.] [+] [✕ Quitar]
                RectTransform qtyRow = AddCard("QtySelectorRow", 40);
                HorizontalLayoutGroup qhlg = qtyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                qhlg.spacing = 6;
                qhlg.childControlWidth = true;
                qhlg.childForceExpandWidth = true;

                CreateSmallPillButton(qtyRow, "−", () =>
                {
                    quantity = Mathf.Max(1, quantity - 1);
                    ShowShop();
                }, new Color(0.85f, 0.4f, 0.35f, 1f));

                CreateSmallPillButton(qtyRow, "1 un.", () => { quantity = 1; ShowShop(); }, quantity == 1 ? EmeraldGreen : MutedText);
                CreateSmallPillButton(qtyRow, "5 un.", () => { quantity = 5; ShowShop(); }, quantity == 5 ? EmeraldGreen : MutedText);
                CreateSmallPillButton(qtyRow, "10 un.", () => { quantity = 10; ShowShop(); }, quantity == 10 ? EmeraldGreen : MutedText);

                CreateSmallPillButton(qtyRow, "+", () =>
                {
                    quantity = Mathf.Min(50, quantity + 1);
                    ShowShop();
                }, EmeraldGreen);

                CreateSmallPillButton(qtyRow, "✕ Quitar", () =>
                {
                    selectedItem = null;
                    quantity = 1;
                    ShowShop();
                }, new Color(0.5f, 0.5f, 0.55f, 1f));

                int total = CalculateTotal(selectedItem.buyPrice, quantity, currentDeliveryMode);
                IngredientSO fVar = Shop != null ? Shop.GetFrozenDeliveryVariant(selectedItem) : null;
                bool isFrozen = fVar != null && fVar != selectedItem;
                string btnLabel = isFrozen
                    ? "🛒 Comprar " + quantity + "x " + selectedItem.ingredientName + " (❄️ Congelado · " + ChileanCurrency.Format(total) + ")"
                    : "🛒 Comprar " + quantity + "x " + selectedItem.ingredientName + " (" + ChileanCurrency.Format(total) + ")";

                CreateButton(btnLabel, EmeraldGreen, () =>
                {
                    ExecutePurchase(selectedItem, quantity, currentDeliveryMode);
                }, 52);
            }
            else
            {
                AddInfoText("Selecciona un producto arriba para agregarlo al pedido.", 36);
            }
        }

        private void CreateCategoryPill(Transform parent, ShopCategory cat, string caption)
        {
            RectTransform pill = NewUIObject("Pill_" + caption, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = currentCategory == cat;
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                currentCategory = cat;
                ShowShop();
            });
            AddText(pill, caption, 13, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private void CreateProductCard(Transform parent, IngredientSO item)
        {
            RectTransform card = NewUIObject("ProdCard_" + item.ingredientID, parent).GetComponent<RectTransform>();
            Image bg = card.gameObject.AddComponent<Image>();
            bool isSelected = selectedItem == item;
            ApplySprite(bg, cardSprite, isSelected ? new Color(0.92f, 0.98f, 0.92f, 1f) : Color.white);

            Button cardBtn = card.gameObject.AddComponent<Button>();
            cardBtn.targetGraphic = bg;
            cardBtn.onClick.AddListener(() =>
            {
                selectedItem = item;
                if (quantity <= 0) quantity = 1;
                ShowShop();
                SetStatus("Seleccionado: " + item.ingredientName);
            });

            // Sprite del ingrediente
            RectTransform irt = NewUIObject("Icon", card).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.72f);
            irt.sizeDelta = new Vector2(46, 46);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, item.icon, Color.white);
            img.preserveAspect = true;

            // Badge de cadena de frío si llega congelado
            IngredientSO fVar = Shop != null ? Shop.GetFrozenDeliveryVariant(item) : null;
            if (fVar != null && fVar != item)
            {
                RectTransform fBadge = NewUIObject("FrozenBadge", card).GetComponent<RectTransform>();
                fBadge.anchorMin = fBadge.anchorMax = new Vector2(0.85f, 0.88f);
                fBadge.sizeDelta = new Vector2(24, 24);
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                ApplySprite(fbImg, pillActiveSprite, new Color(0.18f, 0.65f, 0.95f, 0.95f));
                AddText(fBadge, "❄️", 12, TextAnchor.MiddleCenter, Color.white);
            }

            // Nombre y Stock
            Text title = AddText(card, item.ingredientName, 13, TextAnchor.MiddleCenter, DarkText, true);
            title.rectTransform.offsetMin = new Vector2(4, 38);
            title.rectTransform.offsetMax = new Vector2(-4, -48);

            Text price = AddText(card, "🪙 " + ChileanCurrency.Format(item.buyPrice), 12, TextAnchor.MiddleCenter, new Color(0.72f, 0.45f, 0.12f, 1f), true);
            price.rectTransform.offsetMin = new Vector2(4, 24);
            price.rectTransform.offsetMax = new Vector2(-4, -68);

            // Botón verde "+ Agregar"
            RectTransform addBtnObj = NewUIObject("AddBtn", card).GetComponent<RectTransform>();
            addBtnObj.anchorMin = new Vector2(0.12f, 0.08f);
            addBtnObj.anchorMax = new Vector2(0.88f, 0.28f);
            addBtnObj.offsetMin = addBtnObj.offsetMax = Vector2.zero;
            Image addImg = addBtnObj.gameObject.AddComponent<Image>();
            ApplySprite(addImg, pillActiveSprite, isSelected ? EmeraldGreenHover : EmeraldGreen);
            Button addBtn = addBtnObj.gameObject.AddComponent<Button>();
            addBtn.targetGraphic = addImg;
            addBtn.onClick.AddListener(() =>
            {
                selectedItem = item;
                if (quantity <= 0) quantity = 1;
                ShowShop();
                SetStatus("Seleccionado: " + item.ingredientName);
            });
            AddText(addBtnObj, isSelected ? "✓ Seleccionado" : "+ Agregar", 12, TextAnchor.MiddleCenter, Color.white, true);
        }

        private void CreateDeliveryOptionCard(Transform parent, PhoneDeliveryMode mode, string title, string sub)
        {
            RectTransform card = NewUIObject("DelivCard_" + mode, parent).GetComponent<RectTransform>();
            Image bg = card.gameObject.AddComponent<Image>();
            bool active = currentDeliveryMode == mode;
            ApplySprite(bg, cardSprite, active ? new Color(0.88f, 0.97f, 0.88f, 1f) : Color.white);
            Button b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            b.onClick.AddListener(() =>
            {
                currentDeliveryMode = mode;
                ShowShop();
            });

            Text t1 = AddText(card, title, 13, TextAnchor.MiddleLeft, active ? EmeraldGreen : DarkText, true);
            t1.rectTransform.offsetMin = new Vector2(8, 22);
            Text t2 = AddText(card, sub, 11, TextAnchor.MiddleLeft, MutedText);
            t2.rectTransform.offsetMin = new Vector2(8, 4);
        }

        private List<IngredientSO> FilterProducts(IReadOnlyList<IngredientSO> list, ShopCategory cat)
        {
            if (cat == ShopCategory.Todos) return list.ToList();
            string keyword = cat.ToString().ToLowerInvariant();
            return list.Where(p => (p.category.ToString().ToLowerInvariant().Contains(keyword)
                                 || p.ingredientName.ToLowerInvariant().Contains(keyword))).ToList();
        }

        private int CalculateTotal(int unitPrice, int qty, PhoneDeliveryMode mode)
        {
            if (PhoneShopPricing.TryGetTotal(unitPrice, qty, mode, out int total)) return total;
            return unitPrice * qty;
        }

        private void ExecutePurchase(IngredientSO item, int qty, PhoneDeliveryMode mode)
        {
            if (Shop == null) return;
            bool ok = Shop.TryOrder(item, qty, mode, out string result);
            SetStatus(result);
            RefreshBadge();
            if (ok)
            {
                if (mode == PhoneDeliveryMode.Paquete) ShowPaquetes();
                else ShowShop();
            }
        }

        // =========================================================================
        // PANTALLA 4: MÚSICA (Mockup 'Música')
        // =========================================================================
        public void ShowMusic()
        {
            BeginScreen(View.Musica, "MÚSICA");

            // Selector de Proveedores de Música (Pills)
            RectTransform tabRow = AddCard("MusicTabRow", 40);
            HorizontalLayoutGroup hlg = tabRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;

            CreateMusicTabPill(tabRow, MusicTab.Spotify, "Spotify", SpotifyGreen);
            CreateMusicTabPill(tabRow, MusicTab.YouTube, "YouTube Music", new Color(0.9f, 0.2f, 0.2f, 1f));
            CreateMusicTabPill(tabRow, MusicTab.RadioLocal, "Radio local", WarmAmber);

            if (currentMusicTab == MusicTab.Spotify)
            {
                // Tarjeta Principal de Reproductor Spotify (Mockup exacto)
                RectTransform playerCard = AddCard("SpotifyPlayerCard", 290);
                Image cardBg = playerCard.gameObject.AddComponent<Image>();
                ApplySprite(cardBg, cardSprite, SpotifyDark);

                // Header de la tarjeta: Logo + 'Spotify' + Badge 'Vinculada ✓'
                RectTransform logoObj = NewUIObject("SpLogo", playerCard).GetComponent<RectTransform>();
                logoObj.anchorMin = logoObj.anchorMax = new Vector2(0f, 1f);
                logoObj.anchoredPosition = new Vector2(28, -24);
                logoObj.sizeDelta = new Vector2(28, 28);
                Image lImg = logoObj.gameObject.AddComponent<Image>();
                ApplySprite(lImg, spotifyLogo, Color.white);

                Text spTitle = AddText(playerCard, "Spotify", 18, TextAnchor.MiddleLeft, Color.white, true);
                spTitle.rectTransform.offsetMin = new Vector2(50, -38);

                RectTransform badge = NewUIObject("VinculadaBadge", playerCard).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(-60, -24);
                badge.sizeDelta = new Vector2(100, 24);
                Image bImg = badge.gameObject.AddComponent<Image>();
                ApplySprite(bImg, pillActiveSprite, new Color(0.12f, 0.55f, 0.25f, 0.9f));
                AddText(badge, "Vinculada ✓", 12, TextAnchor.MiddleCenter, Color.white, true);

                // Portada de Álbum: 'Café y Amigos'
                RectTransform albumObj = NewUIObject("AlbumCover", playerCard).GetComponent<RectTransform>();
                albumObj.anchorMin = albumObj.anchorMax = new Vector2(0f, 0.65f);
                albumObj.anchoredPosition = new Vector2(58, 0);
                albumObj.sizeDelta = new Vector2(68, 68);
                Image aImg = albumObj.gameObject.AddComponent<Image>();
                ApplySprite(aImg, albumCafeSprite, Color.white);

                // Títulos de Canción y Artista
                Text trackTitle = AddText(playerCard, "Café y Amigos", 16, TextAnchor.MiddleLeft, Color.white, true);
                trackTitle.rectTransform.offsetMin = new Vector2(104, 38);
                Text trackSub = AddText(playerCard, "Lista de reproducción · Villa del Chef", 12, TextAnchor.MiddleLeft, new Color(0.8f, 0.8f, 0.8f, 0.8f));
                trackSub.rectTransform.offsetMin = new Vector2(104, 18);

                // Barra de Progreso y Tiempos (1:24 / 3:52)
                RectTransform progBar = NewUIObject("ProgressBar", playerCard).GetComponent<RectTransform>();
                progBar.anchorMin = new Vector2(0.08f, 0.38f);
                progBar.anchorMax = new Vector2(0.92f, 0.40f);
                Image pBg = progBar.gameObject.AddComponent<Image>();
                pBg.color = new Color(0.3f, 0.3f, 0.35f, 1f);
                RectTransform fill = NewUIObject("Fill", progBar).GetComponent<RectTransform>();
                fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0.38f, 1f);
                Image fImg = fill.gameObject.AddComponent<Image>();
                fImg.color = SpotifyGreen;

                Text tElapsed = AddText(playerCard, "1:24", 11, TextAnchor.MiddleLeft, MutedText);
                tElapsed.rectTransform.offsetMin = new Vector2(28, -62);
                Text tTotal = AddText(playerCard, "3:52", 11, TextAnchor.MiddleRight, MutedText);
                tTotal.rectTransform.offsetMax = new Vector2(-28, -62);

                // Controles de Reproducción Circulares (Shuffle, Prev, Big Play, Next, Repeat)
                RectTransform controlsRow = NewUIObject("ControlsRow", playerCard).GetComponent<RectTransform>();
                controlsRow.anchorMin = new Vector2(0.1f, 0.12f);
                controlsRow.anchorMax = new Vector2(0.9f, 0.30f);
                HorizontalLayoutGroup chlg = controlsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                chlg.childAlignment = TextAnchor.MiddleCenter;
                chlg.spacing = 20;

                SpotifyRemoteBridge bridge = SpotifyRemoteBridge.Instance;
                MakeCircleControl(controlsRow, "🔀", 32, () =>
                {
                    isShuffleActive = !isShuffleActive;
                    SetStatus(isShuffleActive ? "🔀 Modo aleatorio: Activado." : "🔀 Modo aleatorio: Desactivado.");
                    ShowMusic();
                }, isShuffleActive);
                MakeCircleControl(controlsRow, "⏮", 36, () =>
                {
                    bridge?.PreviousTrackRemote();
                    SetStatus("⏮ Pista anterior solicitada a Spotify.");
                });
                MakeCircleControl(controlsRow, bridge != null && bridge.IsPlaying ? "❚❚" : "▶", 48, () =>
                {
                    bridge?.TogglePlayPauseRemote();
                    ShowMusic();
                }, true);
                MakeCircleControl(controlsRow, "⏭", 36, () =>
                {
                    bridge?.NextTrackRemote();
                    SetStatus("⏭ Siguiente pista solicitada a Spotify.");
                });
                MakeCircleControl(controlsRow, "🔁", 32, () =>
                {
                    isRepeatActive = !isRepeatActive;
                    SetStatus(isRepeatActive ? "🔁 Modo repetición: Activado." : "🔁 Modo repetición: Desactivado.");
                    ShowMusic();
                }, isRepeatActive);

                // Barra de Volumen Interactiva con Botones de Ajuste
                RectTransform volRow = AddCard("VolumeRow", 40);
                HorizontalLayoutGroup vhlg = volRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                vhlg.childAlignment = TextAnchor.MiddleCenter;
                vhlg.spacing = 8;

                CreateSmallPillButton(volRow, "🔉 -", () =>
                {
                    localVolume = Mathf.Max(0f, localVolume - 0.1f);
                    AudioListener.volume = localVolume;
                    ShowMusic();
                }, new Color(0.35f, 0.38f, 0.44f, 1f));

                int volPct = Mathf.RoundToInt(localVolume * 100f);
                RectTransform volSlider = NewUIObject("VolBar", volRow).GetComponent<RectTransform>();
                volSlider.sizeDelta = new Vector2(170, 8);
                Image vsImg = volSlider.gameObject.AddComponent<Image>();
                vsImg.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                RectTransform vsFill = NewUIObject("Fill", volSlider).GetComponent<RectTransform>();
                vsFill.anchorMin = Vector2.zero; vsFill.anchorMax = new Vector2(Mathf.Clamp01(localVolume), 1f);
                Image vsfImg = vsFill.gameObject.AddComponent<Image>();
                vsfImg.color = EmeraldGreen;

                AddText(volRow, volPct + "%", 12, TextAnchor.MiddleCenter, DarkText, true);

                CreateSmallPillButton(volRow, "🔊 +", () =>
                {
                    localVolume = Mathf.Min(1f, localVolume + 0.1f);
                    AudioListener.volume = localVolume;
                    ShowMusic();
                }, EmeraldGreen);

                CreateButton("Abrir App Oficial de Spotify", SpotifyGreen, () => bridge?.LaunchSpotifyApp(), 44);
            }
            else if (currentMusicTab == MusicTab.YouTube)
            {
                // Tarjeta YouTube Music (Mockup exacto)
                RectTransform ytCard = AddCard("YouTubeCard", 160);
                Image ytBg = ytCard.gameObject.AddComponent<Image>();
                ApplySprite(ytBg, cardSprite, new Color(0.12f, 0.12f, 0.14f, 1f));

                RectTransform ytLogo = NewUIObject("YtLogo", ytCard).GetComponent<RectTransform>();
                ytLogo.anchorMin = ytLogo.anchorMax = new Vector2(0f, 1f);
                ytLogo.anchoredPosition = new Vector2(28, -24);
                ytLogo.sizeDelta = new Vector2(28, 28);
                Image ylImg = ytLogo.gameObject.AddComponent<Image>();
                ApplySprite(ylImg, youtubeLogo, Color.white);

                Text ytTitle = AddText(ytCard, "YouTube Music", 17, TextAnchor.MiddleLeft, Color.white, true);
                ytTitle.rectTransform.offsetMin = new Vector2(50, -38);

                RectTransform badge = NewUIObject("NoVinculadaBadge", ytCard).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(-60, -24);
                badge.sizeDelta = new Vector2(100, 24);
                Image bImg = badge.gameObject.AddComponent<Image>();
                ApplySprite(bImg, pillInactiveSprite, new Color(0.3f, 0.3f, 0.35f, 1f));
                AddText(badge, "No vinculada", 12, TextAnchor.MiddleCenter, Color.white);

                Text info = AddText(ytCard, "Vincula tu cuenta para usar playlists externas sin interrupciones.", 13, TextAnchor.MiddleLeft, new Color(0.85f, 0.85f, 0.85f, 1f));
                info.rectTransform.offsetMin = new Vector2(20, 28);

                CreateButton("🔗 Abrir YouTube Music Oficial", new Color(0.85f, 0.15f, 0.15f, 1f), () =>
                {
                    Application.OpenURL("https://music.youtube.com/");
                }, 44);
            }
            else if (currentMusicTab == MusicTab.RadioLocal)
            {
                // Tarjeta Radio Local (Estilo GTA Self Radio / Archivos Locales)
                CustomRadioManager radio = CustomRadioManager.Instance;
                RectTransform rCard = AddCard("RadioCard", 190);
                Image rBg = rCard.gameObject.AddComponent<Image>();
                ApplySprite(rBg, cardSprite, Color.white);

                RectTransform rLogo = NewUIObject("RadioLogo", rCard).GetComponent<RectTransform>();
                rLogo.anchorMin = rLogo.anchorMax = new Vector2(0f, 1f);
                rLogo.anchoredPosition = new Vector2(28, -24);
                rLogo.sizeDelta = new Vector2(32, 32);
                Image rlImg = rLogo.gameObject.AddComponent<Image>();
                ApplySprite(rlImg, radioLogo, Color.white);

                Text rTitle = AddText(rCard, "Radio local (GTA Self Radio)", 16, TextAnchor.MiddleLeft, DarkText, true);
                rTitle.rectTransform.offsetMin = new Vector2(54, -38);

                string status = radio != null && radio.IsPlaying
                    ? "▶ Sonando: " + radio.CurrentTrackTitle
                    : (radio != null && radio.TrackCount > 0 ? "Pistas listas: " + radio.TrackCount : "Carpeta vacía (0 canciones)");
                Text rStatus = AddText(rCard, status, 13, TextAnchor.MiddleLeft, EmeraldGreen, true);
                rStatus.rectTransform.offsetMin = new Vector2(20, 48);

                // Controles de Reproducción de Radio Local
                RectTransform rCtrlRow = AddCard("RadioControlsRow", 42);
                HorizontalLayoutGroup rhlg = rCtrlRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                rhlg.spacing = 8;
                rhlg.childControlWidth = true;
                rhlg.childForceExpandWidth = true;

                CreateSmallPillButton(rCtrlRow, "⏮ Anterior", () =>
                {
                    radio?.PreviousTrack();
                    ShowMusic();
                }, new Color(0.25f, 0.35f, 0.45f, 1f));

                CreateSmallPillButton(rCtrlRow, radio != null && radio.IsPlaying ? "❚❚ Pausar" : "▶ Play", () =>
                {
                    radio?.TogglePlayPause();
                    ShowMusic();
                }, EmeraldGreen);

                CreateSmallPillButton(rCtrlRow, "⏭ Siguiente", () =>
                {
                    radio?.NextTrack();
                    ShowMusic();
                }, new Color(0.25f, 0.35f, 0.45f, 1f));

                CreateButton("📂 Abrir Carpeta de Música (Pegar MP3/WAV)", WarmAmber, () =>
                {
                    radio?.OpenMusicFolder();
                    SetStatus("Carpeta abierta en el explorador de Windows.");
                }, 40);

                CreateButton("🔄 Reescanear Archivos", new Color(0.4f, 0.5f, 0.6f, 1f), () =>
                {
                    radio?.ScanTracks();
                    ShowMusic();
                    SetStatus("Pistas detectadas: " + (radio != null ? radio.TrackCount : 0));
                }, 38);

                // Lista interactiva de pistas detectadas
                if (radio != null && radio.TrackCount > 0)
                {
                    AddInfoText("Pistas encontradas en RadioLocal (" + radio.TrackCount + "):", 24);
                    var tracks = radio.GetTracks();
                    for (int t = 0; t < Math.Min(8, tracks.Count); t++)
                    {
                        int tIdx = t;
                        string tName = tracks[t].title;
                        bool isThisPlaying = radio.IsPlaying && radio.CurrentIndex == t;
                        CreateButton(isThisPlaying ? "▶ " + tName + " (Sonando)" : "🎵 " + tName, isThisPlaying ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f), () =>
                        {
                            radio.PlayTrack(tIdx);
                            ShowMusic();
                        }, 34);
                    }
                }
            }
        }

        private void CreateMusicTabPill(Transform parent, MusicTab tab, string title, Color accent)
        {
            RectTransform pill = NewUIObject("Tab_" + title, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = currentMusicTab == tab;
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? accent : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                currentMusicTab = tab;
                ShowMusic();
            });
            AddText(pill, title, 13, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private void MakeCircleControl(Transform parent, string sym, float size, UnityAction click, bool isBig = false)
        {
            RectTransform circle = NewUIObject("Ctrl_" + sym, parent).GetComponent<RectTransform>();
            circle.sizeDelta = new Vector2(size, size);
            Image img = circle.gameObject.AddComponent<Image>();
            img.color = isBig ? SpotifyGreen : new Color(0.2f, 0.22f, 0.26f, 1f);
            Button b = circle.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddText(circle, sym, isBig ? 24 : 16, TextAnchor.MiddleCenter, Color.white, true);
        }

        // =========================================================================
        // PANTALLA 5: CHAT SOCIAL (Mockup 'Chat social')
        // =========================================================================
        public void ShowChat()
        {
            BeginScreen(View.Chat, "CHAT SOCIAL");

            // Pestañas Superiores de Navegación Social
            RectTransform subtabs = AddCard("SocialSubtabs", 38);
            HorizontalLayoutGroup hlg = subtabs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;

            CreateSocialTabPill(subtabs, "Conversaciones", currentChatSubtab == ChatSubtab.Conversaciones, () =>
            {
                currentChatSubtab = ChatSubtab.Conversaciones;
                ShowChat();
            });
            CreateSocialTabPill(subtabs, "Amigos", currentChatSubtab == ChatSubtab.Amigos, () =>
            {
                currentChatSubtab = ChatSubtab.Amigos;
                ShowChat();
            });
            CreateSocialTabPill(subtabs, "Perfil", false, () => ShowProfile());

            if (currentChatSubtab == ChatSubtab.Conversaciones)
            {
                // Cabecera del Chat Activo con el Contacto Seleccionado
                RectTransform chatHeader = AddCard("ActiveChatHeader", 54);
                RectTransform avObj = NewUIObject("AvContact", chatHeader).GetComponent<RectTransform>();
                avObj.anchorMin = avObj.anchorMax = new Vector2(0f, 0.5f);
                avObj.anchoredPosition = new Vector2(28, 0);
                avObj.sizeDelta = new Vector2(40, 40);
                Image asImg = avObj.gameObject.AddComponent<Image>();
                Sprite contactAvatar = avatarSofia;
                if (activeChatContact == "Diego Serena") contactAvatar = avatarMarco;
                else if (activeChatContact == "Don Mateo") contactAvatar = avatarLucas;
                else if (activeChatContact == "Elena") contactAvatar = avatarElena;
                ApplySprite(asImg, contactAvatar, Color.white);

                Text name = AddText(chatHeader, activeChatContact, 16, TextAnchor.MiddleLeft, DarkText, true);
                name.rectTransform.offsetMin = new Vector2(56, 12);
                Text online = AddText(chatHeader, "● En línea", 12, TextAnchor.MiddleLeft, EmeraldGreen);
                online.rectTransform.offsetMin = new Vector2(56, -14);

                // Mensajes de Bienvenida del Contacto
                if (activeChatContact == "Sofía")
                {
                    CreateChatBubble("¡Hola chef! Vi cómo quedó la cocina y está bellísima. ✨", true);
                    CreateChatBubble("Acuérdate de descongelar las carnes si las compraste por paquete.", true);
                }
                else if (activeChatContact == "Diego Serena")
                {
                    CreateChatBubble("Saludos desde Vicuña. He probado platos por todo el Valle y los tuyos prometen.", true);
                    CreateChatBubble("Avísame cuando tengas la terraza lista para una crítica de 5 estrellas. ⭐", true);
                }
                else if (activeChatContact == "Don Mateo")
                {
                    CreateChatBubble("¡Buenas tardes vecino! Hoy coseché choclos y tomates tiernos en Paihuano.", true);
                    CreateChatBubble("Cualquier verdura fresca que te falte, cuenta con mi huerta.", true);
                }
                else
                {
                    CreateChatBubble("Hola querido chef. La Plaza Gabriela Mistral se llena de vida con el aroma de tus recetas.", true);
                }

                // Mensajes locales enviados por el jugador
                var localMsgs = Shop != null ? Shop.GetLocalMessages() : (IReadOnlyList<PhoneChatMessage>)Array.Empty<PhoneChatMessage>();
                foreach (PhoneChatMessage msg in localMsgs.Skip(Math.Max(0, localMsgs.Count - 8)))
                {
                    if (msg != null && !string.IsNullOrWhiteSpace(msg.body))
                    {
                        CreateChatBubble(msg.body, false);
                    }
                }

                // Fila de Reacciones Rápidas Interactivas
                RectTransform quickRow = AddCard("QuickReactionsRow", 36);
                HorizontalLayoutGroup qhlg = quickRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                qhlg.spacing = 6;
                qhlg.childControlWidth = true;
                qhlg.childForceExpandWidth = true;

                CreateSmallPillButton(quickRow, "👋 ¡Hola!", () =>
                {
                    Shop?.SaveLocalMessage("¡Hola " + activeChatContact + "! Qué bueno saber de ti.", out _);
                    ShowChat();
                }, SageLight);

                CreateSmallPillButton(quickRow, "🍲 ¡Nuevo Menú!", () =>
                {
                    Shop?.SaveLocalMessage("¡Acabo de preparar un nuevo plato especial en la cocina!", out _);
                    ShowChat();
                }, SageLight);

                CreateSmallPillButton(quickRow, "❤️ ¡Gracias!", () =>
                {
                    Shop?.SaveLocalMessage("¡Muchas gracias por visitar Villa del Chef! Siempre bienvenido/a.", out _);
                    ShowChat();
                }, SageLight);

                // Barra de Escritura de Mensajes (Composer)
                RectTransform composer = AddCard("MessageComposer", 50);
                InputField input = AddInputField(composer, "Escribe un mensaje...");

                input.onEndEdit.AddListener((val) =>
                {
                    if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && !string.IsNullOrWhiteSpace(val) && Shop != null)
                    {
                        Shop.SaveLocalMessage(val, out _);
                        ShowChat();
                    }
                });

                RectTransform sendBtn = NewUIObject("SendBtn", composer).GetComponent<RectTransform>();
                sendBtn.anchorMin = sendBtn.anchorMax = new Vector2(1f, 0.5f);
                sendBtn.sizeDelta = new Vector2(42, 38);
                sendBtn.anchoredPosition = new Vector2(-24, 0);
                Image sImg = sendBtn.gameObject.AddComponent<Image>();
                ApplySprite(sImg, pillActiveSprite, EmeraldGreen);
                Button sb = sendBtn.gameObject.AddComponent<Button>();
                sb.targetGraphic = sImg;
                sb.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrWhiteSpace(input.text) && Shop != null)
                    {
                        Shop.SaveLocalMessage(input.text, out _);
                        ShowChat();
                    }
                });
                AddText(sendBtn, "➤", 18, TextAnchor.MiddleCenter, Color.white, true);

                // Tarjeta de Pie de Página del Contacto
                RectTransform profileFooter = AddCard("ContactProfileFooter", 78);
                string bio = activeChatContact == "Sofía" ? "Amante de la repostería elquina. Siempre buscando nuevas recetas de dulces típicos."
                           : activeChatContact == "Diego Serena" ? "Crítico gastronómico y vecino apasionado de la buena mesa chilena."
                           : activeChatContact == "Don Mateo" ? "Productor agrícola tradicional de hortalizas y choclos del Valle de Elqui."
                           : "Promotora de las tradiciones, poesía y patrimonio histórico de Vicuña.";
                Text pTitle = AddText(profileFooter, activeChatContact + " · Vecino de la Villa · ❤️ Amistad Nivel 3", 13, TextAnchor.MiddleLeft, DarkText, true);
                pTitle.rectTransform.offsetMin = new Vector2(10, 20);
                Text pBio = AddText(profileFooter, bio, 11, TextAnchor.MiddleLeft, MutedText);
                pBio.rectTransform.offsetMin = new Vector2(10, 4);
            }
            else
            {
                // Subpestaña 'Amigos': Directorio Comunitario de Vecinos de Vicuña
                AddInfoText("Vecinos y amigos que visitan tu casona en la Plaza de Armas:", 26);

                CreateFriendCard("Sofía", "Repostera Elquina", "Amante de los alfajores y dulces típicos.", avatarSofia, 5, () =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.Coins >= 5)
                    {
                        EconomyManager.Instance.SpendCoins(5);
                        SetStatus("¡Le enviaste un dulce artesanal a Sofía! Te dio las gracias con un abrazo ❤️");
                    }
                    else SetStatus("No tienes suficientes monedas para el regalo.");
                });

                CreateFriendCard("Diego Serena", "Crítico Gastronómico", "Exige alta calidad y buena atención.", avatarMarco, 10, () =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.Coins >= 10)
                    {
                        EconomyManager.Instance.SpendCoins(10);
                        SetStatus("¡Invitaste una degustación a Diego! Publicó una reseña positiva en la villa ⭐");
                    }
                    else SetStatus("No tienes suficientes monedas.");
                });

                CreateFriendCard("Don Mateo", "Agricultor de Paihuano", "Proveedor de verduras frescas de huerta.", avatarLucas, 15, () =>
                {
                    if (EconomyManager.Instance != null && EconomyManager.Instance.Coins >= 15)
                    {
                        EconomyManager.Instance.SpendCoins(15);
                        InventoryManager.Instance?.AddItem("ing_choclo", 2);
                        InventoryManager.Instance?.AddItem("ing_tomate", 2);
                        SetStatus("¡Don Mateo te trajo una canasta con choclos y tomates frescos! 🌾");
                    }
                    else SetStatus("No tienes suficientes monedas.");
                });

                CreateFriendCard("Elena", "Casa de la Cultura", "Custodia la historia de la Torre Bauer.", avatarElena, 0, () =>
                {
                    SetStatus("Elena te contó: 'La Torre Bauer fue traída de Alemania en 1905 por el alcalde Adolfo Bauer'. 📜");
                });
            }
        }

        private void CreateFriendCard(string friendName, string title, string description, Sprite avatar, int cost, UnityAction onAction)
        {
            RectTransform card = AddCard("Friend_" + friendName, 76);
            Image bg = card.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, Color.white);

            RectTransform avObj = NewUIObject("Avatar", card).GetComponent<RectTransform>();
            avObj.anchorMin = avObj.anchorMax = new Vector2(0f, 0.5f);
            avObj.anchoredPosition = new Vector2(28, 0);
            avObj.sizeDelta = new Vector2(42, 42);
            Image aImg = avObj.gameObject.AddComponent<Image>();
            ApplySprite(aImg, avatar, Color.white);

            Text tName = AddText(card, friendName + "  ·  " + title, 13, TextAnchor.MiddleLeft, DarkText, true);
            tName.rectTransform.offsetMin = new Vector2(58, 16);
            Text tDesc = AddText(card, description, 11, TextAnchor.MiddleLeft, MutedText);
            tDesc.rectTransform.offsetMin = new Vector2(58, -4);

            // Botón Chatear
            RectTransform chatBtn = NewUIObject("ChatBtn", card).GetComponent<RectTransform>();
            chatBtn.anchorMin = chatBtn.anchorMax = new Vector2(1f, 0.5f);
            chatBtn.sizeDelta = new Vector2(74, 28);
            chatBtn.anchoredPosition = new Vector2(-115, 0);
            Image cbImg = chatBtn.gameObject.AddComponent<Image>();
            ApplySprite(cbImg, pillActiveSprite, EmeraldGreen);
            Button cb = chatBtn.gameObject.AddComponent<Button>();
            cb.targetGraphic = cbImg;
            cb.onClick.AddListener(() =>
            {
                activeChatContact = friendName;
                currentChatSubtab = ChatSubtab.Conversaciones;
                ShowChat();
            });
            AddText(chatBtn, "💬 Chat", 11, TextAnchor.MiddleCenter, Color.white, true);

            // Botón Acción / Regalo
            RectTransform actBtn = NewUIObject("ActBtn", card).GetComponent<RectTransform>();
            actBtn.anchorMin = actBtn.anchorMax = new Vector2(1f, 0.5f);
            actBtn.sizeDelta = new Vector2(95, 28);
            actBtn.anchoredPosition = new Vector2(-15, 0);
            Image abImg = actBtn.gameObject.AddComponent<Image>();
            ApplySprite(abImg, pillActiveSprite, cost > 0 ? WarmAmber : new Color(0.35f, 0.45f, 0.6f, 1f));
            Button ab = actBtn.gameObject.AddComponent<Button>();
            ab.targetGraphic = abImg;
            ab.onClick.AddListener(onAction);
            string actLabel = cost > 0 ? "🎁 (" + cost + "🪙)" : "📜 Saber más";
            AddText(actBtn, actLabel, 11, TextAnchor.MiddleCenter, Color.white, true);
        }

        private void CreateSocialTabPill(Transform parent, string title, bool active, UnityAction onClick)
        {
            RectTransform pill = NewUIObject("Pill_" + title, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            if (onClick != null) b.onClick.AddListener(onClick);
            AddText(pill, title, 13, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private void CreateChatBubble(string text, bool isIncoming)
        {
            RectTransform bubbleCard = AddCard("Bubble", 44);
            bubbleCard.sizeDelta = new Vector2(340, 44);
            Image bImg = bubbleCard.gameObject.AddComponent<Image>();
            ApplySprite(bImg, isIncoming ? bubbleInSprite : bubbleOutSprite, isIncoming ? Color.white : SageLight);

            Text msg = AddText(bubbleCard, text, 13, isIncoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, DarkText);
            msg.rectTransform.offsetMin = new Vector2(12, 4);
            msg.rectTransform.offsetMax = new Vector2(-12, -4);
        }

        // =========================================================================
        // PANTALLAS SECUNDARIAS: PAQUETES Y PERFIL
        // =========================================================================
        public void ShowPaquetes()
        {
            BeginScreen(View.Paquetes, "MIS PEDIDOS");

            AddInfoText("Tus pedidos en camino o listos para retirar en el restaurante:", 32);

            var orders = Shop != null ? Shop.GetOrders() : (IReadOnlyList<PhoneShopOrder>)Array.Empty<PhoneShopOrder>();
            if (orders.Count == 0)
            {
                AddInfoText("Aún no tienes pedidos registrados. Compra en la Tienda.", 42);
            }

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (PhoneShopOrder order in orders.Take(25))
            {
                if (order == null) continue;
                string state;
                Color tagColor;
                if (order.status == PhoneOrderStatus.Entregado) { state = "ENTREGADO"; tagColor = MutedText; }
                else if (order.status == PhoneOrderStatus.ListoParaRetirar) { state = "¡PAQUETE LISTO!"; tagColor = EmeraldGreen; }
                else { state = "EN CAMINO (" + Math.Max(0L, order.availableAtUtc - now) + " s)"; tagColor = WarmAmber; }

                RectTransform card = AddCard("Order_" + order.orderID, 64);
                bool isFrozen = order.itemID != null && order.itemID.Contains("congelad");
                string itemLabel = isFrozen ? order.quantity + "x " + order.itemName + " ❄️" : order.quantity + "x " + order.itemName;
                Text title = AddText(card, itemLabel, 14, TextAnchor.MiddleLeft, DarkText, true);
                title.rectTransform.offsetMin = new Vector2(12, 14);
                Text cost = AddText(card, ChileanCurrency.Format(order.totalPaid), 13, TextAnchor.MiddleRight, DarkText, true);
                cost.rectTransform.offsetMax = new Vector2(-12, 14);
                string statusText = isFrozen ? state + " · ❄️ Microondas listo" : state;
                Text status = AddText(card, statusText, 12, TextAnchor.MiddleLeft, isFrozen ? new Color(0.12f, 0.55f, 0.85f, 1f) : tagColor, true);
                status.rectTransform.offsetMin = new Vector2(12, -14);

                if (order.status == PhoneOrderStatus.ListoParaRetirar)
                {
                    string id = order.orderID;
                    CreateButton("Abrir Paquete", EmeraldGreen, () =>
                    {
                        if (Shop != null)
                        {
                            Shop.TryClaim(id, out string res);
                            SetStatus(res);
                        }
                        RefreshBadge();
                        ShowPaquetes();
                    }, 36);
                }
                else if (order.status == PhoneOrderStatus.EnCamino)
                {
                    string id = order.orderID;
                    CreateButton("⚡ Acelerar Envío Express (-15s)", WarmAmber, () =>
                    {
                        if (Shop != null)
                        {
                            Shop.AccelerateOrder(id, 15L);
                            SetStatus("¡Envío acelerado! Llegará más pronto.");
                        }
                        RefreshBadge();
                        ShowPaquetes();
                    }, 32);
                }
            }

            if (orders.Any(o => o != null && o.status == PhoneOrderStatus.Entregado))
            {
                CreateButton("🗑️ Limpiar Historial de Entregados", new Color(0.45f, 0.48f, 0.55f, 1f), () =>
                {
                    int cleaned = Shop != null ? Shop.ClearDeliveredOrders() : 0;
                    SetStatus("Historial limpio (" + cleaned + " pedidos archivados).");
                    ShowPaquetes();
                }, 38);
            }

            CreateButton("Ir a la Tienda Online", EmeraldGreen, () => ShowShop(), 48);
        }

        public void ShowProfile()
        {
            BeginScreen(View.Perfil, "MI PERFIL");

            RectTransform card = AddCard("ProfileSummary", 110);
            RectTransform av = NewUIObject("Avatar", card).GetComponent<RectTransform>();
            av.anchorMin = av.anchorMax = new Vector2(0f, 0.5f);
            av.anchoredPosition = new Vector2(36, 0);
            av.sizeDelta = new Vector2(56, 56);
            Image aImg = av.gameObject.AddComponent<Image>();
            ApplySprite(aImg, avatarChef, Color.white);

            Text name = AddText(card, Shop != null ? Shop.ProfileName : "Chef", 18, TextAnchor.MiddleLeft, DarkText, true);
            name.rectTransform.offsetMin = new Vector2(72, 24);
            Text rep = AddText(card, activeChefTitle, 13, TextAnchor.MiddleLeft, MutedText);
            rep.rectTransform.offsetMin = new Vector2(72, 4);

            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            Text coinVal = AddText(card, "Saldo: 🪙 " + ChileanCurrency.Format(coins), 13, TextAnchor.MiddleLeft, EmeraldGreen, true);
            coinVal.rectTransform.offsetMin = new Vector2(72, -18);

            CreateButton("⭐ Cambiar Título del Chef: " + activeChefTitle, WarmAmber, () =>
            {
                string[] titles = new[]
                {
                    "Chef Artesanal del Elqui",
                    "Maestro del Fuego de Vicuña",
                    "Soberano de la Casona Gastronómica",
                    "Embajador Culinario Gabriela Mistral"
                };
                int idx = System.Array.IndexOf(titles, activeChefTitle);
                activeChefTitle = titles[(idx + 1) % titles.Length];
                SetStatus("Nuevo título adoptado: " + activeChefTitle);
                ShowProfile();
            }, 42);

            CreateButton("📦 Ver Mis Pedidos en Camino", new Color(0.25f, 0.45f, 0.65f, 1f), () => ShowPaquetes(), 42);
            CreateButton("🎵 Administrar Música del Restaurante", SpotifyGreen, () => ShowMusic(), 42);
            CreateButton("🛒 Abastecerse en la Tienda Online", EmeraldGreen, () => ShowShop(), 42);
        }

        // =========================================================================
        // HELPERS GRÁFICOS Y COMPONENTES REUTILIZABLES
        // =========================================================================
        private RectTransform AddCard(string name, float height)
        {
            RectTransform row = NewUIObject(name, screenContent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            return row;
        }

        private void AddInfoText(string text, float height)
        {
            RectTransform row = AddCard("InfoText", height);
            Text label = AddText(row, text, 13, TextAnchor.MiddleCenter, MutedText);
            label.rectTransform.offsetMin = new Vector2(10, 0);
            label.rectTransform.offsetMax = new Vector2(-10, 0);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void CreateButton(string caption, Color color, UnityAction click, float height)
        {
            RectTransform btnCard = AddCard("ActionBtn_" + caption, height);
            Image img = btnCard.gameObject.AddComponent<Image>();
            ApplySprite(img, pillActiveSprite, color);
            Button b = btnCard.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddText(btnCard, caption, 14, TextAnchor.MiddleCenter, Color.white, true);
        }

        private void CreateSmallPillButton(Transform parent, string label, UnityAction action, Color color)
        {
            RectTransform pill = NewUIObject("PillBtn_" + label, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            ApplySprite(img, pillActiveSprite, color);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(action);
            AddText(pill, label, 12, TextAnchor.MiddleCenter, Color.white, true);
        }

        private InputField AddInputField(RectTransform parent, string placeholder)
        {
            RectTransform row = NewUIObject("InputFieldObj", parent).GetComponent<RectTransform>();
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(0.82f, 1f);
            row.offsetMin = new Vector2(8, 6);
            row.offsetMax = new Vector2(-4, -6);
            Image bg = row.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, Color.white);

            InputField input = row.gameObject.AddComponent<InputField>();
            Text text = AddText(row, "", 14, TextAnchor.MiddleLeft, DarkText);
            text.rectTransform.offsetMin = new Vector2(10, 0);
            text.rectTransform.offsetMax = new Vector2(-10, 0);

            Text hint = AddText(row, placeholder, 13, TextAnchor.MiddleLeft, MutedText);
            hint.rectTransform.offsetMin = new Vector2(10, 0);
            hint.rectTransform.offsetMax = new Vector2(-10, 0);

            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = 160;
            return input;
        }

        private static GameObject NewUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private Text AddText(RectTransform parent, string content, int size, TextAnchor align, Color color, bool bold = false)
        {
            RectTransform tr = NewUIObject("Label", parent).GetComponent<RectTransform>();
            tr.anchorMin = Vector2.zero;
            tr.anchorMax = Vector2.one;
            tr.offsetMin = Vector2.zero;
            tr.offsetMax = Vector2.zero;
            Text text = tr.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = size;
            text.alignment = align;
            text.color = color;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            return text;
        }

        private static void ApplySprite(Image img, Sprite sprite, Color fallbackColor)
        {
            if (sprite != null)
            {
                img.sprite = sprite;
                img.color = fallbackColor == Color.white ? Color.white : fallbackColor;
                img.type = sprite.border.sqrMagnitude > 0 ? Image.Type.Sliced : Image.Type.Simple;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        private static void AnchorBottomRight(RectTransform r, float w, float h, Vector2 pos)
        {
            r.anchorMin = r.anchorMax = new Vector2(1f, 0f);
            r.pivot = new Vector2(1f, 0f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = pos;
        }

        private PhoneShopService EnsureShop()
        {
            if (shop == null) shop = GetComponent<PhoneShopService>() ?? PhoneShopService.Instance;
            return shop;
        }

        private void SetStatus(string msg)
        {
            if (!string.IsNullOrEmpty(msg))
            {
                Debug.Log("[Teléfono de la Villa] " + msg);
            }
        }
    }
}
