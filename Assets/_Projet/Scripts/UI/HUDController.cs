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
        private bool _operatingManagerBound;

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
                buildModeButton.onClick.AddListener(OnBuildButtonClicked);
            }
            if (storageButton != null)
            {
                storageButton.onClick.AddListener(OnStorageButtonClicked);
            }
            else
            {
                CreateFallbackStorageButton();
            }
            if (inventoryButton != null)
            {
                inventoryButton.onClick.AddListener(() => InventoryUI.Instance?.Toggle());
            }
            if (questButton != null)
            {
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
                });
            }
            HideLegacyMarketButton();

            if (openCloseButton != null)
            {
                openCloseButton.onClick.AddListener(OnOpenCloseClicked);
            }
            else
            {
                CreateFallbackOpenCloseButton();
            }

            if (staffButton != null)
            {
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
                masteryButton.onClick.AddListener(() =>
                {
                    if (RecipeMasteryUI.Instance != null) RecipeMasteryUI.Instance.Toggle();
                    else RecipeMasteryUI.CreateFallbackModal();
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
                _operatingManagerBound = true;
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

            Canvas mainCanvas = GetComponentInParent<Canvas>() ?? GetComponent<Canvas>();
            MobileTouchControlsUI.EnsureInstalled(mainCanvas);

            NPCConversationDialogueUI.EnsureInstalled(this);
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
            // Campo conservado solo por compatibilidad con escenas serializadas antiguas.
            // No se crea ni se muestra en el HUD canónico.
            if (marketButton != null)
            {
                marketButton.gameObject.SetActive(false);
            }
        }

        private void ApplyCozyHUDStyle()
        {
            if (coinsText != null) UIFontHelper.ApplyCozyStyle(coinsText, 17, ExteriorUITheme.Ink, true);
            if (levelText != null) UIFontHelper.ApplyCozyStyle(levelText, 15, ExteriorUITheme.Ink, true);
            if (reputationText != null) UIFontHelper.ApplyCozyStyle(reputationText, 16, ExteriorUITheme.Ink, true);
            if (xpText != null) UIFontHelper.ApplyCozyStyle(xpText, 13, ExteriorUITheme.Ink, true);

            UIFontHelper.SetupButton(buildModeButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(inventoryButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(questButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(marketButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(openCloseButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(staffButton, 1.06f, 0.94f);
            UIFontHelper.SetupButton(masteryButton, 1.06f, 0.94f);
        }

        private void RegisterEvents()
        {
            GameEvents.OnCoinsChanged += UpdateCoins;
            GameEvents.OnReputationChanged += UpdateReputation;
            GameEvents.OnExperienceChanged += UpdateXP;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggled;
        }

        private void Update()
        {
            // Sondeo diferido: si el RestaurantOperatingManager todavia no estaba
            // disponible en Start(), intentar enlazarse en cuanto aparezca.
            if (!_operatingManagerBound)
            {
                var mgr = ResolveOperatingManager(createIfMissing: false);
                if (mgr != null)
                {
                    BindOperatingManager(mgr);
                    _operatingManagerBound = true;
                    UpdateOperatingStateDisplay(mgr.State);
                }
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnCoinsChanged -= UpdateCoins;
            GameEvents.OnReputationChanged -= UpdateReputation;
            GameEvents.OnExperienceChanged -= UpdateXP;
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggled;

            if (boundOperatingManager != null)
                boundOperatingManager.OnOperatingPhaseChanged -= UpdateOperatingStateDisplay;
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
            _operatingManagerBound = true;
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
                openCloseText.color = ExteriorUITheme.Ink;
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
            rt.sizeDelta = new Vector2(130, 42);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.85f, 0.28f, 0.25f);

            openCloseButton = btnGO.AddComponent<Button>();
            openCloseButton.onClick.AddListener(OnOpenCloseClicked);
            UIFontHelper.SetupButton(openCloseButton, 1.06f, 0.94f);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            openCloseText = textGO.AddComponent<Text>();
            openCloseText.text = "CERRADO";
            openCloseText.font = UIFontHelper.GetCozyFont();
            openCloseText.fontSize = 17;
            openCloseText.fontStyle = FontStyle.Bold;
            openCloseText.alignment = TextAnchor.MiddleCenter;
            openCloseText.color = ExteriorUITheme.Ink;
            UIFontHelper.ApplyCozyStyle(openCloseText, 17, ExteriorUITheme.Ink, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;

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
            rt.sizeDelta = new Vector2(120, 42);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.24f, 0.45f, 0.72f);

            staffButton = btnGO.AddComponent<Button>();
            staffButton.onClick.AddListener(() =>
            {
                if (StaffMenuUI.Instance != null) StaffMenuUI.Instance.Toggle();
                else StaffMenuUI.CreateFallbackModal();
            });
            UIFontHelper.SetupButton(staffButton, 1.06f, 0.94f);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            Text t = textGO.AddComponent<Text>();
            t.text = "PERSONAL";
            t.font = UIFontHelper.GetCozyFont();
            t.fontSize = 16;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = ExteriorUITheme.Ink;
            UIFontHelper.ApplyCozyStyle(t, 16, ExteriorUITheme.Ink, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;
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
            rt.sizeDelta = new Vector2(120, 42);

            Image img = btnGO.AddComponent<Image>();
            img.color = new Color(0.85f, 0.65f, 0.15f);

            masteryButton = btnGO.AddComponent<Button>();
            masteryButton.onClick.AddListener(() =>
            {
                if (RecipeMasteryUI.Instance != null) RecipeMasteryUI.Instance.Toggle();
                else RecipeMasteryUI.CreateFallbackModal();
            });
            UIFontHelper.SetupButton(masteryButton, 1.06f, 0.94f);

            GameObject textGO = new GameObject("Label");
            textGO.transform.SetParent(btnGO.transform, false);
            Text t = textGO.AddComponent<Text>();
            t.text = "MAESTRÍA";
            t.font = UIFontHelper.GetCozyFont();
            t.fontSize = 15;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = ExteriorUITheme.Ink;
            UIFontHelper.ApplyCozyStyle(t, 15, ExteriorUITheme.Ink, true);

            RectTransform trt = textGO.GetComponent<RectTransform>();
            trt.sizeDelta = rt.sizeDelta;
        }

        public void OnStorageButtonClicked()
        {
            BuildManager manager = BuildManager.Instance
                ?? Object.FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            BuildUI buildUI = BuildUI.Instance;
            if (buildUI == null && buildPanel != null) buildUI = buildPanel.GetComponent<BuildUI>();
            if (manager != null)
            {
                if (!manager.isBuildMode) manager.SetBuildMode(true);
            }
            if (buildPanel != null) buildPanel.SetActive(true);
            buildUI?.OpenStorageTab();
        }

        private void CreateFallbackStorageButton()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) return;

            GameObject btnGO = new GameObject("Btn_AlmacenHUD");
            btnGO.transform.SetParent(canvas.transform, false);

            RectTransform rt = btnGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.sizeDelta = new Vector2(100f, 48f);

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
            UIFontHelper.ApplyCozyStyle(t, 14, ExteriorUITheme.Ink, true);
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;

            storageButton.onClick.AddListener(OnStorageButtonClicked);
            UIFontHelper.SetupButton(storageButton, 1.05f, 0.95f);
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
            BuildManager manager = BuildManager.Instance
                ?? Object.FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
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
    }
}
