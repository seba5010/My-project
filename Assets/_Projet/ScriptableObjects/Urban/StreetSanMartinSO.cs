using UnityEngine;
using System.Collections.Generic;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// ScriptableObject for San Martín Street - colonial street leading to plaza
    /// </summary>
    [CreateAssetMenu(fileName = "newStreetSanMartin", menuName = "Villa del Chef/Urban/StreetSanMartin")]
    public class StreetSanMartinSO : ScriptableObject
    {
        [Header("Street Configuration")]
        public string streetName = "Calle San Martín";
        public Vector2Int streetLength = new Vector2Int(20, 8); // grid cells (width x length)
        public List<StreetElement> streetElements = new List<StreetElement>();
        
        [Header("Visual Configuration")]
        public Sprite cobblestoneSprite; // road_cobblestone_elqui.png
        public Sprite sidewalkSprite; // floor_vereda_vicuna.png
        public List<HouseConfig> houses = new List<HouseConfig>();
        public List<LightingConfig> streetLights = new List<LightingConfig>();
        public List<TreeConfig> trees = new List<TreeConfig>();
        public List<StorefrontConfig> storefronts = new List<StorefrontConfig>();
        
        [Header("Quality Settings")]
        public int ppu = 16; // Pixels Per Unit - strict standard
        public Color ambientLightColor = new Color(0.88f, 0.82f, 0.72f);
        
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
            public bool hasPirkaWall = false; // stone wall if applicable
            public List<string> decorativeElements = new List<string>(); // balconies, etc.
        }
        
        [System.Serializable]
        public class StorefrontConfig
        {
            public string storeType; // "bakery", "butcher", "greengrocer", "cafe"
            public Sprite storeSprite;
            public Vector2Int position;
            public int rotation;
            public List<string> displayedProducts = new List<string>();
        }
        
        [System.Serializable]
        public class TreeConfig
        {
            public string treeType; // "schinus_molle" - pepper tree
            public Sprite[] treeSprites; // front, back, side variants
            public Vector2Int gridPosition;
            public int rotation;
            public int uniqueColorCount; // should be 1500-2500
            public bool hasContactShadow = true;
        }
        
        [System.Serializable]
        public class LightingConfig
        {
            public string lightType; // "street_lamp_vicuna"
            public Vector2Int position;
            public int rotation;
            public Color lightColor = new Color(1f, 0.95f, 0.8f);
            public float radius = 5f;
        }
    }
}