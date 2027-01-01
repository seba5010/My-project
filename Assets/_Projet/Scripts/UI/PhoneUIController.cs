using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using VillaDelChef.Network.Contenido;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.UI.MainMenu;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Social;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Interfaz del Teléfono de la Villa — Versión Fidelidad Canónica 3.0 HD (Basada en Mockups Oficiales).
    /// Diseñada según las especificaciones exactas de las maquetas 'Plan de Implementación' e 'Interfaz del Teléfono':
    /// 1. Acceso Rápido (HUD con pestaña cápsula de madera tallada en esquina inferior derecha, icono 3D iluminado y badge).
    /// 2. Inicio del Teléfono (Smartphone con notch elegante, barra de estado, reloj en tiempo real, 5 apps estilo squircle y banner casona).
    /// 3. Tienda Online (Catálogo por categorías con pestañas verdes activas, tarjetas de producto 2 columnas con stock y precio en monedas de oro, selector de modo de entrega inmediata  vs paquete , y compra segura).
    /// 4. Paquetes y Entregas (Seguimiento en vivo con barra de progreso, camión de entrega , aceleración express y reclamo al inventario).
    /// 5. Música: Radio Elqui es la única app de música visible (R29). Las antiguas pestañas de Spotify y YouTube Music quedaron desactivadas: ver IDEA_MUSICA_REACCIONES_CLIENTES.md.
    /// 6. Chat Social (Subtabs Conversaciones / Amigos / Perfil, contactos con avatares y badges rojos, burbujas de diálogo verdes/crema con sombras y respuestas rápidas).
    /// 7. Mi Perfil (Avatar del protagonista real, título honorífico de chef, saldo y nivel).
    /// </summary>
    public sealed partial class PhoneUIController : MonoBehaviour
    {
        public static PhoneUIController Instance
        {
            get
            {
                if (active == null)
                {
                    active = UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
                }
                return active;
            }
        }

        public enum View { Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil, Carta, CartaDetalle, Carrito, CarritoResultado, Mensajes, Recetario, RecetaPagina, RecetarioLaboratorio, Misiones, Multijugador, Mapa, Milagros, MiDia, Personal, Album, Ajustes, Expansiones, Banco, TarjetaPedir, TarjetaCuotas, Boletas, Boleta, Amigos, AmigoPerfil, Conversacion, Bloqueados, Taxi, Novedades }
        public enum ShopCategory { Todos = 0, Verduras = 1, Carnes = 2, Despensa = 3, Condimentos = 4, Procesados = 5, Semillas = 6, Decoracion = 7 }
        public enum ChatSubtab { Conversaciones, Amigos }

        private static PhoneUIController active;
        private PhoneShopService shop;
        private PhoneShopService Shop => EnsureShop();

        // Canvas y Estructura Principal
        private Canvas phoneCanvas;
        private RectTransform panel;
        private CanvasGroup panelGroup;
        private RectTransform phoneTab;
        private RectTransform mapTab;
        private RectTransform screenContent;
        private Text heading;
        private Text phoneTabText;
        private Text phoneTabBadgeText;
        private GameObject phoneTabBadgeObj;
        private Text statusBarClock;
        private (int hour, int minute, bool local) lastClock;
        private int lastCoins;
        private float lastStars;
        private string clockLabel, coinsLabel, starsLabel;
        private Text statusBarPhaseText;
        private Text statusBarGoldText;
        private Text statusBarStarsText;
        private Text statusToast;
        private float toastRemaining;
        private ScrollRect contentScroll;
        private CanvasGroup contentGroup;
        private bool pendingScreenLayout;
        private bool resetScreenScroll;
        private bool scrollScreenToBottom;
        private float screenFade;
        private float revealProgress;
        private Rect lastSafeArea;
        private Vector2Int lastScreenSize;
        private float lastCanvasScale;
        private readonly List<Action<long>> parcelRefreshers = new List<Action<long>>();
        private bool rebuildParcels;

        // Vistas y Navegación
        private View currentView = View.Inicio;
        private ShopCategory currentCategory = ShopCategory.Todos;
        private PhoneDeliveryMode currentDeliveryMode = PhoneDeliveryMode.Directo;
        // Carrito (M4 del Manual del Teléfono): última compra confirmada, para la boleta de resultado.
        private readonly List<PhoneShopOrder> lastCheckoutOrders = new List<PhoneShopOrder>();
        private int lastCheckoutTotal;
        private PhoneDeliveryMode lastCheckoutMode = PhoneDeliveryMode.Directo;
        private float purchaseLockUntil;
        private float checkoutLockUntil;
        private RecipeCategory? currentDishCategory;
        private ChatSubtab currentChatSubtab = ChatSubtab.Conversaciones;
        private string activeChatContact = "Sofía";
        private string activeChefTitle = "Chef Artesanal de la Casona";
        private static readonly string[] ChefPrestigeTitles =
        {
            "Chef Artesanal de la Casona",
            "Maestro del Fuego de la Casona",
            "Soberano de la Casona Gastronómica",
            "Embajador Culinario Gabriela Mistral",
            "Guardián de Tradiciones Culinarias"
        };

        // Parámetros de Estado
        private IngredientSO selectedItem;
        private int quantity = 1;
        private bool opened;
        private float refreshTimer;

        // Dimensiones Canónicas del Smartphone (Proporción Óptima de Pantalla Completa Móvil)
        public const float PanelWidth = 480f;
        public const float PanelHeight = 960f;
        // En el celular el teléfono del juego es más corto y se dibuja más grande: el contenido se desplaza y se puede leer.
        private const float MobilePanelHeight = 640f;

        // Botón del teléfono en el HUD. Al abrirse, el teléfono sale desde detrás de su placa.
        public const float TabWidth = 113f;
        public const float TabHeight = 132f;
        public const float TabBottom = 18f;
        private float openOffset = -24f;
        private float bottomOffset = 110f;

        // Fuentes Vectoriales y Recursos Visuales
        private Font uiFont;
        private Font titleFont;
        private Sprite phoneChassis;
        private Sprite hudTabSprite;
        private Sprite cardSprite;
        private Sprite buttonSurface;
        private RectTransform closeButton;
        private GameObject shopShade;
        private Sprite bubbleInSprite;
        private Sprite bubbleOutSprite;
        private Sprite homeBannerSprite;
        private Sprite albumCafeSprite;
        private Sprite radioLogo;

        // Sprites de Iconos de Apps (Alta Resolución 128x128)
        private Sprite iconShop;
        private Sprite iconParcels;
        private Sprite iconMusic;
        private Sprite iconChat;
        private Sprite iconProfile;
        private Sprite iconMessages;

        // Sprites de Avatares Oficiales de Personajes y NPCs
        private Sprite avatarSofia;
        private Sprite avatarDiegoSerena;
        private Sprite avatarMarco; // Alias compatible hacia Diego Serena
        private Sprite avatarElena;
        private Sprite avatarLucas;
        private Sprite avatarBruno;
        private Sprite avatarAmelia;
        private Sprite avatarMarina;
        private Sprite avatarTomas;
        private Sprite avatarChef;

        // Paleta Cromática Canónica (Mockup Oficial 'Villa del Chef')
        private static readonly Color PhoneBezelColor = new Color(0.10f, 0.12f, 0.15f, 1f);
        private static readonly Color ScreenCreamColor = new Color(0.98f, 0.965f, 0.94f, 1f);
        private static readonly Color CardBgLight = new Color(1f, 1f, 1f, 0.98f);
        private static readonly Color EmeraldGreen = new Color(0.08f, 0.43f, 0.24f, 1f);
        private static readonly Color EmeraldGreenHover = new Color(0.11f, 0.51f, 0.29f, 1f);
        private static readonly Color SageLight = new Color(0.86f, 0.96f, 0.88f, 1f);
        private static readonly Color WarmAmber = new Color(0.92f, 0.62f, 0.18f, 1f);
        private static readonly Color GoldenTitle = new Color(0.48f, 0.28f, 0.09f, 1f);
        private static readonly Color DarkText = new Color(0.16f, 0.14f, 0.13f, 1f);
        private static readonly Color MutedText = new Color(0.34f, 0.32f, 0.29f, 1f);
        private static readonly Color RadioElquiGreen = new Color(0.12f, 0.84f, 0.38f, 1f);
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md
        private static readonly Color SpotifyDark = new Color(0.08f, 0.09f, 0.11f, 1f);
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "00_Boot" || scene.name == "01_MainMenu") return;
            if (active != null && active.phoneCanvas != null && active.phoneTab != null) return;

            if (scene.name.StartsWith("02_Restaurant") || scene.name == "Restaurant" || VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(scene.name) || UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include) != null)
            {
                EnsureInstalled();
            }
        }

        /// <summary>
        /// Asegura que exista una instancia activa de PhoneUIController y que su interfaz esté construida.
        /// Llamado automáticamente por HUDController y hooks de escena para garantizar la presencia
        /// de la pestaña del teléfono en todas las escenas jugables con HUD.
        /// </summary>
        public static PhoneUIController EnsureInstalled()
        {
            PhoneUIController current = Instance;
            if (current != null)
            {
                current.EnsureUIBuilt();
                if (current.phoneTab != null)
                {
                    current.phoneTab.gameObject.SetActive(!current.IsBuildModeBlocked);
                }
                if (current.mapTab != null)
                {
                    current.mapTab.gameObject.SetActive(!current.IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
                }
                return current;
            }

            PhoneUIController existing = UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (existing != null)
            {
                active = existing;
                existing.gameObject.SetActive(true);
                existing.EnsureUIBuilt();
                if (existing.phoneTab != null)
                {
                    existing.phoneTab.gameObject.SetActive(!existing.IsBuildModeBlocked);
                }
                if (existing.mapTab != null)
                {
                    existing.mapTab.gameObject.SetActive(!existing.IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
                }
                return existing;
            }

            CustomRadioManager.EnsurePersistentInstance();
            GameObject go = new GameObject("VillaPhone_Runtime");
            go.AddComponent<PhoneShopService>();
            var controller = go.AddComponent<PhoneUIController>();
            controller.EnsureUIBuilt();
            if (controller.phoneTab != null)
            {
                controller.phoneTab.gameObject.SetActive(!controller.IsBuildModeBlocked);
            }
            if (controller.mapTab != null)
            {
                controller.mapTab.gameObject.SetActive(!controller.IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
            }
            return controller;
        }

        private void Awake()
        {
            if (active != null && active != this) { Destroy(gameObject); return; }
            active = this;
            shop = GetComponent<PhoneShopService>();
            if (CustomRadioManager.Instance == null && GetComponent<CustomRadioManager>() == null)
            {
                CustomRadioManager.EnsurePersistentInstance();
            }
            else if (UnifiedMusicHub.Instance == null && GetComponent<UnifiedMusicHub>() == null)
            {
                CustomRadioManager.EnsurePersistentInstance();
            }

            LoadResources();
            BuildUI();
            ApplySafeArea();
            if (IsBuildModeBlocked)
            {
                HandleBuildModeToggled(true);
            }
        }

        private bool isBuildModeActive = false;
        public bool IsBuildModeBlocked => isBuildModeActive || (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode);

        private void Start()
        {
            if (IsBuildModeBlocked)
            {
                HandleBuildModeToggled(true);
            }
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnClockTick += HandleClockTick;
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
            GameEvents.OnCoinsChanged -= HandleGoldChanged;
            GameEvents.OnCoinsChanged += HandleGoldChanged;
            GameEvents.OnReputationChanged -= HandleReputationChanged;
            GameEvents.OnReputationChanged += HandleReputationChanged;
            GameEvents.OnLevelUp -= HandleNivelSubido;
            GameEvents.OnLevelUp += HandleNivelSubido;
            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            QuestManager.OnQuestsChanged += HandleQuestsChanged;
            if (IsBuildModeBlocked)
            {
                HandleBuildModeToggled(true);
            }
        }

        private void OnDisable()
        {
            EscapeRouter.Unregister(this);
            if (opened) ForceClosePhone();
            if (shopShade != null) shopShade.SetActive(false);
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnCoinsChanged -= HandleGoldChanged;
            GameEvents.OnReputationChanged -= HandleReputationChanged;
            GameEvents.OnLevelUp -= HandleNivelSubido;
            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            DisconnectMusicHub();
            DesuscribirEventosSociales();
            LimpiarFocoConversacionSocial();
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
        }

        /// <summary>La ciudad y el multijugador se abren por nivel: se actualiza sin reiniciar.</summary>
        private void HandleNivelSubido(int nivel)
        {
            if (mapTab != null) mapTab.gameObject.SetActive(!IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
            if (currentView != View.Mapa && currentView != View.Misiones && currentView != View.Multijugador) return;
            // Cerrado: basta con volver al inicio, que se arma de nuevo al abrir.
            if (!opened) currentView = View.Inicio;
            else if (currentView == View.Mapa) ShowMapa();
            else if (currentView == View.Misiones) ShowMissions();
            else ShowMultijugador();
        }

        private void HandleQuestsChanged()
        {
            RefreshBadge();
        }

        private void HandleBuildModeToggled(bool isBuildMode)
        {
            isBuildModeActive = isBuildMode;
            if (isBuildMode)
            {
                if (opened) ForceClosePhone();
                if (phoneTab != null) phoneTab.gameObject.SetActive(false);
                if (mapTab != null) mapTab.gameObject.SetActive(false);
                if (phoneCanvas != null)
                {
                    var cg = phoneCanvas.GetComponent<CanvasGroup>();
                    if (cg == null) cg = phoneCanvas.gameObject.AddComponent<CanvasGroup>();
                    cg.blocksRaycasts = false;
                    cg.interactable = false;
                }
            }
            else
            {
                if (phoneTab != null) phoneTab.gameObject.SetActive(true);
                if (mapTab != null) mapTab.gameObject.SetActive(VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
                if (phoneCanvas != null)
                {
                    var cg = phoneCanvas.GetComponent<CanvasGroup>();
                    if (cg != null)
                    {
                        cg.blocksRaycasts = true;
                        cg.interactable = true;
                    }
                }
            }
        }

        public void ForceClosePhone()
        {
            EscapeRouter.Unregister(this);
            LimpiarFocoConversacionSocial();
            CancelarRestauracionFocoSocial();
            ResetearEstadoTaxi();
            ResetMapExpanded();
            opened = false;
            revealProgress = 0f;
            screenFade = 0f;
            if (contentGroup != null) contentGroup.alpha = 0f;
            ApplyPhoneReveal();
            if (panel != null) panel.gameObject.SetActive(false);
        }

        private void HandleBackButtonClose()
        {
            if (!opened) return;
            if (AlbumUI.IsVisible)
            {
                EscapeRouter.Register(this, HandleBackButtonClose);
                return;
            }
            NavigateBack();
            if (opened)
            {
                EscapeRouter.Register(this, HandleBackButtonClose);
            }
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            RefreshClockDisplay(hour, minute);
        }

        private void HandleGoldChanged(int newGold)
        {
            RefreshStatusBar();
        }

        private void HandleReputationChanged(int newReputation)
        {
            RefreshStatusBar();
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            DisconnectMusicHub();
            DesuscribirEventosSociales();
            LimpiarFocoConversacionSocial();
            LiberarImagenesNovedades();
            if (active == this) active = null;
            if (phoneCanvas != null) RemoveUIObject(phoneCanvas.gameObject);
            if (buttonSurface != null)
            {
                Texture2D texture = buttonSurface.texture;
                if (Application.isPlaying) { Destroy(buttonSurface); Destroy(texture); }
                else { DestroyImmediate(buttonSurface); DestroyImmediate(texture); }
            }
        }

        private static Sprite LoadSprite(string resourcePath)
        {
            return string.IsNullOrEmpty(resourcePath) ? null : Resources.Load<Sprite>(resourcePath);
        }

        private void LoadResources()
        {
            uiFont = UIFontHelper.GetModernFont();
            titleFont = UIFontHelper.GetCozyFont();

            phoneChassis = Resources.Load<Sprite>("UI/Phone/phone_chassis_frame");
            hudTabSprite = (Resources.Load<Sprite>("UI/Phone/phone_hud_boton") is var spriteRef && spriteRef != null ? spriteRef
                           : Resources.Load<Sprite>("UI/Phone/phone_hud_tab"));
            cardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            bubbleInSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
            bubbleOutSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_out_9slice");
            homeBannerSprite = Resources.Load<Sprite>("UI/Phone/phone_home_banner");
            albumCafeSprite = Resources.Load<Sprite>("UI/Phone/phone_album_cafe");
            radioLogo = Resources.Load<Sprite>("UI/Phone/icon_retro_radio");

            iconShop = Resources.Load<Sprite>("UI/Phone/icon_app_shop");
            iconParcels = Resources.Load<Sprite>("UI/Phone/icon_app_parcels");
            iconMusic = Resources.Load<Sprite>("UI/Phone/icon_retro_radio");
            iconChat = Resources.Load<Sprite>("UI/Phone/icon_app_chat");
            iconProfile = Resources.Load<Sprite>("UI/Phone/icon_app_profile");
            iconMessages = Resources.Load<Sprite>("UI/Phone/icon_app_messages");
            LoadRecipeBookResources();
            LoadMissionsResources();
            LoadMilagrosResources();

            avatarSofia = (Resources.Load<Sprite>("UI/Phone/avatar_sofia") is var spriteRef2 && spriteRef2 != null ? spriteRef2 : Resources.Load<Sprite>("UI/Phone/Avatars/sofia"));
            avatarDiegoSerena = (Resources.Load<Sprite>("UI/Phone/avatar_diego_serena") is var spriteRef3 && spriteRef3 != null ? spriteRef3 : Resources.Load<Sprite>("UI/Phone/Avatars/diego_serena"));
            avatarMarco = avatarDiegoSerena;
            avatarElena = (Resources.Load<Sprite>("UI/Phone/avatar_elena") is var spriteRef4 && spriteRef4 != null ? spriteRef4 : Resources.Load<Sprite>("UI/Phone/Avatars/elena"));
            avatarLucas = (Resources.Load<Sprite>("UI/Phone/avatar_lucas") is var spriteRef5 && spriteRef5 != null ? spriteRef5 : Resources.Load<Sprite>("UI/Phone/Avatars/lucas"));
            avatarBruno = (Resources.Load<Sprite>("UI/Phone/avatar_bruno") is var spriteRef6 && spriteRef6 != null ? spriteRef6 : Resources.Load<Sprite>("UI/Phone/Avatars/bruno"));
            avatarAmelia = (Resources.Load<Sprite>("UI/Phone/avatar_amelia") is var spriteRef7 && spriteRef7 != null ? spriteRef7 : Resources.Load<Sprite>("UI/Phone/Avatars/amelia"));
            avatarMarina = (Resources.Load<Sprite>("UI/Phone/avatar_marina") is var spriteRef8 && spriteRef8 != null ? spriteRef8 : Resources.Load<Sprite>("UI/Phone/Avatars/marina"));
            avatarTomas = (Resources.Load<Sprite>("UI/Phone/avatar_tomas") is var spriteRef9 && spriteRef9 != null ? spriteRef9 : Resources.Load<Sprite>("UI/Phone/Avatars/tomas"));
            avatarChef = GetCurrentPlayerAvatarSprite();
        }

        /// <summary>
        /// Resuelve dinámicamente el avatar del chef según el personaje elegido por el jugador en SaveData.
        /// El avatar del chef nunca es fijo; se adapta al protagonista seleccionado.
        /// </summary>
        public Sprite GetCurrentPlayerAvatarSprite()
        {
            string charId = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.selectedPlayerCharacterID : null);
            if (!string.IsNullOrEmpty(charId))
            {
                Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(charId);
                if (portrait != null) return portrait;

                CharacterSO playerSO = Resources.Load<CharacterSO>("Characters/" + charId);
                if (playerSO != null)
                {
                    CharacterOutfit currentOutfit = (SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null ? saveManagerRef2.SaveData?.selectedChefOutfit : (CharacterOutfit?)null) ?? CharacterOutfit.ChefBlack;
                    if (currentOutfit == CharacterOutfit.ChefBlack && playerSO.blackChefPreview != null)
                        return playerSO.blackChefPreview;
                    if (currentOutfit == CharacterOutfit.ChefWhite && playerSO.whiteChefPreview != null)
                        return playerSO.whiteChefPreview;
                    if (playerSO.portrait != null)
                        return playerSO.portrait;
                    if (playerSO.normalPreview != null)
                        return playerSO.normalPreview;
                }

                string norm = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(charId);
                Sprite res = (Resources.Load<Sprite>("UI/Phone/Avatars/" + norm) is var spriteRef && spriteRef != null ? spriteRef
                          : Resources.Load<Sprite>("UI/Phone/avatar_" + norm));
                if (res != null) return res;
            }

            return (Resources.Load<Sprite>("UI/Phone/avatar_chef") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                : Resources.Load<Sprite>("UI/Phone/Avatars/alex"));
        }

        private void ApplySafeArea()
        {
            if (panel == null || phoneTab == null) return;
            Canvas c = phoneCanvas != null ? phoneCanvas : panel.GetComponentInParent<Canvas>();
            float scale = c != null && c.scaleFactor > 0 ? c.scaleFactor : 1f;
            Rect safe = Screen.safeArea;
            float right = Mathf.Max(0, Screen.width - safe.xMax) / scale;
            float bottom = Mathf.Max(0, safe.yMin) / scale;
            // Fit the entire chassis within the safe area in canvas units.
            float availableWidth = Mathf.Max(1f, safe.width / scale - 48f);
            float tabFit = Mathf.Clamp(availableWidth / 215f, 0.7f, 1f);
            bool movil = MobileTouchControlsUI.IsMobilePlatform();
            bool expandedMap = _mapExpanded && opened && currentView == View.Mapa;
            float phoneBottom = movil ? 12f : 110f;
            float panelWidth = expandedMap ? 960f : PanelWidth;
            float panelHeight = expandedMap ? 640f : (movil ? MobilePanelHeight : PanelHeight);
            panel.sizeDelta = new Vector2(panelWidth, panelHeight);
            float sideMargin = expandedMap ? 24f : 48f;
            float availableWidthPanel = Mathf.Max(1f, safe.width / scale - sideMargin);
            float availableHeight = Mathf.Max(1f, safe.height / scale - phoneBottom - (movil ? 12f : 24f));
            float fit = Mathf.Min(movil && !expandedMap ? 2f : 1f, Mathf.Min(availableWidthPanel / panelWidth, availableHeight / panelHeight));
            panel.localScale = new Vector3(fit, fit, 1f);
            openOffset = (expandedMap ? -12f : -24f) - right;
            bottomOffset = (expandedMap ? Mathf.Max(8f, bottom) : phoneBottom + bottom);
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastCanvasScale = scale;
            ApplyPhoneReveal();
            phoneTab.anchoredPosition = new Vector2(-24f - right, TabBottom + bottom);
            phoneTab.localScale = new Vector3(tabFit, tabFit, 1f);
            // Mantener la cápsula visible intacta incluso al reducirla por el área segura.
            EnsureTouchHeight(phoneTab.GetComponent<Image>(), phoneTab.rect.height * tabFit, tabFit);
            var tabJuice = phoneTab.GetComponent<VillaDelChef.UI.MainMenu.JuicyButton>();
            if (tabJuice != null) tabJuice.SetBaseScale(phoneTab.localScale);
            if (mapTab != null)
            {
                bool isMobile = MobileTouchControlsUI.IsMobilePlatform();
                float mapX = isMobile ? -24f - TabWidth - 12f - right : -24f - right;
                float mapY = TabBottom + (isMobile ? 0f : TabHeight * tabFit + 8f) + bottom;
                mapTab.anchoredPosition = new Vector2(mapX, mapY);
                mapTab.localScale = new Vector3(tabFit, tabFit, 1f);
                EnsureTouchHeight(mapTab.GetComponent<Image>(), mapTab.rect.height * tabFit, tabFit);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (panel != null && phoneTab != null) ApplySafeArea();
        }

        private float _lastAppliedReveal = float.NaN;
        private bool _lastAppliedOpened;
        private View _lastAppliedShadeView = (View)(-1);
        private bool _lastAppliedPanelActive;
        private float _clockRefreshTimer;
        private DayPhase? _lastStatusBarPhase;

        private void Update()
        {
            if (panel == null) return;

            EnsurePhoneTabVisibleSelfHeal();

            bool safeAreaChanged = lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height ||
                (phoneCanvas != null && !Mathf.Approximately(lastCanvasScale, phoneCanvas.scaleFactor));
            if (safeAreaChanged)
                ApplySafeArea();
            revealProgress = Mathf.MoveTowards(revealProgress, opened ? 1f : 0f,
                Time.unscaledDeltaTime / (opened ? 0.28f : 0.20f));
            bool panelActive = panel.gameObject.activeInHierarchy;
            if (safeAreaChanged || opened != _lastAppliedOpened || !Mathf.Approximately(revealProgress, _lastAppliedReveal) ||
                (shopShade != null && (_lastAppliedShadeView != currentView || _lastAppliedPanelActive != panelActive)))
            {
                ApplyPhoneReveal();
            }
            if (contentGroup != null && opened && screenFade < 1f)
            {
                screenFade = Mathf.MoveTowards(screenFade, 1f, Time.unscaledDeltaTime / 0.16f);
                contentGroup.alpha = Mathf.SmoothStep(0f, 1f, screenFade);
            }
            if (toastRemaining > 0f)
            {
                toastRemaining -= Time.unscaledDeltaTime;
                if (toastRemaining <= 0f && statusToast != null) statusToast.transform.parent.gameObject.SetActive(false);
            }

            bool textInputFocused = UIInputFocusGuard.IsTextInputFocused;
            if (!textInputFocused && !IsBuildModeBlocked && !PauseMenuUI.IsPaused && Input.GetKeyDown(KeyCode.P)) TogglePhone();
            if (!textInputFocused && !IsBuildModeBlocked && !PauseMenuUI.IsPaused
                && !VillaDelChef.UI.Multiplayer.Junta3UI.Abierta
                && !VillaDelChef.UI.Pool.PoolUI.Abierta
                && Input.GetKeyDown(KeyCode.Tab))
            {
                TogglePhone();
            }
            if (VillaDelChef.Characters.PlayerController.Instance == null &&
                UIInputFocusGuard.IsGamepadNorthPressed() &&
                !textInputFocused &&
                !IsBuildModeBlocked &&
                !UIInputFocusGuard.KitchenBlocksInput &&
                !UIInputFocusGuard.IsModalBlockingWorld &&
                Time.timeScale > 0f)
            {
                TogglePhone();
            }
            if (opened && !AlbumUI.IsVisible && !PauseMenuUI.IsPaused)
            {
                UIInputFocusGuard.EnsureModalSelection(panel.gameObject);
                UIInputFocusGuard.HandleDpadNavigation(panel.gameObject);
                if (EscapeRouter.TryConsume(EscapePriority.Phone, EscapeRouter.IsBackOrEscapePressedThisFrame()))
                {
                    NavigateBack();
                }
            }

            if (opened)
            {
                _clockRefreshTimer += Time.unscaledDeltaTime;
                if (_clockRefreshTimer >= 0.25f)
                {
                    _clockRefreshTimer = 0f;
                    RefreshClockDisplay();
                }
            }

            refreshTimer += Time.unscaledDeltaTime;
            if (refreshTimer >= 1f)
            {
                refreshTimer = 0f;
                RefreshBadge();
                if (opened && currentView == View.Paquetes)
                {
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    foreach (Action<long> refresh in parcelRefreshers) refresh(now);
                    if (rebuildParcels)
                    {
                        rebuildParcels = false;
                        ShowPaquetes();
                    }
                }
                if (!opened) RefreshClockDisplay();
            }
        }

        /// <summary>
        /// Sincroniza inmediatamente la barra de estado con el reloj del mundo.
        /// La auditoría y los cambios de hora no deben esperar al refresco periódico.
        /// </summary>
        public void RefreshClockDisplay(int? hour = null, int? minute = null)
        {
            if (statusBarClock != null)
            {
                var world = WorldClockManager.Instance;
                bool explicitTime = hour.HasValue && minute.HasValue;
                bool local = !explicitTime && world == null;
                var now = local ? DateTime.Now : default;
                int h = explicitTime ? hour.Value : local ? now.Hour : world.CurrentHour;
                int m = explicitTime ? minute.Value : local ? now.Minute : world.CurrentMinute;
                if (clockLabel == null || lastClock != (h, m, local))
                {
                    lastClock = (h, m, local);
                    clockLabel = local ? now.ToString("HH:mm") : $"{h:D2}:{m:D2}";
                }
                if (statusBarClock.text != clockLabel) statusBarClock.text = clockLabel;
            }

            RefreshStatusBarDetails(hour, minute);
        }

        /// <summary>
        /// Actualiza la barra de estado superior con hora del juego, fase (sol/atardecer/luna),
        /// oro disponible y estrellas del restaurante (VDC-PH-03).
        /// </summary>
        public void RefreshStatusBar(int? hour = null, int? minute = null)
        {
            RefreshClockDisplay(hour, minute);
        }

        private void RefreshStatusBarDetails(int? hour = null, int? minute = null)
        {
            float currentHour = hour.HasValue
                ? hour.Value + (minute.GetValueOrDefault() / 60f)
                : DayPhaseSchedule.GetCurrentHour();
            DayPhase phase = DayPhaseSchedule.GetPhase(currentHour);

            if (statusBarPhaseText != null && (!_lastStatusBarPhase.HasValue || _lastStatusBarPhase.Value != phase))
            {
                _lastStatusBarPhase = phase;
                statusBarPhaseText.text = GetDayPhaseIconSymbol(phase);
                statusBarPhaseText.color = GetDayPhaseColor(phase);
            }

            if (statusBarGoldText != null)
            {
                int coins = EconomyManager.Instance != null
                    ? EconomyManager.Instance.Coins
                    : ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.coins : (int?)null) ?? 0);
                if (coinsLabel == null || coins != lastCoins)
                {
                    lastCoins = coins;
                    coinsLabel = ChileanCurrency.Format(coins);
                }
                if (statusBarGoldText.text != coinsLabel) statusBarGoldText.text = coinsLabel;
            }

            if (statusBarStarsText != null)
            {
                float stars = ReputationMilestones.ReadCurrentStars();
                if (starsLabel == null || stars != lastStars)
                {
                    lastStars = stars;
                    starsLabel = $"★ {stars:0.0}";
                }
                if (statusBarStarsText.text != starsLabel) statusBarStarsText.text = starsLabel;
            }
        }

        public static string GetDayPhaseIconSymbol(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Dawn:
                case DayPhase.Day:
                    return "☀";
                case DayPhase.Sunset:
                    return "◑";
                case DayPhase.Night:
                case DayPhase.DeepNight:
                default:
                    return "☾";
            }
        }

        public static string GetDayPhaseDisplayName(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Dawn:
                    return "Mañana";
                case DayPhase.Day:
                    return "Sol";
                case DayPhase.Sunset:
                    return "Atardecer";
                case DayPhase.Night:
                case DayPhase.DeepNight:
                default:
                    return "Luna";
            }
        }

        private static Color GetDayPhaseColor(DayPhase phase)
        {
            switch (phase)
            {
                case DayPhase.Dawn:
                case DayPhase.Day:
                    return new Color(0.84f, 0.56f, 0.08f, 1f);
                case DayPhase.Sunset:
                    return new Color(0.82f, 0.36f, 0.14f, 1f);
                case DayPhase.Night:
                case DayPhase.DeepNight:
                default:
                    return new Color(0.24f, 0.30f, 0.56f, 1f);
            }
        }

        /// <summary>
        /// Construye la línea de clima, estación y evento activo del Valle de Elqui
        /// consultando SeasonManager cuando existe (VDC-PH-03).
        /// </summary>
        public static string BuildClimateSeasonLine(SeasonManager seasonMgr = null, DayPhase? phaseOverride = null)
        {
            SeasonManager mgr = seasonMgr != null ? seasonMgr : SeasonManager.Instance;
            DayPhase phase = phaseOverride ?? DayPhaseSchedule.GetPhase(DayPhaseSchedule.GetCurrentHour());
            string phaseWeather = phase == DayPhase.Sunset
                ? "Atardecer cálido"
                : (phase == DayPhase.Night || phase == DayPhase.DeepNight)
                    ? "Noche estrellada"
                    : "Cielo despejado";

            if (mgr != null && mgr.CurrentSeason != null)
            {
                string seasonName = !string.IsNullOrEmpty(mgr.CurrentSeason.seasonName)
                    ? mgr.CurrentSeason.seasonName
                    : mgr.CurrentSeason.seasonID;

                string activeEventName = null;
                IReadOnlyList<SeasonalEvent> events = mgr.ActiveEvents;
                if (events != null)
                {
                    for (int i = 0; i < events.Count; i++)
                    {
                        if (events[i] != null && !string.IsNullOrEmpty(events[i].eventName))
                        {
                            activeEventName = events[i].eventName;
                            break;
                        }
                    }
                }

                if (!string.IsNullOrEmpty(activeEventName))
                {
                    return $"{seasonName} · {phaseWeather} · {activeEventName}";
                }

                return $"{seasonName} · {phaseWeather}";
            }

            return $"Tu restaurante · {phaseWeather}";
        }

        public static int GetUnreadMessagesCount(VillaDelChef.Narrative.VillageMessageService service = null)
        {
            VillaDelChef.Narrative.VillageMessageService svc = service != null ? service : VillaDelChef.Narrative.VillageMessageService.Instance;
            if (svc == null) return 0;

            List<VillaDelChef.Narrative.VillageMessage> messages = svc.GetMessagesForPhone();
            if (messages == null || messages.Count == 0) return 0;

            int unread = 0;
            for (int i = 0; i < messages.Count; i++)
            {
                if (!messages[i].isRead) unread++;
            }
            return unread;
        }

        private static Sprite LoadAppIcon(string appId, Sprite fallback)
        {
            if (string.IsNullOrEmpty(appId)) return fallback;
            return (LoadSprite("UI/Phone/icon_app_" + appId) is var spriteRef && spriteRef != null ? spriteRef : fallback);
        }

        private float nextPhoneTabHealCheck;
        private bool phoneTabHealLogged;

        /// <summary>
        /// Auto-reparación (partida del dueño 2026-12-24): la pestaña del teléfono desapareció tras
        /// abrir y cerrar Misiones. Fuera del modo construcción la pestaña debe estar siempre visible;
        /// si algo la apaga se restaura y se deja constancia en el log para hallar la causa.
        /// </summary>
        internal bool EnsurePhoneTabVisibleSelfHeal(bool force = false)
        {
            if (!force)
            {
                if (Time.unscaledTime < nextPhoneTabHealCheck) return false;
                nextPhoneTabHealCheck = Time.unscaledTime + 0.5f;
            }
            if (phoneTab == null || phoneCanvas == null || IsBuildModeBlocked) return false;

            var reasons = new System.Text.StringBuilder();
            if (!phoneCanvas.gameObject.activeSelf) { phoneCanvas.gameObject.SetActive(true); reasons.Append(" canvasInactivo"); }
            if (!phoneCanvas.enabled) { phoneCanvas.enabled = true; reasons.Append(" canvasDeshabilitado"); }
            if (!phoneTab.gameObject.activeSelf) { phoneTab.gameObject.SetActive(true); reasons.Append(" pestañaInactiva"); }
            if (phoneTab.localScale.x < 0.5f || phoneTab.localScale.y < 0.5f) { phoneTab.localScale = Vector3.one; reasons.Append(" escalaColapsada"); }
            var tabGroup = phoneTab.GetComponent<CanvasGroup>();
            if (tabGroup != null && tabGroup.alpha < 0.5f) { tabGroup.alpha = 1f; tabGroup.blocksRaycasts = true; tabGroup.interactable = true; reasons.Append(" alphaCero"); }
            var tabImage = phoneTab.GetComponent<Image>();
            if (tabImage != null && !tabImage.enabled) { tabImage.enabled = true; reasons.Append(" imagenApagada"); }

            if (reasons.Length == 0) return false;
            if (!phoneTabHealLogged)
            {
                phoneTabHealLogged = true;
                Debug.LogWarning($"[PhoneUIController] Pestaña del teléfono restaurada:{reasons} (vista={currentView}, abierto={opened}).");
            }
            return true;
        }

        private void ApplyPhoneReveal()
        {
            if (panel == null || panelGroup == null) return;
            _lastAppliedReveal = revealProgress;
            _lastAppliedOpened = opened;
            _lastAppliedShadeView = currentView;
            _lastAppliedPanelActive = panel.gameObject.activeInHierarchy;
            float eased = Mathf.SmoothStep(0f, 1f, revealProgress);
            float closedX = (panel != null ? panel.sizeDelta.x : PanelWidth) * panel.localScale.x + 48f;
            panel.anchoredPosition = new Vector2(Mathf.Lerp(closedX, openOffset, eased), bottomOffset);
            panelGroup.alpha = eased;
            panelGroup.blocksRaycasts = opened && revealProgress >= 0.85f;
            panelGroup.interactable = panelGroup.blocksRaycasts;
            if (shopShade != null)
            {
                bool showShade = currentView == View.Tienda && panelGroup.blocksRaycasts && panel.gameObject.activeInHierarchy;
                if (shopShade.activeSelf != showShade) shopShade.SetActive(showShade);
            }
            if (!opened && revealProgress <= 0f) panel.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (panel == null || !panel.gameObject.activeInHierarchy) return;
            if (pendingScreenLayout && screenContent != null)
            {
                pendingScreenLayout = false;
                if (currentView == View.Carta)
                {
                    LayoutRebuilder.ForceRebuildLayoutImmediate(screenContent);
                    FitDishMenuCards();
                }
                else
                {
                    LayoutRebuilder.MarkLayoutForRebuild(screenContent);
                }
                foreach (LayoutElement element in screenContent.GetComponentsInChildren<LayoutElement>())
                {
                    var vertical = element.transform.parent.GetComponent<VerticalLayoutGroup>();
                    var horizontal = element.transform.parent.GetComponent<HorizontalLayoutGroup>();
                    if ((vertical != null && !vertical.childControlHeight) || (horizontal != null && !horizontal.childControlHeight))
                    {
                        var rect = element.transform as RectTransform;
                        rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,
                            Mathf.Max(element.minHeight, LayoutUtility.GetPreferredHeight(rect)));
                    }
                }
                LayoutRebuilder.ForceRebuildLayoutImmediate(screenContent);
                if (contentScroll != null)
                {
                    contentScroll.StopMovement();
                    if (scrollScreenToBottom) contentScroll.verticalNormalizedPosition = 0f;
                    else if (resetScreenScroll) contentScroll.verticalNormalizedPosition = 1f;
                }
                resetScreenScroll = false;
                scrollScreenToBottom = false;
            }
            ActualizarFocoSocialEnLateUpdate();
        }

        public void EnsureUIBuilt()
        {
            LoadResources();
            if (phoneCanvas == null || panel == null || phoneTab == null)
            {
                BuildUI();
            }
            if (phoneTab != null)
            {
                phoneTab.gameObject.SetActive(!IsBuildModeBlocked);
            }
            if (mapTab != null)
            {
                mapTab.gameObject.SetActive(!IsBuildModeBlocked && VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _));
            }
            ApplySafeArea();
        }

        // =========================================================================
        // CONSTRUCCIÓN DEL CANVAS Y CARCASA DEL TELÉFONO
        // =========================================================================
        private void BuildUI()
        {
            phoneCanvas = FindOrCreatePhoneCanvas();
            if (phoneCanvas == null) return;
            // Editor-generated children survive serialization, while these private references
            // do not. Replace only this controller's owned roots before rebuilding.
            for (int i = phoneCanvas.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = phoneCanvas.transform.GetChild(i);
                if (child.name == "PhoneTab" || child.name == "SlidingSmartphone" || child.name == "ShopShade") RemoveUIObject(child.gameObject);
            }

            // Sólo la tienda abierta captura el toque exterior, por debajo de las pestañas y del chasis.
            shopShade = NewUIObject("ShopShade", phoneCanvas.transform);
            shopShade.SetActive(false);
            RectTransform shadeRect = (RectTransform)shopShade.transform;
            shadeRect.anchorMin = Vector2.zero;
            shadeRect.anchorMax = Vector2.one;
            shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
            Image shadeImage = shopShade.AddComponent<Image>();
            shadeImage.color = new Color(0.16f, 0.10f, 0.06f, 0.08f);
            Button shadeBtn = shopShade.AddComponent<Button>();
            shadeBtn.transition = Selectable.Transition.None;
            shadeBtn.onClick.AddListener(TogglePhone);

            // 1. Acceso Rápido: medallón ilustrado con placa "TELÉFONO" (rediseño 2026-12-25)
            phoneTab = NewUIObject("PhoneTab", phoneCanvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(phoneTab, TabWidth, TabHeight, new Vector2(-24f, TabBottom));

            Image tabImg = phoneTab.gameObject.AddComponent<Image>();
            ApplySprite(tabImg, hudTabSprite, hudTabSprite != null ? Color.white : new Color(0.24f, 0.16f, 0.10f, 1f));
            tabImg.type = Image.Type.Simple;
            tabImg.preserveAspect = true;
            tabImg.raycastTarget = true;
            Button tabBtn = phoneTab.gameObject.AddComponent<Button>();
            tabBtn.targetGraphic = tabImg;
            ApplyButtonColors(tabBtn);
            tabBtn.onClick.AddListener(TogglePhone);
            JuicyButton tabJuice = phoneTab.gameObject.AddComponent<JuicyButton>();
            tabJuice.Configure(1.04f, 0.95f, true);

            // Texto "TELÉFONO" centrado en la placa de madera del pie
            RectTransform tabTxtRt = NewUIObject("TabLabel", phoneTab).GetComponent<RectTransform>();
            tabTxtRt.anchorMin = new Vector2(0f, 0f);
            tabTxtRt.anchorMax = new Vector2(1f, 0f);
            tabTxtRt.pivot = new Vector2(0.5f, 0f);
            tabTxtRt.offsetMin = new Vector2(15f, 2f);
            tabTxtRt.offsetMax = new Vector2(-15f, 26f);
            phoneTabText = tabTxtRt.gameObject.AddComponent<Text>();
            phoneTabText.font = titleFont != null ? titleFont : uiFont;
            phoneTabText.text = "TELÉFONO";
            phoneTabText.fontSize = 15;
            phoneTabText.alignment = TextAnchor.MiddleCenter;
            phoneTabText.horizontalOverflow = HorizontalWrapMode.Overflow;
            phoneTabText.verticalOverflow = VerticalWrapMode.Overflow;
            phoneTabText.color = new Color(1.00f, 0.90f, 0.62f, 1f); // Crema dorado sobre madera oscura
            phoneTabText.raycastTarget = false;
            AddTextShadow(phoneTabText, new Color(0.10f, 0.05f, 0.02f, 0.90f), new Vector2(1f, -1f));

            // Badge Numérico Rojo de Notificaciones en esquina superior derecha del botón HUD
            phoneTabBadgeObj = NewUIObject("BadgeContainer", phoneTab);
            RectTransform bRt = phoneTabBadgeObj.GetComponent<RectTransform>();
            phoneTabBadgeObj.AddComponent<LayoutElement>().ignoreLayout = true;
            bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(2f, -4f);
            bRt.sizeDelta = new Vector2(28, 28);
            Image bImg = phoneTabBadgeObj.AddComponent<Image>();
            bImg.color = new Color(0.99f, 0.84f, 0.76f, 1f);
            bImg.raycastTarget = false;
            phoneTabBadgeText = AddFullText(bRt, "0", 14, TextAnchor.MiddleCenter, DarkText, true);
            phoneTabBadgeText.raycastTarget = false;
            phoneTabBadgeObj.SetActive(false);

            BuildQuickMapTab();

            // 2. Chasis del Teléfono (Smartphone Sleek Bezel)
            panel = NewUIObject("SlidingSmartphone", phoneCanvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(panel, PanelWidth, PanelHeight, new Vector2(PanelWidth + 48f, bottomOffset));
            panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
            panelGroup.alpha = 0f;
            panelGroup.blocksRaycasts = false;
            panelGroup.interactable = false;
            Image bezelImg = panel.gameObject.AddComponent<Image>();
            ApplySprite(bezelImg, phoneChassis, phoneChassis != null ? Color.white : PhoneBezelColor);
            // Keep the complete authored bezel visible instead of stretching its centre slice.
            if (phoneChassis != null) bezelImg.type = Image.Type.Simple;

            // Notch superior elegante (Altavoz y Cámara frontal)
            RectTransform notch = NewUIObject("SpeakerNotch", panel).GetComponent<RectTransform>();
            notch.anchorMin = notch.anchorMax = new Vector2(0.5f, 1f);
            notch.pivot = new Vector2(0.5f, 1f);
            notch.sizeDelta = new Vector2(120f, 22f);
            notch.anchoredPosition = new Vector2(0, -6f);
            Image notchImg = notch.gameObject.AddComponent<Image>();
            notchImg.color = new Color(0.06f, 0.07f, 0.09f, 1f);
            notchImg.raycastTarget = false;

            // 3. Pantalla Interior (Screen Area recortada dentro del marco)
            RectTransform screenArea = NewUIObject("ScreenArea", panel).GetComponent<RectTransform>();
            screenArea.anchorMin = Vector2.zero;
            screenArea.anchorMax = Vector2.one;
            screenArea.offsetMin = new Vector2(18f, 22f);
            screenArea.offsetMax = new Vector2(-18f, -28f);
            Image screenBg = screenArea.gameObject.AddComponent<Image>();
            screenBg.color = ScreenCreamColor;
            screenArea.gameObject.AddComponent<RectMask2D>();

            // 4. Cabecera y Barra de Estado Superior
            BuildTopBar(screenArea);

            // 5. Scroll Viewport de Contenido Dinámico
            RectTransform viewport = NewUIObject("Viewport", screenArea).GetComponent<RectTransform>();
            viewport.anchorMin = Vector2.zero;
            viewport.anchorMax = Vector2.one;
            viewport.offsetMin = new Vector2(12f, 16f);
            viewport.offsetMax = new Vector2(-12f, -92f);
            viewport.gameObject.AddComponent<RectMask2D>();
            ScrollRect scroll = viewport.gameObject.AddComponent<ScrollRect>();
            contentScroll = scroll;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.scrollSensitivity = 45f;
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
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 12f;
            vlg.padding = new RectOffset(10, 10, 10, 32);

            ContentSizeFitter csf = screenContent.gameObject.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = screenContent;
            contentGroup = screenContent.gameObject.AddComponent<CanvasGroup>();

            RectTransform toast = NewUIObject("StatusToast", screenArea).GetComponent<RectTransform>();
            toast.anchorMin = new Vector2(0, 0);
            toast.anchorMax = new Vector2(1, 0);
            toast.pivot = new Vector2(0.5f, 0);
            toast.sizeDelta = new Vector2(-32, 76);
            toast.anchoredPosition = new Vector2(0, 20);
            Image toastBackground = toast.gameObject.AddComponent<Image>();
            ApplySprite(toastBackground, cardSprite, new Color(0.96f, 0.93f, 0.88f, 0.98f));
            toastBackground.raycastTarget = false;
            statusToast = AddFullText(toast, "", 17, TextAnchor.MiddleCenter, DarkText);
            statusToast.rectTransform.offsetMin = new Vector2(12, 8);
            statusToast.rectTransform.offsetMax = new Vector2(-12, -8);
            toast.gameObject.SetActive(false);

            if (phoneChassis != null)
            {
                RectTransform frame = NewUIObject("AuthoredBezel", panel).GetComponent<RectTransform>();
                frame.anchorMin = Vector2.zero;
                frame.anchorMax = Vector2.one;
                frame.offsetMin = frame.offsetMax = Vector2.zero;
                Image frameImage = frame.gameObject.AddComponent<Image>();
                frameImage.sprite = phoneChassis;
                frameImage.type = Image.Type.Sliced;
                frameImage.fillCenter = false;
                frameImage.pixelsPerUnitMultiplier = phoneCanvas.referencePixelsPerUnit / Mathf.Max(1f, phoneChassis.pixelsPerUnit);
                frameImage.raycastTarget = false;
            }
            RefreshBadge();
            ShowHome();
            panel.gameObject.SetActive(false);
        }

        private Canvas FindOrCreatePhoneCanvas()
        {
            GameObject canvasObj = GameObject.Find("PhoneCanvas_Root");
            if (canvasObj == null)
            {
                var allCanvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                for (int i = 0; i < allCanvases.Length; i++)
                {
                    if (allCanvases[i] != null && allCanvases[i].name == "PhoneCanvas_Root")
                    {
                        canvasObj = allCanvases[i].gameObject;
                        canvasObj.SetActive(true);
                        break;
                    }
                }
            }
            if (canvasObj == null)
            {
                canvasObj = new GameObject("PhoneCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            }
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 850;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 3f;
            scaler.referencePixelsPerUnit = 100f;

            if (canvasObj.GetComponent<GraphicRaycaster>() == null)
            {
                canvasObj.AddComponent<GraphicRaycaster>();
            }

            if (EventSystem.current == null)
            {
                var existingEs = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
                if (existingEs != null)
                {
                    existingEs.gameObject.SetActive(true);
                }
                else
                {
                    new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                }
            }

            return canvas;
        }

        private void BuildTopBar(RectTransform parent)
        {
            // Barra de Estado (Fase, Reloj, Oro, Estrellas) aislada en sub-Canvas para no invalidar todo el teléfono al avanzar el reloj
            RectTransform statusBar = NewUIObject("StatusBar", parent).GetComponent<RectTransform>();
            Canvas statusSubCanvas = statusBar.gameObject.AddComponent<Canvas>();
            statusSubCanvas.overrideSorting = false;
            statusSubCanvas.pixelPerfect = false;
            statusBar.anchorMin = new Vector2(0, 1);
            statusBar.anchorMax = new Vector2(1, 1);
            statusBar.pivot = new Vector2(0.5f, 1);
            statusBar.sizeDelta = new Vector2(0, 32f);
            statusBar.anchoredPosition = new Vector2(0, 0);

            statusBarPhaseText = AddLabel(statusBar, "☀", 16, TextAnchor.MiddleCenter, GoldenTitle, true, 30);
            statusBarPhaseText.name = "StatusBarPhaseIcon";
            statusBarPhaseText.rectTransform.anchorMin = new Vector2(0f, 0f);
            statusBarPhaseText.rectTransform.anchorMax = new Vector2(0.11f, 1f);
            statusBarPhaseText.rectTransform.offsetMin = new Vector2(10f, 0f);
            statusBarPhaseText.rectTransform.offsetMax = Vector2.zero;

            string initialClock = WorldClockManager.Instance != null ? WorldClockManager.Instance.GetFormattedTimeString() : DateTime.Now.ToString("HH:mm");
            statusBarClock = AddLabel(statusBar, initialClock, 15, TextAnchor.MiddleLeft, DarkText, true, 30);
            statusBarClock.name = "StatusBarClock";
            statusBarClock.rectTransform.anchorMin = new Vector2(0.11f, 0f);
            statusBarClock.rectTransform.anchorMax = new Vector2(0.36f, 1f);
            statusBarClock.rectTransform.offsetMin = new Vector2(2f, 0f);
            statusBarClock.rectTransform.offsetMax = Vector2.zero;

            statusBarGoldText = AddLabel(statusBar, "$0", 14, TextAnchor.MiddleRight, GoldenTitle, true, 30);
            statusBarGoldText.name = "StatusBarGold";
            statusBarGoldText.rectTransform.anchorMin = new Vector2(0.36f, 0f);
            statusBarGoldText.rectTransform.anchorMax = new Vector2(0.74f, 1f);
            statusBarGoldText.rectTransform.offsetMin = Vector2.zero;
            statusBarGoldText.rectTransform.offsetMax = new Vector2(-6f, 0f);

            statusBarStarsText = AddLabel(statusBar, "★ 0.0", 14, TextAnchor.MiddleRight, WarmAmber, true, 30);
            statusBarStarsText.name = "StatusBarStars";
            statusBarStarsText.rectTransform.anchorMin = new Vector2(0.74f, 0f);
            statusBarStarsText.rectTransform.anchorMax = new Vector2(1f, 1f);
            statusBarStarsText.rectTransform.offsetMin = Vector2.zero;
            statusBarStarsText.rectTransform.offsetMax = new Vector2(-12f, 0f);

            RefreshStatusBar();

            // Barra de Navegación de App (Botón Atrás, Título, Botón Cerrar)
            RectTransform navBar = NewUIObject("NavBar", parent).GetComponent<RectTransform>();
            navBar.anchorMin = new Vector2(0, 1);
            navBar.anchorMax = new Vector2(1, 1);
            navBar.pivot = new Vector2(0.5f, 1);
            navBar.sizeDelta = new Vector2(0, 56f);
            navBar.anchoredPosition = new Vector2(0, -32f);

            // Botón Atrás
            CreateNavButton(navBar, "BackBtn", "<", new Vector2(32, 0), () =>
            {
                NavigateBack();
            });

            // Título de la Pantalla Activa
            heading = AddLabel(navBar, "TELÉFONO", 22, TextAnchor.MiddleCenter, DarkText, true, 52);
            heading.rectTransform.anchorMin = new Vector2(0.18f, 0);
            heading.rectTransform.anchorMax = new Vector2(0.82f, 1);
            heading.rectTransform.offsetMin = heading.rectTransform.offsetMax = Vector2.zero;
            AddTextShadow(heading, new Color(0, 0, 0, 0.15f), new Vector2(1f, -1f));

            // Botón Cerrar
            closeButton = CreateNavButton(navBar, "CloseBtn", "X", new Vector2(-32, 0), TogglePhone);
            closeButton.SetAsLastSibling();
        }

        private RectTransform CreateNavButton(RectTransform parent, string name, string symbol, Vector2 pos, UnityAction action)
        {
            RectTransform btnObj = NewUIObject(name, parent).GetComponent<RectTransform>();
            btnObj.anchorMin = btnObj.anchorMax = new Vector2(pos.x > 0 ? 0f : 1f, 0.5f);
            btnObj.sizeDelta = new Vector2(60, 60);
            btnObj.anchoredPosition = pos;
            Image img = btnObj.gameObject.AddComponent<Image>();
            Color navBg = Color.Lerp(SageLight, ScreenCreamColor, 0.45f);
            img.color = navBg;
            ApplyButtonFrame(btnObj.gameObject, true);
            Button b = btnObj.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(action);
            JuicyButton jb = btnObj.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.08f, 0.92f, true);
            Color textColor = GetButtonTextColor(navBg);
            Text txt = AddFullText(btnObj, symbol, 20, TextAnchor.MiddleCenter, textColor, true);
            txt.raycastTarget = false;
            return btnObj;
        }

        /// <summary>Solo para QA: indica si el teléfono está abierto.</summary>
        public void RefreshRecipeViewsIfOpen()
        {
            if (!opened) return;
            if (currentView == View.Recetario) ShowRecipeBook();
            else if (currentView == View.Carta) ShowDishMenu();
        }

        public bool IsOpenForTests => opened;
        public View CurrentView => currentView;
        public PhoneDeliveryMode CurrentDeliveryMode => currentDeliveryMode;

        /// <summary>
        /// Mientras el teléfono está abierto, la cámara del mundo no debe responder
        /// a la rueda ni al pinch. Es una segunda barrera además del raycast de UI.
        /// </summary>
        public bool BlocksWorldInput => opened;

        /// <summary>Pestaña visible del teléfono en el HUD (para guías/tutorial).</summary>
        public RectTransform PhoneTab => phoneTab;

        public void TogglePhone()
        {
            if (IsBuildModeBlocked || PauseMenuUI.IsPaused) return;
            if (panel == null || phoneTab == null) EnsureUIBuilt();
            if (panel == null) return;
            opened = !opened;
            if (opened)
            {
                if (CookStationUI.Instance != null && CookStationUI.IsVisible) CookStationUI.Instance.Close();
                if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible) DaySummaryUI.Instance.Hide();
                if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();
                if (OrderBoardUI.Instance != null) OrderBoardUI.Instance.Close();
                if (StaffMenuUI.Instance != null) StaffMenuUI.Instance.Close();
                panel.gameObject.SetActive(true);
                RefreshBadge();
                RefreshClockDisplay();
                pendingScreenLayout = true;
                EscapeRouter.Register(this, HandleBackButtonClose);
                if (currentView == View.Conversacion && _socialAmigoActivoId > 0)
                {
                    ShowConversacion(_socialAmigoActivoId);
                }
                // El inicio muestra el objetivo y el clima: se arma de nuevo para no abrir con datos viejos.
                else if (currentView == View.Inicio) ShowHome();
            }
            else
            {
                EscapeRouter.Unregister(this);
                LimpiarFocoConversacionSocial();
                CancelarRestauracionFocoSocial();
                ResetearEstadoTaxi();
                ResetMapExpanded();
            }
            ApplyPhoneReveal();
        }

        public void OpenToView(View view)
        {
            if (IsBuildModeBlocked || PauseMenuUI.IsPaused) return;
            if (panel == null || phoneTab == null) EnsureUIBuilt();
            if (panel == null) return;
            if (!opened)
            {
                if (CookStationUI.Instance != null && CookStationUI.IsVisible) CookStationUI.Instance.Close();
                if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible) DaySummaryUI.Instance.Hide();
                if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen()) InventoryUI.Instance.Close();
                if (OrderBoardUI.Instance != null) OrderBoardUI.Instance.Close();
                if (StaffMenuUI.Instance != null) StaffMenuUI.Instance.Close();
                opened = true;
                panel.gameObject.SetActive(true);
                RefreshBadge();
                pendingScreenLayout = true;
                EscapeRouter.Register(this, HandleBackButtonClose);
            }
            ApplyPhoneReveal();
            RefreshClockDisplay();
            switch (view)
            {
                case View.Misiones: ShowMissions(); break;
                case View.Expansiones: ShowExpansions(); break;
                case View.Banco: ShowBank(); break;
                case View.TarjetaPedir: ShowTarjetaPedir(); break;
                case View.TarjetaCuotas: ShowTarjetaCuotas(); break;
                case View.Boletas:
                case View.Boleta: ShowReceipts(); break;
                case View.Tienda: ShowShop(); break;
                case View.Recetario: ShowRecipeBook(); break;
                case View.Paquetes: ShowPaquetes(); break;
                case View.Musica: ShowMusic(); break;
                case View.Mensajes: ShowMessages(); break;
                case View.Chat: ShowChat(); break;
                case View.Perfil: ShowProfile(); break;
                case View.Carta: ShowDishMenu(); break;
                case View.Multijugador: ShowMultijugador(); break;
                case View.Mapa: ShowMapa(); break;
                case View.Milagros: ShowMilagros(); break;
                case View.MiDia: ShowMiDia(); break;
                case View.Personal: ShowPersonal(); break;
                case View.Album: ShowAlbum(); break;
                case View.Ajustes: ShowAjustes(); break;
                case View.Amigos: ShowAmigos(); break;
                case View.AmigoPerfil: ShowAmigoPerfil(_socialAmigoActivoId); break;
                case View.Conversacion: ShowConversacion(_socialAmigoActivoId); break;
                case View.Bloqueados: ShowBloqueados(); break;
                case View.Taxi: ShowTaxi(); break;
                case View.Novedades: ShowNovedades(); break;
                default: ShowHome(); break;
            }
        }

        private void NavigateBack()
        {
            if (currentView == View.RecetaPagina || currentView == View.RecetarioLaboratorio) ShowRecipeBook();
            else if (currentView == View.Recetario || currentView == View.Misiones || currentView == View.Multijugador || currentView == View.Mapa || currentView == View.Milagros || currentView == View.Taxi) ShowHome();
            else if (currentView == View.Carrito || currentView == View.CarritoResultado) ShowShop();
            else if (currentView == View.CartaDetalle) ShowDishMenu();
            else if (currentView == View.Boleta) ShowReceipts();
            else if (currentView == View.Boletas || currentView == View.TarjetaPedir || currentView == View.TarjetaCuotas) ShowBank();
            else if (currentView == View.Conversacion || currentView == View.AmigoPerfil || currentView == View.Bloqueados) ShowAmigos();
            else if (currentView == View.Amigos) ShowMultijugador();
            else if (currentView == View.Novedades) ShowMessages();
            else if (currentView == View.Mensajes && screenContent != null)
            {
                PhoneMessageUI msgUi = screenContent.GetComponentInChildren<PhoneMessageUI>(true);
                if (msgUi != null && msgUi.TryNavigateBack()) return;
                ShowHome();
            }
            else if (currentView != View.Inicio) ShowHome();
            else TogglePhone();
        }

        private void RefreshBadge()
        {
            int socialUnread = SocialClient.ExistingInstance != null ? SocialClient.ExistingInstance.TotalNoLeidos : 0;
            int ready = (Shop != null ? Shop.ReadyParcelCount() : 0)
                      + GetClaimableMissionsCount()
                      + GetUnreadMessagesCount()
                      + socialUnread
                      + ContenidoRemoto.NovedadesSinLeer();
            if (phoneTabBadgeObj != null)
            {
                phoneTabBadgeObj.SetActive(ready > 0);
                if (phoneTabBadgeText != null) phoneTabBadgeText.text = ready.ToString();
            }
        }

        private void ClearContent()
        {
            if (screenContent == null) return;
            parcelRefreshers.Clear();
            rebuildParcels = false;
            for (int i = screenContent.childCount - 1; i >= 0; i--)
            {
                RemoveUIObject(screenContent.GetChild(i).gameObject);
            }
        }

        private void BeginScreen(View view, string title)
        {
            bool cambioVista = currentView != view;
            resetScreenScroll = cambioVista;
            scrollScreenToBottom = false;
            if (cambioVista) CancelarRestauracionFocoSocial();
            if (cambioVista && currentView == View.Mapa && view != View.Mapa)
                ResetMapExpanded();
            // Un aviso ya leído no se queda encima de otra pantalla; el que acaba de salir sí se alcanza a leer.
            if (cambioVista && toastRemaining > 0f && toastRemaining < 3f && statusToast != null)
            {
                toastRemaining = 0f;
                statusToast.transform.parent.gameObject.SetActive(false);
            }
            currentView = view;
            if (view != View.Taxi) ResetearEstadoTaxi();
            if (view != View.Novedades) LiberarImagenesNovedades();
            if (view != View.Conversacion) LimpiarFocoConversacionSocial();
            if (view != View.Tienda && shopShade != null) shopShade.SetActive(false);
            pendingScreenLayout = true;
            screenFade = 0f;
            if (contentGroup != null) contentGroup.alpha = 0f;
            if (heading != null) heading.text = title;
            if (closeButton != null) closeButton.SetAsLastSibling();
            ClearContent();
        }

        // =========================================================================
        // PANTALLA 1: INICIO DEL TELÉFONO (Lanzador 4x4 Canónico — VDC-PH-03)
        // =========================================================================
        public void ShowHome()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Inicio, "TELÉFONO");
            RefreshStatusBar();

            // 1. Widget principal: Próximo objetivo (reutiliza QuestHUDTrackerUI) + Clima / Estación / Evento
            BuildNextObjectiveWidget();

            // 2. Menús del restaurante (Row0) y grilla uniforme de aplicaciones
            RectTransform gridContainer = AddCard("AppGridContainer", 6 * AppRowHeight + 5 * 6 + 20);
            VerticalLayoutGroup gvlg = gridContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            gvlg.childAlignment = TextAnchor.MiddleCenter;
            gvlg.childControlWidth = true;
            gvlg.childControlHeight = true;
            gvlg.childForceExpandWidth = true;
            gvlg.childForceExpandHeight = false;
            gvlg.spacing = 6;
            gvlg.padding = new RectOffset(10, 10, 10, 10);

            int readyParcels = Shop != null ? Shop.ReadyParcelCount() : 0;
            int claimableMissions = GetClaimableMissionsCount();
            int unreadMessages = GetUnreadMessagesCount() + ContenidoRemoto.NovedadesSinLeer();

            RecipeSO menuCover = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            Sprite fallbackMenuIcon = menuCover != null ? ((menuCover.finishedDishSprite != null ? menuCover.finishedDishSprite : menuCover.icon)) : null;
            Sprite fallbackMapIcon = (LoadSprite("Urban/Vicuna2026/Marcadores/marcador_espacio_publico") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                  : LoadSprite("UI/Phone/icon_app_parcels"));
            Sprite fallbackMpIcon = (LoadSprite("UI/Phone/icon_app_chat") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                                 : LoadSprite("UI/Icons/ui_icon_star_3d"));
            Sprite fallbackRadioIcon = radioLogo != null ? radioLogo : iconMusic;
            LoadRecipeBookResources();
            LoadMissionsResources();
            LoadMilagrosResources();

            // Fila 0: lo que antes eran botones al costado de la pantalla, más el banco
            RectTransform row0 = CreateAppGridRow(gridContainer, "Row0_Apps");
            CreateAppTile(row0, "Construir", LoadAppIcon("build", null), OpenBuildFromPhone, 0);
            CreateAppTile(row0, "Inventario", LoadAppIcon("inventory", null), OpenInventoryFromPhone, 0);
            CreateAppTile(row0, "Almacén", LoadAppIcon("storage", null), OpenStorageFromPhone, 0);
            CreateAppTile(row0, "Banco", LoadAppIcon("bank", null), ShowBank, 0);

            // Fila 1: Tienda, Paquetes, Radio Elqui, Mapa
            RectTransform row1 = CreateAppGridRow(gridContainer, "Row1_Apps");
            CreateAppTile(row1, "Tienda", LoadAppIcon("shop", iconShop), ShowShop, 0);
            CreateAppTile(row1, "Paquetes", LoadAppIcon("parcels", iconParcels), ShowPaquetes, readyParcels);
            CreateAppTile(row1, "Radio Elqui", LoadAppIcon("radio", fallbackRadioIcon), ShowMusic, 0);
            CreateAppTile(row1, "Mapa", LoadAppIcon("map", fallbackMapIcon), ShowMapa, 0);

            // Fila 2: Misiones, Mi día, Carta, Recetario
            RectTransform row2 = CreateAppGridRow(gridContainer, "Row2_Apps");
            CreateAppTile(row2, "Misiones", LoadAppIcon("missions", iconMissions), ShowMissions, claimableMissions);
            CreateAppTile(row2, "Mi día", LoadAppIcon("midia", null), ShowMiDia, 0);
            CreateAppTile(row2, "Carta", LoadAppIcon("menu", fallbackMenuIcon), ShowDishMenu, 0);
            CreateAppTile(row2, "Recetario", LoadAppIcon("recipebook", iconRecipeBook), ShowRecipeBook, 0);

            // Fila 3: Chat, Mensajes, Personal, Álbum
            RectTransform row3 = CreateAppGridRow(gridContainer, "Row3_Apps");
            CreateAppTile(row3, "Chat", LoadAppIcon("chat", iconChat), ShowChat, 0);
            CreateAppTile(row3, "Mensajes", LoadAppIcon("messages", iconMessages), ShowMessages, unreadMessages);
            CreateAppTile(row3, "Personal", LoadAppIcon("staff", null), ShowPersonal, 0);
            CreateAppTile(row3, "Álbum", LoadAppIcon("album", null), ShowAlbum, 0);

            // Fila 4: Milagros, Mi perfil, Multijugador, Ajustes
            RectTransform row4 = CreateAppGridRow(gridContainer, "Row4_Apps");
            int socialUnread = SocialClient.ExistingInstance != null ? SocialClient.ExistingInstance.TotalNoLeidos : 0;
            CreateAppTile(row4, "Milagros", LoadAppIcon("miracles", iconMilagros), ShowMilagros, 0);
            CreateAppTile(row4, "Mi perfil", LoadAppIcon("profile", iconProfile), ShowProfile, 0);
            CreateAppTile(row4, "Multijugador", LoadAppIcon("multiplayer", fallbackMpIcon), ShowMultijugador, socialUnread);
            CreateAppTile(row4, "Ajustes", LoadAppIcon("settings", null), ShowAjustes, 0);

            // Fila 5: Taxi (amarillo, 24 horas)
            RectTransform row5 = CreateAppGridRow(gridContainer, "Row5_Apps");
            CreateAppTile(row5, "Taxi", LoadSprite("UI/Phone/icon_taxi"), ShowTaxi, 0);

            // Sección Expansiones (fuera de la grilla 4x4): reemplaza los carteles del comedor.
            BuildExpansionsHomeBanner();
        }

        private const float AppRowHeight = 92f;

        private RectTransform CreateAppGridRow(RectTransform parent, string rowName)
        {
            RectTransform row = NewUIObject(rowName, parent).GetComponent<RectTransform>();
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 8;
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = AppRowHeight;
            le.preferredHeight = AppRowHeight;
            return row;
        }

        private void BuildNextObjectiveWidget()
        {
            RectTransform card = AddCard("NextObjectiveWidget", 194, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(14, 14, 10, 10);
            AjustarTarjetaAlContenido(card, 194f);

            QuestManager questMgr = QuestManager.Instance;
            ActiveQuest primaryQuest = QuestHUDTrackerUI.SelectPrimaryActiveQuest(questMgr);
            bool readyToClaim = primaryQuest != null && questMgr != null && questMgr.IsReadyToClaim(primaryQuest);

            // Fila superior: cabecera + botón directo a Misiones
            RectTransform topRow = NewUIObject("NextObjectiveHeaderRow", card).GetComponent<RectTransform>();
            LayoutElement topLe = topRow.gameObject.AddComponent<LayoutElement>();
            topLe.minHeight = 32;
            topLe.preferredHeight = 32;
            HorizontalLayoutGroup topHlg = topRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            topHlg.childAlignment = TextAnchor.MiddleLeft;
            topHlg.childControlWidth = true;
            topHlg.childControlHeight = true;
            topHlg.childForceExpandWidth = false;
            topHlg.childForceExpandHeight = true;
            topHlg.spacing = 8;

            string headerLabel = readyToClaim ? "¡RECOMPENSA LISTA!" : "PRÓXIMO OBJETIVO";
            Color headerColor = readyToClaim ? EmeraldGreen : GoldenTitle;
            Text headerTxt = AddLabel(topRow, headerLabel, 15, TextAnchor.MiddleLeft, headerColor, true, 30);
            headerTxt.name = "NextObjectiveHeader";
            LayoutElement headerLe = (headerTxt.gameObject.GetComponent<LayoutElement>() is var layoutElementRef && layoutElementRef != null ? layoutElementRef : headerTxt.gameObject.AddComponent<LayoutElement>());
            headerLe.flexibleWidth = 1f;

            RectTransform btnObj = NewUIObject("NextObjectiveMissionsBtn", topRow).GetComponent<RectTransform>();
            LayoutElement btnLe = btnObj.gameObject.AddComponent<LayoutElement>();
            btnLe.minWidth = 96;
            btnLe.preferredWidth = 96;
            btnLe.minHeight = 30;
            btnLe.preferredHeight = 30;
            Image btnImg = btnObj.gameObject.AddComponent<Image>();
            EnsureTouchHeight(btnImg, btnLe.minHeight);
            Color missionBtnBg = Color.Lerp(readyToClaim ? WarmAmber : EmeraldGreen, ScreenCreamColor, 0.30f);
            btnImg.color = missionBtnBg;
            ApplyButtonFrame(btnObj.gameObject, true);
            Button missionsBtn = btnObj.gameObject.AddComponent<Button>();
            missionsBtn.targetGraphic = btnImg;
            ApplyButtonColors(missionsBtn);
            missionsBtn.onClick.AddListener(ShowMissions);
            Color missionBtnText = GetButtonTextColor(missionBtnBg);
            Text btnTxt = AddFullText(btnObj, readyToClaim ? "Cobrar" : "Misiones", 14, TextAnchor.MiddleCenter, missionBtnText, true);
            btnTxt.raycastTarget = false;

            // Título y progreso del objetivo seleccionado por QuestHUDTrackerUI
            string titleLine;
            string progressLine;
            if (primaryQuest != null && primaryQuest.questData != null)
            {
                QuestSO qData = primaryQuest.questData;
                titleLine = string.IsNullOrEmpty(qData.title) ? "Misión en curso" : qData.title;
                int current = primaryQuest.currentProgress;
                int required = Mathf.Max(1, qData.requiredAmount);
                if (readyToClaim)
                {
                    progressLine = "Lista para cobrar · Abre Misiones";
                }
                else
                {
                    string target = QuestHUDTrackerUI.ResolveQuestTargetLabel(qData);
                    string desc = QuestManager.GetObjectiveText(qData, preferHint: true);
                    if (string.IsNullOrEmpty(desc)) desc = "Completa el objetivo";
                    if (!string.IsNullOrEmpty(target) && desc.IndexOf(target, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        desc += " · " + target;
                    }
                    if (desc.Length > 60)
                    {
                        int cut = desc.LastIndexOf(' ', 59);
                        if (cut < 30) cut = 59;
                        desc = desc.Substring(0, cut).TrimEnd() + "…";
                    }
                    progressLine = $"{desc} ({current}/{required})";
                }
            }
            else
            {
                titleLine = "Sin objetivos activos";
                progressLine = "Explora la villa o revisa tus encargos diarios.";
            }

            Text titleTxt = AddLabel(card, titleLine, 16, TextAnchor.MiddleLeft, DarkText, true, 28);
            titleTxt.name = "NextObjectiveTitle";
            titleTxt.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement titleLe = titleTxt.GetComponent<LayoutElement>();
            if (titleLe != null) titleLe.preferredHeight = -1f;

            Text progTxt = AddLabel(card, progressLine, 16, TextAnchor.MiddleLeft, MutedText, false, 24);
            progTxt.name = "NextObjectiveProgress";
            progTxt.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement progLe = progTxt.GetComponent<LayoutElement>();
            if (progLe != null) progLe.preferredHeight = -1f;

            // Línea de clima, estación y evento activo (SeasonManager)
            string climateLine = BuildClimateSeasonLine(SeasonManager.Instance);
            Text climateTxt = AddLabel(card, climateLine, 16, TextAnchor.MiddleLeft, EmeraldGreen, true, 22);
            climateTxt.name = "ClimateSeasonLine";
            climateTxt.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement climateLe = climateTxt.GetComponent<LayoutElement>();
            if (climateLe != null) climateLe.preferredHeight = -1f;
        }

        /// <summary>Read-only dish catalog: recipe data never implies prepared stock.</summary>
        public void ShowDishMenu()
        {
            BeginScreen(View.Carta, "CARTA DEL RESTAURANTE");
            RectTransform tabs = AddCard("DishCategories", 112);
            tabs.GetComponent<LayoutElement>().layoutPriority = 1;
            GridLayoutGroup grid = tabs.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(124, 44);
            grid.spacing = new Vector2(8, 8);
            grid.padding = new RectOffset(6, 6, 6, 6);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;
            CreateDishCategoryPill(tabs, null, "Todos");
            foreach (RecipeCategory category in Enum.GetValues(typeof(RecipeCategory)))
                CreateDishCategoryPill(tabs, category, category == RecipeCategory.Acompanamiento ? "Guarniciones" : DishCategoryName(category));

            List<RecipeSO> recipes = RecipeManager.ExcludeHiddenInV1(GetDishMenuRecipes());
            if (currentDishCategory.HasValue)
                recipes = recipes.Where(recipe => recipe.category == currentDishCategory.Value).ToList();
            AddInfoText($"{recipes.Count} platos en esta categor\u00eda. Consulta su receta; los platos preparados dependen de la cocina.", 64);
            if (recipes.Count == 0)
            {
                AddInfoText("No hay platos registrados en esta categor\u00eda.", 64);
                return;
            }
            foreach (RecipeSO recipe in recipes)
            {
                bool isSecretLocked = !IsBookRecipeUnlocked(recipe) && recipe.discoveryMode != RecipeDiscoveryMode.Automatico;
                string stationRequirement = MissingStationRequirement(recipe);
                RectTransform card = AddCard("MenuDish_" + recipe.recipeID, string.IsNullOrEmpty(stationRequirement) ? 144 : 172);
                // Explicit row dimensions win over the sliced Image's native size.
                LayoutElement cardSize = card.GetComponent<LayoutElement>();
                cardSize.layoutPriority = 1;
                cardSize.flexibleHeight = 0;
                HorizontalLayoutGroup layout = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.padding = new RectOffset(12, 12, 12, 12);
                layout.spacing = 12;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = true;
                layout.childControlHeight = true;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
                RectTransform art = NewUIObject("DishArt", card).GetComponent<RectTransform>();
                LayoutElement artSize = art.gameObject.AddComponent<LayoutElement>();
                artSize.layoutPriority = 1;
                artSize.minWidth = artSize.preferredWidth = 96;
                artSize.minHeight = artSize.preferredHeight = 96;
                artSize.flexibleWidth = artSize.flexibleHeight = 0;
                Sprite sprite = (recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
                if (sprite != null)
                {
                    Image image = art.gameObject.AddComponent<Image>();
                    ApplySprite(image, sprite, isSecretLocked ? new Color(0.10f, 0.08f, 0.08f, 0.92f) : Color.white);
                    image.preserveAspect = true;
                    image.raycastTarget = false;
                }
                else AddFullText(art, "Sin imagen registrada", 15, TextAnchor.MiddleCenter, MutedText);
                RectTransform meta = NewUIObject("DishSummary", card).GetComponent<RectTransform>();
                LayoutElement metaSize = meta.gameObject.AddComponent<LayoutElement>();
                metaSize.layoutPriority = 1;
                metaSize.minWidth = metaSize.preferredWidth = 0;
                metaSize.flexibleWidth = 1;
                VerticalLayoutGroup column = meta.gameObject.AddComponent<VerticalLayoutGroup>();
                column.childAlignment = TextAnchor.MiddleLeft;
                column.childControlWidth = true;
                column.childControlHeight = true;
                column.childForceExpandWidth = true;
                column.childForceExpandHeight = false;
                column.spacing = 4;
                // Natural wrapped text heights keep long names and unlock reasons readable.
                AddLabel(meta, isSecretLocked ? "???" : DishName(recipe), 20, TextAnchor.MiddleLeft, DarkText, true);
                AddLabel(meta, ChileanCurrency.Format(recipe.sellPrice) + "  |  " + recipe.cookTimeSeconds.ToString("0.#") + " s", 17, TextAnchor.MiddleLeft, GoldenTitle, true);
                AddLabel(meta, DishUnlockStatus(recipe), 16, TextAnchor.MiddleLeft, MutedText);
                if (!string.IsNullOrEmpty(stationRequirement))
                    AddLabel(meta, stationRequirement, 15, TextAnchor.MiddleLeft, GoldenTitle, true, 28);
                Button button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = card.GetComponent<Image>();
                ApplyButtonColors(button);
                card.gameObject.AddComponent<JuicyButton>().Configure(1.015f, 0.98f, true);
                RecipeSO captured = recipe;
                button.onClick.AddListener(() => ShowDishDetails(captured));
            }
        }

        private void FitDishMenuCards()
        {
            // The first layout pass assigns the summary width, so its preferred height
            // now includes all wrapped lines. Only dish rows grow when text needs room.
            foreach (Transform child in screenContent)
            {
                if (!child.name.StartsWith("MenuDish_", StringComparison.Ordinal)) continue;
                LayoutElement size = child.GetComponent<LayoutElement>();
                HorizontalLayoutGroup row = child.GetComponent<HorizontalLayoutGroup>();
                if (size != null && row != null)
                    size.preferredHeight = Mathf.Max(size.minHeight, row.preferredHeight);
            }
        }

        public void ShowDishDetails(RecipeSO recipe)
        {
            if (recipe == null) { ShowDishMenu(); return; }
            BeginScreen(View.CartaDetalle, "DETALLE DEL PLATO");
            CreateButton("< Volver a la carta", EmeraldGreen, ShowDishMenu, 52);
            bool isSecretLocked = !IsBookRecipeUnlocked(recipe) && recipe.discoveryMode != RecipeDiscoveryMode.Automatico;
            RectTransform hero = AddCard("DishHero_" + recipe.recipeID, 174);
            Sprite sprite = (recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon);
            if (sprite != null)
            {
                RectTransform art = NewUIObject("DishArt", hero).GetComponent<RectTransform>();
                art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
                art.sizeDelta = new Vector2(148, 148);
                Image image = art.gameObject.AddComponent<Image>();
                ApplySprite(image, sprite, isSecretLocked ? new Color(0.10f, 0.08f, 0.08f, 0.92f) : Color.white);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else AddFullText(hero, "Sin imagen registrada para este plato", 18, TextAnchor.MiddleCenter, MutedText);
            AddInfoText(isSecretLocked ? "???" : DishName(recipe), 56);
            AddInfoText("Precio de venta: " + ChileanCurrency.Format(recipe.sellPrice) + "\n" + RecipeTimeText(recipe), 92);
            if (ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation))
                AddInfoText(DishCategoryName(recipe.category) + " | Electrodoméstico: " + DishStationName(recipe.requiredStation), 46);
            else
                AddInfoText(DishCategoryName(recipe.category) + " | " + DishStationName(recipe.requiredStation), 46);
            AddInfoText(DishUnlockStatus(recipe), 72);
            if (isSecretLocked)
            {
                AddInfoText("Receta secreta por descubrir. Experimenta en tu cocina o revisa el Cuaderno de Secretos.", 76);
                CreateButton("Cuaderno de secretos", EmeraldGreen, ShowRecipeBookExperiment, 50);
                return;
            }
            string stationRequirement = MissingStationRequirement(recipe);
            if (!string.IsNullOrEmpty(stationRequirement)) AddInfoText(stationRequirement, 42);
            if (!string.IsNullOrWhiteSpace(recipe.description)) AddInfoText(recipe.description, 96);
            AddInfoText("INGREDIENTES DE LA RECETA", 40);
            if (recipe.requiredIngredients == null || recipe.requiredIngredients.Count == 0)
                AddInfoText("Esta receta no registra requisitos de ingredientes.", 60);
            else foreach (IngredientRequirement requirement in recipe.requiredIngredients)
            {
                string ingredient = requirement != null && requirement.ingredient != null
                    ? requirement.ingredient.ingredientName : "Ingrediente sin registrar";
                int amount = requirement != null ? requirement.amount : 0;
                AddInfoText(amount + " x " + ingredient, 48);
            }
            if (recipe.requiredToolIDs != null && recipe.requiredToolIDs.Count > 0)
            {
                AddInfoText("UTENSILIOS REQUERIDOS", 40);
                foreach (string id in recipe.requiredToolIDs)
                {
                    KitchenToolSO tool = Cooking.KitchenEquipment.Find(id);
                    AddInfoText(tool != null ? tool.toolName : "Utensilio pendiente de registrar", 48);
                }
            }
            if (ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation))
                AddInfoText("Prepara este plato en tu electrodom\u00e9stico f\u00edsico. La carta muestra recetas, no existencias de platos listos.", 76);
            else
                AddInfoText("Prepara este plato desde su estaci\u00f3n de cocina. La carta muestra recetas, no existencias de platos listos.", 76);
        }

        private List<RecipeSO> GetDishMenuRecipes()
        {
            IEnumerable<RecipeSO> recipes = RecipeManager.Instance != null ? RecipeManager.Instance.allRecipes : null;
            if (recipes == null || !recipes.Any()) recipes = Resources.LoadAll<RecipeSO>("Recipes");
            return RecipeManager.ExcludeHiddenInV1(recipes)
                .Where(recipe => recipe.outputIngredient == null && !string.IsNullOrWhiteSpace(recipe.recipeID))
                .GroupBy(recipe => recipe.recipeID).Select(group => group.First())
                .OrderBy(recipe => recipe.recipeName, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        private void CreateDishCategoryPill(Transform parent, RecipeCategory? category, string caption)
        {
            bool selected = currentDishCategory == category;
            RectTransform pill = NewUIObject("DishCategory_" + caption, parent).GetComponent<RectTransform>();
            Image image = pill.gameObject.AddComponent<Image>();
            Color bg = selected
                ? Color.Lerp(EmeraldGreen, ScreenCreamColor, 0.28f)
                : Color.Lerp(SageLight, ScreenCreamColor, 0.58f);
            image.color = bg;
            ApplyButtonFrame(pill.gameObject, selected);
            Button button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            pill.gameObject.AddComponent<JuicyButton>().Configure(1.03f, 0.96f, true);
            button.onClick.AddListener(() => { currentDishCategory = category; ShowDishMenu(); });
            Color textColor = GetButtonTextColor(bg);
            Text pillTxt = AddFullText(pill, caption, 15, TextAnchor.MiddleCenter, textColor, true);
            pillTxt.raycastTarget = false;
            AddTextShadow(pillTxt, textColor == Color.white ? new Color(0f, 0f, 0f, 0.38f) : new Color(0.08f, 0.16f, 0.08f, 0.35f), new Vector2(1f, -1f));
        }

        private static string DishName(RecipeSO recipe) => string.IsNullOrWhiteSpace(recipe.recipeName) ? recipe.recipeID : recipe.recipeName;

        private static string DishCategoryName(RecipeCategory category)
        {
            switch (category)
            {
                case RecipeCategory.PlatoPrincipal: return "Principales";
                case RecipeCategory.Acompanamiento: return "Acompa\u00f1amientos";
                case RecipeCategory.Bebida: return "Bebidas";
                case RecipeCategory.Postre: return "Postres";
                default: return category.ToString();
            }
        }

        private static string DishStationName(StationType station)
        {
            switch (station)
            {
                case StationType.MesaPreparacion: return "Mesa de preparaci\u00f3n";
                case StationType.MesaEntrega: return "Mesa de entrega";
                case StationType.HornoIndustrial: return "Horno industrial";
                default: return station.ToString();
            }
        }

        private static string DishUnlockStatus(RecipeSO recipe)
        {
            RecipeManager manager = RecipeManager.Instance;
            if (manager == null) return "Estado de desbloqueo no disponible";
            if (manager.IsRecipeUnlocked(recipe.recipeID)) return "Receta desbloqueada";
            if (recipe.discoveryMode == RecipeDiscoveryMode.Experimentacion)
                return "Se descubre experimentando";
            if (recipe.discoveryMode == RecipeDiscoveryMode.ExperimentoOFragmentos)
                return "Se descubre experimentando o con hojas";
            if (recipe.discoveryMode == RecipeDiscoveryMode.Fragmentos)
                return "Se descubre buscando hojas";
            if (!manager.CanUnlockRecipe(recipe, out string reason) && !string.IsNullOrWhiteSpace(reason))
                return reason.Replace("\u2605", " estrellas");
            return "Receta registrada; desbloqueo pendiente";
        }

        private void CreateAppTile(Transform parent, string caption, Sprite icon, UnityAction click, int badgeCount = 0, float forcedWidth = 0f)
        {
            caption = (caption ?? "").Trim();
            RectTransform tile = NewUIObject("Tile_" + caption, parent).GetComponent<RectTransform>();
            LayoutElement tle = tile.gameObject.AddComponent<LayoutElement>();
            tle.minHeight = AppRowHeight - 2f;
            tle.preferredHeight = AppRowHeight - 2f;
            if (forcedWidth > 0)
            {
                tle.minWidth = forcedWidth;
                tle.preferredWidth = forcedWidth;
            }

            Image bg = tile.gameObject.AddComponent<Image>();
            ApplySprite(bg, cardSprite, new Color(0.99f, 0.98f, 0.96f, 1f));
            Button btn = tile.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(click);
            JuicyButton jb = tile.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.06f, 0.94f, true);

            // Icono central (nunca Image con sprite null visible — R27)
            RectTransform irt = NewUIObject("Icon", tile).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.68f);
            irt.sizeDelta = new Vector2(44, 44);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, icon, Color.white);
            img.enabled = icon != null;
            img.preserveAspect = true;
            img.raycastTarget = false;

            if (icon == null && !string.IsNullOrEmpty(caption))
            {
                Text glyph = AddFullText(irt, caption.Substring(0, 1).ToUpperInvariant(), 22, TextAnchor.MiddleCenter, GoldenTitle, true);
                glyph.name = "FallbackGlyph";
                glyph.raycastTarget = false;
            }

            // Etiqueta de la app (anclada abajo, tipografía legible >= 14 pt según R28.4)
            RectTransform ltr = NewUIObject("Label", tile).GetComponent<RectTransform>();
            ltr.anchorMin = new Vector2(0, 0);
            ltr.anchorMax = new Vector2(1, 0.43f);
            ltr.offsetMin = new Vector2(2, 13); // por encima del borde inferior de la tarjeta
            ltr.offsetMax = new Vector2(-2, 0);
            Text label = ltr.gameObject.AddComponent<Text>();
            label.font = uiFont;
            label.text = caption;
            label.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            label.alignment = TextAnchor.MiddleCenter;
            label.color = DarkText;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 14;
            label.resizeTextMaxSize = label.fontSize;
            label.raycastTarget = false;
            UIFontHelper.RegisterScaledText(label, 14, 14);

            // Badge numérico rojo si existen notificaciones
            if (badgeCount > 0)
            {
                RectTransform badge = NewUIObject("Badge", tile).GetComponent<RectTransform>();
                badge.anchorMin = badge.anchorMax = new Vector2(1f, 1f);
                badge.anchoredPosition = new Vector2(-6f, -6f);
                badge.sizeDelta = new Vector2(24, 24);
                Image bImg = badge.gameObject.AddComponent<Image>();
                bImg.color = new Color(0.92f, 0.18f, 0.18f, 1f);
                bImg.raycastTarget = false;
                Text bTxt = AddFullText(badge, badgeCount.ToString(), 14, TextAnchor.MiddleCenter, Color.white, true);
                bTxt.raycastTarget = false;
            }
        }

        // =========================================================================
        // PANTALLA 2: TIENDA ONLINE (Mockup 2 Panel 3 & Mockup 1 Panel 2)
        // =========================================================================
        public void ShowShop()
        {
            BeginScreen(View.Tienda, "TIENDA ONLINE");

            // Sección A — Encabezado y Saldo de Monedas
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            RectTransform coinRow = AddCard("CoinHeader", 48);
            AddLabel(coinRow, "Catálogo de Insumos", 17, TextAnchor.MiddleLeft, DarkText, true, 48);
            Text catalogTitle = coinRow.GetComponentInChildren<Text>();
            catalogTitle.rectTransform.anchorMin = new Vector2(0, 0);
            catalogTitle.rectTransform.anchorMax = new Vector2(0.56f, 1);
            catalogTitle.rectTransform.offsetMin = new Vector2(12, 0);
            catalogTitle.rectTransform.offsetMax = Vector2.zero;
            RectTransform coinPill = NewUIObject("CoinPill", coinRow).GetComponent<RectTransform>();
            coinPill.anchorMin = coinPill.anchorMax = new Vector2(1f, 0.5f);
            coinPill.pivot = new Vector2(1f, 0.5f);
            coinPill.sizeDelta = new Vector2(145, 36);
            coinPill.anchoredPosition = new Vector2(-12, 0);
            Image cpImg = coinPill.gameObject.AddComponent<Image>();
            PaintSurface(cpImg, new Color(0.96f, 0.90f, 0.78f, 1f), 12);
            cpImg.raycastTarget = false;
            AddFullText(coinPill, ChileanCurrency.Format(coins), 16, TextAnchor.MiddleCenter, GoldenTitle, true);

            // Sección A2 — Carrito (M4 del Manual del Teléfono): acceso rápido con contador de productos
            int cartLineCount = PhoneCartService.Count();
            CreateButton(cartLineCount > 0
                ? "Ver Carrito de Compras (" + cartLineCount + " producto" + (cartLineCount == 1 ? "" : "s") + ")"
                : "Ver Carrito de Compras (vacío)",
                WarmAmber, ShowCart, 46);

            // Sección B — Categorías Oficiales (Píldoras 3x2 con estado activo destacado)
            RectTransform categoryRow = AddCard("CategoryRow", 96);
            GridLayoutGroup hlg = categoryRow.gameObject.AddComponent<GridLayoutGroup>();
            hlg.cellSize = new Vector2(124, 38);
            hlg.spacing = new Vector2(8, 6);
            hlg.padding = new RectOffset(6, 6, 6, 6);
            hlg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            hlg.constraintCount = 3;

            CreateCategoryPill(categoryRow, ShopCategory.Todos, "Todos");
            CreateCategoryPill(categoryRow, ShopCategory.Verduras, "Verduras");
            CreateCategoryPill(categoryRow, ShopCategory.Carnes, "Carnes");
            CreateCategoryPill(categoryRow, ShopCategory.Despensa, "Despensa");
            CreateCategoryPill(categoryRow, ShopCategory.Condimentos, "Condimentos");
            CreateCategoryPill(categoryRow, ShopCategory.Procesados, "Procesados");

            // Sección C — Tarjeta Destacada de Producto Seleccionado (renderizada en la parte superior para compra inmediata)
            if (selectedItem != null)
            {
                RenderSelectedProductCard(selectedItem);
            }
            else
            {
                AddInfoText("💡 Toca un producto para ver cuánto tienes y comprarlo.", 60);
            }

            // Sección D — Catálogo de Productos Filtrado por Categoría
            EnsureShop();
            IReadOnlyList<IngredientSO> products = shop != null ? shop.GetVisibleCatalog() : Array.Empty<IngredientSO>();
            var filtered = FilterProducts(products, currentCategory);

            // R27: una sola columna de 280 px garantiza >= 250 px útiles para el nombre del producto (0,92 * 280 = 257,6 px)
            int rows = filtered.Count;
            const float productCellHeight = 206f;
            const float productRowSpacing = 10f;
            RectTransform prodGrid = AddCard("ProductGrid",
                Mathf.Max(1, rows) * (productCellHeight + productRowSpacing) - productRowSpacing + 16f);
            GridLayoutGroup pglg = prodGrid.gameObject.AddComponent<GridLayoutGroup>();
            pglg.cellSize = new Vector2(280, productCellHeight);
            pglg.spacing = new Vector2(12, productRowSpacing);
            pglg.childAlignment = TextAnchor.UpperCenter;
            pglg.padding = new RectOffset(8, 8, 8, 8);
            pglg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            pglg.constraintCount = 1;

            foreach (IngredientSO item in filtered)
            {
                CreateProductCard(prodGrid, item);
            }

            int hiddenCount = shop != null ? shop.GetCatalog().Count - products.Count : 0;
            if (hiddenCount > 0)
            {
                AddInfoText("Nuevos productos al subir de nivel", 28);
            }
        }

        public int GetProductStock(IngredientSO item, Func<string, int> getCount, out bool isColdChain)
        {
            isColdChain = false;
            if (item == null || string.IsNullOrEmpty(item.ingredientID)) return 0;
            var service = Shop;
            var delivered = service != null ? service.GetFrozenDeliveryVariant(item) : null;
            isColdChain = delivered != null && !string.IsNullOrEmpty(delivered.ingredientID)
                && delivered.ingredientID != item.ingredientID;
            if (getCount == null) return 0;

            int stock = getCount(item.ingredientID);
            return isColdChain ? stock + getCount(delivered.ingredientID) : stock;
        }

        private static int CountInPantry(string id)
        {
            return InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(id) : 0;
        }

        private void RenderSelectedProductCard(IngredientSO item)
        {
            if (item == null) return;

            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int stock = GetProductStock(item, CountInPantry, out bool isColdChain);

            int total = CalculateTotal(item, quantity, currentDeliveryMode);
            bool canAfford = coins >= total;

            const int gap = 10, inset = 12, qtyHeight = 44, deliveryHeight = 48, actionHeight = 54;
            string discountBadge = PhoneMerchantPricing.GetDiscountBadge(item);
            int stockHeight = string.IsNullOrEmpty(discountBadge) ? 24 : 44;
            int headerHeight = 28 + stockHeight;
            RectTransform card = AddCard("SelectedProductCard",
                inset * 2 + gap * 3 + headerHeight + qtyHeight + deliveryHeight + actionHeight);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = gap;
            vlg.padding = new RectOffset(inset, inset, inset, inset);

            // Fila 1: Cabecera con Icono, Nombre, Stock e insignia Frío
            RectTransform headerRow = NewUIObject("HeaderRow", card).GetComponent<RectTransform>();
            LayoutElement hrLe = headerRow.gameObject.AddComponent<LayoutElement>();
            hrLe.minHeight = hrLe.preferredHeight = headerHeight;
            HorizontalLayoutGroup hrHlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hrHlg.childAlignment = TextAnchor.MiddleLeft;
            hrHlg.childControlWidth = true;
            hrHlg.childControlHeight = true;
            hrHlg.childForceExpandWidth = false;
            hrHlg.childForceExpandHeight = false;
            hrHlg.spacing = 8;

            // Icono
            RectTransform iconRt = NewUIObject("Icon", headerRow).GetComponent<RectTransform>();
            LayoutElement iconLe = iconRt.gameObject.AddComponent<LayoutElement>();
            iconLe.minWidth = iconLe.preferredWidth = 44;
            iconLe.preferredHeight = 44;
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            ApplyShopIcon(iconImg, item);

            // Columna Nombre + Stock
            RectTransform nameCol = NewUIObject("NameCol", headerRow).GetComponent<RectTransform>();
            LayoutElement ncLe = nameCol.gameObject.AddComponent<LayoutElement>();
            ncLe.flexibleWidth = 1f;
            ncLe.minWidth = 250;
            ncLe.preferredWidth = 250;
            ncLe.minHeight = ncLe.preferredHeight = headerHeight;
            VerticalLayoutGroup ncVlg = nameCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ncVlg.childAlignment = TextAnchor.MiddleLeft;
            ncVlg.childControlWidth = true;
            ncVlg.childControlHeight = true;
            ncVlg.childForceExpandWidth = true;
            ncVlg.childForceExpandHeight = false;
            Text nTxt = AddLabel(nameCol, item.ingredientName, 19, TextAnchor.MiddleLeft, DarkText, true, 28);
            FitShopText(nTxt);
            string stockStr = stock > 0 ? "Despensa: " + stock + " un." : "Sin stock en despensa";
            string price = ChileanCurrency.Format(PhoneMerchantPricing.GetEffectiveUnitPrice(item)) + " c/u";
            string details = stockStr + " · " + price;
            if (!string.IsNullOrEmpty(discountBadge)) details += "\n" + discountBadge;
            Text stockText = AddLabel(nameCol, details, 15, TextAnchor.MiddleLeft,
                stock > 0 ? EmeraldGreen : MutedText, false, stockHeight);
            FitShopText(stockText);

            // Badge de frío si aplica
            if (isColdChain)
            {
                RectTransform fBadge = NewUIObject("ColdBadge", headerRow).GetComponent<RectTransform>();
                LayoutElement fbLe = fBadge.gameObject.AddComponent<LayoutElement>();
                fbLe.preferredWidth = 62;
                fbLe.preferredHeight = 28;
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                PaintSurface(fbImg, new Color(0.10f, 0.36f, 0.52f), 10f);
                fbImg.raycastTarget = false;
                Text fbTxt = AddFullText(fBadge, "Frío", 15, TextAnchor.MiddleCenter, Color.white, true);
                fbTxt.raycastTarget = false;
            }

            // 376 disponibles: 2 círculos, 3 chips, Quitar y cinco separaciones de 8.
            RectTransform qtyRow = ShopControlRow(card, "QtyRow", qtyHeight);
            ShopControl(qtyRow, "-", 44, () =>
            {
                quantity = Mathf.Max(1, quantity - 1);
                ShowShop();
            }, ShopStyle.Step);
            foreach (int units in new[] { 1, 5, 10 })
            {
                ShopControl(qtyRow, units + " un.", units == 10 ? 60 : 56, () =>
                {
                    quantity = units;
                    ShowShop();
                }, quantity == units ? ShopStyle.Filled : ShopStyle.Outline);
            }
            ShopControl(qtyRow, "+", 44, () =>
            {
                quantity = Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1);
                ShowShop();
            }, ShopStyle.Step);
            ShopControl(qtyRow, "Quitar", 76, () =>
            {
                selectedItem = null;
                quantity = 1;
                ShowShop();
            }, ShopStyle.Remove);

            RectTransform delivRow = ShopControlRow(card, "DelivRow", deliveryHeight);
            bool isDirect = currentDeliveryMode == PhoneDeliveryMode.Directo;
            ShopControl(delivRow, "Directo (+25%)", 170, () =>
            {
                currentDeliveryMode = PhoneDeliveryMode.Directo;
                ShowShop();
            }, isDirect ? ShopStyle.Checked : ShopStyle.Outline);
            string paqueteLabel = "Paquete App (+" + ChileanCurrency.Format(PhoneShopPricing.ParcelFlatFee) + ")";
            ShopControl(delivRow, paqueteLabel, 198, () =>
            {
                currentDeliveryMode = PhoneDeliveryMode.Paquete;
                ShowShop();
            }, isDirect ? ShopStyle.Outline : ShopStyle.Checked);

            RectTransform btnRow = ShopControlRow(card, "BtnRow", actionHeight);
            string buyLabel = "Comprar " + quantity + "x (" + ChileanCurrency.Format(total) + ")";
            ShopControl(btnRow, buyLabel, 216, () =>
            {
                ExecutePurchase(item, quantity, currentDeliveryMode);
            }, canAfford ? ShopStyle.Buy : ShopStyle.LowBalance);
            ShopControl(btnRow, "+ Al Carrito", 152, () =>
            {
                PhoneCartService.Add(item, quantity, out string cartMsg);
                SetStatus(cartMsg);
                ShowShop();
            }, ShopStyle.Cart);
        }

        private static void FitShopText(Text label)
        {
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = 15;
            label.resizeTextForBestFit = true;
            if (label.TryGetComponent<LayoutElement>(out var size)) size.layoutPriority = 1;
            // Outfit-Bold.ttf es variable y arranca en Thin. Refuerzo dentro del mismo color.
            Outline weight = label.gameObject.AddComponent<Outline>();
            weight.effectColor = label.color;
            weight.effectDistance = new Vector2(0.45f, -0.45f);
        }

        private static RectTransform ShopControlRow(RectTransform card, string name, int height)
        {
            RectTransform row = NewUIObject(name, card).GetComponent<RectTransform>();
            LayoutElement size = row.gameObject.AddComponent<LayoutElement>();
            size.minHeight = size.preferredHeight = height;
            HorizontalLayoutGroup layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = true;
            return row;
        }

        private enum ShopStyle { Step, Outline, Filled, Checked, Remove, Buy, LowBalance, Cart }

        private void ShopControl(RectTransform row, string label, int width, UnityAction action, ShopStyle style)
        {
            bool primary = style == ShopStyle.Buy || style == ShopStyle.LowBalance;
            bool filled = primary || style == ShopStyle.Filled || style == ShopStyle.Checked;
            bool step = style == ShopStyle.Step;
            bool remove = style == ShopStyle.Remove;
            bool cart = style == ShopStyle.Cart;
            Color ink = remove ? new Color(0.55f, 0.21f, 0.14f) : cart ? GoldenTitle : EmeraldGreen;
            Color fill = style == ShopStyle.LowBalance ? MutedText : filled ? EmeraldGreen :
                step ? WarmAmber : cart ? new Color(1f, 0.95f, 0.82f) : ScreenCreamColor;
            Color edge = primary || step ? GoldenTitle : ink;
            Color text = filled ? Color.white : step ? DarkText : ink;
            RectTransform button = NewUIObject("PillBtn_" + label, row).GetComponent<RectTransform>();
            LayoutElement size = button.gameObject.AddComponent<LayoutElement>();
            size.minWidth = size.preferredWidth = width;
            size.minHeight = size.preferredHeight = row.GetComponent<LayoutElement>().minHeight;

            Image face = button.gameObject.AddComponent<Image>();
            face.color = fill;
            ApplyButtonFrame(button.gameObject, primary, edge, step ? 22 : 14);
            BindPill(face, action);
            int fontSize = primary ? 18 : cart ? 17 : 15;
            if (step)
            {
                IconStroke(button, 0, 0, 18, 0, text);
                if (label == "+") IconStroke(button, 0, 0, 18, 90, text);
                return;
            }

            Text caption = AddFullText(button, label, fontSize, TextAnchor.MiddleCenter, text, true);
            FitShopText(caption);
            bool check = style == ShopStyle.Checked;
            caption.rectTransform.offsetMin = new Vector2(check ? 26 : remove ? 20 : 4, 0);
            caption.rectTransform.offsetMax = new Vector2(-4, 0);
            // Marcas independientes de la cobertura Unicode de la fuente.
            if (check)
            {
                IconStroke(button, 13 - width / 2f, -2, 9, -45, text);
                IconStroke(button, 21 - width / 2f, 1, 17, 48, text);
            }
            if (remove)
            {
                IconStroke(button, 13 - width / 2f, 0, 13, 45, text);
                IconStroke(button, 13 - width / 2f, 0, 13, -45, text);
            }
        }

        private void IconStroke(RectTransform parent, float x, float y, float length, float angle, Color ink)
        {
            RectTransform stroke = NewUIObject("Stroke", parent).GetComponent<RectTransform>();
            stroke.anchoredPosition = new Vector2(x, y);
            stroke.sizeDelta = new Vector2(length, 3);
            stroke.localRotation = Quaternion.Euler(0, 0, angle);
            Image bar = stroke.gameObject.AddComponent<Image>();
            PaintSurface(bar, ink, 1.5f);
            bar.raycastTarget = false;
        }

        private void CreateCategoryPill(Transform parent, ShopCategory cat, string caption)
        {
            RectTransform pill = NewUIObject("Pill_" + caption, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = currentCategory == cat;
            img.color = active ? EmeraldGreen : ScreenCreamColor;
            ApplyButtonFrame(pill.gameObject, active, EmeraldGreen);
            EnsureTouchHeight(img, parent.GetComponent<GridLayoutGroup>().cellSize.y);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(() =>
            {
                currentCategory = cat;
                ShowShop();
            });
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.05f, 0.94f, true);
            Text pTxt = AddFullText(pill, caption, 15, TextAnchor.MiddleCenter, active ? Color.white : EmeraldGreen, true);
            FitShopText(pTxt);
        }

        private static void ApplyShopIcon(Image image, IngredientSO item)
        {
            if (image == null) return;
            Sprite icon = item != null ? item.icon : null;
            if (icon == null && item != null && !string.IsNullOrEmpty(item.ingredientID))
            {
                var canonical = Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID);
                if (canonical != null) icon = canonical.icon;
            }
            image.sprite = icon;
            image.enabled = icon != null;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private void CreateProductCard(Transform parent, IngredientSO item)
        {
            RectTransform card = NewUIObject("ProdCard_" + item.ingredientID, parent).GetComponent<RectTransform>();
            Image bg = card.gameObject.AddComponent<Image>();
            bool isSelected = selectedItem == item;
            ApplySprite(bg, cardSprite, isSelected ? new Color(0.90f, 0.98f, 0.90f, 1f) : (cardSprite != null ? Color.white : CardBgLight));

            Button cardBtn = card.gameObject.AddComponent<Button>();
            cardBtn.targetGraphic = bg;
            ApplyButtonColors(cardBtn);
            cardBtn.onClick.AddListener(() =>
            {
                selectedItem = item;
                if (quantity <= 0) quantity = 1;
                ShowShop();
            });
            JuicyButton jb = card.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.03f, 0.96f, true);

            // Badge de stock actual en despensa
            int stock = GetProductStock(item, CountInPantry, out bool isColdChain);
            RectTransform sBadge = NewUIObject("StockBadge", card).GetComponent<RectTransform>();
            sBadge.anchorMin = sBadge.anchorMax = new Vector2(0.24f, 0.89f);
            sBadge.sizeDelta = new Vector2(96, 24);
            Image sbImg = sBadge.gameObject.AddComponent<Image>();
            PaintSurface(sbImg, stock > 0 ? SageLight : ScreenCreamColor, 8);
            sbImg.raycastTarget = false;
            Text sbTxt = AddFullText(sBadge, stock > 0 ? "Tienes: " + stock : "Tienes: 0", 11, TextAnchor.MiddleCenter, stock > 0 ? EmeraldGreen : MutedText, true);
            sbTxt.raycastTarget = false;

            // Badge de cadena de frío si llega congelado
            if (isColdChain)
            {
                RectTransform fBadge = NewUIObject("FrozenBadge", card).GetComponent<RectTransform>();
                fBadge.anchorMin = fBadge.anchorMax = new Vector2(0.84f, 0.90f);
                fBadge.sizeDelta = new Vector2(28, 20);
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                PaintSurface(fbImg, new Color(0.10f, 0.36f, 0.52f), 8);
                fbImg.raycastTarget = false;
                Text fbTxt = AddFullText(fBadge, "❄️", 11, TextAnchor.MiddleCenter, Color.white);
                fbTxt.raycastTarget = false;
            }

            // Sprite del ingrediente
            RectTransform irt = NewUIObject("Icon", card).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.68f);
            irt.sizeDelta = new Vector2(50, 50);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplyShopIcon(img, item);

            // Nombre del producto (auto-fit con mínimo 14 pt para no desbordar ni quedar ilegible)
            RectTransform ntr = NewUIObject("Name", card).GetComponent<RectTransform>();
            ntr.anchorMin = new Vector2(0.04f, 0.35f);
            ntr.anchorMax = new Vector2(0.96f, 0.54f);
            ntr.offsetMin = ntr.offsetMax = Vector2.zero;
            Text nameTxt = ntr.gameObject.AddComponent<Text>();
            nameTxt.font = uiFont;
            nameTxt.text = item.ingredientName;
            nameTxt.fontSize = UIFontHelper.ScaleFontSize(15, 14);
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 14;
            nameTxt.resizeTextMaxSize = Mathf.Max(15, nameTxt.fontSize);
            nameTxt.alignment = TextAnchor.MiddleCenter;
            nameTxt.color = DarkText;
            nameTxt.fontStyle = FontStyle.Bold;
            nameTxt.raycastTarget = false;

            // Precio unitario
            RectTransform ptr = NewUIObject("Price", card).GetComponent<RectTransform>();
            ptr.anchorMin = new Vector2(0.04f, 0.22f);
            ptr.anchorMax = new Vector2(0.96f, 0.36f);
            ptr.offsetMin = ptr.offsetMax = Vector2.zero;
            Text priceTxt = ptr.gameObject.AddComponent<Text>();
            priceTxt.font = uiFont;
            int cardEffectivePrice = PhoneMerchantPricing.GetEffectiveUnitPrice(item);
            string cardDiscountBadge = PhoneMerchantPricing.GetDiscountBadge(item);
            priceTxt.text = string.IsNullOrEmpty(cardDiscountBadge)
                ? ChileanCurrency.Format(cardEffectivePrice)
                : ChileanCurrency.Format(cardEffectivePrice) + " " + cardDiscountBadge;
            priceTxt.fontSize = UIFontHelper.ScaleFontSize(15, 14);
            priceTxt.alignment = TextAnchor.MiddleCenter;
            priceTxt.color = GoldenTitle;
            priceTxt.fontStyle = FontStyle.Bold;
            priceTxt.raycastTarget = false;

            // Botón inferior Agregar / Seleccionado
            RectTransform addBtnObj = NewUIObject("AddBtn", card).GetComponent<RectTransform>();
            addBtnObj.anchorMin = new Vector2(0.08f, 0.05f);
            addBtnObj.anchorMax = new Vector2(0.92f, 0.21f);
            addBtnObj.offsetMin = addBtnObj.offsetMax = Vector2.zero;
            Image addImg = addBtnObj.gameObject.AddComponent<Image>();
            PaintSurface(addImg, isSelected ? EmeraldGreen : GoldenTitle, 12);
            addImg.raycastTarget = false;
            Text addTxt = AddFullText(addBtnObj, isSelected ? "✓ Seleccionado" : "+ Seleccionar", 13, TextAnchor.MiddleCenter, Color.white, true);
            addTxt.raycastTarget = false;
            AddTextShadow(addTxt, new Color(0.08f, 0.2f, 0.08f, 0.6f), new Vector2(1f, -1f));
        }

        private void CreateDeliveryOptionCard(Transform parent, PhoneDeliveryMode mode, string title, string sub, UnityAction onSelected = null)
        {
            RectTransform card = NewUIObject("DelivCard_" + mode, parent).GetComponent<RectTransform>();
            Image bg = card.gameObject.AddComponent<Image>();
            bool active = currentDeliveryMode == mode;
            ApplySprite(bg, cardSprite, active ? new Color(0.88f, 0.98f, 0.90f, 1f) : (cardSprite != null ? Color.white : CardBgLight));
            Button b = card.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            ApplyButtonColors(b);
            b.onClick.AddListener(() =>
            {
                currentDeliveryMode = mode;
                if (onSelected != null) onSelected.Invoke();
                else ShowShop();
            });
            JuicyButton jb = card.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.03f, 0.96f, true);

            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(12, 12, 8, 8);
            vlg.spacing = 3;

            Text t1 = AddLabel(card, title, 16, TextAnchor.MiddleLeft, active ? EmeraldGreen : DarkText, true, 40);
            t1.raycastTarget = false;
            Text t2 = AddLabel(card, sub, 15, TextAnchor.MiddleLeft, MutedText, false, 48);
            t2.raycastTarget = false;
        }

        private List<IngredientSO> FilterProducts(IReadOnlyList<IngredientSO> list, ShopCategory cat)
        {
            if (cat == ShopCategory.Todos) return list.ToList();
            return list.Where(p => MatchesCategory(p, cat)).ToList();
        }

        public static bool MatchesCategory(IngredientSO p, ShopCategory cat)
        {
            if (p == null) return false;
            if (cat == ShopCategory.Todos) return true;

            string id = (p.ingredientID ?? "").ToLowerInvariant();
            // Comprable también incluye alimentos frescos como la cebolla.
            if ((cat == ShopCategory.Verduras || cat == ShopCategory.Carnes)
                && (p.category == IngredientCategory.Procesado
                    || p.category == IngredientCategory.Aderezo
                    || p.category == IngredientCategory.Conserva))
            {
                return false;
            }

            switch (cat)
            {
                case ShopCategory.Carnes:
                    return p.category == IngredientCategory.Carnico
                        || p.meatType != MeatType.None
                        || id.Contains("carne") || id.Contains("vacuno") || id.Contains("cerdo")
                        || id.Contains("pollo") || id.Contains("pescado") || id.Contains("salmon")
                        || id.Contains("vienesa") || id.Contains("bacon") || id.Contains("longaniza")
                        || id.Contains("prieta") || id.Contains("jaiba") || id.Contains("machas")
                        || id.Contains("mariscos") || id.Contains("camaron") || id.Contains("congrio")
                        || id.Contains("egg") || id.Contains("huevo") || id.Contains("cabrito");

                case ShopCategory.Verduras:
                    if (p.category == IngredientCategory.Carnico || p.meatType != MeatType.None) return false;
                    return p.category == IngredientCategory.Cultivable
                        || id.Contains("tomate") || id.Contains("cebolla") || id.Contains("choclo")
                        || id.Contains("lettuce") || id.Contains("lechuga") || id.Contains("palta")
                        || id.Contains("potato") || id.Contains("papa") || id.Contains("zapallo")
                        || id.Contains("zanahoria") || id.Contains("albahaca") || id.Contains("apple")
                        || id.Contains("banana") || id.Contains("lemon") || id.Contains("orange")
                        || id.Contains("peach") || id.Contains("cherry") || id.Contains("blueberry")
                        || id.Contains("pineapple") || id.Contains("strawberry") || id.Contains("watermelon")
                        || id.Contains("uva") || id.Contains("papaya") || id.Contains("rosas")
                        || id.Contains("walnut") || id.Contains("huesillo");

                case ShopCategory.Despensa:
                    return p.category == IngredientCategory.Comprable
                        || p.category == IngredientCategory.Conserva
                        || p.leaveningType != LeaveningType.Ninguno
                        || id.Contains("flour") || id.Contains("harina") || id.Contains("arroz")
                        || id.Contains("fideo") || id.Contains("leche") || id.Contains("azucar")
                        || id.Contains("chancaca") || id.Contains("levadura") || id.Contains("polvo")
                        || id.Contains("porotos") || id.Contains("lentejas") || id.Contains("mote")
                        || id.Contains("caldo") || id.Contains("cafe") || id.Contains("te_seco")
                        || id.Contains("aceite") || id.Contains("bread") || id.Contains("pan")
                        || id.Contains("chucrut") || id.Contains("tortilla") || id.Contains("nori")
                        || id.Contains("jam");

                case ShopCategory.Condimentos:
                    return p.category == IngredientCategory.Aderezo
                        || id.Split('_').Contains("sal") || id.Contains("pimienta") || id.Contains("oregano")
                        || id.Contains("comino") || id.Contains("aji_color") || id.Contains("aji_chileno")
                        || id.Contains("mayonesa") || id.Contains("mostaza") || id.Contains("ketchup")
                        || id.Contains("chimichurri") || id.Contains("pebre") || id.Contains("salsa")
                        || id.Contains("sauce") || id.Contains("aderezo");

                case ShopCategory.Procesados:
                    return p.category == IngredientCategory.Procesado
                        || p.preparationStage == PreparationStage.PeladoCortado
                        || p.preparationStage == PreparationStage.MolidoProcesado
                        || p.preparationStage == PreparationStage.CozinadoFinal
                        || id.Contains("picad") || id.Contains("molid") || id.Contains("desgranad")
                        || id.Contains("amasad") || id.Contains("asado") || id.Contains("frito")
                        || id.Contains("cocido") || id.Contains("pastelera") || id.Contains("pino")
                        || id.Contains("dough") || id.Contains("masa") || id.Contains("queso")
                        || id.Contains("cheese") || id.Contains("almibar");

                case ShopCategory.Semillas:
                    return id.Contains("semilla") || id.Contains("seed") || id.Contains("fertiliz");

                case ShopCategory.Decoracion:
                    return id.Contains("decor") || id.Contains("adorno") || id.Contains("planta");

                default:
                    return true;
            }
        }

        private int CalculateTotal(IngredientSO item, int qty, PhoneDeliveryMode mode)
        {
            int effectiveUnitPrice = PhoneMerchantPricing.GetEffectiveUnitPrice(item);
            if (PhoneShopPricing.TryGetTotal(effectiveUnitPrice, qty, mode, out int total)) return total;
            return effectiveUnitPrice * qty;
        }

        private void ExecutePurchase(IngredientSO item, int qty, PhoneDeliveryMode mode)
        {
            if (Shop == null) return;
            // Un doble clic en el mismo frame o en los 350 ms siguientes no debe
            // producir dos compras directas (UAT-049).
            if (Time.unscaledTime < purchaseLockUntil) return;
            purchaseLockUntil = Time.unscaledTime + 0.35f;
            bool ok = Shop.TryOrder(item, qty, mode, out string result);
            SetStatus(result);
            RefreshBadge();
            if (ok)
            {
                if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
                if (mode == PhoneDeliveryMode.Paquete) ShowPaquetes();
                else ShowShop();
            }
        }

        // =========================================================================
        // PANTALLA DE CARRITO (M4 del Manual del Teléfono): multi-producto, cobro único
        // =========================================================================
        public void ShowCart()
        {
            BeginScreen(View.Carrito, "CARRITO DE COMPRAS");
            EnsureShop();
            if (shop != null && PhoneCartService.RemoveMissing(shop.GetCatalog()) > 0)
                SetStatus("Quitamos del carrito un producto que ya no se vende.");

            List<PhoneCartLine> lines = PhoneCartService.GetLines();
            if (lines.Count == 0)
            {
                AddInfoText("Tu carrito está vacío. Agrega productos desde la Tienda Online.", 44);
                CreateButton("Ir a la Tienda Online", EmeraldGreen, ShowShop, 52);
                CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
                return;
            }

            IReadOnlyList<IngredientSO> catalog = shop != null ? shop.GetCatalog() : Array.Empty<IngredientSO>();

            AddInfoText("Productos en el carrito: " + lines.Count + ". Ajusta cantidades o quita lo que no vayas a llevar.", 40);
            bool firstCartLine = true;
            foreach (PhoneCartLine line in lines.ToList())
            {
                IngredientSO item = catalog.FirstOrDefault(i => i != null && i.ingredientID == line.itemID);
                if (item == null) continue;
                CreateCartLineCard(item, line, firstCartLine);
                firstCartLine = false;
            }

            // Modalidad de entrega para TODO el carrito (misma regla de recargo por línea que la compra directa)
            AddInfoText("MODO DE ENTREGA PARA TODO EL CARRITO:", 30);
            RectTransform deliveryRow = AddCard("CartDeliveryOptions", 112);
            HorizontalLayoutGroup dhlg = deliveryRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            dhlg.spacing = 12;
            dhlg.childControlWidth = true;
            dhlg.childForceExpandWidth = true;

            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Directo, "Entrega inmediata", $"Recibe todo al instante (+{PhoneShopPricing.DirectSurchargePercent}%)", ShowCart);
            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "Enviar como paquetes", $"Recógelo en la app Paquetes en {PhoneShopPricing.DeliverySeconds / 60} min", ShowCart);

            if (PhoneCartService.TryGetTotals(currentDeliveryMode, out int total, out string reason))
            {
                long subtotal = 0;
                foreach (PhoneCartLine line in lines)
                {
                    IngredientSO item = catalog.FirstOrDefault(i => i != null && i.ingredientID == line.itemID);
                    if (item != null)
                    {
                        int effectiveUnitPrice = PhoneMerchantPricing.GetEffectiveUnitPrice(item);
                        subtotal += (long)effectiveUnitPrice * line.quantity;
                    }
                }
                int surcharge = total - (int)subtotal;
                string surchargeLabel = currentDeliveryMode == PhoneDeliveryMode.Directo
                    ? $"Recargo entrega inmediata ({PhoneShopPricing.DirectSurchargePercent}%): "
                    : "Envío en paquete (cargo único por pedido): ";

                string comparison = PhoneShopService.CartDeliveryComparison(currentDeliveryMode, total);
                RectTransform payCard = AddCard("CartPayment", comparison == null ? 96 : 140);
                VerticalLayoutGroup pvlg = payCard.gameObject.AddComponent<VerticalLayoutGroup>();
                pvlg.childAlignment = TextAnchor.MiddleLeft;
                pvlg.childControlWidth = true;
                pvlg.childControlHeight = true;
                pvlg.childForceExpandWidth = true;
                pvlg.childForceExpandHeight = false;
                pvlg.spacing = 2;
                pvlg.padding = new RectOffset(12, 12, 8, 8);
                if (comparison != null)
                    AddLabel(payCard, comparison, 16, TextAnchor.MiddleLeft, EmeraldGreen, true, 42);
                AddLabel(payCard, "Subtotal: " + ChileanCurrency.Format((int)subtotal), 15, TextAnchor.MiddleLeft, DarkText, false, 22);
                AddLabel(payCard, surchargeLabel + ChileanCurrency.Format(surcharge), 15, TextAnchor.MiddleLeft, MutedText, false, 22);
                AddLabel(payCard, "Total a pagar: " + ChileanCurrency.Format(total), 17, TextAnchor.MiddleLeft, EmeraldGreen, true, 28);

                int availableCoins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                if (availableCoins < total)
                {
                    AddInfoText("Te faltan " + ChileanCurrency.Format(total - availableCoins) + " para completar este pedido.", 38);
                }
                CreateButton("Confirmar compra del carrito (" + ChileanCurrency.Format(total) + ")",
                    availableCoins >= total ? EmeraldGreen : MutedText, ExecuteCartCheckout, 56);
            }
            else
            {
                AddInfoText("Revisa tu carrito: " + reason, 40);
            }

            CreateButton("Seguir comprando", new Color(0.25f, 0.45f, 0.65f, 1f), ShowShop, 48);
        }

        private void CreateCartLineCard(IngredientSO item, PhoneCartLine line, bool firstLine)
        {
            RectTransform card = AddCard("CartLine_" + item.ingredientID, 132);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(12, 12, 8, 8);

            RectTransform infoRow = NewUIObject("InfoRow", card).GetComponent<RectTransform>();
            LayoutElement irLe = infoRow.gameObject.AddComponent<LayoutElement>();
            irLe.preferredHeight = 44;
            irLe.minHeight = 44;
            irLe.flexibleWidth = 1f;
            HorizontalLayoutGroup irhlg = infoRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            irhlg.childAlignment = TextAnchor.MiddleLeft;
            irhlg.childControlWidth = true;
            irhlg.childControlHeight = true;
            irhlg.childForceExpandWidth = false;
            irhlg.childForceExpandHeight = true;
            irhlg.spacing = 8;

            RectTransform icon = NewUIObject("Icon", infoRow).GetComponent<RectTransform>();
            LayoutElement iconLe = icon.gameObject.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 40;
            iconLe.minWidth = 40;
            iconLe.preferredHeight = 40;
            iconLe.minHeight = 40;
            Image iconImg = icon.gameObject.AddComponent<Image>();
            ApplyShopIcon(iconImg, item);

            RectTransform nameCol = NewUIObject("NameCol", infoRow).GetComponent<RectTransform>();
            LayoutElement ncLe = nameCol.gameObject.AddComponent<LayoutElement>();
            ncLe.flexibleWidth = 1f;
            ncLe.minHeight = 40;
            ncLe.preferredHeight = 40;
            VerticalLayoutGroup ncVlg = nameCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ncVlg.childAlignment = TextAnchor.MiddleLeft;
            ncVlg.childControlWidth = true;
            ncVlg.childControlHeight = true;
            ncVlg.childForceExpandWidth = true;
            ncVlg.childForceExpandHeight = false;
            ncVlg.spacing = 0;
            AddLabel(nameCol, item.ingredientName, 16, TextAnchor.MiddleLeft, DarkText, true, 22);
            string cartUnitPriceLabel = ChileanCurrency.Format(PhoneMerchantPricing.GetEffectiveUnitPrice(item)) + " c/u";
            string cartDiscountBadge = PhoneMerchantPricing.GetDiscountBadge(item);
            if (!string.IsNullOrEmpty(cartDiscountBadge)) cartUnitPriceLabel += " (" + cartDiscountBadge + ")";
            AddLabel(nameCol, cartUnitPriceLabel, 15, TextAnchor.MiddleLeft, MutedText, false, 16);

            int lineTotal = CalculateTotal(item, line.quantity, currentDeliveryMode);
            if (currentDeliveryMode == PhoneDeliveryMode.Paquete && !firstLine)
                lineTotal -= PhoneShopPricing.ParcelFlatFee;
            RectTransform lineTotalRt = NewUIObject("LineTotal", infoRow).GetComponent<RectTransform>();
            LayoutElement ltLe = lineTotalRt.gameObject.AddComponent<LayoutElement>();
            ltLe.preferredWidth = 96;
            ltLe.minWidth = 96;
            ltLe.preferredHeight = 40;
            ltLe.minHeight = 40;
            Text ltText = lineTotalRt.gameObject.AddComponent<Text>();
            ltText.font = uiFont;
            ltText.text = ChileanCurrency.Format(lineTotal);
            ltText.fontSize = 15;
            ltText.fontStyle = FontStyle.Bold;
            ltText.alignment = TextAnchor.MiddleRight;
            ltText.color = GoldenTitle;
            ltText.horizontalOverflow = HorizontalWrapMode.Overflow;
            ltText.verticalOverflow = VerticalWrapMode.Truncate;
            ltText.raycastTarget = false;

            RectTransform qtyRow = NewUIObject("QtyRow", card).GetComponent<RectTransform>();
            LayoutElement qrLe = qtyRow.gameObject.AddComponent<LayoutElement>();
            qrLe.preferredHeight = 40;
            qrLe.minHeight = 40;
            qrLe.flexibleWidth = 1f;
            HorizontalLayoutGroup qhlg = qtyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            qhlg.childAlignment = TextAnchor.MiddleCenter;
            qhlg.childControlWidth = true;
            qhlg.childControlHeight = true;
            qhlg.childForceExpandWidth = true;
            qhlg.childForceExpandHeight = true;
            qhlg.spacing = 8;

            CreateSmallPillButton(qtyRow, "-", () =>
            {
                // R: el botón - solo ajusta la cantidad; la línea se quita con "✕ Quitar".
                if (line.quantity > 1) PhoneCartService.SetQuantity(item.ingredientID, line.quantity - 1, out _);
                ShowCart();
            }, new Color(0.85f, 0.38f, 0.32f, 1f), 36f);

            CreateSmallPillButton(qtyRow, line.quantity + " un.", () => ShowCart(), MutedText, 36f);

            CreateSmallPillButton(qtyRow, "+", () =>
            {
                if (!PhoneCartService.SetQuantity(item.ingredientID, line.quantity + 1, out string limitMsg)) SetStatus(limitMsg);
                ShowCart();
            }, EmeraldGreen, 36f);

            CreateSmallPillButton(qtyRow, "✕ Quitar", () =>
            {
                PhoneCartService.Remove(item.ingredientID, out _);
                ShowCart();
            }, new Color(0.5f, 0.5f, 0.55f, 1f), 36f);
        }

        private void ExecuteCartCheckout()
        {
            if (Shop == null) return;
            if (Time.unscaledTime < checkoutLockUntil) return;
            checkoutLockUntil = Time.unscaledTime + 0.5f;
            bool ok = Shop.TryCheckoutCart(currentDeliveryMode, out string result, out List<PhoneShopOrder> created);
            SetStatus(result);
            RefreshBadge();
            if (!ok || created == null || created.Count == 0)
            {
                ShowCart();
                return;
            }
            lastCheckoutOrders.Clear();
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
            int sum = 0;
            foreach (PhoneShopOrder order in created)
            {
                lastCheckoutOrders.Add(order);
                sum += order.totalPaid;
            }
            lastCheckoutTotal = sum;
            lastCheckoutMode = currentDeliveryMode;
            ShowOrderResult();
        }

        // =========================================================================
        // PANTALLA DE RESULTADO DE COMPRA (boleta del carrito)
        // =========================================================================
        public void ShowOrderResult()
        {
            BeginScreen(View.CarritoResultado, "PEDIDO CONFIRMADO");
            EnsureShop();

            AddInfoText(lastCheckoutMode == PhoneDeliveryMode.Paquete
                ? "Tu pedido quedó confirmado. Recógelo en la app Paquetes del teléfono en 2 minutos."
                : "Tu compra quedó confirmada. Los productos ya están en tu inventario."
                    + PhoneShopService.FrozenNotice(lastCheckoutOrders.Select(o => o.itemName), lastCheckoutOrders.Select(o => o.itemID)), 72);

            RectTransform receipt = AddCard("ReceiptCard", 78 + lastCheckoutOrders.Count * 24);
            VerticalLayoutGroup rvlg = receipt.gameObject.AddComponent<VerticalLayoutGroup>();
            rvlg.childAlignment = TextAnchor.UpperLeft;
            rvlg.childControlWidth = true;
            rvlg.childControlHeight = true;
            rvlg.childForceExpandWidth = true;
            rvlg.childForceExpandHeight = false;
            rvlg.spacing = 2;
            rvlg.padding = new RectOffset(12, 12, 8, 8);

            AddLabel(receipt, "BOLETA DEL TELÉFONO · " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"), 15, TextAnchor.MiddleLeft, MutedText, false, 22);
            foreach (PhoneShopOrder order in lastCheckoutOrders)
            {
                AddLabel(receipt, order.quantity + "x " + order.itemName + "  —  " + ChileanCurrency.Format(order.totalPaid), 15, TextAnchor.MiddleLeft, DarkText, false, 24);
            }
            AddLabel(receipt, "Total pagado: " + ChileanCurrency.Format(lastCheckoutTotal), 17, TextAnchor.MiddleLeft, EmeraldGreen, true, 28);

            if (lastCheckoutMode == PhoneDeliveryMode.Paquete)
            {
                CreateButton("Ver Mis Pedidos en Camino", new Color(0.25f, 0.45f, 0.65f, 1f), ShowPaquetes, 50);
            }
            CreateButton("Volver a la Tienda Online", EmeraldGreen, ShowShop, 50);
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        // =========================================================================
        // PANTALLA 3: PAQUETES Y ENTREGAS (Mockup 1 Panel 3)
        // =========================================================================
        public void ShowPaquetes()
        {
            BeginScreen(View.Paquetes, "PAQUETES Y ENTREGAS");

            EnsureShop();
            IReadOnlyList<PhoneShopOrder> orders = shop != null ? shop.GetOrders() : Array.Empty<PhoneShopOrder>();
            var activeOrders = orders.Where(o => o != null && o.status != PhoneOrderStatus.Entregado).ToList();

            if (activeOrders.Count == 0)
            {
                RectTransform emptyCard = AddCard("EmptyParcelsCard", 140);
                VerticalLayoutGroup evlg = emptyCard.gameObject.AddComponent<VerticalLayoutGroup>();
                evlg.childAlignment = TextAnchor.MiddleCenter;
                evlg.childControlWidth = true;
                evlg.childControlHeight = false;
                evlg.childForceExpandWidth = true;
                evlg.childForceExpandHeight = false;
                evlg.spacing = 8;
                evlg.padding = new RectOffset(16, 16, 16, 16);

                AddLabel(emptyCard, "No tienes pedidos en camino.", 17, TextAnchor.MiddleCenter, DarkText, true, 28);
                AddLabel(emptyCard, "Compra en la Tienda Online y tus ingredientes llegarán en paquete.", 14, TextAnchor.MiddleCenter, MutedText, false, 48);

                CreateButton("Ir a la Tienda Online", EmeraldGreen, ShowShop, 48);
            }
            else
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                int readyCount = activeOrders.Count(o => o.availableAtUtc <= now);
                if (readyCount > 1)
                {
                    CreateButton("Recoger los " + readyCount + " paquetes listos", EmeraldGreen, () =>
                    {
                        string msg = "La tienda no está disponible.";
                        if (Shop != null) Shop.TryClaimAllReady(out msg);
                        SetStatus(msg);
                        RefreshBadge();
                        ShowPaquetes();
                    }, 50);
                }
                foreach (PhoneShopOrder order in activeOrders)
                {
                    CreateOrderCard(order, now);
                }
            }

            // Historial de entregas recientes
            var delivered = orders.Where(o => o != null && o.status == PhoneOrderStatus.Entregado).Take(4).ToList();
            if (delivered.Count > 0)
            {
                AddInfoText("HISTORIAL DE PEDIDOS ENTREGADOS:", 28);
                foreach (PhoneShopOrder done in delivered)
                {
                    RectTransform hCard = AddCard("Delivered_" + done.orderID, 48);
                    AddLabel(hCard, $"✓ {done.quantity}x {done.itemName} (Recibido)", 14, TextAnchor.MiddleLeft, new Color(0.2f, 0.5f, 0.25f, 1f), false, 48);
                }
            }
        }

        private void CreateOrderCard(PhoneShopOrder order, long now)
        {
            RectTransform card = AddCard("OrderCard_" + order.orderID, 128);
            VerticalLayoutGroup cvlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = true;
            cvlg.childForceExpandWidth = true;
            cvlg.childForceExpandHeight = false;
            cvlg.spacing = 6;
            cvlg.padding = new RectOffset(14, 14, 12, 12);

            long remaining = Math.Max(0, order.availableAtUtc - now);
            bool isReady = remaining == 0;

            string title = $"{order.quantity}x {order.itemName}";
            AddLabel(card, title, 17, TextAnchor.MiddleLeft, DarkText, true, 26);

            string statusText = isReady ? "¡Listo para retirar!" : $"Llegada estimada en: {remaining / 60:D2}:{remaining % 60:D2}";
            Text orderStatus = AddLabel(card, statusText, 14, TextAnchor.MiddleLeft, isReady ? EmeraldGreen : GoldenTitle, true, 22);
            parcelRefreshers.Add(utc =>
            {
                long seconds = Math.Max(0, order.availableAtUtc - utc);
                bool readyNow = seconds == 0;
                orderStatus.text = readyNow ? "¡Listo para retirar!" : $"Llegada estimada en {seconds / 60:D2}:{seconds % 60:D2}";
                if (readyNow != isReady) rebuildParcels = true;
            });

            RectTransform actionsRow = NewUIObject("ActionsRow", card).GetComponent<RectTransform>();
            HorizontalLayoutGroup ahlg = actionsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            ahlg.spacing = 10;
            ahlg.childControlWidth = true;
            ahlg.childForceExpandWidth = true;
            LayoutElement ale = actionsRow.gameObject.AddComponent<LayoutElement>();
            ale.minHeight = 40;
            ale.preferredHeight = 40;

            if (isReady)
            {
                CreateSmallPillButton(actionsRow, "Abrir / Recoger Paquete", () =>
                {
                    string msg = "La tienda no está disponible.";
                    if (Shop != null && Shop.TryClaim(order.orderID, out msg))
                    {
                        SetStatus(msg);
                        RefreshBadge();
                        ShowPaquetes();
                    }
                    else
                    {
                        SetStatus(msg);
                    }
                }, EmeraldGreen, 40f);
            }
            else
            {
                string acelerarLabel = $"Acelerar (-{PhoneShopService.ExpressSecondsSaved}s · {ChileanCurrency.Format(PhoneShopService.ExpressAccelerationCost)})";
                CreateSmallPillButton(actionsRow, acelerarLabel, () =>
                {
                    string msg = "La tienda no está disponible.";
                    if (Shop != null && Shop.TryAccelerateOrderWithFee(order.orderID, out msg))
                    {
                        SetStatus(msg);
                        ShowPaquetes();
                    }
                    else
                    {
                        SetStatus(msg);
                    }
                }, new Color(0.92f, 0.55f, 0.2f, 1f), 40f);
            }
        }

        // =========================================================================
        // PANTALLA 4: RADIO ELQUI - UNA SOLA APP
        // =========================================================================
        public void ShowMusic()
        {
            RenderUnifiedMusic();
        }

        private void MakeCircleControl(Transform parent, string sym, float size, UnityAction click, bool isHighlighted = false)
        {
            RectTransform circle = NewUIObject("Ctrl_" + sym, parent).GetComponent<RectTransform>();
            circle.sizeDelta = new Vector2(size, size);
            LayoutElement cle = circle.gameObject.AddComponent<LayoutElement>();
            cle.minWidth = cle.preferredWidth = size;
            cle.minHeight = cle.preferredHeight = size;

            Image img = circle.gameObject.AddComponent<Image>();
            img.color = isHighlighted ? RadioElquiGreen : new Color(0.22f, 0.25f, 0.30f, 1f);
            ApplyButtonFrame(circle.gameObject, true);
            Button b = circle.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(click);
            Text ctrlTxt = AddFullText(circle, sym, Mathf.RoundToInt(size * 0.48f), TextAnchor.MiddleCenter, Color.white, true);
            ctrlTxt.raycastTarget = false;
        }

        // =========================================================================
        // PANTALLA 5: CHAT SOCIAL (Mockup 2 Panel 5 & Mockup 1 Panel 5)
        // =========================================================================
        public void ShowChat()
        {
            BeginScreen(View.Chat, "CHAT SOCIAL");

            // Pestañas Superiores de Navegación Social
            RectTransform subtabs = AddCard("SocialSubtabs", 44);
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
                RectTransform contactsRow = AddCard("ContactsRow", 52);
                HorizontalLayoutGroup chlg = contactsRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                chlg.spacing = 8;
                chlg.childControlWidth = true;
                chlg.childForceExpandWidth = true;

                CreateContactSelectorPill(contactsRow, "Sofía");
                CreateContactSelectorPill(contactsRow, "Diego Serena");
                CreateContactSelectorPill(contactsRow, "Elena");
                CreateContactSelectorPill(contactsRow, "Lucas");
                if (activeChatContact != "Sofía" && activeChatContact != "Diego Serena" && activeChatContact != "Elena" && activeChatContact != "Lucas")
                {
                    CreateContactSelectorPill(contactsRow, activeChatContact);
                }

                // Cabecera del Contacto Activo
                RectTransform chatHeader = AddCard("ActiveChatHeader", 72);
                HorizontalLayoutGroup hhlg = chatHeader.gameObject.AddComponent<HorizontalLayoutGroup>();
                hhlg.childAlignment = TextAnchor.MiddleLeft;
                hhlg.childControlWidth = false;
                hhlg.childForceExpandWidth = false;
                hhlg.spacing = 16;
                hhlg.padding = new RectOffset(16, 16, 12, 12);

                RectTransform avObj = NewUIObject("AvContact", chatHeader).GetComponent<RectTransform>();
                avObj.sizeDelta = new Vector2(56, 56);
                Image asImg = avObj.gameObject.AddComponent<Image>();
                Sprite contactAvatar = GetContactAvatar(activeChatContact);
                ApplyIconSprite(asImg, contactAvatar);
                asImg.preserveAspect = true;
                asImg.type = Image.Type.Simple;

                RectTransform infoCol = NewUIObject("InfoCol", chatHeader).GetComponent<RectTransform>();
                infoCol.sizeDelta = new Vector2(280, 56);
                VerticalLayoutGroup ivlg = infoCol.gameObject.AddComponent<VerticalLayoutGroup>();
                ivlg.childAlignment = TextAnchor.MiddleLeft;
                ivlg.childControlWidth = true;
                ivlg.childControlHeight = true;
                ivlg.childForceExpandWidth = true;
                ivlg.childForceExpandHeight = false;
                ivlg.spacing = 4;
                ivlg.padding = new RectOffset(8, 8, 4, 4);

                AddLabel(infoCol, activeChatContact, 20, TextAnchor.MiddleLeft, EmeraldGreen, true, 28);
                AddLabel(infoCol, "Conversación local guardada", 14, TextAnchor.MiddleLeft, MutedText, false, 18);

                // Mensajes Predeterminados del Contacto
                ShowContactDefaultGreeting(activeChatContact);

                // Mensajes de este hilo específico (Aislamiento por threadID)
                EnsureShop();
                var threadMsgs = shop != null ? shop.GetMessagesForThread(activeChatContact) : new List<PhoneChatMessage>();
                foreach (PhoneChatMessage msg in threadMsgs.TakeLast(12))
                {
                    if (msg != null && !string.IsNullOrWhiteSpace(msg.body))
                    {
                        // CreateChatBubble recibe "incoming" (mensaje del contacto), no isPlayerMessage.
                        CreateChatBubble(msg.body, !msg.isPlayerMessage);
                    }
                }

                // Indicador de mensajes adicionales
                if (threadMsgs.Count > 12)
                {
                    // Tres etiquetas (28 + 18 + 22), dos espacios y el relleno de ambos grupos.
                    LayoutElement headerLayout = chatHeader.GetComponent<LayoutElement>();
                    headerLayout.minHeight = headerLayout.preferredHeight = 108;
                    AddLabel(infoCol, $"+ {threadMsgs.Count - 12} más", 12, TextAnchor.MiddleLeft, MutedText, false, 22);
                }

                // Fila de Reacciones Rápidas Interactivas
                RectTransform quickRow = AddCard("QuickReactionsRow", 48);
                HorizontalLayoutGroup qhlg = quickRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                qhlg.spacing = 8;
                qhlg.childControlWidth = true;
                qhlg.childForceExpandWidth = true;

                CreateSmallPillButton(quickRow, "¡Hola!", () =>
                {
                    if (Shop != null) Shop.SaveLocalMessage("¡Hola " + activeChatContact + "! Qué bueno saber de ti.", activeChatContact, out _);
                    ShowChat();
                }, SageLight, 38f);

                CreateSmallPillButton(quickRow, "¡Menú!", () =>
                {
                    if (Shop != null) Shop.SaveLocalMessage("¡Acabo de preparar un nuevo plato especial en la cocina!", activeChatContact, out _);
                    ShowChat();
                }, SageLight, 38f);

                CreateSmallPillButton(quickRow, "¡Gracias!", () =>
                {
                    if (Shop != null) Shop.SaveLocalMessage("¡Muchas gracias por visitar Villa del Chef! Siempre bienvenido/a.", activeChatContact, out _);
                    ShowChat();
                }, SageLight, 38f);

                // Indicador de cantidad de mensajes
                RectTransform statusRow = AddCard("MessageStatusRow", 24);
                HorizontalLayoutGroup shlg = statusRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                shlg.spacing = 4;
                shlg.childControlWidth = true;
                shlg.childForceExpandWidth = true;
                Text statusText = AddLabel(statusRow, $" {threadMsgs.Count} mensajes", 12, TextAnchor.MiddleLeft, MutedText, false, 16);

                // Barra de Escritura de Mensajes (Composer)
                RectTransform composer = AddCard("MessageComposer", 64);
                InputField input = AddInputField(composer, "Escribe un mensaje...");

                // onSubmit también llega con el «Listo» del teclado de Android; perder el foco no envía.
                input.onSubmit.AddListener((val) =>
                {
                    if (!string.IsNullOrWhiteSpace(val) && Shop != null)
                    {
                        Shop.SaveLocalMessage(val, activeChatContact, out _);
                        ShowChat();
                    }
                });

                RectTransform sendBtn = NewUIObject("SendBtn", composer).GetComponent<RectTransform>();
                sendBtn.anchorMin = sendBtn.anchorMax = new Vector2(1f, 0.5f);
                sendBtn.sizeDelta = new Vector2(56, 44);
                sendBtn.anchoredPosition = new Vector2(-16, 0);
                Image sImg = sendBtn.gameObject.AddComponent<Image>();
                Color sendBg = Color.Lerp(EmeraldGreen, ScreenCreamColor, 0.35f);
                sImg.color = sendBg;
                ApplyButtonFrame(sendBtn.gameObject, true);
                Color sendTextColor = GetButtonTextColor(sendBg);
                Text sendTxt = AddFullText(sendBtn, "Enviar", 16, TextAnchor.MiddleCenter, sendTextColor, true);
                sendTxt.font = uiFont;
                sendTxt.fontStyle = FontStyle.Bold;
                sendTxt.raycastTarget = false;
                AddTextShadow(sendTxt, sendTextColor == Color.white ? new Color(0f, 0f, 0f, 0.40f) : new Color(0.08f, 0.16f, 0.08f, 0.40f), new Vector2(1f, -1f));
                Button sb = sendBtn.gameObject.AddComponent<Button>();
                sb.targetGraphic = sImg;
                ApplyButtonColors(sb);
                sb.onClick.AddListener(() =>
                {
                    if (!string.IsNullOrWhiteSpace(input.text) && Shop != null)
                    {
                        Shop.SaveLocalMessage(input.text, activeChatContact, out _);
                        ShowChat();
                    }
                });
                JuicyButton sjb = sendBtn.gameObject.AddComponent<JuicyButton>();
                sjb.Configure(1.06f, 0.94f, true);
            }
            else
            {
                // Directorio de Amigos y Comerciantes Reales de la Villa
                bool cityAllowed = VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _);
                CreateFriendDirectoryCard("Sofía", "Decoradora & Paisajista", cityAllowed ? "Plaza Central" : "Restaurante y Jardín", GetContactAvatar("Sofía"));
                CreateFriendDirectoryCard("Diego Serena", "Crítico Gastronómico", cityAllowed ? "Avenida Las Delicias" : "Villa del Chef", GetContactAvatar("Diego Serena"));
                CreateFriendDirectoryCard("Elena", "Agricultora de la Villa", cityAllowed ? "Puesto de Verduras" : "Tienda Online", GetContactAvatar("Elena"));
                CreateFriendDirectoryCard("Lucas", "Carpintero & Constructor", cityAllowed ? "Taller de la Villa" : "Taller de Carpintería", GetContactAvatar("Lucas"));
                CreateFriendDirectoryCard("Bruno", "Maestro Carnicero", cityAllowed ? "Puesto de Carnes" : "Tienda Online", GetContactAvatar("Bruno"));
                CreateFriendDirectoryCard("Amelia", "Proveedora de Cocinas", "Bazar de Equipamiento", GetContactAvatar("Amelia"));
                CreateFriendDirectoryCard("Marina", "Pescadora Artesanal", cityAllowed ? "Muelle Local" : "Envío de Mariscos", GetContactAvatar("Marina"));
                CreateFriendDirectoryCard("Tomás", "Panadero Artesanal", cityAllowed ? "Panadería de la Villa" : "Panadería Artesanal", GetContactAvatar("Tomás"));
            }
        }

        private void CreateContactSelectorPill(Transform parent, string contact)
        {
            RectTransform pill = NewUIObject("Contact_" + contact, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = activeChatContact == contact;
            Color bg = active
                ? Color.Lerp(EmeraldGreen, ScreenCreamColor, 0.28f)
                : Color.Lerp(SageLight, ScreenCreamColor, 0.58f);
            img.color = bg;
            ApplyButtonFrame(pill.gameObject, active);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(() =>
            {
                activeChatContact = contact;
                ShowChat();
            });
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.95f, true);
            Color textColor = GetButtonTextColor(bg);
            Text cTxt = AddFullText(pill, contact, 14, TextAnchor.MiddleCenter, textColor, active);
            cTxt.raycastTarget = false;
            AddTextShadow(cTxt, textColor == Color.white ? new Color(0f, 0f, 0f, 0.38f) : new Color(0.08f, 0.16f, 0.08f, 0.35f), new Vector2(1f, -1f));
        }

        private Sprite GetContactAvatar(string contact)
        {
            if (string.IsNullOrWhiteSpace(contact)) return avatarSofia;
            Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(contact);
            if (portrait != null) return portrait;

            string norm = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(contact);
            Sprite fallback = (Resources.Load<Sprite>("UI/Phone/Avatars/" + norm) is var spriteRef && spriteRef != null ? spriteRef
                           : Resources.Load<Sprite>("UI/Phone/avatar_" + norm));
            if (fallback != null) return fallback;

            if (norm == "diego_serena") return avatarDiegoSerena;
            if (norm == "elena") return avatarElena;
            if (norm == "lucas") return avatarLucas;
            if (norm == "bruno") return avatarBruno;
            if (norm == "amelia") return avatarAmelia;
            if (norm == "marina") return avatarMarina;
            if (norm == "tomas") return avatarTomas;
            return avatarSofia;
        }

        public static string ResolveContactDefaultGreeting(string contactIdOrName, string fallbackGreeting = "")
        {
            string norm = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(contactIdOrName);
            if (string.IsNullOrEmpty(norm)) return fallbackGreeting ?? string.Empty;
            return PersonalityDatabase.GetLine(norm, PersonalityDatabase.TelefonoChat, fallbackGreeting);
        }

        private void ShowContactDefaultGreeting(string contact)
        {
            string norm = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(contact);
            string personalityGreeting = ResolveContactDefaultGreeting(norm, string.Empty);
            if (!string.IsNullOrEmpty(personalityGreeting))
            {
                CreateChatBubble(personalityGreeting, true);
                return;
            }

            if (norm == "sofia")
            {
                CreateChatBubble("¡Hola chef! Vi cómo quedó la cocina y está bellísima.", true);
                CreateChatBubble("Acuérdate de descongelar las carnes si las compraste por paquete.", true);
            }
            else if (norm == "diego_serena")
            {
                CreateChatBubble("Saludos, chef. He probado platos por todas partes y los tuyos prometen.", true);
                CreateChatBubble("Avísame cuando tengas la terraza lista para una crítica de 5 estrellas.", true);
            }
            else if (norm == "elena")
            {
                CreateChatBubble("¡Hola Chef! Hoy coseché verduras y hortalizas frescas en la huerta.", true);
                CreateChatBubble("Los choclos y tomates tiernos le darán un toque campestre a tus platos.", true);
            }
            else if (norm == "lucas")
            {
                CreateChatBubble("¡Buenas tardes Chef! Estuve tallando muebles y mostradores de roble.", true);
                CreateChatBubble("Cuando quieras remodelar o encargar estanterías resistentes, cuenta conmigo.", true);
            }
            else if (norm == "bruno")
            {
                bool cityAllowed = VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _);
                CreateChatBubble(cityAllowed
                    ? "¡Saludos Chef! Los mejores cortes de vacuno y costillares ya están en el puesto."
                    : "¡Saludos Chef! Los mejores cortes de vacuno y costillares ya están listos en la tienda.", true);
                CreateChatBubble(cityAllowed
                    ? "Esa parrilla de Villa del Chef va a hacer historia en la ciudad."
                    : "Esa parrilla de Villa del Chef va a hacer historia.", true);
            }
            else if (norm == "amelia")
            {
                CreateChatBubble("¡Hola colega! Te tengo reservada maquinaria industrial y menaje de acero para la cocina.", true);
            }
            else if (norm == "marina")
            {
                CreateChatBubble("¡Hola Chef! Salmón fresco y mariscos recién llegados para tu menú.", true);
            }
            else if (norm == "tomas")
            {
                CreateChatBubble("¡Aroma a pan caliente! Harina pura y panecillos dorados listos para tus recetas.", true);
            }
            else
            {
                bool cityAllowed = VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _);
                CreateChatBubble(cityAllowed
                    ? "¡Hola querido chef! La Plaza Gabriela Mistral se llena de vida con el aroma de tus recetas."
                    : "¡Hola querido chef! El restaurante se llena de vida con el aroma de tus recetas.", true);
            }
        }

        private void CreateChatBubble(string text, bool incoming)
        {
            RectTransform row = AddCard(incoming ? "BubbleIn" : "BubbleOut", 58, incoming ? ScreenCreamColor : SageLight, incoming ? bubbleInSprite : bubbleOutSprite);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            hlg.childControlWidth = false;
            hlg.childForceExpandWidth = false;
            hlg.padding = new RectOffset(14, 14, 8, 8);

            Text label = AddLabel(row, text, 15, incoming ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight, DarkText, false, 44);
            label.rectTransform.sizeDelta = new Vector2(340, 44);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private void CreateSocialTabPill(Transform parent, string title, bool active, UnityAction click)
        {
            RectTransform pill = NewUIObject("Subtab_" + title, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            Color bg = active
                ? Color.Lerp(EmeraldGreen, ScreenCreamColor, 0.28f)
                : Color.Lerp(SageLight, ScreenCreamColor, 0.58f);
            img.color = bg;
            ApplyButtonFrame(pill.gameObject, active);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(click);
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.95f, true);
            Color textColor = GetButtonTextColor(bg);
            Text sTxt = AddFullText(pill, title, 15, TextAnchor.MiddleCenter, textColor, active);
            sTxt.raycastTarget = false;
            AddTextShadow(sTxt, textColor == Color.white ? new Color(0f, 0f, 0f, 0.38f) : new Color(0.08f, 0.16f, 0.08f, 0.35f), new Vector2(1f, -1f));
        }

        private void CreateFriendDirectoryCard(string name, string role, string location, Sprite avatar)
        {
            RectTransform card = AddCard("Friend_" + name, 72);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = false;
            hlg.childForceExpandWidth = false;
            hlg.spacing = 12;
            hlg.padding = new RectOffset(12, 12, 8, 8);

            RectTransform av = NewUIObject("Avatar", card).GetComponent<RectTransform>();
            av.sizeDelta = new Vector2(48, 48);
            Image avImg = av.gameObject.AddComponent<Image>();
            ApplyIconSprite(avImg, avatar);
            avImg.preserveAspect = true;
            avImg.raycastTarget = false;

            RectTransform col = NewUIObject("Col", card).GetComponent<RectTransform>();
            col.sizeDelta = new Vector2(200, 52);
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;

            Text nLabel = AddLabel(col, name, 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            nLabel.raycastTarget = false;
            Text rLabel = AddLabel(col, role + " · " + location, 13, TextAnchor.MiddleLeft, MutedText, false, 20);
            rLabel.raycastTarget = false;

            CreateSmallPillButton(card, "Chat", () =>
            {
                activeChatContact = name;
                currentChatSubtab = ChatSubtab.Conversaciones;
                ShowChat();
            }, EmeraldGreen, 38f);
        }

        // =========================================================================
        // PANTALLA 6: MI PERFIL (Mockup 'Mi perfil')
        // =========================================================================
        public void ShowProfile()
        {
            BeginScreen(View.Perfil, "MI PERFIL");

            // 1. Obtener datos del jugador y su personaje activo
            string charId = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.selectedPlayerCharacterID : null);
            if (string.IsNullOrEmpty(charId)) charId = "alex";
            CharacterSO playerSO = Resources.Load<CharacterSO>("Characters/" + charId);
            string playerName = playerSO != null ? playerSO.displayName : ((SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null ? saveManagerRef2.SaveData?.playerName : null) ?? "Chef Principal");

            CharacterOutfit currentOutfit = (SaveManager.Instance is var saveManagerRef3 && saveManagerRef3 != null ? saveManagerRef3.SaveData?.selectedChefOutfit : (CharacterOutfit?)null) ?? CharacterOutfit.ChefBlack;

            int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;
            int currExp = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentExperience : 0;
            int reqExp = ProgressionManager.Instance != null ? ProgressionManager.Instance.GetExperienceRequiredForLevel(level) : 100;
            if (reqExp <= 0) reqExp = 100;
            float xpFraction = Mathf.Clamp01((float)currExp / reqExp);

            // Sprite del avatar según el atuendo activo
            Sprite profSprite = null;
            if (playerSO != null)
            {
                if (currentOutfit == CharacterOutfit.ChefBlack && playerSO.blackChefPreview != null)
                    profSprite = playerSO.blackChefPreview;
                else if (currentOutfit == CharacterOutfit.ChefWhite && playerSO.whiteChefPreview != null)
                    profSprite = playerSO.whiteChefPreview;
                else if (currentOutfit == CharacterOutfit.Normal && playerSO.normalPreview != null)
                    profSprite = playerSO.normalPreview;
                else if (playerSO.portrait != null)
                    profSprite = playerSO.portrait;
                else if (playerSO.normalMovementSprites != null && playerSO.normalMovementSprites.Length > 0)
                    profSprite = playerSO.normalMovementSprites[0];
            }
            if (profSprite == null)
            {
                profSprite = (VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(charId) is var spriteRef && spriteRef != null ? spriteRef : avatarChef);
            }

            // =========================================================================
            // TARJETA 1: HERO CARD (Identidad del Chef & Progreso de Nivel)
            // =========================================================================
            RectTransform heroCard = AddCard("ProfileHeroCard", 132, CardBgLight);
            HorizontalLayoutGroup hlg = heroCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 14;
            hlg.padding = new RectOffset(12, 12, 10, 10);

            // Marco del Avatar (86x86)
            RectTransform avFrame = NewUIObject("AvatarFrame", heroCard).GetComponent<RectTransform>();
            LayoutElement avLe = avFrame.gameObject.AddComponent<LayoutElement>();
            avLe.minWidth = 86;
            avLe.preferredWidth = 86;
            avLe.minHeight = 86;
            avLe.preferredHeight = 86;
            avLe.flexibleWidth = 0;
            avLe.flexibleHeight = 0;

            Image avFrameImg = avFrame.gameObject.AddComponent<Image>();
            PaintSurface(avFrameImg, new Color(0.92f, 0.89f, 0.84f, 1f), 12f);

            // Imagen interior del Avatar
            RectTransform avObj = NewUIObject("ChefAvatar", avFrame).GetComponent<RectTransform>();
            avObj.anchorMin = new Vector2(0.06f, 0.06f);
            avObj.anchorMax = new Vector2(0.94f, 0.94f);
            avObj.offsetMin = Vector2.zero;
            avObj.offsetMax = Vector2.zero;
            Image aImg = avObj.gameObject.AddComponent<Image>();
            ApplyIconSprite(aImg, profSprite);
            aImg.preserveAspect = true;
            aImg.raycastTarget = false;

            // Badge de Nivel en la esquina del avatar
            RectTransform lvlBadge = NewUIObject("LevelBadge", avFrame).GetComponent<RectTransform>();
            lvlBadge.anchorMin = new Vector2(0.48f, 0f);
            lvlBadge.anchorMax = new Vector2(1f, 0.32f);
            lvlBadge.offsetMin = Vector2.zero;
            lvlBadge.offsetMax = Vector2.zero;
            Image badgeImg = lvlBadge.gameObject.AddComponent<Image>();
            badgeImg.raycastTarget = false;
            PaintSurface(badgeImg, GoldenTitle, 8f);
            Text badgeTxt = AddFullText(lvlBadge, $"Nv.{level}", 11, TextAnchor.MiddleCenter, Color.white, true);
            AddTextShadow(badgeTxt, new Color(0.2f, 0.1f, 0f, 0.6f), new Vector2(0.5f, -0.5f));

            // Columna de Metadatos
            RectTransform col = NewUIObject("MetaCol", heroCard).GetComponent<RectTransform>();
            LayoutElement colLe = col.gameObject.AddComponent<LayoutElement>();
            colLe.flexibleWidth = 1f;
            colLe.minHeight = 100;
            colLe.preferredHeight = 100;

            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;

            Text nameLabel = AddLabel(col, playerName, 19, TextAnchor.MiddleLeft, DarkText, true, 24);
            nameLabel.font = titleFont;
            AddLabel(col, activeChefTitle, 13, TextAnchor.MiddleLeft, WarmAmber, true, 18);
            AddLabel(col, "Restaurante Villa del Chef", 11, TextAnchor.MiddleLeft, MutedText, false, 15);
            AddLabel(col, $"Restaurante Nivel {level}  ({currExp}/{reqExp} XP)", 11, TextAnchor.MiddleLeft, DarkText, true, 15);
            AddProgressBar(col, xpFraction, EmeraldGreen, 10f);

            // =========================================================================
            // TARJETA 2: ARMARIO DE UNIFORMES EN VIVO (WardrobeCard)
            // =========================================================================
            RectTransform wardrobeCard = AddCard("WardrobeCard", 108, CardBgLight);
            VerticalLayoutGroup wvlg = wardrobeCard.gameObject.AddComponent<VerticalLayoutGroup>();
            wvlg.childAlignment = TextAnchor.UpperLeft;
            wvlg.childControlWidth = true;
            wvlg.childControlHeight = true;
            wvlg.childForceExpandWidth = true;
            wvlg.childForceExpandHeight = false;
            wvlg.spacing = 6;
            wvlg.padding = new RectOffset(12, 12, 8, 8);

            AddLabel(wardrobeCard, "Armario del Chef (Uniforme en Vivo)", 14, TextAnchor.MiddleLeft, DarkText, true, 18);
            AddLabel(wardrobeCard, "Viste a tu chef para atender la casona:", 11, TextAnchor.MiddleLeft, MutedText, false, 15);

            RectTransform rowOutfits = NewUIObject("OutfitRow", wardrobeCard).GetComponent<RectTransform>();
            LayoutElement orLe = rowOutfits.gameObject.AddComponent<LayoutElement>();
            orLe.preferredHeight = 40;
            orLe.minHeight = 40;
            orLe.flexibleWidth = 1f;
            HorizontalLayoutGroup ohlg = rowOutfits.gameObject.AddComponent<HorizontalLayoutGroup>();
            ohlg.childAlignment = TextAnchor.MiddleCenter;
            ohlg.childControlWidth = true;
            ohlg.childControlHeight = true;
            ohlg.childForceExpandWidth = true;
            ohlg.childForceExpandHeight = true;
            ohlg.spacing = 8;

            AddWardrobeButton(rowOutfits, "Chef Negro", CharacterOutfit.ChefBlack, currentOutfit);
            AddWardrobeButton(rowOutfits, "Chef Blanco", CharacterOutfit.ChefWhite, currentOutfit);
            AddWardrobeButton(rowOutfits, "Casual", CharacterOutfit.Normal, currentOutfit);

            // =========================================================================
            // TARJETA 3: TRAYECTORIA Y RENDIMIENTO (StatsCard)
            // =========================================================================
            RectTransform statsCard = AddCard("StatsCard", 148, CardBgLight);
            VerticalLayoutGroup svlg = statsCard.gameObject.AddComponent<VerticalLayoutGroup>();
            svlg.childAlignment = TextAnchor.UpperLeft;
            svlg.childControlWidth = true;
            svlg.childControlHeight = true;
            svlg.childForceExpandWidth = true;
            svlg.childForceExpandHeight = false;
            svlg.spacing = 6;
            svlg.padding = new RectOffset(12, 12, 8, 8);

            AddLabel(statsCard, "Trayectoria y Rendimiento", 14, TextAnchor.MiddleLeft, DarkText, true, 18);

            string currentGoldStr = EconomyManager.Instance != null ? EconomyManager.Instance.FormattedCoins : ChileanCurrency.Format((SaveManager.Instance is var saveManagerRef4 && saveManagerRef4 != null ? saveManagerRef4.SaveData?.coins : (int?)null) ?? 0);
            int reputation = EconomyManager.Instance != null ? EconomyManager.Instance.Reputation : ((SaveManager.Instance is var saveManagerRef5 && saveManagerRef5 != null ? saveManagerRef5.SaveData?.reputation : (int?)null) ?? 0);
            int customersTotal = (SaveManager.Instance is var saveManagerRef6 && saveManagerRef6 != null ? saveManagerRef6.SaveData?.customersServedTotal : (int?)null) ?? 0;
            int dayNum = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : ((SaveManager.Instance is var saveManagerRef7 && saveManagerRef7 != null ? saveManagerRef7.SaveData?.currentDay : (int?)null) ?? 1);
            string interval = WorldClockManager.Instance != null ? WorldClockManager.Instance.CurrentIntervalName : "Servicio";

            RectTransform sRow1 = NewUIObject("StatsRow1", statsCard).GetComponent<RectTransform>();
            LayoutElement sr1Le = sRow1.gameObject.AddComponent<LayoutElement>();
            sr1Le.preferredHeight = 48;
            sr1Le.minHeight = 48;
            sr1Le.flexibleWidth = 1f;
            HorizontalLayoutGroup shlg1 = sRow1.gameObject.AddComponent<HorizontalLayoutGroup>();
            shlg1.childAlignment = TextAnchor.MiddleCenter;
            shlg1.childControlWidth = true;
            shlg1.childControlHeight = true;
            shlg1.childForceExpandWidth = true;
            shlg1.childForceExpandHeight = true;
            shlg1.spacing = 8;

            AddStatItem(sRow1, "Capital (Monedas)", currentGoldStr, EmeraldGreen);
            AddStatItem(sRow1, "Prestigio Culinario", reputation + " pts", WarmAmber);

            RectTransform sRow2 = NewUIObject("StatsRow2", statsCard).GetComponent<RectTransform>();
            LayoutElement sr2Le = sRow2.gameObject.AddComponent<LayoutElement>();
            sr2Le.preferredHeight = 48;
            sr2Le.minHeight = 48;
            sr2Le.flexibleWidth = 1f;
            HorizontalLayoutGroup shlg2 = sRow2.gameObject.AddComponent<HorizontalLayoutGroup>();
            shlg2.childAlignment = TextAnchor.MiddleCenter;
            shlg2.childControlWidth = true;
            shlg2.childControlHeight = true;
            shlg2.childForceExpandWidth = true;
            shlg2.childForceExpandHeight = true;
            shlg2.spacing = 8;

            AddStatItem(sRow2, "Comensales Atendidos", customersTotal.ToString("N0"), new Color(0.22f, 0.44f, 0.65f, 1f));
            AddStatItem(sRow2, "Jornada de servicio", $"Día {dayNum} · {interval}", GoldenTitle);

            // =========================================================================
            // TARJETA 4: MAESTRÍA CULINARIA DEL VALLE (MasteryCard)
            // =========================================================================
            RectTransform masteryCard = AddCard("MasteryCard", 112, CardBgLight);
            VerticalLayoutGroup mvlg = masteryCard.gameObject.AddComponent<VerticalLayoutGroup>();
            mvlg.childAlignment = TextAnchor.UpperLeft;
            mvlg.childControlWidth = true;
            mvlg.childControlHeight = true;
            mvlg.childForceExpandWidth = true;
            mvlg.childForceExpandHeight = false;
            mvlg.spacing = 6;
            mvlg.padding = new RectOffset(12, 12, 8, 8);

            AddLabel(masteryCard, "Maestría Culinaria del Valle", 14, TextAnchor.MiddleLeft, DarkText, true, 18);

            int totalStars = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetTotalMasteryStars() : 0;
            int masteredCount = RecipeMasteryManager.Instance != null ? RecipeMasteryManager.Instance.GetMasteredRecipesCount() : 0;

            RectTransform mRow = NewUIObject("MasteryRow", masteryCard).GetComponent<RectTransform>();
            LayoutElement mrLe = mRow.gameObject.AddComponent<LayoutElement>();
            mrLe.preferredHeight = 48;
            mrLe.minHeight = 48;
            mrLe.flexibleWidth = 1f;
            HorizontalLayoutGroup mhlg = mRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            mhlg.childAlignment = TextAnchor.MiddleCenter;
            mhlg.childControlWidth = true;
            mhlg.childControlHeight = true;
            mhlg.childForceExpandWidth = true;
            mhlg.childForceExpandHeight = true;
            mhlg.spacing = 8;

            AddStatItem(mRow, "Platos Perfeccionados", masteredCount + " recetas", GoldenTitle);
            AddStatItem(mRow, "Estrellas Acumuladas", "★ " + totalStars, WarmAmber);

            // =========================================================================
            // TARJETA 5: LEMA REGIONAL (QuoteCard)
            // =========================================================================
            RectTransform quoteCard = AddCard("QuoteCard", 76, new Color(0.95f, 0.93f, 0.88f, 1f));
            VerticalLayoutGroup qvlg = quoteCard.gameObject.AddComponent<VerticalLayoutGroup>();
            qvlg.childAlignment = TextAnchor.MiddleCenter;
            qvlg.childControlWidth = true;
            qvlg.childControlHeight = true;
            qvlg.childForceExpandWidth = true;
            qvlg.childForceExpandHeight = false;
            qvlg.spacing = 3;
            qvlg.padding = new RectOffset(14, 14, 8, 8);

            Text quoteText = AddLabel(quoteCard, "“Con dedicación y buen sazón, cada plato cuenta la historia de la casa.”", 12, TextAnchor.MiddleCenter, DarkText, false, 32);
            quoteText.fontStyle = FontStyle.Italic;
            AddLabel(quoteCard, "— Casona Gastronómica Villa del Chef", 11, TextAnchor.MiddleCenter, WarmAmber, true, 16);

            // =========================================================================
            // ACCIONES INTERACTIVAS Y ACCESOS DIRECTOS
            // =========================================================================
            CreateButton("Cambiar Título Honorífico", WarmAmber, () =>
            {
                int idx = Array.IndexOf(ChefPrestigeTitles, activeChefTitle);
                activeChefTitle = ChefPrestigeTitles[(idx + 1) % ChefPrestigeTitles.Length];
                SetStatus("Nuevo título adoptado: " + activeChefTitle);
                ShowProfile();
            }, 44);

            CreateButton("Consultar Carta y Recetas de la Casona", GoldenTitle, ShowDishMenu, 44);
            CreateButton("Ver Mis Pedidos en Camino", new Color(0.25f, 0.45f, 0.65f, 1f), ShowPaquetes, 44);
            CreateButton("Administrar Música del Restaurante", RadioElquiGreen, ShowMusic, 44);
            CreateButton("Abastecerse en la Tienda Online", EmeraldGreen, ShowShop, 44);
            CreateButton("Volver al Inicio del Teléfono", SageLight, ShowHome, 44);
        }

        public void ShowMessages()
        {
            BeginScreen(View.Mensajes, "MENSAJES");
            AgregarTarjetasNovedades();

            // Crear o reutilizar PhoneMessageUI dentro del screenContent
            Transform messageUIObj = screenContent.Find("PhoneMessageUI");
            // El contenido va en una lista deslizable: sin medir la pantalla, Mensajes ocupaba solo la mitad.
            float alto = 520f;
            if (screenContent.parent is RectTransform visor)
            {
                Canvas.ForceUpdateCanvases();
                alto = Mathf.Max(alto, visor.rect.height - 28f);
            }
            PhoneMessageUI messageUI;
            if (messageUIObj != null)
            {
                messageUI = messageUIObj.GetComponent<PhoneMessageUI>();
                if (messageUI == null) messageUI = messageUIObj.gameObject.AddComponent<PhoneMessageUI>();
            }
            else
            {
                messageUIObj = NewUIObject("PhoneMessageUI", screenContent).transform;
                messageUI = messageUIObj.gameObject.AddComponent<PhoneMessageUI>();
                // Hacer que ocupe todo el espacio
                var rt = messageUIObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                var le = messageUIObj.gameObject.AddComponent<LayoutElement>();
                le.flexibleWidth = 1f;
                le.flexibleHeight = 1f;
                le.minHeight = alto;
                le.preferredHeight = -1f;
            }

            var existingLe = messageUIObj.GetComponent<LayoutElement>();
            if (existingLe != null)
            {
                existingLe.flexibleWidth = 1f;
                existingLe.flexibleHeight = 1f;
                existingLe.minHeight = alto;
                existingLe.preferredHeight = -1f;
            }

            if (messageUI.EnsureInitialized())
            {
                messageUI.OnTabSelected();
            }
        }

        private RectTransform AddProgressBar(RectTransform parent, float fillNormalized, Color fillColor, float height = 12f, Color? trackColor = null)
        {
            float clamped = Mathf.Clamp01(fillNormalized);
            float radius = Mathf.Max(3f, height * 0.45f);

            RectTransform bg = NewUIObject("ProgressBarBg", parent).GetComponent<RectTransform>();
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            Image bgImg = bg.gameObject.AddComponent<Image>();
            PaintSurface(bgImg, trackColor ?? new Color(0.2f, 0.16f, 0.12f, 0.15f), radius);
            bgImg.raycastTarget = false;

            RectTransform fill = NewUIObject("ProgressFill", bg).GetComponent<RectTransform>();
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(clamped, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImg = fill.gameObject.AddComponent<Image>();
            PaintSurface(fillImg, fillColor, radius);
            fillImg.raycastTarget = false;
            fillImg.enabled = clamped > 0.001f;

            return bg;
        }

        private void AddStatItem(RectTransform parent, string label, string value, Color valColor)
        {
            RectTransform box = NewUIObject("StatBox_" + label, parent).GetComponent<RectTransform>();
            LayoutElement le = box.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = 44f;
            le.preferredHeight = 44f;

            Image img = box.gameObject.AddComponent<Image>();
            PaintSurface(img, new Color(0.96f, 0.94f, 0.90f, 0.95f), 10f);

            VerticalLayoutGroup vlg = box.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(6, 6, 2, 2);
            vlg.spacing = 1;

            Text valTxt = AddLabel(box, value, 16, TextAnchor.MiddleCenter, valColor, true, 20);
            AddTextShadow(valTxt, new Color(0f, 0f, 0f, 0.12f), new Vector2(0.5f, -0.5f));
            AddLabel(box, label, 11, TextAnchor.MiddleCenter, MutedText, false, 22);
        }

        private void AddWardrobeButton(RectTransform parent, string title, CharacterOutfit outfit, CharacterOutfit currentOutfit)
        {
            bool isActive = outfit == currentOutfit;
            RectTransform btnObj = NewUIObject("BtnOutfit_" + outfit, parent).GetComponent<RectTransform>();
            LayoutElement le = btnObj.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = 36f;
            le.preferredHeight = 36f;

            Image img = btnObj.gameObject.AddComponent<Image>();
            Color bgColor = isActive
                ? Color.Lerp(EmeraldGreen, ScreenCreamColor, 0.28f)
                : Color.Lerp(SageLight, ScreenCreamColor, 0.58f);
            img.color = bgColor;
            ApplyButtonFrame(btnObj.gameObject, isActive);
            EnsureTouchHeight(img, le.minHeight);

            Button btn = btnObj.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() => SwitchOutfit(outfit, title));

            JuicyButton jb = btnObj.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.05f, 0.95f, true);

            Color txtColor = GetButtonTextColor(bgColor);
            Text label = AddFullText(btnObj, title, 12, TextAnchor.MiddleCenter, txtColor, true);
            label.raycastTarget = false;
            AddTextShadow(label, txtColor == Color.white ? new Color(0f, 0f, 0f, 0.38f) : new Color(0.08f, 0.16f, 0.08f, 0.35f), new Vector2(0.5f, -0.5f));
        }

        private void SwitchOutfit(CharacterOutfit newOutfit, string outfitName)
        {
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.selectedChefOutfit = newOutfit;
                SaveManager.Instance.SaveGame();
            }

            PlayerController player = UnityEngine.Object.FindAnyObjectByType<PlayerController>();
            if (player != null)
            {
                var appearance = player.GetComponent<CharacterAppearanceController>();
                if (appearance != null)
                {
                    appearance.SetOutfit(newOutfit);
                }
            }

            SetStatus("Uniforme cambiado: " + outfitName);
            ShowProfile();
        }

        // =========================================================================
        // COMPONENTES UI Y PRIMITIVAS GRÁFICAS REUTILIZABLES
        // =========================================================================
        private RectTransform AddCard(string name, float height, Color? bgColor = null, Sprite customSprite = null)
        {
            // Sin pantalla construida (EditMode/tests) la tarjeta cuelga del propio teléfono,
            // nunca de la raíz de la escena, para que se destruya junto con él.
            Transform cardParent = screenContent != null ? (Transform)screenContent : transform;
            RectTransform row = NewUIObject(name, cardParent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleHeight = 0;
            le.layoutPriority = 1;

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
                le.layoutPriority = 0;
                tr.sizeDelta = new Vector2(tr.sizeDelta.x, preferredHeight);
            }
            // parent puede ser null si la pantalla del teléfono aún no se construyó (EditMode/tests),
            // igual que en AddCard; en ese caso la etiqueta se ancla a pantalla completa.
            if (parent == null || parent.GetComponent<LayoutGroup>() == null)
            {
                tr.anchorMin = Vector2.zero;
                tr.anchorMax = Vector2.one;
                tr.offsetMin = new Vector2(12, 4);
                tr.offsetMax = new Vector2(-12, -4);
            }
            Text text = tr.gameObject.AddComponent<Text>();
            text.font = uiFont;
            text.text = content;
            text.fontSize = UIFontHelper.ScaleFontSize(Mathf.Max(15, size), 15);
            UIFontHelper.RegisterScaledText(text, Mathf.Max(15, size), 15);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = align;
            text.color = color;
            // La fuente ya es semibold: la negrita sintética de Unity la emborrona en tamaños chicos.
            text.fontStyle = bold && size > 18 ? FontStyle.Bold : FontStyle.Normal;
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
            text.fontSize = UIFontHelper.ScaleFontSize(Mathf.Max(15, size), 15);
            UIFontHelper.RegisterScaledText(text, Mathf.Max(15, size), 15);
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = align;
            text.color = color;
            // La fuente ya es semibold: la negrita sintética de Unity la emborrona en tamaños chicos.
            text.fontStyle = bold && size > 18 ? FontStyle.Bold : FontStyle.Normal;
            text.raycastTarget = false;
            return text;
        }

        private void AddInfoText(string text, float height)
        {
            RectTransform row = AddCard("InfoText", height);
            VerticalLayoutGroup vlg = row.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.padding = new RectOffset(12, 12, 4, 4);

            Text label = AddLabel(row, text, 18, TextAnchor.MiddleCenter, DarkText, true, height - 8);
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            // Un aviso largo se achica un poco antes que perder la última línea.
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = Mathf.Min(14, label.fontSize);
            label.resizeTextMaxSize = label.fontSize;
        }

        private static void ApplyButtonColors(Button b)
        {
            if (b == null) return;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.05f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = new Color(1.04f, 1.04f, 1.02f, 1f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
        }

        // Máscara blanca compartida, sin márgenes transparentes. El radio se expresa en
        // unidades del Canvas, sin depender de los PPU ni del color de las píldoras antiguas.
        private void PaintSurface(Image image, Color color, float radius)
        {
            const int border = 16, side = 2 * border + 2;
            if (buttonSurface == null)
            {
                var texture = new Texture2D(side, side, TextureFormat.RGBA32, false)
                {
                    name = "PhoneButtonMask",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - side / 2f) - 1);
                    float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - side / 2f) - 1);
                    float coverage = Mathf.Clamp01(border + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                    texture.SetPixel(x, y, new Color(1, 1, 1, coverage));
                }
                texture.Apply(false, true);
                buttonSurface = Sprite.Create(texture, new Rect(0, 0, side, side), Vector2.one * 0.5f,
                    16f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            }
            image.sprite = buttonSurface;
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            float reference = phoneCanvas != null ? phoneCanvas.referencePixelsPerUnit : 100f;
            image.pixelsPerUnitMultiplier = reference / buttonSurface.pixelsPerUnit * border / radius;
            image.color = color;
        }

        private void ApplyButtonFrame(GameObject target, bool strong, Color? edge = null, float radius = 12)
        {
            Image face = target.GetComponent<Image>();
            PaintSurface(face, face.color, radius);
            Outline outline = target.GetComponent<Outline>();
            if (outline == null) outline = target.AddComponent<Outline>();
            outline.effectColor = edge ?? new Color(0.38f, 0.25f, 0.14f, strong ? 0.85f : 0.55f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            outline.useGraphicAlpha = true;
            if (strong)
            {
                Shadow shadow = target.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.24f, 0.12f, 0.04f, 0.25f);
                shadow.effectDistance = new Vector2(0, -2);
                shadow.useGraphicAlpha = true;
            }
        }

        private string GetSelectedCheckPrefix()
        {
            if (uiFont != null && uiFont.HasCharacter('✓')) return "✓ ";
            if (uiFont != null && uiFont.HasCharacter('•')) return "• ";
            return "* ";
        }

        private static Color GetButtonTextColor(Color bg)
        {
            float luminance = (bg.r * 0.299f) + (bg.g * 0.587f) + (bg.b * 0.114f);
            return luminance < 0.52f ? Color.white : DarkText;
        }

        private void CreateButton(string caption, Color color, UnityAction click, float height)
        {
            height = Mathf.Max(44f, height);
            caption = (caption ?? "").Trim();
            RectTransform btnCard = AddCard("ActionBtn_" + caption, height);
            Image img = btnCard.GetComponent<Image>();
            // Botón con fondo claramente distinto del crema (lerp bajo) y contraste de texto automático.
            Color readableBg = Color.Lerp(color, ScreenCreamColor, 0.40f);
            img.color = readableBg;
            ApplyButtonFrame(btnCard.gameObject, true);
            Button b = btnCard.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(click);
            JuicyButton jb = btnCard.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.96f, true);
            Color textColor = GetButtonTextColor(readableBg);
            Text bTxt = AddFullText(btnCard, caption, 17, TextAnchor.MiddleCenter, textColor, true);
            bTxt.raycastTarget = false;
            if (currentView == View.Tienda) FitShopText(bTxt);
            else AddTextShadow(bTxt, textColor == Color.white ? new Color(0f, 0f, 0f, 0.45f) : new Color(0.08f, 0.16f, 0.08f, 0.45f), new Vector2(1.2f, -1.2f));
        }

        private void CreateSmallPillButton(Transform parent, string label, UnityAction action, Color color, float height = 38f, bool selected = true, bool highContrast = false)
        {
            label = (label ?? "").Trim();
            RectTransform pill = NewUIObject("PillBtn_" + label, parent).GetComponent<RectTransform>();
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;
            // Conserva el ancho preferido anterior en los grupos de otras apps (2 × 16 / 0,32).
            le.preferredWidth = 100f;

            Image img = pill.gameObject.AddComponent<Image>();
            // Seleccionado/acción: relleno fuerte y distinguible. No seleccionado: tono suave con borde.
            Color readableBg = highContrast
                ? color
                : (selected
                    ? Color.Lerp(color, ScreenCreamColor, 0.38f)
                    : Color.Lerp(color, ScreenCreamColor, 0.58f));
            img.color = readableBg;
            ApplyButtonFrame(pill.gameObject, selected);
            BindPill(img, action);
            EnsureTouchHeight(img, height);
            Color textColor;
            if (highContrast)
            {
                float lum = (readableBg.r * 0.299f) + (readableBg.g * 0.587f) + (readableBg.b * 0.114f);
                textColor = lum > 0.52f ? new Color(0.18f, 0.10f, 0.04f, 1f) : Color.white;
            }
            else
            {
                textColor = GetButtonTextColor(readableBg);
            }
            Text pTxt = AddFullText(pill, label, 15, TextAnchor.MiddleCenter, textColor, true);
            pTxt.raycastTarget = false;
            AddTextShadow(pTxt, textColor == Color.white ? new Color(0f, 0f, 0f, 0.40f) : new Color(0.08f, 0.16f, 0.08f, 0.40f), new Vector2(1f, -1f));
        }

        private static void EnsureTouchHeight(Image image, float height, float scale = 1f)
        {
            if (image == null) return;
            float padding = -Mathf.Max(0f, 44f - height) / (2f * scale);
            image.raycastPadding = new Vector4(0f, padding, 0f, padding);
        }

        private static void BindPill(Image image, UnityAction action)
        {
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            button.onClick.AddListener(action);
            image.gameObject.AddComponent<JuicyButton>().Configure(1.03f, 0.96f, true);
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
            Text text = AddFullText(row, "", 15, TextAnchor.MiddleLeft, DarkText);
            text.rectTransform.offsetMin = new Vector2(12, 0);
            text.rectTransform.offsetMax = new Vector2(-12, 0);

            Text hint = AddFullText(row, placeholder, 14, TextAnchor.MiddleLeft, MutedText);
            hint.rectTransform.offsetMin = new Vector2(12, 0);
            hint.rectTransform.offsetMax = new Vector2(-12, 0);

            input.textComponent = text;
            input.placeholder = hint;
            input.characterLimit = 160;
            return input;
        }

        private static void AddTextShadow(Text text, Color shadowColor, Vector2 distance)
        {
            if (text == null) return;
            Shadow s = text.gameObject.GetComponent<Shadow>();
            if (s == null) s = text.gameObject.AddComponent<Shadow>();
            s.effectColor = shadowColor;
            s.effectDistance = distance;
            s.useGraphicAlpha = true;
        }

        private static GameObject NewUIObject(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void RemoveUIObject(GameObject target)
        {
            if (target == null) return;
            target.SetActive(false);
            if (!RuntimeLifecycle.IsQuitting) target.transform.SetParent(null, false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }

        private static void ApplyIconSprite(Image img, Sprite sprite)
        {
            // Solo se oculta la imagen para conservar el espacio reservado en el layout.
            if (sprite == null)
            {
                img.enabled = false;
                img.sprite = null;
                return;
            }

            ApplySprite(img, sprite, Color.white);
            img.enabled = true;
        }

        private static void ApplySprite(Image img, Sprite sprite, Color fallbackColor)
        {
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
                img.color = fallbackColor;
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
            if (shop == null)
            {
                shop = GetComponent<PhoneShopService>();
                if (shop == null) shop = PhoneShopService.Instance;
            }
            return shop;
        }

        private void SetStatus(string msg)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            Debug.Log("[Tel\u00e9fono de la Villa] " + msg);
            if (statusToast != null)
            {
                statusToast.text = msg;
                statusToast.transform.parent.gameObject.SetActive(true);
                statusToast.transform.parent.SetAsLastSibling();
                toastRemaining = 4f;
            }
        }
    }
}

