#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Building;
using VillaDelChef.NPC;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Reparación integral e idempotente de posicionamiento, colisionadores, sprites faltantes,
    /// pavimentación de cemento gris (R16), conversión de mosaicos exteriores estáticos a
    /// Tilemap (SRPBatch) y sincronización entre 02_Restaurant, 04_ShopInterior y 02_Restaurant_Plaza.
    /// </summary>
    public static class ScenePositioningAndTilemapRepairEditor
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string TileAssetsFolder = "Assets/_Projet/Art/Environment/Tiles/Tilemaps";

        private static readonly Dictionary<string, Vector3> CanonicalCityBuildingPositions = new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            { "Landmark_Municipalidad_Vicuna",        new Vector3(9.5f, 37.5f, 0f) },
            { "Landmark_Torre_Bauer",                 new Vector3(15.5f, 38.0f, 0f) },
            { "Landmark_Iglesia_Inmaculada_Concepcion", new Vector3(29.5f, 38.0f, 0f) },
            { "Landmark_Museo_Arte_Sacro",            new Vector3(36.5f, 37.5f, 0f) },
            { "Landmark_Pueblito_de_los_Artesanos",   new Vector3(43.5f, 37.5f, 0f) },
            { "Store_Heladeria_La_Bilbaina",          new Vector3(50.5f, 37.5f, 0f) },
            { "Casona_Colonial_1",                    new Vector3(57.0f, 37.5f, 0f) },
            { "Hotel_Terral_and_Spa",                 new Vector3(13.8f, 9.2f, 0f) },
            { "Landmark_Teatro_Municipal",            new Vector3(13.8f, 16.6f, 0f) },
            { "Store_Farmacia_Cruz_Verde",            new Vector3(28.5f, -7.5f, 0f) },
            { "Casona_Colonial_6",                    new Vector3(35.5f, -7.5f, 0f) },
            { "Landmark_Casa_de_la_Cultura",          new Vector3(42.5f, -7.5f, 0f) },
            { "Casona_Colonial_5",                    new Vector3(50.0f, -7.5f, 0f) }
        };

        /// <summary>Entrada para ejecución desde Unity -batchmode -executeMethod.</summary>
        public static void RunBatch()
        {
            ApplyAllFixes();
        }

        /// <summary>
        /// L4-12: solo elimina los muros obsoletos Bulevar_Bounds_* y clones Store_store_* de 02_Restaurant,
        /// sin ejecutar el resto de reparaciones masivas. Uso: -batchmode -quit -executeMethod.
        /// </summary>
        public static void RemoveObsoleteBulevarBoundsBatch()
        {
            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] No se pudo abrir 02_Restaurant.unity.");
                return;
            }
            RemoveStrayStoreClonesAndBounds(restaurant);
            RepairFencesAndGarden(restaurant); // cercas Fence_Rustic_Garden_34..40 que invadían el comedor
            RepairFloatingCropPlotVisual(restaurant); // PlantVisual de CropPlot_18_17 desplazado al comedor
            RepairExpansionSigns(restaurant);
            RepairKitchenPropsAndDispatch(restaurant);   // canon R13/R18: especiero, carrito (6.5,-10.5) x0.18
            RepairKitchenStationsAndFloor(restaurant);   // Floor_Kitchen -30, DeliveryCounter (20,1), colliders de estaciones
            EnsureChefMatiasCollider(restaurant);
            EditorSceneManager.MarkSceneDirty(restaurant);
            bool saved = EditorSceneManager.SaveScene(restaurant);
            Debug.Log($"[SceneRepair] Bulevar_Bounds obsoletos eliminados; guardado={saved}.");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Aplicar Reparacion Espacial y Tilemap", false, 199)]
        public static void ApplyAllFixes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SceneRepair] Sal de Play Mode antes de ejecutar la reparación.");
                return;
            }

            // 1. Alinear tiendas exteriores (Y=21, X=-18..18), Marina/Don Amaro y colliders NPC
            bool storefrontsOk = ShopDoorSetupEditor.SetupStorefrontsInternal();
            if (!storefrontsOk)
            {
                Debug.LogWarning("[SceneRepair] ShopDoorSetupEditor reportó incidencias; continuando reparación de escena.");
            }

            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] No se pudo abrir 02_Restaurant.unity.");
                return;
            }

            // 2. Reparaciones interiores, huerta, props, estaciones y pavimentos de cemento
            RepairFencesAndGarden(restaurant);
            RepairExpansionSigns(restaurant);
            RepairFloatingCropPlotVisual(restaurant);
            RepairKitchenPropsAndDispatch(restaurant);
            RepairKitchenStationsAndFloor(restaurant);
            RepairExteriorCementAndCameras(restaurant);
            RemoveStrayStoreClonesAndBounds(restaurant);
            EnsureChefMatiasCollider(restaurant);

            // 3. Resolver colisiones urbanas de [City_Vicuna_World] y convertir mosaicos a Tilemap SRPBatch
            RepairCityWorldOverlapsAndStacks(restaurant);
            ConvertCityStaticTilesToTilemap(restaurant);

            EditorSceneManager.MarkSceneDirty(restaurant);
            bool savedRestaurant = EditorSceneManager.SaveScene(restaurant);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SceneRepair] 02_Restaurant reparado y guardado={savedRestaurant}.");

            // 4. Rehornear los 8 interiores de 04_ShopInterior.unity (colliders compensados + Don Amaro/Lucas/Sofia/Elena)
            ShopInteriorBakeEditor.BakeAllShopInteriors(false);

            // 5. Sincronizar 02_Restaurant_Plaza.unity desde la escena funcional reparada
            PlazaRestaurantSceneBuilder.RewriteFromFunctionalRestaurant();

            // 6. Optimizar configuraciones SpriteAtlasV2 para Pixel Art + Android ASTC/RGBA32
            OptimizeSpriteAtlases();

            Debug.Log("[SceneRepair] Reparación integral + horneado de tiendas + sincronización de plaza + atlases completados.");
        }

        private static void RepairFencesAndGarden(Scene scene)
        {
            var allTransforms = GetAllTransforms(scene);

            // Eliminar cercas que invaden el comedor (Fence_Rustic_Garden_34..40 o cualquiera dentro X > -8.6 & X < 8.6)
            for (int i = 34; i <= 40; i++)
            {
                GameObject fence = FindInList(allTransforms, $"Fence_Rustic_Garden_{i}");
                if (fence != null) Object.DestroyImmediate(fence);
            }

            // Corregir Fence_32 y Fence_33 que pisaban Wall_Left (-8.5): moverlas al borde NW (-21,2) y (-20,2)
            GameObject fence32 = FindInList(allTransforms, "Fence_Rustic_Garden_32");
            if (fence32 != null)
            {
                fence32.transform.position = new Vector3(-21f, 2f, 0f);
                EditorUtility.SetDirty(fence32);
            }
            GameObject fence33 = FindInList(allTransforms, "Fence_Rustic_Garden_33");
            if (fence33 != null)
            {
                fence33.transform.position = new Vector3(-20f, 2f, 0f);
                EditorUtility.SetDirty(fence33);
            }

            // Guard adicional: ninguna cerca rústica debe permanecer dentro del muro oeste/comedor (X in [-8.4, 8.4], Y in [-11.5, 5.5])
            foreach (Transform t in GetAllTransforms(scene))
            {
                if (t == null) continue;
                if (!t.name.StartsWith("Fence_Rustic_Garden_", StringComparison.Ordinal)) continue;
                Vector3 p = t.position;
                if (p.x > -8.5f && p.x < 8.5f && p.y > -12f && p.y < 6f)
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }
        }

        private static void RepairExpansionSigns(Scene scene)
        {
            var all = GetAllTransforms(scene);
            GameObject terraceSign = FindInList(all, "ExpansionSign_exp_terrace");
            if (terraceSign != null)
            {
                terraceSign.transform.position = new Vector3(-14.0f, -8.5f, 0f);
                EditorUtility.SetDirty(terraceSign);
            }

            GameObject craftingSign = FindInList(all, "ExpansionSign_exp_crafting");
            if (craftingSign != null)
            {
                craftingSign.transform.position = new Vector3(10.5f, 4.5f, 0f);
                EditorUtility.SetDirty(craftingSign);
            }
        }

        private static void RepairFloatingCropPlotVisual(Scene scene)
        {
            var all = GetAllTransforms(scene);
            GameObject plot = FindInList(all, "CropPlot_18_17");
            if (plot == null) return;

            Transform plantVisual = plot.transform.Find("PlantVisual");
            if (plantVisual != null)
            {
                plantVisual.localPosition = new Vector3(0f, 0.25f, 0f);
                plantVisual.localScale = new Vector3(0.85f, 0.85f, 1f);
                SpriteRenderer sr = plantVisual.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sprite = null;
                    EditorUtility.SetDirty(sr);
                }
                EditorUtility.SetDirty(plantVisual.gameObject);
            }
        }

        private static void RepairKitchenPropsAndDispatch(Scene scene)
        {
            var all = GetAllTransforms(scene);

            AssignSprite(FindInList(all, "Prop_SpiceShelf_Low"),
                "Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png", 5);
            AssignSprite(FindInList(all, "Prop_DishCounterBase"),
                "Assets/_Projet/Art/Furniture/Kitchen/Counters/counter_kitchen_steel_cabinet.png", 2);

            GameObject cart = FindInList(all, "Prop_CartService");
            if (cart != null)
            {
                cart.transform.position = new Vector3(6.5f, -10.5f, 0f);
                cart.transform.localRotation = Quaternion.identity;
                cart.transform.localScale = Vector3.one * 0.18f;
                SpriteRenderer csr = cart.GetComponent<SpriteRenderer>();
                if (csr != null) csr.sortingOrder = 4;
                EditorUtility.SetDirty(cart);
            }

            GameObject plantDispatch = FindInList(all, "Prop_Plant_Dispatch");
            if (plantDispatch != null)
            {
                plantDispatch.transform.position = new Vector3(7.60f, -10.15f, 0f);
                plantDispatch.transform.localScale = Vector3.one * 0.75f;
                SpriteRenderer psr = plantDispatch.GetComponent<SpriteRenderer>();
                if (psr != null) psr.sortingOrder = 4;
                EditorUtility.SetDirty(plantDispatch);
            }
        }

        private static void RepairKitchenStationsAndFloor(Scene scene)
        {
            var all = GetAllTransforms(scene);

            // Floor_Kitchen sortingOrder = -30 (paridad con Floor_Dining per R16)
            GameObject floorKitchen = FindInList(all, "Floor_Kitchen");
            if (floorKitchen != null)
            {
                SpriteRenderer fsr = floorKitchen.GetComponent<SpriteRenderer>();
                if (fsr != null)
                {
                    fsr.sortingOrder = -30;
                    EditorUtility.SetDirty(fsr);
                }
            }

            // DeliveryCounter: alinear a 2x1 en (20,1) -> world (5.0, -10.5) libre de Prop_CartService (6.5, -10.5)
            DeliveryCounter counter = UnityEngine.Object.FindAnyObjectByType<DeliveryCounter>(FindObjectsInactive.Include);
            if (counter != null)
            {
                counter.gridPosition = new Vector2Int(20, 1);
                counter.transform.position = new Vector3(5.0f, -10.5f, 0f);
                if (counter.furnitureData != null)
                {
                    counter.furnitureData.sizeX = 2;
                    counter.furnitureData.kitchenModuleWidth = 2;
                    EditorUtility.SetDirty(counter.furnitureData);
                }
                BoxCollider2D dcCol = counter.GetComponent<BoxCollider2D>();
                if (dcCol != null)
                {
                    dcCol.size = new Vector2(1.85f, 0.82f);
                    dcCol.offset = Vector2.zero;
                    dcCol.isTrigger = false;
                    EditorUtility.SetDirty(dcCol);
                }
                EditorUtility.SetDirty(counter.gameObject);
            }

            // Ajustar BoxCollider2D serializados de todas las estaciones de cocina al tamaño de su grilla (sin invadir pasillo ni vecinos)
            foreach (GridObject obj in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<GridObject>(true)))
            {
                if (obj == null) continue;
                string nm = obj.gameObject.name;
                bool isStation = nm.StartsWith("Station_", StringComparison.Ordinal) ||
                                 nm.StartsWith("CraftingStation_", StringComparison.Ordinal) ||
                                 obj is DeliveryCounter;
                if (!isStation) continue;

                BoxCollider2D col = obj.GetComponent<BoxCollider2D>();
                if (col == null) col = obj.gameObject.AddComponent<BoxCollider2D>();
                float w = Mathf.Max(0.75f, obj.CurrentSizeX * 0.90f);
                float h = Mathf.Max(0.75f, obj.CurrentSizeY * 0.82f);
                col.size = new Vector2(w, h);
                col.offset = Vector2.zero;
                col.isTrigger = false;
                EditorUtility.SetDirty(col);
                EditorUtility.SetDirty(obj.gameObject);
            }
        }

        private static void RepairExteriorCementAndCameras(Scene scene)
        {
            Sprite cement = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_cement_vicuna.png");
            if (cement != null)
            {
                foreach (Transform t in GetAllTransforms(scene))
                {
                    if (t == null) continue;
                    string nm = t.name;
                    if (nm == "Entrance_Cobblestone_Walkway" || nm.StartsWith("Floor_Exterior_Ground", StringComparison.Ordinal))
                    {
                        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                        if (sr != null)
                        {
                            sr.sprite = cement;
                            EditorUtility.SetDirty(sr);
                        }
                    }
                }
            }

            foreach (Camera cam in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Camera>(true)))
            {
                if (cam == null) continue;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                EditorUtility.SetDirty(cam);
            }
        }

        private static void RemoveStrayStoreClonesAndBounds(Scene scene)
        {
            foreach (Transform t in GetAllTransforms(scene))
            {
                if (t == null) continue;
                string nm = t.name;
                if (nm.StartsWith("Store_store_", StringComparison.Ordinal) ||
                    nm == "Bulevar_Bounds_North" ||
                    nm == "Bulevar_Bounds_South")
                {
                    Object.DestroyImmediate(t.gameObject);
                }
            }
        }

        private static void EnsureChefMatiasCollider(Scene scene)
        {
            GameObject matias = FindInList(GetAllTransforms(scene), "NPC_Chef_Matias");
            if (matias == null) return;

            NPCController ctrl = matias.GetComponent<NPCController>();
            if (ctrl != null)
            {
                ctrl.EnsureWorldInteractionCollider(new Vector2(1.4f, 1.8f), new Vector2(0f, 0.4f));
                EditorUtility.SetDirty(matias);
            }
            else
            {
                BoxCollider2D col = matias.GetComponent<BoxCollider2D>();
                if (col == null) col = matias.AddComponent<BoxCollider2D>();
                float sx = Mathf.Max(0.005f, Mathf.Abs(matias.transform.localScale.x));
                float sy = Mathf.Max(0.005f, Mathf.Abs(matias.transform.localScale.y));
                col.isTrigger = true;
                col.size = new Vector2(1.4f / sx, 1.8f / sy);
                col.offset = new Vector2(0f, 0.4f / sy);
                EditorUtility.SetDirty(matias);
            }
        }

        private static void RepairCityWorldOverlapsAndStacks(Scene scene)
        {
            var all = GetAllTransforms(scene);
            GameObject cityRoot = FindInList(all, "[City_Vicuna_World]");
            if (cityRoot == null) return;

            // 1. Reubicar edificios/hitos con separaciones sin solapes ni invasión de veredas/tiendas
            foreach (var kv in CanonicalCityBuildingPositions)
            {
                GameObject building = FindInList(all, kv.Key);
                if (building != null)
                {
                    building.transform.position = kv.Value;
                    EditorUtility.SetDirty(building);
                }
            }

            // 2. Deduplicar props y mosaicos idénticos superpuestos (dist < 0.25f)
            var cityChildren = cityRoot.GetComponentsInChildren<Transform>(true)
                .Where(t => t != null && t.gameObject != cityRoot && t.gameObject.activeInHierarchy)
                .ToList();

            var seenByName = new Dictionary<string, List<Vector2>>(StringComparer.Ordinal);
            var toDestroy = new List<GameObject>();
            foreach (Transform t in cityChildren)
            {
                string nm = t.name;
                bool isDedupTarget = nm == "StreetLamp_Vicuna" || nm == "Banca_Colonial_Vicuna" ||
                                     nm == "Pirca_Elqui" || nm == "Planter_Bougainvillea" ||
                                     nm == "City_TrashBin" || nm == "StreetSign_Vicuna" ||
                                     nm.StartsWith("PlazaTile_", StringComparison.Ordinal) ||
                                     nm.StartsWith("Plaza_Tile", StringComparison.Ordinal);
                if (!isDedupTarget) continue;

                Vector2 p = t.position;
                if (!seenByName.TryGetValue(nm, out var list))
                {
                    list = new List<Vector2>();
                    seenByName[nm] = list;
                }
                if (list.Any(existing => Vector2.Distance(existing, p) < 0.25f))
                {
                    toDestroy.Add(t.gameObject);
                }
                else
                {
                    list.Add(p);
                }
            }
            foreach (GameObject dup in toDestroy)
            {
                if (dup != null) Object.DestroyImmediate(dup);
            }

            // 3. Desapilar props distintos que comparten coordenada (d < 0.90f)
            var props = cityRoot.GetComponentsInChildren<Transform>(true)
                .Where(t => t != null && t.gameObject != cityRoot && t.gameObject.activeInHierarchy && IsCityFurnitureProp(t.name))
                .ToList();

            var occupied = new List<Vector2>();
            // Primero anclar Bancas y Faroles como referencia espacial primaria
            var orderedProps = props
                .OrderBy(p => p.name == "Banca_Colonial_Vicuna" ? 0 :
                              p.name == "StreetLamp_Vicuna" ? 1 :
                              p.name == "Pirca_Elqui" ? 2 :
                              p.name == "Planter_Bougainvillea" ? 3 :
                              p.name == "City_TrashBin" ? 4 : 5)
                .ToList();

            Vector2[] candidateOffsets =
            {
                Vector2.zero,
                new Vector2(1.25f, 0f),
                new Vector2(-1.25f, 0f),
                new Vector2(0f, -1.35f),
                new Vector2(0f, 1.35f),
                new Vector2(1.25f, 1.15f),
                new Vector2(-1.25f, 1.15f),
                new Vector2(1.25f, -1.25f),
                new Vector2(-1.25f, -1.25f),
                new Vector2(2.2f, 0f),
                new Vector2(-2.2f, 0f)
            };

            foreach (Transform prop in orderedProps)
            {
                Vector2 basePos = prop.position;
                Vector2 chosen = basePos;

                // Si Pirca coincide con Banca o Farol, desplazar de inmediato fuera del mismo tile
                Vector2 preferredDelta = prop.name == "City_TrashBin" ? new Vector2(1.2f, 0f)
                                       : prop.name == "Planter_Bougainvillea" ? new Vector2(-1.2f, 0f)
                                       : prop.name == "StreetSign_Vicuna" ? new Vector2(0f, 1.25f)
                                       : prop.name == "Pirca_Elqui" ? new Vector2(0f, -1.35f)
                                       : Vector2.zero;

                if (occupied.All(o => Vector2.Distance(o, basePos) >= 0.95f))
                {
                    chosen = basePos;
                }
                else
                {
                    bool found = false;
                    if (preferredDelta != Vector2.zero &&
                        occupied.All(o => Vector2.Distance(o, basePos + preferredDelta) >= 0.95f))
                    {
                        chosen = basePos + preferredDelta;
                        found = true;
                    }
                    if (!found)
                    {
                        foreach (Vector2 delta in candidateOffsets)
                        {
                            Vector2 candidate = basePos + delta;
                            if (occupied.All(o => Vector2.Distance(o, candidate) >= 0.95f))
                            {
                                chosen = candidate;
                                found = true;
                                break;
                            }
                        }
                    }
                    if (!found)
                    {
                        chosen = basePos + new Vector2(2.5f, 0f);
                    }
                    prop.position = new Vector3(chosen.x, chosen.y, prop.position.z);
                    EditorUtility.SetDirty(prop.gameObject);
                }

                occupied.Add(chosen);
            }
        }

        private static bool IsCityFurnitureProp(string name)
        {
            return name == "Banca_Colonial_Vicuna" ||
                   name == "Pirca_Elqui" ||
                   name == "StreetLamp_Vicuna" ||
                   name == "City_TrashBin" ||
                   name == "Planter_Bougainvillea" ||
                   name == "StreetSign_Vicuna";
        }

        private static void ConvertCityStaticTilesToTilemap(Scene scene)
        {
            GameObject cityRoot = FindInList(GetAllTransforms(scene), "[City_Vicuna_World]");
            if (cityRoot == null) return;

            Transform gridParent = cityRoot.transform.Find("01_Streets_Roads");
            if (gridParent == null) gridParent = cityRoot.transform;
            Transform existingGrid = gridParent.Find("City_Static_Tilemap_Grid");
            if (existingGrid == null) existingGrid = cityRoot.transform.Find("City_Static_Tilemap_Grid");
            if (existingGrid != null)
            {
                // Ya convertido previamente: asegurarse de que los renderers usen SRPBatch sin MPB
                foreach (TilemapRenderer tr in existingGrid.GetComponentsInChildren<TilemapRenderer>(true))
                {
                    tr.mode = TilemapRenderer.Mode.SRPBatch;
                    EditorUtility.SetDirty(tr);
                }
            }

            // Recoger mosaicos estáticos repetidos sin collider ni scripts
            var candidates = new List<GameObject>();
            foreach (Transform t in cityRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t.gameObject == cityRoot) continue;
                if (existingGrid != null && t.IsChildOf(existingGrid)) continue;
                if (!t.gameObject.activeInHierarchy) continue;
                if (!IsConvertibleStaticCityTile(t.name)) continue;

                Component[] comps = t.GetComponents<Component>();
                if (comps.Length != 2) continue; // Exactamente Transform + SpriteRenderer
                SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                if (sr == null || sr.sprite == null) continue;
                if (t.childCount > 0) continue;

                candidates.Add(t.gameObject);
            }

            if (candidates.Count == 0) return;

            Directory.CreateDirectory(TileAssetsFolder);
            GameObject gridGO = existingGrid != null ? existingGrid.gameObject : new GameObject("City_Static_Tilemap_Grid");
            if (existingGrid == null) gridGO.transform.SetParent(gridParent, false);
            gridGO.transform.position = Vector3.zero;
            gridGO.transform.rotation = Quaternion.identity;
            gridGO.transform.localScale = Vector3.one;

            Grid grid = gridGO.GetComponent<Grid>();
            if (grid == null) grid = gridGO.AddComponent<Grid>();
            grid.cellSize = new Vector3(0.5f, 0.5f, 0f);
            grid.cellGap = Vector3.zero;
            grid.cellLayout = GridLayout.CellLayout.Rectangle;

            var tileCache = new Dictionary<Sprite, Tile>();
            var layerMap = new Dictionary<(int sortingLayerId, int sortingOrder), Tilemap>();

            foreach (Transform child in gridGO.transform)
            {
                Tilemap tm = child.GetComponent<Tilemap>();
                TilemapRenderer tr = child.GetComponent<TilemapRenderer>();
                if (tm != null && tr != null)
                {
                    tr.mode = TilemapRenderer.Mode.SRPBatch;
                    layerMap[(tr.sortingLayerID, tr.sortingOrder)] = tm;
                }
            }

            int converted = 0;
            foreach (GameObject go in candidates)
            {
                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                Sprite sprite = sr.sprite;
                Tile tile = GetOrCreateTileAsset(sprite, tileCache);
                if (tile == null) continue;

                var key = (sr.sortingLayerID, sr.sortingOrder);
                if (!layerMap.TryGetValue(key, out Tilemap tilemap))
                {
                    GameObject layerGO = new GameObject($"Tilemap_City_Order_{sr.sortingOrder}");
                    layerGO.transform.SetParent(gridGO.transform, false);
                    tilemap = layerGO.AddComponent<Tilemap>();
                    tilemap.tileAnchor = Vector3.zero;
                    TilemapRenderer renderer = layerGO.AddComponent<TilemapRenderer>();
                    renderer.mode = TilemapRenderer.Mode.SRPBatch;
                    renderer.sortingLayerID = sr.sortingLayerID;
                    renderer.sortingOrder = sr.sortingOrder;
                    renderer.sharedMaterial = sr.sharedMaterial;
                    layerMap[key] = tilemap;
                }

                Vector3 worldPos = go.transform.position;
                Vector3Int cell = new Vector3Int(
                    Mathf.RoundToInt(worldPos.x * 2f),
                    Mathf.RoundToInt(worldPos.y * 2f),
                    0);

                Vector3 spriteSize = sprite.bounds.size;
                Vector3 lossy = go.transform.lossyScale;
                float targetW = sr.drawMode == SpriteDrawMode.Tiled ? sr.size.x : spriteSize.x * lossy.x;
                float targetH = sr.drawMode == SpriteDrawMode.Tiled ? sr.size.y : spriteSize.y * lossy.y;
                float sx = spriteSize.x > 0.001f ? targetW / spriteSize.x : 1f;
                float sy = spriteSize.y > 0.001f ? targetH / spriteSize.y : 1f;

                tilemap.SetTile(cell, tile);
                tilemap.SetTransformMatrix(cell, Matrix4x4.TRS(Vector3.zero, go.transform.rotation, new Vector3(sx, sy, 1f)));
                if (sr.color != Color.white)
                {
                    tilemap.SetTileFlags(cell, TileFlags.None);
                    tilemap.SetColor(cell, sr.color);
                }

                EditorUtility.SetDirty(tilemap);
                Object.DestroyImmediate(go);
                converted++;
            }

            Debug.Log($"[SceneRepair] Convertidos {converted} mosaicos estáticos de [City_Vicuna_World] a Tilemap SRPBatch ({layerMap.Count} capas).");
        }

        private static bool IsConvertibleStaticCityTile(string name)
        {
            return name.Contains("_Road", StringComparison.Ordinal) ||
                   name.Contains("_Sidewalk", StringComparison.Ordinal) ||
                   name.Contains("_Solera", StringComparison.Ordinal) ||
                   name.Contains("_Vereda", StringComparison.Ordinal) ||
                   name.StartsWith("PlazaTile_", StringComparison.Ordinal) ||
                   name.StartsWith("Plaza_Tile", StringComparison.Ordinal) ||
                   name.StartsWith("ManzanaSur_", StringComparison.Ordinal) ||
                   name.StartsWith("MarketExpansion_", StringComparison.Ordinal);
        }

        private static Tile GetOrCreateTileAsset(Sprite sprite, Dictionary<Sprite, Tile> cache)
        {
            if (sprite == null) return null;
            if (cache.TryGetValue(sprite, out Tile cached) && cached != null) return cached;

            string safeName = string.Concat(sprite.name.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_'));
            string assetPath = $"{TileAssetsFolder}/Tile_{safeName}.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                tile.flags = TileFlags.None;
                AssetDatabase.CreateAsset(tile, assetPath);
            }
            else if (tile.sprite != sprite || tile.flags != TileFlags.None)
            {
                tile.sprite = sprite;
                tile.flags = TileFlags.None;
                EditorUtility.SetDirty(tile);
            }

            cache[sprite] = tile;
            return tile;
        }

        private static void AssignSprite(GameObject go, string assetPath, int sortingOrder)
        {
            if (go == null) return;
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
            if (sprite == null) return;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null) sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            EditorUtility.SetDirty(sr);
            EditorUtility.SetDirty(go);
        }

        private static List<Transform> GetAllTransforms(Scene scene)
        {
            var list = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != null) list.AddRange(root.GetComponentsInChildren<Transform>(true));
            }
            return list;
        }

        private static GameObject FindInList(List<Transform> transforms, string name)
        {
            foreach (Transform t in transforms)
            {
                if (t != null && t.name == name) return t.gameObject;
            }
            return null;
        }

        public static void OptimizeSpriteAtlases()
        {
            string[] atlasPaths =
            {
                "Assets/_Projet/Art/Atlases/Atlas_Characters.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Environment.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Exterior.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Food.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Furniture.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_UI.spriteatlasv2"
            };

            int updated = 0;
            foreach (string path in atlasPaths)
            {
                var importer = AssetImporter.GetAtPath(path) as UnityEditor.U2D.SpriteAtlasImporter;
                if (importer == null) continue;

                bool isCharacters = path.Contains("Atlas_Characters");
                bool isUi = path.Contains("Atlas_UI");
                bool isFood = path.Contains("Atlas_Food");

                var tex = importer.textureSettings;
                tex.filterMode = FilterMode.Point;
                tex.generateMipMaps = false;
                tex.anisoLevel = 1;
                tex.sRGB = true;
                tex.readable = false;
                importer.textureSettings = tex;

                var packing = importer.packingSettings;
                packing.padding = 4;
                packing.blockOffset = 1;
                packing.enableRotation = false; // Evita rotar sprites UI/PixelArt y alinea UVs a la rejilla
                packing.enableTightPacking = !isCharacters;
                packing.enableAlphaDilation = false;
                importer.packingSettings = packing;

                int maxSize = isCharacters ? 8192 : (isUi || isFood ? 2048 : 4096);

                var defPlatform = importer.GetPlatformSettings("DefaultTexturePlatform") ?? new TextureImporterPlatformSettings();
                defPlatform.name = "DefaultTexturePlatform";
                defPlatform.maxTextureSize = maxSize;
                defPlatform.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SetPlatformSettings(defPlatform);

                var androidPlatform = importer.GetPlatformSettings("Android") ?? new TextureImporterPlatformSettings();
                androidPlatform.name = "Android";
                androidPlatform.overridden = true;
                androidPlatform.maxTextureSize = maxSize;
                androidPlatform.textureCompression = (isCharacters || isUi || isFood)
                    ? TextureImporterCompression.Uncompressed
                    : TextureImporterCompression.CompressedHQ;
                androidPlatform.format = (isCharacters || isUi || isFood)
                    ? TextureImporterFormat.RGBA32
                    : TextureImporterFormat.ASTC_4x4;
                androidPlatform.compressionQuality = 50;
                importer.SetPlatformSettings(androidPlatform);

                importer.SaveAndReimport();
                updated++;
            }

            Debug.Log($"[SceneRepair] Optimizados {updated} SpriteAtlasV2 para Pixel Art (Point + Rotation=false + Android platform settings).");
        }
    }
}
#endif
