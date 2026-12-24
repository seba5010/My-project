using UnityEngine;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Centraliza los tokens de diseño visual oficiales para Villa del Chef (Fase 7.UI).
    /// Paleta cálida, rústica y cozy inspirada en madera, pergamino y cocina artesanal.
    /// Reutilizable en Main Menu, Prólogo y fases futuras (7.1, 8, 9 y 10).
    /// </summary>
    public static class UIDesignTheme
    {
        // -------------------------------------------------------------
        // Paleta de Colores Oficial
        // -------------------------------------------------------------
        public static readonly Color ColorWoodDark = new Color(0.196f, 0.106f, 0.051f, 1.0f);     // #321B0D - Bordes y marcos
        public static readonly Color ColorWoodBase = new Color(0.361f, 0.220f, 0.118f, 1.0f);     // #5C381E - Carteles y tarjetas
        public static readonly Color ColorParchment = new Color(0.984f, 0.949f, 0.847f, 1.0f);    // #FBF2D8 - Fondos de texto/input
        public static readonly Color ColorParchmentDark = new Color(0.875f, 0.804f, 0.651f, 1.0f);// #DFCDA6 - Sombra interior pergamino
        public static readonly Color ColorAccentWarm = new Color(0.851f, 0.467f, 0.141f, 1.0f);   // #D97724 - Acciones principales (CTA)
        public static readonly Color ColorSuccess = new Color(0.306f, 0.549f, 0.231f, 1.0f);      // #4E8C3B - Confirmación / listo
        public static readonly Color ColorWarning = new Color(0.831f, 0.627f, 0.090f, 1.0f);      // #D4A017 - Advertencia / oro
        public static readonly Color ColorDanger = new Color(0.722f, 0.227f, 0.180f, 1.0f);       // #B83A2E - Cancelar / eliminar / salir
        public static readonly Color ColorTextDark = new Color(0.165f, 0.086f, 0.039f, 1.0f);     // #2A160A - Texto sobre claro
        /// <summary>
        /// Color de letra legible según el botón: crema sobre madera, rojo o verde; café sobre
        /// dorado, pergamino o tarjetas claras. Evita la letra oscura sobre madera oscura.
        /// </summary>
        public static Color TextOn(Sprite background)
        {
            string name = background != null ? background.name : string.Empty;
            bool dark = name.Contains("secondary") || name.Contains("danger") || name.Contains("success")
                || name.Contains("wood_plaque") || name.Contains("pill_wood");
            return dark ? ColorTextLight : ColorTextDark;
        }

        public static readonly Color ColorTextLight = new Color(1.0f, 0.973f, 0.929f, 1.0f);      // #FFF8ED - Texto sobre madera
        public static readonly Color ColorOverlayDark = new Color(0.071f, 0.035f, 0.016f, 0.45f); // #120904 con alpha 0.45

        // -------------------------------------------------------------
        // Métricas de Microanimaciones
        // -------------------------------------------------------------
        public const float PanelOpenDuration = 0.20f;
        public const float PanelCloseDuration = 0.15f;
        public const float SceneFadeDuration = 0.30f;
        public const float StartPromptPulsePeriod = 1.8f;

        // -------------------------------------------------------------
        // Métricas Táctiles Móviles
        // -------------------------------------------------------------
        public const float MinButtonHeight = 48.0f;
        public const float IdealButtonHeight = 56.0f;
    }
}
