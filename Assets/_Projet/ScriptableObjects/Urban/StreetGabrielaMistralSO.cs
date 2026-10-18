using UnityEngine;
using System.Collections.Generic;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// ScriptableObject for Gabriela Mistral Street - pedestrian walkway
    /// </summary>
    [CreateAssetMenu(fileName = "newStreetGabrielaMistral", menuName = "Villa del Chef/Urban/StreetGabrielaMistral")]
    public class StreetGabrielaMistralSO : ScriptableObject
    {
        [Header("Street Configuration")]
        public string streetName = "Calle Gabriela Mistral";
        public Vector2Int streetLength = new Vector2Int(25, 10); // grid cells (width x length)
        public List<StreetElement> streetElements = new List<StreetElement>();
        
        [Header("Visual Configuration")]
        public Sprite cobblestoneSprite; // road_cobblestone_elqui.png
        public Sprite sidewalkSprite; // floor_vereda_vicuna.png
        public List<HouseConfig> houses = new List<HouseConfig>();
        public List<StorefrontConfig> storefronts = new List<StorefrontConfig>();
        public List<LightingConfig> streetLights = new List<LightingConfig>();
        public List<TreeConfig> trees = new List<TreeConfig>();
        public List<BougainvilleaPlanters> planters = new List<BougainvilleaPlanters>();
        
        [Header("Quality Settings")]
        public int ppu = 16; // Pixels Per Unit - strict standard
        public Color ambientLightColor = new Color(0.9f, 0.85f, 0.78f);
        
        [System.Serializable]
        public class StreetElement
        {
            public UrbanElementType type;
            public string assetPath;
            public Vector2Int gridPosition;
            public int rotation;
            public bool isInteractive;
        }
        
        [System.Serializable]
        public class HouseConfig
        {
            public string houseStyle; // "colonial_vicuna"
            public Sprite[] houseSprites; // front, back, side variants (3 sprites)
            public Vector2Int gridPosition;
            public int rotation; // 0, 90, 180, 270 - logical grid rotation
            public bool hasFrontDoor = true;
            public bool hasWindows = true;
            public List<string> decorativeElements = new List<string>(); // balconies, etc.
        }
        
        [System.Serializable]
        public class StorefrontConfig
        {
            public string storeType; // "cafe", "tienda", "florist", "service"
            public Sprite storeSprite;
            public Vector2Int position;
            public int rotation;
            public List<string> displayedProducts = new List<string>();
            public bool hasRedCanastilla = false; // traditional red plastic basket with checkered paper
            public bool hasBougainvilleaPlanter = false;
        }
        
        [System.Serializable]
        public class TreeConfig
        {
            public string treeType; // "schinus_molle" - pepper tree
            public Sprite[] treeSprites; // front, back, side variants - 3 sprites minimum
            public Vector2Int gridPosition;
            public int rotation;
            public int uniqueColorCount; // should be 1500-2500
            public bool hasContactShadow = true;
            public bool isOrganicShape = true; // never spherical/domemon
        }
        
        [System.Serializable]
        public class BougainvilleaPlanters
        {
            public string planterType = "decor_planter_bougainvillea";
            public Sprite planterSprite;
            public Vector2Int position;
            public int rotation;
            public Color bougainvilleaColor = new Color(1f, 0.4f, 0.8f); // fuchsia pink
            public int uniqueColorCount; // should be 1500-2500 for flowers
        }
        
        [System.Serializable]
        public class LightingConfig
        {
            public string lightType; // "street_lamp_vicuna"
            public Vector2Int position;
            public int rotation;
            public Color lightColor = new Color(1f, 0.96f, 0.82f); // warm golden
            public float radius = 5f;
        }
    }
}