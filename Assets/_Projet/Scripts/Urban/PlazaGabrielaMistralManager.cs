using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Building;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Manager for Plaza Gabriela Mistral - handles instantiation, layout and elements of the central plaza
    /// </summary>
    public class PlazaGabrielaMistralManager : MonoBehaviour
    {
        [Header("Configuration")]
        public PlazaGabrielaMistralSO plazaConfig;
        
        [Header("References")]
        public Transform plazaContainer;
        public GridManager gridManager;
        public BuildManager buildManager;
        
        private void Awake()
        {
            if (gridManager == null)
                gridManager = GridManager.Instance != null ? GridManager.Instance : FindAnyObjectByType<GridManager>();
            
            if (buildManager == null)
                buildManager = BuildManager.Instance != null ? BuildManager.Instance : FindAnyObjectByType<BuildManager>();
            
            if (plazaContainer == null)
                plazaContainer = transform;
            
            InitializePlaza();
        }
        
        public void InitializePlaza()
        {
            if (plazaConfig == null) return;
            
            // 1. Plaza Floor
            if (plazaConfig.plazaFloorSprite != null)
            {
                GameObject floor = new GameObject("PlazaFloor");
                floor.transform.parent = plazaContainer;
                floor.transform.localPosition = Vector3.zero;
                SpriteRenderer sr = floor.AddComponent<SpriteRenderer>();
                sr.sprite = plazaConfig.plazaFloorSprite;
                sr.sortingOrder = -5;
                sr.color = Color.white;
            }
            
            // 2. Central Fountain / Mistral Monument
            if (plazaConfig.centralFountainSprite != null)
            {
                GameObject fountain = new GameObject("CentralFountain");
                fountain.transform.parent = plazaContainer;
                fountain.transform.position = GetWorldPos(new Vector2Int(0, 0));
                SpriteRenderer sr = fountain.AddComponent<SpriteRenderer>();
                sr.sprite = plazaConfig.centralFountainSprite;
                sr.sortingOrder = 5;
                
                CircleCollider2D col = fountain.AddComponent<CircleCollider2D>();
                col.radius = 1.2f;
            }
            
            // 3. Central Statue
            if (plazaConfig.centralStatue != null && plazaConfig.centralStatue.statueSprite != null)
            {
                GameObject statue = new GameObject("CentralStatue");
                statue.transform.parent = plazaContainer;
                statue.transform.position = GetWorldPos(plazaConfig.centralStatue.gridPosition);
                StatueVisualizer sv = statue.AddComponent<StatueVisualizer>();
                sv.statueConfig = plazaConfig.centralStatue;
            }
            
            // 4. Street Lights
            if (plazaConfig.streetLights != null)
            {
                foreach (var light in plazaConfig.streetLights)
                {
                    GameObject lightObj = new GameObject($"StreetLight_{light.position.x}_{light.position.y}");
                    lightObj.transform.parent = plazaContainer;
                    lightObj.transform.position = GetWorldPos(light.position);
                    
                    Light2DConfig lcd = lightObj.AddComponent<Light2DConfig>();
                    lcd.lightColor = light.lightColor;
                    lcd.radius = light.radius;
                    lcd.lightType = light.lightType;
                }
            }
            
            // 5. Trees (Pimientos / Palmeras)
            if (plazaConfig.trees != null)
            {
                foreach (var tree in plazaConfig.trees)
                {
                    GameObject treeObj = new GameObject($"Tree_{tree.treeType}_{tree.gridPosition.x}_{tree.gridPosition.y}");
                    treeObj.transform.parent = plazaContainer;
                    treeObj.transform.position = GetWorldPos(tree.gridPosition);
                    
                    TreeVisualizer tv = treeObj.AddComponent<TreeVisualizer>();
                    tv.treeConfig = tree;
                }
            }
            
            // 6. Benches
            if (plazaConfig.benches != null)
            {
                foreach (var bench in plazaConfig.benches)
                {
                    GameObject benchObj = new GameObject($"Bench_{bench.benchType}_{bench.position.x}_{bench.position.y}");
                    benchObj.transform.parent = plazaContainer;
                    benchObj.transform.position = GetWorldPos(bench.position);
                    
                    BenchVisualizer bv = benchObj.AddComponent<BenchVisualizer>();
                    bv.benchConfig = bench;
                }
            }
            
            // 7. Vendor Stands (Pueblito de Artesanos / Puestos)
            if (plazaConfig.vendorStands != null)
            {
                foreach (var stand in plazaConfig.vendorStands)
                {
                    GameObject standObj = new GameObject($"VendorStand_{stand.standType}_{stand.position.x}_{stand.position.y}");
                    standObj.transform.parent = plazaContainer;
                    standObj.transform.position = GetWorldPos(stand.position);
                    
                    VendorStandVisualizer vsv = standObj.AddComponent<VendorStandVisualizer>();
                    vsv.standConfig = stand;
                }
            }
        }
        
        public Vector3 GetWorldPos(Vector2Int gridPos)
        {
            if (gridManager != null)
            {
                return gridManager.GridToWorld(gridPos);
            }
            return new Vector3(gridPos.x * 1f, gridPos.y * 1f, 0f);
        }
    }
    
    /// <summary>
    /// Light configuration for street lamps in Vicuña
    /// </summary>
    public class Light2DConfig : MonoBehaviour
    {
        public Color lightColor = new Color(1f, 0.95f, 0.8f);
        public float radius = 5f;
        public string lightType = "street_lamp_vicuna";
        
        private void Awake()
        {
            // Optional visual light halo
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = gameObject.AddComponent<SpriteRenderer>();
            }
            
            Sprite lampSprite = (Resources.Load<Sprite>("Art/Environment/street_lamp_vicuna") is var spriteRef && spriteRef != null ? spriteRef 
                : Resources.Load<Sprite>("street_lamp_vicuna"));
            if (lampSprite != null)
            {
                sr.sprite = lampSprite;
                sr.sortingOrder = 8;
            }
        }
    }
    
    /// <summary>
    /// Visualizer for the central statue / memorial
    /// </summary>
    public class StatueVisualizer : MonoBehaviour
    {
        public PlazaGabrielaMistralSO.StatueConfig statueConfig;
        
        private void Awake()
        {
            if (statueConfig != null && statueConfig.statueSprite != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = statueConfig.statueSprite;
                sr.sortingOrder = 10;
                sr.color = Color.white;
            }
        }
    }
    
    /// <summary>
    /// Visualizer for trees with organic shapes and contact shadows
    /// </summary>
    public class TreeVisualizer : MonoBehaviour
    {
        public PlazaGabrielaMistralSO.TreeConfig treeConfig;
        
        private void Awake()
        {
            if (treeConfig != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
                
                sr.sortingOrder = 12;
                sr.color = Color.white;
                
                if (treeConfig.treeSprites != null && treeConfig.treeSprites.Length > 0 && treeConfig.treeSprites[0] != null)
                {
                    sr.sprite = treeConfig.treeSprites[0];
                }
                
                // Add soft trunk collider at base
                CircleCollider2D col = GetComponent<CircleCollider2D>();
                if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
                col.radius = 0.35f;
                col.offset = new Vector2(0f, -0.6f);
            }
        }
    }
    
    /// <summary>
    /// Visualizer for colonial benches
    /// </summary>
    public class BenchVisualizer : MonoBehaviour
    {
        public PlazaGabrielaMistralSO.BenchConfig benchConfig;
        
        private void Awake()
        {
            if (benchConfig != null && benchConfig.benchSprite != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = benchConfig.benchSprite;
                sr.sortingOrder = 4;
                sr.color = Color.white;
                
                BoxCollider2D col = GetComponent<BoxCollider2D>();
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.2f, 0.4f);
            }
        }
    }
    
    /// <summary>
    /// Visualizer for vendor stands
    /// </summary>
    public class VendorStandVisualizer : MonoBehaviour
    {
        public PlazaGabrielaMistralSO.VendorStand standConfig;
        
        private void Awake()
        {
            if (standConfig != null && standConfig.standSprite != null)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
                sr.sprite = standConfig.standSprite;
                sr.sortingOrder = 6;
                sr.color = Color.white;
                
                BoxCollider2D col = GetComponent<BoxCollider2D>();
                if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.8f, 1.2f);
            }
        }
    }
}