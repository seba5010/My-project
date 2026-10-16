using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de presentación visual para el Prólogo (Fase 7.UI.D).
    /// Garantiza la continuidad visual con el Living Main Menu:
    /// - Fondo inmersivo de la Villa con AspectRatioFitter (EnvelopeParent / Cover).
    /// - Overlay atmosférico semitransparente (alpha 0.38-0.46) para legibilidad sin tapar la Villa.
    /// - Transición suave fade-in/fade-out con TransitionOverlay.
    /// - Estilo visual cálido (UIDesignTheme: madera, pergamino, acentos cálidos).
    /// - Microanimaciones suaves al cambiar de paso (Scale 0.96->1.00, Alpha 0->1 en 0.20s).
    /// No altera la lógica ni los métodos de validación de PrologueController.
    /// </summary>
    public class PrologueVisualController : MonoBehaviour
    {
        [Header("Background & Atmosphere")]
        public Image villaBackgroundImage;
        public AspectRatioFitter backgroundAspectFitter;
        public Image atmosphericOverlayImage;
        [Range(0.2f, 0.7f)] public float overlayAlpha = 0.42f;

        [Header("Transition Overlay")]
        public Image transitionOverlay;
        public float fadeDuration = 0.25f;

        [Header("Panels Styling")]
        public PrologueController prologueController;

        private void Awake()
        {
            SetupBackgroundAspectFitter();
            SetupAtmosphericOverlay();
            SetupTransitionOverlay();
        }

        private void OnEnable()
        {
            PrologueController.OnStepChanged += HandleStepChanged;
        }

        private void OnDisable()
        {
            PrologueController.OnStepChanged -= HandleStepChanged;
        }

        private void Start()
        {
            if (prologueController == null) prologueController = GetComponent<PrologueController>();
            ApplyVisualThemeToPanels();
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

        private void SetupAtmosphericOverlay()
        {
            if (atmosphericOverlayImage != null)
            {
                Color c = UIDesignTheme.ColorOverlayDark;
                c.a = overlayAlpha;
                atmosphericOverlayImage.color = c;
                atmosphericOverlayImage.raycastTarget = false;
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

        private IEnumerator FadeFromBlackRoutine()
        {
            if (transitionOverlay == null) yield break;

            float elapsed = 0f;
            Color c = transitionOverlay.color;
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

        public void TransitionToScene(string sceneName)
        {
            StartCoroutine(FadeToBlackAndLoadRoutine(sceneName));
        }

        private IEnumerator FadeToBlackAndLoadRoutine(string sceneName)
        {
            if (transitionOverlay != null)
            {
                transitionOverlay.gameObject.SetActive(true);
                float elapsed = 0f;
                Color c = transitionOverlay.color;
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    c.a = Mathf.Lerp(0f, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeDuration)));
                    transitionOverlay.color = c;
                    yield return null;
                }
                c.a = 1f;
                transitionOverlay.color = c;
            }

            UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
        }

        private void HandleStepChanged(int step)
        {
            if (prologueController == null) return;
            GameObject activeGO = null;
            switch (step)
            {
                case 1: activeGO = prologueController.nameInputPanel; break;
                case 2: activeGO = prologueController.characterSelectPanel; break;
                case 3: activeGO = prologueController.confirmCharacterPanel; break;
                case 4: activeGO = prologueController.outfitSelectPanel; break;
                case 5: activeGO = prologueController.welcomeStoryPanel; break;
            }

            if (activeGO != null)
            {
                AnimatePanelOpen(activeGO.GetComponent<RectTransform>());
            }
        }

        public void ApplyVisualThemeToPanels()
        {
            if (prologueController == null) return;

            StylePanel(prologueController.nameInputPanel);
            StylePanel(prologueController.characterSelectPanel);
            StylePanel(prologueController.confirmCharacterPanel);
            StylePanel(prologueController.outfitSelectPanel);
            StylePanel(prologueController.welcomeStoryPanel);

            // Estilizar botones individuales de acción
            StyleButton(prologueController.submitNameBtn, UIDesignTheme.ColorAccentWarm);
            StyleButton(prologueController.selectCharacterBtn, UIDesignTheme.ColorAccentWarm);
            StyleButton(prologueController.confirmCharacterBtn, UIDesignTheme.ColorSuccess);
            StyleButton(prologueController.backToSelectionBtn, UIDesignTheme.ColorDanger);
            StyleButton(prologueController.chooseBlackOutfitBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.chooseWhiteOutfitBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.enterRestaurantBtn, UIDesignTheme.ColorSuccess);
            StyleButton(prologueController.prevCharacterBtn, UIDesignTheme.ColorWoodDark);
            StyleButton(prologueController.nextCharacterBtn, UIDesignTheme.ColorWoodDark);
        }

        private void StylePanel(GameObject panel)
        {
            if (panel == null) return;

            var img = panel.GetComponent<Image>();
            if (img != null)
            {
                // Reemplazar fondos azulados/grises rígidos por pergamino cálido o madera elegante
                if (img.color.b > img.color.r || (img.color.r < 0.3f && img.color.g < 0.3f))
                {
                    img.color = new Color(UIDesignTheme.ColorParchment.r, UIDesignTheme.ColorParchment.g, UIDesignTheme.ColorParchment.b, 0.96f);
                }
            }

            // Asegurar que los textos sobre pergamino tengan buen contraste
            var texts = panel.GetComponentsInChildren<Text>(true);
            foreach (var t in texts)
            {
                if (t == null) continue;
                // Si el texto es blanco sobre panel pergamino, adaptarlo a ColorTextDark
                if (t.color.r > 0.8f && t.color.g > 0.8f && t.color.b > 0.8f)
                {
                    // No cambiar textos de botones (que son oscuros)
                    var parentBtn = t.GetComponentInParent<Button>();
                    if (parentBtn == null)
                    {
                        t.color = UIDesignTheme.ColorTextDark;
                    }
                }
            }
        }

        private void StyleButton(Button btn, Color baseColor)
        {
            if (btn == null) return;

            var img = btn.GetComponent<Image>();
            if (img != null && img.sprite == null)
            {
                img.color = baseColor;
            }

            var btnText = btn.GetComponentInChildren<Text>();
            if (btnText != null)
            {
                btnText.color = UIDesignTheme.ColorTextLight;
            }

            var rt = btn.GetComponent<RectTransform>();
            if (rt != null && rt.sizeDelta.y < UIDesignTheme.MinButtonHeight)
            {
                Vector2 s = rt.sizeDelta;
                s.y = UIDesignTheme.MinButtonHeight;
                rt.sizeDelta = s;
            }
        }

        /// <summary>
        /// Aplica una animación suave de apertura sobre el panel indicado (Fase 7.UI.D — Sección 31).
        /// </summary>
        public void AnimatePanelOpen(RectTransform panelRT)
        {
            if (panelRT == null || !gameObject.activeInHierarchy) return;
            StartCoroutine(PanelOpenRoutine(panelRT));
        }

        private IEnumerator PanelOpenRoutine(RectTransform panelRT)
        {
            var cg = panelRT.GetComponent<CanvasGroup>();
            if (cg == null) cg = panelRT.gameObject.AddComponent<CanvasGroup>();

            float duration = UIDesignTheme.PanelOpenDuration;
            float elapsed = 0f;

            panelRT.localScale = new Vector3(0.96f, 0.96f, 1f);
            cg.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                panelRT.localScale = Vector3.Lerp(new Vector3(0.96f, 0.96f, 1f), Vector3.one, t);
                cg.alpha = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            panelRT.localScale = Vector3.one;
            cg.alpha = 1f;
        }
    }
}
