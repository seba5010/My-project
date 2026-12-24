using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de la interfaz del tutorial interactivo de Villa del Chef.
    /// Diseñado con estética de novela visual / RPG cozy: marco de madera tallada de 9 slices,
    /// pergamino interior, retrato del Chef Mentor, indicador de paso y flecha direccional en el mundo.
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        public static TutorialUI Instance { get; private set; }

        /// <summary>True si el cartel del tutorial está visible en pantalla.</summary>
        public static bool IsPanelShowing
        {
            get
            {
                var ui = Instance;
                if (ui == null || !ui.isActiveAndEnabled || ui.panelRoot == null || !ui.panelRoot.activeInHierarchy) return false;
                return ui.canvasGroup == null || ui.canvasGroup.alpha > 0.01f;
            }
        }

        [Header("UI Root & Elements")]
        public GameObject panelRoot;
        public Image panelBackground;
        public Image innerParchment;
        public Image avatarImage;
        public Image avatarFrame;
        public Text speakerNameText;
        public Text stepBadgeText;
        public Text instructionText;
        public Button nextButton;
        public Button skipButton;

        [Header("Capa y Visibilidad")]
        public Canvas tutorialCanvas;
        public CanvasGroup canvasGroup;
        public GraphicRaycaster tutorialRaycaster;
        public Text skipButtonText;

        /// <summary>
        /// Orden de dibujo del tutorial: por encima del HUD (100) y del tablero de
        /// comandas (200), por debajo de los modales deliberados (teléfono 850, pausa 5000).
        /// </summary>
        public const int TutorialSortingOrder = 300;

        /// <summary>Segundos que "Saltar" espera la segunda pulsación de confirmación.</summary>
        public const float SkipConfirmationSeconds = 3f;

        private static string SkipLabel => MobileTouchControlsUI.IsMobilePlatform() ? "Saltar ✕" : "Saltar\nRetroceso / LB";
        private const string SkipConfirmLabel = "¿Seguro? ✕";
        private TutorialManager boundTutorialManager;
        private bool skipConfirmationArmed;
        private float skipConfirmationDeadline;
        private int stepShownFrame = -1;
        private static int submitConsumedFrame = -1;
        private float layoutScale;
        private float layoutWidth;
        private Text nextButtonText;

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

            EnsureVisualHierarchy();
        }

        private void Start()
        {
            EnsureTargetIndicator();
            RefreshTutorialPresentation();
        }

        private void Update()
        {
            // El orden de Start entre HUD, bootstrap y tutorial no está garantizado:
            // si el TutorialManager se crea después, el panel sigue visible y se
            // enlaza en cuanto exista.
            if (boundTutorialManager == null && TutorialManager.Instance != null &&
                panelRoot != null && panelRoot.activeSelf)
            {
                RefreshTutorialPresentation();
            }

            if (skipConfirmationArmed && Time.unscaledTime >= skipConfirmationDeadline)
            {
                ResetSkipConfirmation();
            }

            if (tutorialCanvas != null && (layoutScale != tutorialCanvas.scaleFactor || layoutWidth != PanelWidth()))
                LayoutPanel();
            else if (panelRoot != null && panelRoot.activeInHierarchy)
                RelocateIfOverlappingTarget();

            SyncPhoneRaycastBlock();

            bool next = Input.GetKeyDown(KeyCode.N);
            bool skip = Input.GetKeyDown(KeyCode.Backspace);
            bool submit = Input.GetButtonDown("Submit");
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                next |= pad.buttonWest.wasPressedThisFrame;
                skip |= pad.leftShoulder.wasPressedThisFrame;
                submit |= pad.buttonSouth.wasPressedThisFrame;
            }
#else
            next |= Input.GetKeyDown(KeyCode.JoystickButton2);
            skip |= Input.GetKeyDown(KeyCode.JoystickButton4);
