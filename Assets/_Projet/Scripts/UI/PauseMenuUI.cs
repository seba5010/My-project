using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Save;
using VillaDelChef.Core;
using VillaDelChef.NPC;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Menú de pausa mínimo para la escena de gameplay (UAT-007).
    /// Se autoinstala en 02_Restaurant para no depender de editar la escena ni el bootstrap,
    /// que pueden estar siendo modificados por otros agentes.
    /// Incluye además el panel de configuración de controles táctiles exclusivo para dispositivos móviles.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        private const string MainMenuSceneName = "01_MainMenu";
        private const string RestaurantSceneName = "02_Restaurant";
        private const string CitySceneName = "05_Vicuna";

        private static PauseMenuUI instance;
        public static bool IsPaused => instance != null && instance.isPaused;
        public bool IsOpen => isPaused;
        private const float PauseInset = 16f;
        // En el celular se toca con el dedo: 104x44 quedaba de menos de 3 mm de alto.
        private static float PauseWidth => MobileTouchControlsUI.IsMobilePlatform() ? 150f : 104f;
        private static float PauseHeight => MobileTouchControlsUI.IsMobilePlatform() ? 84f : 44f;
        internal static float PauseReservePixels(float fallbackScale)
        {
            float scale = instance != null && instance.canvas != null ? instance.canvas.scaleFactor : fallbackScale;
            return (PauseWidth + PauseInset) * scale;
        }

        private Canvas canvas;
        private GameObject pauseButton;
        private GameObject botonRegreso;

        public static bool TieneAtajoRestaurante(string escena) =>
            VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(escena);

        private bool PuedeVolver => !isPaused && Time.timeScale > 0f &&
            !ShopTransitionManager.IsTransitioning && !UIInputFocusGuard.IsTextInputFocused &&
            (PhoneUIController.Instance == null || !PhoneUIController.Instance.BlocksWorldInput);

        private void VolverAlRestaurante()
        {
            if (!PuedeVolver || !TieneAtajoRestaurante(SceneManager.GetActiveScene().name)) return;
            var puerta = Object.FindAnyObjectByType<RestaurantDoorTrigger>();
            if (puerta != null) puerta.EnterRestaurant();
            else ShopTransitionManager.EnterRestaurantFromVicuna(ShopTransitionManager.DefaultCityRestaurantSpawn);
        }
        private GameObject modalRoot;
        private GameObject touchSettingsModalRoot;
        private Text fullscreenLabel;
        private Text opacityStatusLabel;
        private Image fixedModeBtnImg;
        private Image floatingModeBtnImg;
        private Slider musicVolumeSlider;
        private Slider radioVolumeSlider;
        private Text musicVolumeLabel;
        private Text radioVolumeLabel;
        private bool isPaused;
        private bool isReturningToMenu;
        private Button saveMenuButton;
        [SerializeField] private bool autoPauseOnEditorFocusLoss = false;

        private Sprite woodPanelSprite;
        private Sprite parchmentSprite;
        private Sprite btnPrimarySprite;
        private Sprite btnSecondarySprite;
        private Sprite btnDangerSprite;
        private Sprite btnSuccessSprite;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneLoaded()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureForInitialScene()
        {
            TryCreateForScene(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            TryCreateForScene(scene);
        }

        private static void TryCreateForScene(Scene scene)
        {
            if (!scene.IsValid() || (scene.name != RestaurantSceneName && !VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(scene.name))) return;
            if (Object.FindAnyObjectByType<PauseMenuUI>() != null) return;

            var go = new GameObject("PauseMenuUI");
            go.AddComponent<PauseMenuUI>();
        }

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
        }

        private void Start()
        {
            EnsureEventSystem();
            BuildUI();
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
            ReleasePause();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (!pauseStatus) return;
            TryAutoPauseForAppInterruption();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (hasFocus) return;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (QaLaunchOptions.Active) return; // el recorrido corre con la ventana detrás
#endif
            TryAutoPauseForAppInterruption();
        }

        private void TryAutoPauseForAppInterruption()
        {
            bool shouldPause = ShouldAutoPauseOnAppInterruption(
                appLostFocusOrPaused: true,
                activeSceneName: SceneManager.GetActiveScene().name,
                alreadyPaused: isPaused,
                timeAlreadyPaused: Time.timeScale <= 0f,
                isEditorRuntime: Application.isEditor,
                allowInEditor: autoPauseOnEditorFocusLoss);

            if (shouldPause)
                Pause();
        }

        /// <summary>
        /// Decide si una interrupción de app (perder foco / ir a segundo plano) debe
        /// abrir la pausa. Extraído para pruebas EditMode. Solo aplica en 02_Restaurant,
        /// nunca cuando ya hay pausa/modal que detiene el juego, y en Editor solo si se
        /// habilita explícitamente (evita pausar al cambiar de ventana durante pruebas).
        /// </summary>
        public static bool ShouldAutoPauseOnAppInterruption(
            bool appLostFocusOrPaused,
            string activeSceneName,
            bool alreadyPaused,
            bool timeAlreadyPaused,
            bool isEditorRuntime,
            bool allowInEditor)
        {
            if (!appLostFocusOrPaused) return false;
            if (alreadyPaused) return false;
            if (timeAlreadyPaused) return false;
            if (isEditorRuntime && !allowInEditor) return false;

            return string.Equals(activeSceneName, RestaurantSceneName, System.StringComparison.Ordinal);
        }

        private void Update()
        {
            bool phoneOpen = PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput;
            if (pauseButton != null && !isPaused)
                pauseButton.SetActive(!phoneOpen);

            if (botonRegreso != null)
            {
                botonRegreso.SetActive(PuedeVolver);
                bool volver = Input.GetKeyDown(KeyCode.H);
#if ENABLE_INPUT_SYSTEM
                volver |= UnityEngine.InputSystem.Gamepad.current?.rightShoulder.wasPressedThisFrame == true;
#else
                volver |= Input.GetKeyDown(KeyCode.JoystickButton5);
#endif
                if (volver && PuedeVolver)
                {
                    VolverAlRestaurante();
                    return;
                }
            }

            if (UIInputFocusGuard.HandleEscapeForTextFocus()) return;
            if (UIInputFocusGuard.IsTextInputFocused) return;

            // El teléfono posee Escape mientras está abierto y bloquea el mundo (salvo si la pausa ya está abierta encima).
            if (phoneOpen && !isPaused) return;

            // Atajo de escritorio para recuperar la ventana incluso si la pausa está cerrada.
            if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                ToggleFullscreen();
            }

            if (isPaused)
            {
                GameObject activeRoot = (touchSettingsModalRoot != null && touchSettingsModalRoot.activeInHierarchy)
                    ? touchSettingsModalRoot
                    : modalRoot;
                UIInputFocusGuard.EnsureModalSelection(activeRoot);
                UIInputFocusGuard.HandleDpadNavigation(activeRoot);
            }

            ProcessEscapeAndBack();
        }

        /// <summary>
        /// Procesa Escape / botón Atrás de Android y botones Start/Back respetando EscapeRouter.
        /// Devuelve true si la entrada fue consumida.
        /// </summary>
        public bool ProcessEscapeAndBack(bool? escapePressedOverride = null, bool? startPressedOverride = null, bool? backPressedOverride = null)
        {
            bool startPressed = startPressedOverride ?? UIInputFocusGuard.IsGamepadStartPressed();
            bool backPressed = backPressedOverride ?? UIInputFocusGuard.IsGamepadBackPressed();

            if (!isPaused)
            {
                if (IsKitchenPanelOpen()) return false;

                bool escConsumed = EscapeRouter.TryConsume(EscapePriority.Pause, escapePressedOverride);
                bool startAllowed = startPressed && !EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause);

                if (escConsumed || startAllowed)
                {
                    TogglePause();
                    return true;
                }
                return false;
            }

            if (EscapeRouter.WasConsumedThisFrame) return false;
            if (backPressed || startPressed || (escapePressedOverride ?? EscapeRouter.IsEscapePressedThisFrame()))
            {
                EscapeRouter.ConsumeEscape();
                // Si el modo de edición de controles táctiles está activo, Escape lo cancela y vuelve a ajustes táctiles
                if (MobileTouchControlsUI.Instance != null && MobileTouchControlsUI.Instance.isEditMode)
                {
                    MobileTouchControlsUI.Instance.EndEditMode(false);
                    return true;
                }

                // Si los ajustes táctiles están abiertos, Escape regresa a la pausa
                if (touchSettingsModalRoot != null && touchSettingsModalRoot.activeSelf)
                {
                    CloseTouchSettingsModal();
                    return true;
                }

                TogglePause();
                return true;
            }

            return false;
        }

        private static bool IsKitchenPanelOpen()
        {
            CookStationUI kitchen = CookStationUI.Instance;
            return UIInputFocusGuard.KitchenBlocksInput || (kitchen != null && kitchen.panelRoot != null && kitchen.panelRoot.activeInHierarchy);
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private void BuildUI()
        {
            if (pauseButton != null) return;
            var canvasObj = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            woodPanelSprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef
                : Resources.Load<Sprite>("UI/Panels/ui_panel_kitchen_menu"));
            parchmentSprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                : Resources.Load<Sprite>("UI/Panels/ui_panel_parchment"));
            btnPrimarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            btnSecondarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            btnDangerSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
            btnSuccessSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");

            // Botón visible para táctil/ratón posicionado en la esquina superior derecha
            var safe = new GameObject("PauseSafeArea", typeof(RectTransform));
            safe.transform.SetParent(canvasObj.transform, false);
            if (safe.GetComponent<SafeAreaFitter>() == null)
                safe.AddComponent<SafeAreaFitter>();
            pauseButton = CreateButton(safe.transform, "PauseButton", "PAUSA", new Vector2(1f, 1f),
                new Vector2(-PauseInset, -PauseInset), new Vector2(PauseWidth, PauseHeight), btnSecondarySprite, new Color(0.20f, 0.16f, 0.12f, 0.88f),
                TogglePause, MobileTouchControlsUI.IsMobilePlatform() ? 26 : 16);

            if (TieneAtajoRestaurante(SceneManager.GetActiveScene().name))
            {
                botonRegreso = CreateButton(safe.transform, "VolverAlRestaurante", "Volver al restaurante",
                    new Vector2(0.5f, 1f), new Vector2(122f, -32f), new Vector2(244f, 54f),
                    btnPrimarySprite, new Color(0.85f, 0.52f, 0.16f), VolverAlRestaurante, 19);
                botonRegreso.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.None };
            }

            modalRoot = new GameObject("PauseModalRoot", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            modalRoot.transform.SetParent(canvasObj.transform, false);
            var modalRect = modalRoot.GetComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.offsetMin = Vector2.zero;
            modalRect.offsetMax = Vector2.zero;
            var blocker = modalRoot.GetComponent<Image>();
            blocker.color = new Color(0.04f, 0.03f, 0.02f, 0.72f);
            blocker.raycastTarget = true;
            var group = modalRoot.GetComponent<CanvasGroup>();
            group.blocksRaycasts = true;
            group.interactable = true;

            var card = new GameObject("PauseModal", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(modalRoot.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(580f, 560f);
            cardRect.anchoredPosition = Vector2.zero;
            var cardImage = card.GetComponent<Image>();
            if (woodPanelSprite != null)
            {
                cardImage.sprite = woodPanelSprite;
                cardImage.type = Image.Type.Sliced;
                cardImage.color = Color.white;
            }
            else
            {
                cardImage.color = new Color(0.24f, 0.14f, 0.08f, 0.98f);
            }

            var innerParchment = new GameObject("InnerParchment", typeof(RectTransform), typeof(Image));
            innerParchment.transform.SetParent(card.transform, false);
            var innerRect = innerParchment.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(16f, 16f);
            innerRect.offsetMax = new Vector2(-16f, -16f);
            var innerImage = innerParchment.GetComponent<Image>();
            if (parchmentSprite != null)
            {
                innerImage.sprite = parchmentSprite;
                innerImage.type = Image.Type.Sliced;
                innerImage.color = Color.white;
            }
            else
            {
                innerImage.color = new Color(0.96f, 0.92f, 0.82f, 0.95f);
            }

            var title = CreateText(innerParchment.transform, "Title", "★  PAUSA  ★", 34, TextAnchor.MiddleCenter, new Color(0.24f, 0.12f, 0.05f));
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(0f, 56f);
            titleRect.anchoredPosition = new Vector2(0f, -16f);

            var subtitle = CreateText(innerParchment.transform, "Subtitle", "El restaurante está en pausa", 18, TextAnchor.MiddleCenter, new Color(0.48f, 0.32f, 0.18f));
            var subtitleRect = subtitle.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(1f, 1f);
            subtitleRect.pivot = new Vector2(0.5f, 1f);
            subtitleRect.sizeDelta = new Vector2(0f, 32f);
            subtitleRect.anchoredPosition = new Vector2(0f, -68f);

            var content = new GameObject("Buttons", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(innerParchment.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.offsetMin = new Vector2(36f, 24f);
            contentRect.offsetMax = new Vector2(-36f, -112f);
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 14f;
            layout.padding = new RectOffset(0, 0, 0, 0);

            CreateLayoutButton(content.transform, "ResumeButton", "▶  Reanudar", btnSuccessSprite, new Color(0.23f, 0.55f, 0.33f), TogglePause);
            Text saveMenuLabel = CreateLayoutButton(content.transform, "SaveMenuButton", "💾  Guardar y volver al menú", btnPrimarySprite, new Color(0.85f, 0.52f, 0.16f), SaveAndReturnToMenu);
            saveMenuButton = saveMenuLabel != null ? saveMenuLabel.GetComponentInParent<Button>() : null;

            // Audio accesible sin salir de la pausa (R28: fuentes >= 14).
            musicVolumeSlider = CreateVolumeRow(content.transform, "MusicVolumeRow", "Música",
                PhoneUIController.GetSavedMusicVolume(), PhoneUIController.SetMusicVolumeSetting, out musicVolumeLabel);
            radioVolumeSlider = CreateVolumeRow(content.transform, "RadioVolumeRow", "Radio",
                PhoneUIController.GetSavedRadioVolume(), PhoneUIController.SetRadioVolumeSetting, out radioVolumeLabel);

            // CONDICIONAL: Ajustes de controles táctiles SOLO aparecen si el dispositivo es táctil o móvil
            if (MobileTouchControlsUI.IsMobilePlatform())
            {
                CreateLayoutButton(content.transform, "TouchSettingsButton", "🎮  Ajustes de Controles Táctiles", btnSecondarySprite, new Color(0.28f, 0.44f, 0.58f), OpenTouchSettingsModal);
            }
            else
            {
                fullscreenLabel = CreateLayoutButton(content.transform, "FullscreenButton", FullscreenButtonText(), btnSecondarySprite, new Color(0.42f, 0.33f, 0.22f), ToggleFullscreen);
            }

            CreateLayoutButton(content.transform, "QuitButton", "🚪  Guardar y salir", btnDangerSprite, new Color(0.70f, 0.24f, 0.20f), QuitGame);

            modalRoot.SetActive(false);
        }

        private void OpenTouchSettingsModal()
        {
            if (modalRoot != null) modalRoot.SetActive(false);

            if (touchSettingsModalRoot == null)
            {
                BuildTouchSettingsModal();
            }

            UpdateTouchSettingsView();
            if (touchSettingsModalRoot != null)
            {
                touchSettingsModalRoot.SetActive(true);
                UIInputFocusGuard.EnsureModalSelection(touchSettingsModalRoot);
            }
        }

        private void CloseTouchSettingsModal()
        {
            if (touchSettingsModalRoot != null) touchSettingsModalRoot.SetActive(false);
            if (modalRoot != null)
            {
                modalRoot.SetActive(true);
                UIInputFocusGuard.EnsureModalSelection(modalRoot);
            }
        }

        private void BuildTouchSettingsModal()
        {
            touchSettingsModalRoot = new GameObject("TouchSettingsModalRoot", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            touchSettingsModalRoot.transform.SetParent(canvas.transform, false);
            var modalRect = touchSettingsModalRoot.GetComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.offsetMin = Vector2.zero;
            modalRect.offsetMax = Vector2.zero;
            var blocker = touchSettingsModalRoot.GetComponent<Image>();
            blocker.color = new Color(0.04f, 0.03f, 0.02f, 0.72f);
            blocker.raycastTarget = true;

            var card = new GameObject("ModalCard", typeof(RectTransform), typeof(Image));
            card.transform.SetParent(touchSettingsModalRoot.transform, false);
            var cardRect = card.GetComponent<RectTransform>();
            cardRect.anchorMin = new Vector2(0.5f, 0.5f);
            cardRect.anchorMax = new Vector2(0.5f, 0.5f);
            cardRect.pivot = new Vector2(0.5f, 0.5f);
            cardRect.sizeDelta = new Vector2(620f, 620f);
            cardRect.anchoredPosition = Vector2.zero;
            var cardImage = card.GetComponent<Image>();
            if (woodPanelSprite != null)
            {
                cardImage.sprite = woodPanelSprite;
                cardImage.type = Image.Type.Sliced;
                cardImage.color = Color.white;
            }
            else
            {
                cardImage.color = new Color(0.24f, 0.14f, 0.08f, 0.98f);
            }

            var innerParchment = new GameObject("InnerParchment", typeof(RectTransform), typeof(Image));
            innerParchment.transform.SetParent(card.transform, false);
            var innerRect = innerParchment.GetComponent<RectTransform>();
            innerRect.anchorMin = Vector2.zero;
            innerRect.anchorMax = Vector2.one;
            innerRect.offsetMin = new Vector2(16f, 16f);
            innerRect.offsetMax = new Vector2(-16f, -16f);
            var innerImage = innerParchment.GetComponent<Image>();
            if (parchmentSprite != null)
            {
                innerImage.sprite = parchmentSprite;
                innerImage.type = Image.Type.Sliced;
                innerImage.color = Color.white;
            }
            else
            {
                innerImage.color = new Color(0.96f, 0.92f, 0.82f, 0.95f);
            }

            // Título
            var title = CreateText(innerParchment.transform, "Title", "★  CONTROLES TÁCTILES  ★", 28, TextAnchor.MiddleCenter, new Color(0.24f, 0.12f, 0.05f));
            var titleRect = title.rectTransform;
            titleRect.anchorMin = new Vector2(0f, 1f);
            titleRect.anchorMax = new Vector2(1f, 1f);
            titleRect.pivot = new Vector2(0.5f, 1f);
            titleRect.sizeDelta = new Vector2(0f, 48f);
            titleRect.anchoredPosition = new Vector2(0f, -14f);

            var subtitle = CreateText(innerParchment.transform, "Subtitle", "Personaliza la posición y visibilidad del pad", 16, TextAnchor.MiddleCenter, new Color(0.48f, 0.32f, 0.18f));
            var subtitleRect = subtitle.rectTransform;
            subtitleRect.anchorMin = new Vector2(0f, 1f);
            subtitleRect.anchorMax = new Vector2(1f, 1f);
            subtitleRect.pivot = new Vector2(0.5f, 1f);
            subtitleRect.sizeDelta = new Vector2(0f, 26f);
            subtitleRect.anchoredPosition = new Vector2(0f, -62f);

            // Contenedor vertical de opciones
            var content = new GameObject("OptionsContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(innerParchment.transform, false);
            var contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 0f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.offsetMin = new Vector2(28f, 20f);
            contentRect.offsetMax = new Vector2(-28f, -96f);

            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 12f;

            // 1. SECCIÓN TRANSPARENCIA / OPACIDAD
            opacityStatusLabel = CreateOptionLabel(content.transform, "Opacidad / Transparencia del Pad: 85%");
            var opacityRow = CreateHorizontalRow(content.transform, "OpacityRow", 42f);
            CreatePresetOpacityBtn(opacityRow.transform, "25%", 0.25f);
            CreatePresetOpacityBtn(opacityRow.transform, "50%", 0.50f);
            CreatePresetOpacityBtn(opacityRow.transform, "75%", 0.75f);
            CreatePresetOpacityBtn(opacityRow.transform, "100%", 1.00f);

            // 2. SECCIÓN MODO DE MOVIMIENTO (Fijo vs Flotante)
            CreateOptionLabel(content.transform, "Comportamiento del Pad:");
            var modeRow = CreateHorizontalRow(content.transform, "ModeRow", 46f);
            fixedModeBtnImg = CreateModeButton(modeRow.transform, "Pad Fijo (Guardado)", false);
            floatingModeBtnImg = CreateModeButton(modeRow.transform, "Pad Flotante (Sigue al Dedo)", true);

            // 3. SECCIÓN REPOSICIONAMIENTO
            CreateOptionLabel(content.transform, "Ubicación en Pantalla:");
            CreateLayoutButton(content.transform, "MovePadBtn", "📍  Mover Pad en Pantalla (Arrastrar)", btnPrimarySprite, new Color(0.85f, 0.52f, 0.16f), StartMovePadMode);
            CreateLayoutButton(content.transform, "ResetPadBtn", "↺  Restablecer Posición Original", btnSecondarySprite, new Color(0.48f, 0.38f, 0.28f), ResetPadPosition);

            // 4. BOTÓN VOLVER
            CreateLayoutButton(content.transform, "BackBtn", "◀  Volver al Menú de Pausa", btnSecondarySprite, new Color(0.35f, 0.28f, 0.20f), CloseTouchSettingsModal);
        }

        private Text CreateOptionLabel(Transform parent, string text)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = 24f;
            var lbl = go.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(lbl, 14, new Color(0.28f, 0.16f, 0.08f), true);
            lbl.text = text;
            lbl.alignment = TextAnchor.MiddleLeft;
            return lbl;
        }

        private GameObject CreateHorizontalRow(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.preferredHeight = height;
            var hl = go.GetComponent<HorizontalLayoutGroup>();
            hl.childAlignment = TextAnchor.MiddleCenter;
            hl.childControlWidth = true;
            hl.childControlHeight = true;
            hl.childForceExpandWidth = true;
            hl.childForceExpandHeight = true;
            hl.spacing = 10f;
            return go;
        }

        private void CreatePresetOpacityBtn(Transform parent, string label, float alpha)
        {
            var go = new GameObject("OpacityBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.24f, 0.38f, 0.48f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                if (MobileTouchControlsUI.Instance != null)
                {
                    MobileTouchControlsUI.Instance.SetOpacity(alpha);
                }
                UpdateTouchSettingsView();
            });

            var txt = CreateText(go.transform, "Text", label, 15, TextAnchor.MiddleCenter, Color.white);
            var tRect = txt.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
        }

        private Image CreateModeButton(Transform parent, string label, bool forFloating)
        {
            var go = new GameObject("ModeBtn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.35f, 0.30f, 0.24f);

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() =>
            {
                if (MobileTouchControlsUI.Instance != null)
                {
                    MobileTouchControlsUI.Instance.SetFloatingMode(forFloating);
                }
                UpdateTouchSettingsView();
            });

            var txt = CreateText(go.transform, "Text", label, 14, TextAnchor.MiddleCenter, Color.white);
            var tRect = txt.rectTransform;
            tRect.anchorMin = Vector2.zero;
            tRect.anchorMax = Vector2.one;
            tRect.offsetMin = Vector2.zero;
            tRect.offsetMax = Vector2.zero;
            return img;
        }

        private void UpdateTouchSettingsView()
        {
            if (MobileTouchControlsUI.Instance == null) return;

            float op = MobileTouchControlsUI.Instance.currentOpacity;
            if (opacityStatusLabel != null)
            {
                opacityStatusLabel.text = string.Format("Opacidad / Transparencia del Pad: {0:P0}", op);
            }

            bool floating = MobileTouchControlsUI.Instance.isFloatingMode;
            if (fixedModeBtnImg != null)
            {
                fixedModeBtnImg.color = !floating ? new Color(0.18f, 0.55f, 0.28f) : new Color(0.40f, 0.34f, 0.26f);
            }
            if (floatingModeBtnImg != null)
            {
                floatingModeBtnImg.color = floating ? new Color(0.18f, 0.55f, 0.28f) : new Color(0.40f, 0.34f, 0.26f);
            }
        }

        private void StartMovePadMode()
        {
            if (MobileTouchControlsUI.Instance == null) return;

            if (touchSettingsModalRoot != null) touchSettingsModalRoot.SetActive(false);
            if (modalRoot != null) modalRoot.SetActive(false);

            MobileTouchControlsUI.Instance.StartEditMode(() =>
            {
                // Al terminar la edición, reabrir el menú de ajustes táctiles
                if (touchSettingsModalRoot != null) touchSettingsModalRoot.SetActive(true);
            });
        }

        private void ResetPadPosition()
        {
            if (MobileTouchControlsUI.Instance != null)
            {
                MobileTouchControlsUI.Instance.ResetToDefaultPosition();
            }
        }

        private static string FullscreenButtonText()
        {
            return Screen.fullScreenMode == FullScreenMode.Windowed ? "Pantalla completa" : "Modo ventana";
        }

        private static Text CreateText(Transform parent, string name, string text, int size, TextAnchor alignment, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var label = go.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(label, size, color, true);
            label.text = text;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            return label;
        }

        private static GameObject CreateButton(Transform parent, string name, string label, Vector2 anchor,
            Vector2 anchoredPosition, Vector2 size, Sprite sprite, Color fallbackBg, UnityEngine.Events.UnityAction onClick, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = go.GetComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = fallbackBg;
            }

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(button, 1.04f, 0.96f);

            var text = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, UIDesignTheme.TextOn(sprite));
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);
            return go;
        }

        private static Text CreateLayoutButton(Transform parent, string name, string label, Sprite sprite, Color fallbackBg,
            UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var element = go.GetComponent<LayoutElement>();
            element.preferredHeight = 52f;
            element.minHeight = 52f;
            element.flexibleWidth = 1f;

            var image = go.GetComponent<Image>();
            if (sprite != null)
            {
                image.sprite = sprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = fallbackBg;
            }

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(button, 1.03f, 0.97f);

            Text text = CreateText(go.transform, "Label", label, 19, TextAnchor.MiddleCenter, UIDesignTheme.TextOn(sprite));
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);
            return text;
        }

        /// <summary>
        /// Fila compacta de audio (etiqueta + deslizador). Devuelve el deslizador y la
        /// etiqueta para poder sincronizar ambos al abrir la pausa.
        /// </summary>
        private Slider CreateVolumeRow(Transform parent, string name, string label, float initialValue,
            UnityEngine.Events.UnityAction<float> onChanged, out Text labelText)
        {
            var row = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.minHeight = rowLe.preferredHeight = 44f;
            var hlg = row.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 10f;

            labelText = CreateText(row.transform, "Label",
                $"{label}: {Mathf.RoundToInt(Mathf.Clamp01(initialValue) * 100f)}%", 16,
                TextAnchor.MiddleLeft, new Color(0.28f, 0.16f, 0.08f));
            Text valueLabel = labelText;
            var labelLe = labelText.gameObject.AddComponent<LayoutElement>();
            labelLe.minWidth = 140f;
            labelLe.preferredWidth = 150f;
            labelLe.flexibleWidth = 0f;

            return CreateVolumeSlider(row.transform, "Slider", initialValue, v =>
            {
                onChanged?.Invoke(v);
                valueLabel.text = $"{label}: {Mathf.RoundToInt(Mathf.Clamp01(v) * 100f)}%";
            });
        }

        private Slider CreateVolumeSlider(Transform parent, string name, float initialValue,
            UnityEngine.Events.UnityAction<float> onChanged)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(LayoutElement));
            root.transform.SetParent(parent, false);
            var le = root.GetComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 32f;
            le.flexibleWidth = 1f;

            Image touchBg = root.AddComponent<Image>();
            touchBg.color = new Color(1f, 1f, 1f, 0.01f);

            RectTransform track = new GameObject("Track", typeof(RectTransform)).GetComponent<RectTransform>();
            track.SetParent(root.transform, false);
            track.anchorMin = new Vector2(0f, 0.5f);
            track.anchorMax = new Vector2(1f, 0.5f);
            track.offsetMin = new Vector2(12f, -5f);
            track.offsetMax = new Vector2(-12f, 5f);
            Image trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = new Color(0.84f, 0.80f, 0.74f, 1f);
            trackImg.raycastTarget = false;

            RectTransform fill = new GameObject("Fill", typeof(RectTransform)).GetComponent<RectTransform>();
            fill.SetParent(track, false);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = new Color(0.85f, 0.52f, 0.16f);
            fillImg.raycastTarget = false;

            RectTransform handleArea = new GameObject("HandleArea", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(root.transform, false);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);

            RectTransform handle = new GameObject("Handle", typeof(RectTransform)).GetComponent<RectTransform>();
            handle.SetParent(handleArea, false);
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.sizeDelta = new Vector2(22f, 22f);
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.23f, 0.55f, 0.33f);
            handleImg.raycastTarget = false;

            Slider slider = root.AddComponent<Slider>();
            slider.targetGraphic = touchBg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.fillRect = fill;
            slider.handleRect = handle;
            slider.SetValueWithoutNotify(Mathf.Clamp01(initialValue));
            if (onChanged != null) slider.onValueChanged.AddListener(onChanged);
            return slider;
        }

        /// <summary>Refresca los deslizadores con el volumen vigente al abrir la pausa.</summary>
        private void SyncVolumeControls()
        {
            if (musicVolumeSlider != null)
            {
                float music = PhoneUIController.GetSavedMusicVolume();
                musicVolumeSlider.SetValueWithoutNotify(music);
                if (musicVolumeLabel != null)
                    musicVolumeLabel.text = $"Música: {Mathf.RoundToInt(music * 100f)}%";
            }
            if (radioVolumeSlider != null)
            {
                float radio = PhoneUIController.GetSavedRadioVolume();
                radioVolumeSlider.SetValueWithoutNotify(radio);
                if (radioVolumeLabel != null)
                    radioVolumeLabel.text = $"Radio: {Mathf.RoundToInt(radio * 100f)}%";
            }
        }

        private void TogglePause()
        {
            if (isPaused) Resume();
            else Pause();
        }

        private static void CloseBlockingModalsBeforePause()
        {
            if (CookStationUI.Instance != null && CookStationUI.IsVisible)
                CookStationUI.Instance.Close();
            if (InventoryUI.Instance != null && InventoryUI.Instance.IsOpen())
                InventoryUI.Instance.Close();
            if (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode)
                Building.BuildManager.Instance.SetBuildMode(false);
            else if (VillaDelChef.UI.BuildUI.Instance != null && VillaDelChef.UI.BuildUI.Instance.panelRoot != null && VillaDelChef.UI.BuildUI.Instance.panelRoot.activeSelf)
                VillaDelChef.UI.BuildUI.Instance.panelRoot.SetActive(false);
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
                PhoneUIController.Instance.ForceClosePhone();
        }

        private void Pause()
        {
            if (isPaused) return;
            CloseBlockingModalsBeforePause();
            isPaused = true;
            Time.timeScale = 0f;
            // La radio ignora el listener y recibe la pausa también por separado.
            var radio = Phone.CustomRadioManager.Instance;
            if (radio != null) radio.SetMenuPaused(true);
            Managers.AudioManager.MenuPaused = true;
            var audio = Managers.AudioManager.ExistingInstance;
            if (audio != null)
            {
                audio.PauseMusic();   // F9
                audio.PauseSFX();     // F2: los efectos ya lanzados también se detienen
            }
            if (modalRoot != null) modalRoot.SetActive(true);
            if (touchSettingsModalRoot != null) touchSettingsModalRoot.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(false);
            SyncVolumeControls();
            UIInputFocusGuard.EnsureModalSelection(modalRoot);
        }

        private void ReleasePause()
        {
            if (!isPaused) return;
            isPaused = false;
            Time.timeScale = 1f;
            // F9/F2: se reanuda con el contrato del AudioManager (que respeta la radio
            // activa y el segundo plano). Si la app está en background no suena nada.
            Managers.AudioManager.MenuPaused = false;
            var radio = Phone.CustomRadioManager.Instance;
            if (radio != null) radio.SetMenuPaused(false);
            var audio = Managers.AudioManager.ExistingInstance;
            if (audio != null)
            {
                audio.ResumeMusic();  // F9
                audio.ResumeSFX();    // F2
            }
        }

        private void Resume()
        {
            if (!isPaused) return;
            ReleasePause();
            if (modalRoot != null) modalRoot.SetActive(false);
            if (touchSettingsModalRoot != null) touchSettingsModalRoot.SetActive(false);
            if (pauseButton != null)
                pauseButton.SetActive(PhoneUIController.Instance == null || !PhoneUIController.Instance.BlocksWorldInput);
        }

        private bool leaveWithoutSaving;

        private void ShowSubtitle(string message)
        {
            var subtitleTransform = modalRoot != null ? modalRoot.transform.Find("PauseModal/InnerParchment/Subtitle") : null;
            var subtitleText = subtitleTransform != null ? subtitleTransform.GetComponent<Text>() : null;
            if (subtitleText != null) subtitleText.text = message;
        }

        private void SaveAndReturnToMenu()
        {
            if (isReturningToMenu) return;
            isReturningToMenu = true;
            if (saveMenuButton != null) saveMenuButton.interactable = false;

            bool saved = true;
            try
            {
                // Sin partida o en pleno VS no hay nada que guardar: eso no es un fallo.
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null)
                    saved = saveManagerRef.SaveGame() || saveManagerRef.CurrentSave == null ||
                        Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive;
            }
            catch (System.Exception ex)
            {
                Debug.LogException(ex, this);
                saved = false;
            }

            if (!VillaDelChef.Core.SceneAvailability.CanLoad(MainMenuSceneName))
            {
                Debug.LogError($"[PauseMenuUI] Scene '{MainMenuSceneName}' is unavailable. Check Build Settings.", this);
                isReturningToMenu = false;
                if (saveMenuButton != null) saveMenuButton.interactable = true;
                ShowSubtitle("No se pudo volver al menú (escena no disponible).");
                return;
            }

            if (!saved && !leaveWithoutSaving)
            {
                // Avisar antes de perder lo jugado; el segundo toque sale igual.
                leaveWithoutSaving = true;
                isReturningToMenu = false;
                if (saveMenuButton != null) saveMenuButton.interactable = true;
                ShowSubtitle("No se pudo guardar. Revisa el espacio libre, o toca otra vez para salir sin guardar.");
                return;
            }
            leaveWithoutSaving = false;

            var radio = Phone.CustomRadioManager.Instance;
            if (radio != null) radio.StopRadio();

            EscapeRouter.ClearBackStack();
            UIInputFocusGuard.ReleaseTextFocus();
            Managers.DayStatsTracker.DetachOperatingManager();

            ReleasePause();
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuSceneName);
        }

        private void ToggleFullscreen()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
                // Use currentResolution (display the window is on) instead of Display.main
                // to avoid wrong resolution on multi-monitor setups and editor quirks.
                Resolution native = Screen.currentResolution;
                if (native.width > 0 && native.height > 0)
                    Screen.SetResolution(native.width, native.height, FullScreenMode.FullScreenWindow);
                else
                    Screen.fullScreenMode = FullScreenMode.FullScreenWindow;
            }
            else
            {
                Screen.fullScreenMode = FullScreenMode.Windowed;
                Screen.SetResolution(1280, 720, false);
            }

            if (fullscreenLabel != null) fullscreenLabel.text = FullscreenButtonText();
        }

        private void QuitGame()
        {
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.SaveBeforeQuit();
            ReleasePause();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
