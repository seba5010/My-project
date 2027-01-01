using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de la interfaz del tutorial interactivo de Villa del Chef.
    /// Cartel superior estilo pergamino con Don Mateo, 9 puntos de avance,
    /// botón de acción en bienvenida/cierre y botón "¿DÓNDE?" en pasos activos.
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        public static TutorialUI Instance { get; private set; }

        public const int ProgressDotCount = 9;
        public const float CelebrationDurationSeconds = 0.7f;

        /// <summary>True si el cartel del tutorial está visible en pantalla.</summary>
        public static bool IsPanelShowing
        {
            get
            {
                if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
                    return false;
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
        public Button whereButton;
        public Button skipButton;
        public Button helpButton;

        [Header("Capa y Visibilidad")]
        public Canvas tutorialCanvas;
        public CanvasGroup canvasGroup;
        public GraphicRaycaster tutorialRaycaster;
        public Text skipButtonText;

        public const int TutorialSortingOrder = 300;
        public const float SkipConfirmationSeconds = 3f;

        private const string SkipConfirmLabel = "¿Seguro? ✕";
        private static readonly Color ParchmentNormalColor = new Color(1f, 0.98f, 0.93f, 1f);
        private static readonly Color ParchmentGoldGlowColor = new Color(1f, 0.93f, 0.66f, 1f);
        private static readonly Color DotDoneColor = new Color(0.92f, 0.68f, 0.14f, 1f);
        private static readonly Color DotActiveColor = new Color(1f, 0.84f, 0.24f, 1f);
        private static readonly Color DotPendingColor = new Color(0.68f, 0.60f, 0.50f, 0.50f);

        private TutorialManager boundTutorialManager;
        private bool skipConfirmationArmed;
        private float skipConfirmationDeadline;
        private int stepShownFrame = -1;
        private static int submitConsumedFrame = -1;
        private float layoutScale;
        private float layoutWidth;
        private Text nextButtonText;
        private Text whereButtonText;
        private Text helpButtonText;

        private RectTransform dotsContainer;
        private readonly Image[] dotImages = new Image[ProgressDotCount];
        private readonly Text[] dotChecks = new Text[ProgressDotCount];
        private int currentActiveDotIndex = -1;

        private float avatarBounceRemaining;
        private bool celebrating;
        private float celebrationEndTime;
        private bool hasPendingStepAfterCelebration;
        private TutorialStep pendingStep;
        private string pendingMessage;
        private float fadeInProgress = 1f;
        private float autoClosePhoneAt = -1f;
        private bool autoClosePhonePending;
        private TutorialStep currentDisplayedStep = TutorialStep.Bienvenida;
        private TutorialStep stickyBottomStep = TutorialStep.Completed;
        private float comprarIngredientesEnteredAt = -1f;
        private bool comprarIngredientesPhoneOpened;
        private static Sprite roundDotSprite;

        private static Sprite GetRoundDotSprite()
        {
            if (roundDotSprite != null) return roundDotSprite;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            float center = (size - 1) * 0.5f;
            float radius = size * 0.45f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.75f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            roundDotSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            roundDotSprite.hideFlags = HideFlags.DontSave;
            return roundDotSprite;
        }

        private static string SkipLabel(TutorialStep step, float buttonWidth = 156f, float buttonHeight = 44f)
        {
            if (step == TutorialStep.Bienvenida) return "Ya sé jugar";
            if (EntradaActual.EsPantalla || MobileTouchControlsUI.IsMobilePlatform()) return "Saltar";
            // Solo mostrar la tecla si cabe cómodo sin tocar los bordes.
            if (EntradaActual.Tipo == TipoEntrada.Mando)
                return buttonWidth >= 140f && buttonHeight >= 42f ? "Saltar (LB)" : "Saltar";
            return buttonWidth >= 130f && buttonHeight >= 44f ? "Saltar\n<size=11>(Retroceso)</size>" : "Saltar";
        }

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
            if (boundTutorialManager == null && TutorialManager.Instance != null &&
                panelRoot != null && panelRoot.activeSelf)
            {
                RefreshTutorialPresentation();
            }

            if (skipConfirmationArmed && Time.unscaledTime >= skipConfirmationDeadline)
            {
                ResetSkipConfirmation();
            }

            if (autoClosePhonePending && Time.unscaledTime >= autoClosePhoneAt)
            {
                autoClosePhonePending = false;
                autoClosePhoneAt = -1f;
                if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
                {
                    PhoneUIController.Instance.ForceClosePhone();
                }
            }

            UpdateVisualAnimations();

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

        private void UpdateVisualAnimations()
        {
            // Rebote suave de Don Mateo al hablar
            if (avatarImage != null)
            {
                if (avatarBounceRemaining > 0f)
                {
                    avatarBounceRemaining = Mathf.Max(0f, avatarBounceRemaining - Time.unscaledDeltaTime);
                    float p = 1f - (avatarBounceRemaining / 0.35f);
                    float s = 1f + Mathf.Sin(p * Mathf.PI) * 0.14f;
                    avatarImage.rectTransform.localScale = new Vector3(s, s, 1f);
                }
                else if (avatarImage.rectTransform.localScale != Vector3.one)
                {
                    avatarImage.rectTransform.localScale = Vector3.one;
                }
            }

            // Latido del punto de avance actual
            for (int i = 0; i < ProgressDotCount; i++)
            {
                if (dotImages[i] == null) continue;
                if (i == currentActiveDotIndex)
                {
                    float pulse = 1.05f + Mathf.Sin(Time.unscaledTime * 6f) * 0.16f;
                    dotImages[i].rectTransform.localScale = new Vector3(pulse, pulse, 1f);
                }
                else if (dotImages[i].rectTransform.localScale != Vector3.one)
                {
                    dotImages[i].rectTransform.localScale = Vector3.one;
                }
            }

            // Celebración de 0,7 s "¡Bien hecho!" y entrada suave al siguiente paso
            if (celebrating)
            {
                if (Time.unscaledTime >= celebrationEndTime)
                {
                    celebrating = false;
                    if (innerParchment != null) innerParchment.color = ParchmentNormalColor;
                    fadeInProgress = 0.6f;
                    if (hasPendingStepAfterCelebration)
                    {
                        hasPendingStepAfterCelebration = false;
                        ApplyStepImmediate(pendingStep, pendingMessage);
                    }
                }
            }
            else if (fadeInProgress < 1f && canvasGroup != null)
            {
                fadeInProgress = Mathf.Min(1f, fadeInProgress + Time.unscaledDeltaTime * 2.5f);
                canvasGroup.alpha = fadeInProgress;
            }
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
            // Enter y A solo confirman Bienvenida o el paso final; en pasos de acción pertenecen al mundo.
            if (boundTutorialManager == null) return false;
            TutorialStep step = boundTutorialManager.currentStep;
            return (step == TutorialStep.Bienvenida || step == TutorialStep.ExplainQuestsAndFinish) &&
                !Input.GetKey(KeyCode.LeftAlt) && !Input.GetKey(KeyCode.RightAlt) &&
                (EventSystem.current == null || EventSystem.current.currentSelectedGameObject == null);
        }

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

            Button target = null;
            if (skip)
            {
                target = skipButton;
            }
            else if (next)
            {
                if (nextButton != null && nextButton.isActiveAndEnabled) target = nextButton;
                else if (whereButton != null && whereButton.isActiveAndEnabled) target = whereButton;
            }

            if (target != null && target.isActiveAndEnabled && target.IsInteractable())
                target.onClick.Invoke();
        }

        public void RefreshTutorialPresentation()
        {
            if (VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                HideTutorialPanel();
                return;
            }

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
                boundTutorialManager.OnStepCelebrated -= HandleStepCelebrated;
                boundTutorialManager.OnTutorialFinished -= HandleTutorialFinished;
                boundTutorialManager.OnTutorialHintChanged -= HandleHintChanged;
            }
            boundTutorialManager = manager;
            manager.OnTutorialStepChanged += HandleStepChanged;
            manager.OnStepCelebrated += HandleStepCelebrated;
            manager.OnTutorialFinished += HandleTutorialFinished;
            manager.OnTutorialHintChanged += HandleHintChanged;
        }

        private static bool IsPhoneBlockingBanner =>
            PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput;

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
            SyncCompetedHudVisibility(hideForTutorial: true);
        }

        public void HideTutorialPanel()
        {
            celebrating = false;
            hasPendingStepAfterCelebration = false;
            if (innerParchment != null) innerParchment.color = ParchmentNormalColor;
            if (canvasGroup != null)
            {
                canvasGroup.alpha = 0f;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = false;
            }
            if (tutorialRaycaster != null) tutorialRaycaster.enabled = false;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
            SyncCompetedHudVisibility(hideForTutorial: false);
        }

        private static void SyncCompetedHudVisibility(bool hideForTutorial)
        {
            if (QuestHUDTrackerUI.Instance != null)
            {
                if (hideForTutorial)
                {
                    if (QuestHUDTrackerUI.Instance.trackerCanvasGroup != null)
                    {
                        QuestHUDTrackerUI.Instance.trackerCanvasGroup.alpha = 0f;
                        QuestHUDTrackerUI.Instance.trackerCanvasGroup.interactable = false;
                        QuestHUDTrackerUI.Instance.trackerCanvasGroup.blocksRaycasts = false;
                    }
                }
                else
                {
                    QuestHUDTrackerUI.Instance.RefreshDisplay();
                }
            }

            var miracleBtn = FindAnyObjectByType<MiracleHUDButton>(FindObjectsInactive.Include);
            if (miracleBtn != null)
            {
                miracleBtn.RefreshStateFromManager();
            }
        }

        private void OnDestroy()
        {
            if (boundTutorialManager != null)
            {
                boundTutorialManager.OnTutorialStepChanged -= HandleStepChanged;
                boundTutorialManager.OnStepCelebrated -= HandleStepCelebrated;
                boundTutorialManager.OnTutorialFinished -= HandleTutorialFinished;
                boundTutorialManager.OnTutorialHintChanged -= HandleHintChanged;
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
                innerParchment.color = ParchmentNormalColor;
            }
            else
            {
                innerParchment.color = ParchmentNormalColor;
            }
            parchTr.SetAsFirstSibling();

            // 3. Avatar de Don Mateo (96 px de referencia)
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
            avRT.sizeDelta = new Vector2(96f, 96f);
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

            // 4. Nombre del Orador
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
            speakerNameText.text = TutorialManager.MentorName;
            UIFontHelper.ApplyCozyStyle(speakerNameText, 20, new Color(0.24f, 0.10f, 0.04f), true);
            speakerNameText.fontStyle = FontStyle.Bold;
            spkTr.SetAsLastSibling();

            // 5. Etiqueta de apoyo (oculta por compatibilidad; el progreso usa los 9 puntos)
            Transform stepTr = panelRoot.transform.Find("StepBadge");
            if (stepTr == null)
            {
                GameObject stepGO = new GameObject("StepBadge", typeof(RectTransform), typeof(Text));
                stepGO.transform.SetParent(panelRoot.transform, false);
                stepTr = stepGO.transform;
            }
            stepBadgeText = stepTr.GetComponent<Text>();
            stepBadgeText.raycastTarget = false;
            stepBadgeText.text = string.Empty;
            RectTransform stepRT = stepTr.GetComponent<RectTransform>();
            stepRT.anchorMin = new Vector2(0f, 1f);
            stepRT.anchorMax = new Vector2(0f, 1f);
            stepRT.pivot = new Vector2(0f, 1f);
            UIFontHelper.ApplyCozyStyle(stepBadgeText, 15, new Color(0.55f, 0.20f, 0.05f), true);
            stepBadgeText.gameObject.SetActive(false);

            // 5b. Fila de 9 puntos de avance
            EnsureProgressDots();

            // 6. Instrucción en letra grande (24..28 ref, mínimo 16), alineada a la izquierda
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
            instructionText.alignment = TextAnchor.MiddleLeft;
            instructionText.horizontalOverflow = HorizontalWrapMode.Wrap;
            instructionText.verticalOverflow = VerticalWrapMode.Overflow;
            instructionText.lineSpacing = 1.12f;
            UIFontHelper.ApplyCozyStyle(instructionText, 24, new Color(0.12f, 0.07f, 0.03f), false);
            instructionText.fontStyle = FontStyle.Bold;
            instructionText.resizeTextForBestFit = true;
            instructionText.resizeTextMinSize = 16;
            instructionText.resizeTextMaxSize = Mathf.Max(28, UIFontHelper.ScaleFontSize(24));
            insTr.SetAsLastSibling();

            // 7. Botón Principal (solo Bienvenida y paso final)
            Sprite btnPrimarySprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4 : Resources.Load<Sprite>("UI/ui_button_primary_9slice"));