#endif
            if (next || skip || submit) HandleShortcut(next, skip, submit);
        }

        private bool ShortcutsAllowed()
        {
            var kitchen = CookStationUI.Instance;
            return isActiveAndEnabled && panelRoot != null && panelRoot.activeInHierarchy &&
                !UIInputFocusGuard.KitchenBlocksInput && !(kitchen != null && kitchen.panelRoot != null && kitchen.panelRoot.activeInHierarchy) &&
                canvasGroup != null && canvasGroup.interactable && canvasGroup.alpha > 0f &&
                boundTutorialManager != null && boundTutorialManager.isTutorialActive &&
                Time.timeScale > 0f && !UIInputFocusGuard.IsTextInputFocused &&
                !(PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput) &&
                !(HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance.IsModalVisible);
        }

        private bool CanUseSubmit()
        {
            // En los pasos jugables Enter/A sigue interactuando con el mundo.
            return boundTutorialManager.currentStep >= TutorialStep.ExplainMarketAndFarming &&
                boundTutorialManager.currentStep < TutorialStep.Completed &&
                !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) &&
                (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null);
        }

        // PlayerController.Update puede correr antes o después del cierre del último paso.
        public static bool ConsumesWorldSubmit => submitConsumedFrame == Time.frameCount ||
            (Instance != null && Instance.ShortcutsAllowed() && Instance.CanUseSubmit());

        private void HandleShortcut(bool next, bool skip, bool submit)
        {
            if (stepShownFrame == Time.frameCount || !ShortcutsAllowed()) return;
            if (submit && CanUseSubmit())
            {
                submitConsumedFrame = Time.frameCount;
                next = true;
            }
            Button target = skip ? skipButton : next ? nextButton : null;
            if (target != null && target.isActiveAndEnabled && target.IsInteractable())
                target.onClick.Invoke();
        }

        /// <summary>
        /// Sincroniza el panel con el estado real del TutorialManager. Es idempotente:
        /// se invoca al inicio, al enlazar tarde el manager y desde pruebas EditMode.
        /// </summary>
        public void RefreshTutorialPresentation()
        {
            var save = (VillaDelChef.Save.SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            bool completedBySave = save != null
                ? save.tutorialCompleted
                : PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1;
            if (completedBySave)
            {
                HideTutorialPanel();
                return;
            }

            TutorialManager manager = TutorialManager.Instance;
            if (manager == null)
            {
                // Aún no existe: mantener el panel visible con su texto por defecto
                // en lugar de ocultarlo; Update reintenta el enlace.
                ShowTutorialPanel();
                return;
            }

            BindTutorialManager(manager);

            if (!manager.isTutorialActive || manager.currentStep >= TutorialStep.Completed)
            {
                HideTutorialPanel();
                return;
            }

            ShowTutorialPanel();
            manager.TriggerCurrentStepMessage();

            // Si el evento se emitió antes de que existiera este panel, completar el
            // contenido del paso actual de forma determinista.
            if (instructionText == null || string.IsNullOrWhiteSpace(instructionText.text))
            {
                HandleStepChanged(manager.currentStep, manager.GetMessageForStep(manager.currentStep));
            }
        }

        private void BindTutorialManager(TutorialManager manager)
        {
            if (manager == null || boundTutorialManager == manager) return;
            if (boundTutorialManager != null)
            {
                boundTutorialManager.OnTutorialStepChanged -= HandleStepChanged;
                boundTutorialManager.OnTutorialFinished -= HandleTutorialFinished;
            }
            boundTutorialManager = manager;
            manager.OnTutorialStepChanged += HandleStepChanged;
            manager.OnTutorialFinished += HandleTutorialFinished;
        }

        private static bool IsPhoneBlockingBanner =>
            PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput;

        /// <summary>
        /// Desactiva raycasts e interactividad del banner del tutorial mientras el teléfono está abierto,
        /// restaurándolos al cerrarse si el panel sigue visible.
        /// </summary>
        public void SyncPhoneRaycastBlock()
        {
            if (panelRoot == null || !panelRoot.activeSelf) return;
            bool allowTouches = !IsPhoneBlockingBanner;
            if (tutorialRaycaster != null && tutorialRaycaster.enabled != allowTouches)
            {
                tutorialRaycaster.enabled = allowTouches;
            }
            if (canvasGroup != null)
            {
                if (canvasGroup.interactable != allowTouches) canvasGroup.interactable = allowTouches;
                if (canvasGroup.blocksRaycasts != allowTouches) canvasGroup.blocksRaycasts = allowTouches;
            }
        }

        /// <summary>Muestra el panel y garantiza que no quede transparente ni bloqueado.</summary>
        public void ShowTutorialPanel()
        {
            if (panelRoot != null && !panelRoot.activeSelf) panelRoot.SetActive(true);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            bool allowTouches = !IsPhoneBlockingBanner;
            if (tutorialRaycaster != null) tutorialRaycaster.enabled = allowTouches;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 1f;
                canvasGroup.interactable = allowTouches;
                canvasGroup.blocksRaycasts = allowTouches;
            }
        }

        /// <summary>Oculta el panel del tutorial y su flecha guía.</summary>
        public void HideTutorialPanel()
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (tutorialRaycaster != null) tutorialRaycaster.enabled = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
        }

        private void OnDestroy()
        {
            if (boundTutorialManager != null)
            {
                boundTutorialManager.OnTutorialStepChanged -= HandleStepChanged;
                boundTutorialManager.OnTutorialFinished -= HandleTutorialFinished;
                boundTutorialManager = null;
            }
        }

        private void OnDisable()
        {
            if (TutorialManager.Instance != null && !TutorialManager.Instance.isTutorialActive)
            {
                if (TutorialTargetIndicator.Instance != null)
                {
                    TutorialTargetIndicator.Instance.Hide();
                }
            }
        }

        private void EnsureTargetIndicator()
        {
            if (TutorialTargetIndicator.Instance == null)
            {
                GameObject indGO = new GameObject("TutorialTargetIndicator");
                indGO.AddComponent<TutorialTargetIndicator>();
            }
        }

        public void EnsureVisualHierarchy()
        {
            if (panelRoot == null) panelRoot = gameObject;

            EnsureTutorialCanvasAboveHud();

            RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
            if (rootRT != null)
            {
                rootRT.anchorMin = new Vector2(0.5f, 1f);
                rootRT.anchorMax = new Vector2(0.5f, 1f);
                rootRT.pivot = new Vector2(0.5f, 1f);
                rootRT.anchoredPosition = new Vector2(0f, TopClearOffset());
            }

            // 1. Marco exterior de madera 9-slice
            Sprite woodSprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef : Resources.Load<Sprite>("UI/ui_wood_panel_9slice"));
