using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Proveedor centralizado de tipografía de alta fidelidad y estilos cozy para toda la UI del juego.
    /// Resuelve de raíz el desenfoque y pixelación de textos mediante fuentes TTF vectoriales y sombras direccionales.
    /// </summary>
    public static class UIFontHelper
    {
        public const string TextScalePrefsKey = "VDC_TextScale";
        public const float NormalTextScale = 1.0f;
        public const float LargeTextScale = 1.18f;
        public const float VeryLargeTextScale = 1.35f;
        private const float MaxTextScale = 1.35f;

        private static Font cachedCozyFont;
        private static Font cachedModernFont;

        private sealed class TrackedTextEntry
        {
            public WeakReference<Text> Target;
            public int BaseSize;
            public int MinSize;
        }

        private static readonly List<TrackedTextEntry> trackedTexts = new List<TrackedTextEntry>();

        /// <summary>
        /// Se dispara cada vez que cambia la escala tipográfica global (<c>VDC_TextScale</c>).
        /// </summary>
        public static event Action<float> OnTextScaleChanged;

        private static void PublishTextScaleChanged(float clamped) =>
            VillaDelChef.Core.GameEvents.SafeInvokeAction(OnTextScaleChanged, clamped, nameof(OnTextScaleChanged));

        /// <summary>
        /// Devuelve el multiplicador de tamaño de texto persistido en <c>PlayerPrefs</c> (VDC-PH-04).
        /// Nunca baja de <see cref="NormalTextScale"/> (1.0) para respetar el piso tipográfico de R28.4.
        /// </summary>
        public static float GetTextScale()
        {
            float raw = PlayerPrefs.GetFloat(TextScalePrefsKey, NormalTextScale);
            if (float.IsNaN(raw) || float.IsInfinity(raw)) return NormalTextScale;
            return Mathf.Clamp(raw, NormalTextScale, MaxTextScale);
        }

        public static bool IsLargeTextEnabled()
        {
            return GetTextScale() > 1.05f;
        }

        public static bool IsVeryLargeTextEnabled()
        {
            return GetTextScale() >= VeryLargeTextScale - 0.01f;
        }

        public static void SetTextScale(float scale)
        {
            float clamped = (float.IsNaN(scale) || float.IsInfinity(scale))
                ? NormalTextScale
                : Mathf.Clamp(scale, NormalTextScale, MaxTextScale);
            PlayerPrefs.SetFloat(TextScalePrefsKey, clamped);
            PlayerPrefs.Save();
            RefreshTrackedTexts();
            PublishTextScaleChanged(clamped);
        }

        public static void SetLargeTextEnabled(bool large)
        {
            SetTextScale(large ? LargeTextScale : NormalTextScale);
        }

        public static void SetVeryLargeTextEnabled(bool veryLarge)
        {
            SetTextScale(veryLarge ? VeryLargeTextScale : NormalTextScale);
        }

        /// <summary>
        /// Registra un componente <see cref="Text"/> con su tamaño base para reescalarlo en vivo
        /// cuando cambie la preferencia <c>VDC_TextScale</c>, sin acumular multiplicadores.
        /// </summary>
        public static void RegisterScaledText(Text text, int baseSize, int minSize = 14)
        {
            if (text == null || baseSize <= 0) return;

            for (int i = trackedTexts.Count - 1; i >= 0; i--)
            {
                if (!trackedTexts[i].Target.TryGetTarget(out Text existing) || existing == null)
                {
                    trackedTexts.RemoveAt(i);
                    continue;
                }

                if (ReferenceEquals(existing, text))
                {
                    trackedTexts[i].BaseSize = baseSize;
                    trackedTexts[i].MinSize = minSize;
                    return;
                }
            }

            trackedTexts.Add(new TrackedTextEntry
            {
                Target = new WeakReference<Text>(text),
                BaseSize = baseSize,
                MinSize = minSize
            });
        }

        /// <summary>
        /// Reaplica la escala actual de <c>VDC_TextScale</c> sobre todos los textos vivos registrados.
        /// </summary>
        public static int RefreshTrackedTexts()
        {
            int updated = 0;
            for (int i = trackedTexts.Count - 1; i >= 0; i--)
            {
                if (!trackedTexts[i].Target.TryGetTarget(out Text text) || text == null)
                {
                    trackedTexts.RemoveAt(i);
                    continue;
                }

                int targetSize = ScaleFontSize(trackedTexts[i].BaseSize, trackedTexts[i].MinSize);
                text.fontSize = targetSize;
                if (text.resizeTextForBestFit)
                {
                    // Seguir la escala en ambos sentidos: subir cuando la preferencia crece
                    // y bajar al volver a Normal, evitando que el máximo quede inflado.
                    text.resizeTextMaxSize = Mathf.Max(targetSize, text.resizeTextMinSize);
                }
                updated++;
            }

            return updated;
        }

        /// <summary>
        /// Escala un tamaño de fuente base según <c>VDC_TextScale</c> sin reducirlo nunca por debajo
        /// del tamaño base ni del mínimo legible (R28.4).
        /// </summary>
        public static int ScaleFontSize(int baseSize, int minSize = 14)
        {
            if (baseSize <= 0) return baseSize;
            float scale = GetTextScale();
            int scaled = Mathf.RoundToInt(baseSize * scale);
            int floor = Mathf.Min(baseSize, minSize);
            return Mathf.Max(baseSize, Mathf.Max(floor, scaled));
        }

        public static Font GetCozyFont()
        {
            if (cachedCozyFont != null) return cachedCozyFont;

            cachedCozyFont = Resources.Load<Font>("Fonts/Fredoka-Bold");
            if (cachedCozyFont == null)
            {
#if UNITY_EDITOR
                cachedCozyFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/_Projet/Art/UI/Fonts/Fredoka-Bold.ttf");
#endif
            }

            if (cachedCozyFont == null)
            {
                cachedCozyFont = (Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") is var fontRef && fontRef != null ? fontRef : Resources.GetBuiltinResource<Font>("Arial.ttf"));
            }

            return cachedCozyFont;
        }

        public static Font GetModernFont()
        {
            if (cachedModernFont != null) return cachedModernFont;

            cachedModernFont = Resources.Load<Font>("Fonts/Outfit-Bold");
            if (cachedModernFont == null)
            {
#if UNITY_EDITOR
                cachedModernFont = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/_Projet/Art/UI/Fonts/Outfit-Bold.ttf");
#endif
            }

            if (cachedModernFont == null)
            {
                cachedModernFont = GetCozyFont();
            }

            return cachedModernFont;
        }

        public static void ApplyCozyStyle(Text text, int fontSize = 0, Color? color = null, bool addShadow = true)
        {
            if (text == null) return;

            text.font = GetCozyFont();
            if (fontSize > 0)
            {
                text.fontSize = ScaleFontSize(fontSize);
                RegisterScaledText(text, fontSize);
            }
            if (color.HasValue) text.color = color.Value;
            text.fontStyle = FontStyle.Normal;
            text.raycastTarget = false;

            if (addShadow)
            {
                Color c = color ?? text.color;
                if (c.grayscale < 0.45f)
                {
                    // Texto oscuro en panel claro: sutil resplandor/halo crema cálido
                    ApplyShadow(text, new Color(1.0f, 0.96f, 0.88f, 0.65f), new Vector2(1f, -1f));
                }
                else
                {
                    // Texto claro en fondo oscuro: sombra tallada profunda
                    ApplyShadow(text, new Color(0.12f, 0.06f, 0.02f, 0.85f), new Vector2(1.5f, -1.5f));
                }
            }
        }

        public static void ApplyModernStyle(Text text, int fontSize = 0, Color? color = null, bool addShadow = true)
        {
            if (text == null) return;

            text.font = GetModernFont();
            if (fontSize > 0)
            {
                text.fontSize = ScaleFontSize(fontSize);
                RegisterScaledText(text, fontSize);
            }
            if (color.HasValue) text.color = color.Value;
            text.fontStyle = FontStyle.Normal;
            text.raycastTarget = false;

            if (addShadow)
            {
                Color c = color ?? text.color;
                if (c.grayscale < 0.45f)
                {
                    ApplyShadow(text, new Color(1.0f, 0.96f, 0.88f, 0.60f), new Vector2(1f, -1f));
                }
                else
                {
                    ApplyShadow(text, new Color(0.10f, 0.10f, 0.12f, 0.80f), new Vector2(1.2f, -1.2f));
                }
            }
        }

        public static void ApplyShadow(Text text, Color? shadowColor = null, Vector2? distance = null)
        {
            if (text == null) return;
            Shadow s = text.GetComponent<Shadow>();
            if (s == null) s = text.gameObject.AddComponent<Shadow>();
            s.effectColor = shadowColor ?? new Color(0.12f, 0.06f, 0.02f, 0.85f);
            s.effectDistance = distance ?? new Vector2(1.5f, -1.5f);
            s.useGraphicAlpha = true;
        }

        public static void ApplyButtonColors(Button b)
        {
            if (b == null) return;
            ColorBlock cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.08f, 1.08f, 1.05f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = new Color(1.04f, 1.04f, 1.02f, 1f);
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.08f;
            b.colors = cb;
        }

        /// <summary>
        /// Configura un botón con feedback táctil (JuicyButton), transiciones cromáticas suaves,
        /// asegura su targetGraphic y desactiva el raycastTarget en elementos hijos para evitar el bloqueo accidental de clics.
        /// </summary>
        public static void SetupButton(Button button, float hoverScale = 1.05f, float pressScale = 0.95f, bool playSound = true)
        {
            if (button == null) return;

            // Asegurar que el botón tenga asignado su targetGraphic y sea el único receptor de raycasts
            if (button.targetGraphic == null)
            {
                button.targetGraphic = (button.GetComponent<Graphic>() is var graphicRef && graphicRef != null ? graphicRef : button.GetComponentInChildren<Graphic>(true));
            }
            if (button.targetGraphic != null)
            {
                button.targetGraphic.raycastTarget = true;
            }

            button.interactable = true;
            ApplyButtonColors(button);

            JuicyButton jb = button.GetComponent<JuicyButton>();
            if (jb == null) jb = button.gameObject.AddComponent<JuicyButton>();
            jb.Configure(hoverScale, pressScale, playSound);

            // Desactivar raycastTarget en todos los textos e imágenes hijas para que NINGÚN hijo intercepte el clic del botón
            Graphic mainGraphic = button.targetGraphic;
            foreach (var g in button.GetComponentsInChildren<Graphic>(true))
            {
                if (g != mainGraphic)
                {
                    g.raycastTarget = false;
                }
            }
        }

        /// <summary>
        /// Sanea y asegura la interactividad de todos los botones dentro de una jerarquía de UI.
        /// </summary>
        public static void SanitizeButtonHierarchy(Transform root)
        {
            if (root == null) return;
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
            {
                SetupButton(b);
            }
        }
    }

    /// <summary>
    /// Utilidad centralizada para resolver y validar el Canvas de interfaz de pantalla (Screen Space),
    /// garantizando que nunca se use un Canvas de Mundo (World Space) como WorldFloatingCanvas para
    /// modales, menús o elementos HUD.
    /// </summary>
    public static class UICanvasHelper
    {
        private static Canvas _modalOverlayCanvas;

        /// <summary>
        /// Obtiene o crea el Canvas de pantalla de superposición (ScreenSpaceOverlay)
        /// con CanvasScaler (1920x1080) independiente de cámaras, zooms o planos 2D.
        /// Garantiza que ventanas modales y popups se adapten con precisión milimétrica en cualquier resolución (4K, 1080p, móviles).
        /// </summary>
        public static Canvas GetModalOverlayCanvas()
        {
            if (_modalOverlayCanvas != null) return _modalOverlayCanvas;

            GameObject existing = GameObject.Find("ModalOverlay_Canvas");
            if (existing != null)
            {
                _modalOverlayCanvas = existing.GetComponent<Canvas>();
                if (_modalOverlayCanvas != null) return _modalOverlayCanvas;
            }

            GameObject go = new GameObject("ModalOverlay_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _modalOverlayCanvas = go.GetComponent<Canvas>();
            _modalOverlayCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _modalOverlayCanvas.sortingOrder = 650; // Por encima del HUD normal, por debajo del dock del teléfono (850)

            CanvasScaler scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 16f;
            scaler.referencePixelsPerUnit = 100f;

            // DontDestroyOnLoad solo existe en Play Mode; en EditMode (tests, herramientas) lanza excepción.
            if (Application.isPlaying)
            {
                UnityEngine.Object.DontDestroyOnLoad(go);
            }
            return _modalOverlayCanvas;
        }

        /// <summary>
        /// Obtiene el Canvas de interfaz principal adecuado para ventanas modales (Overlay independiente).
        /// </summary>
        public static Canvas FindInterfaceCanvas()
        {
            return GetModalOverlayCanvas();
        }

        /// <summary>
        /// Comprueba si un Canvas es de espacio de mundo (o un canvas flotante de texto en el mundo).
        /// </summary>
        public static bool IsWorldSpace(Canvas canvas)
        {
            if (canvas == null) return true;
            if (canvas.renderMode == RenderMode.WorldSpace) return true;
            if (canvas.rootCanvas != null && canvas.rootCanvas.renderMode == RenderMode.WorldSpace) return true;
            if (!string.IsNullOrEmpty(canvas.name))
            {
                if (canvas.name.IndexOf("world", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    canvas.name.IndexOf("floating", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Asegura que un RectTransform esté anidado bajo un Canvas de pantalla válido,
        /// reparentándolo de inmediato si está en un World Canvas o huérfano.
        /// </summary>
        public static void EnsureScreenCanvasParent(RectTransform targetRect)
        {
            if (targetRect == null) return;
            Canvas currentCanvas = targetRect.GetComponentInParent<Canvas>();
            if (currentCanvas == null || IsWorldSpace(currentCanvas))
            {
                Canvas screenCanvas = FindInterfaceCanvas();
                if (screenCanvas != null)
                {
                    targetRect.SetParent(screenCanvas.transform, false);
                    targetRect.localScale = Vector3.one;
                }
            }
        }
    }
}
