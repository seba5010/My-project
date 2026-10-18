using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Represents a documentary geographical POI marker in the City of Vicuña.
    /// Preserves metadata from the 2026 investigation (45 POI complement).
    /// </summary>
    [SelectionBase]
    [DisallowMultipleComponent]
    public class VicunaGeoMarker : MonoBehaviour
    {
        [Header("POI Identification")]
        public string markerId = "VIC-000";
        public string poiName = "Punto Documental";
        public string category = "patrimonio";
        public string evidence = "OSM";
        public string status = "punto_documental_NO_huella_edificio";
        public bool isSpecificAsset = false;

        [Header("Geographic Reference")]
        public Vector2 coordinatesLatLon = Vector2.zero;

        private void Reset()
        {
            poiName = gameObject.name;
        }

        public Color GetCategoryColor()
        {
            switch (category.ToLowerInvariant())
            {
                case "patrimonio": return new Color(0.95f, 0.75f, 0.2f, 1f);       // Gold
                case "gastronomia": return new Color(0.95f, 0.45f, 0.2f, 1f);      // Orange / Coral
                case "comercio_servicios": return new Color(0.2f, 0.6f, 0.95f, 1f); // Blue
                case "alojamiento": return new Color(0.7f, 0.35f, 0.9f, 1f);       // Purple / Lavender
                case "educacion": return new Color(0.2f, 0.85f, 0.75f, 1f);        // Cyan / Teal
                case "equipamiento": return new Color(0.9f, 0.25f, 0.25f, 1f);      // Red
                case "espacio_publico": return new Color(0.25f, 0.8f, 0.35f, 1f);   // Green
                default: return new Color(0.6f, 0.65f, 0.7f, 1f);                  // Grey
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Color catCol = GetCategoryColor();
            Gizmos.color = new Color(catCol.r, catCol.g, catCol.b, 0.65f);
            Gizmos.DrawWireSphere(transform.position, 0.6f);

            // Draw a subtle ground ring
            Gizmos.color = new Color(catCol.r, catCol.g, catCol.b, 0.3f);
            Gizmos.DrawWireCube(transform.position, new Vector3(0.8f, 0.3f, 0f));
        }

        private void OnDrawGizmosSelected()
        {
            Color catCol = GetCategoryColor();
            Gizmos.color = catCol;
            Gizmos.DrawSphere(transform.position, 0.35f);

            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = catCol;
            labelStyle.fontStyle = FontStyle.Bold;
            labelStyle.fontSize = 12;

            string labelText = $"[{markerId}] {poiName}\nCat: {category} | Ev: {evidence}";
            Handles.Label(transform.position + new Vector3(0.5f, 0.8f, 0f), labelText, labelStyle);
        }
#endif
    }
}