#if UNITY_EDITOR
            if (woodSprite == null) woodSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_wood_panel_9slice.png");
#endif
            panelBackground = panelRoot.GetComponent<Image>();
            if (panelBackground == null) panelBackground = panelRoot.AddComponent<Image>();
            panelBackground.raycastTarget = false;

            if (woodSprite != null)
            {
                panelBackground.sprite = woodSprite;
                panelBackground.type = Image.Type.Sliced;
                panelBackground.color = Color.white;
            }
            else
            {
                panelBackground.color = new Color(0.18f, 0.12f, 0.08f, 0.95f);
            }

            // 2. Pergamino interior 9-slice
            Transform parchTr = panelRoot.transform.Find("InnerParchment");
            if (parchTr == null)
            {
                GameObject parchGO = new GameObject("InnerParchment", typeof(RectTransform), typeof(Image));
                parchGO.transform.SetParent(panelRoot.transform, false);
                parchTr = parchGO.transform;
            }
            RectTransform parchRT = parchTr.GetComponent<RectTransform>();
            parchRT.anchorMin = Vector2.zero;
            parchRT.anchorMax = Vector2.one;
            parchRT.offsetMin = new Vector2(10f, 10f);
            parchRT.offsetMax = new Vector2(-10f, -10f);

            innerParchment = parchTr.GetComponent<Image>();
            innerParchment.raycastTarget = false;
            Sprite parchSprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2 : Resources.Load<Sprite>("UI/ui_parchment_9slice"));
#if UNITY_EDITOR
            if (parchSprite == null) parchSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_parchment_9slice.png");
#endif
            if (parchSprite != null)
            {
                innerParchment.sprite = parchSprite;
                innerParchment.type = Image.Type.Sliced;
                innerParchment.color = new Color(1f, 0.98f, 0.93f, 1f);
            }
            else
            {
                innerParchment.color = new Color(0.96f, 0.92f, 0.84f, 0.95f);
            }
            // El pergamino es el fondo
            parchTr.SetAsFirstSibling();

            // 3. Avatar del Chef Mentor con marco
            Transform avTr = panelRoot.transform.Find("Avatar");
            if (avTr == null)
            {
                GameObject avGO = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
                avGO.transform.SetParent(panelRoot.transform, false);
                avTr = avGO.transform;
            }
            RectTransform avRT = avTr.GetComponent<RectTransform>();
            avRT.anchorMin = new Vector2(0f, 0.5f);
            avRT.anchorMax = new Vector2(0f, 0.5f);
            avRT.pivot = new Vector2(0.5f, 0.5f);
            avRT.sizeDelta = new Vector2(88f, 88f);
            avatarImage = avTr.GetComponent<Image>();
            avatarImage.raycastTarget = false;
            avatarImage.preserveAspect = true;
            if (avatarFrame != null) avatarFrame.raycastTarget = false;
            Sprite chefSprite = (Resources.Load<Sprite>("UI/chef_mentor_portrait") is var spriteRef3 && spriteRef3 != null ? spriteRef3 : Resources.Load<Sprite>("Characters/Player/chef_mentor_portrait"));
