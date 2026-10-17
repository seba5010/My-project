using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Interfaz del Teléfono de la Villa — Versión Fidelidad Canónica 2.0 Reparada.
    /// Diseñada según las maquetas aprobadas ('01_Vista_Interfaces_Telefono.png' y '02_Vista_Hitos_Implementacion.png'):
    /// 1. Acceso Rápido (HUD con pestaña en esquina inferior derecha y badge de paquetes).
    /// 2. Inicio del Teléfono (Carcasa con notch, status bar, 5 apps en 2 filas y banner casona).
    /// 3. Tienda Online (Categorías completas, catálogo con tarjetas proporcionadas, selector de cantidad [1-20], entrega inmediata/paquete y compra segura).
    /// 4. Paquetes y Entregas (Seguimiento con cuenta regresiva en vivo, aceleración express balanceada y reclamo al inventario).
    /// 5. Música (Subtabs para Spotify, YouTube Music y Radio Local; contenedores desacoplados sin rectángulos invasivos).
    /// 6. Chat Social (Subtabs Conversaciones / Directorio de Amigos, mensajes aislados por contacto, reacciones rápidas).
    /// 7. Mi Perfil (Avatar del protagonista real, título del chef, saldo y nivel).
    /// </summary>
    public sealed class PhoneUIController : MonoBehaviour
    {
        public enum View { Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil }
        public enum MusicTab { Spotify, YouTube, RadioLocal }
        public enum ShopCategory { Todos, Verduras, Carnes, Despensa, Semillas, Decoracion }
        public enum ChatSubtab { Conversaciones, Amigos }

        private static PhoneUIController active;
        private PhoneShopService shop;
        private PhoneShopService Shop => EnsureShop();

        // Canvas y Estructura Principal
        private Canvas phoneCanvas;
        private RectTransform panel;
        private CanvasGroup panelGroup;
        private RectTransform phoneTab;
        private RectTransform screenContent;
        private Text heading;
        private Text phoneTabText;
        private Text statusBarClock;

        // Vistas y Navegación
        private View currentView = View.Inicio;
        private MusicTab currentMusicTab = MusicTab.Spotify;
        private ShopCategory currentCategory = ShopCategory.Todos;
        private PhoneDeliveryMode currentDeliveryMode = PhoneDeliveryMode.Directo;
        private ChatSubtab currentChatSubtab = ChatSubtab.Conversaciones;
        private string activeChatContact = "Sofía";
        private string activeChefTitle = "Chef Artesanal del Elqui";

        // Parámetros de Estado
        private IngredientSO selectedItem;
        private int quantity = 1;
        private bool opened;
        private float refreshTimer;
        private float localVolume = 0.7f;
        private bool isShuffleActive = false;
        private bool isRepeatActive = false;

        // Dimensiones Canónicas del Teléfono
        private const float PanelWidth = 460f;
        private const float PanelHeight = 900f;
        private const float ClosedOffset = PanelWidth + 80f;
        private float openOffset = -24f;
        private float bottomOffset = 36f;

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
        private static readonly Color CardBgLight = new Color(1f, 1f, 1f, 0.96f);
        private static readonly Color EmeraldGreen = new Color(0.18f, 0.49f, 0.20f, 1f);
        private static readonly Color EmeraldGreenHover = new Color(0.22f, 0.58f, 0.24f, 1f);
        private static readonly Color SageLight = new Color(0.863f, 0.973f, 0.776f, 1f);
        private static readonly Color WarmAmber = new Color(0.85f, 0.65f, 0.25f, 1f);
        private static readonly Color GoldenTitle = new Color(0.94f, 0.78f, 0.35f, 1f);
        private static readonly Color DarkText = new Color(0.13f, 0.15f, 0.18f, 1f);
        private static readonly Color MutedText = new Color(0.48f, 0.52f, 0.56f, 1f);
        private static readonly Color SpotifyDark = new Color(0.078f, 0.086f, 0.102f, 1f);
        private static readonly Color SpotifyGreen = new Color(0.12f, 0.84f, 0.38f, 1f);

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
            Canvas c = phoneCanvas != null ? phoneCanvas : panel.GetComponentInParent<Canvas>();
            float scale = c != null && c.scaleFactor > 0 ? c.scaleFactor : 1f;
            Rect safe = Screen.safeArea;
            float right = Mathf.Max(0, Screen.width - safe.xMax) / scale;
            float bottom = Mathf.Max(0, safe.yMin) / scale;
            openOffset = -24f - right;
            bottomOffset = 36f + bottom;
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
                if (statusBarClock != null)
                {
                    statusBarClock.text = DateTime.Now.ToString("HH:mm");
                }
            }
        }

        // =========================================================================
        // CONSTRUCCIÓN DEL CANVAS Y CARCASA DEL TELÉFONO
        // =========================================================================
        private void BuildUI()
        {
            phoneCanvas = FindOrCreatePhoneCanvas();
            if (phoneCanvas == null) return;

            // 1. Acceso Rápido: Pestaña en esquina inferior derecha
            phoneTab = NewUIObject("PhoneTab", phoneCanvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(phoneTab, 190f, 56f, new Vector2(-24f, 22f));
            Button tabBtn = phoneTab.gameObject.AddComponent<Button>();
            Image tabImg = phoneTab.gameObject.AddComponent<Image>();
            ApplySprite(tabImg, hudTabSprite, new Color(0.25f, 0.17f, 0.11f, 1f));
            tabBtn.targetGraphic = tabImg;
            tabBtn.onClick.AddListener(TogglePhone);
            phoneTabText = AddFullText(phoneTab, "📱 TELÉFONO", 18, TextAnchor.MiddleCenter, new Color(1f, 0.94f, 0.82f, 1f), true);

            // 2. Chasis del Teléfono (Smartphone Sleek Bezel)
            panel = NewUIObject("SlidingSmartphone", phoneCanvas.transform).GetComponent<RectTransform>();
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
            screenArea.offsetMin = new Vector2(16f, 20f);
            screenArea.offsetMax = new Vector2(-16f, -32f);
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
            viewport.offsetMax = new Vector2(-10f, -76f); // Inicia justo debajo de la barra superior sin superposiciones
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
            vlg.padding = new RectOffset(8, 8, 8, 24);

            ContentSizeFitter csf = screenContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = screenContent;

            RefreshBadge();
            ShowHome();
        }

        private Canvas FindOrCreatePhoneCanvas()
        {
            GameObject canvasObj = GameObject.Find("PhoneCanvas_Root");
            if (canvasObj == null)
            {
                canvasObj = new GameObject("PhoneCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            }
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Asegurar que exista un EventSystem en la escena sin duplicar
            if (EventSystem.current == null)
            {
#if UNITY_2023_1_OR_NEWER
                if (FindAnyObjectByType<EventSystem>() == null)
#else
                if (FindObjectOfType<EventSystem>() == null)
#endif
                {
                    new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                }
            }

            return canvas;
        }

        private void BuildTopBar(RectTransform parent)
        {
            // Barra de Estado (Signal, Hora, Batería)
            RectTransform statusBar = NewUIObject("StatusBar", parent).GetComponent<RectTransform>();
            statusBar.anchorMin = new Vector2(0, 1);
            statusBar.anchorMax = new Vector2(1, 1);
            statusBar.pivot = new Vector2(0.5f, 1);
            statusBar.sizeDelta = new Vector2(0, 24f);
            statusBar.anchoredPosition = new Vector2(0, 0);

            Text signal = AddLabel(statusBar, "lll 4G  WiFi", 11, TextAnchor.MiddleLeft, DarkText, false, 24);
            signal.rectTransform.anchorMin = new Vector2(0, 0);
            signal.rectTransform.anchorMax = new Vector2(0.35f, 1);
            signal.rectTransform.offsetMin = new Vector2(16, 0);
            signal.rectTransform.offsetMax = Vector2.zero;

            statusBarClock = AddLabel(statusBar, DateTime.Now.ToString("HH:mm"), 12, TextAnchor.MiddleCenter, DarkText, true, 24);
            statusBarClock.rectTransform.anchorMin = new Vector2(0.35f, 0);
            statusBarClock.rectTransform.anchorMax = new Vector2(0.65f, 1);
            statusBarClock.rectTransform.offsetMin = statusBarClock.rectTransform.offsetMax = Vector2.zero;

            Text battery = AddLabel(statusBar, "[|||] 100%", 11, TextAnchor.MiddleRight, new Color(0.15f, 0.55f, 0.2f, 1f), false, 24);
            battery.rectTransform.anchorMin = new Vector2(0.65f, 0);
            battery.rectTransform.anchorMax = new Vector2(1, 1);
            battery.rectTransform.offsetMin = Vector2.zero;
            battery.rectTransform.offsetMax = new Vector2(-16, 0);

            // Barra de Navegación de App (Botón Atrás, Título, Botón Cerrar)
            RectTransform navBar = NewUIObject("NavBar", parent).GetComponent<RectTransform>();
            navBar.anchorMin = new Vector2(0, 1);
            navBar.anchorMax = new Vector2(1, 1);
            navBar.pivot = new Vector2(0.5f, 1);
            navBar.sizeDelta = new Vector2(0, 48f);
            navBar.anchoredPosition = new Vector2(0, -24f);

            // Botón Atrás
            CreateNavButton(navBar, "BackBtn", "◀", new Vector2(24, 0), () =>
            {
                if (currentView != View.Inicio) ShowHome();
                else TogglePhone();
            });

            // Título de la Pantalla Activa
            heading = AddLabel(navBar, "TELÉFONO", 18, TextAnchor.MiddleCenter, DarkText, true, 48);
            heading.rectTransform.anchorMin = new Vector2(0.18f, 0);
            heading.rectTransform.anchorMax = new Vector2(0.82f, 1);
            heading.rectTransform.offsetMin = heading.rectTransform.offsetMax = Vector2.zero;

            // Botón Cerrar
            CreateNavButton(navBar, "CloseBtn", "✕", new Vector2(-24, 0), TogglePhone);
        }

        private void CreateNavButton(RectTransform parent, string name, string symbol, Vector2 pos, UnityAction action)
        {
            RectTransform btnObj = NewUIObject(name, parent).GetComponent<RectTransform>();
            btnObj.anchorMin = btnObj.anchorMax = new Vector2(pos.x > 0 ? 0f : 1f, 0.5f);
            btnObj.sizeDelta = new Vector2(36, 36);
            btnObj.anchoredPosition = pos;
            Image img = btnObj.gameObject.AddComponent<Image>();
            ApplySprite(img, cardSprite, new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = btnObj.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(action);
            AddFullText(btnObj, symbol, 18, TextAnchor.MiddleCenter, DarkText, true);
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
            phoneTabText.text = ready > 0 ? "📱 TELÉFONO (" + ready + ")" : "📱 TELÉFONO";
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
        // PANTALLA 1: INICIO DEL TELÉFONO (Mockup 'Inicio del teléfono')
        // =========================================================================
        public void ShowHome()
        {
            BeginScreen(View.Inicio, "TELÉFONO");

            // 1. Tarjeta de Bienvenida: Logo 'Villa del Chef' + Subtítulo con alto contraste
            RectTransform logoCard = AddCard("LogoCard", 68);
            VerticalLayoutGroup lvlg = logoCard.gameObject.AddComponent<VerticalLayoutGroup>();
            lvlg.childAlignment = TextAnchor.MiddleCenter;
            lvlg.childControlWidth = true;
            lvlg.childControlHeight = true;
            lvlg.childForceExpandWidth = true;
            lvlg.childForceExpandHeight = false;
            lvlg.spacing = 2;
            lvlg.padding = new RectOffset(10, 10, 8, 8);

            AddLabel(logoCard, "👨‍🍳 Villa del Chef", 22, TextAnchor.MiddleCenter, GoldenTitle, true, 30);
            AddLabel(logoCard, "Tu restaurante, más cerca de ti.", 12, TextAnchor.MiddleCenter, DarkText, false, 20);

            // 2. Cuadrícula de 5 Apps distribuidas ordenadamente en 2 filas completas
            RectTransform gridContainer = AddCard("AppGridContainer", 232);
            VerticalLayoutGroup gvlg = gridContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            gvlg.childAlignment = TextAnchor.MiddleCenter;
            gvlg.childControlWidth = true;
            gvlg.childControlHeight = false;
            gvlg.childForceExpandWidth = true;
            gvlg.childForceExpandHeight = false;
            gvlg.spacing = 10;
            gvlg.padding = new RectOffset(10, 10, 10, 10);

            // Fila 1: Tienda, Paquetes, Música (3 columnas)
            RectTransform row1 = NewUIObject("Row1_Apps", gridContainer).GetComponent<RectTransform>();
            HorizontalLayoutGroup r1hlg = row1.gameObject.AddComponent<HorizontalLayoutGroup>();
            r1hlg.childAlignment = TextAnchor.MiddleCenter;
            r1hlg.childControlWidth = true;
            r1hlg.childControlHeight = true;
            r1hlg.childForceExpandWidth = true;
            r1hlg.childForceExpandHeight = true;
            r1hlg.spacing = 10;
            LayoutElement r1le = row1.gameObject.AddComponent<LayoutElement>();
            r1le.minHeight = 100;
            r1le.preferredHeight = 100;

            int readyParcels = Shop != null ? Shop.ReadyParcelCount() : 0;
            CreateAppTile(row1, "Tienda", iconShop, ShowShop, 0);
            CreateAppTile(row1, "Paquetes", iconParcels, ShowPaquetes, readyParcels);
            CreateAppTile(row1, "Música", iconMusic, ShowMusic, 0);

            // Fila 2: Chat, Mi perfil (2 columnas centradas)
            RectTransform row2 = NewUIObject("Row2_Apps", gridContainer).GetComponent<RectTransform>();
            HorizontalLayoutGroup r2hlg = row2.gameObject.AddComponent<HorizontalLayoutGroup>();
            r2hlg.childAlignment = TextAnchor.MiddleCenter;
            r2hlg.childControlWidth = false;
            r2hlg.childControlHeight = true;
            r2hlg.childForceExpandWidth = false;
            r2hlg.childForceExpandHeight = true;
            r2hlg.spacing = 16;
            LayoutElement r2le = row2.gameObject.AddComponent<LayoutElement>();
            r2le.minHeight = 100;
            r2le.preferredHeight = 100;

            CreateAppTile(row2, "Chat", iconChat, ShowChat, 0, 120f);
            CreateAppTile(row2, "Mi perfil", iconProfile, ShowProfile, 0, 120f);

            // 3. Banner Casona con proporción cuidada y esquinas redondeadas
            RectTransform bannerRow = AddCard("HomeBanner", 160);
            bannerRow.gameObject.AddComponent<RectMask2D>();
            RectTransform bImgObj = NewUIObject("BannerImg", bannerRow).GetComponent<RectTransform>();
            bImgObj.anchorMin = Vector2.zero;
            bImgObj.anchorMax = Vector2.one;
            bImgObj.offsetMin = bImgObj.offsetMax = Vector2.zero;
            Image bannerImg = bImgObj.gameObject.AddComponent<Image>();
            ApplySprite(bannerImg, homeBannerSprite, Color.white);
            bannerImg.preserveAspect = true;

            // 4. Saldo actual en pie de página
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            AddInfoText("🪙 Monedas de la Villa: " + ChileanCurrency.Format(coins), 36);
        }

        private void CreateAppTile(Transform parent, string caption, Sprite icon, UnityAction click, int badgeCount = 0, float forcedWidth = 0f)
        {
            RectTransform tile = NewUIObject("Tile_" + caption, parent).GetComponent<RectTransform>();
            LayoutElement tle = tile.gameObject.AddComponent<LayoutElement>();
            tle.minHeight = 98;
            tle.preferredHeight = 98;
            if (forcedWidth > 0)
            {
                tle.minWidth = forcedWidth;
                tle.preferredWidth = forcedWidth;
            }

            Image bg = tile.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, new Color(0.99f, 0.97f, 0.94f, 1f));
            Button btn = tile.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(click);

            // Icono central
            RectTransform irt = NewUIObject("Icon", tile).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.64f);
            irt.sizeDelta = new Vector2(46, 46);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, icon, Color.white);
            img.preserveAspect = true;

            // Etiqueta de la app (anclada abajo, sin sobreescribir el icono)
            RectTransform ltr = NewUIObject("Label", tile).GetComponent<RectTransform>();
            ltr.anchorMin = new Vector2(0, 0);
            ltr.anchorMax = new Vector2(1, 0.34f);
            ltr.offsetMin = new Vector2(4, 4);
            ltr.offsetMax = new Vector2(-4, 0);
            Text label = ltr.gameObject.AddComponent<Text>();
            label.font = uiFont;
            label.text = caption;
            label.fontSize = 13;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = DarkText;
            label.fontStyle = FontStyle.Bold;
            label.raycastTarget = false;

            // Badge numérico rojo si existen notificaciones
            if (badgeCount > 0)
            {
                RectTransform badge = NewUIObject("Badge", tile).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(-8f, -8f);
                badge.sizeDelta = new Vector2(22, 22);
                Image bImg = badge.gameObject.AddComponent<Image>();
                bImg.color = new Color(0.9f, 0.18f, 0.18f, 1f);
                AddFullText(badge, badgeCount.ToString(), 11, TextAnchor.MiddleCenter, Color.white, true);
            }
        }

        // =========================================================================
        // PANTALLA 2: TIENDA ONLINE (Mockup 'Tienda online')
        // =========================================================================
        public void ShowShop()
        {
            BeginScreen(View.Tienda, "TIENDA");

            // Sección A — Encabezado y Saldo
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            RectTransform coinRow = AddCard("CoinHeader", 42);
            AddLabel(coinRow, "🛒 Catálogo de Ingredientes", 15, TextAnchor.MiddleLeft, DarkText, true, 42);
            RectTransform coinPill = NewUIObject("CoinPill", coinRow).GetComponent<RectTransform>();
            coinPill.anchorMin = coinPill.anchorMax = new Vector2(1f, 0.5f);
            coinPill.sizeDelta = new Vector2(130, 32);
            coinPill.anchoredPosition = new Vector2(-12, 0);
            Image cpImg = coinPill.gameObject.AddComponent<Image>();
            ApplySprite(cpImg, pillInactiveSprite, new Color(0.96f, 0.90f, 0.78f, 1f));
            AddFullText(coinPill, "🪙 " + ChileanCurrency.Format(coins), 14, TextAnchor.MiddleCenter, DarkText, true);

            // Sección B — Categorías Desplazables (6 categorías oficiales)
            RectTransform categoryRow = AddCard("CategoryRow", 40);
            HorizontalLayoutGroup hlg = categoryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = true;

            CreateCategoryPill(categoryRow, ShopCategory.Todos, "Todos");
            CreateCategoryPill(categoryRow, ShopCategory.Verduras, "Verduras");
            CreateCategoryPill(categoryRow, ShopCategory.Carnes, "Carnes");
            CreateCategoryPill(categoryRow, ShopCategory.Despensa, "Despensa");
            CreateCategoryPill(categoryRow, ShopCategory.Semillas, "Semillas");
            CreateCategoryPill(categoryRow, ShopCategory.Decoracion, "Decoración");

            AddInfoText("❄️ CADENA DE FRÍO: Carnes y verduras frescas se envían congeladas. Descongélalas en el Microondas en 1.4s.", 36);

            // Sección C — Catálogo de Productos
            EnsureShop();
            IReadOnlyList<IngredientSO> products = shop != null ? shop.GetCatalog() : Array.Empty<IngredientSO>();
            var filtered = FilterProducts(products, currentCategory);

            int rows = Mathf.CeilToInt(filtered.Count / 2f);
            RectTransform prodGrid = AddCard("ProductGrid", rows * 148f + 16f);
            GridLayoutGroup pglg = prodGrid.gameObject.AddComponent<GridLayoutGroup>();
            pglg.cellSize = new Vector2(174, 140);
            pglg.spacing = new Vector2(10, 8);
            pglg.childAlignment = TextAnchor.UpperCenter;

            foreach (IngredientSO item in filtered.Take(24))
            {
                CreateProductCard(prodGrid, item);
            }

            // Sección E — Modalidad de Entrega (Separada del catálogo)
            AddInfoText("MODALIDAD DE ENTREGA:", 26);
            RectTransform deliveryRow = AddCard("DeliveryOptions", 76);
            HorizontalLayoutGroup dhlg = deliveryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 10;
            dhlg.childControlWidth = true;
            dhlg.childForceExpandWidth = true;

            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Directo, "🛵 Entrega inmediata", "Al inventario (+25%)");
            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "📦 Enviar como paquete", "Llega en 120s (+5 🪙)");

            // Sección D — Compra y Selector de Cantidad
            if (selectedItem != null)
            {
                // Selector de cantidad clamped entre 1 y MaxQuantity (20)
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
                    quantity = Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1);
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
                    ? "🛒 Comprar " + quantity + "x " + selectedItem.ingredientName + " (❄️ · " + ChileanCurrency.Format(total) + ")"
                    : "🛒 Comprar " + quantity + "x " + selectedItem.ingredientName + " (" + ChileanCurrency.Format(total) + ")";

                CreateButton(btnLabel, EmeraldGreen, () =>
                {
                    ExecutePurchase(selectedItem, quantity, currentDeliveryMode);
                }, 52);
            }
            else
            {
                AddInfoText("Toca un ingrediente del catálogo para seleccionarlo y comprarlo.", 36);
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
            AddFullText(pill, caption, 12, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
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
            });

            // Sprite del ingrediente
            RectTransform irt = NewUIObject("Icon", card).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.72f);
            irt.sizeDelta = new Vector2(44, 44);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, item.icon, Color.white);
            img.preserveAspect = true;

            // Badge de cadena de frío si llega congelado
            IngredientSO fVar = Shop != null ? Shop.GetFrozenDeliveryVariant(item) : null;
            if (fVar != null && fVar != item)
            {
                RectTransform fBadge = NewUIObject("FrozenBadge", card).GetComponent<RectTransform>();
                fBadge.anchorMin = fBadge.anchorMax = new Vector2(0.85f, 0.88f);
                fBadge.sizeDelta = new Vector2(20, 20);
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                ApplySprite(fbImg, pillActiveSprite, new Color(0.18f, 0.65f, 0.95f, 0.95f));
                AddFullText(fBadge, "❄️", 11, TextAnchor.MiddleCenter, Color.white);
            }

            // Nombre del producto
            RectTransform ntr = NewUIObject("Name", card).GetComponent<RectTransform>();
            ntr.anchorMin = new Vector2(0.04f, 0.36f);
            ntr.anchorMax = new Vector2(0.96f, 0.54f);
            ntr.offsetMin = ntr.offsetMax = Vector2.zero;
            Text nameTxt = ntr.gameObject.AddComponent<Text>();
            nameTxt.font = uiFont;
            nameTxt.text = item.ingredientName;
            nameTxt.fontSize = 12;
            nameTxt.alignment = TextAnchor.MiddleCenter;
            nameTxt.color = DarkText;
            nameTxt.fontStyle = FontStyle.Bold;

            // Precio unitario
            RectTransform ptr = NewUIObject("Price", card).GetComponent<RectTransform>();
            ptr.anchorMin = new Vector2(0.04f, 0.20f);
            ptr.anchorMax = new Vector2(0.96f, 0.36f);
            ptr.offsetMin = ptr.offsetMax = Vector2.zero;
            Text priceTxt = ptr.gameObject.AddComponent<Text>();
            priceTxt.font = uiFont;
            priceTxt.text = "🪙 " + ChileanCurrency.Format(item.buyPrice);
            priceTxt.fontSize = 11;
            priceTxt.alignment = TextAnchor.MiddleCenter;
            priceTxt.color = new Color(0.72f, 0.45f, 0.12f, 1f);
            priceTxt.fontStyle = FontStyle.Bold;

            // Botón inferior Agregar/Seleccionado
            RectTransform addBtnObj = NewUIObject("AddBtn", card).GetComponent<RectTransform>();
            addBtnObj.anchorMin = new Vector2(0.10f, 0.05f);
            addBtnObj.anchorMax = new Vector2(0.90f, 0.20f);
            addBtnObj.offsetMin = addBtnObj.offsetMax = Vector2.zero;
            Image addImg = addBtnObj.gameObject.AddComponent<Image>();
            ApplySprite(addImg, pillActiveSprite, isSelected ? EmeraldGreenHover : EmeraldGreen);
            AddFullText(addBtnObj, isSelected ? "✓ Seleccionado" : "+ Agregar", 11, TextAnchor.MiddleCenter, Color.white, true);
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

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(10, 10, 8, 8);
            vlg.spacing = 2;

            AddLabel(card, title, 13, TextAnchor.MiddleLeft, active ? EmeraldGreen : DarkText, true, 24);
            AddLabel(card, sub, 11, TextAnchor.MiddleLeft, MutedText, false, 18);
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
        // PANTALLA 3: PAQUETES Y ENTREGAS (Mockup 'Paquetes')
        // =========================================================================
        public void ShowPaquetes()
        {
            BeginScreen(View.Paquetes, "PAQUETES Y ENTREGAS");

            EnsureShop();
            IReadOnlyList<PhoneShopOrder> orders = shop != null ? shop.GetOrders() : Array.Empty<PhoneShopOrder>();
            var activeOrders = orders.Where(o => o != null && o.status != PhoneOrderStatus.Entregado).ToList();

            if (activeOrders.Count == 0)
            {
                RectTransform emptyCard = AddCard("EmptyParcelsCard", 120);
                VerticalLayoutGroup evlg = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                evlg.childAlignment = TextAnchor.MiddleCenter;
                evlg.childControlWidth = true;
                evlg.childControlHeight = false;
                evlg.childForceExpandWidth = true;
                evlg.childForceExpandHeight = false;
                evlg.spacing = 8;
                evlg.padding = new RectOffset(14, 14, 14, 14);

                AddLabel(emptyCard, "📦 No tienes pedidos en camino.", 15, TextAnchor.MiddleCenter, DarkText, true, 26);
                AddLabel(emptyCard, "Compra en la Tienda Online y tus ingredientes llegarán en paquete.", 12, TextAnchor.MiddleCenter, MutedText, false, 20);

                CreateButton("🛒 Ir a la Tienda Online", EmeraldGreen, ShowShop, 44);
            }
            else
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (PhoneShopOrder order in activeOrders)
                {
                    CreateOrderCard(order, now);
                }
            }

            // Historial de entregas recientes
            var delivered = orders.Where(o => o != null && o.status == PhoneOrderStatus.Entregado).Take(4).ToList();
            if (delivered.Count > 0)
            {
                AddInfoText("HISTORIAL DE PEDIDOS ENTREGADOS:", 26);
                foreach (PhoneShopOrder done in delivered)
                {
                    RectTransform hCard = AddCard("Delivered_" + done.orderID, 44);
                    AddLabel(hCard, $"✓ {done.quantity}x {done.itemName} (Recibido)", 12, TextAnchor.MiddleLeft, new Color(0.2f, 0.5f, 0.25f, 1f), false, 44);
                }
            }
        }

        private void CreateOrderCard(PhoneShopOrder order, long now)
        {
            RectTransform card = AddCard("OrderCard_" + order.orderID, 100);
            VerticalLayoutGroup cvlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = false;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            cvlg.spacing = 4;
            cvlg.padding = new RectOffset(12, 12, 10, 10);

            long remaining = Math.Max(0, order.availableAtUtc - now);
            bool isReady = remaining == 0;

            string title = $"📦 {order.quantity}x {order.itemName}";
            AddLabel(card, title, 15, TextAnchor.MiddleLeft, DarkText, true, 24);

            string statusText = isReady ? "✨ ¡Listo para retirar!" : $"⏳ Llegada estimada en: {remaining / 60:D2}:{remaining % 60:D2}";
            AddLabel(card, statusText, 12, TextAnchor.MiddleLeft, isReady ? EmeraldGreen : WarmAmber, true, 20);

            RectTransform actionsRow = NewUIObject("ActionsRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup ahlg = actionsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 8;
            ahlg.childControlWidth = true;
            ahlg.childForceExpandWidth = true;
            LayoutElement ale = actionsRow.gameObject.AddComponent<LayoutElement>();
            ale.minHeight = 36;
            ale.preferredHeight = 36;

            if (isReady)
            {
                CreateSmallPillButton(actionsRow, "🎁 Abrir / Recoger Paquete", () =>
                {
                    if (Shop != null && Shop.TryClaim(order.orderID, out string msg))
                    {
                        SetStatus(msg);
                        RefreshBadge();
                        ShowPaquetes();
                    }
                }, EmeraldGreen);
            }
            else
            {
                CreateSmallPillButton(actionsRow, "⚡ Acelerar (-15s · 5🪙)", () =>
                {
                    if (Shop != null && Shop.TryAccelerateOrderWithFee(order.orderID, out string msg))
                    {
                        SetStatus(msg);
                        ShowPaquetes();
                    }
                }, new Color(0.92f, 0.55f, 0.2f, 1f));
            }
        }

        // =========================================================================
        // PANTALLA 4: MÚSICA (Mockup 'Música' — Reconstrucción Limpia y Desacoplada)
        // =========================================================================
        public void ShowMusic()
        {
            BeginScreen(View.Musica, "MÚSICA");

            // Selector de Proveedores de Música (Pills Superiores)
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
                SpotifyRemoteBridge bridge = SpotifyRemoteBridge.Instance;
                RectTransform playerCard = AddCard("SpotifyPlayerCard", 295, SpotifyDark);
                VerticalLayoutGroup pvlg = playerCard.gameObject.AddComponent<VerticalLayoutGroup>();
                pvlg.childAlignment = TextAnchor.UpperCenter;
                pvlg.childControlWidth = true;
                pvlg.childControlHeight = false;
                pvlg.childForceExpandWidth = true;
                pvlg.childForceExpandHeight = false;
                pvlg.spacing = 8;
                pvlg.padding = new RectOffset(16, 16, 14, 14);

                // 1. Cabecera del reproductor: Logo + Nombre + Estado Real
                RectTransform spHeader = NewUIObject("SpHeader", playerCard).GetComponent<RectTransform>();
                HorizontalLayoutGroup shlg = spHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
                shlg.childAlignment = TextAnchor.MiddleCenter;
                shlg.childControlWidth = false;
                shlg.childForceExpandWidth = false;
                shlg.spacing = 10;
                LayoutElement shle = spHeader.gameObject.AddComponent<LayoutElement>();
                shle.minHeight = 32;
                shle.preferredHeight = 32;

                RectTransform logoObj = NewUIObject("Logo", spHeader).GetComponent<RectTransform>();
                logoObj.sizeDelta = new Vector2(26, 26);
                Image lImg = logoObj.gameObject.AddComponent<Image>();
                ApplySprite(lImg, spotifyLogo, Color.white);
                lImg.preserveAspect = true;

                Text spTitle = AddLabel(spHeader, "Spotify", 16, TextAnchor.MiddleLeft, Color.white, true, 32);
                spTitle.rectTransform.sizeDelta = new Vector2(160, 32);

                bool isConnected = bridge != null && bridge.State == SpotifyRemoteState.ActivoRemoto;
                RectTransform badge = NewUIObject("Badge", spHeader).GetComponent<RectTransform>();
                badge.sizeDelta = new Vector2(120, 24);
                Image bImg = badge.gameObject.AddComponent<Image>();
                ApplySprite(bImg, pillActiveSprite, isConnected ? new Color(0.12f, 0.55f, 0.25f, 0.9f) : new Color(0.55f, 0.45f, 0.15f, 0.9f));
                AddFullText(badge, isConnected ? "Conectado ✓" : "Control Remoto", 11, TextAnchor.MiddleCenter, Color.white, true);

                // 2. Metadata del Álbum y Título (Contenedor horizontal limpio)
                RectTransform metaRow = NewUIObject("MetaRow", playerCard).GetComponent<RectTransform>();
                HorizontalLayoutGroup mhlg = metaRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                mhlg.childAlignment = TextAnchor.MiddleLeft;
                mhlg.childControlWidth = false;
                mhlg.childForceExpandWidth = false;
                mhlg.spacing = 14;
                LayoutElement mle = metaRow.gameObject.AddComponent<LayoutElement>();
                mle.minHeight = 72;
                mle.preferredHeight = 72;

                RectTransform albumObj = NewUIObject("AlbumCover", metaRow).GetComponent<RectTransform>();
                albumObj.sizeDelta = new Vector2(70, 70);
                Image aImg = albumObj.gameObject.AddComponent<Image>();
                ApplySprite(aImg, albumCafeSprite, Color.white);
                aImg.preserveAspect = true;

                RectTransform titlesCol = NewUIObject("TitlesCol", metaRow).GetComponent<RectTransform>();
                VerticalLayoutGroup tvlg = titlesCol.gameObject.AddComponent<VerticalLayoutGroup>();
                tvlg.childAlignment = TextAnchor.MiddleLeft;
                tvlg.childControlWidth = true;
                tvlg.childControlHeight = true;
                tvlg.childForceExpandWidth = true;
                tvlg.childForceExpandHeight = false;
                tvlg.spacing = 2;
                titlesCol.sizeDelta = new Vector2(230, 70);

                AddLabel(titlesCol, "Café y Amigos", 16, TextAnchor.MiddleLeft, Color.white, true, 26);
                AddLabel(titlesCol, "Banda de la Villa · Lista Oficial", 12, TextAnchor.MiddleLeft, new Color(0.8f, 0.82f, 0.85f, 1f), false, 20);

                // 3. Barra de Progreso y Tiempos
                RectTransform progBar = NewUIObject("ProgressBar", playerCard).GetComponent<RectTransform>();
                Image pBg = progBar.gameObject.AddComponent<Image>();
                pBg.color = new Color(0.25f, 0.28f, 0.32f, 1f);
                LayoutElement pble = progBar.gameObject.AddComponent<LayoutElement>();
                pble.minHeight = 6;
                pble.preferredHeight = 6;

                RectTransform fill = NewUIObject("Fill", progBar).GetComponent<RectTransform>();
                fill.anchorMin = Vector2.zero;
                fill.anchorMax = new Vector2(0.38f, 1f);
                fill.offsetMin = fill.offsetMax = Vector2.zero;
                Image fImg = fill.gameObject.AddComponent<Image>();
                fImg.color = SpotifyGreen;

                RectTransform timesRow = NewUIObject("TimesRow", playerCard).GetComponent<RectTransform>();
                HorizontalLayoutGroup thlg = timesRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                thlg.childAlignment = TextAnchor.MiddleCenter;
                thlg.childControlWidth = true;
                thlg.childForceExpandWidth = true;
                LayoutElement tle = timesRow.gameObject.AddComponent<LayoutElement>();
                tle.minHeight = 18;
                tle.preferredHeight = 18;

                AddLabel(timesRow, "1:24", 11, TextAnchor.MiddleLeft, MutedText, false, 18);
                AddLabel(timesRow, "3:52", 11, TextAnchor.MiddleRight, MutedText, false, 18);

                // 4. Fila de Controles Circulares de Reproducción
                RectTransform controlsRow = NewUIObject("ControlsRow", playerCard).GetComponent<RectTransform>();
                HorizontalLayoutGroup chlg = controlsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                chlg.childAlignment = TextAnchor.MiddleCenter;
                chlg.childControlWidth = false;
                chlg.childForceExpandWidth = false;
                chlg.spacing = 16;
                LayoutElement cle = controlsRow.gameObject.AddComponent<LayoutElement>();
                cle.minHeight = 54;
                cle.preferredHeight = 54;

                MakeCircleControl(controlsRow, "🔀", 34, () =>
                {
                    isShuffleActive = !isShuffleActive;
                    SetStatus(isShuffleActive ? "🔀 Modo aleatorio activado." : "🔀 Modo aleatorio desactivado.");
                    ShowMusic();
                }, isShuffleActive);

                MakeCircleControl(controlsRow, "⏮", 38, () =>
                {
                    bridge?.PreviousTrackRemote();
                    SetStatus("⏮ Pista anterior solicitada a Spotify.");
                });

                MakeCircleControl(controlsRow, bridge != null && bridge.IsPlaying ? "❚❚" : "▶", 50, () =>
                {
                    bridge?.TogglePlayPauseRemote();
                    ShowMusic();
                }, true);

                MakeCircleControl(controlsRow, "⏭", 38, () =>
                {
                    bridge?.NextTrackRemote();
                    SetStatus("⏭ Siguiente pista solicitada a Spotify.");
                });

                MakeCircleControl(controlsRow, "🔁", 34, () =>
                {
                    isRepeatActive = !isRepeatActive;
                    SetStatus(isRepeatActive ? "🔁 Modo repetición activado." : "🔁 Modo repetición desactivado.");
                    ShowMusic();
                }, isRepeatActive);

                // 5. Barra de Volumen
                RectTransform volRow = AddCard("VolumeRow", 40);
                HorizontalLayoutGroup vhlg = volRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                vhlg.childAlignment = TextAnchor.MiddleCenter;
                vhlg.spacing = 8;
                vhlg.padding = new RectOffset(8, 8, 4, 4);

                CreateSmallPillButton(volRow, "🔉 −", () =>
                {
                    localVolume = Mathf.Max(0f, localVolume - 0.1f);
                    AudioListener.volume = localVolume;
                    ShowMusic();
                }, EmeraldGreen);

                int volPct = Mathf.RoundToInt(localVolume * 100f);
                AddLabel(volRow, "Volumen: " + volPct + "%", 12, TextAnchor.MiddleCenter, DarkText, true, 32);

                CreateSmallPillButton(volRow, "🔊 +", () =>
                {
                    localVolume = Mathf.Min(1f, localVolume + 0.1f);
                    AudioListener.volume = localVolume;
                    ShowMusic();
                }, EmeraldGreen);

                CreateButton("📱 Abrir App Oficial de Spotify", SpotifyGreen, () => bridge?.LaunchSpotifyApp(), 46);
            }
            else if (currentMusicTab == MusicTab.YouTube)
            {
                RectTransform ytCard = AddCard("YouTubeCard", 170, new Color(0.12f, 0.12f, 0.14f, 1f));
                VerticalLayoutGroup yvlg = ytCard.gameObject.AddComponent<VerticalLayoutGroup>();
                yvlg.childAlignment = TextAnchor.MiddleCenter;
                yvlg.childControlWidth = true;
                yvlg.childControlHeight = false;
                yvlg.childForceExpandWidth = true;
                yvlg.childForceExpandHeight = false;
                yvlg.spacing = 8;
                yvlg.padding = new RectOffset(14, 14, 12, 12);

                AddLabel(ytCard, "🔴 YouTube Music", 18, TextAnchor.MiddleCenter, Color.white, true, 28);
                AddLabel(ytCard, "Acceso a listas de reproducción oficiales en YouTube Music.", 12, TextAnchor.MiddleCenter, new Color(0.85f, 0.85f, 0.85f, 1f), false, 24);

                CreateButton("🔗 Abrir YouTube Music Oficial", new Color(0.85f, 0.15f, 0.15f, 1f), () =>
                {
                    Application.OpenURL("https://music.youtube.com/");
                }, 46);
            }
            else if (currentMusicTab == MusicTab.RadioLocal)
            {
                CustomRadioManager radio = CustomRadioManager.Instance;
                RectTransform rCard = AddCard("RadioCard", 200, CardBgLight);
                VerticalLayoutGroup rvlg = rCard.gameObject.AddComponent<VerticalLayoutGroup>();
                rvlg.childAlignment = TextAnchor.MiddleCenter;
                rvlg.childControlWidth = true;
                rvlg.childControlHeight = false;
                rvlg.childForceExpandWidth = true;
                rvlg.childForceExpandHeight = false;
                rvlg.spacing = 6;
                rvlg.padding = new RectOffset(12, 12, 10, 10);

                AddLabel(rCard, "📻 Radio Local (Archivos Propios)", 16, TextAnchor.MiddleCenter, DarkText, true, 26);

                string status = radio != null && radio.IsPlaying
                    ? "▶ Sonando: " + radio.CurrentTrackTitle
                    : (radio != null && radio.TrackCount > 0 ? "Pistas listas: " + radio.TrackCount : "Carpeta vacía (0 canciones)");
                AddLabel(rCard, status, 12, TextAnchor.MiddleCenter, EmeraldGreen, true, 22);

                RectTransform rCtrlRow = NewUIObject("RadioCtrlRow", rCard).GetComponent<RectTransform>();
                HorizontalLayoutGroup rhlg = rCtrlRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                rhlg.spacing = 8;
                rhlg.childControlWidth = true;
                rhlg.childForceExpandWidth = true;
                LayoutElement rcle = rCtrlRow.gameObject.AddComponent<LayoutElement>();
                rcle.minHeight = 36;
                rcle.preferredHeight = 36;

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
                }, 38);
            }
        }

        private void CreateMusicTabPill(Transform parent, MusicTab tab, string title, Color activeColor)
        {
            RectTransform pill = NewUIObject("Tab_" + tab, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = currentMusicTab == tab;
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? activeColor : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                currentMusicTab = tab;
                ShowMusic();
            });
            AddFullText(pill, title, 13, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private void MakeCircleControl(Transform parent, string sym, float size, UnityAction click, bool isHighlighted = false)
        {
            RectTransform circle = NewUIObject("Ctrl_" + sym, parent).GetComponent<RectTransform>();
            circle.sizeDelta = new Vector2(size, size);
            LayoutElement cle = circle.gameObject.AddComponent<LayoutElement>();
            cle.minWidth = cle.preferredWidth = size;
            cle.minHeight = cle.preferredHeight = size;

            Image img = circle.gameObject.AddComponent<Image>();
            img.color = isHighlighted ? SpotifyGreen : new Color(0.22f, 0.25f, 0.30f, 1f);
            Button b = circle.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddFullText(circle, sym, Mathf.RoundToInt(size * 0.48f), TextAnchor.MiddleCenter, Color.white, true);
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
            CreateSocialTabPill(subtabs, "Perfil", false, ShowProfile);

            if (currentChatSubtab == ChatSubtab.Conversaciones)
            {
                // Barra Horizontal de Selección de Contactos
                RectTransform contactsRow = AddCard("ContactsRow", 48);
                HorizontalLayoutGroup chlg = contactsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                chlg.spacing = 6;
                chlg.childControlWidth = true;
                chlg.childForceExpandWidth = true;

                CreateContactSelectorPill(contactsRow, "Sofía");
                CreateContactSelectorPill(contactsRow, "Diego Serena");
                CreateContactSelectorPill(contactsRow, "Elena");
                CreateContactSelectorPill(contactsRow, "Don Mateo");

                // Cabecera del Contacto Activo
                RectTransform chatHeader = AddCard("ActiveChatHeader", 50);
                HorizontalLayoutGroup hhlg = chatHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
                hhlg.childAlignment = TextAnchor.MiddleLeft;
                hhlg.childControlWidth = false;
                hhlg.childForceExpandWidth = false;
                hhlg.spacing = 10;
                hhlg.padding = new RectOffset(10, 10, 6, 6);

                RectTransform avObj = NewUIObject("AvContact", chatHeader).GetComponent<RectTransform>();
                avObj.sizeDelta = new Vector2(36, 36);
                Image asImg = avObj.gameObject.AddComponent<Image>();
                ApplySprite(asImg, GetContactAvatar(activeChatContact), Color.white);
                asImg.preserveAspect = true;

                RectTransform infoCol = NewUIObject("InfoCol", chatHeader).GetComponent<RectTransform>();
                infoCol.sizeDelta = new Vector2(240, 36);
                VerticalLayoutGroup ivlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                ivlg.childAlignment = TextAnchor.MiddleLeft;
                ivlg.childControlWidth = true;
                ivlg.childControlHeight = true;
                ivlg.childForceExpandWidth = true;
                ivlg.childForceExpandHeight = false;

                AddLabel(infoCol, activeChatContact, 14, TextAnchor.MiddleLeft, DarkText, true, 20);
                AddLabel(infoCol, "● En línea · Valle de Elqui", 11, TextAnchor.MiddleLeft, EmeraldGreen, false, 16);

                // Mensajes Predeterminados del Contacto
                ShowContactDefaultGreeting(activeChatContact);

                // Mensajes de este hilo específico (Aislamiento por threadID)
                EnsureShop();
                var threadMsgs = shop != null ? shop.GetMessagesForThread(activeChatContact) : new List<PhoneChatMessage>();
                foreach (PhoneChatMessage msg in threadMsgs.TakeLast(10))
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
                    Shop?.SaveLocalMessage("¡Hola " + activeChatContact + "! Qué bueno saber de ti.", activeChatContact, out _);
                    ShowChat();
                }, SageLight);

                CreateSmallPillButton(quickRow, "🍲 ¡Menú!", () =>
                {
                    Shop?.SaveLocalMessage("¡Acabo de preparar un nuevo plato especial en la cocina!", activeChatContact, out _);
                    ShowChat();
                }, SageLight);

                CreateSmallPillButton(quickRow, "❤️ ¡Gracias!", () =>
                {
                    Shop?.SaveLocalMessage("¡Muchas gracias por visitar Villa del Chef! Siempre bienvenido/a.", activeChatContact, out _);
                    ShowChat();
                }, SageLight);

                // Barra de Escritura de Mensajes (Composer)
                RectTransform composer = AddCard("MessageComposer", 48);
                InputField input = AddInputField(composer, "Escribe un mensaje...");

                input.onEndEdit.AddListener((val) =>
                {
                    if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && !string.IsNullOrWhiteSpace(val) && Shop != null)
                    {
                        Shop.SaveLocalMessage(val, activeChatContact, out _);
                        ShowChat();
                    }
                });

                RectTransform sendBtn = NewUIObject("SendBtn", composer).GetComponent<RectTransform>();
                sendBtn.anchorMin = sendBtn.anchorMax = new Vector2(1f, 0.5f);
                sendBtn.sizeDelta = new Vector2(40, 36);
                sendBtn.anchoredPosition = new Vector2(-20, 0);
                Image sImg = sendBtn.gameObject.AddComponent<Image>();
                ApplySprite(sImg, pillActiveSprite, EmeraldGreen);
                Button sb = sendBtn.gameObject.AddComponent<Button>();
                sb.targetGraphic = sImg;
                sb.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrWhiteSpace(input.text) && Shop != null)
                    {
                        Shop.SaveLocalMessage(input.text, activeChatContact, out _);
                        ShowChat();
                    }
                });
                AddFullText(sendBtn, "➤", 16, TextAnchor.MiddleCenter, Color.white, true);
            }
            else
            {
                // Directorio de Amigos
                CreateFriendDirectoryCard("Sofía", "Decoradora y Florista", "Paseo Gabriela Mistral", avatarSofia);
                CreateFriendDirectoryCard("Diego Serena", "Crítico Gastronómico", "Avenida Las Delicias", avatarMarco);
                CreateFriendDirectoryCard("Don Mateo", "Agricultor Patrimonial", "Huerto del Valle", avatarLucas);
                CreateFriendDirectoryCard("Elena", "Historiadora de Vicuña", "Torre Bauer", avatarElena);
            }
        }

        private void CreateContactSelectorPill(Transform parent, string contact)
        {
            RectTransform pill = NewUIObject("Contact_" + contact, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = activeChatContact == contact;
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(() =>
            {
                activeChatContact = contact;
                ShowChat();
            });
            AddFullText(pill, contact, 11, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private Sprite GetContactAvatar(string contact)
        {
            if (contact == "Diego Serena") return avatarMarco;
            if (contact == "Elena") return avatarElena;
            if (contact == "Don Mateo") return avatarLucas;
            return avatarSofia;
        }

        private void ShowContactDefaultGreeting(string contact)
        {
            if (contact == "Sofía")
            {
                CreateChatBubble("¡Hola chef! Vi cómo quedó la cocina y está bellísima. ✨", true);
                CreateChatBubble("Acuérdate de descongelar las carnes si las compraste por paquete.", true);
            }
            else if (contact == "Diego Serena")
            {
                CreateChatBubble("Saludos desde Vicuña. He probado platos por todo el Valle y los tuyos prometen.", true);
                CreateChatBubble("Avísame cuando tengas la terraza lista para una crítica de 5 estrellas. ⭐", true);
            }
            else if (contact == "Don Mateo")
            {
                CreateChatBubble("¡Buenas tardes vecino! Hoy coseché choclos y tomates tiernos en Paihuano.", true);
            }
            else
            {
                CreateChatBubble("Hola querido chef. La Plaza Gabriela Mistral se llena de vida con el aroma de tus recetas.", true);
            }
        }

        private void CreateChatBubble(string text, bool incoming)
        {
            RectTransform row = AddCard(incoming ? "BubbleIn" : "BubbleOut", 52, incoming ? ScreenCreamColor : SageLight, incoming ? bubbleInSprite : bubbleOutSprite);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childForceExpandWidth = false;
            hlg.padding = new RectOffset(12, 12, 6, 6);

            Text label = AddLabel(row, text, 12, incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, DarkText, false, 40);
            label.rectTransform.sizeDelta = new Vector2(320, 40);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void CreateSocialTabPill(Transform parent, string title, bool active, UnityAction click)
        {
            RectTransform pill = NewUIObject("Subtab_" + title, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddFullText(pill, title, 13, TextAnchor.MiddleCenter, active ? Color.white : DarkText, active);
        }

        private void CreateFriendDirectoryCard(string name, string role, string location, Sprite avatar)
        {
            RectTransform card = AddCard("Friend_" + name, 64);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childForceExpandWidth = false;
            hlg.spacing = 10;
            hlg.padding = new RectOffset(10, 10, 6, 6);

            RectTransform av = NewUIObject("Avatar", card).GetComponent<RectTransform>();
            av.sizeDelta = new Vector2(44, 44);
            Image avImg = av.gameObject.AddComponent<Image>();
            ApplySprite(avImg, avatar, Color.white);
            avImg.preserveAspect = true;

            RectTransform col = NewUIObject("Col", card).GetComponent<RectTransform>();
            col.sizeDelta = new Vector2(200, 48);
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;

            AddLabel(col, name, 14, TextAnchor.MiddleLeft, DarkText, true, 22);
            AddLabel(col, role + " · " + location, 11, TextAnchor.MiddleLeft, MutedText, false, 18);

            CreateSmallPillButton(card, "💬 Chat", () =>
            {
                activeChatContact = name;
                currentChatSubtab = ChatSubtab.Conversaciones;
                ShowChat();
            }, EmeraldGreen, 34);
        }

        // =========================================================================
        // PANTALLA 6: MI PERFIL (Mockup 'Mi perfil')
        // =========================================================================
        public void ShowProfile()
        {
            BeginScreen(View.Perfil, "MI PERFIL");

            // Obtener datos reales del protagonista desde SaveManager / Friends
            string charId = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID;
            CharacterSO playerSO = !string.IsNullOrEmpty(charId) ? Resources.Load<CharacterSO>("Characters/" + charId) : null;
            string playerName = playerSO != null ? playerSO.displayName : (SaveManager.Instance?.SaveData?.playerName ?? "Chef Principal");

            RectTransform profCard = AddCard("ProfileHeroCard", 110, CardBgLight);
            HorizontalLayoutGroup hlg = profCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childForceExpandWidth = false;
            hlg.spacing = 14;
            hlg.padding = new RectOffset(14, 14, 10, 10);

            RectTransform avObj = NewUIObject("ChefAvatar", profCard).GetComponent<RectTransform>();
            avObj.sizeDelta = new Vector2(76, 76);
            Image aImg = avObj.gameObject.AddComponent<Image>();
            Sprite profSprite = (playerSO != null && playerSO.normalMovementSprites != null && playerSO.normalMovementSprites.Length > 0)
                ? playerSO.normalMovementSprites[0]
                : avatarChef;
            ApplySprite(aImg, profSprite, Color.white);
            aImg.preserveAspect = true;

            RectTransform col = NewUIObject("MetaCol", profCard).GetComponent<RectTransform>();
            col.sizeDelta = new Vector2(230, 80);
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;

            AddLabel(col, playerName, 18, TextAnchor.MiddleLeft, DarkText, true, 26);
            AddLabel(col, activeChefTitle, 12, TextAnchor.MiddleLeft, WarmAmber, true, 20);

            int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;
            AddLabel(col, $"Restaurante Nivel {level} · Vicuña, Chile", 11, TextAnchor.MiddleLeft, MutedText, false, 18);

            // Botón interactivo para alternar títulos de chef
            CreateButton("🎖️ Cambiar Título Honorífico", WarmAmber, () =>
            {
                string[] titles =
                {
                    "Chef Artesanal del Elqui",
                    "Maestro del Fuego de Vicuña",
                    "Soberano de la Casona Gastronómica",
                    "Embajador Culinario Gabriela Mistral"
                };
                int idx = Array.IndexOf(titles, activeChefTitle);
                activeChefTitle = titles[(idx + 1) % titles.Length];
                SetStatus("Nuevo título adoptado: " + activeChefTitle);
                ShowProfile();
            }, 38);

            // Accesos directos a otras aplicaciones
            CreateButton("📦 Ver Mis Pedidos en Camino", new Color(0.25f, 0.45f, 0.65f, 1f), ShowPaquetes, 40);
            CreateButton("🎵 Administrar Música del Restaurante", SpotifyGreen, ShowMusic, 40);
            CreateButton("🛒 Abastecerse en la Tienda Online", EmeraldGreen, ShowShop, 40);
        }

        // =========================================================================
        // COMPONENTES UI Y PRIMITIVAS GRÁFICAS REUTILIZABLES
        // =========================================================================
        private RectTransform AddCard(string name, float height, Color? bgColor = null, Sprite customSprite = null)
        {
            RectTransform row = NewUIObject(name, screenContent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;

            Image img = row.gameObject.AddComponent<Image>();
            ApplySprite(img, customSprite != null ? customSprite : cardSprite, bgColor ?? CardBgLight);
            return row;
        }

        private Text AddLabel(RectTransform parent, string content, int size, TextAnchor align, Color color, bool bold = false, float preferredHeight = 0)
        {
            RectTransform tr = NewUIObject("Label", parent).GetComponent<RectTransform>();
            if (preferredHeight > 0)
            {
                LayoutElement le = tr.gameObject.AddComponent<LayoutElement>();
                le.minHeight = preferredHeight;
                le.preferredHeight = preferredHeight;
            }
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

        private Text AddFullText(RectTransform parent, string content, int size, TextAnchor align, Color color, bool bold = false)
        {
            RectTransform tr = NewUIObject("FullLabel", parent).GetComponent<RectTransform>();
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

        private void AddInfoText(string text, float height)
        {
            RectTransform row = AddCard("InfoText", height);
            VerticalLayoutGroup vlg = row.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.padding = new RectOffset(10, 10, 4, 4);

            Text label = AddLabel(row, text, 12, TextAnchor.MiddleCenter, MutedText, false, height - 8);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void CreateButton(string caption, Color color, UnityAction click, float height)
        {
            RectTransform btnCard = AddCard("ActionBtn_" + caption, height);
            Image img = btnCard.GetComponent<Image>();
            ApplySprite(img, pillActiveSprite, color);
            Button b = btnCard.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddFullText(btnCard, caption, 14, TextAnchor.MiddleCenter, Color.white, true);
        }

        private void CreateSmallPillButton(Transform parent, string label, UnityAction action, Color color, float height = 34f)
        {
            RectTransform pill = NewUIObject("PillBtn_" + label, parent).GetComponent<RectTransform>();
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image img = pill.gameObject.AddComponent<Image>();
            ApplySprite(img, pillActiveSprite, color);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(action);
            AddFullText(pill, label, 12, TextAnchor.MiddleCenter, Color.white, true);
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
            Text text = AddFullText(row, "", 13, TextAnchor.MiddleLeft, DarkText);
            text.rectTransform.offsetMin = new Vector2(10, 0);
            text.rectTransform.offsetMax = new Vector2(-10, 0);

            Text hint = AddFullText(row, placeholder, 12, TextAnchor.MiddleLeft, MutedText);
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

        private static void ApplySprite(Image img, Sprite sprite, Color fallbackColor)
        {
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
        }

        private static void AnchorBottomRight(RectTransform rt, float width, float height, Vector2 anchoredPos)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(width, height);
            rt.anchoredPosition = anchoredPos;
        }

        private PhoneShopService EnsureShop()
        {
            if (shop == null) shop = GetComponent<PhoneShopService>() ?? PhoneShopService.Instance;
            return shop;
        }

        private void SetStatus(string msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            Debug.Log("[Teléfono de la Villa] " + msg);
        }
    }
}
