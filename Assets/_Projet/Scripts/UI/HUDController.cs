using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;

namespace VillaDelChef.UI
{
    public class HUDController : MonoBehaviour
    {
        public static HUDController Instance { get; private set; }

        [Header("Top Bar Display")]
        public Text coinsText;
        public Text levelText;
        public Text reputationText;
        public Slider xpSlider;
        public Text xpText;

        [Header("Action Buttons")]
        public Button buildModeButton;
        public Button storageButton;
        public Button inventoryButton;
        public Button questButton;
        public Button marketButton;
        public Button openCloseButton;
        public Sprite tutorialPointer;
        public Text openCloseText;
        public Button staffButton;
        public Button masteryButton;

        [Header("Panels")]
        public GameObject buildPanel;
        public GameObject inventoryPanel;
        public GameObject questPanel;
        public GameObject marketPanel;

        private Managers.RestaurantOperatingManager boundOperatingManager;
        private RestaurantHUDPresentation presentation;
        private float _operatingManagerRetry;
        private bool storageButtonIsFallback;

        // Canal de notificaciones no bloqueante (R14 / VDC-L4-07). Vive arriba al centro,
        // debajo de la barra superior y del tracker de misiones, nunca encima de ellos.
        public const string MiracleTaughtPrefKey = "VDC_MiracleTaught";
        private GameObject notificationPanel;
        private Text notificationText;
        private RectTransform notificationRect;
        private float notificationTopOffset = 98f;
        private float notificationRemaining;

        public string LastNotificationMessage { get; private set; } = string.Empty;
        public bool IsNotificationVisible => notificationPanel != null && notificationPanel.activeSelf;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // Ocultar el botón legado antes del primer frame: el comercio canónico
            // ocurre en los puestos de la villa o en la tienda del teléfono.
            HideLegacyMarketButton();
        }

