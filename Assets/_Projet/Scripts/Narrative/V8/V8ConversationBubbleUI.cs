// Villa del Chef V8 — burbuja de conversación responsable.
// Una sola línea visible a la vez, texto oscuro sobre superficie clara,
// botones grandes y panel inferior responsive con respeto de safe area.
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.Narrative.V8
{
    public sealed class V8ConversationBubbleUI : MonoBehaviour
    {
        public static V8ConversationBubbleUI Instance { get; private set; }

        private static readonly Color PanelColor = new Color(0.976f, 0.945f, 0.855f, 0.98f);
        private static readonly Color BorderColor = new Color(0.23f, 0.14f, 0.08f, 1f);
        private static readonly Color TextDark = new Color(0.16f, 0.10f, 0.06f, 1f);
        private static readonly Color SpeakerColor = new Color(0.34f, 0.20f, 0.10f, 1f);
        private static readonly Color MutedColor = new Color(0.40f, 0.31f, 0.22f, 1f);
        private static readonly Color NextColor = new Color(0.82f, 0.90f, 0.72f, 1f);
        private static readonly Color SkipColor = new Color(0.94f, 0.84f, 0.62f, 1f);
        private static readonly Color CloseColor = new Color(0.93f, 0.75f, 0.68f, 1f);

        private bool _built;
        private RectTransform _safeRoot;
        private RectTransform _panel;
        private GameObject _portraitFrame;
        private Image _background;
        private Image _portrait;
        private Text _speaker;
        private Text _body;
        private Text _progress;
        private Button _nextButton;
        private Button _skipButton;
        private Button _closeButton;
        private CanvasGroup _panelGroup;
        private int _lastScreenWidth;
        private int _lastScreenHeight;

        public GameObject PanelRoot => _panel != null ? _panel.gameObject : null;
        public Image BackgroundImage => _background;
        public Image PortraitImage => _portrait;
        public Text SpeakerText => _speaker;
        public Text BodyText => _body;
        public Text ProgressText => _progress;
        public Button NextButton => _nextButton;
        public Button SkipButton => _skipButton;
        public Button CloseButton => _closeButton;
        public bool IsShowing { get; private set; }
        public bool AdvanceRequested { get; private set; }
        public bool CancelRequested { get; private set; }
        public int CurrentLineIndex { get; private set; }
        public int CurrentLineCount { get; private set; }

        public static V8ConversationBubbleUI EnsureInstalled(Transform parent = null)
        {
            if (Instance != null) return Instance;
            var existing = Object.FindAnyObjectByType<V8ConversationBubbleUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.BuildIfNeeded();
                return existing;
            }

            var go = new GameObject("[V8ConversationBubbleUI]");
            if (parent != null) go.transform.SetParent(parent, false);
            var ui = go.AddComponent<V8ConversationBubbleUI>();
            ui.BuildIfNeeded();
            return ui;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildIfNeeded();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            ApplyResponsiveWidth();
        }

        private void Update()
        {
            if (Screen.width == _lastScreenWidth && Screen.height == _lastScreenHeight) return;
            _lastScreenWidth = Screen.width;
            _lastScreenHeight = Screen.height;
            ApplyResponsiveWidth();
        }

        public void BuildIfNeeded()
        {
            if (_built) return;
            _built = true;
            Build();
        }

        public void BeginSequence()
        {
            BuildIfNeeded();
            CancelRequested = false;
            AdvanceRequested = false;
            IsShowing = false;
            CurrentLineIndex = 0;
            CurrentLineCount = 0;
            if (_panel != null) _panel.gameObject.SetActive(false);
        }

        public void ShowLine(string speakerName, string text, Sprite portrait,
            int lineIndex, int lineCount)
        {
            // Defensa en profundidad: Bloquear cualquier despliegue no solicitado de controles modales
            // si el coordinador de conversaciones no existe o no tiene un diálogo explícito activo solicitado por el jugador.
            var coordinator = V8ConversationCoordinator.GetExistingInstance();
            if (coordinator == null || !coordinator.HasActiveExplicitDialogue)
            {
                return;
            }

            BuildIfNeeded();
            if (_panel == null) return;

            CurrentLineIndex = Mathf.Max(1, lineIndex);
            CurrentLineCount = Mathf.Max(1, lineCount);
            AdvanceRequested = false;
            IsShowing = true;

            _panel.gameObject.SetActive(true);
            _panel.SetAsLastSibling();
            if (_speaker != null) _speaker.text = string.IsNullOrWhiteSpace(speakerName) ? "Comensal" : speakerName;
            if (_body != null) _body.text = text ?? string.Empty;
            if (_progress != null)
                _progress.text = CurrentLineCount > 1 ? CurrentLineIndex + "/" + CurrentLineCount : string.Empty;

            bool hasPortrait = portrait != null;
            if (_portraitFrame != null) _portraitFrame.SetActive(hasPortrait);
            if (_portrait != null)
            {
                _portrait.sprite = portrait;
                _portrait.enabled = hasPortrait;
            }

            if (_nextButton != null)
                _nextButton.gameObject.SetActive(CurrentLineIndex < CurrentLineCount || CurrentLineCount <= 1);
            if (_panelGroup != null)
            {
                _panelGroup.alpha = 1f;
                _panelGroup.interactable = true;
                _panelGroup.blocksRaycasts = true;
            }
            ApplyResponsiveWidth();
        }

        public void Hide()
        {
            IsShowing = false;
            AdvanceRequested = false;
            if (_panel != null) _panel.gameObject.SetActive(false);
        }

        private void Build()
        {
            if (GetComponent<Canvas>() == null)
            {
                var canvas = gameObject.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 3200;
            }
            if (GetComponent<CanvasScaler>() == null)
            {
                var scaler = gameObject.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }
            if (GetComponent<GraphicRaycaster>() == null)
                gameObject.AddComponent<GraphicRaycaster>();

            EnsureEventSystem();

            _safeRoot = NewRect("SafeArea", transform);
            Stretch(_safeRoot);
            if (_safeRoot.GetComponent<SafeAreaFitter>() == null)
                _safeRoot.gameObject.AddComponent<SafeAreaFitter>();

            _panel = NewRect("DialoguePanel", _safeRoot);
            _panel.anchorMin = new Vector2(0.5f, 0f);
            _panel.anchorMax = new Vector2(0.5f, 0f);
            _panel.pivot = new Vector2(0.5f, 0f);
            _panel.sizeDelta = new Vector2(920f, 200f);
            _panel.anchoredPosition = new Vector2(0f, 150f);

            _background = _panel.gameObject.AddComponent<Image>();
            _background.color = PanelColor;
            _background.raycastTarget = true;
            var outline = _panel.gameObject.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(2f, -2f);
            outline.useGraphicAlpha = false;
            _panelGroup = _panel.gameObject.AddComponent<CanvasGroup>();
            _panelGroup.alpha = 1f;
            _panelGroup.interactable = true;
            _panelGroup.blocksRaycasts = true;

            var portraitFrameImage = NewImage("PortraitFrame", _panel, new Color(1f, 0.985f, 0.92f, 1f));
            _portraitFrame = portraitFrameImage.gameObject;
            RectTransform portraitFrameRect = portraitFrameImage.rectTransform;
            portraitFrameRect.anchorMin = new Vector2(0f, 1f);
            portraitFrameRect.anchorMax = new Vector2(0f, 1f);
            portraitFrameRect.pivot = new Vector2(0f, 1f);
            portraitFrameRect.anchoredPosition = new Vector2(18f, -18f);
            portraitFrameRect.sizeDelta = new Vector2(64f, 64f);
            var portraitFrameOutline = _portraitFrame.AddComponent<Outline>();
            portraitFrameOutline.effectColor = BorderColor;
            portraitFrameOutline.effectDistance = new Vector2(1f, -1f);

            _portrait = NewImage("Portrait", _portraitFrame.transform, Color.white);
            RectTransform portraitRect = _portrait.rectTransform;
            portraitRect.anchorMin = Vector2.zero;
            portraitRect.anchorMax = Vector2.one;
            portraitRect.offsetMin = new Vector2(3f, 3f);
            portraitRect.offsetMax = new Vector2(-3f, -3f);
            _portrait.preserveAspect = true;
            _portrait.raycastTarget = false;

            _speaker = NewText("Speaker", _panel, 24, SpeakerColor, TextAnchor.MiddleLeft, true);
            RectTransform speakerRect = _speaker.rectTransform;
            speakerRect.anchorMin = new Vector2(0f, 1f);
            speakerRect.anchorMax = new Vector2(0f, 1f);
            speakerRect.pivot = new Vector2(0f, 1f);
            speakerRect.anchoredPosition = new Vector2(94f, -16f);
            speakerRect.sizeDelta = new Vector2(520f, 30f);

            _progress = NewText("Progress", _panel, 16, MutedColor, TextAnchor.MiddleRight, false);
            RectTransform progressRect = _progress.rectTransform;
            progressRect.anchorMin = new Vector2(1f, 1f);
            progressRect.anchorMax = new Vector2(1f, 1f);
            progressRect.pivot = new Vector2(1f, 1f);
            progressRect.anchoredPosition = new Vector2(-18f, -20f);
            progressRect.sizeDelta = new Vector2(100f, 24f);

            _body = NewText("Body", _panel, 22, TextDark, TextAnchor.UpperLeft, false);
            RectTransform bodyRect = _body.rectTransform;
            bodyRect.anchorMin = Vector2.zero;
            bodyRect.anchorMax = Vector2.one;
            bodyRect.offsetMin = new Vector2(94f, 64f);
            bodyRect.offsetMax = new Vector2(-18f, -58f);
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.verticalOverflow = VerticalWrapMode.Truncate;
            _body.lineSpacing = 1.05f;

            _nextButton = NewButton("NextButton", _panel, "Siguiente", NextColor, new Vector2(-18f, 14f), new Vector2(136f, 38f));
            _nextButton.onClick.AddListener(OnNext);
            _skipButton = NewButton("SkipButton", _panel, "Omitir", SkipColor, new Vector2(-164f, 14f), new Vector2(110f, 38f));
            _skipButton.onClick.AddListener(OnSkip);
            _closeButton = NewButton("CloseButton", _panel, "Cerrar", CloseColor, new Vector2(-284f, 14f), new Vector2(96f, 38f));
            _closeButton.onClick.AddListener(OnClose);

            _panel.gameObject.SetActive(false);
        }

        private void OnNext()
        {
            if (!IsShowing) return;
            AdvanceRequested = true;
        }

        private void OnSkip()
        {
            CancelRequested = true;
            AdvanceRequested = true;
        }

        private void OnClose()
        {
            CancelRequested = true;
            AdvanceRequested = true;
        }

        private void ApplyResponsiveWidth()
        {
            if (_panel == null) return;
            float width = 920f;
            if (_safeRoot != null && _safeRoot.rect.width > 1f)
                width = Mathf.Clamp(_safeRoot.rect.width - 32f, 320f, 920f);
            _panel.sizeDelta = new Vector2(width, 200f);
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            if (Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null) return;
            var eventSystem = new GameObject("[V8EventSystem]");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        private static Image NewImage(string name, Transform parent, Color color)
        {
            RectTransform rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text NewText(string name, Transform parent, int fontSize, Color color,
            TextAnchor alignment, bool bold)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(text, fontSize, color, false);
            text.alignment = alignment;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            text.supportRichText = false;
            return text;
        }

        private static Button NewButton(string name, Transform parent, string label, Color background,
            Vector2 anchoredPosition, Vector2 size)
        {
            RectTransform rect = NewRect(name, parent);
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = rect.gameObject.AddComponent<Image>();
            image.color = background;
            image.raycastTarget = true;
            var outline = rect.gameObject.AddComponent<Outline>();
            outline.effectColor = BorderColor;
            outline.effectDistance = new Vector2(1f, -1f);

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = background;
            colors.highlightedColor = Color.Lerp(background, Color.white, 0.22f);
            colors.pressedColor = Color.Lerp(background, BorderColor, 0.16f);
            colors.selectedColor = background;
            colors.disabledColor = new Color(background.r, background.g, background.b, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            Text text = NewText("Label", rect, 17, TextDark, TextAnchor.MiddleCenter, true);
            Stretch(text.rectTransform);
            text.text = label;
            return button;
        }
    }
}
