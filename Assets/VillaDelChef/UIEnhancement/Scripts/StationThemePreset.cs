using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UIEnhancement
{
    /// <summary>Solo configuración de presentación; nunca modifica StationSO ni el gameplay.</summary>
    [CreateAssetMenu(fileName = "StationThemePreset", menuName = "Villa del Chef/UI Addon/Station Theme")]
    public sealed class StationThemePreset : ScriptableObject
    {
        public StationType station = StationType.Cocina;
        public Sprite background;
        public Sprite icon;
        public Color accent = new Color(0.80f, 0.49f, 0.29f, 1f);
        [Range(0f, 1f)] public float backgroundOpacity = 0.42f;
        [Tooltip("Solo un rótulo; no modifica los nombres de las estaciones en datos.")]
        public string heading = "Cocina";
    }
}