        private void Start()
        {
            RegisterEvents();

            if (buildModeButton != null)
            {
                bool allowBuild = BuildManager.IsBuildModeAllowedInActiveScene();
                buildModeButton.gameObject.SetActive(allowBuild);
                buildModeButton.onClick.RemoveAllListeners();
                buildModeButton.onClick.AddListener(OnBuildButtonClicked);
            }
            if (storageButton != null)
            {
                storageButton.onClick.RemoveAllListeners();
                storageButton.onClick.AddListener(OnStorageButtonClicked);
            }
            if (inventoryButton != null)
            {
                inventoryButton.onClick.RemoveAllListeners();
                inventoryButton.onClick.AddListener(() =>
                {
                    if (InventoryUI.Instance != null)
                    {
                        if (!InventoryUI.Instance.IsOpen() && InventoryUI.IsBlockedByPhoneOrTutorial()) return;
                        InventoryUI.Instance.Toggle();
                    }
                    else if (inventoryPanel != null)
                    {
                        var inv = (inventoryPanel.GetComponent<InventoryUI>() is var inventoryUIRef && inventoryUIRef != null ? inventoryUIRef : inventoryPanel.GetComponentInChildren<InventoryUI>(true));
                        if (inv != null)
                        {
                            if (!inv.IsOpen() && InventoryUI.IsBlockedByPhoneOrTutorial()) return;
                            inv.Toggle();
                        }
                        else
                        {
                            if (!inventoryPanel.activeSelf && InventoryUI.IsBlockedByPhoneOrTutorial()) return;
                            inventoryPanel.SetActive(!inventoryPanel.activeSelf);
                        }
                    }
                });
            }
            if (questButton != null)
            {
                questButton.onClick.RemoveAllListeners();
                questButton.onClick.AddListener(() =>
                {
                    if (PhoneUIController.Instance != null)
                    {
                        PhoneUIController.Instance.OpenToView(PhoneUIController.View.Misiones);
                    }
                    else if (QuestUI.Instance != null)
                    {
                        QuestUI.Instance.Toggle();
                    }
                    else if (questPanel != null)
                    {
                        questPanel.SetActive(!questPanel.activeSelf);
                    }
                });
            }
            HideLegacyMarketButton();

            if (openCloseButton != null)
            {
                openCloseButton.onClick.RemoveAllListeners();
                openCloseButton.onClick.AddListener(OnOpenCloseClicked);
            }
            else
            {
                CreateFallbackOpenCloseButton();
            }

            if (staffButton != null)
            {
                staffButton.onClick.RemoveAllListeners();
                staffButton.onClick.AddListener(() =>
                {
                    if (StaffMenuUI.Instance != null) StaffMenuUI.Instance.Toggle();
                    else StaffMenuUI.CreateFallbackModal();
                });
            }
            else
            {
                CreateFallbackStaffButton();
            }

            if (masteryButton != null)
            {
                masteryButton.onClick.RemoveAllListeners();
                masteryButton.onClick.AddListener(() =>
                {
                    RecipeMasteryUI mastery = (RecipeMasteryUI.Instance is var recipeMasteryUIRef && recipeMasteryUIRef != null ? recipeMasteryUIRef : RecipeMasteryUI.CreateFallbackModal());
                    if (mastery != null) mastery.Toggle();
                });
            }
            else
            {
                CreateFallbackMasteryButton();
            }

            var opMgr = ResolveOperatingManager(createIfMissing: false);
            if (opMgr != null)
            {
                BindOperatingManager(opMgr);
            }

            // Sync initial states if managers are already up
            if (Economy.EconomyManager.Instance != null)
            {
                UpdateCoins(Economy.EconomyManager.Instance.Coins);
                UpdateReputation(Economy.EconomyManager.Instance.Reputation);
            }
            if (Progression.ProgressionManager.Instance != null)
            {
                UpdateXP(Progression.ProgressionManager.Instance.CurrentExperience, Progression.ProgressionManager.Instance.CurrentLevel);
            }

            // Sincronizar y embellecer estilo tipográfico y feedback táctil de toda la interfaz superior
            ApplyCozyHUDStyle();

            // Asegurar reloj de ciclo día/noche en la barra superior (TopBar)
            if (DayNightClockUI.Instance == null)
            {
                Transform topBar = transform.Find("TopBar");
                if (topBar != null)
                {
                    GameObject clockGO = new GameObject("ClockWidget_TopRight", typeof(RectTransform), typeof(DayNightClockUI));
                    clockGO.transform.SetParent(topBar, false);
                    var clockUI = clockGO.GetComponent<DayNightClockUI>();
                    clockUI.EnsureLayoutIntegrity();
                }
            }
            else
            {
                DayNightClockUI.Instance.EnsureCorrectParent();
                DayNightClockUI.Instance.EnsureLayoutIntegrity();
            }

            // Instalar primero los widgets auxiliares para que la presentación
            // responsive pueda colocarlos debajo de la barra superior en el mismo frame.
            TableOrderNotesUI.EnsureInstalled(this);
            QuestHUDTrackerUI.EnsureInstalled(this);

            presentation = GetComponent<RestaurantHUDPresentation>();
            if (presentation == null) presentation = gameObject.AddComponent<RestaurantHUDPresentation>();
            presentation.Configure(this, DayNightClockUI.Instance);

            if (storageButton == null)
            {
                CreateFallbackStorageButton();
            }

            Canvas mainCanvas = (GetComponentInParent<Canvas>() is var canvasRef && canvasRef != null ? canvasRef : GetComponent<Canvas>());
            MobileTouchControlsUI.EnsureInstalled(mainCanvas);

            NPCConversationDialogueUI.EnsureInstalled(this);

            PhoneUIController.EnsureInstalled();
        }

        /// <summary>
        /// Recalcula el dock cuando el tracker contextual de misiones aparece o
        /// desaparece, para no dejar dos accesos simultáneos a Misiones.
        /// </summary>
        public void RefreshResponsiveLayout()
        {
            if (presentation == null) presentation = GetComponent<RestaurantHUDPresentation>();
            if (presentation != null) presentation.RefreshLayout();
        }

        private void HideLegacyMarketButton()
        {
            // Campos conservados solo por compatibilidad con escenas serializadas antiguas.
            // Ni el botón TIENDA ni el botón MISIONES se muestran en el HUD canónico:
            // el comercio se realiza en puestos/teléfono y las misiones se gestionan
            // exclusivamente desde el smartphone y el tracker flotante de esquina.
            if (marketButton != null)
            {
                marketButton.gameObject.SetActive(false);
            }
            if (questButton != null)
            {
                questButton.gameObject.SetActive(false);
            }
        }

