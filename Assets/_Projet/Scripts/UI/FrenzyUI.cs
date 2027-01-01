using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Interfaz visual de alta adrenalina para el Modo Frenesí Culinario (Idea 2).
    /// Muestra un banner flotante superior con llamas/oro, barra de tiempo decreciente
    /// y aviso de x2 Oro y Cocción Ultrarrápida.
    /// </summary>
    public class FrenzyUI : MonoBehaviour
    {
        public static FrenzyUI Instance { get; private set; }

        private GameObject bannerRoot;
        private CanvasGroup canvasGroup;
        private Text titleText;
        private Image progressBarFill;
        private Coroutine pulseRoutine;

        // Elementos de la alerta central de pantalla (Horda & Frenesí)
        private GameObject centerAlertRoot;
        private CanvasGroup centerAlertCanvasGroup;
        private Image centerAlertBg;
        private Image centerAlertInner;
        private Text centerAlertHeadline;
        private Text centerAlertSubtitle;
        private Coroutine centerAlertRoutine;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        private void Start()
        {
            EnsureUIHierarchy();
            GameEvents.OnFrenzyModeChanged += HandleFrenzyModeChanged;

            // Reconciliación de arranque: si el manager ya está en frenesí cuando la UI
            // se crea (por ejemplo, tras recargar la escena), el evento ya pasó y el
            // banner debe reflejar el estado real, no quedarse apagado ni encendido.
            if (FrenzyManager.IsFrenzyActive)
            {
                HandleFrenzyModeChanged(true, FrenzyManager.Instance != null ? FrenzyManager.Instance.RemainingTime : 0f);
            }
            else
            {
                if (bannerRoot != null) bannerRoot.SetActive(false);
                if (centerAlertRoot != null) centerAlertRoot.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnFrenzyModeChanged -= HandleFrenzyModeChanged;
        }

        private Canvas FindScreenCanvas()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null && canvas.renderMode != RenderMode.WorldSpace && !canvas.name.Contains("World"))
            {
                return canvas;
            }

            if (HUDController.Instance != null)
            {
                Canvas hudCanvas = HUDController.Instance.GetComponentInParent<Canvas>();
                if (hudCanvas != null && hudCanvas.renderMode != RenderMode.WorldSpace)
                {
                    return hudCanvas;
                }
            }

            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
            foreach (var c in canvases)
            {
                if (c != null && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"))
                {
                    return c;
                }
            }

            foreach (var c in canvases)
            {
                if (c != null && !c.name.Contains("World")) return c;
            }

            return null;
        }

        private void EnsureUIHierarchy()
        {
            if (bannerRoot != null && centerAlertRoot != null) return;

            Canvas canvas = FindScreenCanvas();
            if (canvas == null) return;

            Font font = UIFontHelper.GetCozyFont();

            // 1. Banner superior persistente
            if (bannerRoot == null)
            {
                bannerRoot = new GameObject("FrenzyHUD_Banner", typeof(RectTransform), typeof(CanvasGroup));
                bannerRoot.transform.SetParent(canvas.transform, false);

                var rt = bannerRoot.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, -86f);
                rt.sizeDelta = new Vector2(440f, 40f);

                canvasGroup = bannerRoot.GetComponent<CanvasGroup>();
                canvasGroup.blocksRaycasts = false;
                canvasGroup.interactable = false;

                // Fondo madera/fuego del banner
                var bgObj = new GameObject("BannerBackground", typeof(RectTransform), typeof(Image));
                bgObj.transform.SetParent(bannerRoot.transform, false);
                var bgRt = bgObj.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = Vector2.zero;
                bgRt.offsetMax = Vector2.zero;

                var bgImg = bgObj.GetComponent<Image>();
                bgImg.color = new Color(0.85f, 0.32f, 0.08f, 0.95f); // Naranja llama ardiente
                bgImg.raycastTarget = false;

                // Marco decorativo dorado interior
                var frameObj = new GameObject("InnerFrame", typeof(RectTransform), typeof(Image));
                frameObj.transform.SetParent(bgObj.transform, false);
                var fRt = frameObj.GetComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                fRt.offsetMin = new Vector2(3f, 3f);
                fRt.offsetMax = new Vector2(-3f, -3f);
                var fImg = frameObj.GetComponent<Image>();
                fImg.color = new Color(0.24f, 0.10f, 0.04f, 0.90f);
                fImg.raycastTarget = false;

                // Texto de título
                var txtObj = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
                txtObj.transform.SetParent(frameObj.transform, false);
                var txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = new Vector2(0f, 0.35f);
                txtRt.anchorMax = new Vector2(1f, 1f);
                txtRt.offsetMin = Vector2.zero;
                txtRt.offsetMax = Vector2.zero;

                titleText = txtObj.GetComponent<Text>();
                titleText.font = font;
                titleText.fontSize = 15;
                titleText.fontStyle = FontStyle.Bold;
                titleText.alignment = TextAnchor.MiddleCenter;
                titleText.text = "🔥 ¡MODO FRENESÍ! (x2 ORO — VELOCIDAD 2X) 🔥";
                titleText.color = new Color(1.0f, 0.90f, 0.45f); // Dorado brillante
                titleText.raycastTarget = false;

                var shadow = txtObj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.12f, 0.04f, 0.02f, 0.90f);
                shadow.effectDistance = new Vector2(1.5f, -1.5f);

                // Barra de progreso decreciente
                var barBgObj = new GameObject("ProgressBar_BG", typeof(RectTransform), typeof(Image));
                barBgObj.transform.SetParent(frameObj.transform, false);
                var bRt = barBgObj.GetComponent<RectTransform>();
                bRt.anchorMin = new Vector2(0.04f, 0.08f);
                bRt.anchorMax = new Vector2(0.96f, 0.22f);
                bRt.offsetMin = Vector2.zero;
                bRt.offsetMax = Vector2.zero;

                var bImg = barBgObj.GetComponent<Image>();
                bImg.color = new Color(0.12f, 0.06f, 0.03f, 0.85f);
                bImg.raycastTarget = false;

                var barFillObj = new GameObject("ProgressBar_Fill", typeof(RectTransform), typeof(Image));
                barFillObj.transform.SetParent(barBgObj.transform, false);
                var fillRt = barFillObj.GetComponent<RectTransform>();
                fillRt.anchorMin = Vector2.zero;
                fillRt.anchorMax = Vector2.one;
                fillRt.offsetMin = Vector2.zero;
                fillRt.offsetMax = Vector2.zero;

                progressBarFill = barFillObj.GetComponent<Image>();
                progressBarFill.color = new Color(1.0f, 0.75f, 0.15f); // Oro ámbar
                progressBarFill.sprite = VillaDelChef.UI.Casino.CasinoUICommon.Liso; // sin sprite, Filled se ve siempre lleno
                progressBarFill.type = Image.Type.Filled;
                progressBarFill.fillMethod = Image.FillMethod.Horizontal;
                progressBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
                progressBarFill.fillAmount = 1.0f;
                progressBarFill.raycastTarget = false;
            }

            // 2. Alerta central de pantalla completa (Aviso de Horda -> Llegó el Frenesí)
            if (centerAlertRoot == null)
            {
                centerAlertRoot = new GameObject("FrenzyCenterAlert", typeof(RectTransform), typeof(CanvasGroup));
                centerAlertRoot.transform.SetParent(canvas.transform, false);

                var cRt = centerAlertRoot.GetComponent<RectTransform>();
                cRt.anchorMin = new Vector2(0.5f, 0.5f);
                cRt.anchorMax = new Vector2(0.5f, 0.5f);
                cRt.pivot = new Vector2(0.5f, 0.5f);
                cRt.anchoredPosition = new Vector2(0f, 30f);
                cRt.sizeDelta = new Vector2(720f, 210f);

                centerAlertCanvasGroup = centerAlertRoot.GetComponent<CanvasGroup>();
                centerAlertCanvasGroup.blocksRaycasts = false;
                centerAlertCanvasGroup.interactable = false;

                // Fondo decorativo de la placa central
                var alertBgObj = new GameObject("AlertPlaque_Bg", typeof(RectTransform), typeof(Image));
                alertBgObj.transform.SetParent(centerAlertRoot.transform, false);
                var abRt = alertBgObj.GetComponent<RectTransform>();
                abRt.anchorMin = Vector2.zero;
                abRt.anchorMax = Vector2.one;
                abRt.offsetMin = Vector2.zero;
                abRt.offsetMax = Vector2.zero;

                centerAlertBg = alertBgObj.GetComponent<Image>();
                centerAlertBg.color = new Color(0.72f, 0.12f, 0.08f, 0.95f); // Rojo alerta inicial
                centerAlertBg.raycastTarget = false;

                // Marco dorado interior
                var innerObj = new GameObject("AlertPlaque_Inner", typeof(RectTransform), typeof(Image));
                innerObj.transform.SetParent(alertBgObj.transform, false);
                var inRt = innerObj.GetComponent<RectTransform>();
                inRt.anchorMin = Vector2.zero;
                inRt.anchorMax = Vector2.one;
                inRt.offsetMin = new Vector2(5f, 5f);
                inRt.offsetMax = new Vector2(-5f, -5f);

                centerAlertInner = innerObj.GetComponent<Image>();
                centerAlertInner.color = new Color(0.18f, 0.06f, 0.03f, 0.92f);
                centerAlertInner.raycastTarget = false;

                // Titular gigante (Headline)
                var headObj = new GameObject("HeadlineText", typeof(RectTransform), typeof(Text));
                headObj.transform.SetParent(innerObj.transform, false);
                var hRt = headObj.GetComponent<RectTransform>();
                hRt.anchorMin = new Vector2(0.04f, 0.40f);
                hRt.anchorMax = new Vector2(0.96f, 0.92f);
                hRt.offsetMin = Vector2.zero;
                hRt.offsetMax = Vector2.zero;

                centerAlertHeadline = headObj.GetComponent<Text>();
                centerAlertHeadline.font = font;
                centerAlertHeadline.fontSize = 28;
                centerAlertHeadline.fontStyle = FontStyle.Bold;
                centerAlertHeadline.alignment = TextAnchor.MiddleCenter;
                centerAlertHeadline.color = new Color(1.0f, 0.92f, 0.35f);
                centerAlertHeadline.raycastTarget = false;

                var headShadow = headObj.AddComponent<Shadow>();
                headShadow.effectColor = new Color(0f, 0f, 0f, 0.95f);
                headShadow.effectDistance = new Vector2(3f, -3f);

                // Subtítulo explicativo
                var subObj = new GameObject("SubtitleText", typeof(RectTransform), typeof(Text));
                subObj.transform.SetParent(innerObj.transform, false);
                var sRt = subObj.GetComponent<RectTransform>();
                sRt.anchorMin = new Vector2(0.04f, 0.08f);
                sRt.anchorMax = new Vector2(0.96f, 0.42f);
                sRt.offsetMin = Vector2.zero;
                sRt.offsetMax = Vector2.zero;

                centerAlertSubtitle = subObj.GetComponent<Text>();
                centerAlertSubtitle.font = font;
                centerAlertSubtitle.fontSize = 22;
                centerAlertSubtitle.fontStyle = FontStyle.Bold;
                centerAlertSubtitle.alignment = TextAnchor.MiddleCenter;
                centerAlertSubtitle.color = new Color(1.0f, 0.80f, 0.40f);
                centerAlertSubtitle.raycastTarget = false;

                var subShadow = subObj.AddComponent<Shadow>();
                subShadow.effectColor = new Color(0f, 0f, 0f, 0.90f);
                subShadow.effectDistance = new Vector2(2f, -2f);
            }
        }

        private void Update()
        {
            // Reconciliación defensiva: la UI no debe depender únicamente del evento.
            // Si el manager terminó el frenesí por cierre de local, expiración o recarga,
            // el banner y la alerta central se limpian en el siguiente frame.
            if (!FrenzyManager.IsFrenzyActive)
            {
                if (bannerRoot != null && bannerRoot.activeSelf) bannerRoot.SetActive(false);
                if (centerAlertRoot != null && centerAlertRoot.activeSelf) centerAlertRoot.SetActive(false);
                if (pulseRoutine != null) { StopCoroutine(pulseRoutine); pulseRoutine = null; }
                if (centerAlertRoutine != null) { StopCoroutine(centerAlertRoutine); centerAlertRoutine = null; }
                return;
            }

            if (bannerRoot == null || centerAlertRoot == null)
            {
                EnsureUIHierarchy();
            }

            if (bannerRoot != null && !bannerRoot.activeSelf)
            {
                bannerRoot.SetActive(true);
                bannerRoot.transform.SetAsLastSibling();
                if (pulseRoutine == null) pulseRoutine = StartCoroutine(FrenzyPulseRoutine());
            }

            if (FrenzyManager.Instance != null && progressBarFill != null && FrenzyManager.Instance.TotalDuration > 0f)
            {
                progressBarFill.fillAmount = FrenzyManager.Instance.RemainingTime / FrenzyManager.Instance.TotalDuration;
            }
        }

        private void HandleFrenzyModeChanged(bool isActive, float duration)
        {
            EnsureUIHierarchy();

            if (isActive)
            {
                if (bannerRoot != null)
                {
                    Canvas c = FindScreenCanvas();
                    if (c != null && bannerRoot.transform.parent != c.transform)
                    {
                        bannerRoot.transform.SetParent(c.transform, false);
                    }
                    bannerRoot.SetActive(true);
                    bannerRoot.transform.SetAsLastSibling();
                    if (canvasGroup != null)
                    {
                        canvasGroup.alpha = 1f;
                        canvasGroup.blocksRaycasts = false;
                        canvasGroup.interactable = false;
                    }
                }
                if (pulseRoutine != null) StopCoroutine(pulseRoutine);
                pulseRoutine = StartCoroutine(FrenzyPulseRoutine());

                // El banner superior es el único overlay compacto requerido para Frenesí.
                // Se mantiene centerAlertRoot desactivado para no obstruir el centro del restaurante.
                if (centerAlertRoutine != null)
                {
                    StopCoroutine(centerAlertRoutine);
                    centerAlertRoutine = null;
                }
                if (centerAlertRoot != null) centerAlertRoot.SetActive(false);
            }
            else
            {
                if (pulseRoutine != null)
                {
                    StopCoroutine(pulseRoutine);
                    pulseRoutine = null;
                }
                if (bannerRoot != null) bannerRoot.SetActive(false);

                if (centerAlertRoutine != null)
                {
                    StopCoroutine(centerAlertRoutine);
                    centerAlertRoutine = null;
                }
                if (centerAlertRoot != null) centerAlertRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Secuencia en 2 fases solicitada por el usuario:
        /// 1) "¡SE ACERCA UNA HORDA DE COMENSALES, PREPÁRATE!"
        /// 2) "¡¡LLEGÓ EL FRENESÍ A MÁXIMA POTENCIA!!"
        /// </summary>
        private IEnumerator CenterAlertSequenceRoutine()
        {
            if (centerAlertRoot == null) yield break;

            centerAlertRoot.SetActive(true);
            centerAlertCanvasGroup.alpha = 0f;

            // ==========================================
            // FASE 1: AVISO DE HORDA ("¡SE ACERCA UNA HORDA DE COMENSALES, PREPÁRATE!")
            // ==========================================
            centerAlertBg.color = new Color(0.85f, 0.15f, 0.05f, 0.96f); // Borde rojo carmesí de peligro/alerta
            centerAlertHeadline.text = "⚠️ ¡SE ACERCA UNA HORDA DE COMENSALES! ⚠️";
            centerAlertHeadline.fontSize = 26;
            centerAlertHeadline.color = new Color(1.0f, 0.90f, 0.30f); // Amarillo alerta

            centerAlertSubtitle.text = "¡PREPÁRATE!";
            centerAlertSubtitle.fontSize = 28;
            centerAlertSubtitle.color = new Color(1.0f, 0.45f, 0.20f);

            // Pop in elástico
            float elapsed = 0f;
            float duration1 = 1.8f;
            while (elapsed < duration1)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / 0.35f);
                centerAlertCanvasGroup.alpha = progress;

                // Pulsación rápida de advertencia
                float pulse = 1f + 0.08f * Mathf.Sin(elapsed * 12f);
                centerAlertRoot.transform.localScale = new Vector3(pulse, pulse, 1f);

                yield return null;
            }

            // ==========================================
            // FASE 2: CLÍMAX ("¡LLEGÓ EL FRENESÍ A MÁXIMA POTENCIA!")
            // ==========================================
            // Efecto de sonido triunfal
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayLevelUp();

            centerAlertBg.color = new Color(1.0f, 0.50f, 0.05f, 0.98f); // Dorado / Fuego ardiente
            centerAlertHeadline.text = "🔥 ¡¡LLEGÓ EL FRENESÍ A MÁXIMA POTENCIA!! 🔥";
            centerAlertHeadline.fontSize = 30;
            centerAlertHeadline.color = new Color(1.0f, 1.0f, 0.60f); // Blanco/Oro resplandeciente

            centerAlertSubtitle.text = "⚡ x2 DINERO • COCINAS A TOPE • SERVICIO RÁPIDO ⚡";
            centerAlertSubtitle.fontSize = 21;
            centerAlertSubtitle.color = new Color(1.0f, 0.85f, 0.25f);

            // Gran golpe de impacto visual (zoom punch)
            centerAlertRoot.transform.localScale = new Vector3(1.35f, 1.35f, 1f);

            elapsed = 0f;
            float duration2 = 2.2f;
            while (elapsed < duration2)
            {
                elapsed += Time.unscaledDeltaTime;
                // Amortiguación hacia escala normal con destello
                float s = Mathf.Lerp(1.35f, 1.05f, Mathf.Clamp01(elapsed * 4f));
                float glow = 1f + 0.05f * Mathf.Sin(elapsed * 8f);
                centerAlertRoot.transform.localScale = new Vector3(s * glow, s * glow, 1f);

                yield return null;
            }

            // ==========================================
            // TRANSICIÓN DE SALIDA: Desvanecimiento suave
            // ==========================================
            elapsed = 0f;
            float fadeOutDuration = 0.4f;
            Vector3 startScale = centerAlertRoot.transform.localScale;
            while (elapsed < fadeOutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / Mathf.Max(0.001f, fadeOutDuration));
                centerAlertCanvasGroup.alpha = 1f - t;
                centerAlertRoot.transform.localScale = Vector3.Lerp(startScale, startScale * 1.15f, t);
                yield return null;
            }

            centerAlertRoot.SetActive(false);
            centerAlertRoutine = null;
        }

        private IEnumerator FrenzyPulseRoutine()
        {
            while (true)
            {
                float t = (Mathf.Sin(Time.unscaledTime * 5.0f) + 1f) * 0.5f;
                if (titleText != null)
                {
                    titleText.color = Color.Lerp(new Color(1.0f, 0.90f, 0.45f), new Color(1.0f, 0.45f, 0.15f), t);
                }
                if (bannerRoot != null)
                {
                    float s = Mathf.Lerp(1.0f, 1.03f, t);
                    bannerRoot.transform.localScale = new Vector3(s, s, 1.0f);
                }
                yield return null;
            }
        }
    }
}
