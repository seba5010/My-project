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
        private Slider musicVolumeSlider;
        private Slider radioVolumeSlider;
        private Slider generalVolumeSlider;
        private Text generalVolumeLabel;
        private Slider sfxVolumeSlider;
        private Text musicVolumeLabel;
        private Text radioVolumeLabel;
        private Text sfxVolumeLabel;
        private Image textScaleNormalImage;
        private Image textScaleLargeImage;
        private Image textScaleVeryLargeImage;
        private Text textScaleNormalText;
        private Text textScaleLargeText;
        private Text textScaleVeryLargeText;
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

            if (isPaused && !MisControlesUI.Abierta)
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

            // "MIS CONTROLES" va por encima de todo: Atrás la cancela.
            if (MisControlesUI.Abierta)
            {
                if (EscapeRouter.WasConsumedThisFrame) return false;
                if (!backPressed && !(escapePressedOverride ?? EscapeRouter.IsEscapePressedThisFrame())) return false;
                EscapeRouter.ConsumeEscape();
                MisControlesUI.Cerrar(false);
                return true;
            }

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
            cardRect.sizeDelta = new Vector2(580f, 700f);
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
            layout.spacing = MobileTouchControlsUI.IsMobilePlatform() ? 6f : 9f;
            layout.padding = new RectOffset(0, 0, 0, 0);

            CreateLayoutButton(content.transform, "ResumeButton", "▶  Reanudar", btnSuccessSprite, new Color(0.23f, 0.55f, 0.33f), TogglePause);
            Text saveMenuLabel = CreateLayoutButton(content.transform, "SaveMenuButton", "💾  Guardar y volver al menú", btnPrimarySprite, new Color(0.85f, 0.52f, 0.16f), SaveAndReturnToMenu);
            saveMenuButton = saveMenuLabel != null ? saveMenuLabel.GetComponentInParent<Button>() : null;

            // Audio accesible sin salir de la pausa (R28: fuentes >= 14).
            generalVolumeSlider = CreateVolumeRow(content.transform, "GeneralVolumeRow", "General",
                VillaDelChef.Managers.AudioManager.VolumenGeneral, VillaDelChef.Managers.AudioManager.FijarVolumenGeneral, out generalVolumeLabel);
            musicVolumeSlider = CreateVolumeRow(content.transform, "MusicVolumeRow", "Música",
                PhoneUIController.GetSavedMusicVolume(), PhoneUIController.SetMusicVolumeSetting, out musicVolumeLabel);
            radioVolumeSlider = CreateVolumeRow(content.transform, "RadioVolumeRow", "Radio",
                PhoneUIController.GetSavedRadioVolume(), PhoneUIController.SetRadioVolumeSetting, out radioVolumeLabel);
            sfxVolumeSlider = CreateVolumeRow(content.transform, "SfxVolumeRow", "Efectos",
                PhoneUIController.GetSavedSfxVolume(), PhoneUIController.SetSfxVolumeSetting, out sfxVolumeLabel);

            CreateTextScaleRow(content.transform);

            // CONDICIONAL: Ajustes de controles táctiles SOLO aparecen si el dispositivo es táctil o móvil
            if (MobileTouchControlsUI.IsMobilePlatform())
            {
                CreateLayoutButton(content.transform, "TouchSettingsButton", "CONTROLES", btnSecondarySprite, new Color(0.28f, 0.44f, 0.58f), OpenTouchSettingsModal);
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
            var menu = MisControlesUI.Abrir(() =>
            {
                if (!isPaused || modalRoot == null) return;
                modalRoot.SetActive(true);
                UIInputFocusGuard.EnsureModalSelection(modalRoot);
            });
            touchSettingsModalRoot = menu != null ? menu.gameObject : null;
            // La pausa se aparta mientras tanto, para ver los controles sobre el juego.
            if (menu != null && modalRoot != null) modalRoot.SetActive(false);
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

        private void CreateTextScaleRow(Transform parent)
        {
            var row = new GameObject("TextScaleRow", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(LayoutElement));
            row.transform.SetParent(parent, false);
            var rowLe = row.GetComponent<LayoutElement>();
            rowLe.minHeight = rowLe.preferredHeight = (MobileTouchControlsUI.IsMobilePlatform() ? 86f : 74f) * Mathf.Max(1f, UIFontHelper.GetTextScale());
            rowLe.flexibleWidth = 1f;
            var vlg = row.GetComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(0, 0, 0, 0);

            Text label = CreateText(row.transform, "Label", "Tamaño de letra e interfaz", 16, TextAnchor.MiddleLeft, new Color(0.28f, 0.16f, 0.08f));
            var labelLe = label.gameObject.AddComponent<LayoutElement>();
            labelLe.minHeight = labelLe.preferredHeight = 24f;
            labelLe.flexibleWidth = 1f;

            var buttons = new GameObject("Buttons", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
            buttons.transform.SetParent(row.transform, false);
            var buttonsLe = buttons.GetComponent<LayoutElement>();
            buttonsLe.minHeight = buttonsLe.preferredHeight = MobileTouchControlsUI.IsMobilePlatform() ? 48f : 40f;
            buttonsLe.flexibleWidth = 1f;
            var hlg = buttons.GetComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 8f;

            CreateTextScaleButton(buttons.transform, "BtnTextScale_Normal", "Normal", () => SetTextScaleMode(0));
            CreateTextScaleButton(buttons.transform, "BtnTextScale_Large", "Grande", () => SetTextScaleMode(1));
            CreateTextScaleButton(buttons.transform, "BtnTextScale_ExtraLarge", "Muy grande", () => SetTextScaleMode(2));
            RefreshTextScaleButtons();
        }

        private void CreateTextScaleButton(Transform parent, string name, string label, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            le.minHeight = MobileTouchControlsUI.IsMobilePlatform() ? 48f : 40f;
            le.preferredHeight = le.minHeight;

            var image = go.GetComponent<Image>();
            if (btnSecondarySprite != null)
            {
                image.sprite = btnSecondarySprite;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
            }
            else
            {
                image.color = new Color(0.42f, 0.33f, 0.22f, 1f);
            }

            var button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(onClick);
            UIFontHelper.SetupButton(button, 1.03f, 0.97f);

            Text text = CreateText(go.transform, "Label", label, 16, TextAnchor.MiddleCenter, Color.white);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(4f, 2f);
            textRect.offsetMax = new Vector2(-4f, -2f);

            if (name == "BtnTextScale_Normal") { textScaleNormalImage = image; textScaleNormalText = text; }
            else if (name == "BtnTextScale_Large") { textScaleLargeImage = image; textScaleLargeText = text; }
            else { textScaleVeryLargeImage = image; textScaleVeryLargeText = text; }
        }

        private void SetTextScaleMode(int mode)
        {
            if (mode == 2) UIFontHelper.SetVeryLargeTextEnabled(true);
            else UIFontHelper.SetLargeTextEnabled(mode == 1);
            RefreshTextScaleButtons();
        }

        private void RefreshTextScaleButtons()
        {
            bool veryLarge = UIFontHelper.IsVeryLargeTextEnabled();
            bool largeOnly = UIFontHelper.IsLargeTextEnabled() && !veryLarge;
            bool normal = !UIFontHelper.IsLargeTextEnabled();
            ApplyTextScaleButtonState(textScaleNormalImage, textScaleNormalText, normal, "Normal");
            ApplyTextScaleButtonState(textScaleLargeImage, textScaleLargeText, largeOnly, "Grande");
            ApplyTextScaleButtonState(textScaleVeryLargeImage, textScaleVeryLargeText, veryLarge, "Muy grande");
        }

        private void ApplyTextScaleButtonState(Image image, Text text, bool selected, string label)
        {
            if (image != null)
            {
                if (image.sprite != null)
                    image.color = selected ? new Color(0.68f, 0.96f, 0.72f, 1f) : new Color(0.92f, 0.88f, 0.82f, 1f);
                else
                    image.color = selected ? new Color(0.23f, 0.55f, 0.33f, 1f) : new Color(0.42f, 0.33f, 0.22f, 1f);
            }
            if (text != null)
            {
                text.text = (selected ? "✓ " : "") + label;
                text.color = image != null && image.sprite != null
                    ? (selected ? new Color(0.08f, 0.22f, 0.08f, 1f) : UIDesignTheme.TextOn(image.sprite))
                    : Color.white;
            }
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
            rowLe.minHeight = rowLe.preferredHeight = MobileTouchControlsUI.IsMobilePlatform() ? 48f : 44f;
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
            le.minHeight = le.preferredHeight = MobileTouchControlsUI.IsMobilePlatform() ? 48f : 32f;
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
            // Sin alto propio: el Slider estira la perilla a todo el alto de esta zona.
            handleArea.anchorMin = new Vector2(0f, 0.5f);
            handleArea.anchorMax = new Vector2(1f, 0.5f);
            handleArea.offsetMin = new Vector2(12f, 0f);
            handleArea.offsetMax = new Vector2(-12f, 0f);

            RectTransform handle = new GameObject("Handle", typeof(RectTransform)).GetComponent<RectTransform>();
            handle.SetParent(handleArea, false);
            handle.anchorMin = new Vector2(0f, 0.5f);
            handle.anchorMax = new Vector2(0f, 0.5f);
            handle.pivot = new Vector2(0.5f, 0.5f);
            handle.anchoredPosition = Vector2.zero;
            handle.sizeDelta = new Vector2(24f, 24f);
            Image handleImg = handle.gameObject.AddComponent<Image>();
            handleImg.color = new Color(0.96f, 0.92f, 0.82f, 1f);
            handleImg.raycastTarget = false;
            handleImg.sprite = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob");
            if (handleImg.sprite != null) handleImg.color = Color.white;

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
            if (generalVolumeSlider != null)
            {
                float general = VillaDelChef.Managers.AudioManager.VolumenGeneral;
                generalVolumeSlider.SetValueWithoutNotify(general);
                if (generalVolumeLabel != null)
                    generalVolumeLabel.text = $"General: {Mathf.RoundToInt(general * 100f)}%";
            }
            if (sfxVolumeSlider != null)
            {
                float sfx = PhoneUIController.GetSavedSfxVolume();
                sfxVolumeSlider.SetValueWithoutNotify(sfx);
                if (sfxVolumeLabel != null)
                    sfxVolumeLabel.text = $"Efectos: {Mathf.RoundToInt(sfx * 100f)}%";
            }
            RefreshTextScaleButtons();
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
            if (touchSettingsModalRoot != null) MisControlesUI.Cerrar(false);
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
            if (touchSettingsModalRoot != null) MisControlesUI.Cerrar(false);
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
                // Quien ya recibió su comida paga antes de guardar: su mesa no se restaura.
                Economy.RestaurantPayments.CobrarMesasServidas();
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
            Economy.RestaurantPayments.CobrarMesasServidas();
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
