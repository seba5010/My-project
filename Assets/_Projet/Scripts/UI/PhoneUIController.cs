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
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.UI.MainMenu;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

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

        public enum View { Inicio, Tienda, Producto, Paquetes, Musica, Chat, Perfil, Carta, CartaDetalle, Carrito, CarritoResultado, Mensajes, Recetario, RecetaPagina, RecetarioLaboratorio, Misiones, Multijugador, Mapa, Milagros, MiDia, Personal, Album, Ajustes }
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
        private Text statusBarPhaseText;
        private Text statusBarGoldText;
        private Text statusBarStarsText;
        private Text statusToast;
        private float toastRemaining;
        private ScrollRect contentScroll;
        private CanvasGroup contentGroup;
        private bool pendingScreenLayout;
        private bool resetScreenScroll;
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
        private string activeChefTitle = "Chef Artesanal del Elqui";
        private static readonly string[] ChefPrestigeTitles =
        {
            "Chef Artesanal del Elqui",
            "Maestro del Fuego de Vicuña",
            "Soberano de la Casona Gastronómica",
            "Embajador Culinario Gabriela Mistral",
            "Guardián de Tradiciones Elquinas"
        };

        // Parámetros de Estado
        private IngredientSO selectedItem;
        private int quantity = 1;
        private bool opened;
        private float refreshTimer;

        // Dimensiones Canónicas del Smartphone (Proporción Óptima de Pantalla Completa Móvil)
        public const float PanelWidth = 480f;
        public const float PanelHeight = 960f;
        private float openOffset = -24f;
        private float bottomOffset = 110f;

        // Fuentes Vectoriales y Recursos Visuales
        private Font uiFont;
        private Font titleFont;
        private Sprite phoneChassis;
        private Sprite hudTabSprite;
        private Sprite hudPhoneIcon;
        private Sprite cardSprite;
        private Sprite pillActiveSprite;
        private Sprite pillInactiveSprite;
        private Sprite bubbleInSprite;
        private Sprite bubbleOutSprite;
        private Sprite homeBannerSprite;
        private Sprite albumCafeSprite;
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md
        private Sprite spotifyLogo;
        private Sprite youtubeLogo;
#endif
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

            if (scene.name.StartsWith("02_Restaurant") || scene.name == "Restaurant" || scene.name == "05_Vicuna" || UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include) != null)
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
                    current.mapTab.gameObject.SetActive(!current.IsBuildModeBlocked);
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
                    existing.mapTab.gameObject.SetActive(!existing.IsBuildModeBlocked);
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
                controller.mapTab.gameObject.SetActive(!controller.IsBuildModeBlocked);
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
            GameEvents.OnClockTick += HandleClockTick;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
            GameEvents.OnCoinsChanged += HandleGoldChanged;
            GameEvents.OnReputationChanged += HandleReputationChanged;
            if (IsBuildModeBlocked)
            {
                HandleBuildModeToggled(true);
            }
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnCoinsChanged -= HandleGoldChanged;
            GameEvents.OnReputationChanged -= HandleReputationChanged;
            DisconnectMusicHub();
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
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
                if (mapTab != null) mapTab.gameObject.SetActive(true);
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
            opened = false;
            revealProgress = 0f;
            screenFade = 0f;
            if (contentGroup != null) contentGroup.alpha = 0f;
            ApplyPhoneReveal();
            if (panel != null) panel.gameObject.SetActive(false);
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
            DisconnectMusicHub();
            if (active == this) active = null;
            if (phoneCanvas != null) RemoveUIObject(phoneCanvas.gameObject);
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
            hudTabSprite = Resources.Load<Sprite>("UI/Phone/phone_hud_tab") 
                           ?? Resources.Load<Sprite>("UI/HUD/ui_badge_pill_wood");
            hudPhoneIcon = Resources.Load<Sprite>("UI/Icons/ui_icon_phone_hud_3d");
            cardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            pillActiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_active_9slice");
            pillInactiveSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_pill_inactive_9slice");
            bubbleInSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
            bubbleOutSprite = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_out_9slice");
            homeBannerSprite = Resources.Load<Sprite>("UI/Phone/phone_home_banner");
            albumCafeSprite = Resources.Load<Sprite>("UI/Phone/phone_album_cafe");
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md
            spotifyLogo = Resources.Load<Sprite>("UI/Phone/icon_spotify");
            youtubeLogo = Resources.Load<Sprite>("UI/Phone/icon_youtube");
