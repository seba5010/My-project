using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de presentación visual para el Prólogo (Fase 7.UI).
    /// Garantiza la continuidad visual con el Living Main Menu:
    /// - Fondo inmersivo de la Villa con AspectRatioFitter.
    /// - Overlay atmosférico semitransparente (alpha 0.35-0.45) para legibilidad.
    /// - Estilo visual cálido (UIDesignTheme) y microanimaciones suaves al cambiar de paso.
    /// No altera la lógica ni los métodos de validación de PrologueController.
    /// </summary>
    public class PrologueVisualController : MonoBehaviour
    {
        [Header("Background & Atmosphere")]
        public Image villaBackgroundImage;
        public AspectRatioFitter backgroundAspectFitter;
        public Image atmosphericOverlayImage;
        [Range(0.2f, 0.7f)] public float overlayAlpha = 0.42f;

        [Header("Panels Styling")]
        public PrologueController prologueController;

        private void Awake()
        {
            SetupBackgroundAspectFitter();
            SetupAtmosphericOverlay();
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

        public void ApplyVisualThemeToPanels()
        {
            if (prologueController == null) return;

            // Estilizar paneles si tienen componentes Image
            StylePanel(prologueController.nameInputPanel);
            StylePanel(prologueController.characterSelectPanel);
            StylePanel(prologueController.confirmCharacterPanel);
            StylePanel(prologueController.outfitSelectPanel);
            StylePanel(prologueController.welcomeStoryPanel);
        }

        private void StylePanel(GameObject panel)
        {
            if (panel == null) return;

            var img = panel.GetComponent<Image>();
            if (img != null)
            {
                // Si el fondo del panel es blanco o gris provisional, aplicar pergamino suave
                if (img.color.a > 0.8f && (img.color.r > 0.7f || img.color.b > 0.7f))
                {
                    img.color = new Color(UIDesignTheme.ColorParchment.r, UIDesignTheme.ColorParchment.g, UIDesignTheme.ColorParchment.b, 0.95f);
                }
            }
        }

        /// <summary>
        /// Aplica una animación suave de apertura sobre el panel indicado.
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
