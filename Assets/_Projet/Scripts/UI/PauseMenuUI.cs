using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Menú de pausa mínimo para la escena de gameplay (UAT-007).
    /// Se autoinstala en 02_Restaurant para no depender de editar la escena ni el bootstrap,
    /// que pueden estar siendo modificados por otros agentes.
    /// </summary>
    public class PauseMenuUI : MonoBehaviour
    {
        private const string RestaurantSceneName = "02_Restaurant";

        private static PauseMenuUI instance;

        private Canvas canvas;
        private GameObject pauseButton;
        private GameObject modalRoot;
        private Text fullscreenLabel;
        private bool isPaused;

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
            if (!scene.IsValid() || scene.name != RestaurantSceneName) return;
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
            if (isPaused) Time.timeScale = 1f;
        }

        private void Update()
        {
            // Atajo de escritorio para recuperar la ventana incluso si la pausa está cerrada.
            if ((Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt)) &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
            {
                ToggleFullscreen();
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                // Si la cocina está abierta, CookStationUI consume Escape para cerrarse.
                // La pausa se abre en la siguiente pulsación, sin superponer ambos paneles.
                if (!isPaused && IsKitchenPanelOpen()) return;
                TogglePause();
            }
        }

        private static bool IsKitchenPanelOpen()
        {
            CookStationUI kitchen = CookStationUI.Instance;
            return kitchen != null && kitchen.panelRoot != null && kitchen.panelRoot.activeSelf;
        }

        private static void EnsureEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null) return;
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        private void BuildUI()
        {
            var canvasObj = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(transform, false);
            canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite woodPanelSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_panel_kitchen_menu");
            Sprite parchmentSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_panel_parchment");
            Sprite btnPrimarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            Sprite btnSecondarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            Sprite btnDangerSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice");
            Sprite btnSuccessSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice");

            // Botón visible para táctil/ratón posicionado a la izquierda del reloj para no estorbar la hora (UAT-007)
            // El reloj responsive comienza en x = ancho - 12 - 205. El botón debe
            // terminar antes de ese borde para no invadir la hora en 1920x1080.
            pauseButton = CreateButton(canvasObj.transform, "PauseButton", "PAUSA", new Vector2(1f, 1f),
                new Vector2(-225f, -16f), new Vector2(104f, 44f), btnSecondarySprite, new Color(0.20f, 0.16f, 0.12f, 0.88f),
                TogglePause, 16);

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
            cardRect.sizeDelta = new Vector2(580f, 540f);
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
            CreateLayoutButton(content.transform, "SaveMenuButton", "💾  Guardar y volver al menú", btnPrimarySprite, new Color(0.85f, 0.52f, 0.16f), SaveAndReturnToMenu);
            fullscreenLabel = CreateLayoutButton(content.transform, "FullscreenButton", FullscreenButtonText(), btnSecondarySprite, new Color(0.42f, 0.33f, 0.22f), ToggleFullscreen);
            CreateLayoutButton(content.transform, "QuitButton", "🚪  Guardar y salir", btnDangerSprite, new Color(0.70f, 0.24f, 0.20f), QuitGame);

            modalRoot.SetActive(false);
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

            var text = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, Color.white);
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
            element.preferredHeight = 56f;
            element.minHeight = 56f;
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

            Text text = CreateText(go.transform, "Label", label, 20, TextAnchor.MiddleCenter, Color.white);
            var textRect = text.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 2f);
            textRect.offsetMax = new Vector2(-8f, -2f);
            return text;
        }

        private void TogglePause()
        {
            if (isPaused) Resume();
            else Pause();
        }

        private void Pause()
        {
            if (isPaused) return;
            isPaused = true;
            Time.timeScale = 0f;
            if (modalRoot != null) modalRoot.SetActive(true);
            if (pauseButton != null) pauseButton.SetActive(false);
        }

        private void Resume()
        {
            if (!isPaused) return;
            isPaused = false;
            Time.timeScale = 1f;
            if (modalRoot != null) modalRoot.SetActive(false);
            if (pauseButton != null) pauseButton.SetActive(true);
        }

        private void SaveAndReturnToMenu()
        {
            SaveManager.Instance?.SaveGame();
            Time.timeScale = 1f;
            isPaused = false;
            SceneManager.LoadScene("01_MainMenu");
        }

        private void ToggleFullscreen()
        {
            if (Screen.fullScreenMode == FullScreenMode.Windowed)
            {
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
            SaveManager.Instance?.SaveGame();
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
