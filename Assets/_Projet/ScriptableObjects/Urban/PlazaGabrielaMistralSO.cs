using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// ScriptableObject for Plaza Gabriela Mistral - central plaza of Vicuña city
    /// </summary>
    [CreateAssetMenu(fileName = "newPlazaGabrielaMistral", menuName = "Villa del Chef/Urban/PlazaGabrielaMistral")]
    public class PlazaGabrielaMistralSO : ScriptableObject
    {
        [Header("Plaza Configuration")]
        public string plazaName = "Plaza Gabriela Mistral";
        public Vector2Int plazaSize = new Vector2Int(16, 16); // grid cells
        public List<PlazaElement> plazaElements = new List<PlazaElement>();
        
        [Header("Visual Configuration")]
        public Sprite plazaFloorSprite; // floor_vereda_vicuna.png style
        public Sprite centralFountainSprite;
        public StatueConfig centralStatue;
        public List<LightingConfig> streetLights = new List<LightingConfig>();
        public List<VendorStand> vendorStands = new List<VendorStand>();
        public List<TreeConfig> trees = new List<TreeConfig>();
        public List<BenchConfig> benches = new List<BenchConfig>();
        
        [Header("Quality Settings")]
        public int ppu = 16; // Pixels Per Unit - strict standard
        public string floorTexturePath = "Floor/road_cobblestone_elqui";
        public Color ambientLightColor = new Color(0.85f, 0.75f, 0.65f); // warm colonial light
        
        [System.Serializable]
        public class PlazaElement
        {
            public ElementType type;
            public string assetPath;
            public Vector2Int gridPosition;
            public int rotation; // 0, 90, 180, 270
            public bool isInteractive;
        }
        
        [System.Serializable]
        public class StatueConfig
        {
            public string statueName;
            public Sprite statueSprite;
            public Vector2Int gridPosition;
            public int rotation;
            public bool isFocalPoint; // central statue in plaza
        }
        
        [System.Serializable]
        public class LightingConfig
        {
            public string lightType; // "street_lamp_vicuna"
            public Vector2Int position;
            public int rotation;
            public Color lightColor = new Color(1f, 0.95f, 0.8f); // warm golden light
            public float radius = 5f;
        }
        
        [System.Serializable]
        public class VendorStand
        {
            public string standType; // "food", "crafts", "flowers"
            public Sprite standSprite;
            public Vector2Int position;
            public int rotation;
            public List<string> products = new List<string>();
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
        public class BenchConfig
        {
            public string benchType; // "colonial" - style vicuña
            public Sprite benchSprite;
            public Vector2Int position;
            public int rotation; // which way bench faces
            public bool facesPlazaCenter = true;
        }
    }
}