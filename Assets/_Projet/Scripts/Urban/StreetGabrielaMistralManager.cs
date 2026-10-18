using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Building;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Manager for Gabriela Mistral Street - pedestrian walkway on the north side of the plaza
    /// </summary>
    public class StreetGabrielaMistralManager : MonoBehaviour
    {
        [Header("Configuration")]
        public StreetGabrielaMistralSO streetConfig;
        
        [Header("References")]
        public Transform streetContainer;
        public GridManager gridManager;
        public BuildManager buildManager;
        
        private void Awake()
        {
            if (gridManager == null)
                gridManager = GridManager.Instance != null ? GridManager.Instance : FindAnyObjectByType<GridManager>();
            
            if (buildManager == null)
                buildManager = BuildManager.Instance != null ? BuildManager.Instance : FindAnyObjectByType<BuildManager>();
            
            if (streetContainer == null)
                streetContainer = transform;
            
            InitializeStreet();
        }
        
        public void InitializeStreet()
        {
            if (streetConfig == null) return;
            
            // 1. Cobblestone street floor
            if (streetConfig.cobblestoneSprite != null)
            {
                GameObject streetFloor = new GameObject("GabrielaMistralStreetFloor");
                streetFloor.transform.parent = streetContainer;
                streetFloor.transform.localPosition = Vector3.zero;
                SpriteRenderer sr = streetFloor.AddComponent<SpriteRenderer>();
                sr.sprite = streetConfig.cobblestoneSprite;
                sr.sortingOrder = -6;
                sr.color = Color.white;
            }
            
            // 2. Sidewalk (Vereda de Vicuña)
            if (streetConfig.sidewalkSprite != null)
            {
                GameObject sidewalk = new GameObject("GabrielaMistralSidewalk");
                sidewalk.transform.parent = streetContainer;
                sidewalk.transform.localPosition = new Vector3(0, 1f, 0);
                SpriteRenderer sr = sidewalk.AddComponent<SpriteRenderer>();
                sr.sprite = streetConfig.sidewalkSprite;
                sr.sortingOrder = -5;
                sr.color = Color.white;
            }
            
            // 3. Houses / Colonial facades
            if (streetConfig.houses != null)
            {
                foreach (var house in streetConfig.houses)
                {
                    GameObject houseObj = new GameObject($"House_Mistral_{house.houseStyle}_{house.gridPosition.x}_{house.gridPosition.y}");
                    houseObj.transform.parent = streetContainer;
                    houseObj.transform.position = GetWorldPos(house.gridPosition);
                    
                    HouseVisualizer hv = houseObj.AddComponent<HouseVisualizer>();
                    hv.mistralConfig = house;
                }
            }
            
            // 4. Storefronts
            if (streetConfig.storefronts != null)
            {
                foreach (var storefront in streetConfig.storefronts)
                {
                    GameObject storeObj = new GameObject($"Storefront_Mistral_{storefront.storeType}_{storefront.position.x}_{storefront.position.y}");
                    storeObj.transform.parent = streetContainer;
                    storeObj.transform.position = GetWorldPos(storefront.position);
                    
                    StorefrontVisualizer sfv = storeObj.AddComponent<StorefrontVisualizer>();
                    sfv.mistralConfig = storefront;
                }
            }
            
            // 5. Bougainvillea planters
            if (streetConfig.planters != null)
            {
                foreach (var planter in streetConfig.planters)
                {
                    GameObject planterObj = new GameObject($"Planter_Mistral_{planter.position.x}_{planter.position.y}");
                    planterObj.transform.parent = streetContainer;
                    planterObj.transform.position = GetWorldPos(planter.position);
                    
                    PlanterVisualizer pv = planterObj.AddComponent<PlanterVisualizer>();
                    pv.planterConfig = planter;
                }
            }
            
            // 6. Trees
            if (streetConfig.trees != null)
            {
                foreach (var tree in streetConfig.trees)
                {
                    GameObject treeObj = new GameObject($"StreetTree_Mistral_{tree.treeType}_{tree.gridPosition.x}_{tree.gridPosition.y}");
                    treeObj.transform.parent = streetContainer;
                    treeObj.transform.position = GetWorldPos(tree.gridPosition);
                    
                    TreeVisualizer tv = treeObj.AddComponent<TreeVisualizer>();
                    PlazaGabrielaMistralSO.TreeConfig tc = new PlazaGabrielaMistralSO.TreeConfig
                    {
                        treeType = tree.treeType,
                        treeSprites = tree.treeSprites,
                        gridPosition = tree.gridPosition,
                        rotation = tree.rotation,
                        uniqueColorCount = tree.uniqueColorCount,
                        hasContactShadow = tree.hasContactShadow
                    };
                    tv.treeConfig = tc;
                }
            }
            
            // 7. Street Lights
            if (streetConfig.streetLights != null)
            {
                foreach (var light in streetConfig.streetLights)
                {
                    GameObject lightObj = new GameObject($"StreetLight_Mistral_{light.position.x}_{light.position.y}");
                    lightObj.transform.parent = streetContainer;
                    lightObj.transform.position = GetWorldPos(light.position);
                    
                    Light2DConfig lcd = lightObj.AddComponent<Light2DConfig>();
                    lcd.lightColor = light.lightColor;
                    lcd.radius = light.radius;
                    lcd.lightType = light.lightType;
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
}