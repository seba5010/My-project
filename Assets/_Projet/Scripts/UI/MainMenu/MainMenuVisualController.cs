using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Controlador de presentación visual para el Living Main Menu (Fase 7.UI).
    /// Desacopla la animación, el prompt "Toca para comenzar", las transiciones
    /// de paneles y el ajuste del fondo de la lógica de MainMenuController.
    /// </summary>
    public class MainMenuVisualController : MonoBehaviour
    {
        [Header("Background & Aspect")]
        public Image villaBackgroundImage;
        public AspectRatioFitter backgroundAspectFitter;

        [Header("Start Prompt (Toca para Comenzar)")]
        public GameObject startPromptRoot;
        public CanvasGroup startPromptCanvasGroup;
        public Button startPromptButton;
        public bool showStartPromptInitially = false;

        [Header("Menu Panels")]
        public RectTransform menuButtonsPanel;
        public CanvasGroup menuButtonsCanvasGroup;

        [Header("Transition Overlay")]
        public Image transitionOverlay;
        public float fadeDuration = 0.25f;

        private Coroutine pulseCoroutine;
        private Coroutine initialFadeCoroutine;
        private Coroutine panelTransitionCoroutine;
        private bool isMenuRevealed = false;
        private bool started;
        private RectTransform locationRibbon;
        private Text locationLabel;

        public bool IsMenuRevealed => isMenuRevealed;

        private void Awake()
        {
            SetupBackgroundAspectFitter();
            SetupTransitionOverlay();
        }

        private void Start()
        {
            started = true;
            if (GetComponent<MainMenuJuiceController>() == null)
            {
                gameObject.AddComponent<MainMenuJuiceController>();
            }

            if (startPromptButton != null)
            {
                startPromptButton.onClick.AddListener(OnStartPromptPressed);
            }

            // The scene enables the "Toca para comenzar" prompt. Keep the menu hidden
            // until that prompt is pressed; fall back to an immediate reveal only when
            // the prompt is not wired, so the player can never get stuck on a blank screen.
            if (showStartPromptInitially && startPromptRoot != null && startPromptButton != null)
            {
                ShowStartPrompt();
            }
            else
            {
                RevealMenuInstantly();
            }
            EnsureInnerParchment();
        }

        private void EnsureInnerParchment()
        {
            if (menuButtonsPanel == null) return;
            Transform inner = menuButtonsPanel.Find("InnerParchment");
            if (inner == null)
            {
                GameObject pGO = new GameObject("InnerParchment", typeof(RectTransform), typeof(Image));
                pGO.transform.SetParent(menuButtonsPanel, false);
                pGO.transform.SetAsFirstSibling();
                inner = pGO.transform;
            }
            RectTransform rt = inner.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(16f, 16f);
            rt.offsetMax = new Vector2(-16f, -16f);
            Image img = inner.GetComponent<Image>();
            if (img != null)
            {
                img.sprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
                img.type = Image.Type.Sliced;
                img.color = new Color(1f, 0.98f, 0.94f, 0.92f);
                img.raycastTarget = false;
            }
        }

        private void SetupBackgroundAspectFitter()
        {
            if (villaBackgroundImage != null)
            {
                if (backgroundAspectFitter == null)
                {
                    backgroundAspectFitter = villaBackgroundImage.GetComponent<AspectRatioFitter>();
                    if (backgroundAspectFitter == null)
                    {
                        backgroundAspectFitter = villaBackgroundImage.gameObject.AddComponent<AspectRatioFitter>();
                    }
                }

                if (villaBackgroundImage.sprite != null)
                {
                    float ratio = (float)villaBackgroundImage.sprite.rect.width / Mathf.Max(villaBackgroundImage.sprite.rect.height, 1f);
                    backgroundAspectFitter.aspectRatio = ratio;
                    backgroundAspectFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                }
            }
        }

        private void SetupTransitionOverlay()
        {
            if (transitionOverlay != null)
            {
                transitionOverlay.color = new Color(0.071f, 0.035f, 0.016f, 1.0f); // #120904
                initialFadeCoroutine = StartCoroutine(FadeFromBlackRoutine());
            }
        }

        public void ShowStartPrompt()
        {
            isMenuRevealed = false;
            if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
            panelTransitionCoroutine = null;
            if (startPromptCanvasGroup != null)
            {
                startPromptCanvasGroup.interactable = true;
                startPromptCanvasGroup.blocksRaycasts = true;
            }
            if (startPromptRoot != null) startPromptRoot.SetActive(true);
            if (menuButtonsPanel != null) menuButtonsPanel.gameObject.SetActive(false);

            if (startPromptCanvasGroup == null && startPromptRoot != null)
            {
                startPromptCanvasGroup = startPromptRoot.GetComponent<CanvasGroup>();
                if (startPromptCanvasGroup == null) startPromptCanvasGroup = startPromptRoot.AddComponent<CanvasGroup>();
            }

            if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
            pulseCoroutine = StartCoroutine(StartPromptPulseRoutine());

            // Gamepad/keyboard: give the prompt focus so "Submit" works without a mouse.
            if (startPromptButton != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(startPromptButton.gameObject);
        }

        private IEnumerator StartPromptPulseRoutine()
        {
            float period = UIDesignTheme.StartPromptPulsePeriod;
            Transform rootTransform = startPromptRoot != null ? startPromptRoot.transform : null;

            while (!isMenuRevealed)
            {
                float t = (Mathf.Sin(Time.unscaledTime * (Mathf.PI * 2f / period)) + 1f) * 0.5f;

                if (startPromptCanvasGroup != null)
                {
                    startPromptCanvasGroup.alpha = Mathf.Lerp(0.70f, 1.0f, t);
                }

                if (rootTransform != null)
                {
                    float s = Mathf.Lerp(1.00f, 1.03f, t);
                    rootTransform.localScale = new Vector3(s, s, 1.0f);
                }

                yield return null;
            }

            if (rootTransform != null) rootTransform.localScale = Vector3.one;
        }

        public void OnStartPromptPressed()
        {
            if (isMenuRevealed) return;
            isMenuRevealed = true;
            if (startPromptCanvasGroup != null)
            {
                startPromptCanvasGroup.interactable = false;
                startPromptCanvasGroup.blocksRaycasts = false;
            }

            if (pulseCoroutine != null)
            {
                StopCoroutine(pulseCoroutine);
                pulseCoroutine = null;
            }

            if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
            panelTransitionCoroutine = StartCoroutine(RevealMenuRoutine());
        }

        private IEnumerator RevealMenuRoutine()
        {
            float duration = UIDesignTheme.PanelOpenDuration;
            float elapsed = 0f;

            // Desvanecer prompt
            if (startPromptCanvasGroup != null)
            {
                while (elapsed < duration * 0.5f)
                {
                    elapsed += Time.unscaledDeltaTime;
                    startPromptCanvasGroup.alpha = Mathf.Lerp(1f, 0f, elapsed / (duration * 0.5f));
                    yield return null;
                }
                startPromptCanvasGroup.alpha = 0f;
            }

            if (startPromptRoot != null) startPromptRoot.SetActive(false);

            // Aparecer panel principal con escala y alpha suaves
            if (menuButtonsPanel != null)
            {
                menuButtonsPanel.gameObject.SetActive(true);

                if (menuButtonsCanvasGroup == null)
                {
                    menuButtonsCanvasGroup = menuButtonsPanel.GetComponent<CanvasGroup>();
                    if (menuButtonsCanvasGroup == null) menuButtonsCanvasGroup = menuButtonsPanel.gameObject.AddComponent<CanvasGroup>();
                }

                menuButtonsCanvasGroup.alpha = 0f;
                menuButtonsCanvasGroup.interactable = false;
                menuButtonsCanvasGroup.blocksRaycasts = false;
                menuButtonsPanel.localScale = Vector3.one * (MenuFitScale() * 0.96f);

                elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, duration)));
                    menuButtonsCanvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);
                    float scale = Mathf.Lerp(0.96f, 1.0f, progress);
                    menuButtonsPanel.localScale = Vector3.one * (MenuFitScale() * scale);
                    yield return null;
                }

                menuButtonsCanvasGroup.alpha = 1f;
                menuButtonsCanvasGroup.interactable = true;
                menuButtonsCanvasGroup.blocksRaycasts = true;
                menuButtonsPanel.localScale = Vector3.one * MenuFitScale();
            }
            panelTransitionCoroutine = null;
            SelectDefaultMenuButton();
        }

        public void RevealMenuInstantly()
        {
            isMenuRevealed = true;
            if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
            if (panelTransitionCoroutine != null) StopCoroutine(panelTransitionCoroutine);
            pulseCoroutine = null;
            panelTransitionCoroutine = null;
            if (startPromptRoot != null) startPromptRoot.SetActive(false);
            if (menuButtonsPanel != null)
            {
                menuButtonsPanel.gameObject.SetActive(true);
                menuButtonsPanel.localScale = Vector3.one * MenuFitScale();
                if (menuButtonsCanvasGroup != null)
                {
                    menuButtonsCanvasGroup.alpha = 1f;
                    menuButtonsCanvasGroup.interactable = true;
                    menuButtonsCanvasGroup.blocksRaycasts = true;
                }
            }
            SelectDefaultMenuButton();
        }

        private void SelectDefaultMenuButton()
        {
            if (menuButtonsPanel == null || EventSystem.current == null) return;
            Button fallback = null;
            Button[] buttons = menuButtonsPanel.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Button btn = buttons[i];
                if (btn == null || !btn.gameObject.activeInHierarchy || !btn.IsInteractable()) continue;
                string n = btn.name;
                if (n.IndexOf("Continue", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    EventSystem.current.SetSelectedGameObject(btn.gameObject);
                    return;
                }
                if (n.IndexOf("Play", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    fallback = btn;
                if (fallback == null) fallback = btn;
            }
            if (fallback != null) EventSystem.current.SetSelectedGameObject(fallback.gameObject);
        }

        private float MenuFitScale()
        {
            if (menuButtonsPanel == null) return 1f;
            var parent = menuButtonsPanel.parent as RectTransform;
            if (parent == null) return 1f;
            if (Screen.height > Screen.width)
                return Mathf.Min(Mathf.Max(1f, parent.rect.width - 48f) * 0.8f / Mathf.Max(1f, menuButtonsPanel.rect.width),
                    Mathf.Max(1f, parent.rect.height - 48f) * 0.6f / Mathf.Max(1f, menuButtonsPanel.rect.height));
            return Mathf.Min(1f, Mathf.Max(1f, parent.rect.width - 48f) / Mathf.Max(1f, menuButtonsPanel.rect.width),
                Mathf.Max(1f, parent.rect.height - 48f) / Mathf.Max(1f, menuButtonsPanel.rect.height));
        }

        private void OnEnable()
        {
            if (!started) return;
            if (isMenuRevealed) RevealMenuInstantly();
            else ShowStartPrompt();
        }

        private void LateUpdate()
        {
            UpdateLocationRibbon();
            if (menuButtonsPanel == null || !menuButtonsPanel.gameObject.activeInHierarchy) return;
            if (panelTransitionCoroutine == null) menuButtonsPanel.localScale = Vector3.one * MenuFitScale();
            MainMenuController.ClampPanelToParent(menuButtonsPanel, 24f, 100f);
        }

        private void UpdateLocationRibbon()
        {
            if (locationRibbon == null)
            {
                Transform parent = menuButtonsPanel != null ? menuButtonsPanel.parent : transform;
                GameObject ribbon = new GameObject("MenuLocationRibbon", typeof(RectTransform), typeof(Image));
                ribbon.transform.SetParent(parent, false);
                locationRibbon = ribbon.GetComponent<RectTransform>();
                locationRibbon.anchorMin = locationRibbon.anchorMax = new Vector2(0.5f, 0f);
                locationRibbon.pivot = new Vector2(0.5f, 0f);
                Image background = ribbon.GetComponent<Image>();
                background.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;
                if (background.sprite == null) background.color = UIDesignTheme.ColorWoodBase;
                GameObject label = new GameObject("Location", typeof(RectTransform), typeof(Text));
                label.transform.SetParent(ribbon.transform, false);
                locationLabel = label.GetComponent<Text>();
                locationLabel.font = UIFontHelper.GetCozyFont();
                locationLabel.text = "Plaza Gabriela Mistral · Vicuña";
                locationLabel.color = UIDesignTheme.ColorTextDark;
                locationLabel.alignment = TextAnchor.MiddleCenter;
                locationLabel.raycastTarget = false;
                locationLabel.rectTransform.anchorMin = Vector2.zero;
                locationLabel.rectTransform.anchorMax = Vector2.one;
                locationLabel.rectTransform.offsetMin = new Vector2(16, 6);
                locationLabel.rectTransform.offsetMax = new Vector2(-16, -6);
            }
            // El aviso de inicio ocupa ese lugar; la cinta aparece junto con el menú.
            locationRibbon.gameObject.SetActive(isMenuRevealed);
            locationRibbon.sizeDelta = new Vector2(400f, 38f);
            locationRibbon.anchoredPosition = new Vector2(0f, 24f);
            if (locationLabel != null)
            {
                locationLabel.fontSize = 18;
                locationLabel.text = "Plaza Gabriela Mistral · Vicuña";
            }
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            pulseCoroutine = null;
            panelTransitionCoroutine = null;
            initialFadeCoroutine = null;
            if (transitionOverlay != null)
            {
                transitionOverlay.raycastTarget = false;
                transitionOverlay.gameObject.SetActive(false);
            }
        }

        public IEnumerator FadeToBlackRoutine()
        {
            if (transitionOverlay == null) yield break;

            if (initialFadeCoroutine != null) StopCoroutine(initialFadeCoroutine);
            initialFadeCoroutine = null;
            transitionOverlay.gameObject.SetActive(true);
            transitionOverlay.transform.SetAsLastSibling();
            transitionOverlay.raycastTarget = true;
            float elapsed = 0f;
            Color c = transitionOverlay.color;
            float startAlpha = c.a;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(startAlpha, 1f, Mathf.SmoothStep(0f, 1f,
                    Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeDuration))));
                transitionOverlay.color = c;
                yield return null;
            }

            c.a = 1f;
            transitionOverlay.color = c;
        }

        public IEnumerator FadeFromBlackRoutine()
        {
            if (transitionOverlay == null) yield break;

            float elapsed = 0f;
            Color c = transitionOverlay.color;
            c.a = 1f;
            transitionOverlay.color = c;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(1f, 0f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeDuration)));
                transitionOverlay.color = c;
                yield return null;
            }

            c.a = 0f;
            transitionOverlay.color = c;
            transitionOverlay.raycastTarget = false;
            transitionOverlay.gameObject.SetActive(false);
            initialFadeCoroutine = null;
        }
    }
}