        private void ApplyCozyHUDStyle()
        {
            Transform topBar = transform.Find("TopBar");
            if (topBar != null)
            {
                var tbImg = topBar.GetComponent<Image>();
                if (tbImg != null) tbImg.raycastTarget = false;
            }

            if (coinsText != null) UIFontHelper.ApplyCozyStyle(coinsText, 17, new Color(1f, 0.90f, 0.40f), true);
            if (levelText != null) UIFontHelper.ApplyCozyStyle(levelText, 15, Color.white, true);
            if (reputationText != null) UIFontHelper.ApplyCozyStyle(reputationText, 16, new Color(1f, 0.85f, 0.50f), true);
            if (xpText != null) UIFontHelper.ApplyCozyStyle(xpText, 14, new Color(0.92f, 0.94f, 0.96f), true);

            UIFontHelper.SetupButton(buildModeButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(storageButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(inventoryButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(questButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(marketButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(openCloseButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(staffButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(masteryButton, 1.06f, 0.94f);
        }

        private void OnEnable()
        {
            Managers.MiracleManager.OnMiracleUnlocked -= HandleMiracleUnlocked;
            Managers.MiracleManager.OnMiracleUnlocked += HandleMiracleUnlocked;
        }

        private void OnDisable()
        {
            Managers.MiracleManager.OnMiracleUnlocked -= HandleMiracleUnlocked;
        }

        private void RegisterEvents()
        {
            GameEvents.OnCoinsChanged += UpdateCoins;
            GameEvents.OnReputationChanged += UpdateReputation;
            GameEvents.OnExperienceChanged += UpdateXP;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
            Managers.MiracleManager.OnMiracleUnlocked -= HandleMiracleUnlocked;
            Managers.MiracleManager.OnMiracleUnlocked += HandleMiracleUnlocked;
        }

        private void Update()
        {
            // Sondeo diferido: si el RestaurantOperatingManager todavia no estaba
            // disponible en Start(), reintentar como maximo una vez por segundo para
            // no escanear la escena completa en cada frame mientras no exista.
            if (boundOperatingManager == null)
            {
                _operatingManagerRetry -= Time.unscaledDeltaTime;
                if (_operatingManagerRetry <= 0f)
                {
                    _operatingManagerRetry = 1f;
                    var mgr = ResolveOperatingManager(createIfMissing: false);
                    if (mgr != null)
                    {
                        BindOperatingManager(mgr);
                    }
                }
            }

            if (notificationRemaining > 0f)
            {
                notificationRemaining -= Time.unscaledDeltaTime;
                if (notificationRemaining <= 0f && notificationPanel != null)
                {
                    notificationPanel.SetActive(false);
                }
            }

            HandleGamepadModalInput();
        }

        private static void HandleGamepadModalInput()
        {
            if (PauseMenuUI.IsPaused || UIInputFocusGuard.KitchenBlocksInput) return;

            bool backPressed = UIInputFocusGuard.IsGamepadBackPressed();

            if (UIInputFocusGuard.IsPhoneBlockingWorld)
            {
                if (backPressed)
                {
                    if (!UIInputFocusGuard.ReleaseTextFocus())
                    {
                        UIInputFocusGuard.TryNavigatePhoneBack();
                    }
                }
                return;
            }

            GameObject staffRoot = UIInputFocusGuard.GetStaffMenuRoot();
            if (staffRoot != null && staffRoot.activeInHierarchy)
            {
                UIInputFocusGuard.EnsureModalSelection(staffRoot);
                UIInputFocusGuard.HandleDpadNavigation(staffRoot);
                if (backPressed && !UIInputFocusGuard.ReleaseTextFocus())
                {
                    StaffMenuUI.Instance?.Close();
                }
                return;
            }

            if (RecipeMasteryUI.Instance != null && RecipeMasteryUI.Instance.IsOpen)
            {
                GameObject masteryRoot = RecipeMasteryUI.Instance.panelRoot != null
                    ? RecipeMasteryUI.Instance.panelRoot
                    : RecipeMasteryUI.Instance.gameObject;
                UIInputFocusGuard.EnsureModalSelection(masteryRoot);
                UIInputFocusGuard.HandleDpadNavigation(masteryRoot);
                if (backPressed && !UIInputFocusGuard.ReleaseTextFocus())
                {
                    RecipeMasteryUI.Instance.Close();
                }
                return;
            }

            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen())
            {
                GameObject invRoot = InventoryUI.Instance.panelRoot != null
                    ? InventoryUI.Instance.panelRoot
                    : InventoryUI.Instance.gameObject;
                UIInputFocusGuard.EnsureModalSelection(invRoot);
                UIInputFocusGuard.HandleDpadNavigation(invRoot);
                if (backPressed && !UIInputFocusGuard.ReleaseTextFocus())
                {
                    InventoryUI.Instance.Close();
                }
                return;
            }

            if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy)
            {
                UIInputFocusGuard.EnsureModalSelection(OrderBoardUI.Instance.panelRoot);
                UIInputFocusGuard.HandleDpadNavigation(OrderBoardUI.Instance.panelRoot);
                if (backPressed && !UIInputFocusGuard.ReleaseTextFocus())
                {
                    OrderBoardUI.Instance.Close();
                }
                return;
            }

            if (BuildUI.Instance != null && BuildUI.Instance.panelRoot != null && BuildUI.Instance.panelRoot.activeInHierarchy)
            {
                UIInputFocusGuard.EnsureModalSelection(BuildUI.Instance.panelRoot);
                UIInputFocusGuard.HandleDpadNavigation(BuildUI.Instance.panelRoot);
                if (backPressed && !UIInputFocusGuard.ReleaseTextFocus())
                {
                    BuildManager.Instance?.SetBuildMode(false);
                }
            }
        }

        private Rect _lastFallbackSafeArea;
        private int _lastFallbackScreenWidth = -1;
        private int _lastFallbackScreenHeight = -1;
        private RectTransform _lastFallbackRect;

        private void LateUpdate()
        {
            if (!storageButtonIsFallback || storageButton == null) return;
            RectTransform rt = storageButton.transform as RectTransform;
            if (rt == null) return;
            if (_lastFallbackRect == rt && _lastFallbackSafeArea == Screen.safeArea &&
                _lastFallbackScreenWidth == Screen.width && _lastFallbackScreenHeight == Screen.height)
                return;
            ApplyFallbackStorageButtonLayout(rt);
        }

        private void OnDestroy()
        {
            GameEvents.OnCoinsChanged -= UpdateCoins;
            GameEvents.OnReputationChanged -= UpdateReputation;
            GameEvents.OnExperienceChanged -= UpdateXP;
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;
            Managers.MiracleManager.OnMiracleUnlocked -= HandleMiracleUnlocked;

            if (boundOperatingManager != null)
                boundOperatingManager.OnOperatingPhaseChanged -= UpdateOperatingStateDisplay;

            if (Instance == this)
                Instance = null;
        }

        /// <summary>
        /// Envía un aviso breve al jugador a través del canal de notificaciones del HUD.
        /// </summary>
        public static bool NotifyPlayer(string message, float duration = 4.5f)
        {
            if (string.IsNullOrWhiteSpace(message)) return false;
            if (Instance != null)
            {
                Instance.ShowNotification(message, duration);
                return true;
            }
            // L4-12: si el HUD aún no corrió Awake (orden de inicialización o EditMode, donde
            // AddComponent no ejecuta Awake), Instance es null aunque exista un HUD activo.
            // Se busca el HUD vivo para que el aviso no se pierda en la consola.
            HUDController hud = UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Exclude);
            if (hud != null)
            {
                hud.ShowNotification(message, duration);
                return true;
            }
            Debug.Log("[HUDController] Aviso al jugador: " + message);
            return false;
        }

        /// <summary>
        /// Muestra una notificación compacta y no bloqueante en la zona libre superior
        /// central del HUD, debajo de la barra y del tracker de misiones (R14/R22).
        /// </summary>
        public void ShowNotification(string message, float duration = 4.5f)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            EnsureNotificationBanner();
            LastNotificationMessage = message;
            if (notificationText != null)
                notificationText.text = message;
            if (notificationPanel != null)
            {
                RectTransform panelRect = notificationPanel.GetComponent<RectTransform>();
                if (panelRect != null)
                {
                    float desiredHeight = message.Length > 95 ? 116f : 76f;
                    panelRect.sizeDelta = new Vector2(390f, desiredHeight);
                }
                ApplyNotificationPlacement(notificationTopOffset);
                notificationPanel.SetActive(true);
                notificationPanel.transform.SetAsLastSibling();
            }
            notificationRemaining = Mathf.Max(1f, duration);
        }

        /// <summary>
        /// VDC-L3-07d: enseña los Milagros por única vez (flag PlayerPrefs VDC_MiracleTaught)
        /// cuando se desbloquea el primer milagro, mediante un aviso de esquina de Don Mateo (R14).
        /// </summary>
        public static bool TryShowFirstMiracleTeaching(ScriptableObjects.MiracleSO miracle)
        {
            if (miracle == null) return false;
            if (PlayerPrefs.GetInt(MiracleTaughtPrefKey, 0) != 0) return false;

            PlayerPrefs.SetInt(MiracleTaughtPrefKey, 1);
            PlayerPrefs.Save();

            string message = BuildFirstMiracleTeachingMessage(miracle);
            if (!NotifyPlayer(message, 8f) && Instance == null)
            {
                HUDController hud = UnityEngine.Object.FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
                if (hud != null)
                    hud.ShowNotification(message, 8f);
            }
            return true;
        }

        /// <summary>
        /// Construye el aviso de 2 frases de Don Mateo explicando el efecto, la fatiga y la recarga.
        /// </summary>
        public static string BuildFirstMiracleTeachingMessage(ScriptableObjects.MiracleSO miracle)
        {
            string miracleName = miracle != null && !string.IsNullOrWhiteSpace(miracle.miracleName)
                ? miracle.miracleName.Trim()
                : (miracle != null && !string.IsNullOrWhiteSpace(miracle.miracleID) ? miracle.miracleID.Trim() : "tu primer milagro");

            string effect = miracle != null && !string.IsNullOrWhiteSpace(miracle.description)
                ? miracle.description.Trim().TrimEnd('.')
                : "te da un impulso especial durante el servicio";

            return $"{VillaDelChef.Managers.TutorialManager.MentorName}: {miracleName} — {effect}. Al terminar deja unos segundos de fatiga y luego recarga para volver a usarlo.";
        }

        private void HandleMiracleUnlocked(ScriptableObjects.MiracleSO miracle)
        {
            TryShowFirstMiracleTeaching(miracle);
        }

        private void EnsureNotificationBanner()
        {
            if (notificationPanel != null) return;

            Canvas hostCanvas = GetComponentInParent<Canvas>();
            Transform parentTransform = hostCanvas != null ? hostCanvas.transform : null;
            if (parentTransform == null)
            {
                GameObject canvasObj = new GameObject("HUDNotificationCanvas", typeof(Canvas), typeof(CanvasScaler));
                canvasObj.transform.SetParent(transform, false);
                Canvas canvas = canvasObj.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 950;
                CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1280f, 720f);
                scaler.matchWidthOrHeight = 0.5f;
                parentTransform = canvasObj.transform;
            }

            notificationPanel = new GameObject("HUDNotificationBanner", typeof(RectTransform), typeof(Image));
            notificationPanel.transform.SetParent(parentTransform, false);

            RectTransform panelRect = notificationPanel.GetComponent<RectTransform>();
            notificationRect = panelRect;
            // Zona libre superior central: debajo de la barra superior y del tracker.
            panelRect.anchorMin = new Vector2(0.5f, 1f);
            panelRect.anchorMax = new Vector2(0.5f, 1f);
            panelRect.pivot = new Vector2(0.5f, 1f);
            panelRect.sizeDelta = new Vector2(390f, 76f);
            panelRect.anchoredPosition = new Vector2(0f, -notificationTopOffset);

            Image bg = notificationPanel.GetComponent<Image>();
            bg.color = new Color(0.95f, 0.91f, 0.79f, 0.96f);
            bg.raycastTarget = false;

            GameObject textObj = new GameObject("NotificationText", typeof(RectTransform), typeof(Text));
            textObj.transform.SetParent(notificationPanel.transform, false);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(14f, 8f);
            textRect.offsetMax = new Vector2(-14f, -8f);

            notificationText = textObj.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(notificationText, 16, new Color(0.16f, 0.14f, 0.11f, 1f), false);
            notificationText.alignment = TextAnchor.MiddleLeft;
            notificationText.horizontalOverflow = HorizontalWrapMode.Wrap;
            notificationText.verticalOverflow = VerticalWrapMode.Overflow;
            notificationText.raycastTarget = false;

            notificationPanel.SetActive(false);
        }

        /// <summary>
        /// Reubica el banner de avisos en la zona libre superior central (R14/R22):
        /// debajo de la barra superior y, cuando el tracker de misiones está visible,
        /// debajo de su tarjeta y de su toast de recompensa para no taparlos nunca.
        /// El offset se recibe en unidades de referencia del canvas.
        /// </summary>
        public void ApplyNotificationPlacement(float topOffset)
        {
            notificationTopOffset = Mathf.Max(0f, topOffset);
            if (notificationPanel == null) return;
            if (notificationRect == null) notificationRect = notificationPanel.GetComponent<RectTransform>();
            if (notificationRect == null) return;

            notificationRect.anchorMin = new Vector2(0.5f, 1f);
            notificationRect.anchorMax = new Vector2(0.5f, 1f);
            notificationRect.pivot = new Vector2(0.5f, 1f);
            notificationRect.anchoredPosition = new Vector2(0f, -notificationTopOffset);

            RectTransform parentRect = notificationRect.parent as RectTransform;
            if (parentRect != null && parentRect.rect.width > 0f)
            {
                float maxWidth = Mathf.Max(220f, parentRect.rect.width - 32f);
                float width = Mathf.Min(notificationRect.sizeDelta.x, maxWidth);
                notificationRect.sizeDelta = new Vector2(width, notificationRect.sizeDelta.y);
            }
        }

        private void OnOpenCloseClicked()
        {
            Managers.RestaurantOperatingManager manager = ResolveOperatingManager(createIfMissing: true);
            if (manager == null)
            {
                Debug.LogError("[HUDController] No fue posible crear o localizar RestaurantOperatingManager.");
                return;
            }

            BindOperatingManager(manager);
            manager.ToggleOperatingState();
            // El evento mantiene el HUD sincronizado; esta actualización inmediata también
            // cubre administradores recuperados en el mismo clic.
            UpdateOperatingStateDisplay(manager.State);
        }

        private Managers.RestaurantOperatingManager ResolveOperatingManager(bool createIfMissing)
        {
            Managers.RestaurantOperatingManager manager = Managers.RestaurantOperatingManager.Instance;
            if (manager == null)
                manager = Object.FindAnyObjectByType<Managers.RestaurantOperatingManager>(FindObjectsInactive.Include);
            if (manager == null && createIfMissing)
            {
                GameObject managerObject = new GameObject("RestaurantOperatingManager_RuntimeRecovery");
                manager = managerObject.AddComponent<Managers.RestaurantOperatingManager>();
                Debug.LogWarning("[HUDController] RestaurantOperatingManager faltaba; se instaló una instancia de recuperación.");
            }
            return manager;
        }

        private void BindOperatingManager(Managers.RestaurantOperatingManager manager)
        {
            if (boundOperatingManager == manager) return;
            if (boundOperatingManager != null)
                boundOperatingManager.OnOperatingPhaseChanged -= UpdateOperatingStateDisplay;
            boundOperatingManager = manager;
            if (boundOperatingManager != null)
            {
                boundOperatingManager.OnOperatingPhaseChanged += UpdateOperatingStateDisplay;
                UpdateOperatingStateDisplay(boundOperatingManager.State);
            }
        }

        private void UpdateOperatingStateDisplay(Managers.RestaurantOperatingState phase)
        {
            bool isOpen = phase == Managers.RestaurantOperatingState.Open;
            if (openCloseText != null)
            {
                switch (phase)
                {
                    case Managers.RestaurantOperatingState.Opening: openCloseText.text = "ABRIENDO"; break;
                    case Managers.RestaurantOperatingState.Open: openCloseText.text = "ABIERTO"; break;
                    case Managers.RestaurantOperatingState.Closing: openCloseText.text = "CERRANDO"; break;
                    default: openCloseText.text = "CERRADO"; break;
                }
                openCloseText.color = UIDesignTheme.ColorTextDark;
            }

            RestaurantHUDPresentation presentation = GetComponent<RestaurantHUDPresentation>();
            if (presentation != null && presentation.IsConfigured)
            {
                presentation.ApplyOperatingPhase(phase);
                return;
            }

            if (openCloseButton != null)
            {
                var img = openCloseButton.GetComponent<Image>();
                if (img != null)
                {
                    Sprite s = Resources.Load<Sprite>(isOpen ? "UI/Buttons/ui_btn_status_open" : "UI/Buttons/ui_btn_status_closed");
                    if (s != null)
                    {
                        img.sprite = s;
                        img.type = Image.Type.Sliced;
                        img.color = Color.white;
                    }
                    else
                    {
                        img.color = isOpen ? new Color(0.2f, 0.65f, 0.3f) : new Color(0.85f, 0.28f, 0.25f);
                    }
                }
            }
        }

        private void CreateFallbackOpenCloseButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject btnGO = new GameObject("Btn_OpenCloseRestaurant");
            btnGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(20f, -80f);
            rt.sizeDelta = new Vector2(130, 48);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.85f, 0.28f, 0.25f);
            img.raycastTarget = true;

            openCloseButton = btnGO.AddComponent<Button>();
            openCloseButton.targetGraphic = img;
            openCloseButton.onClick.AddListener(OnOpenCloseClicked);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            openCloseText = textGO.AddComponent<Text>();
            openCloseText.text = "CERRADO";
            openCloseText.font = UIFontHelper.GetCozyFont();
            openCloseText.fontSize = 17;
            openCloseText.fontStyle = FontStyle.Bold;
            openCloseText.alignment = TextAnchor.MiddleCenter;
            openCloseText.color = Color.white;
            openCloseText.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(openCloseText, 17, Color.white, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;

            UIFontHelper.SetupButton(openCloseButton, 1.06f, 0.94f);

            if (Managers.RestaurantOperatingManager.Instance != null)
            {
                UpdateOperatingStateDisplay(Managers.RestaurantOperatingManager.Instance.State);
            }
        }

        private void CreateFallbackStaffButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject btnGO = new GameObject("Btn_StaffMenu");
            btnGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(160f, -80f);
            rt.sizeDelta = new Vector2(120, 48);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.24f, 0.45f, 0.72f);
            img.raycastTarget = true;

