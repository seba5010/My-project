using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.ScriptableObjects
{
    public enum FurnitureCategory
    {
        Mesa,
        Silla,
        Cocina,
        MesaEntrega,
        Sembradero,
        EstacionCrafting,
        Decoracion,
        Pared,
        Piso
    }

    [CreateAssetMenu(fileName = "NewFurniture", menuName = "VillaDelChef/Furniture")]
    public class FurnitureSO : ScriptableObject
    {
        [Header("Identity")]
        public string furnitureID;
        public string furnitureName;
        public FurnitureCategory category;
        public Sprite shopIcon;
        public GameObject prefab;

        [Header("Elaboración explícita (opcional para muebles históricos)")]
        public bool useExplicitCraftStation;
        public CraftingStationType craftStationType;
        public bool useExplicitCookingStation;
        public StationType cookingStationType;

        [Header("Soporte físico V4")]
        public bool requiresWorkSurface;
        public int workSurfaceSlots;
        public string kitchenUtility;

        [Header("Puntos de Apoyo (Sockets VDC-K2)")]
        [Tooltip("Puntos de apoyo opcionales sobre este mueble. Si está vacía, FurnitureSocketHost genera un socket automático 'Cubierta_Auto' usando K1.")]
        public List<FurnitureSocket> sockets = new List<FurnitureSocket>();

        [Header("Superficie (punto de apoyo)")]
        [Tooltip("Margen vertical restado a bounds.max.y para el socket automático 'Cubierta_Auto'. Si es < 0 se usa FurnitureSocketHost.autoTopMargin (0.22).")]
        public float surfaceTopMargin = -1f;
        [Tooltip("Desplazamiento de sortingOrder del socket automático sobre el mueble (se fuerza mínimo 1).")]
        public int surfaceSortingOffset = 1;
        [Tooltip("Altura del plano de apoyo de la mesa sobre el centro visual, en unidades de mundo de la vista 2x2. Si es <= 0 se usa la calibración por tipo de Table (0.25 madera / 0.484375 mantel blanco).")]
        public float surfaceSupportHeight = -1f;

        [Header("Zonification")]
        [Tooltip("Zonas permitidas donde este mueble puede colocarse. Si está vacía, se permite en cualquier zona.")]
        public List<ZoneType> allowedZones = new List<ZoneType>();

        [Header("Cocina modular (escala visual y huella en casillas)")]
        public bool useKitchenModules = true;
        [Tooltip("0 = perfil por tipo de aparato; no cambia sprites ni dimensiones del comedor.")]
        public int kitchenModuleWidth;
        public int kitchenModuleDepth = 1;
        public int GridWidth => KitchenModuleRules.Dimensions(this).x;
        public int GridDepth => KitchenModuleRules.Dimensions(this).y;

        [Header("Grid Size & Dining Capacity")]
        [Tooltip("Width in 1x1 grid cells")]
        public int sizeX = 1;
        [Tooltip("Height in 1x1 grid cells")]
        public int sizeY = 1;
        [Tooltip("Capacidad máxima de comensales / sillas asociadas a esta mesa según su tamaño (ej. 1x1: 2 personas, 2x2: 4 personas, 3x2/4x2: 6 a 8 personas).")]
        public int maxDinersCapacity = 4;

        [Header("Directional Sprites (0° Front/South, 90° East, 180° Back/North, 270° West)")]
        [Tooltip("Vista frontal principal (Frente / Sur / 0°)")]
        public Sprite spriteFront;
        [Tooltip("Vista posterior (Al revés / Espalda / Norte / 180°)")]
        public Sprite spriteBack;
        [Tooltip("Vista lateral derecha (De lado / Este / 90°)")]
        public Sprite spriteSideRight;
        [Tooltip("Vista lateral izquierda (De lado / Oeste / 270°). Si es nulo, se reutiliza spriteSideRight con flip X.")]
        public Sprite spriteSideLeft;

        [Header("Economy & Unlocks")]
        public int cost = 100;
        public int sellPrice = 50;
        public int unlockLevel = 1;
        public int comfortRating = 5;

        [TextArea(2, 3)]
        public string description;

        /// <summary>
        /// Obtiene el sprite correspondiente según el ángulo cardinal de rotación (0, 90, 180, 270),
        /// indicando si se requiere invertir horizontalmente el renderizador (flipX).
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

            // Fallback elegante a frente o shopIcon
            return spriteFront != null ? spriteFront : shopIcon;
        }
    }
}

