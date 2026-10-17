using System.Collections;
using UnityEngine;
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
        public bool showStartPromptInitially = true;

        [Header("Menu Panels")]
        public RectTransform menuButtonsPanel;
        public CanvasGroup menuButtonsCanvasGroup;

        [Header("Transition Overlay")]
        public Image transitionOverlay;
        public float fadeDuration = 0.25f;

        private Coroutine pulseCoroutine;
        private Coroutine panelTransitionCoroutine;
        private bool isMenuRevealed = false;

        public bool IsMenuRevealed => isMenuRevealed;

        private void Awake()
        {
            SetupBackgroundAspectFitter();
            SetupTransitionOverlay();
        }

        private void Start()
        {
            if (GetComponent<MainMenuJuiceController>() == null)
            {
                gameObject.AddComponent<MainMenuJuiceController>();
            }

            if (startPromptButton != null)
            {
                startPromptButton.onClick.AddListener(OnStartPromptPressed);
            }

            if (showStartPromptInitially)
            {
                ShowStartPrompt();
            }
            else
            {
                RevealMenuInstantly();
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
                StartCoroutine(FadeFromBlackRoutine());
            }
        }

        public void ShowStartPrompt()
        {
            isMenuRevealed = false;
            if (startPromptRoot != null) startPromptRoot.SetActive(true);
            if (menuButtonsPanel != null) menuButtonsPanel.gameObject.SetActive(false);

            if (startPromptCanvasGroup == null && startPromptRoot != null)
            {
                startPromptCanvasGroup = startPromptRoot.GetComponent<CanvasGroup>();
                if (startPromptCanvasGroup == null) startPromptCanvasGroup = startPromptRoot.AddComponent<CanvasGroup>();
            }

            if (pulseCoroutine != null) StopCoroutine(pulseCoroutine);
            pulseCoroutine = StartCoroutine(StartPromptPulseRoutine());
        }

        private IEnumerator StartPromptPulseRoutine()
        {
            float period = UIDesignTheme.StartPromptPulsePeriod;
            Transform rootTransform = startPromptRoot != null ? startPromptRoot.transform : null;

            while (!isMenuRevealed)
            {
                float t = (Mathf.Sin(Time.time * (Mathf.PI * 2f / period)) + 1f) * 0.5f;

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
                menuButtonsPanel.localScale = new Vector3(0.96f, 0.96f, 1f);

                elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(elapsed / duration);
                    menuButtonsCanvasGroup.alpha = Mathf.Lerp(0f, 1f, progress);
                    float scale = Mathf.Lerp(0.96f, 1.0f, progress);
                    menuButtonsPanel.localScale = new Vector3(scale, scale, 1f);
                    yield return null;
                }

                menuButtonsCanvasGroup.alpha = 1f;
                menuButtonsPanel.localScale = Vector3.one;
            }
        }

        public void RevealMenuInstantly()
        {
            isMenuRevealed = true;
            if (startPromptRoot != null) startPromptRoot.SetActive(false);
            if (menuButtonsPanel != null)
            {
                menuButtonsPanel.gameObject.SetActive(true);
                menuButtonsPanel.localScale = Vector3.one;
                if (menuButtonsCanvasGroup != null) menuButtonsCanvasGroup.alpha = 1f;
            }
        }

        public IEnumerator FadeToBlackRoutine()
        {
            if (transitionOverlay == null) yield break;

            transitionOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            Color c = transitionOverlay.color;

            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Clamp01(elapsed / fadeDuration);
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
            transitionOverlay.gameObject.SetActive(false);
        }
    }
}