            staffButton = btnGO.AddComponent<Button>();
            staffButton.targetGraphic = img;
            staffButton.onClick.AddListener(() =>
            {
                if (StaffMenuUI.Instance != null) StaffMenuUI.Instance.Toggle();
                else StaffMenuUI.CreateFallbackModal();
            });

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            Text t = textGO.AddComponent<Text>();
            t.text = "PERSONAL";
            t.font = UIFontHelper.GetCozyFont();
            t.fontSize = 16;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(t, 16, Color.white, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;

            UIFontHelper.SetupButton(staffButton, 1.06f, 0.94f);
        }

        private void CreateFallbackMasteryButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject btnGO = new GameObject("Btn_RecipeMastery");
            btnGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(290f, -80f);
            rt.sizeDelta = new Vector2(120, 48);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.85f, 0.65f, 0.15f);
            img.raycastTarget = true;

            masteryButton = btnGO.AddComponent<Button>();
            masteryButton.targetGraphic = img;
            masteryButton.onClick.AddListener(() =>
            {
                RecipeMasteryUI mastery = (RecipeMasteryUI.Instance is var recipeMasteryUIRef && recipeMasteryUIRef != null ? recipeMasteryUIRef : RecipeMasteryUI.CreateFallbackModal());
                if (mastery != null) mastery.Toggle();
            });

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            Text t = textGO.AddComponent<Text>();
            t.text = "MAESTRÍA";
            t.font = UIFontHelper.GetCozyFont();
            t.fontSize = 15;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(t, 15, Color.white, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;

            UIFontHelper.SetupButton(masteryButton, 1.06f, 0.94f);
        }

        public void OnStorageButtonClicked()
        {
            if (InventoryUI.IsBlockedByPhoneOrTutorial()) return;
            BuildManager manager = (BuildManager.Instance is var buildManagerRef && buildManagerRef != null ? buildManagerRef
                : Object.FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include));
            BuildUI buildUI = BuildUI.Instance;
            if (buildUI == null && buildPanel != null) buildUI = buildPanel.GetComponent<BuildUI>();
            if (manager != null)
            {
                if (!manager.isBuildMode) manager.SetBuildMode(true);
            }
            if (buildPanel != null) buildPanel.SetActive(true);
            if (buildUI != null) buildUI.OpenStorageTab();
        }

        private void CreateFallbackStorageButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject btnGO = new GameObject("Btn_AlmacenHUD");
            btnGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            ApplyFallbackStorageButtonLayout(rt);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.20f, 0.45f, 0.35f, 0.95f);

            storageButton = btnGO.AddComponent<Button>();
            storageButton.targetGraphic = img;

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform trt = textGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            Text t = textGO.AddComponent<Text>();
            t.text = "ALMACÉN";
            UIFontHelper.ApplyCozyStyle(t, 14, Color.white, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            storageButton.onClick.AddListener(OnStorageButtonClicked);
            UIFontHelper.SetupButton(storageButton, 1.05f, 0.95f);
            storageButtonIsFallback = true;

            // Fallback standalone (no pertenece al dock de acciones): se ancla abajo al
            // centro, libre del joystick, la pestaña del teléfono, el botón de acción y el dock.
            // No se llama RefreshResponsiveLayout() porque la presentación responsive lo absorbería
            // al dock y reanclaría a (0,1), rompiendo la posición canónica del fallback.
            ApplyFallbackStorageButtonLayout(rt);
        }

        private void ApplyFallbackStorageButtonLayout(RectTransform rt)
        {
            if (rt == null) return;
            _lastFallbackRect = rt;
            _lastFallbackSafeArea = Screen.safeArea;
            _lastFallbackScreenWidth = Screen.width;
            _lastFallbackScreenHeight = Screen.height;
            // Zona libre sobre el dock inferior central: no pisa el joystick (abajo
            // izquierda), el botón de acción ni la pestaña del teléfono (abajo derecha).
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 80f);
            rt.sizeDelta = new Vector2(100f, 48f);
        }

        private void UpdateCoins(int coins)
        {
            if (coinsText != null) coinsText.text = Economy.ChileanCurrency.Format(coins);
        }

        private void UpdateReputation(int rep)
        {
            if (reputationText != null) reputationText.text = rep.ToString();
        }

        private void UpdateXP(int currentXP, int currentLevel)
        {
            if (levelText != null) levelText.text = $"Nivel {currentLevel}";

            int requiredXP = Progression.ProgressionManager.Instance != null ?
                Progression.ProgressionManager.Instance.GetExperienceRequiredForLevel(currentLevel) : 100;

            if (xpSlider != null)
            {
                xpSlider.minValue = 0;
                xpSlider.maxValue = requiredXP;
                xpSlider.value = currentXP;
            }
            if (xpText != null)
            {
                xpText.text = $"{currentXP} / {requiredXP} XP";
            }
        }

        private void OnBuildButtonClicked()
        {
            if (!BuildManager.IsBuildModeAllowedInActiveScene())
            {
                if (buildPanel != null) buildPanel.SetActive(false);
                return;
            }
            BuildManager manager = (BuildManager.Instance is var buildManagerRef && buildManagerRef != null ? buildManagerRef
                : Object.FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include));
            if ((manager == null || !manager.isBuildMode) && InventoryUI.IsBlockedByPhoneOrTutorial()) return;
            if (manager != null)
            {
                manager.ToggleBuildMode();
                if (buildPanel != null) buildPanel.SetActive(manager.isBuildMode);
            }
            else if (buildPanel != null) buildPanel.SetActive(true);
        }

        private void HandleBuildModeToggled(bool isBuildMode)
        {
            if (buildPanel != null)
            {
                buildPanel.SetActive(isBuildMode);
            }
        }

        public void OpenMultiplayerLobby()
        {
            VillaDelChef.UI.Multiplayer.MultiplayerLobbyUI.ShowLobby();
        }

        public void ToggleMusicJukebox()
        {
            var jukebox = (VillaDelChef.UI.Music.InGameMusicJukeboxUI.Instance is var inGameMusicJukeboxUIRef && inGameMusicJukeboxUIRef != null ? inGameMusicJukeboxUIRef
                : Object.FindAnyObjectByType<VillaDelChef.UI.Music.InGameMusicJukeboxUI>(FindObjectsInactive.Include));
            if (jukebox != null)
            {
                jukebox.ShowWidget();
            }
            else
            {
                var go = new GameObject("InGameMusicJukeboxUI");
                jukebox = go.AddComponent<VillaDelChef.UI.Music.InGameMusicJukeboxUI>();
                jukebox.ShowWidget();
            }
        }
    }
}
