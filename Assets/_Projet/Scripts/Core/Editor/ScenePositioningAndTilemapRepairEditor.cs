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
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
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
        private const string ShopInteriorScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
        private const string TileAssetsFolder = "Assets/_Projet/Art/Environment/Tiles/Tilemaps";

        private static readonly Dictionary<string, Vector3> CanonicalCityBuildingPositions = new Dictionary<string, Vector3>(StringComparer.Ordinal)
        {
            // Plaza V2 grande (ampliación 2026-12-16): Gabriela Mistral en Y 41..45, Arturo Prat en X 73..77
            { "Landmark_Municipalidad_Vicuna",        new Vector3(10.5f, 48.0f, 0f) },
            { "Landmark_Torre_Bauer",                 new Vector3(17.0f, 46.0f, 0f) },
            { "Landmark_Teatro_Municipal",            new Vector3(3.5f,  48.0f, 0f) },
            { "Landmark_Iglesia_Inmaculada_Concepcion", new Vector3(30.5f, 49.0f, 0f) },
            { "Landmark_Museo_Arte_Sacro",            new Vector3(39.0f, 49.0f, 0f) },
            { "Landmark_Pueblito_de_los_Artesanos",   new Vector3(49.0f, 49.0f, 0f) },
            { "Store_Heladeria_La_Bilbaina",          new Vector3(58.5f, 49.0f, 0f) },
            { "Casona_Colonial_1",                    new Vector3(67.5f, 49.0f, 0f) },
            { "Casona_Colonial_2",                    new Vector3(82.0f, 32.0f, 0f) },
            { "Casona_Colonial_3",                    new Vector3(82.0f, 20.0f, 0f) },
            { "Casona_Colonial_4",                    new Vector3(82.0f, 8.0f,  0f) },
            { "Hotel_Terral_and_Spa",                 new Vector3(18.39f, 8.16f, 0f) },
            { "Store_Farmacia_Cruz_Verde",            new Vector3(28.5f, -7.5f, 0f) },
            { "Casona_Colonial_6",                    new Vector3(35.5f, -7.5f, 0f) },
            { "Landmark_Casa_de_la_Cultura",          new Vector3(49.0f, -7.5f, 0f) },
            { "Casona_Colonial_5",                    new Vector3(58.0f, -7.5f, 0f) }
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

        /// <summary>
        /// VDC-K1: Abre 02_Restaurant, configura KitchenSurfaceAnchor en los props decorativos de cocina,
        /// ejecuta SnapAllInScene y guarda la escena. Sin EditorApplication.Exit (R30) y sin tocar nada
        /// fuera de la cocina ni pisos/huella del restaurante (R18).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/Cocina/Ajustar Props de Cocina sobre Mesones", false, 198)]
        public static void FixKitchenPropsBatch()
        {
            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] FixKitchenPropsBatch: No se pudo abrir 02_Restaurant.unity.");
                return;
            }

            int configured = ConfigureCanonicalKitchenSurfaceAnchors(restaurant);
            int snapped = KitchenSurfaceAnchor.SnapAllInScene(restaurant);

            EditorSceneManager.MarkSceneDirty(restaurant);
            bool saved = EditorSceneManager.SaveScene(restaurant);
            Debug.Log($"[SceneRepair] FixKitchenPropsBatch completado: configured={configured}, snapped={snapped}, saved={saved}.");
        }

        /// <summary>
        /// VDC-K2: Abre 02_Restaurant, agrega FurnitureSocketHost a los muebles de cocina con sockets
        /// iniciales canónicos, reparenta los 6 props decorativos de la auditoría bajo sus sockets
        /// y guarda la escena. Sin EditorApplication.Exit (R30) y sin tocar nada fuera de la cocina
        /// ni pisos/muros (R18).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/Cocina/Configurar Sockets de Muebles de Cocina", false, 197)]
        public static void FixKitchenSocketsBatch()
        {
            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] FixKitchenSocketsBatch: No se pudo abrir 02_Restaurant.unity.");
                return;
            }

            int hostsConfigured = ConfigureCanonicalKitchenSockets(restaurant, out int propsReparented);

            EditorSceneManager.MarkSceneDirty(restaurant);
            bool saved = EditorSceneManager.SaveScene(restaurant);
            Debug.Log($"[SceneRepair] FixKitchenSocketsBatch completado: hosts={hostsConfigured}, propsReparented={propsReparented}, saved={saved}.");
        }

        /// <summary>
        /// VDC-K4: Integra Emplatado V1 (Serving sprites PPU 16/Point/Sin Compresión, sockets de mesas,
        /// bandeja de DeliveryCounter) y Fachadas V2 (incluida asignación diferenciada de Cruz Verde
        /// en Store_Farmacia_Cruz_Verde) en 02_Restaurant.unity. Sin EditorApplication.Exit (R30).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/K4/Integrar Emplatado V1 y Fachadas V2", false, 195)]
        public static void IntegrateServingAndFacadesV2Batch()
        {
            int servingImported = EnsureServingSpritesImported();
            int cruzVerdeImported = EnsureCruzVerdeFacadeImported();
            AssetDatabase.Refresh();

            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] IntegrateServingAndFacadesV2Batch: No se pudo abrir 02_Restaurant.unity.");
                return;
            }

            int kitchenHosts = ConfigureCanonicalKitchenSockets(restaurant, out int propsReparented);
            int tablesConfigured = ConfigureDiningTableSocketsInScene(restaurant);
            int countersConfigured = ConfigureDeliveryCounterTrayInScene(restaurant);
            bool cruzVerdeAssigned = AssignCruzVerdeFacadeInScene(restaurant);

            EditorSceneManager.MarkSceneDirty(restaurant);
            bool saved = EditorSceneManager.SaveScene(restaurant);
            Debug.Log($"[SceneRepair] IntegrateServingAndFacadesV2Batch completado: servingImported={servingImported}, cruzVerdeImported={cruzVerdeImported}, kitchenHosts={kitchenHosts}, propsReparented={propsReparented}, tables={tablesConfigured}, counters={countersConfigured}, cruzVerdeAssigned={cruzVerdeAssigned}, saved={saved}.");
        }

        /// <summary>
        /// VDC-K5: Configura slots de superficie estilo Los Sims en TODOS los FurnitureSO y StationSO
        /// de cocina y comedor, y sincroniza FurnitureSocketHost en 02_Restaurant.unity sin tocar
        /// colliders ni GridObject. Sin EditorApplication.Exit (R30).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/K5/Configurar Slots de Superficie (SO + Escena)", false, 194)]
        public static void ConfigureSurfaceSlotsBatch()
        {
            int totalAssets = ConfigureAllSurfaceSlotAssets(out int furnitureUpdated, out int stationsUpdated);
            AssetDatabase.SaveAssets();

            Scene restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            if (!restaurant.IsValid())
            {
                Debug.LogError("[SceneRepair] ConfigureSurfaceSlotsBatch: No se pudo abrir 02_Restaurant.unity.");
                return;
            }

            int kitchenHosts = ConfigureCanonicalKitchenSockets(restaurant, out int propsReparented);
            int tablesConfigured = ConfigureDiningTableSocketsInScene(restaurant);
            int countersConfigured = ConfigureDeliveryCounterTrayInScene(restaurant);
            int additionalHosts = EnsureAllSurfaceHostsInScene(restaurant);

            EditorSceneManager.MarkSceneDirty(restaurant);
            bool saved = EditorSceneManager.SaveScene(restaurant);
            Debug.Log($"[SceneRepair] ConfigureSurfaceSlotsBatch completado: assets={totalAssets} (furniture={furnitureUpdated}, stations={stationsUpdated}), kitchenHosts={kitchenHosts}, propsReparented={propsReparented}, tables={tablesConfigured}, counters={countersConfigured}, additionalHosts={additionalHosts}, saved={saved}.");
        }

        internal static int ConfigureAllSurfaceSlotAssets(out int furnitureUpdated, out int stationsUpdated)
        {
            furnitureUpdated = 0;
            stationsUpdated = 0;

            string[] furnitureGuids = AssetDatabase.FindAssets("t:FurnitureSO", new[] { "Assets/_Projet/Resources/Furniture" });
            for (int i = 0; i < furnitureGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(furnitureGuids[i]);
                FurnitureSO so = AssetDatabase.LoadAssetAtPath<FurnitureSO>(path);
                if (so == null) continue;

                List<FurnitureSocket> defs = BuildDefaultSocketsForFurniture(so);
                if (defs == null || defs.Count == 0) continue;

                so.sockets = defs;
                EditorUtility.SetDirty(so);
                furnitureUpdated++;
            }

            string[] stationGuids = AssetDatabase.FindAssets("t:StationSO", new[] { "Assets/_Projet/Resources/Stations" });
            for (int i = 0; i < stationGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(stationGuids[i]);
                StationSO so = AssetDatabase.LoadAssetAtPath<StationSO>(path);
                if (so == null) continue;

                List<FurnitureSocket> defs = BuildDefaultSocketsForStation(so);
                if (defs == null || defs.Count == 0) continue;

                so.sockets = defs;
                EditorUtility.SetDirty(so);
                stationsUpdated++;
            }

            return furnitureUpdated + stationsUpdated;
        }

        internal static List<FurnitureSocket> BuildDefaultSocketsForFurniture(FurnitureSO so)
        {
            if (so == null) return null;
            string id = (so.furnitureID ?? so.name ?? "").Trim().ToLowerInvariant();

            // No configurar slots de superficie en elementos no apoyables
            if (id.StartsWith("chair_") || id.StartsWith("floor_") || id.StartsWith("wall_") ||
                id.StartsWith("door_") || id.StartsWith("plant_") || id.StartsWith("decor_") ||
                id == "crop_plot" || id == "kitchen_waste_bin")
            {
                return null;
            }

            // Mesas de comedor (Emplatado_V1.md)
            if (so.category == FurnitureCategory.Mesa || id.StartsWith("table_"))
            {
                bool isWhite = id.Contains("dining_white");
                float baseH = isWhite ? 0.484375f : 0.25f;
                int w = Mathf.Max(1, so.sizeX);
                int h = Mathf.Max(1, so.sizeY);
                if (w <= 1 && h <= 1)
                {
                    float hSmall = baseH * 0.5f;
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-0.25f, hSmall), 4),
                        new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+0.25f, hSmall), 4),
                        new FurnitureSocket("North", SocketKind.Cubierta, new Vector2(0f, hSmall + 0.0625f), 4),
                        new FurnitureSocket("South", SocketKind.Cubierta, new Vector2(0f, hSmall - 0.0625f), 4)
                    };
                }
                if (w == 3)
                {
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-1.0f, baseH), 4),
                        new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+1.0f, baseH), 4),
                        new FurnitureSocket("N1", SocketKind.Cubierta, new Vector2(-0.25f, baseH + 0.125f), 4),
                        new FurnitureSocket("N2", SocketKind.Cubierta, new Vector2(+0.25f, baseH + 0.125f), 4),
                        new FurnitureSocket("S1", SocketKind.Cubierta, new Vector2(-0.25f, baseH - 0.125f), 4),
                        new FurnitureSocket("S2", SocketKind.Cubierta, new Vector2(+0.25f, baseH - 0.125f), 4)
                    };
                }
                if (w >= 4)
                {
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-1.5f, baseH), 4),
                        new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+1.5f, baseH), 4),
                        new FurnitureSocket("N1", SocketKind.Cubierta, new Vector2(-0.5f, baseH + 0.125f), 4),
                        new FurnitureSocket("N2", SocketKind.Cubierta, new Vector2(0f, baseH + 0.125f), 4),
                        new FurnitureSocket("N3", SocketKind.Cubierta, new Vector2(+0.5f, baseH + 0.125f), 4),
                        new FurnitureSocket("S1", SocketKind.Cubierta, new Vector2(-0.5f, baseH - 0.125f), 4),
                        new FurnitureSocket("S2", SocketKind.Cubierta, new Vector2(0f, baseH - 0.125f), 4),
                        new FurnitureSocket("S3", SocketKind.Cubierta, new Vector2(+0.5f, baseH - 0.125f), 4)
                    };
                }
                return new List<FurnitureSocket>
                {
                    new FurnitureSocket("West", SocketKind.Cubierta, new Vector2(-0.5f, baseH), 4),
                    new FurnitureSocket("East", SocketKind.Cubierta, new Vector2(+0.5f, baseH), 4),
                    new FurnitureSocket("North", SocketKind.Cubierta, new Vector2(0f, baseH + 0.125f), 4),
                    new FurnitureSocket("South", SocketKind.Cubierta, new Vector2(0f, baseH - 0.125f), 4)
                };
            }

            // Mostrador de entrega (Emplatado_V1.md)
            if (so.category == FurnitureCategory.MesaEntrega || id == "counter_delivery")
            {
                return new List<FurnitureSocket>
                {
                    new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.4375f, 0.140625f), 1),
                    new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0f, 0.140625f), 1),
                    new FurnitureSocket("bandeja_3", SocketKind.Bandeja, new Vector2(+0.4375f, 0.140625f), 1)
                };
            }

            // Superficies y estaciones específicas de cocina
            switch (id)
            {
                case "kitchen_worktop":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("frascos", SocketKind.Cubierta, new Vector2(-0.55f, 0.22f), 1),
                        new FurnitureSocket("batidora", SocketKind.Cubierta, new Vector2(0f, 0.22f), 1),
                        new FurnitureSocket("plato", SocketKind.Cubierta, new Vector2(+0.55f, 0.22f), 1)
                    };
                case "station_mesaamasado":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("tabla", SocketKind.Cubierta, new Vector2(-0.40f, 0.24f), 1),
                        new FurnitureSocket("cuchillo", SocketKind.Cubierta, new Vector2(+0.40f, 0.24f), 1)
                    };
                case "kitchen_spice_shelf":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("repisa_sup", SocketKind.Repisa, new Vector2(0f, 0.30f), 1),
                        new FurnitureSocket("repisa_inf", SocketKind.Repisa, new Vector2(0f, 0.05f), 1)
                    };
                case "kitchen_dish_rack":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("escurridor", SocketKind.Cubierta, new Vector2(0f, 0.26f), 1)
                    };
                case "kitchen_drawer_cabinet":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_1", SocketKind.Cubierta, new Vector2(-0.28f, 0.24f), 1),
                        new FurnitureSocket("cubierta_2", SocketKind.Cubierta, new Vector2(+0.28f, 0.24f), 1)
                    };
                case "kitchen_ingredient_containers":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("repisa_1", SocketKind.Repisa, new Vector2(-0.25f, 0.22f), 1),
                        new FurnitureSocket("repisa_2", SocketKind.Repisa, new Vector2(+0.25f, 0.22f), 1)
                    };
                case "stove_01":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.45f, 0.32f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.45f, 0.32f), 1)
                    };
                case "grill_01":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.42f, 0.30f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.42f, 0.30f), 1)
                    };
                case "station_horno_industrial":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.40f, 0.30f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.40f, 0.30f), 1)
                    };
                case "station_freidora":
                case "station_horno":
                case "station_horno_stone":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_1", SocketKind.Hornilla, new Vector2(0f, 0.30f), 1)
                    };
                case "station_fregadero":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_izq", SocketKind.Cubierta, new Vector2(-0.42f, 0.24f), 1),
                        new FurnitureSocket("cubierta_der", SocketKind.Cubierta, new Vector2(+0.42f, 0.24f), 1)
                    };
                case "station_refrigerador":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("repisa_sup", SocketKind.Repisa, new Vector2(0f, 0.34f), 1)
                    };
                case "station_congelador":
                case "station_microondas":
                case "station_molino":
                case "station_procesador":
                case "station_batidora":
                case "station_cafetera":
                case "station_hervidor":
                case "station_juguera":
                case "station_tostadora":
                case "station_marmitadulce":
                case "station_prensalactea":
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_1", SocketKind.Cubierta, new Vector2(0f, 0.26f), 1)
                    };
            }

            if (so.category == FurnitureCategory.Cocina || so.category == FurnitureCategory.EstacionCrafting)
            {
                return new List<FurnitureSocket>
                {
                    new FurnitureSocket("cubierta_1", SocketKind.Cubierta, new Vector2(0f, 0.26f), 1)
                };
            }

            return null;
        }

        internal static List<FurnitureSocket> BuildDefaultSocketsForStation(StationSO so)
        {
            if (so == null) return null;
            switch (so.stationType)
            {
                case StationType.Cocina:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.45f, 0.32f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.45f, 0.32f), 1)
                    };
                case StationType.Parrilla:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.42f, 0.30f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.42f, 0.30f), 1)
                    };
                case StationType.HornoIndustrial:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.40f, 0.30f), 1),
                        new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(+0.40f, 0.30f), 1)
                    };
                case StationType.Horno:
                case StationType.Freidora:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("hornilla_1", SocketKind.Hornilla, new Vector2(0f, 0.30f), 1)
                    };
                case StationType.MesaPreparacion:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_1", SocketKind.Cubierta, new Vector2(-0.45f, 0.22f), 1),
                        new FurnitureSocket("cubierta_2", SocketKind.Cubierta, new Vector2(0f, 0.22f), 1),
                        new FurnitureSocket("cubierta_3", SocketKind.Cubierta, new Vector2(+0.45f, 0.22f), 1)
                    };
                case StationType.MesaEntrega:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.4375f, 0.140625f), 1),
                        new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0f, 0.140625f), 1),
                        new FurnitureSocket("bandeja_3", SocketKind.Bandeja, new Vector2(+0.4375f, 0.140625f), 1)
                    };
                case StationType.Fregadero:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_izq", SocketKind.Cubierta, new Vector2(-0.42f, 0.24f), 1),
                        new FurnitureSocket("cubierta_der", SocketKind.Cubierta, new Vector2(+0.42f, 0.24f), 1)
                    };
                case StationType.Refrigerador:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("repisa_sup", SocketKind.Repisa, new Vector2(0f, 0.34f), 1)
                    };
                default:
                    return new List<FurnitureSocket>
                    {
                        new FurnitureSocket("cubierta_1", SocketKind.Cubierta, new Vector2(0f, 0.26f), 1)
                    };
            }
        }

        private static int EnsureAllSurfaceHostsInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;

            int ensured = 0;
            var gridObjects = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<GridObject>(true))
                .Where(g => g != null);

            foreach (GridObject gridObj in gridObjects)
            {
                bool hasFurnitureSockets = gridObj.furnitureData != null &&
                                           gridObj.furnitureData.sockets != null &&
                                           gridObj.furnitureData.sockets.Count > 0;
                CookingStation station = gridObj.GetComponent<CookingStation>();
                bool hasStationSockets = station != null &&
                                         station.stationData != null &&
                                         station.stationData.sockets != null &&
                                         station.stationData.sockets.Count > 0;

                if (!hasFurnitureSockets && !hasStationSockets) continue;

                FurnitureSocketHost host = gridObj.GetComponent<FurnitureSocketHost>();
                if (host == null)
                {
                    host = gridObj.gameObject.AddComponent<FurnitureSocketHost>();
                    ensured++;
                }
                host.EnsureSockets(allowPresentationRefresh: true);
                EditorUtility.SetDirty(host);
                EditorUtility.SetDirty(gridObj.gameObject);
            }

            return ensured;
        }

        private static int EnsureServingSpritesImported()
        {
            string[] names =
            {
                "bandeja_despacho",
                "individual_greda",
                "individual_elqui",
                "plato_loza",
                "vaso_agua",
                "panera_amasado",
                "cubiertos"
            };
            string[] folders =
            {
                "Assets/_Projet/Art/Furniture/Serving",
                "Assets/_Projet/Resources/Furniture/Serving"
            };
            string candDir = "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Emplatado_V1";
            int count = 0;

            foreach (string folder in folders)
            {
                if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                foreach (string name in names)
                {
                    string assetPath = $"{folder}/{name}.png";
                    string candPath = $"{candDir}/{name}.png";
                    if (!File.Exists(assetPath) && File.Exists(candPath))
                    {
                        File.Copy(candPath, assetPath, false);
                        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
                    }
                    if (ConfigurePixelArtSingleSpriteImporter(assetPath, 16, SpriteAlignment.Center))
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static int EnsureCruzVerdeFacadeImported()
        {
            string[] variants =
            {
                "facade_comercio_vicuna_right_cruz_verde.png",
                "facade_comercio_vicuna_right_cruz_verde_dawn.png",
                "facade_comercio_vicuna_right_cruz_verde_sunset.png",
                "facade_comercio_vicuna_right_cruz_verde_night.png",
                "facade_comercio_vicuna_right_cruz_verde_night_lit.png",
                "facade_comercio_vicuna_right_cruz_verde_night_unlit.png",
                "facade_comercio_vicuna_right_cruz_verde_closed.png",
                "facade_comercio_vicuna_right_cruz_verde_closed_lit.png"
            };
            string[] folders =
            {
                "Assets/_Projet/Art/Exterior/Facades",
                "Assets/_Projet/Resources/Exterior"
            };
            int count = 0;
            foreach (string folder in folders)
            {
                foreach (string file in variants)
                {
                    string assetPath = $"{folder}/{file}";
                    if (File.Exists(assetPath) && ConfigurePixelArtSingleSpriteImporter(assetPath, 16, SpriteAlignment.Center))
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private static bool ConfigurePixelArtSingleSpriteImporter(string assetPath, float ppu, SpriteAlignment alignment)
        {
            if (string.IsNullOrEmpty(assetPath)) return false;
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return false;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite) { importer.textureType = TextureImporterType.Sprite; dirty = true; }
            if (importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (Mathf.Abs(importer.spritePixelsPerUnit - ppu) > 0.01f) { importer.spritePixelsPerUnit = ppu; dirty = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (!importer.alphaIsTransparency) { importer.alphaIsTransparency = true; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }

            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)alignment)
            {
                settings.spriteAlignment = (int)alignment;
                importer.SetTextureSettings(settings);
                dirty = true;
            }

            if (dirty)
            {
                importer.SaveAndReimport();
            }
            return true;
        }

        internal static int ConfigureDiningTableSocketsInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;
            var tables = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Table>(true))
                .Where(t => t != null)
                .ToList();

            for (int i = 0; i < tables.Count; i++)
            {
                tables[i].SyncTableSocketsAndSlots();
                EditorUtility.SetDirty(tables[i]);
                var host = tables[i].GetComponent<FurnitureSocketHost>();
                if (host != null) EditorUtility.SetDirty(host);
            }
            return tables.Count;
        }

        internal static int ConfigureDeliveryCounterTrayInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return 0;
            var counters = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<DeliveryCounter>(true))
                .Where(c => c != null)
                .ToList();

            for (int i = 0; i < counters.Count; i++)
            {
                counters[i].EnsureCanonicalTrayVisual();
                EditorUtility.SetDirty(counters[i]);
            }
            return counters.Count;
        }

        internal static bool AssignCruzVerdeFacadeInScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return false;
            Sprite cruzVerdeDay = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde.png");
            if (cruzVerdeDay == null) return false;

            var all = GetAllTransforms(scene);
            for (int i = 0; i < all.Count; i++)
            {
                Transform t = all[i];
                if (t == null || !string.Equals(t.name, "Store_Farmacia_Cruz_Verde", StringComparison.Ordinal)) continue;

                SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sprite = cruzVerdeDay;
                    EditorUtility.SetDirty(sr);
                }

                // Actualizar variantes horarias en NightVariantController si el componente existe
                var nvc = t.GetComponent<VillaDelChef.Environment.NightVariantController>();
                if (nvc != null)
                {
                    nvc.daySprite = cruzVerdeDay;
                    nvc.dawnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde_dawn.png") ?? cruzVerdeDay;
                    nvc.sunsetSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde_sunset.png") ?? cruzVerdeDay;
                    nvc.nightSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde_night_lit.png") ?? cruzVerdeDay;
                    nvc.midnightSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/facade_comercio_vicuna_right_cruz_verde_night_unlit.png") ?? nvc.nightSprite;
                    EditorUtility.SetDirty(nvc);
                }

                return true;
            }
            return false;
        }

        /// <summary>
        /// VDC-K3: Abre 04_ShopInterior, elimina los compradores horneados (Shopper_*) que usen
        /// personajes jugables/ayudante o no tengan sprite válido y guarda la escena limpia.
        /// Sin EditorApplication.Exit (R30).
        /// </summary>
        [MenuItem("Tools/Villa del Chef/Tiendas/Limpiar Compradores Horneados en 04_ShopInterior", false, 196)]
        public static void FixShopInteriorShoppersBatch()
        {
            Scene shopScene = EditorSceneManager.OpenScene(ShopInteriorScenePath, OpenSceneMode.Single);
            if (!shopScene.IsValid())
            {
                Debug.LogError("[SceneRepair] FixShopInteriorShoppersBatch: No se pudo abrir 04_ShopInterior.unity.");
                return;
            }

            int cleaned = CleanShopInteriorShoppers(shopScene);

            EditorSceneManager.MarkSceneDirty(shopScene);
            bool saved = EditorSceneManager.SaveScene(shopScene);
            Debug.Log($"[SceneRepair] FixShopInteriorShoppersBatch completado: cleaned={cleaned}, saved={saved}.");
        }

        /// <summary>
        /// Elimina en la escena de tienda interior los Shopper_* con personajes jugables/ayudante,
        /// animaciones inválidas o sin sprite válido, dejando intactos a los comerciantes (NPCController).
        /// </summary>
        internal static int CleanShopInteriorShoppers(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return 0;

            var shoppersToRemove = new List<GameObject>();
            var all = GetAllTransforms(scene);
            for (int i = 0; i < all.Count; i++)
            {
                Transform t = all[i];
                if (t == null) continue;
                if (!t.name.StartsWith("Shopper_", StringComparison.OrdinalIgnoreCase)) continue;

                GameObject go = t.gameObject;
                if (ShouldRemoveBakedShopper(go))
                {
                    shoppersToRemove.Add(go);
                }
            }

            for (int i = 0; i < shoppersToRemove.Count; i++)
            {
                if (shoppersToRemove[i] != null)
                {
                    Object.DestroyImmediate(shoppersToRemove[i]);
                }
            }

            return shoppersToRemove.Count;
        }

        private static bool ShouldRemoveBakedShopper(GameObject shopperGo)
        {
            if (shopperGo == null) return false;

            SpriteRenderer sr = shopperGo.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null)
                return true;

            CharacterAppearanceController appearance = shopperGo.GetComponent<CharacterAppearanceController>();
            CharacterSO character = appearance != null ? appearance.CurrentCharacter : null;
            if (character != null)
            {
                if (character.selectableAsPlayer || character.selectableAsHelper)
                    return true;
                if (!character.HasValidWalkAndIdle())
                    return true;
            }

            string spritePath = AssetDatabase.GetAssetPath(sr.sprite);
            if (!string.IsNullOrEmpty(spritePath))
            {
                if (spritePath.IndexOf("Characters/Friends/", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }

            return false;
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Aplicar Reparacion Espacial y Tilemap", false, 199)]
        public static void ApplyAllFixes()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[SceneRepair] Sal de Play Mode antes de ejecutar la reparación.");
                return;
            }

            // 1. Alinear tiendas exteriores (Y=21, X=-18..18), Marina/Don Eliseo y colliders NPC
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

            // 4. Rehornear los 8 interiores de 04_ShopInterior.unity (colliders compensados + Don Eliseo/Lucas/Sofia/Elena)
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
            KitchenRunContinuity.InstallForModules(scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<GridObject>()).ToArray());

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

            ConfigureCanonicalKitchenSurfaceAnchors(scene);
        }

        private readonly struct KitchenPropAnchorSpec
        {
            public readonly string PropName;
            public readonly string HostName;
            public readonly string HostFurnitureId;
            public readonly Vector2 LocalOffset;
            public readonly float TopMargin;
            public readonly int SortingOrderOffset;

            public KitchenPropAnchorSpec(
                string propName,
                string hostName,
                string hostFurnitureId,
                Vector2 localOffset,
                float topMargin,
                int sortingOrderOffset = 1)
            {
                PropName = propName;
                HostName = hostName;
                HostFurnitureId = hostFurnitureId;
                LocalOffset = localOffset;
                TopMargin = topMargin;
                SortingOrderOffset = sortingOrderOffset;
            }
        }

        // Frente unido de 64x44. Tabla en x=9..32, canto sombreado desde la fila 11.
        // Los recortes _back tienen pivote inferior y 77/42 px transparentes bajo la base.
        private const float ContainersX = 11f / KitchenModuleJoin.PixelsPerCell;
        private const float MixerX = 26.5f / KitchenModuleJoin.PixelsPerCell;
        private const float PropPixel = RestaurantSceneSetupEditor.BasicPackCountertopScale / 32f;
        private const float ContainersMargin = 9f / KitchenModuleJoin.PixelsPerCell + 77f * PropPixel;
        private const float MixerMargin = 10f / KitchenModuleJoin.PixelsPerCell + 42f * PropPixel;
        private const float HalfWorktopHeight = 22f / KitchenModuleJoin.PixelsPerCell;

        private static readonly KitchenPropAnchorSpec[] CanonicalKitchenPropSpecs =
        {
            // Tabla + cuchillo -> station_mesaamasado (14, 5)
            new KitchenPropAnchorSpec("Prop_Prep_CuttingBoard", "CraftingStation_Mesa de Amasado", "station_mesaamasado", new Vector2(-0.42f, 0f), 0.35f, 1),
            new KitchenPropAnchorSpec("Prop_Prep_ChefKnife", "CraftingStation_Mesa de Amasado", "station_mesaamasado", new Vector2(0.38f, 0f), 0.35f, 1),

            // Frascos mise-en-place + batidora -> kitchen_worktop (16, 5)
            new KitchenPropAnchorSpec("Prop_Prep_IngredientContainers", "Station_Mesa de Preparacion", "kitchen_worktop", new Vector2(ContainersX, 0f), ContainersMargin, 2),
            new KitchenPropAnchorSpec("Prop_Prep_StandMixer", "Station_Mesa de Preparacion", "kitchen_worktop", new Vector2(MixerX, 0f), MixerMargin, 2),

            // Olla -> sobre la cocina a gas (stove_01) en la pared sur (y=1).
            // Prop_SpiceShelf_Low es su propio mueble de piso en la casilla (8,1) (R15) y se asienta por separado.
            new KitchenPropAnchorSpec("Prop_CookingPot", "Station_Cocina a Gas", "stove_01", new Vector2(-0.10f, 0f), 0.48f, 1),

            // Escurridor de platos -> sobre la mesa de vajilla en (19, 1)
            new KitchenPropAnchorSpec("Prop_DishRack", "Prop_DishCounterBase", null, new Vector2(0f, 0f), KitchenRunContinuity.CounterSurfaceInset, 1),
        };

        /// <summary>
        /// Asigna KitchenSurfaceAnchor a los props decorativos de cocina en la escena dada,
        /// enlazando cada prop a su mueble anfitrión canónico y ajustando posición y sortingOrder.
        /// </summary>
        internal static int ConfigureCanonicalKitchenSurfaceAnchors(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return 0;

            var all = GetAllTransforms(scene);
            SeatCanonicalSpiceShelfOnFloor(scene, all);
            all = GetAllTransforms(scene);

            var gridObjects = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<GridObject>(true))
                .Where(g => g != null)
                .ToList();

            int configured = 0;
            SeatCanonicalSpiceShelfOnFloor(scene, all);

            for (int i = 0; i < CanonicalKitchenPropSpecs.Length; i++)
            {
                KitchenPropAnchorSpec spec = CanonicalKitchenPropSpecs[i];
                GameObject prop = FindInList(all, spec.PropName);
                if (prop == null) continue;

                GameObject hostObj = FindKitchenHost(all, gridObjects, spec.HostName, spec.HostFurnitureId);
                if (hostObj == null)
                {
                    Debug.LogWarning($"[SceneRepair] No se encontró el anfitrión '{spec.HostName}' ({spec.HostFurnitureId}) para '{spec.PropName}'.");
                    continue;
                }

                KitchenSurfaceAnchor anchor = prop.GetComponent<KitchenSurfaceAnchor>();
                if (anchor == null) anchor = prop.AddComponent<KitchenSurfaceAnchor>();

                anchor.ConfigureAndSnap(hostObj.transform, spec.LocalOffset, spec.TopMargin, spec.SortingOrderOffset);

                SpriteRenderer propRenderer = prop.GetComponent<SpriteRenderer>();
                if (propRenderer != null)
                {
                    if (KitchenFurniturePresentation.IsLegacyUtensil(prop.name)) propRenderer.enabled = false;
                    EditorUtility.SetDirty(propRenderer);
                }
                EditorUtility.SetDirty(anchor);
                EditorUtility.SetDirty(prop);
                configured++;
            }

            return configured;
        }

        /// <summary>
        /// VDC-K3 / R15: Asienta Prop_SpiceShelf_Low como mueble independiente en la casilla (8,1)
        /// (worldY = -10.50, base dentro de -11..-10, sin invadir el corredor y=2) con sombra de contacto,
        /// removiendo cualquier KitchenSurfaceAnchor obsoleto que lo elevara sobre la cocina a gas.
        /// </summary>
        private static void SeatCanonicalSpiceShelfOnFloor(Scene scene, List<Transform> all)
        {
            GameObject spiceShelf = FindInList(all, "Prop_SpiceShelf_Low");
            if (spiceShelf == null) return;

            KitchenSurfaceAnchor obsoleteAnchor = spiceShelf.GetComponent<KitchenSurfaceAnchor>();
            if (obsoleteAnchor != null)
            {
                Object.DestroyImmediate(obsoleteAnchor);
            }

            if (spiceShelf.transform.parent != null &&
                spiceShelf.transform.parent.name.StartsWith(FurnitureSocketHost.SocketPrefix, StringComparison.Ordinal))
            {
                GameObject stove = FindInList(all, "Station_Cocina a Gas");
                Transform targetParent = stove != null ? stove.transform.parent : null;
                spiceShelf.transform.SetParent(targetParent, true);
            }

            spiceShelf.transform.position = new Vector3(-7.45f, -10.50f, 0f);
            spiceShelf.transform.localRotation = Quaternion.identity;
            spiceShelf.transform.localScale = new Vector3(0.75f, 0.95f, 1f);

            SpriteRenderer spiceSr = spiceShelf.GetComponent<SpriteRenderer>();
            if (spiceSr != null)
            {
                if (spiceSr.sprite == null)
                {
                    AssignSprite(spiceShelf, "Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png", 5);
                }
                else if (spiceSr.sortingOrder < 2)
                {
                    spiceSr.sortingOrder = 5;
                }
                EditorUtility.SetDirty(spiceSr);
            }

            CharacterContactShadow contactShadow = CharacterContactShadow.Ensure(spiceShelf, spiceSr);
            if (contactShadow != null)
            {
                Transform shadowChild = spiceShelf.transform.Find("ContactShadow");
                if (shadowChild != null)
                {
                    shadowChild.localPosition = new Vector3(0f, -0.32f, 0f);
                    shadowChild.localScale = new Vector3(1.15f, 0.85f, 1f);
                    SpriteRenderer shadowSr = shadowChild.GetComponent<SpriteRenderer>();
                    if (shadowSr != null && spiceSr != null)
                    {
                        shadowSr.sortingLayerID = spiceSr.sortingLayerID;
                        shadowSr.sortingOrder = spiceSr.sortingOrder - 1;
                        EditorUtility.SetDirty(shadowSr);
                    }
                    EditorUtility.SetDirty(shadowChild.gameObject);
                }
                EditorUtility.SetDirty(contactShadow);
            }

            EditorUtility.SetDirty(spiceShelf);
        }

        private readonly struct KitchenSocketHostSpec
        {
            public readonly string HostName;
            public readonly string HostFurnitureId;
            public readonly FurnitureSocket[] Sockets;

            public KitchenSocketHostSpec(string hostName, string hostFurnitureId, FurnitureSocket[] sockets)
            {
                HostName = hostName;
                HostFurnitureId = hostFurnitureId;
                Sockets = sockets;
            }
        }

        private readonly struct KitchenPropSocketBinding
        {
            public readonly string PropName;
            public readonly string HostName;
            public readonly string HostFurnitureId;
            public readonly string SocketId;

            public KitchenPropSocketBinding(string propName, string hostName, string hostFurnitureId, string socketId)
            {
                PropName = propName;
                HostName = hostName;
                HostFurnitureId = hostFurnitureId;
                SocketId = socketId;
            }
        }

        private static readonly KitchenSocketHostSpec[] CanonicalKitchenSocketHostSpecs =
        {
            new KitchenSocketHostSpec(
                "CraftingStation_Mesa de Amasado",
                "station_mesaamasado",
                new[]
                {
                    new FurnitureSocket("tabla", SocketKind.Cubierta, new Vector2(-0.42f, 0.35f), 1),
                    new FurnitureSocket("cuchillo", SocketKind.Cubierta, new Vector2(0.38f, 0.35f), 1)
                }),
            new KitchenSocketHostSpec(
                "Station_Mesa de Preparacion",
                "kitchen_worktop",
                new[]
                {
                    new FurnitureSocket("frascos", SocketKind.Cubierta, new Vector2(ContainersX, HalfWorktopHeight - ContainersMargin), 2),
                    new FurnitureSocket("batidora", SocketKind.Cubierta, new Vector2(MixerX, HalfWorktopHeight - MixerMargin), 2),
                    new FurnitureSocket("plato", SocketKind.Cubierta, new Vector2(0.00f, 0.32f), 1)
                }),
            new KitchenSocketHostSpec(
                "Station_Cocina a Gas",
                "stove_01",
                new[]
                {
                    new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.28f, 0.34f), 1),
                    new FurnitureSocket("hornilla_der", SocketKind.Hornilla, new Vector2(0.28f, 0.34f), 1)
                }),
            new KitchenSocketHostSpec(
                "Prop_SpiceShelf_Low",
                null,
                new[]
                {
                    new FurnitureSocket("repisa_sup", SocketKind.Repisa, new Vector2(0.00f, 0.18f), 1),
                    new FurnitureSocket("repisa_inf", SocketKind.Repisa, new Vector2(0.00f, -0.10f), 1)
                }),
            new KitchenSocketHostSpec(
                "Prop_DishCounterBase",
                null,
                new[]
                {
                    new FurnitureSocket("escurridor", SocketKind.Cubierta, new Vector2(0.00f, 0.28f), 1)
                }),
            new KitchenSocketHostSpec(
                "DeliveryCounter",
                "counter_delivery",
                new[]
                {
                    new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.4375f, 0.140625f), 1),
                    new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0.00f,    0.140625f), 1),
                    new FurnitureSocket("bandeja_3", SocketKind.Bandeja, new Vector2(0.4375f,  0.140625f), 1)
                }),
            new KitchenSocketHostSpec(
                "Station_Parrilla de Hierro",
                "grill_01",
                new[] { new FurnitureSocket("hornilla_1", SocketKind.Hornilla, new Vector2(0.00f, 0.30f), 1) }),
            new KitchenSocketHostSpec(
                "Station_Freidora Profesional",
                "station_freidora",
                new[] { new FurnitureSocket("hornilla_1", SocketKind.Hornilla, new Vector2(0.00f, 0.30f), 1) }),
            new KitchenSocketHostSpec(
                "Station_Horno Industrial",
                "station_horno_industrial",
                new[] { new FurnitureSocket("hornilla_1", SocketKind.Hornilla, new Vector2(0.00f, 0.30f), 1) }),
            new KitchenSocketHostSpec(
                "Station_MesonSur", "kitchen_worktop", Array.Empty<FurnitureSocket>()),
            new KitchenSocketHostSpec("Station_Fregadero Doble", "station_fregadero", Array.Empty<FurnitureSocket>()),
            new KitchenSocketHostSpec("Station_Refrigerador Alto", "station_refrigerador", Array.Empty<FurnitureSocket>()),
            new KitchenSocketHostSpec("Station_Microondas Gourmet", "station_microondas", Array.Empty<FurnitureSocket>()),
            new KitchenSocketHostSpec("CraftingStation_Procesador Culinario", "station_procesador", Array.Empty<FurnitureSocket>()),
            new KitchenSocketHostSpec("CraftingStation_Molino de Grano", "station_molino", Array.Empty<FurnitureSocket>())
        };

        private static readonly KitchenPropSocketBinding[] CanonicalAuditPropBindings =
        {
            new KitchenPropSocketBinding("Prop_CookingPot", "Station_Cocina a Gas", "stove_01", "hornilla_izq"),
            new KitchenPropSocketBinding("Prop_DishRack", "Prop_DishCounterBase", null, "escurridor"),
            new KitchenPropSocketBinding("Prop_Prep_CuttingBoard", "CraftingStation_Mesa de Amasado", "station_mesaamasado", "tabla"),
            new KitchenPropSocketBinding("Prop_Prep_ChefKnife", "CraftingStation_Mesa de Amasado", "station_mesaamasado", "cuchillo"),
            new KitchenPropSocketBinding("Prop_Prep_IngredientContainers", "Station_Mesa de Preparacion", "kitchen_worktop", "frascos"),
            new KitchenPropSocketBinding("Prop_Prep_StandMixer", "Station_Mesa de Preparacion", "kitchen_worktop", "batidora")
        };

        /// <summary>
        /// VDC-K2: Configura FurnitureSocketHost en los muebles de cocina de la escena dada,
        /// asigna sockets iniciales, enlaza dishSpawnPoint / dishSlots y reparenta los 6 props
        /// de la auditoría como hijos de sus sockets.
        /// </summary>
        internal static int ConfigureCanonicalKitchenSockets(Scene scene, out int propsReparented)
        {
            propsReparented = 0;
            if (!scene.IsValid() || !scene.isLoaded)
                return 0;

            var all = GetAllTransforms(scene);
            SeatCanonicalSpiceShelfOnFloor(scene, all);
            all = GetAllTransforms(scene);

            var gridObjects = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<GridObject>(true))
                .Where(g => g != null)
                .ToList();

            int hostsConfigured = 0;
            for (int i = 0; i < CanonicalKitchenSocketHostSpecs.Length; i++)
            {
                KitchenSocketHostSpec spec = CanonicalKitchenSocketHostSpecs[i];
                GameObject hostObj = FindKitchenHost(all, gridObjects, spec.HostName, spec.HostFurnitureId);
                if (hostObj == null) continue;

                FurnitureSocketHost host = hostObj.GetComponent<FurnitureSocketHost>();
                if (host == null) host = hostObj.AddComponent<FurnitureSocketHost>();

                host.sockets = new List<FurnitureSocket>();
                if (spec.Sockets != null)
                {
                    for (int s = 0; s < spec.Sockets.Length; s++)
                    {
                        FurnitureSocket def = spec.Sockets[s];
                        host.sockets.Add(new FurnitureSocket(def.id, def.kind, def.localPos, def.sortingOffset));
                    }
                }

                host.EnsureSockets(allowPresentationRefresh: true);

                // Enlazar dishSpawnPoint en estaciones de cocina
                CookingStation cookingStation = hostObj.GetComponent<CookingStation>();
                if (cookingStation != null)
                {
                    Transform burner = host.GetFreeSocket(SocketKind.Hornilla) ?? host.GetFreeSocket(SocketKind.Cubierta);
                    if (burner != null)
                    {
                        cookingStation.dishSpawnPoint = burner;
                        EditorUtility.SetDirty(cookingStation);
                    }
                }

                // Enlazar dishSlots en DeliveryCounter
                DeliveryCounter deliveryCounter = hostObj.GetComponent<DeliveryCounter>();
                if (deliveryCounter != null)
                {
                    deliveryCounter.dishSlots = new List<Transform>();
                    for (int s = 0; s < host.sockets.Count; s++)
                    {
                        if (host.sockets[s].kind == SocketKind.Bandeja)
                        {
                            Transform slotTr = host.GetSocket(host.sockets[s].id);
                            if (slotTr != null) deliveryCounter.dishSlots.Add(slotTr);
                        }
                    }
                    EditorUtility.SetDirty(deliveryCounter);
                }

                EditorUtility.SetDirty(host);
                EditorUtility.SetDirty(hostObj);
                hostsConfigured++;
            }

            // Reparentar los 6 props decorativos de la auditoría bajo sus sockets correspondientes
            all = GetAllTransforms(scene);
            for (int i = 0; i < CanonicalAuditPropBindings.Length; i++)
            {
                KitchenPropSocketBinding binding = CanonicalAuditPropBindings[i];
                GameObject prop = FindInList(all, binding.PropName);
                if (prop == null) continue;

                GameObject hostObj = FindKitchenHost(all, gridObjects, binding.HostName, binding.HostFurnitureId);
                if (hostObj == null) continue;

                FurnitureSocketHost host = hostObj.GetComponent<FurnitureSocketHost>();
                if (host == null) continue;

                if (host.AttachDecorativeProp(binding.SocketId, prop, applySorting: true))
                {
                    SpriteRenderer propSr = prop.GetComponent<SpriteRenderer>();
                    if (propSr != null)
                    {
                        if (KitchenFurniturePresentation.IsLegacyUtensil(prop.name)) propSr.enabled = false;
                        EditorUtility.SetDirty(propSr);
                    }
                    EditorUtility.SetDirty(prop);
                    propsReparented++;
                }
            }

            return hostsConfigured;
        }

        private static GameObject FindKitchenHost(
            List<Transform> all,
            List<GridObject> gridObjects,
            string hostName,
            string furnitureId)
        {
            GameObject byName = FindInList(all, hostName);
            if (byName != null) return byName;
            // Los dos mesones comparten FurnitureSO. No trasladar la batidora al sur.
            if (furnitureId == "kitchen_worktop")
            {
                var cell = KitchenLayoutPlan.PositionOf(furnitureId, hostName == "Station_MesonSur" ? 1 : 5);
                return gridObjects.Find(o => o != null && o.gridPosition == cell &&
                    o.furnitureData != null && o.furnitureData.furnitureID == furnitureId)?.gameObject;
            }

            if (!string.IsNullOrEmpty(furnitureId))
            {
                for (int i = 0; i < gridObjects.Count; i++)
                {
                    GridObject go = gridObjects[i];
                    if (go != null && go.furnitureData != null &&
                        string.Equals(go.furnitureData.furnitureID, furnitureId, StringComparison.OrdinalIgnoreCase))
                    {
                        return go.gameObject;
                    }
                }
            }

            return null;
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
