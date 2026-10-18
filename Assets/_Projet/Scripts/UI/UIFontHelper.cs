using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Proveedor centralizado de tipografía de alta fidelidad y estilos cozy para toda la UI del juego.
    /// Resuelve de raíz el desenfoque y pixelación de textos mediante fuentes TTF vectoriales y sombras direccionales.
    /// </summary>
    public static class UIFontHelper
    {
        private static Font cachedCozyFont;
        private static Font cachedModernFont;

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
                cachedCozyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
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
            if (fontSize > 0) text.fontSize = fontSize;
            if (color.HasValue) text.color = color.Value;
            text.fontStyle = FontStyle.Normal;

            if (addShadow && text.GetComponent<Shadow>() == null)
            {
                Shadow s = text.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
                s.effectDistance = new Vector2(1.5f, -1.5f);
                s.useGraphicAlpha = true;
            }
        }
    }
}