#if UNITY_EDITOR
            if (chefSprite == null) chefSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_mentor_portrait.png");
            if (chefSprite == null) chefSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_player.png");
#endif
            if (chefSprite != null) avatarImage.sprite = chefSprite;

            // 4. Etiqueta de Nombre del Orador (Speaker Name)
            Transform spkTr = panelRoot.transform.Find("SpeakerName");
            if (spkTr == null)
            {
                GameObject spkGO = new GameObject("SpeakerName", typeof(RectTransform), typeof(Text));
                spkGO.transform.SetParent(panelRoot.transform, false);
                spkTr = spkGO.transform;
            }
            speakerNameText = spkTr.GetComponent<Text>();
            speakerNameText.raycastTarget = false;
            RectTransform spkRT = spkTr.GetComponent<RectTransform>();
            spkRT.anchorMin = new Vector2(0f, 1f);
            spkRT.anchorMax = new Vector2(0f, 1f);
            spkRT.pivot = new Vector2(0f, 1f);
            speakerNameText.text = $"{TutorialManager.MentorName} (Mentor)";
            UIFontHelper.ApplyCozyStyle(speakerNameText, 20, new Color(0.24f, 0.10f, 0.04f), true); speakerNameText.fontStyle = FontStyle.Bold;
            spkTr.SetAsLastSibling();

            // 5. Etiqueta del Paso Actual (Step Badge)
            Transform stepTr = panelRoot.transform.Find("StepBadge");
            if (stepTr == null)
            {
                GameObject stepGO = new GameObject("StepBadge", typeof(RectTransform), typeof(Text));
                stepGO.transform.SetParent(panelRoot.transform, false);
                stepTr = stepGO.transform;
            }
            stepBadgeText = stepTr.GetComponent<Text>();
            stepBadgeText.raycastTarget = false;
            RectTransform stepRT = stepTr.GetComponent<RectTransform>();
            stepRT.anchorMin = new Vector2(0f, 1f);
            stepRT.anchorMax = new Vector2(0f, 1f);
            stepRT.pivot = new Vector2(0f, 1f);
            UIFontHelper.ApplyCozyStyle(stepBadgeText, 15, new Color(0.55f, 0.20f, 0.05f), true); stepBadgeText.fontStyle = FontStyle.Bold;
            stepTr.SetAsLastSibling();

            // 6. Texto de Instrucción / Diálogo Principal
            Transform insTr = panelRoot.transform.Find("Instruction");
            if (insTr == null)
            {
                GameObject insGO = new GameObject("Instruction", typeof(RectTransform), typeof(Text));
                insGO.transform.SetParent(panelRoot.transform, false);
                insTr = insGO.transform;
            }
            instructionText = insTr.GetComponent<Text>();
            instructionText.raycastTarget = false;
            RectTransform insRT = insTr.GetComponent<RectTransform>();
            insRT.anchorMin = new Vector2(0f, 0f);
            insRT.anchorMax = new Vector2(1f, 1f);
            insRT.pivot = new Vector2(0f, 0.5f);
            instructionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            instructionText.lineSpacing = 1.15f;
            UIFontHelper.ApplyCozyStyle(instructionText, 18, new Color(0.12f, 0.07f, 0.03f), false); instructionText.fontStyle = FontStyle.Bold;
            insTr.SetAsLastSibling();

            // 7. Botón Siguiente (Next Button)
            Sprite btnPrimarySprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4 : Resources.Load<Sprite>("UI/ui_button_primary_9slice"));
#if UNITY_EDITOR
            if (btnPrimarySprite == null) btnPrimarySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_primary_9slice.png");
