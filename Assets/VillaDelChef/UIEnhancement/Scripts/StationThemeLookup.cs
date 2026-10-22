using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UIEnhancement
{
    public static class StationThemeLookup
    {
        // Busca temas opcionales en Resources; si no hay asset .asset, usa PNG del paquete.
        public static StationThemePreset Find(StationType station)
        {
            var themes = Resources.LoadAll<StationThemePreset>("VillaDelChef/UIEnhancement/Themes");
            for (int i = 0; i < themes.Length; i++)
                if (themes[i] != null && themes[i].station == station) return themes[i];
            return null;
        }

        public static StationType InferFromTitle(string title)
        {
            string s = (title ?? "").ToLowerInvariant();
            if (s.Contains("parrill")) return StationType.Parrilla;
            if (s.Contains("freidor")) return StationType.Freidora;
            if (s.Contains("cafeter")) return StationType.Cafetera;
            if (s.Contains("horno")) return StationType.Horno;
            if (s.Contains("cocin") || s.Contains("estufa")) return StationType.Cocina;
            if (s.Contains("licuador") || s.Contains("juguer")) return StationType.Juguera;
            if (s.Contains("batidor")) return StationType.Batidora;
            if (s.Contains("microondas")) return StationType.Microondas;
            if (s.Contains("tostador")) return StationType.Tostadora;
            if (s.Contains("hervidor")) return StationType.Hervidor;
            if (s.Contains("congelador")) return StationType.Congelador;
            if (s.Contains("refriger")) return StationType.Refrigerador;
            return StationType.None;
        }

        public static string Key(StationType type)
        {
            switch (type)
            {
                case StationType.Parrilla: return "parrilla";
                case StationType.Horno:
                case StationType.HornoIndustrial: return "horno";
                case StationType.Freidora: return "freidora";
                case StationType.Cafetera: return "cafetera";
                case StationType.Cocina: return "cocina";
                default: return null;
            }
        }
        public static Sprite Background(StationType type)
            => Key(type) == null ? null : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Backgrounds/bg_" + Key(type) + "_scene");
        public static Sprite Icon(StationType type)
            => Key(type) == null ? null : Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Icons/icon_" + Key(type));
    }
}