#if UNITY_EDITOR
            if (btnPrimarySprite == null) btnPrimarySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_primary_9slice.png");
#endif
            nextButton = EnsureActionButton("NextBtn", btnPrimarySprite, new Color(0.2f, 0.65f, 0.35f, 1f), "¡VAMOS!", out nextButtonText);
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(() =>
            {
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

            // 7b. Botón "¿DÓNDE?" (solo pasos de acción 1..8)
            whereButton = EnsureActionButton("WhereBtn", btnPrimarySprite, new Color(0.85f, 0.58f, 0.14f, 1f), "¿DÓNDE?", out whereButtonText);
            whereButton.onClick.RemoveAllListeners();
            whereButton.onClick.AddListener(() =>
            {
                TutorialTargetIndicator.Instance?.PulseAndRefocus();
            });

            // 7c. Botón "Ayúdame" (aparece a los 45 s sin avanzar)
            helpButton = EnsureActionButton("HelpBtn", btnPrimarySprite, new Color(0.30f, 0.55f, 0.85f, 1f), "Ayúdame", out helpButtonText);
            helpButton.onClick.RemoveAllListeners();
            helpButton.onClick.AddListener(() =>
            {
                var tm = TutorialManager.Instance;
                if (tm != null) tm.TryDoCurrentStepForPlayer();
            });

            // 8. Botón Saltar / Ya sé jugar
            Sprite btnSecSprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice") is var spriteRef5 && spriteRef5 != null ? spriteRef5 : Resources.Load<Sprite>("UI/ui_button_secondary_9slice"));
#if UNITY_EDITOR
            if (btnSecSprite == null) btnSecSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_secondary_9slice.png");
#endif
            skipButton = EnsureActionButton("SkipBtn", btnSecSprite, new Color(0.4f, 0.35f, 0.3f, 0.8f), SkipLabel(TutorialStep.Bienvenida), out skipButtonText);
            if (skipButtonText != null) skipButtonText.color = new Color(0.92f, 0.9f, 0.85f);
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(() =>
            {
                if (!skipConfirmationArmed || Time.unscaledTime > skipConfirmationDeadline)
                {
                    ArmSkipConfirmation();
                    return;
                }

                var tm = (TutorialManager.Instance is var tutorialManagerRef2 && tutorialManagerRef2 != null ? tutorialManagerRef2 : FindAnyObjectByType<TutorialManager>());
                if (tm != null) tm.SkipTutorial();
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

        private Button EnsureActionButton(string objName, Sprite sprite, Color fallbackColor, string defaultLabel, out Text labelText)
        {
            Transform tr = panelRoot.transform.Find(objName);
            if (tr == null)
            {
                GameObject go = new GameObject(objName, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(panelRoot.transform, false);
                tr = go.transform;
            }
            Button btn = tr.GetComponent<Button>();
            Image img = tr.GetComponent<Image>();
            img.raycastTarget = true;
            if (sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = fallbackColor;
            }
            RectTransform rt = tr.GetComponent<RectTransform>();
            rt.pivot = new Vector2(1f, 1f);

            Transform txtTr = tr.Find("Text");
            if (txtTr == null)
            {
                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(tr, false);
                txtTr = txtGO.transform;
                RectTransform tRT = txtGO.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
            }
            labelText = txtTr.GetComponent<Text>();
            labelText.raycastTarget = false;
            labelText.alignment = TextAnchor.MiddleCenter;
            labelText.text = defaultLabel;
            UIFontHelper.ApplyCozyStyle(labelText, 16, Color.white, true);
            UIFontHelper.SetupButton(btn);
            btn.navigation = new Navigation { mode = Navigation.Mode.None };
            tr.SetAsLastSibling();
            return btn;
        }

        private void EnsureProgressDots()
        {
            Transform existing = panelRoot.transform.Find("ProgressDots");
            if (existing != null)
            {
                dotsContainer = existing as RectTransform;
            }
            else
            {
                GameObject dotsGO = new GameObject("ProgressDots", typeof(RectTransform));
                dotsGO.transform.SetParent(panelRoot.transform, false);
                dotsContainer = dotsGO.GetComponent<RectTransform>();
                HorizontalLayoutGroup hlg = dotsGO.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.spacing = 6f;
                hlg.childControlWidth = false;
                hlg.childControlHeight = false;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = false;

                Sprite dotSprite = GetRoundDotSprite();
                for (int i = 0; i < ProgressDotCount; i++)
                {
                    GameObject dotGO = new GameObject("Dot_" + i, typeof(RectTransform), typeof(Image));
                    dotGO.transform.SetParent(dotsContainer, false);
                    RectTransform drt = dotGO.GetComponent<RectTransform>();
                    drt.sizeDelta = new Vector2(18f, 18f);
                    Image dImg = dotGO.GetComponent<Image>();
                    dImg.sprite = dotSprite;
                    dImg.color = DotPendingColor;
                    dImg.raycastTarget = false;
                    dotImages[i] = dImg;

                    GameObject chkGO = new GameObject("Check", typeof(RectTransform), typeof(Text));
                    chkGO.transform.SetParent(dotGO.transform, false);
                    RectTransform crt = chkGO.GetComponent<RectTransform>();
                    crt.anchorMin = Vector2.zero;
                    crt.anchorMax = Vector2.one;
                    crt.offsetMin = crt.offsetMax = Vector2.zero;
                    Text chkTxt = chkGO.GetComponent<Text>();
                    chkTxt.text = "✓";
                    chkTxt.alignment = TextAnchor.MiddleCenter;
                    chkTxt.raycastTarget = false;
                    UIFontHelper.ApplyCozyStyle(chkTxt, 12, Color.white, true);
                    chkGO.SetActive(false);
                    dotChecks[i] = chkTxt;
                }
            }

            dotsContainer.anchorMin = new Vector2(0f, 1f);
            dotsContainer.anchorMax = new Vector2(0f, 1f);
            dotsContainer.pivot = new Vector2(0f, 1f);
            dotsContainer.SetAsLastSibling();
        }

        private void UpdateProgressDots(TutorialStep step)
        {
            if (dotsContainer == null) return;
            int activeIdx = step >= TutorialStep.Moverse && step < TutorialStep.Completed
                ? (int)step - 1
                : (step >= TutorialStep.Completed ? ProgressDotCount : -1);
            currentActiveDotIndex = activeIdx;

            for (int i = 0; i < ProgressDotCount; i++)
            {
                if (dotImages[i] == null) continue;
                bool done = activeIdx >= 0 && i < activeIdx;
                bool current = i == activeIdx;
                dotImages[i].color = done ? DotDoneColor : (current ? DotActiveColor : DotPendingColor);
                if (dotChecks[i] != null) dotChecks[i].gameObject.SetActive(done);
            }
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
            float buttonHeight = Mathf.Max(52f, Mathf.Ceil(44f / (layoutScale > 0f ? layoutScale : 1f)));
            float buttonWidth = compact ? Mathf.Min(156f, (layoutWidth - 48f) / 2f) : 156f;

            var next = (RectTransform)nextButton.transform;
            var where = (RectTransform)whereButton.transform;
            var skip = (RectTransform)skipButton.transform;
            var help = helpButton != null ? (RectTransform)helpButton.transform : null;
            next.anchorMin = next.anchorMax = where.anchorMin = where.anchorMax = skip.anchorMin = skip.anchorMax = Vector2.one;
            if (help != null) help.anchorMin = help.anchorMax = Vector2.one;
            float labelHeight = Mathf.Max(nextButtonText.preferredHeight, Mathf.Max(whereButtonText.preferredHeight, skipButtonText.preferredHeight));
            if (helpButtonText != null) labelHeight = Mathf.Max(labelHeight, helpButtonText.preferredHeight);
            buttonHeight = Mathf.Max(buttonHeight, Mathf.Ceil(labelHeight) + 12f);
            next.sizeDelta = where.sizeDelta = skip.sizeDelta = new Vector2(buttonWidth, buttonHeight);
            if (help != null) help.sizeDelta = new Vector2(buttonWidth, buttonHeight);

            // Botón Saltar más chico en pasos de acción
            float skipHeight = Mathf.Max(44f, buttonHeight * 0.78f);
            skip.sizeDelta = new Vector2(buttonWidth, skipHeight);
            if (!skipConfirmationArmed && skipButtonText != null)
            {
                TutorialStep curStep = boundTutorialManager != null ? boundTutorialManager.currentStep : currentDisplayedStep;
                skipButtonText.text = SkipLabel(curStep, buttonWidth, skipHeight);
            }

            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, layoutWidth);

            float speakerHeight = Mathf.Max(34f, Mathf.Ceil(speakerNameText.preferredHeight) + 4f);
            float speakerWidth = Mathf.Clamp(Mathf.Ceil(speakerNameText.preferredWidth) + 12f, 110f, 180f);
            float avatarLeft = 64f;
            float textLeft = compact ? 20f : 124f;
            speakerNameText.rectTransform.anchoredPosition = new Vector2(124f, compact ? -18f : -12f);
            speakerNameText.rectTransform.sizeDelta = new Vector2(compact ? layoutWidth - 140f : speakerWidth, speakerHeight);

            if (dotsContainer != null)
            {
                float dotsLeft = compact ? 124f : 124f + speakerWidth + 10f;
                float dotsRightLimit = compact ? layoutWidth - 20f : layoutWidth - buttonWidth - 28f;
                float dotsAvailW = Mathf.Max(140f, dotsRightLimit - dotsLeft);
                dotsContainer.anchoredPosition = compact ? new Vector2(dotsLeft, -(18f + speakerHeight)) : new Vector2(dotsLeft, -14f);
                dotsContainer.sizeDelta = new Vector2(dotsAvailW, 24f);

                var hlg = dotsContainer.GetComponent<HorizontalLayoutGroup>();
                float dotSize = Mathf.Clamp(Mathf.Floor((dotsAvailW - (ProgressDotCount - 1) * 4f) / ProgressDotCount), 12f, 18f);
                float spacing = Mathf.Clamp(Mathf.Floor((dotsAvailW - ProgressDotCount * dotSize) / Mathf.Max(1, ProgressDotCount - 1)), 2f, 6f);
                if (hlg != null) hlg.spacing = spacing;
                for (int i = 0; i < ProgressDotCount; i++)
                {
                    if (dotImages[i] != null) dotImages[i].rectTransform.sizeDelta = new Vector2(dotSize, dotSize);
                }
            }

            bool helpVisible = helpButton != null && helpButton.gameObject.activeSelf;
            float top = compact
                ? Mathf.Max(114f, 18f + speakerHeight + 30f)
                : Mathf.Max(48f, 12f + speakerHeight + 8f);
            float bottom = compact ? (helpVisible ? buttonHeight + skipHeight + 30f : buttonHeight + 24f) : (helpVisible ? buttonHeight + 8f : 16f);
            var body = instructionText.rectTransform;
            body.offsetMin = new Vector2(textLeft, bottom);
            body.offsetMax = new Vector2(compact ? -20f : -(buttonWidth + 32f), -top);
            float minHeight = compact
                ? (helpVisible ? buttonHeight + skipHeight + buttonHeight + 52f : buttonHeight + skipHeight + 36f)
                : (helpVisible ? buttonHeight * 2f + 44f : buttonHeight + skipHeight + 36f);
            float height = Mathf.Max(minHeight, top + Mathf.Ceil(instructionText.preferredHeight) + bottom + 4f);
            root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            avatarImage.rectTransform.anchoredPosition = new Vector2(avatarLeft, compact ? height / 2f - 58f : 0f);
            next.anchoredPosition = new Vector2(-18f, -(height - buttonHeight - 14f));
            where.anchoredPosition = next.anchoredPosition;
            if (help != null)
            {
                help.anchoredPosition = compact
                    ? new Vector2(-layoutWidth + 18f + buttonWidth, -(height - skipHeight - buttonHeight - 20f))
                    : new Vector2(-18f, -(height - buttonHeight * 2f - 20f));
            }
            skip.anchoredPosition = compact
                ? new Vector2(-layoutWidth + 18f + buttonWidth, -(height - skipHeight - 14f))
                : new Vector2(-18f, -12f);

            RelocateIfOverlappingTarget();
        }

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
            float travel = Mathf.Max(0f, parentRect.height - size.y);
            topOffset = Mathf.Max(topOffset, -travel);
            float bottomOffset = BottomClearOffset();
            float shiftX = ShiftLeftOfGoal(parentRT, parentRect, size.x);

            TutorialStep currentStep = boundTutorialManager != null ? boundTutorialManager.currentStep : currentDisplayedStep;
            bool isStickyStep = currentStep == TutorialStep.TomarPedido ||
                currentStep == TutorialStep.ServeCustomer ||
                currentStep == TutorialStep.CobrarCuenta;
            if (!isStickyStep) stickyBottomStep = TutorialStep.Completed;

            if (currentStep == TutorialStep.ComprarIngredientes &&
                PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
            {
                comprarIngredientesPhoneOpened = true;
            }
            bool holdBottomForComprar = currentStep == TutorialStep.ComprarIngredientes &&
                !comprarIngredientesPhoneOpened &&
                comprarIngredientesEnteredAt >= 0f &&
                (Time.unscaledTime - comprarIngredientesEnteredAt) < 3f;

            float bottomX = ResolveBottomShiftX(parentRT, parentRect, size.x, size.y, bottomOffset);
            if (TryGetBottomHudClearOffset(parentRT, parentRect, size, bottomOffset, bottomX, out float raisedBottomOffset))
            {
                bottomOffset = raisedBottomOffset;
                bottomX = ResolveBottomShiftX(parentRT, parentRect, size.x, size.y, bottomOffset);
            }

            bool alreadyStickyBottom = isStickyStep && stickyBottomStep == currentStep;
            bool inUpperHalf = IsTargetInUpperHalf();
            bool hasTargetRect = TryGetTargetLocalRect(parentRT, out Rect targetRect);
            bool overlapsTop = hasTargetRect && ComputeCandidateLocalRect(parentRect, size, 1f, topOffset, shiftX).Overlaps(targetRect);
            bool overlapsBottom = hasTargetRect && ComputeCandidateLocalRect(parentRect, size, 0f, bottomOffset, bottomX).Overlaps(targetRect);

            if (size.x > 0f && size.y > 0f && travel >= bottomOffset - topOffset &&
                !overlapsBottom &&
                (alreadyStickyBottom || holdBottomForComprar || (isStickyStep && inUpperHalf) || overlapsTop))
            {
                if (isStickyStep) stickyBottomStep = currentStep;
                SetPanelAnchor(rootRT, 0f, bottomOffset, bottomX);
                return;
            }

            if (overlapsBottom && stickyBottomStep == currentStep)
                stickyBottomStep = TutorialStep.Completed;

            SetPanelAnchor(rootRT, 1f, topOffset, shiftX);
        }

        private static bool TryGetBottomHudClearOffset(RectTransform parentRT, Rect parentRect, Vector2 size, float bottomOffset, float bottomX, out float raisedBottomOffset)
        {
            float raised = bottomOffset;
            if (size.x <= 0f || size.y <= 0f)
            {
                raisedBottomOffset = raised;
                return false;
            }
            Rect candidate = ComputeCandidateLocalRect(parentRect, size, 0f, bottomOffset, bottomX);
            bool overlapped = false;

            void CheckObstacle(RectTransform rt)
            {
                if (rt == null || !rt.gameObject.activeInHierarchy) return;
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRT, rt);
                Rect r = new Rect(b.min.x - 10f, b.min.y - 10f, b.size.x + 20f, b.size.y + 20f);
                if (!candidate.Overlaps(r)) return;
                overlapped = true;
                raised = Mathf.Max(raised, r.yMax - parentRect.yMin);
            }

            if (PhoneUIController.Instance != null) CheckObstacle(PhoneUIController.Instance.PhoneTab);
            if (MobileTouchControlsUI.Instance != null && MobileTouchControlsUI.Instance.isActiveAndEnabled)
            {
                CheckObstacle(MobileTouchControlsUI.Instance.joystickBase);
                CheckObstacle(MobileTouchControlsUI.Instance.actionButtonRect);
            }
            raisedBottomOffset = raised;
            return overlapped;
        }

        private static bool IsTargetInUpperHalf()
        {
            var indicator = TutorialTargetIndicator.Instance;
            if (indicator == null || !indicator.HasActiveTarget) return false;
            if (indicator.TryGetActiveWorldTargetPosition(out Vector3 worldPos))
            {
                Camera cam = VillaDelChef.Core.MainCameraCache.Get();
                if (cam != null)
                {
                    Vector3 vp = cam.WorldToViewportPoint(worldPos);
                    if (vp.z >= 0f && vp.y >= 0.48f) return true;
                }
            }
            return false;
        }

        private static float ResolveBottomShiftX(RectTransform parentRT, Rect parentRect, float width, float height, float bottomOffset)
        {
            Rect candidate = ComputeCandidateLocalRect(parentRect, new Vector2(width, height), 0f, bottomOffset, 0f);
            float minX = -Mathf.Max(0f, (parentRect.width - width) * 0.5f - 12f);
            float maxX = -minX;
            float shiftX = 0f;

            void AvoidRect(RectTransform rt)
            {
                if (rt == null || !rt.gameObject.activeInHierarchy) return;
                Bounds b = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRT, rt);
                Rect r = new Rect(b.min.x - 10f, b.min.y - 10f, b.size.x + 20f, b.size.y + 20f);
                Rect shifted = new Rect(candidate.x + shiftX, candidate.y, candidate.width, candidate.height);
                if (!shifted.Overlaps(r)) return;
                if (r.center.x >= parentRect.center.x)
                    shiftX = Mathf.Min(shiftX, r.xMin - (candidate.xMax));
                else
                    shiftX = Mathf.Max(shiftX, r.xMax - candidate.xMin);
                shiftX = Mathf.Clamp(shiftX, minX, maxX);
            }

            if (PhoneUIController.Instance != null) AvoidRect(PhoneUIController.Instance.PhoneTab);
            if (MobileTouchControlsUI.Instance != null && MobileTouchControlsUI.Instance.isActiveAndEnabled)
            {
                AvoidRect(MobileTouchControlsUI.Instance.joystickBase);
                AvoidRect(MobileTouchControlsUI.Instance.actionButtonRect);
            }
            return shiftX;
        }

        private static float ShiftLeftOfGoal(RectTransform parentRT, Rect parentRect, float width)
        {
            var goal = QuestHUDTrackerUI.Instance;
            if (goal == null || goal.trackerCard == null || !goal.IsVisible) return 0f;
            float goalLeft = RectTransformUtility.CalculateRelativeRectTransformBounds(parentRT, goal.trackerCard).min.x;
            float shift = goalLeft - 10f - (parentRect.center.x + width * 0.5f);
            float room = Mathf.Max(0f, (parentRect.width - width) * 0.5f - 12f);
            return shift < 0f && -shift <= room ? shift : 0f;
        }

        private static void SetPanelAnchor(RectTransform rootRT, float anchorY, float posY, float posX = 0f)
        {
            Vector2 anchor = new Vector2(0.5f, anchorY);
            if (rootRT.anchorMin != anchor) rootRT.anchorMin = anchor;
            if (rootRT.anchorMax != anchor) rootRT.anchorMax = anchor;
            if (rootRT.pivot != anchor) rootRT.pivot = anchor;
            Vector2 pos = new Vector2(posX, posY);
            if (rootRT.anchoredPosition != pos) rootRT.anchoredPosition = pos;
        }

        private static Rect ComputeCandidateLocalRect(Rect parentRect, Vector2 panelSize, float anchorY, float posY, float posX = 0f)
        {
            float xMin = parentRect.center.x + posX - panelSize.x * 0.5f;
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
                            localRect = new Rect(localPt.x - 64f, localPt.y - 40f, 128f, 220f);
                            return true;
                        }
                    }
                }
            }

            localRect = default;
            return false;
        }

        private void EnsureTutorialCanvasAboveHud()
        {
            if (panelRoot == null) return;

            tutorialCanvas = panelRoot.GetComponent<Canvas>();
            if (tutorialCanvas == null) tutorialCanvas = panelRoot.AddComponent<Canvas>();
            tutorialCanvas.overrideSorting = true;
            tutorialCanvas.sortingOrder = TutorialSortingOrder;

            tutorialRaycaster = panelRoot.GetComponent<GraphicRaycaster>();
            if (tutorialRaycaster == null) tutorialRaycaster = panelRoot.AddComponent<GraphicRaycaster>();

            canvasGroup = panelRoot.GetComponent<CanvasGroup>();
            if (canvasGroup == null) canvasGroup = panelRoot.AddComponent<CanvasGroup>();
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
                TutorialStep step = boundTutorialManager != null ? boundTutorialManager.currentStep : TutorialStep.Bienvenida;
                skipButtonText.text = SkipLabel(step);
                skipButtonText.color = new Color(0.92f, 0.9f, 0.85f);
            }
        }

        private void HandleStepCelebrated(TutorialStep _)
        {
            if (!Application.isPlaying) return;
            celebrating = true;
            celebrationEndTime = Time.unscaledTime + CelebrationDurationSeconds;
            hasPendingStepAfterCelebration = false;
            if (instructionText != null) instructionText.text = "¡Bien hecho!";
            if (innerParchment != null) innerParchment.color = ParchmentGoldGlowColor;
            if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
            avatarBounceRemaining = 0.35f;
        }

        private void HandleStepChanged(TutorialStep step, string message)
        {
            if (celebrating && Application.isPlaying)
            {
                hasPendingStepAfterCelebration = true;
                pendingStep = step;
                pendingMessage = message;
                return;
            }
            ShowStep(step, message);
        }

        /// <summary>Presenta un paso del tutorial: texto, puntos de avance, botones y flecha guía.</summary>
        public void ShowStep(TutorialStep step, string message)
        {
            ApplyStepImmediate(step, message);
        }

        private void ApplyStepImmediate(TutorialStep step, string message)
        {
            bool stepChanged = currentDisplayedStep != step;
            currentDisplayedStep = step;
            if (step == TutorialStep.ComprarIngredientes)
            {
                if (stepChanged || comprarIngredientesEnteredAt < 0f)
                {
                    comprarIngredientesEnteredAt = Time.unscaledTime;
                    comprarIngredientesPhoneOpened = PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput;
                }
            }
            else
            {
                comprarIngredientesEnteredAt = -1f;
                comprarIngredientesPhoneOpened = false;
            }
            ShowTutorialPanel();
            stepShownFrame = Time.frameCount;
            ResetSkipConfirmation();
            UpdateProgressDots(step);

            if (instructionText != null)
            {
                string resolved = message;
                if (string.IsNullOrWhiteSpace(resolved) && TutorialManager.Instance != null)
                {
                    resolved = TutorialManager.Instance.GetMessageForStep(step);
                }
                instructionText.text = string.IsNullOrWhiteSpace(resolved)
                    ? $"¡Hola, chef! Soy {TutorialManager.MentorName}."
                    : resolved;
            }

            avatarBounceRemaining = 0.35f;

            bool hasAckButton = step == TutorialStep.Bienvenida || step == TutorialStep.ExplainQuestsAndFinish;
            bool hasActionWhere = !hasAckButton && step != TutorialStep.Completed;

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(hasAckButton);
                if (nextButtonText != null)
                {
                    nextButtonText.text = step == TutorialStep.Bienvenida ? "¡VAMOS!" : "¡A COCINAR!";
                }
            }

            if (whereButton != null)
            {
                whereButton.gameObject.SetActive(hasActionWhere);
            }

            if (helpButton != null)
            {
                bool showHelp = boundTutorialManager != null && boundTutorialManager.HelpAvailable && hasActionWhere;
                helpButton.gameObject.SetActive(showHelp);
                if (helpButtonText != null) helpButtonText.text = "Ayúdame";
            }

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(step != TutorialStep.Completed);
                if (skipButtonText != null)
                {
                    var skipRT = (RectTransform)skipButton.transform;
                    skipButtonText.text = SkipLabel(step, skipRT.sizeDelta.x, skipRT.sizeDelta.y);
                }
            }

            if (step == TutorialStep.ExplainQuestsAndFinish &&
                PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
            {
                autoClosePhonePending = true;
                autoClosePhoneAt = Time.unscaledTime + 1.5f;
            }
            else if (step != TutorialStep.ExplainQuestsAndFinish)
            {
                autoClosePhonePending = false;
                autoClosePhoneAt = -1f;
            }

            LayoutPanel();

            if (TutorialTargetIndicator.Instance != null)
            {
                TutorialTargetIndicator.Instance.UpdateTargetForStep(step);
            }
            RelocateIfOverlappingTarget();
        }

        private void HandleHintChanged()
        {
            if (boundTutorialManager == null) return;
            bool hasActionWhere = boundTutorialManager.currentStep > TutorialStep.Bienvenida &&
                boundTutorialManager.currentStep < TutorialStep.ExplainQuestsAndFinish;
            if (helpButton != null)
            {
                helpButton.gameObject.SetActive(boundTutorialManager.HelpAvailable && hasActionWhere);
                if (helpButtonText != null) helpButtonText.text = "Ayúdame";
            }
            if (boundTutorialManager.CurrentHintLevel >= 2 && TutorialTargetIndicator.Instance != null)
            {
                TutorialTargetIndicator.Instance.PulseAndRefocus();
            }
            LayoutPanel();
        }

        private void HandleTutorialFinished()
        {
            ResetSkipConfirmation();
            HideTutorialPanel();
        }
    }
}
