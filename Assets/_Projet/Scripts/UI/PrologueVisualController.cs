using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;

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

        private const string FallbackRestaurantScene = "02_Restaurant";
        private const string FallbackMainMenuScene = "01_MainMenu";

        private readonly Dictionary<RectTransform, float> panelScales = new Dictionary<RectTransform, float>();
        private bool started;
        private bool isTransitioning;
        private Coroutine fadeIn;
        private int lastScreenWidth = -1;
        private int lastScreenHeight = -1;

#if UNITY_EDITOR
        internal static System.Func<string, AsyncOperation> LoadSceneAsyncForTests;
#endif

        private void OnEnable()
        {
            if (started) PrologueController.OnStepChanged += HandleStepChanged;
        }

        private void OnDisable()
        {
            PrologueController.OnStepChanged -= HandleStepChanged;
        }

        // El controlador llama aquí solo después de descartar la redirección inmediata.
        internal void BeginPrologue()
        {
            if (started) return;
            started = true;
            PrologueController.OnStepChanged += HandleStepChanged;
            SetupBackgroundAspectFitter();
            SetupAtmosphericOverlay();
            EnsureTransitionOverlay();
            SetupTransitionOverlay();
            ApplyVisualThemeToPanels();
            ApplyMobileTypography();
            ApplyResponsiveLayout();

            var audio = VillaDelChef.Managers.AudioManager.ExistingInstance;
            if (audio != null)
            {
                audio.EnsureMusicPlaying();
            }
        }

        private void LateUpdate()
        {
            if (!started) return;
            if (Screen.width != lastScreenWidth || Screen.height != lastScreenHeight)
            {
                ApplyResponsiveLayout();
                ApplyMobileTypography();
            }
        }

        private void EnsureTransitionOverlay()
        {
            if (transitionOverlay != null) return;

            var canvas = prologueController.GetComponentInParent<Canvas>();
            Transform overlayParent = canvas != null ? canvas.transform : prologueController.transform;
            var existing = overlayParent.Find("PrologueTransitionOverlay");
            if (existing != null)
            {
                transitionOverlay = existing.GetComponent<Image>();
                return;
            }

            var go = new GameObject("PrologueTransitionOverlay", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(overlayParent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            go.transform.SetAsLastSibling();

            transitionOverlay = go.GetComponent<Image>();
            transitionOverlay.color = new Color(0.071f, 0.035f, 0.016f, 1.0f);
            transitionOverlay.raycastTarget = false;
        }

        private void SetupBackgroundAspectFitter()
        {
            if (villaBackgroundImage != null)
            {
                villaBackgroundImage.raycastTarget = false;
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
                transitionOverlay.raycastTarget = false;
                transitionOverlay.gameObject.SetActive(true);
                fadeIn = StartCoroutine(FadeFromBlackRoutine());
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
            if (isTransitioning) return;
            isTransitioning = true;
            if (fadeIn != null)
            {
                StopCoroutine(fadeIn);
                fadeIn = null;
            }
            StartCoroutine(FadeToBlackAndLoadRoutine(sceneName));
        }

        private IEnumerator FadeToBlackAndLoadRoutine(string sceneName)
        {
            isTransitioning = true;

            string targetScene = ResolveLoadableScene(sceneName);
            if (string.IsNullOrEmpty(targetScene))
            {
                RestoreOverlayAndRetryButton();
                yield break;
            }

            if (transitionOverlay != null)
            {
                transitionOverlay.gameObject.SetActive(true);
                float elapsed = 0f;
                Color c = transitionOverlay.color;
                float startAlpha = c.a;
                while (elapsed < fadeDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    c.a = Mathf.Lerp(startAlpha, 1f, Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeDuration)));
                    transitionOverlay.color = c;
                    yield return null;
                }
                c.a = 1f;
                transitionOverlay.color = c;
            }

            AsyncOperation op = TryLoadWithFallback(targetScene);
            if (op == null)
            {
                RestoreOverlayAndRetryButton();
                yield break;
            }

            yield return op;
        }

        private string ResolveLoadableScene(string requestedScene)
        {
            if (!string.IsNullOrEmpty(requestedScene) && SceneAvailability.CanLoad(requestedScene))
            {
                return requestedScene;
            }

            Debug.LogWarning($"[PrologueVisualController] La escena destino '{requestedScene}' no está disponible en el build. Intentando respaldo '{FallbackRestaurantScene}'.");

            if (!string.Equals(requestedScene, FallbackRestaurantScene, System.StringComparison.OrdinalIgnoreCase)
                && SceneAvailability.CanLoad(FallbackRestaurantScene))
            {
                return FallbackRestaurantScene;
            }

            if (!string.Equals(requestedScene, FallbackRestaurantScene, System.StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogWarning($"[PrologueVisualController] La escena de respaldo '{FallbackRestaurantScene}' tampoco está disponible. Intentando '{FallbackMainMenuScene}'.");
            }

            if (!string.Equals(requestedScene, FallbackMainMenuScene, System.StringComparison.OrdinalIgnoreCase)
                && SceneAvailability.CanLoad(FallbackMainMenuScene))
            {
                return FallbackMainMenuScene;
            }

            Debug.LogWarning($"[PrologueVisualController] Ninguna escena disponible ('{requestedScene}', '{FallbackRestaurantScene}', '{FallbackMainMenuScene}'). Cancelando transición.");
            return null;
        }

        private AsyncOperation TryLoadWithFallback(string primaryTarget)
        {
            AsyncOperation op = BeginLoadSceneAsync(primaryTarget);
            if (op != null) return op;

            Debug.LogWarning($"[PrologueVisualController] SceneManager.LoadSceneAsync('{primaryTarget}') devolvió null. Aplicando respaldo.");

            if (!string.Equals(primaryTarget, FallbackRestaurantScene, System.StringComparison.OrdinalIgnoreCase))
            {
                if (SceneAvailability.CanLoad(FallbackRestaurantScene))
                {
                    op = BeginLoadSceneAsync(FallbackRestaurantScene);
                    if (op != null) return op;
                    Debug.LogWarning($"[PrologueVisualController] SceneManager.LoadSceneAsync('{FallbackRestaurantScene}') devolvió null.");
                }
                else
                {
                    Debug.LogWarning($"[PrologueVisualController] La escena de respaldo '{FallbackRestaurantScene}' no está disponible en el build.");
                }
            }

            if (!string.Equals(primaryTarget, FallbackMainMenuScene, System.StringComparison.OrdinalIgnoreCase))
            {
                if (SceneAvailability.CanLoad(FallbackMainMenuScene))
                {
                    op = BeginLoadSceneAsync(FallbackMainMenuScene);
                    if (op != null) return op;
                    Debug.LogWarning($"[PrologueVisualController] SceneManager.LoadSceneAsync('{FallbackMainMenuScene}') devolvió null.");
                }
                else
                {
                    Debug.LogWarning($"[PrologueVisualController] La escena de respaldo '{FallbackMainMenuScene}' no está disponible en el build.");
                }
            }

            Debug.LogWarning("[PrologueVisualController] Falló LoadSceneAsync para todas las escenas candidatas. Restaurando overlay y botón de continuar.");
            return null;
        }

        private static AsyncOperation BeginLoadSceneAsync(string sceneName)
        {
#if UNITY_EDITOR
            if (LoadSceneAsyncForTests != null) return LoadSceneAsyncForTests(sceneName);
#endif
            return SceneManager.LoadSceneAsync(sceneName);
        }

        private void RestoreOverlayAndRetryButton()
        {
            if (transitionOverlay != null)
            {
                Color c = transitionOverlay.color;
                c.a = 0f;
                transitionOverlay.color = c;
                transitionOverlay.gameObject.SetActive(false);
            }

            if (prologueController != null)
            {
                prologueController.ResetEntryStateForRetry();
            }

            isTransitioning = false;
        }

        private void HandleStepChanged(int step)
        {
            if (prologueController == null) return;
            GameObject activeGO = null;
            switch (step)
            {
                case 0: activeGO = prologueController.mentorIntroPanel; break;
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

            StylePanel(prologueController.mentorIntroPanel);
            StylePanel(prologueController.nameInputPanel);
            StylePanel(prologueController.characterSelectPanel);
            StylePanel(prologueController.confirmCharacterPanel);
            StylePanel(prologueController.outfitSelectPanel);
            StylePanel(prologueController.welcomeStoryPanel);

            // Estilizar botones individuales de acción
            StyleButton(prologueController.skipIntroBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.mentorContinueBtn, UIDesignTheme.ColorSuccess);
            StyleButton(prologueController.submitNameBtn, UIDesignTheme.ColorAccentWarm);
            StyleButton(prologueController.selectCharacterBtn, UIDesignTheme.ColorAccentWarm);
            StyleButton(prologueController.backFromCharacterBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.confirmCharacterBtn, UIDesignTheme.ColorSuccess);
            StyleButton(prologueController.backToSelectionBtn, UIDesignTheme.ColorDanger);
            StyleButton(prologueController.chooseBlackOutfitBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.chooseWhiteOutfitBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.backFromOutfitBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.backFromWelcomeBtn, UIDesignTheme.ColorWoodBase);
            StyleButton(prologueController.enterRestaurantBtn, UIDesignTheme.ColorSuccess);
            StyleButton(prologueController.prevCharacterBtn, UIDesignTheme.ColorWoodDark);
            StyleButton(prologueController.nextCharacterBtn, UIDesignTheme.ColorWoodDark);
        }

        /// <summary>
        /// Garantiza legibilidad móvil >= 16 pt efectivos en todos los textos del prólogo (Mejora 4).
        /// </summary>
        public void ApplyMobileTypography()
        {
            if (prologueController == null) return;

            var canvas = prologueController.GetComponentInParent<Canvas>();
            float scale = canvas != null && canvas.scaleFactor > 0.01f
                ? canvas.scaleFactor
                : (Screen.height > 0 ? Mathf.Min(Screen.width / 1920f, Screen.height / 1080f) : 1f);
            int minRefFontSize = Mathf.Max(24, Mathf.CeilToInt(16f / Mathf.Max(0.5f, scale)));

            ApplyTypographyToHierarchy(prologueController.gameObject, minRefFontSize);
        }

        private static void ApplyTypographyToHierarchy(GameObject root, int minRefFontSize)
        {
            if (root == null) return;
            var cozyFont = UIFontHelper.GetCozyFont();
            var texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                var t = texts[i];
                if (t == null) continue;
                if (cozyFont != null && (t.font == null || t.font.name == "Arial" || t.font.name == "LegacyRuntime"))
                {
                    t.font = cozyFont;
                }
                if (t.fontSize < minRefFontSize)
                {
                    t.fontSize = minRefFontSize;
                }
                if (t.resizeTextForBestFit)
                {
                    t.resizeTextMinSize = Mathf.Max(minRefFontSize, t.resizeTextMinSize);
                    t.resizeTextMaxSize = Mathf.Max(t.fontSize, t.resizeTextMaxSize);
                }
                if (t.GetComponentInParent<Button>() == null && t.GetComponentInParent<InputField>() == null)
                {
                    t.horizontalOverflow = HorizontalWrapMode.Wrap;
                }
            }
        }

        /// <summary>
        /// Adapta los tamaños de los paneles a pantallas móviles verticales y resoluciones pequeñas (Mejora 12).
        /// </summary>
        public void ApplyResponsiveLayout()
        {
            if (prologueController == null) return;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;

            var containerRT = prologueController.GetComponent<RectTransform>();
            float containerW = containerRT != null && containerRT.rect.width > 10f ? containerRT.rect.width : 1920f;
            float containerH = containerRT != null && containerRT.rect.height > 10f ? containerRT.rect.height : 1080f;

            float maxW = Mathf.Min(980f, containerW * 0.92f);
            float maxH = containerH * 0.86f;

            ClampPanelSize(prologueController.mentorIntroPanel, 820f, 540f, maxW, maxH);
            ClampPanelSize(prologueController.nameInputPanel, 760f, 480f, maxW, maxH);
            ClampPanelSize(prologueController.characterSelectPanel, 900f, 640f, maxW, maxH);
            ClampPanelSize(prologueController.confirmCharacterPanel, 760f, 480f, maxW, maxH);
            ClampPanelSize(prologueController.outfitSelectPanel, 980f, 680f, maxW, maxH);
            ClampPanelSize(prologueController.welcomeStoryPanel, 800f, 500f, maxW, maxH);
        }

        private void ClampPanelSize(GameObject panel, float defaultW, float defaultH, float maxW, float maxH)
        {
            if (panel == null) return;
            var rt = panel.GetComponent<RectTransform>();
            if (rt == null) return;

            if (rt.sizeDelta.sqrMagnitude <= 1f) rt.sizeDelta = new Vector2(defaultW, defaultH);
            float scale = Mathf.Min(1f, maxW / rt.rect.width, maxH / rt.rect.height);
            panelScales[rt] = scale;
            rt.localScale = new Vector3(scale, scale, 1f);
        }

        private void ApplyOpeningScale(RectTransform panel, float progress)
        {
            float scale = panelScales.TryGetValue(panel, out float fit) ? fit : 1f;
            scale *= Mathf.Lerp(0.96f, 1f, progress);
            panel.localScale = new Vector3(scale, scale, 1f);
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
            bool appliedBaseColor = false;
            if (img != null && img.sprite == null)
            {
                img.color = baseColor;
                appliedBaseColor = true;
            }

            var btnText = btn.GetComponentInChildren<Text>();
            if (btnText != null)
            {
                if (appliedBaseColor)
                {
                    float luminance = 0.299f * baseColor.r + 0.587f * baseColor.g + 0.114f * baseColor.b;
                    btnText.color = luminance < 0.55f ? UIDesignTheme.ColorTextLight : UIDesignTheme.ColorTextDark;
                }
                else if (!(btnText.color.r > 0.8f && btnText.color.g > 0.8f && btnText.color.b > 0.8f))
                {
                    btnText.color = UIDesignTheme.ColorTextDark;
                }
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

            ApplyOpeningScale(panelRT, 0f);
            cg.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                ApplyOpeningScale(panelRT, t);
                cg.alpha = Mathf.Lerp(0f, 1f, t);
                yield return null;
            }

            ApplyOpeningScale(panelRT, 1f);
            cg.alpha = 1f;
        }
    }
}