#endif
            radioLogo = Resources.Load<Sprite>("UI/Phone/icon_retro_radio");

            iconShop = Resources.Load<Sprite>("UI/Phone/icon_app_shop");
            iconParcels = Resources.Load<Sprite>("UI/Phone/icon_app_parcels");
            iconMusic = Resources.Load<Sprite>("UI/Phone/icon_app_music");
            iconChat = Resources.Load<Sprite>("UI/Phone/icon_app_chat");
            iconProfile = Resources.Load<Sprite>("UI/Phone/icon_app_profile");
            iconMessages = Resources.Load<Sprite>("UI/Phone/icon_app_messages");
            LoadRecipeBookResources();
            LoadMissionsResources();
            LoadMilagrosResources();

            avatarSofia = Resources.Load<Sprite>("UI/Phone/avatar_sofia") ?? Resources.Load<Sprite>("UI/Phone/Avatars/sofia");
            avatarDiegoSerena = Resources.Load<Sprite>("UI/Phone/avatar_diego_serena") ?? Resources.Load<Sprite>("UI/Phone/Avatars/diego_serena");
            avatarMarco = avatarDiegoSerena;
            avatarElena = Resources.Load<Sprite>("UI/Phone/avatar_elena") ?? Resources.Load<Sprite>("UI/Phone/Avatars/elena");
            avatarLucas = Resources.Load<Sprite>("UI/Phone/avatar_lucas") ?? Resources.Load<Sprite>("UI/Phone/Avatars/lucas");
            avatarBruno = Resources.Load<Sprite>("UI/Phone/avatar_bruno") ?? Resources.Load<Sprite>("UI/Phone/Avatars/bruno");
            avatarAmelia = Resources.Load<Sprite>("UI/Phone/avatar_amelia") ?? Resources.Load<Sprite>("UI/Phone/Avatars/amelia");
            avatarMarina = Resources.Load<Sprite>("UI/Phone/avatar_marina") ?? Resources.Load<Sprite>("UI/Phone/Avatars/marina");
            avatarTomas = Resources.Load<Sprite>("UI/Phone/avatar_tomas") ?? Resources.Load<Sprite>("UI/Phone/Avatars/tomas");
            avatarChef = GetCurrentPlayerAvatarSprite();
        }

        /// <summary>
        /// Resuelve dinámicamente el avatar del chef según el personaje elegido por el jugador en SaveData.
        /// El avatar del chef nunca es fijo; se adapta al protagonista seleccionado.
        /// </summary>
        public Sprite GetCurrentPlayerAvatarSprite()
        {
            string charId = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID;
            if (!string.IsNullOrEmpty(charId))
            {
                Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(charId);
                if (portrait != null) return portrait;

                CharacterSO playerSO = Resources.Load<CharacterSO>("Characters/" + charId);
                if (playerSO != null)
                {
                    CharacterOutfit currentOutfit = SaveManager.Instance?.SaveData?.selectedChefOutfit ?? CharacterOutfit.ChefBlack;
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
                Sprite res = Resources.Load<Sprite>("UI/Phone/Avatars/" + norm)
                          ?? Resources.Load<Sprite>("UI/Phone/avatar_" + norm);
                if (res != null) return res;
            }

            return Resources.Load<Sprite>("UI/Phone/avatar_chef")
                ?? Resources.Load<Sprite>("UI/Phone/Avatars/alex");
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
            float phoneBottom = Mathf.Max(110f, 22f + 62f * tabFit + 16f);
            float availableHeight = Mathf.Max(1f, safe.height / scale - phoneBottom - 24f);
            float fit = Mathf.Min(1f, Mathf.Min(availableWidth / PanelWidth, availableHeight / PanelHeight));
            panel.localScale = new Vector3(fit, fit, 1f);
            openOffset = -24f - right;
            bottomOffset = phoneBottom + bottom;
            lastSafeArea = safe;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastCanvasScale = scale;
            ApplyPhoneReveal();
            phoneTab.anchoredPosition = new Vector2(-24f - right, 22f + bottom);
            phoneTab.localScale = new Vector3(tabFit, tabFit, 1f);
            var tabJuice = phoneTab.GetComponent<VillaDelChef.UI.MainMenu.JuicyButton>();
            if (tabJuice != null) tabJuice.SetBaseScale(phoneTab.localScale);
            if (mapTab != null)
            {
                bool isMobile = MobileTouchControlsUI.IsMobilePlatform();
                float mapX = isMobile ? -140f - right : -24f - right;
                float mapY = isMobile ? 102f + bottom : 94f + bottom;
                mapTab.anchoredPosition = new Vector2(mapX, mapY);
                mapTab.localScale = new Vector3(tabFit, tabFit, 1f);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (panel != null && phoneTab != null) ApplySafeArea();
        }

        private void Update()
        {
            if (panel == null) return;

            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height ||
                (phoneCanvas != null && !Mathf.Approximately(lastCanvasScale, phoneCanvas.scaleFactor)))
                ApplySafeArea();
            revealProgress = Mathf.MoveTowards(revealProgress, opened ? 1f : 0f,
                Time.unscaledDeltaTime / (opened ? 0.28f : 0.20f));
            ApplyPhoneReveal();
            if (contentGroup != null && opened)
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
            if (!textInputFocused && !IsBuildModeBlocked && Input.GetKeyDown(KeyCode.P)) TogglePhone();
            if (opened && Input.GetKeyDown(KeyCode.Escape))
            {
                if (!UIInputFocusGuard.HandleEscapeForTextFocus()) NavigateBack();
            }

            // El reloj del mundo avanza un minuto de juego por segundo real. Si la
            // barra solo se refresca cada segundo, puede quedar un minuto atrás
            // justo cuando el jugador la consulta. Mientras está abierto, la
            // sincronizamos cada frame; el costo es una asignación de texto.
            if (opened) RefreshClockDisplay();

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
                if (hour.HasValue && minute.HasValue)
                {
                    statusBarClock.text = $"{hour.Value:D2}:{minute.Value:D2}";
                }
                else
                {
                    statusBarClock.text = WorldClockManager.Instance != null
                        ? WorldClockManager.Instance.GetFormattedTimeString()
                        : DateTime.Now.ToString("HH:mm");
                }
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

            if (statusBarPhaseText != null)
            {
                statusBarPhaseText.text = GetDayPhaseIconSymbol(phase);
                statusBarPhaseText.color = GetDayPhaseColor(phase);
            }

            if (statusBarGoldText != null)
            {
                int coins = EconomyManager.Instance != null
                    ? EconomyManager.Instance.Coins
                    : (SaveManager.Instance?.CurrentSave?.coins ?? 0);
                statusBarGoldText.text = ChileanCurrency.Format(coins);
            }

            if (statusBarStarsText != null)
            {
                float stars = ReputationMilestones.ReadCurrentStars();
                statusBarStarsText.text = $"★ {stars:0.0}";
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

            return $"Valle de Elqui · {phaseWeather}";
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
            return LoadSprite("UI/Phone/icon_app_" + appId) ?? fallback;
        }

        private void ApplyPhoneReveal()
        {
            if (panel == null || panelGroup == null) return;
            float eased = Mathf.SmoothStep(0f, 1f, revealProgress);
            float closedX = PanelWidth * panel.localScale.x + 48f;
            panel.anchoredPosition = new Vector2(Mathf.Lerp(closedX, openOffset, eased), bottomOffset);
            panelGroup.alpha = eased;
            panelGroup.blocksRaycasts = opened && revealProgress >= 0.85f;
            panelGroup.interactable = panelGroup.blocksRaycasts;
            if (!opened && revealProgress <= 0f) panel.gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (!pendingScreenLayout || screenContent == null || !panel.gameObject.activeInHierarchy) return;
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
                if (resetScreenScroll) contentScroll.verticalNormalizedPosition = 1f;
            }
            resetScreenScroll = false;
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
                mapTab.gameObject.SetActive(!IsBuildModeBlocked);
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
            // do not. Replace only this controller's two owned roots before rebuilding.
            for (int i = phoneCanvas.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = phoneCanvas.transform.GetChild(i);
                if (child.name == "PhoneTab" || child.name == "SlidingSmartphone") RemoveUIObject(child.gameObject);
            }

            // 1. Acceso Rápido: Botón Cápsula en esquina inferior derecha (Mockup 2 Panel 1)
            phoneTab = NewUIObject("PhoneTab", phoneCanvas.transform).GetComponent<RectTransform>();
            AnchorBottomRight(phoneTab, 215f, 62f, new Vector2(-24f, 22f));

            Image tabImg = phoneTab.gameObject.AddComponent<Image>();
            ApplySprite(tabImg, hudTabSprite, hudTabSprite != null ? Color.white : new Color(0.24f, 0.16f, 0.10f, 1f));
            tabImg.raycastTarget = true;
            Button tabBtn = phoneTab.gameObject.AddComponent<Button>();
            tabBtn.targetGraphic = tabImg;
            ApplyButtonColors(tabBtn);
            tabBtn.onClick.AddListener(TogglePhone);
            JuicyButton tabJuice = phoneTab.gameObject.AddComponent<JuicyButton>();
            tabJuice.Configure(1.04f, 0.95f, true);

            // Contenedor Horizontal para Icono + Texto
            HorizontalLayoutGroup tabHlg = phoneTab.gameObject.AddComponent<HorizontalLayoutGroup>();
            tabHlg.childAlignment = TextAnchor.MiddleCenter;
            tabHlg.childControlWidth = false;
            tabHlg.childControlHeight = false;
            tabHlg.childForceExpandWidth = false;
            tabHlg.childForceExpandHeight = false;
            tabHlg.spacing = 10f;
            tabHlg.padding = new RectOffset(16, 16, 8, 8);

            // Icono 3D de Teléfono Iluminado (derecha o izquierda según mockup)
            if (hudPhoneIcon != null)
            {
                RectTransform tabIconRt = NewUIObject("PhoneIcon3D", phoneTab).GetComponent<RectTransform>();
                tabIconRt.sizeDelta = new Vector2(40, 40);
                Image tabIconImg = tabIconRt.gameObject.AddComponent<Image>();
                ApplySprite(tabIconImg, hudPhoneIcon, Color.white);
                tabIconImg.preserveAspect = true;
                tabIconImg.raycastTarget = false;
            }

            // Texto "TELÉFONO" en Fredoka-Bold Dorado con Sombra
            RectTransform tabTxtRt = NewUIObject("TabLabel", phoneTab).GetComponent<RectTransform>();
            tabTxtRt.sizeDelta = new Vector2(120, 44);
            phoneTabText = tabTxtRt.gameObject.AddComponent<Text>();
            phoneTabText.font = uiFont;
            phoneTabText.text = "TELÉFONO";
            phoneTabText.fontSize = 20;
            phoneTabText.alignment = TextAnchor.MiddleLeft;
            phoneTabText.color = new Color(0.18f, 0.12f, 0.08f, 1f); // Texto oscuro cálido
            phoneTabText.fontStyle = FontStyle.Bold;
            phoneTabText.raycastTarget = false;
            AddTextShadow(phoneTabText, new Color(0.95f, 0.90f, 0.82f, 0.80f), new Vector2(1f, -1f));

            // Badge Numérico Rojo de Notificaciones en esquina superior derecha del botón HUD
            phoneTabBadgeObj = NewUIObject("BadgeContainer", phoneTab);
            RectTransform bRt = phoneTabBadgeObj.GetComponent<RectTransform>();
            phoneTabBadgeObj.AddComponent<LayoutElement>().ignoreLayout = true;
            bRt.anchorMin = bRt.anchorMax = new Vector2(1f, 1f);
            bRt.pivot = new Vector2(1f, 1f);
            bRt.anchoredPosition = new Vector2(8f, 8f);
            bRt.sizeDelta = new Vector2(26, 26);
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
            CreateNavButton(navBar, "CloseBtn", "X", new Vector2(-32, 0), TogglePhone);
        }

        private void CreateNavButton(RectTransform parent, string name, string symbol, Vector2 pos, UnityAction action)
        {
            RectTransform btnObj = NewUIObject(name, parent).GetComponent<RectTransform>();
            btnObj.anchorMin = btnObj.anchorMax = new Vector2(pos.x > 0 ? 0f : 1f, 0.5f);
            btnObj.sizeDelta = new Vector2(60, 60);
            btnObj.anchoredPosition = pos;
            Image img = btnObj.gameObject.AddComponent<Image>();
            ApplySprite(img, cardSprite, new Color(0.94f, 0.90f, 0.85f, 1f));
            Button b = btnObj.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(action);
            JuicyButton jb = btnObj.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.08f, 0.92f, true);
            Text txt = AddFullText(btnObj, symbol, 20, TextAnchor.MiddleCenter, DarkText, true);
            txt.raycastTarget = false;
        }

        /// <summary>Solo para QA: indica si el teléfono está abierto.</summary>
        public bool IsOpenForTests => opened;

        /// <summary>
        /// Mientras el teléfono está abierto, la cámara del mundo no debe responder
        /// a la rueda ni al pinch. Es una segunda barrera además del raycast de UI.
        /// </summary>
        public bool BlocksWorldInput => opened;

        public void TogglePhone()
        {
            if (IsBuildModeBlocked) return;
            if (panel == null || phoneTab == null) EnsureUIBuilt();
            if (panel == null) return;
            opened = !opened;
            if (opened)
            {
                panel.gameObject.SetActive(true);
                RefreshBadge();
                RefreshClockDisplay();
                pendingScreenLayout = true;
            }
            ApplyPhoneReveal();
        }

        public void OpenToView(View view)
        {
            if (IsBuildModeBlocked) return;
            if (panel == null || phoneTab == null) EnsureUIBuilt();
            if (panel == null) return;
            if (!opened)
            {
                opened = true;
                panel.gameObject.SetActive(true);
                RefreshBadge();
                pendingScreenLayout = true;
            }
            ApplyPhoneReveal();
            RefreshClockDisplay();
            switch (view)
            {
                case View.Misiones: ShowMissions(); break;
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
                default: ShowHome(); break;
            }
        }

        private void NavigateBack()
        {
            if (currentView == View.RecetaPagina || currentView == View.RecetarioLaboratorio) ShowRecipeBook();
            else if (currentView == View.Recetario || currentView == View.Misiones || currentView == View.Multijugador || currentView == View.Mapa || currentView == View.Milagros) ShowHome();
            else if (currentView == View.Carrito || currentView == View.CarritoResultado) ShowShop();
            else if (currentView == View.CartaDetalle) ShowDishMenu();
            else if (currentView != View.Inicio) ShowHome();
            else TogglePhone();
        }

        private void RefreshBadge()
        {
            int ready = (Shop != null ? Shop.ReadyParcelCount() : 0)
                      + GetClaimableMissionsCount()
                      + GetUnreadMessagesCount();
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
            resetScreenScroll = currentView != view;
            currentView = view;
            pendingScreenLayout = true;
            screenFade = 0f;
            if (contentGroup != null) contentGroup.alpha = 0f;
            if (heading != null) heading.text = title;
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

            // 2. Grilla 4x4 uniforme con 16 aplicaciones
            RectTransform gridContainer = AddCard("AppGridContainer", 464);
            VerticalLayoutGroup gvlg = gridContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            gvlg.childAlignment = TextAnchor.MiddleCenter;
            gvlg.childControlWidth = true;
            gvlg.childControlHeight = true;
            gvlg.childForceExpandWidth = true;
            gvlg.childForceExpandHeight = false;
            gvlg.spacing = 8;
            gvlg.padding = new RectOffset(10, 10, 10, 10);

            int readyParcels = Shop != null ? Shop.ReadyParcelCount() : 0;
            int claimableMissions = GetClaimableMissionsCount();
            int unreadMessages = GetUnreadMessagesCount();

            RecipeSO menuCover = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            Sprite fallbackMenuIcon = menuCover != null ? (menuCover.finishedDishSprite ?? menuCover.icon) : null;
            Sprite fallbackMapIcon = LoadSprite("Urban/Vicuna2026/Marcadores/marcador_espacio_publico")
                                  ?? LoadSprite("UI/Phone/icon_app_parcels");
            Sprite fallbackMpIcon = LoadSprite("UI/Phone/icon_app_chat")
                                 ?? LoadSprite("UI/Icons/ui_icon_star_3d");
            Sprite fallbackRadioIcon = radioLogo != null ? radioLogo : iconMusic;
            LoadRecipeBookResources();
            LoadMissionsResources();
            LoadMilagrosResources();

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
            CreateAppTile(row4, "Milagros", LoadAppIcon("miracles", iconMilagros), ShowMilagros, 0);
            CreateAppTile(row4, "Mi perfil", LoadAppIcon("profile", iconProfile), ShowProfile, 0);
            CreateAppTile(row4, "Multijugador", LoadAppIcon("multiplayer", fallbackMpIcon), ShowMultijugador, 0);
            CreateAppTile(row4, "Ajustes", LoadAppIcon("settings", null), ShowAjustes, 0);
        }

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
            le.minHeight = 104;
            le.preferredHeight = 104;
            return row;
        }

        private void BuildNextObjectiveWidget()
        {
            RectTransform card = AddCard("NextObjectiveWidget", 142, ScreenCreamColor);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(14, 14, 10, 10);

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
            LayoutElement headerLe = headerTxt.gameObject.GetComponent<LayoutElement>() ?? headerTxt.gameObject.AddComponent<LayoutElement>();
            headerLe.flexibleWidth = 1f;

            RectTransform btnObj = NewUIObject("NextObjectiveMissionsBtn", topRow).GetComponent<RectTransform>();
            LayoutElement btnLe = btnObj.gameObject.AddComponent<LayoutElement>();
            btnLe.minWidth = 96;
            btnLe.preferredWidth = 96;
            btnLe.minHeight = 30;
            btnLe.preferredHeight = 30;
            Image btnImg = btnObj.gameObject.AddComponent<Image>();
            ApplySprite(btnImg, pillActiveSprite, readyToClaim ? WarmAmber : EmeraldGreen);
            Button missionsBtn = btnObj.gameObject.AddComponent<Button>();
            missionsBtn.targetGraphic = btnImg;
            ApplyButtonColors(missionsBtn);
            missionsBtn.onClick.AddListener(ShowMissions);
            Text btnTxt = AddFullText(btnObj, readyToClaim ? "Cobrar" : "Misiones", 14, TextAnchor.MiddleCenter, Color.white, true);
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
                    string desc = !string.IsNullOrEmpty(qData.hintText)
                        ? qData.hintText
                        : (string.IsNullOrEmpty(qData.description) ? "Completa el objetivo" : qData.description);
                    if (!string.IsNullOrEmpty(target) && desc.IndexOf(target, StringComparison.OrdinalIgnoreCase) < 0)
                    {
                        desc += " · " + target;
                    }
                    if (desc.Length > 42) desc = desc.Substring(0, 41).TrimEnd() + "…";
                    progressLine = $"{desc} ({current}/{required})";
                }
            }
            else
            {
                titleLine = "Sin objetivos activos";
                progressLine = "Explora la villa o revisa tus encargos diarios.";
            }

            Text titleTxt = AddLabel(card, titleLine, 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            titleTxt.name = "NextObjectiveTitle";
            Text progTxt = AddLabel(card, progressLine, 14, TextAnchor.MiddleLeft, MutedText, false, 22);
            progTxt.name = "NextObjectiveProgress";

            // Línea de clima, estación y evento activo (SeasonManager)
            string climateLine = BuildClimateSeasonLine(SeasonManager.Instance);
            Text climateTxt = AddLabel(card, climateLine, 14, TextAnchor.MiddleLeft, EmeraldGreen, true, 22);
            climateTxt.name = "ClimateSeasonLine";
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
                RectTransform card = AddCard("MenuDish_" + recipe.recipeID, 144);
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
                Sprite sprite = recipe.finishedDishSprite ?? recipe.icon;
                if (sprite != null)
                {
                    Image image = art.gameObject.AddComponent<Image>();
                    ApplySprite(image, sprite, Color.white);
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
                AddLabel(meta, DishName(recipe), 20, TextAnchor.MiddleLeft, DarkText, true);
                AddLabel(meta, ChileanCurrency.Format(recipe.sellPrice) + "  |  " + recipe.cookTimeSeconds.ToString("0.#") + " s", 17, TextAnchor.MiddleLeft, GoldenTitle, true);
                AddLabel(meta, DishUnlockStatus(recipe), 16, TextAnchor.MiddleLeft, MutedText);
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
            RectTransform hero = AddCard("DishHero_" + recipe.recipeID, 174);
            Sprite sprite = recipe.finishedDishSprite ?? recipe.icon;
            if (sprite != null)
            {
                RectTransform art = NewUIObject("DishArt", hero).GetComponent<RectTransform>();
                art.anchorMin = art.anchorMax = new Vector2(0.5f, 0.5f);
                art.sizeDelta = new Vector2(148, 148);
                Image image = art.gameObject.AddComponent<Image>();
                ApplySprite(image, sprite, Color.white);
                image.preserveAspect = true;
                image.raycastTarget = false;
            }
            else AddFullText(hero, "Sin imagen registrada para este plato", 18, TextAnchor.MiddleCenter, MutedText);
            AddInfoText(DishName(recipe), 56);
            AddInfoText("Precio de venta: " + ChileanCurrency.Format(recipe.sellPrice) + "\nTiempo de preparaci\u00f3n: " + recipe.cookTimeSeconds.ToString("0.#") + " s", 70);
            AddInfoText(DishCategoryName(recipe.category) + " | " + DishStationName(recipe.requiredStation), 46);
            AddInfoText(DishUnlockStatus(recipe), 72);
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
                KitchenToolSO[] tools = Resources.LoadAll<KitchenToolSO>("KitchenTools");
                AddInfoText("UTENSILIOS REQUERIDOS", 40);
                foreach (string id in recipe.requiredToolIDs)
                {
                    KitchenToolSO tool = tools.FirstOrDefault(candidate => candidate != null && candidate.toolID == id);
                    AddInfoText(tool != null ? tool.toolName : "Utensilio pendiente de registrar", 48);
                }
            }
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
            ApplySprite(image, selected ? pillActiveSprite : pillInactiveSprite, selected ? EmeraldGreen : ScreenCreamColor);
            Button button = pill.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyButtonColors(button);
            pill.gameObject.AddComponent<JuicyButton>().Configure(1.03f, 0.96f, true);
            button.onClick.AddListener(() => { currentDishCategory = category; ShowDishMenu(); });
            AddFullText(pill, selected ? "[ " + caption + " ]" : caption, 15, TextAnchor.MiddleCenter, DarkText, true);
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
            if (!manager.CanUnlockRecipe(recipe, out string reason) && !string.IsNullOrWhiteSpace(reason))
                return reason.Replace("\u2605", " estrellas");
            return "Receta registrada; desbloqueo pendiente";
        }

        private void CreateAppTile(Transform parent, string caption, Sprite icon, UnityAction click, int badgeCount = 0, float forcedWidth = 0f)
        {
            caption = (caption ?? "").Trim();
            RectTransform tile = NewUIObject("Tile_" + caption, parent).GetComponent<RectTransform>();
            LayoutElement tle = tile.gameObject.AddComponent<LayoutElement>();
            tle.minHeight = 102;
            tle.preferredHeight = 102;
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
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.66f);
            irt.sizeDelta = new Vector2(46, 46);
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
            ltr.anchorMax = new Vector2(1, 0.36f);
            ltr.offsetMin = new Vector2(2, 3);
            ltr.offsetMax = new Vector2(-2, 0);
            Text label = ltr.gameObject.AddComponent<Text>();
            label.font = uiFont;
            label.text = caption;
            label.fontSize = 14;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = DarkText;
            label.fontStyle = FontStyle.Bold;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;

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
            ApplySprite(cpImg, pillInactiveSprite, new Color(0.96f, 0.90f, 0.78f, 1f));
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
                AddInfoText("💡 Toca cualquier producto del catálogo abajo para seleccionarlo, ver stock y comprar.", 38);
            }

            // Sección D — Catálogo de Productos Filtrado por Categoría
            EnsureShop();
            IReadOnlyList<IngredientSO> products = shop != null ? shop.GetCatalog() : Array.Empty<IngredientSO>();
            var filtered = FilterProducts(products, currentCategory);

            int rows = Mathf.CeilToInt(filtered.Count / 2f);
            RectTransform prodGrid = AddCard("ProductGrid", Mathf.Max(1, rows) * 206f + 8f);
            GridLayoutGroup pglg = prodGrid.gameObject.AddComponent<GridLayoutGroup>();
            pglg.cellSize = new Vector2(184, 196);
            pglg.spacing = new Vector2(12, 10);
            pglg.childAlignment = TextAnchor.UpperCenter;
            pglg.padding = new RectOffset(8, 8, 8, 8);
            pglg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            pglg.constraintCount = 2;

            foreach (IngredientSO item in filtered)
            {
                CreateProductCard(prodGrid, item);
            }
        }

        private void RenderSelectedProductCard(IngredientSO item)
        {
            if (item == null) return;

            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int stock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(item.ingredientID) : 0;
            IngredientSO fVar = Shop != null ? Shop.GetFrozenDeliveryVariant(item) : null;
            bool isColdChain = fVar != null && fVar != item;

            int total = CalculateTotal(item.buyPrice, quantity, currentDeliveryMode);
            bool canAfford = coins >= total;

            RectTransform card = AddCard("SelectedProductCard", 216);
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 6;
            vlg.padding = new RectOffset(12, 12, 8, 8);

            // Fila 1: Cabecera con Icono, Nombre, Stock e insignia Frío
            RectTransform headerRow = NewUIObject("HeaderRow", card).GetComponent<RectTransform>();
            LayoutElement hrLe = headerRow.gameObject.AddComponent<LayoutElement>();
            hrLe.preferredHeight = 44;
            hrLe.minHeight = 44;
            HorizontalLayoutGroup hrHlg = headerRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            hrHlg.childAlignment = TextAnchor.MiddleLeft;
            hrHlg.childControlWidth = true;
            hrHlg.childControlHeight = true;
            hrHlg.childForceExpandWidth = false;
            hrHlg.childForceExpandHeight = true;
            hrHlg.spacing = 10;

            // Icono
            RectTransform iconRt = NewUIObject("Icon", headerRow).GetComponent<RectTransform>();
            LayoutElement iconLe = iconRt.gameObject.AddComponent<LayoutElement>();
            iconLe.preferredWidth = 44;
            iconLe.preferredHeight = 44;
            Image iconImg = iconRt.gameObject.AddComponent<Image>();
            ApplySprite(iconImg, item.icon, Color.white);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            // Columna Nombre + Stock
            RectTransform nameCol = NewUIObject("NameCol", headerRow).GetComponent<RectTransform>();
            LayoutElement ncLe = nameCol.gameObject.AddComponent<LayoutElement>();
            ncLe.flexibleWidth = 1f;
            ncLe.minHeight = 44;
            VerticalLayoutGroup ncVlg = nameCol.gameObject.AddComponent<VerticalLayoutGroup>();
            ncVlg.childAlignment = TextAnchor.MiddleLeft;
            ncVlg.childControlWidth = true;
            ncVlg.childControlHeight = true;
            ncVlg.childForceExpandWidth = true;
            ncVlg.childForceExpandHeight = false;
            ncVlg.spacing = 1;

            Text nTxt = AddLabel(nameCol, item.ingredientName, 17, TextAnchor.MiddleLeft, DarkText, true, 24);
            nTxt.raycastTarget = false;
            string stockStr = stock > 0 ? "En tu despensa: " + stock + " un." : "Sin unidades en despensa";
            Color stockCol = stock > 0 ? EmeraldGreen : MutedText;
            Text sTxt = AddLabel(nameCol, stockStr + " · " + ChileanCurrency.Format(item.buyPrice) + " c/u", 14, TextAnchor.MiddleLeft, stockCol, false, 20);
            sTxt.raycastTarget = false;

            // Badge de frío si aplica
            if (isColdChain)
            {
                RectTransform fBadge = NewUIObject("ColdBadge", headerRow).GetComponent<RectTransform>();
                LayoutElement fbLe = fBadge.gameObject.AddComponent<LayoutElement>();
                fbLe.preferredWidth = 62;
                fbLe.preferredHeight = 28;
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                ApplySprite(fbImg, pillActiveSprite, new Color(0.18f, 0.65f, 0.95f, 1f));
                fbImg.raycastTarget = false;
                Text fbTxt = AddFullText(fBadge, "❄️ Frío", 13, TextAnchor.MiddleCenter, Color.white, true);
                fbTxt.raycastTarget = false;
            }

            // Fila 2: Selector de Cantidad con botones rápidos
            RectTransform qtyRow = NewUIObject("QtyRow", card).GetComponent<RectTransform>();
            LayoutElement qrLe = qtyRow.gameObject.AddComponent<LayoutElement>();
            qrLe.preferredHeight = 36;
            qrLe.minHeight = 36;
            HorizontalLayoutGroup qrHlg = qtyRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            qrHlg.spacing = 6;
            qrHlg.childControlWidth = true;
            qrHlg.childForceExpandWidth = true;

            CreateSmallPillButton(qtyRow, "-", () =>
            {
                quantity = Mathf.Max(1, quantity - 1);
                ShowShop();
            }, new Color(0.85f, 0.38f, 0.32f, 1f), 34f);

            CreateSmallPillButton(qtyRow, "1 un.", () => { quantity = 1; ShowShop(); }, quantity == 1 ? EmeraldGreen : MutedText, 34f);
            CreateSmallPillButton(qtyRow, "5 un.", () => { quantity = 5; ShowShop(); }, quantity == 5 ? EmeraldGreen : MutedText, 34f);
            CreateSmallPillButton(qtyRow, "10 un.", () => { quantity = 10; ShowShop(); }, quantity == 10 ? EmeraldGreen : MutedText, 34f);

            CreateSmallPillButton(qtyRow, "+", () =>
            {
                quantity = Mathf.Min(PhoneShopPricing.MaxQuantity, quantity + 1);
                ShowShop();
            }, EmeraldGreen, 34f);

            CreateSmallPillButton(qtyRow, "✕ Quitar", () =>
            {
                selectedItem = null;
                quantity = 1;
                ShowShop();
            }, new Color(0.5f, 0.5f, 0.55f, 1f), 34f);

            // Fila 3: Modalidad de Entrega (Directo vs Paquete)
            RectTransform delivRow = NewUIObject("DelivRow", card).GetComponent<RectTransform>();
            LayoutElement drLe = delivRow.gameObject.AddComponent<LayoutElement>();
            drLe.preferredHeight = 40;
            drLe.minHeight = 40;
            HorizontalLayoutGroup drHlg = delivRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            drHlg.spacing = 8;
            drHlg.childControlWidth = true;
            drHlg.childForceExpandWidth = true;

            bool isDirect = currentDeliveryMode == PhoneDeliveryMode.Directo;
            CreateSmallPillButton(delivRow, isDirect ? "✓ Directo (+25%)" : "Directo (+25%)", () =>
            {
                currentDeliveryMode = PhoneDeliveryMode.Directo;
                ShowShop();
            }, isDirect ? EmeraldGreen : MutedText, 36f);

            CreateSmallPillButton(delivRow, !isDirect ? "✓ Paquete Buzón (+5🪙)" : "Paquete Buzón (+5🪙)", () =>
            {
                currentDeliveryMode = PhoneDeliveryMode.Paquete;
                ShowShop();
            }, !isDirect ? EmeraldGreen : MutedText, 36f);

            // Fila 4: Botones de Acción (Comprar Ahora & Añadir al Carrito)
            RectTransform btnRow = NewUIObject("BtnRow", card).GetComponent<RectTransform>();
            LayoutElement brLe = btnRow.gameObject.AddComponent<LayoutElement>();
            brLe.preferredHeight = 44;
            brLe.minHeight = 44;
            HorizontalLayoutGroup brHlg = btnRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            brHlg.spacing = 8;
            brHlg.childControlWidth = true;
            brHlg.childForceExpandWidth = true;

            string buyLabel = "Comprar " + quantity + "x (" + ChileanCurrency.Format(total) + ")";
            CreateSmallPillButton(btnRow, buyLabel, () =>
            {
                ExecutePurchase(item, quantity, currentDeliveryMode);
            }, canAfford ? EmeraldGreen : MutedText, 40f);

            CreateSmallPillButton(btnRow, "+ Al Carrito", () =>
            {
                PhoneCartService.Add(item, quantity, out string cartMsg);
                SetStatus(cartMsg);
                ShowShop();
            }, WarmAmber, 40f);
        }

        private void CreateCategoryPill(Transform parent, ShopCategory cat, string caption)
        {
            RectTransform pill = NewUIObject("Pill_" + caption, parent).GetComponent<RectTransform>();
            Image img = pill.gameObject.AddComponent<Image>();
            bool active = currentCategory == cat;
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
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
            Text pTxt = AddFullText(pill, active ? "[ " + caption + " ]" : caption, 15, TextAnchor.MiddleCenter, DarkText, true);
            pTxt.raycastTarget = false;
            if (active) AddTextShadow(pTxt, new Color(0.08f, 0.2f, 0.08f, 0.6f), new Vector2(1f, -1f));
        }

        private void CreateProductCard(Transform parent, IngredientSO item)
        {
            RectTransform card = NewUIObject("ProdCard_" + item.ingredientID, parent).GetComponent<RectTransform>();
            Image bg = card.gameObject.AddComponent<Image>();
            bool isSelected = selectedItem == item;
            ApplySprite(bg, cardSprite, isSelected ? new Color(0.90f, 0.98f, 0.90f, 1f) : Color.white);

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
            int stock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(item.ingredientID) : 0;
            RectTransform sBadge = NewUIObject("StockBadge", card).GetComponent<RectTransform>();
            sBadge.anchorMin = sBadge.anchorMax = new Vector2(0.24f, 0.90f);
            sBadge.sizeDelta = new Vector2(74, 20);
            Image sbImg = sBadge.gameObject.AddComponent<Image>();
            ApplySprite(sbImg, pillInactiveSprite, stock > 0 ? new Color(0.85f, 0.95f, 0.85f, 0.95f) : new Color(0.92f, 0.90f, 0.86f, 0.9f));
            sbImg.raycastTarget = false;
            Text sbTxt = AddFullText(sBadge, stock > 0 ? "Tienes: " + stock : "Tienes: 0", 11, TextAnchor.MiddleCenter, stock > 0 ? EmeraldGreen : MutedText, true);
            sbTxt.raycastTarget = false;

            // Badge de cadena de frío si llega congelado
            IngredientSO fVar = Shop != null ? Shop.GetFrozenDeliveryVariant(item) : null;
            if (fVar != null && fVar != item)
            {
                RectTransform fBadge = NewUIObject("FrozenBadge", card).GetComponent<RectTransform>();
                fBadge.anchorMin = fBadge.anchorMax = new Vector2(0.84f, 0.90f);
                fBadge.sizeDelta = new Vector2(28, 20);
                Image fbImg = fBadge.gameObject.AddComponent<Image>();
                ApplySprite(fbImg, pillActiveSprite, new Color(0.18f, 0.65f, 0.95f, 0.95f));
                fbImg.raycastTarget = false;
                Text fbTxt = AddFullText(fBadge, "❄️", 11, TextAnchor.MiddleCenter, Color.white);
                fbTxt.raycastTarget = false;
            }

            // Sprite del ingrediente
            RectTransform irt = NewUIObject("Icon", card).GetComponent<RectTransform>();
            irt.anchorMin = irt.anchorMax = new Vector2(0.5f, 0.68f);
            irt.sizeDelta = new Vector2(50, 50);
            Image img = irt.gameObject.AddComponent<Image>();
            ApplySprite(img, item.icon, Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Nombre del producto (auto-fit para no desbordar nombres largos chilenos)
            RectTransform ntr = NewUIObject("Name", card).GetComponent<RectTransform>();
            ntr.anchorMin = new Vector2(0.04f, 0.36f);
            ntr.anchorMax = new Vector2(0.96f, 0.52f);
            ntr.offsetMin = ntr.offsetMax = Vector2.zero;
            Text nameTxt = ntr.gameObject.AddComponent<Text>();
            nameTxt.font = uiFont;
            nameTxt.text = item.ingredientName;
            nameTxt.fontSize = 15;
            nameTxt.resizeTextForBestFit = true;
            nameTxt.resizeTextMinSize = 11;
            nameTxt.resizeTextMaxSize = 15;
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
            priceTxt.text = ChileanCurrency.Format(item.buyPrice);
            priceTxt.fontSize = 15;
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
            ApplySprite(addImg, pillActiveSprite, isSelected ? EmeraldGreenHover : EmeraldGreen);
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
            ApplySprite(bg, cardSprite, active ? new Color(0.88f, 0.98f, 0.90f, 1f) : Color.white);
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

        private bool MatchesCategory(IngredientSO p, ShopCategory cat)
        {
            if (p == null) return false;
            if (cat == ShopCategory.Todos) return true;

            string id = (p.ingredientID ?? "").ToLowerInvariant();
            string name = (p.ingredientName ?? "").ToLowerInvariant();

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
                        || id.Contains("sal") || id.Contains("pimienta") || id.Contains("oregano")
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

        private int CalculateTotal(int unitPrice, int qty, PhoneDeliveryMode mode)
        {
            int effectiveUnitPrice = PhoneShopPricing.GetEffectiveUnitPrice(unitPrice);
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
                AudioManager.Instance?.PlayCoin();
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

            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Directo, "Entrega inmediata", "Recibe todo al instante (+25%)", ShowCart);
            CreateDeliveryOptionCard(deliveryRow, PhoneDeliveryMode.Paquete, "Enviar como paquetes", "Llegan al buzón en 120s", ShowCart);

            if (PhoneCartService.TryGetTotals(currentDeliveryMode, out int total, out string reason))
            {
                long subtotal = 0;
                foreach (PhoneCartLine line in lines)
                {
                    IngredientSO item = catalog.FirstOrDefault(i => i != null && i.ingredientID == line.itemID);
                    if (item != null)
                    {
                        int effectiveUnitPrice = PhoneShopPricing.GetEffectiveUnitPrice(item.buyPrice);
                        subtotal += (long)effectiveUnitPrice * line.quantity;
                    }
                }
                int surcharge = total - (int)subtotal;
                string surchargeLabel = currentDeliveryMode == PhoneDeliveryMode.Directo
                    ? "Recargo entrega inmediata (25%): "
                    : "Envío en paquete (cargo único por pedido): ";

                RectTransform payCard = AddCard("CartPayment", 96);
                VerticalLayoutGroup pvlg = payCard.gameObject.AddComponent<VerticalLayoutGroup>();
                pvlg.childAlignment = TextAnchor.MiddleLeft;
                pvlg.childControlWidth = true;
                pvlg.childControlHeight = true;
                pvlg.childForceExpandWidth = true;
                pvlg.childForceExpandHeight = false;
                pvlg.spacing = 2;
                pvlg.padding = new RectOffset(12, 12, 8, 8);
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
            ApplySprite(iconImg, item.icon, Color.white);
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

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
            AddLabel(nameCol, ChileanCurrency.Format(item.buyPrice) + " c/u", 15, TextAnchor.MiddleLeft, MutedText, false, 16);

            int lineTotal = CalculateTotal(item.buyPrice, line.quantity, currentDeliveryMode);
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
                PhoneCartService.SetQuantity(item.ingredientID, line.quantity - 1, out _);
                ShowCart();
            }, new Color(0.85f, 0.38f, 0.32f, 1f), 36f);

            CreateSmallPillButton(qtyRow, line.quantity + " un.", () => ShowCart(), MutedText, 36f);

            CreateSmallPillButton(qtyRow, "+", () =>
            {
                PhoneCartService.SetQuantity(item.ingredientID, line.quantity + 1, out _);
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
            AudioManager.Instance?.PlayCoin();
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
                ? "Tu pedido quedó confirmado. Los paquetes viajan al buzón del restaurante: sigue su estado en Paquetes."
                : "Tu compra quedó confirmada. Los productos ya están en tu inventario (revisa la cadena de frío).", 52);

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
                AddLabel(emptyCard, "Compra en la Tienda Online y tus ingredientes llegarán en paquete.", 14, TextAnchor.MiddleCenter, MutedText, false, 22);

                CreateButton("Ir a la Tienda Online", EmeraldGreen, ShowShop, 48);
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
            RectTransform card = AddCard("OrderCard_" + order.orderID, 115);
            VerticalLayoutGroup cvlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            cvlg.childAlignment = TextAnchor.MiddleLeft;
            cvlg.childControlWidth = true;
            cvlg.childControlHeight = false;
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
                    if (Shop != null && Shop.TryClaim(order.orderID, out string msg))
                    {
                        SetStatus(msg);
                        RefreshBadge();
                        ShowPaquetes();
                    }
                }, EmeraldGreen, 40f);
            }
            else
            {
                CreateSmallPillButton(actionsRow, "Acelerar (-15s · 5 monedas)", () =>
                {
                    if (Shop != null && Shop.TryAccelerateOrderWithFee(order.orderID, out string msg))
                    {
                        SetStatus(msg);
                        ShowPaquetes();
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
            Button b = circle.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(click);
            AddFullText(circle, sym, Mathf.RoundToInt(size * 0.48f), TextAnchor.MiddleCenter, Color.white, true);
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
                ApplySprite(asImg, contactAvatar, Color.white);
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
                        CreateChatBubble(msg.body, msg.isPlayerMessage);
                    }
                }

                // Indicador de mensajes adicionales
                if (threadMsgs.Count > 12)
                {
                    AddLabel(infoCol, $"+ {threadMsgs.Count - 12} más", 12, TextAnchor.MiddleLeft, MutedText, false, 14);
                }

                // Fila de Reacciones Rápidas Interactivas
                RectTransform quickRow = AddCard("QuickReactionsRow", 48);
                HorizontalLayoutGroup qhlg = quickRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                qhlg.spacing = 8;
                qhlg.childControlWidth = true;
                qhlg.childForceExpandWidth = true;

                CreateSmallPillButton(quickRow, "¡Hola!", () =>
                {
                    Shop?.SaveLocalMessage("¡Hola " + activeChatContact + "! Qué bueno saber de ti.", activeChatContact, out _);
                    ShowChat();
                }, SageLight, 38f);

                CreateSmallPillButton(quickRow, "¡Menú!", () =>
                {
                    Shop?.SaveLocalMessage("¡Acabo de preparar un nuevo plato especial en la cocina!", activeChatContact, out _);
                    ShowChat();
                }, SageLight, 38f);

                CreateSmallPillButton(quickRow, "¡Gracias!", () =>
                {
                    Shop?.SaveLocalMessage("¡Muchas gracias por visitar Villa del Chef! Siempre bienvenido/a.", activeChatContact, out _);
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
                sendBtn.sizeDelta = new Vector2(56, 44);
                sendBtn.anchoredPosition = new Vector2(-16, 0);
                Image sImg = sendBtn.gameObject.AddComponent<Image>();
                ApplySprite(sImg, pillActiveSprite, EmeraldGreenHover);
                sImg.type = Image.Type.Sliced;
                Text sendTxt = AddFullText(sendBtn, "Enviar", 16, TextAnchor.MiddleCenter, Color.white, true);
                sendTxt.font = uiFont;
                sendTxt.fontStyle = FontStyle.Bold;
                sendTxt.raycastTarget = false;
                AddTextShadow(sendTxt, new Color(0.08f, 0.2f, 0.08f, 0.6f), new Vector2(1f, -1f));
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
                CreateFriendDirectoryCard("Sofía", "Decoradora & Paisajista", "Plaza Central", GetContactAvatar("Sofía"));
                CreateFriendDirectoryCard("Diego Serena", "Crítico Gastronómico", "Avenida Las Delicias", GetContactAvatar("Diego Serena"));
                CreateFriendDirectoryCard("Elena", "Agricultora de la Villa", "Puesto de Verduras", GetContactAvatar("Elena"));
                CreateFriendDirectoryCard("Lucas", "Carpintero & Constructor", "Taller de la Villa", GetContactAvatar("Lucas"));
                CreateFriendDirectoryCard("Bruno", "Maestro Carnicero", "Puesto de Carnes", GetContactAvatar("Bruno"));
                CreateFriendDirectoryCard("Amelia", "Proveedora de Cocinas", "Bazar de Equipamiento", GetContactAvatar("Amelia"));
                CreateFriendDirectoryCard("Marina", "Pescadora Artesanal", "Ribera Elqui", GetContactAvatar("Marina"));
                CreateFriendDirectoryCard("Tomás", "Panadero Artesanal", "Panadería de la Villa", GetContactAvatar("Tomás"));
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
            ApplyButtonColors(b);
            b.onClick.AddListener(() =>
            {
                activeChatContact = contact;
                ShowChat();
            });
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.95f, true);
            Text cTxt = AddFullText(pill, contact, 14, TextAnchor.MiddleCenter, DarkText, active);
            cTxt.raycastTarget = false;
            if (active) AddTextShadow(cTxt, new Color(0.95f, 0.90f, 0.82f, 0.80f), new Vector2(1f, -1f));
        }

        private Sprite GetContactAvatar(string contact)
        {
            if (string.IsNullOrWhiteSpace(contact)) return avatarSofia;
            Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(contact);
            if (portrait != null) return portrait;

            string norm = VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId(contact);
            Sprite fallback = Resources.Load<Sprite>("UI/Phone/Avatars/" + norm)
                           ?? Resources.Load<Sprite>("UI/Phone/avatar_" + norm);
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
                CreateChatBubble("Saludos desde Vicuña. He probado platos por todo el Valle y los tuyos prometen.", true);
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
                CreateChatBubble("¡Saludos Chef! Los mejores cortes de vacuno y costillares ya están en el puesto.", true);
                CreateChatBubble("Esa parrilla de Villa del Chef va a hacer historia en el valle.", true);
            }
            else if (norm == "amelia")
            {
                CreateChatBubble("¡Hola colega! Te tengo reservada maquinaria industrial y menaje de acero para la cocina.", true);
            }
            else if (norm == "marina")
            {
                CreateChatBubble("¡Hola Chef! Salmón fresco y mariscos recién llegados del Elqui para tu menú.", true);
            }
            else if (norm == "tomas")
            {
                CreateChatBubble("¡Aroma a pan caliente! Harina pura y panecillos dorados listos para tus recetas.", true);
            }
            else
            {
                CreateChatBubble("¡Hola querido chef! La Plaza Gabriela Mistral se llena de vida con el aroma de tus recetas.", true);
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
            ApplySprite(img, active ? pillActiveSprite : pillInactiveSprite, active ? EmeraldGreen : new Color(0.92f, 0.88f, 0.82f, 1f));
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(click);
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.95f, true);
            Text sTxt = AddFullText(pill, title, 15, TextAnchor.MiddleCenter, DarkText, active);
            sTxt.raycastTarget = false;
            if (active) AddTextShadow(sTxt, new Color(0.95f, 0.90f, 0.82f, 0.80f), new Vector2(1f, -1f));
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
            ApplySprite(avImg, avatar, Color.white);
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
            string charId = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID;
            if (string.IsNullOrEmpty(charId)) charId = "alex";
            CharacterSO playerSO = Resources.Load<CharacterSO>("Characters/" + charId);
            string playerName = playerSO != null ? playerSO.displayName : (SaveManager.Instance?.SaveData?.playerName ?? "Chef Principal");

            CharacterOutfit currentOutfit = SaveManager.Instance?.SaveData?.selectedChefOutfit ?? CharacterOutfit.ChefBlack;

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
                profSprite = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(charId) ?? avatarChef;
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
            ApplySprite(avFrameImg, pillInactiveSprite, new Color(0.92f, 0.89f, 0.84f, 1f));
            avFrameImg.type = Image.Type.Sliced;

            // Imagen interior del Avatar
            RectTransform avObj = NewUIObject("ChefAvatar", avFrame).GetComponent<RectTransform>();
            avObj.anchorMin = new Vector2(0.06f, 0.06f);
            avObj.anchorMax = new Vector2(0.94f, 0.94f);
            avObj.offsetMin = Vector2.zero;
            avObj.offsetMax = Vector2.zero;
            Image aImg = avObj.gameObject.AddComponent<Image>();
            ApplySprite(aImg, profSprite, Color.white);
            aImg.preserveAspect = true;
            aImg.raycastTarget = false;

            // Badge de Nivel en la esquina del avatar
            RectTransform lvlBadge = NewUIObject("LevelBadge", avFrame).GetComponent<RectTransform>();
            lvlBadge.anchorMin = new Vector2(0.48f, 0f);
            lvlBadge.anchorMax = new Vector2(1f, 0.32f);
            lvlBadge.offsetMin = Vector2.zero;
            lvlBadge.offsetMax = Vector2.zero;
            Image badgeImg = lvlBadge.gameObject.AddComponent<Image>();
            ApplySprite(badgeImg, pillActiveSprite, GoldenTitle);
            badgeImg.type = Image.Type.Sliced;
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
            AddLabel(col, "Vicuña · Valle de Elqui, Chile", 11, TextAnchor.MiddleLeft, MutedText, false, 15);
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

            string currentGoldStr = EconomyManager.Instance != null ? EconomyManager.Instance.FormattedCoins : ("$" + (SaveManager.Instance?.SaveData?.coins ?? 0).ToString("N0"));
            int reputation = EconomyManager.Instance != null ? EconomyManager.Instance.Reputation : (SaveManager.Instance?.SaveData?.reputation ?? 0);
            int customersTotal = SaveManager.Instance?.SaveData?.customersServedTotal ?? 0;
            int dayNum = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : (SaveManager.Instance?.SaveData?.currentDay ?? 1);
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
            AddStatItem(sRow2, "Jornada en Vicuña", $"Día {dayNum} · {interval}", GoldenTitle);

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

            Text quoteText = AddLabel(quoteCard, "“Bajo el cielo más limpio del mundo, cada sabor cuenta la historia del Elqui.”", 12, TextAnchor.MiddleCenter, DarkText, false, 32);
            quoteText.fontStyle = FontStyle.Italic;
            AddLabel(quoteCard, "— Casona Gastronómica de Vicuña", 11, TextAnchor.MiddleCenter, WarmAmber, true, 16);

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

            // Crear o reutilizar PhoneMessageUI dentro del screenContent
            Transform messageUIObj = screenContent.Find("PhoneMessageUI");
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
                le.flexibleWidth = le.flexibleHeight = 1;
            }

            if (messageUI.EnsureInitialized())
            {
                messageUI.OnTabSelected();
            }
        }

        private RectTransform AddProgressBar(RectTransform parent, float fillNormalized, Color fillColor, float height = 12f)
        {
            RectTransform bg = NewUIObject("ProgressBarBg", parent).GetComponent<RectTransform>();
            LayoutElement le = bg.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            le.minHeight = height;
            le.flexibleWidth = 1f;
            Image bgImg = bg.gameObject.AddComponent<Image>();
            ApplySprite(bgImg, pillInactiveSprite, new Color(0.2f, 0.16f, 0.12f, 0.15f));
            bgImg.type = Image.Type.Sliced;

            RectTransform fill = NewUIObject("ProgressFill", bg).GetComponent<RectTransform>();
            fill.anchorMin = new Vector2(0f, 0f);
            fill.anchorMax = new Vector2(Mathf.Clamp01(fillNormalized), 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImg = fill.gameObject.AddComponent<Image>();
            ApplySprite(fillImg, pillActiveSprite, fillColor);
            fillImg.type = Image.Type.Sliced;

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
            ApplySprite(img, pillInactiveSprite, new Color(0.96f, 0.94f, 0.90f, 0.95f));
            img.type = Image.Type.Sliced;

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
            AddLabel(box, label, 11, TextAnchor.MiddleCenter, MutedText, false, 14);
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
            Color bgColor = isActive ? EmeraldGreen : new Color(0.92f, 0.90f, 0.86f, 1f);
            ApplySprite(img, isActive ? pillActiveSprite : pillInactiveSprite, bgColor);
            img.type = Image.Type.Sliced;

            Button btn = btnObj.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            ApplyButtonColors(btn);
            btn.onClick.AddListener(() => SwitchOutfit(outfit, title));

            JuicyButton jb = btnObj.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.05f, 0.95f, true);

            string caption = (isActive ? "✓ " : "") + title;
            Color txtColor = isActive ? Color.white : DarkText;
            Text label = AddFullText(btnObj, caption, 12, TextAnchor.MiddleCenter, txtColor, true);
            label.raycastTarget = false;
            if (isActive)
            {
                AddTextShadow(label, new Color(0.08f, 0.2f, 0.08f, 0.6f), new Vector2(0.5f, -0.5f));
            }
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
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = align;
            text.color = color;
            text.fontStyle = bold || size <= 18 ? FontStyle.Bold : FontStyle.Normal;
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
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.alignment = align;
            text.color = color;
            text.fontStyle = bold || size <= 18 ? FontStyle.Bold : FontStyle.Normal;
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

        private void CreateButton(string caption, Color color, UnityAction click, float height)
        {
            caption = (caption ?? "").Trim();
            RectTransform btnCard = AddCard("ActionBtn_" + caption, height);
            Image img = btnCard.GetComponent<Image>();
            // Regla QA: botones claros con rotulación oscura, incluso para acciones primarias.
            Color readableBg = Color.Lerp(color, ScreenCreamColor, 0.76f);
            ApplySprite(img, pillActiveSprite, readableBg);
            Button b = btnCard.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(click);
            JuicyButton jb = btnCard.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.04f, 0.96f, true);
            Text bTxt = AddFullText(btnCard, caption, 17, TextAnchor.MiddleCenter, DarkText, true);
            bTxt.raycastTarget = false;
            AddTextShadow(bTxt, new Color(0.08f, 0.16f, 0.08f, 0.65f), new Vector2(1.2f, -1.2f));
        }

        private void CreateSmallPillButton(Transform parent, string label, UnityAction action, Color color, float height = 38f)
        {
            label = (label ?? "").Trim();
            RectTransform pill = NewUIObject("PillBtn_" + label, parent).GetComponent<RectTransform>();
            LayoutElement le = pill.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = height;

            Image img = pill.gameObject.AddComponent<Image>();
            Color readableBg = Color.Lerp(color, ScreenCreamColor, 0.76f);
            ApplySprite(img, pillActiveSprite, readableBg);
            Button b = pill.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(action);
            JuicyButton jb = pill.gameObject.AddComponent<JuicyButton>();
            jb.Configure(1.05f, 0.94f, true);
            Text pTxt = AddFullText(pill, label, 15, TextAnchor.MiddleCenter, DarkText, true);
            pTxt.raycastTarget = false;
            AddTextShadow(pTxt, new Color(0.08f, 0.16f, 0.08f, 0.65f), new Vector2(1f, -1f));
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
            target.transform.SetParent(null, false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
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