#endif
            Transform nextTr = panelRoot.transform.Find("NextBtn");
            if (nextTr == null)
            {
                GameObject btnGO = new GameObject("NextBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGO.transform.SetParent(panelRoot.transform, false);
                nextTr = btnGO.transform;
            }
            nextButton = nextTr.GetComponent<Button>();
            Image btnImg = nextTr.GetComponent<Image>();
            btnImg.raycastTarget = true;
            if (btnPrimarySprite != null)
            {
                btnImg.sprite = btnPrimarySprite;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
            }
            else
            {
                btnImg.color = new Color(0.2f, 0.65f, 0.35f, 1f);
            }

            RectTransform nextRT = nextTr.GetComponent<RectTransform>();
            nextRT.pivot = new Vector2(1f, 1f);

            Transform nextTxtTr = nextTr.Find("Text");
            if (nextTxtTr == null)
            {
                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(nextTr, false);
                nextTxtTr = txtGO.transform;
                RectTransform tRT = txtGO.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
            }
            nextButtonText = nextTxtTr.GetComponent<Text>();
            nextButtonText.raycastTarget = false;
            nextButtonText.alignment = TextAnchor.MiddleCenter;
            nextButtonText.text = "Siguiente ➜";
            UIFontHelper.ApplyCozyStyle(nextButtonText, 15, Color.white, true);

            UIFontHelper.SetupButton(nextButton);
            // Evita que un clic deje el botón seleccionado y uGUI duplique Submit.
            nextButton.navigation = new Navigation { mode = Navigation.Mode.None };
            nextTr.SetAsLastSibling();
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(() =>
            {
                Debug.Log("[TutorialUI] Botón Siguiente presionado.");
                var tm = (TutorialManager.Instance is var tutorialManagerRef && tutorialManagerRef != null ? tutorialManagerRef : FindAnyObjectByType<TutorialManager>());
                if (tm != null)
                {
                    tm.NextStepFromButton();
                    if (tm.currentStep >= TutorialStep.Completed || !tm.isTutorialActive)
                    {
                        HideTutorialPanel();
                        gameObject.SetActive(false);
                    }
                }
                else
                {
                    HideTutorialPanel();
                    gameObject.SetActive(false);
                }
            });

            // 8. Botón Saltar (Skip Button)
            Transform skipTr = panelRoot.transform.Find("SkipBtn");
            if (skipTr == null)
            {
                GameObject skipGO = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                skipGO.transform.SetParent(panelRoot.transform, false);
                skipTr = skipGO.transform;
            }
            skipButton = skipTr.GetComponent<Button>();
            Image skipImg = skipTr.GetComponent<Image>();
            skipImg.raycastTarget = true;
            Sprite btnSecSprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice") is var spriteRef5 && spriteRef5 != null ? spriteRef5 : Resources.Load<Sprite>("UI/ui_button_secondary_9slice"));
#if UNITY_EDITOR
            if (btnSecSprite == null) btnSecSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_secondary_9slice.png");
#endif
            if (btnSecSprite != null)
            {
                skipImg.sprite = btnSecSprite;
                skipImg.type = Image.Type.Sliced;
                skipImg.color = Color.white;
            }
            else
            {
                skipImg.color = new Color(0.4f, 0.35f, 0.3f, 0.8f);
            }

            RectTransform skipRT = skipTr.GetComponent<RectTransform>();
            skipRT.pivot = new Vector2(1f, 1f);

            Transform skipTxtTr = skipTr.Find("Text");
            if (skipTxtTr == null)
            {
                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(skipTr, false);
                skipTxtTr = txtGO.transform;
                RectTransform tRT = txtGO.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
            }
            Text skipBtnTxt = skipTxtTr.GetComponent<Text>();
            skipButtonText = skipBtnTxt;
            skipBtnTxt.raycastTarget = false;
            skipBtnTxt.alignment = TextAnchor.MiddleCenter;
            skipBtnTxt.text = SkipLabel;
            UIFontHelper.ApplyCozyStyle(skipBtnTxt, 15, new Color(0.92f, 0.9f, 0.85f), true);

            UIFontHelper.SetupButton(skipButton);
            skipButton.navigation = new Navigation { mode = Navigation.Mode.None };
            skipTr.SetAsLastSibling();
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(() =>
            {
                if (!skipConfirmationArmed)
                {
                    ArmSkipConfirmation();
                    return;
                }

                if (Time.unscaledTime > skipConfirmationDeadline)
                {
                    ArmSkipConfirmation();
                    return;
                }

                Debug.Log("[TutorialUI] Botón Saltar confirmado.");
                var tm = (TutorialManager.Instance is var tutorialManagerRef2 && tutorialManagerRef2 != null ? tutorialManagerRef2 : FindAnyObjectByType<TutorialManager>());
                if (tm != null)
                {
                    tm.SkipTutorial();
                }
                else
                {
                    PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
                    PlayerPrefs.Save();
                }
                ResetSkipConfirmation();
                HideTutorialPanel();
            });
            LayoutPanel();
        }

        private float PanelWidth()
        {
            var parent = panelRoot.transform.parent as RectTransform;
            return parent != null && parent.rect.width > 0f
                ? Mathf.Clamp(parent.rect.width - 32f, 320f, 880f) : 880f;
        }

        private void LayoutPanel()
        {
            var root = panelRoot != null ? panelRoot.transform as RectTransform : null;
            if (root == null || instructionText == null || tutorialCanvas == null) return;
            layoutWidth = PanelWidth();
            layoutScale = tutorialCanvas.scaleFactor;
            bool compact = layoutWidth < 800f;
            // El CanvasScaler puede reducir las unidades de referencia en pantallas pequeñas.
            float buttonHeight = Mathf.Max(52f, Mathf.Ceil(44f / (layoutScale > 0f ? layoutScale : 1f)));
            float buttonWidth = compact ? Mathf.Min(148f, (layoutWidth - 48f) / 2f) : 148f;
            var next = (RectTransform)nextButton.transform;
            var skip = (RectTransform)skipButton.transform;
            next.anchorMin = next.anchorMax = skip.anchorMin = skip.anchorMax = Vector2.one;
            next.sizeDelta = skip.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            float labelHeight = Mathf.Max(nextButtonText.preferredHeight, skipButtonText.preferredHeight);
            buttonHeight = Mathf.Max(buttonHeight, Mathf.Ceil(labelHeight) + 12f);
            next.sizeDelta = skip.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, layoutWidth);

            float speakerHeight = Mathf.Max(34f, Mathf.Ceil(speakerNameText.preferredHeight) + 4f);
            float badgeHeight = Mathf.Max(compact ? 50f : 34f, Mathf.Ceil(stepBadgeText.preferredHeight) + 4f);
            speakerNameText.rectTransform.anchoredPosition = new Vector2(116f, compact ? -24f : -12f);
            speakerNameText.rectTransform.sizeDelta = new Vector2(compact ? layoutWidth - 132f : 256f, speakerHeight);
            float badgeY = compact ? -(24f + speakerHeight) : -12f;
            stepBadgeText.rectTransform.anchoredPosition = compact ? new Vector2(116f, badgeY) : new Vector2(372f, -12f);
            stepBadgeText.rectTransform.sizeDelta = new Vector2(compact ? layoutWidth - 132f : layoutWidth - 548f, badgeHeight);
            stepBadgeText.alignment = compact ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;

            float top = compact
                ? Mathf.Max(110f, 24f + speakerHeight + badgeHeight + 6f)
                : Mathf.Max(48f, 12f + Mathf.Max(speakerHeight, badgeHeight) + 6f);
            float bottom = compact ? buttonHeight + 24f : 16f;
            var body = instructionText.rectTransform;
            body.offsetMin = new Vector2(compact ? 20f : 116f, bottom);
            body.offsetMax = new Vector2(compact ? -20f : -176f, -top);
            float height = Mathf.Max(2f * buttonHeight + 36f, top + Mathf.Ceil(instructionText.preferredHeight) + bottom + 2f);
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            avatarImage.rectTransform.anchoredPosition = new Vector2(64f, compact ? height / 2f - 60f : 0f);
            next.anchoredPosition = new Vector2(-20f, -(height - buttonHeight - 14f));
            skip.anchoredPosition = compact
                ? new Vector2(-layoutWidth + 20f + buttonWidth, next.anchoredPosition.y)
                : new Vector2(-20f, -14f);

            RelocateIfOverlappingTarget();
        }

        // Estático: RelocateIfOverlappingTarget corre cada frame con el panel visible
        private float TopClearOffset()
        {
            float scale = tutorialCanvas != null ? tutorialCanvas.scaleFactor : 0f;
            return scale > 0f && scale < 1f ? -Mathf.Ceil(145f / scale) : -145f;
        }

        private float BottomClearOffset()
        {
            float scale = tutorialCanvas != null ? tutorialCanvas.scaleFactor : 0f;
            return scale > 0f && scale < 1f ? Mathf.Ceil(96f / scale) : 96f;
        }

        private void RelocateIfOverlappingTarget()
        {
            if (panelRoot == null) return;
            RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
            if (rootRT == null) return;
            float topOffset = TopClearOffset();
            RectTransform parentRT = rootRT.parent as RectTransform;
            if (parentRT == null)
            {
                SetPanelAnchor(rootRT, 1f, topOffset);
                return;
            }

            Rect parentRect = parentRT.rect;
            Vector2 size = rootRT.rect.size;
            // Si falta altura, mantener el panel dentro de su padre siempre que quepa.
            float travel = Mathf.Max(0f, parentRect.height - size.y);
            topOffset = Mathf.Max(topOffset, -travel);
            float bottomOffset = BottomClearOffset();

            // Solo cambiar de borde si se respetan ambas reservas del HUD.
            if (size.x > 0f && size.y > 0f && travel >= bottomOffset - topOffset &&
                TryGetTargetLocalRect(parentRT, out Rect targetRect) &&
                ComputeCandidateLocalRect(parentRect, size, 1f, topOffset).Overlaps(targetRect) &&
                !ComputeCandidateLocalRect(parentRect, size, 0f, bottomOffset).Overlaps(targetRect))
            {
                SetPanelAnchor(rootRT, 0f, bottomOffset);
                return;
            }

            SetPanelAnchor(rootRT, 1f, topOffset);
        }

        private static void SetPanelAnchor(RectTransform rootRT, float anchorY, float posY)
        {
            Vector2 anchor = new Vector2(0.5f, anchorY);
            if (rootRT.anchorMin != anchor) rootRT.anchorMin = anchor;
            if (rootRT.anchorMax != anchor) rootRT.anchorMax = anchor;
            if (rootRT.pivot != anchor) rootRT.pivot = anchor;
            Vector2 pos = new Vector2(0f, posY);
            if (rootRT.anchoredPosition != pos) rootRT.anchoredPosition = pos;
        }

        private static Rect ComputeCandidateLocalRect(Rect parentRect, Vector2 panelSize, float anchorY, float posY)
        {
            float xMin = parentRect.center.x - panelSize.x * 0.5f;
            float yAnchor = Mathf.Lerp(parentRect.yMin, parentRect.yMax, anchorY);
            float yMin = yAnchor + posY - panelSize.y * anchorY;
            return new Rect(xMin, yMin, panelSize.x, panelSize.y);
        }

        private bool TryGetTargetLocalRect(RectTransform parentRT, out Rect localRect)
        {
            var indicator = TutorialTargetIndicator.Instance;
            if (indicator == null || !indicator.HasActiveTarget)
            {
                localRect = default;
                return false;
            }

            if (indicator.TryGetActiveUITarget(out RectTransform uiTarget))
            {
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRT, uiTarget);
                localRect = new Rect(b.min.x - 12f, b.min.y - 12f, b.size.x + 24f, b.size.y + 24f);
                return true;
            }

            if (indicator.TryGetActiveWorldTargetPosition(out Vector3 worldPos))
            {
                Camera cam = VillaDelChef.Core.MainCameraCache.Get();
                if (cam != null)
                {
                    Vector3 screenPos = cam.WorldToScreenPoint(worldPos);
                    if (screenPos.z >= 0f)
                    {
                        Camera uiCam = tutorialCanvas != null && tutorialCanvas.renderMode != RenderMode.ScreenSpaceOverlay
                            ? tutorialCanvas.worldCamera : null;
                        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parentRT, screenPos, uiCam, out Vector2 localPt))
                        {
                            localRect = new Rect(localPt.x - 48f, localPt.y - 48f, 96f, 96f);
                            return true;
                        }
                    }
                }
            }

            localRect = default;
            return false;
        }

        /// <summary>
        /// Asegura que el banner tenga Canvas propio con orden por encima del HUD,
        /// GraphicRaycaster para sus botones y CanvasGroup de visibilidad.
        /// </summary>
        private void EnsureTutorialCanvasAboveHud()
        {
            if (panelRoot == null) return;

            tutorialCanvas = panelRoot.GetComponent<Canvas>();
            if (tutorialCanvas == null)
            {
                tutorialCanvas = panelRoot.AddComponent<Canvas>();
            }
            // Canvas anidado con orden propio: se dibuja por encima del HUD (100) y del
            // tablero de comandas (200), sin importar el orden de los hermanos.
            tutorialCanvas.overrideSorting = true;
            tutorialCanvas.sortingOrder = TutorialSortingOrder;

            tutorialRaycaster = panelRoot.GetComponent<GraphicRaycaster>();
            if (tutorialRaycaster == null)
            {
                tutorialRaycaster = panelRoot.AddComponent<GraphicRaycaster>();
            }

            canvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = panelRoot.AddComponent<CanvasGroup>();
            }
            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        private void ArmSkipConfirmation()
        {
            skipConfirmationArmed = true;
            skipConfirmationDeadline = Time.unscaledTime + SkipConfirmationSeconds;
            if (skipButtonText != null)
            {
                skipButtonText.text = SkipConfirmLabel;
                skipButtonText.color = new Color(1f, 0.86f, 0.6f);
            }
        }

        private void ResetSkipConfirmation()
        {
            skipConfirmationArmed = false;
            if (skipButtonText != null)
            {
                skipButtonText.text = SkipLabel;
                skipButtonText.color = new Color(0.92f, 0.9f, 0.85f);
            }
        }

        private void HandleStepChanged(TutorialStep step, string message)
        {
            ShowStep(step, message);
        }

        /// <summary>
        /// Presenta un paso del tutorial: texto, insignia, botones y flecha guía.
        /// Público para verificarlo en pruebas EditMode sin depender de Start.
        /// </summary>
        public void ShowStep(TutorialStep step, string message)
        {
            ShowTutorialPanel();
            stepShownFrame = Time.frameCount;
            ResetSkipConfirmation();

            if (stepBadgeText != null)
            {
                int stepNum = ((int)step) + 1;
                string stepTitle = GetStepTitle(step);
                stepBadgeText.text = $"Paso {stepNum} de 5: {stepTitle}";
            }

            if (instructionText != null)
            {
                string resolved = message;
                if (string.IsNullOrWhiteSpace(resolved) && TutorialManager.Instance != null)
                {
                    resolved = TutorialManager.Instance.GetMessageForStep(step);
                }
                instructionText.text = string.IsNullOrWhiteSpace(resolved)
                    ? $"¡Bienvenido a Villa del Chef! Soy {TutorialManager.MentorName}, tu mentor."
                    : resolved;
            }

            if (nextButton != null)
            {
                // Todos los pasos activos ofrecen "Siguiente": el jugador nunca debe
                // quedar con "Saltar" como único botón disponible.
                nextButton.gameObject.SetActive(step != TutorialStep.Completed);
                if (nextButtonText != null)
                {
                    string action = step == TutorialStep.ExplainQuestsAndFinish ? "Finalizar" : "Siguiente";
                    nextButtonText.text = MobileTouchControlsUI.IsMobilePlatform() ? action : action +
                        (step >= TutorialStep.ExplainMarketAndFarming ? "\nEnter / A" : "\nN / X");
                }
            }

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(step != TutorialStep.Completed);
            }

            LayoutPanel();

            // Actualizar flecha guía en el mundo
            if (TutorialTargetIndicator.Instance != null)
            {
                TutorialTargetIndicator.Instance.UpdateTargetForStep(step);
            }
            RelocateIfOverlappingTarget();
        }

        private string GetStepTitle(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.HarvestFirstCrop: return VillaDelChef.Managers.QuestManager.IsCropsExpansionUnlocked() ? "Cosecha Fresca" : "Tienda del teléfono";
                case TutorialStep.CookFirstDish: return "Cocina el Plato";
                case TutorialStep.ServeCustomer: return "Servicio al Comensal";
                case TutorialStep.ExplainMarketAndFarming: return "Ingredientes";
                case TutorialStep.ExplainQuestsAndFinish: return "Misiones";
                default: return "";
            }
        }

        private void HandleTutorialFinished()
        {
            ResetSkipConfirmation();
            HideTutorialPanel();
        }
    }
}
