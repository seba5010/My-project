using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum StationType
    {
        None = -1,
        Cocina = 0,
        Parrilla = 1,
        Horno = 2,
        Freidora = 3,
        Cafetera = 4,
        MesaPreparacion = 5,
        Refrigerador = 6,
        MesaEntrega = 7,
        Fregadero = 8,
        Congelador = 9,
        Microondas = 10,
        HornoIndustrial = 11,
        Batidora = 12,
        Juguera = 13,
        Tostadora = 14,
        Hervidor = 15
    }

    [CreateAssetMenu(fileName = "NewStation", menuName = "VillaDelChef/Station")]
    public class StationSO : ScriptableObject
    {
        [Header("Directional Sprites (0° Front/South, 90° East, 180° Back/North, 270° West)")]
        [Tooltip("Vista frontal principal (Frente / Sur / 0°)")]
        public Sprite spriteFront;
        [Tooltip("Vista posterior (Al revés / Espalda / Norte / 180°)")]
        public Sprite spriteBack;
        [Tooltip("Vista lateral derecha (De lado / Este / 90°)")]
        public Sprite spriteSideRight;
        [Tooltip("Vista lateral izquierda (De lado / Oeste / 270°). Si es nulo, se reutiliza spriteSideRight con flip X.")]
        public Sprite spriteSideLeft;

        [Header("Station Details")]
        public string stationID;
        public string stationName;
        public StationType stationType;
        public Sprite icon;
        public int unlockLevel = 1;
        [TextArea(2, 4)]
        public string description;

        [Header("Puntos de Apoyo (Sockets VDC-K2)")]
        [Tooltip("Puntos de apoyo opcionales sobre esta estación. Si está vacía, FurnitureSocketHost genera un socket automático 'Cubierta_Auto' usando K1.")]
        public List<FurnitureSocket> sockets = new List<FurnitureSocket>();

        [Header("Superficie (punto de apoyo)")]
        [Tooltip("Margen vertical restado a bounds.max.y para el socket automático 'Cubierta_Auto'. Si es < 0 se usa FurnitureSocketHost.autoTopMargin (0.22).")]
        public float surfaceTopMargin = -1f;
        [Tooltip("Desplazamiento de sortingOrder del socket automático sobre la estación (se fuerza mínimo 1).")]
        public int surfaceSortingOffset = 1;

        /// <summary>
        /// Obtiene el sprite correspondiente según el ángulo cardinal de rotación (0, 90, 180, 270).
        /// </summary>
        public Sprite GetDirectionalSprite(int rotationDegrees, out bool flipX)
        {
            flipX = false;
            int rot = ((rotationDegrees % 360) + 360) % 360;

            switch (rot)
            {
                case 90:
                    if (spriteSideRight != null) return spriteSideRight;
                    if (spriteSideLeft != null) { flipX = true; return spriteSideLeft; }
                    break;
                case 180:
                    if (spriteBack != null) return spriteBack;
                    break;
                case 270:
                    if (spriteSideLeft != null) return spriteSideLeft;
                    if (spriteSideRight != null) { flipX = true; return spriteSideRight; }
                    break;
                case 0:
                default:
                    if (spriteFront != null) return spriteFront;
                    break;
            }

            return spriteFront != null ? spriteFront : icon;
        }
    }
}

