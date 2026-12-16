#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Farming;
using VillaDelChef.NPC;
using VillaDelChef.Restaurant;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Builder R2: Ciudad completa de Vicuña 2026 en <c>05_Vicuna.unity</c> a partir de la trama
    /// real extraída de OpenStreetMap (<c>OSM/vicuna_trama.json</c>).
    /// - Tilemaps para suelo continuo (cero vacíos negros/grises), veredas de cemento gris (R16) y
    ///   calzadas de asfalto (estrictamente excluidas de la Plaza Gabriela Mistral 60×50, R24).
    /// - Plaza Gabriela Mistral V3 ampliada (60×50 tiles, centro 56,27) con memorial v5 y escenario
    ///   protegidos intactos.
    /// - Restaurante del jugador (<c>RestaurantFacade</c>) con frente de 10 tiles frente a la plaza
    ///   cruzando el paso de cebra de Calle Chacabuco, flanqueado por Panadería, Carnicería Bruno,
    ///   Condimentos y Verduras Elena (esquema del Word), sin restos del huerto viejo ni lote gris.
    /// - Los 45 puntos de la leyenda + 10 hitos extra del dueño ubicados en su manzana real OSM,
    ///   usando fachadas dedicadas solo cuando corresponden y fachada genérica sin letrero + marcador
    ///   <c>TODO_ARTE_fachada_&lt;nombre&gt;</c> en el resto (nunca repitiendo letreros de otro negocio).
    /// - Interiores de manzana agrupados con <c>BoxCollider2D</c> sólido bajo <see cref="VicunaChunkCuller"/>
    ///   (chunks 32×32) para rendimiento móvil, bordes escénicos no caminables y <c>WorldBounds</c> (R23).
    /// - Nunca invoca <c>EditorApplication.Exit</c> (R30).
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        public const string VicunaTramaJsonPath =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/OSM/vicuna_trama.json";

        public const string VicunaCity2026RootName = "Vicuna_City_2026";
        public const float VicunaCityChunkSize = 32f;

        // Cuadra comercial frente a la plaza (costado sur de Calle Chacabuco, mirando hacia la plaza
        // cruzando el paso de cebra en X=56, Y=-2, conforme a esquema_restaurante_proveedores.png).
        public static readonly Vector3 City2026RestaurantFacadePosition = new Vector3(56f, -11f, 0f);
        public const float City2026RestaurantFrontageTiles = 10f;
        public static readonly Vector3 City2026CrosswalkCenter = new Vector3(56f, -2f, 0f);

        public static readonly Dictionary<string, Vector3> City2026StorefrontPositions =
            new Dictionary<string, Vector3>(StringComparer.Ordinal)
            {
                // Fila comercial frente a la plaza (Y = -11, vereda comercial Y = -6..-4):
                // Panadería | Carnicería Bruno | [RESTAURANTE 10u] | Condimentos | Verduras Elena
                { "Tienda_Panaderia_Tomas",      new Vector3(43f, -11f, 0f) },
                { "Tienda_Carniceria_Bruno",     new Vector3(48f, -11f, 0f) },
                { "Tienda_Especias_Condimentos", new Vector3(64f, -11f, 0f) },
                { "Tienda_Verduleria_Elena",     new Vector3(69f, -11f, 0f) },
                { "Tienda_Pescaderia_Marina",    new Vector3(81f, -11f, 0f) },
                // Costado oeste de San Martín frente a la plaza
                { "Tienda_Queseria_Sofia",       new Vector3(11f,  12f, 0f) },
                { "Tienda_Bazar_Amelia",         new Vector3(11f,  18f, 0f) }
            };

        // Calles principales requeridas con cartel de nombre
        public static readonly string[] RequiredCity2026StreetNames =
        {
            "Sargento Aldea",
            "Freire",
            "Infante",
            "San Martín",
            "Arturo Prat",
            "José Miguel Carrera",
            "Condell",
            "Baquedano",
            "Riquelme",
            "Yungay",
            "Gabriela Mistral",
            "Chacabuco",
            "O'Higgins",
            "Alameda Las Delicias",
            "Maipú",
            "Los Guindos",
            "Néstor Iribarren",
            "Hierro Viejo",
            "Callejón Las Purísimas",
            "San Isidro",
            "Cerro de La Virgen"
        };

        // Únicas fachadas con arte propio dedicado (PROHIBIDO reutilizarlas para otros negocios)
        private static readonly Dictionary<string, string> DedicatedPoiFacadePaths =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "VIC-002", "Assets/_Projet/Art/Exterior/Facades/facade_municipalidad_vicuna.png" },
                { "VIC-003", "Assets/_Projet/Art/Exterior/Facades/facade_iglesia_inmaculada_vicuna.png" },
                { "VIC-004", "Assets/_Projet/Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_museo_arte_sacro_vicuna.png" },
                { "VIC-005", "Assets/_Projet/Art/Exterior/Facades/facade_pueblito_artesanos_vicuna.png" },
                { "VIC-006", "Assets/_Projet/Art/Exterior/Facades/facade_casa_cultura_vicuna.png" },
                { "VIC-007", "Assets/_Projet/Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_teatro_municipal_vicuna.png" },
                { "VIC-019", "Assets/_Projet/Art/Exterior/Facades/facade_comercio_vicuna_right_cruz_verde.png" },
                { "VIC-024", "Assets/_Projet/Art/Exterior/Facades/facade_hotel_terral_left.png" }
            };

        // Fachadas genéricas SIN letrero comercial (seguras para POIs con TODO_ARTE_fachada_<nombre>)
        private static readonly string[] GenericSignlessFacadePaths =
        {
            "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_vicuna.png",
            "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_blanca.png",
            "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_balcon.png",
            "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_porton.png",
            "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_reja.png",
            "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_zaguan.png"
        };

        // Mapeo de POIs de la leyenda a GameObjects preexistentes en 05_Vicuna para reubicarlos por identidad
        private static readonly Dictionary<string, string> PoiToExistingLandmarkName =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "VIC-001", "Landmark_Torre_Bauer" },
                { "VIC-002", "Landmark_Municipalidad_Vicuna" },
                { "VIC-003", "Landmark_Iglesia_Inmaculada_Concepcion" },
                { "VIC-004", "Landmark_Museo_Arte_Sacro" },
                { "VIC-005", "Landmark_Pueblito_de_los_Artesanos" },
                { "VIC-006", "Landmark_Casa_de_la_Cultura" },
                { "VIC-007", "Landmark_Teatro_Municipal" },
                { "VIC-010", "Store_Heladeria_La_Bilbaina" },
                { "VIC-012", "Store_Cafe_Zamora" },
                { "VIC-015", "Store_Fuente_El_Cobre" },
                { "VIC-019", "Store_Farmacia_Cruz_Verde" },
                { "VIC-020", "Store_Supermercado_Unimarc" },
                { "VIC-021", "Store_BancoEstado_Vicuna" },
                { "VIC-024", "Hotel_Terral_and_Spa" }
            };

        #region Trama JSON Schema

        [Serializable]
        public sealed class VicunaTramaData
        {
            public TramaMeta meta;
            public TramaPlaza plaza;
            public string[] named_streets;
            public TramaAxis[] major_axes;
            public TramaStreet[] streets;
            public TramaBlock[] blocks;
            public TramaBuilding[] buildings;
            public TramaPoi[] pois;
            public TramaFastTravelStop[] fast_travel_stops;
            public TramaBorder[] borders;
        }

        [Serializable]
        public sealed class TramaFastTravelStop
        {
            public string id;
            public string display_name;
            public string sector;
            public float x;
            public float y;
            public float arrival_x;
            public float arrival_y;
            public bool is_mirador;
        }

        [Serializable]
        public sealed class TramaMeta
        {
            public string source;
            public string attribution;
            public string generated_utc;
            public float rotation_deg;
            public float meters_per_tile;
            public float center_meters_per_tile;
            public float outer_meters_per_tile;
            public float road_width_tiles;
            public float sidewalk_width_tiles;
            public TramaBounds center_ring_bounds;
            public TramaBounds transition_ring_bounds;
            public TramaBounds playable_bounds;
            public TramaBounds world_bounds;
        }

        [Serializable]
        public sealed class TramaBounds
        {
            public float min_x;
            public float max_x;
            public float min_y;
            public float max_y;
        }

        [Serializable]
        public sealed class TramaPlaza
        {
            public string name;
            public float min_x;
            public float max_x;
            public float min_y;
            public float max_y;
            public float center_x;
            public float center_y;
            public float width_tiles;
            public float height_tiles;
        }

        [Serializable]
        public sealed class TramaAxis
        {
            public string name;
            public string orientation;
            public float coord;
        }

        [Serializable]
        public sealed class TramaPoint
        {
            public float x;
            public float y;
        }

        [Serializable]
        public sealed class TramaStreet
        {
            public string id;
            public string name;
            public string highway;
            public string kind;
            public string ring;
            public float width_tiles;
            public TramaPoint[] points;
        }

        [Serializable]
        public sealed class TramaBlock
        {
            public string id;
            public float min_x;
            public float max_x;
            public float min_y;
            public float max_y;
            public bool is_plaza;
            public string ring;
        }

        [Serializable]
        public sealed class TramaBuilding
        {
            public string id;
            public string name;
            public string building;
            public float cx;
            public float cy;
            public float min_x;
            public float max_x;
            public float min_y;
            public float max_y;
        }

        [Serializable]
        public sealed class TramaPoi
        {
            public string id;
            public string name;
            public string category;
            public string address;
            public float lat;
            public float lon;
            public float x;
            public float y;
            public string source;
        }

        [Serializable]
        public sealed class TramaBorder
        {
            public string id;
            public string kind;
            public string name;
            public TramaPoint[] points;
        }

        #endregion

        /// <summary>
        /// Carga <c>vicuna_trama.json</c> desde disco.
        /// </summary>
        public static VicunaTramaData LoadVicunaTrama()
        {
            if (!File.Exists(VicunaTramaJsonPath))
                throw new FileNotFoundException("No se encontró la trama OSM de Vicuña: " + VicunaTramaJsonPath);

            string json = File.ReadAllText(VicunaTramaJsonPath, Encoding.UTF8);
            VicunaTramaData data = JsonUtility.FromJson<VicunaTramaData>(json);
            if (data == null || data.meta == null || data.plaza == null)
                throw new InvalidDataException("vicuna_trama.json inválido o incompleto.");

            return data;
        }

        /// <summary>
        /// Punto de entrada batch R2: construye el mapa completo de Vicuña 2026 en <c>05_Vicuna.unity</c>
        /// leyendo <c>vicuna_trama.json</c> y guarda la escena. Nunca invoca <c>EditorApplication.Exit</c> (R30).
        /// </summary>
        public static void BuildVicunaCity2026Batch()
        {
            if (!File.Exists(CityScenePath))
            {
                Debug.Log("[PlazaCompositionBuilder] 05_Vicuna.unity no existe aún; ejecutando SplitRestaurantAndCityBatch().");
                if (!SplitRestaurantAndCityBatch() || !File.Exists(CityScenePath))
                {
                    Debug.LogError("[PlazaCompositionBuilder] No se pudo preparar " + CityScenePath);
                    return;
                }
            }

            List<Row> plazaRows = ReadPlan(CsvPathV2);
            List<Row> sectorRows = ReadPlan(CsvPathSectoresV1);
            SyncPlazaV2SpritesToProject(plazaRows);
            SyncSectoresV1SpritesToProject(sectorRows);

            Scene scene = EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Single);
            GameObject cityRoot = BuildVicunaCity2026InScene(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);

            VicunaChunkCuller culler = cityRoot != null ? cityRoot.GetComponent<VicunaChunkCuller>() : null;
            string perfSummary = culler != null
                ? culler.BuildPerformanceReport(PlazaV3Center).ToSummaryString()
                : "sin culler";
            Debug.Log("[PlazaCompositionBuilder] BuildVicunaCity2026Batch (R2B) completado en " + CityScenePath +
                      " (saved=" + saved + ", " + perfSummary + ").");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Construir Ciudad Vicuña 2026 (R2 Batch)", false, 214)]
        public static void BuildVicunaCity2026Menu()
        {
            BuildVicunaCity2026Batch();
        }

        /// <summary>
        /// Construye de forma idempotente la ciudad completa de Vicuña 2026 en <paramref name="scene"/>
        /// leyendo <c>vicuna_trama.json</c>.
        /// </summary>
        public static GameObject BuildVicunaCity2026InScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("La escena indicada no es válida o no está cargada.", "scene");

            VicunaTramaData trama = LoadVicunaTrama();
            LogVicunaTramaSummary(trama);

            // 1. Limpiar construcciones previas y restos del huerto viejo / lote gris en 05_Vicuna (Pasada 19)
            CleanupLegacyCityAndOldHuertoRemnants(scene);

            GameObject cityRoot = new GameObject(VicunaCity2026RootName);
            if (cityRoot.scene != scene)
                SceneManager.MoveGameObjectToScene(cityRoot, scene);

            VicunaChunkCuller culler = cityRoot.AddComponent<VicunaChunkCuller>();
            culler.chunkSize = VicunaCityChunkSize;
            culler.activeRadiusTiles = 58f;

            // 2. Tilemaps de suelo base, veredas de cemento gris y calzadas de asfalto (sin asfalto en plaza R24)
            int totalTilemapCells = BuildCity2026Tilemaps(cityRoot.transform, trama);
            culler.totalTilemapCells = totalTilemapCells;

            // 3. Pasos de cebra (incluyendo el cruce frente al restaurante hacia la plaza)
            Transform markingsGroup = CreateGroup(cityRoot.transform, "Senaletica_Y_Cruces");
            BuildCity2026CrosswalksAndStreetSigns(markingsGroup, trama);

            // 4. Plaza Gabriela Mistral V3 ampliada 60×50 (X 26..86, Y 2..52, centro 56, 27)
            BuildPlazaV3InScene(scene);

            // 5. Restaurante (lote de 10 tiles frente a la plaza) + 7 Tienda_* en orden del Word/OSM
            Transform commercialGroup = CreateGroup(cityRoot.transform, "CuadraComercial_Restaurante");
            BuildCity2026RestaurantAndSuppliers(scene, commercialGroup);

            // 5B. Red de 5 paraderos de colectivo/micro (R2B: Restaurante, Plaza, Terminal, Hospital, Mirador)
            Transform stopsGroup = CreateGroup(cityRoot.transform, "Paraderos_Micro_Vicuna");
            BuildCity2026FastTravelStops(stopsGroup, trama);

            // 6. Los 45 puntos de la leyenda + hitos extra del dueño en sus manzanas OSM
            Transform chunksRoot = CreateGroup(cityRoot.transform, "Chunks_32x32");
            Dictionary<Vector2Int, Transform> chunkMap = new Dictionary<Vector2Int, Transform>();
            BuildCity2026LandmarksAndPois(scene, cityRoot.transform, chunksRoot, chunkMap, trama);

            // 7. CALLES1: NO rellenar manzanas todavía; el dueño diseñará cuadra por cuadra tras validar calles limpias.
            // BuildCity2026BlockInteriorsInChunks(chunksRoot, chunkMap, trama);

            // 8. Bordes escénicos no caminables (Cerro de La Virgen, ex-Línea Férrea, Ruta 41, Río Elqui, Puente Fiscal)
            Transform bordersGroup = CreateGroup(cityRoot.transform, "Bordes_NoCaminables");
            BuildCity2026NonWalkableBorders(bordersGroup, trama);

            // 9. WorldBounds cerrados alrededor del área caminable (R23)
            BuildCity2026WorldBounds(cityRoot.transform, trama.meta.playable_bounds);

            // 10. Registrar chunks en VicunaChunkCuller y evaluar vista inicial en la plaza (56, 27)
            RegisterChunksOnCuller(culler, chunkMap);
            culler.UpdateCulling(PlazaV3Center);

            // 11. Actualizar waypoints peatonales y reparar materiales rotos
            UpdatePedestrianWaypointsForPlazaV3(scene);
            RepairBrokenRendererMaterials(scene);

            return cityRoot;
        }

        private static void CleanupLegacyCityAndOldHuertoRemnants(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject go = roots[i];
                if (go == null)
                    continue;

                string n = go.name;
                if (string.Equals(n, VicunaCity2026RootName, StringComparison.Ordinal) ||
                    string.Equals(n, SectorsRootName, StringComparison.Ordinal) ||
                    string.Equals(n, "00_Outer_Dense_Perimeter_Fog", StringComparison.Ordinal) ||
                    string.Equals(n, "01_Streets_Calzadas_Veredas", StringComparison.Ordinal) ||
                    string.Equals(n, "02_EastMarket_Expansion_Bulevar", StringComparison.Ordinal) ||
                    string.Equals(n, "Urban_Base_Cement", StringComparison.Ordinal) ||
                    string.Equals(n, "RestaurantLot_Pavement", StringComparison.Ordinal) ||
                    string.Equals(n, "Bulevar_Bounds_North", StringComparison.Ordinal) ||
                    string.Equals(n, "Bulevar_Bounds_South", StringComparison.Ordinal) ||
                    n.StartsWith("WorldBounds_", StringComparison.Ordinal) ||
                    n.StartsWith("SanMartin_", StringComparison.Ordinal) ||
                    n.StartsWith("ArturoPrat_", StringComparison.Ordinal) ||
                    n.StartsWith("GabrielaMistral_", StringComparison.Ordinal) ||
                    n.StartsWith("Chacabuco_", StringComparison.Ordinal) ||
                    n.StartsWith("Infante_", StringComparison.Ordinal) ||
                    n.StartsWith("Casona_Colonial_", StringComparison.Ordinal) ||
                    n.StartsWith("CropPlot", StringComparison.Ordinal) ||
                    n.StartsWith("Fence_Rustic", StringComparison.Ordinal) ||
                    n.StartsWith("ExpansionSign_exp_crops", StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }

            // Eliminar cualquier resto profundo del huerto viejo en 05_Vicuna (el huerto vive ahora en 02_Restaurant)
            List<Transform> all = CollectAllTransforms(scene);
            List<GameObject> toRemove = new List<GameObject>();
            for (int i = 0; i < all.Count; i++)
            {
                Transform t = all[i];
                if (t == null)
                    continue;
                string n = t.name;
                if (t.GetComponent<CropPlot>() != null ||
                    string.Equals(n, "01_Streets_Calzadas_Veredas", StringComparison.Ordinal) ||
                    string.Equals(n, "02_EastMarket_Expansion_Bulevar", StringComparison.Ordinal) ||
                    n.IndexOf("galpon_huerto", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("tonel_riego", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("SV1_Parcela", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("SV1_fence_", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Huerto_Oeste", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.IndexOf("Fence_Rustic_Garden", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    n.StartsWith("Store_store_", StringComparison.Ordinal) ||
                    string.Equals(n, "Tienda_Pescaderia_Lucas", StringComparison.Ordinal) ||
                    string.Equals(n, "Casona_Colonial_2", StringComparison.Ordinal) ||
                    string.Equals(n, "Casona_Colonial_3", StringComparison.Ordinal) ||
                    string.Equals(n, "Casona_Colonial_4", StringComparison.Ordinal) ||
                    string.Equals(n, "Casona_Colonial_5", StringComparison.Ordinal) ||
                    string.Equals(n, "Casona_Colonial_6", StringComparison.Ordinal) ||
                    string.Equals(n, "Store_Chivato_Negro", StringComparison.Ordinal) ||
                    string.Equals(n, "Store_La_Casona_234", StringComparison.Ordinal) ||
                    string.Equals(n, "Store_Cafe_Elqui_Chacabuco", StringComparison.Ordinal) ||
                    string.Equals(n, "Store_Emporio_Chacabuco", StringComparison.Ordinal))
                {
                    toRemove.Add(t.gameObject);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                if (toRemove[i] != null)
                    UnityEngine.Object.DestroyImmediate(toRemove[i]);
            }

            // Conservar o restaurar UrbanBase_SRPBatch_Tilemap (modo SRPBatch requerido bajo [City_Vicuna_World]) sin tiles de cemento legados
            bool foundSrpTilemap = false;
            GameObject cityWorldRoot = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                if (string.Equals(all[i].name, "[City_Vicuna_World]", StringComparison.Ordinal))
                    cityWorldRoot = all[i].gameObject;
                if (string.Equals(all[i].name, "UrbanBase_SRPBatch_Tilemap", StringComparison.Ordinal))
                {
                    foundSrpTilemap = true;
                    Tilemap legacyTm = all[i].GetComponent<Tilemap>();
                    if (legacyTm != null)
                        legacyTm.ClearAllTiles();
                    TilemapRenderer legacyTr = all[i].GetComponent<TilemapRenderer>();
                    if (legacyTr != null)
                    {
                        legacyTr.mode = TilemapRenderer.Mode.SRPBatch;
                        legacyTr.sortingOrder = -90;
                    }
                }
            }

            if (!foundSrpTilemap && cityWorldRoot != null)
            {
                if (cityWorldRoot.GetComponent<Grid>() == null)
                {
                    Grid g = cityWorldRoot.AddComponent<Grid>();
                    g.cellSize = Vector3.one;
                }
                GameObject srpGo = new GameObject("UrbanBase_SRPBatch_Tilemap");
                srpGo.transform.SetParent(cityWorldRoot.transform, false);
                srpGo.AddComponent<Tilemap>();
                TilemapRenderer srpTr = srpGo.AddComponent<TilemapRenderer>();
                srpTr.mode = TilemapRenderer.Mode.SRPBatch;
                srpTr.sortingOrder = -90;
            }
        }

        private struct CleanedRoadSegment
        {
            public Vector2 A;
            public Vector2 B;
            public int WidthTiles; // 3 (primary/secondary), 2 (tertiary/residential/unclassified), 1 (service/living_street)
            public bool HasYellowLine;
            public bool IsPerimeter;

            public float Length => Vector2.Distance(A, B);
        }

        private static int BuildCity2026Tilemaps(Transform cityRoot, VicunaTramaData trama)
        {
            GameObject gridGo = new GameObject("Vicuna_Tilemap_Grid");
            gridGo.transform.SetParent(cityRoot, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            Tilemap groundMap = CreateTilemapLayer(gridGo.transform, "Tilemap_GroundBase", -60);
            Tilemap waterMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Water", -45);
            Tilemap trailMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Trails", -42);
            Tilemap sidewalkMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Sidewalks", -40);
            Tilemap curbMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Curbs", -38);
            Tilemap roadMap = CreateTilemapLayer(gridGo.transform, "Tilemap_Roads", -35);

            string maicilloPath = ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/maicillo.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/maicillo.png");
            string cespedPath = ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/cesped_centro.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/cesped_centro.png");

            // Escala 0.5f en sprites 32x32 (PPU=16 -> 2x2 u) para que 1 celda Tilemap = exactamente 1x1 tile sin solapamiento
            Tile cementTile = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_cement_vicuna.png", Color.white, 0.5f);
            Tile asphaltYellowVTile = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/road_asphalt_vicuna.png", Color.white, 0.5f);
            Tile asphaltYellowHTile = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/road_asphalt_vicuna.png", Color.white, 0.5f, 90f);
            // Asfalto liso sin línea amarilla (calibrado al RGB oscuro real de road_asphalt_vicuna: 50, 52, 56 sobre maicillo granular)
            Tile asphaltPlainTile = CreateScaledRuntimeTile(maicilloPath, new Color(0.22f, 0.255f, 0.355f, 1f), 0.5f);
            // Solera de andesita (32x8 PPU=16 -> 1x0.25 u al escalar 0.5f) pre-orientada por borde N/S/E/O para batch SetTiles rápido
            Tile soleraNorthTile = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_solera_vicuna.png", Color.white, 0.5f, 0f, new Vector3(0f, 0.38f, 0f));
            Tile soleraSouthTile = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_solera_vicuna.png", Color.white, 0.5f, 0f, new Vector3(0f, -0.38f, 0f));
            Tile soleraEastTile  = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_solera_vicuna.png", Color.white, 0.5f, 90f, new Vector3(0.38f, 0f, 0f));
            Tile soleraWestTile  = CreateScaledRuntimeTile("Assets/_Projet/Art/Environment/Tiles/floor_solera_vicuna.png", Color.white, 0.5f, 90f, new Vector3(-0.38f, 0f, 0f));
            // Suelo interior de manzanas sin construir: tierra / pasto seco elquino (sin patrón cuadriculado de cemento)
            Tile elquiEarthTile = CreateScaledRuntimeTile(maicilloPath, new Color(0.84f, 0.79f, 0.68f, 1f), 0.5f);
            Tile dirtTrailTile = CreateScaledRuntimeTile(maicilloPath, new Color(0.74f, 0.63f, 0.48f, 1f), 0.5f);
            Tile valleyGrassTile = CreateScaledRuntimeTile(cespedPath, Color.white, 0.5f);
            Tile riverWaterTile = CreateScaledRuntimeTile(maicilloPath, new Color(0.18f, 0.52f, 0.84f, 1f), 0.5f);

            TramaBounds wb = trama.meta.world_bounds;
            TramaBounds pb = trama.meta.playable_bounds;

            int minX = Mathf.FloorToInt(wb.min_x) - 4;
            int maxX = Mathf.CeilToInt(wb.max_x) + 4;
            int minY = Mathf.FloorToInt(wb.min_y) - 4;
            int maxY = Mathf.CeilToInt(wb.max_y) + 4;

            // 1. Suelo continuo en bloque sobre TODO world_bounds (cero vacíos negros/grises):
            //    Interior de manzanas en tierra/pasto seco elquino (NO cemento); exterior en césped del valle.
            int totalW = maxX - minX + 1;
            int totalH = maxY - minY + 1;
            BoundsInt fullArea = new BoundsInt(minX, minY, 0, totalW, totalH, 1);
            TileBase[] baseTiles = new TileBase[totalW * totalH];
            TileBase outerTile = valleyGrassTile != null ? (TileBase)valleyGrassTile : (TileBase)elquiEarthTile;
            TileBase innerTile = elquiEarthTile != null ? (TileBase)elquiEarthTile : outerTile;

            for (int y = 0; y < totalH; y++)
            {
                int wy = minY + y;
                bool inPlayableY = wy >= pb.min_y && wy <= pb.max_y;
                int rowOffset = y * totalW;
                for (int x = 0; x < totalW; x++)
                {
                    int wx = minX + x;
                    bool inPlayable = inPlayableY && wx >= pb.min_x && wx <= pb.max_x;
                    baseTiles[rowOffset + x] = inPlayable ? innerTile : outerTile;
                }
            }
            groundMap.SetTilesBlock(fullArea, baseTiles);

            // Respaldo SpriteRenderer continuo de tierra elquina bajo Tilemap_GroundBase (sortingOrder -65)
            // para cobertura de suelo garantizada en pruebas heredadas sin introducir cemento cuadriculado.
            if (!string.IsNullOrEmpty(maicilloPath))
            {
                GameObject groundBackdrop = CreatePlazaV3TiledSprite(
                    cityRoot,
                    "City2026_ElquiGroundBackdrop",
                    maicilloPath,
                    0.5f * (WorldMinX + WorldMaxX),
                    0.5f * (WorldMinY + WorldMaxY),
                    (WorldMaxX - WorldMinX) + 8f,
                    (WorldMaxY - WorldMinY) + 8f,
                    -65);
                if (groundBackdrop != null)
                {
                    SpriteRenderer bgSr = groundBackdrop.GetComponent<SpriteRenderer>();
                    if (bgSr != null)
                        bgSr.color = new Color(0.84f, 0.79f, 0.68f, 1f);
                }
            }

            // 2. Extraer y limpiar red vial OSM (unir duplicados/paralelos muy cercanos, cerrar intersecciones T/cruz,
            //    podar tramos sueltos < 4 tiles, aplicar anchos exactos 3/2/1 por clase OSM y excluir Plaza R24).
            int plazaMinX = Mathf.FloorToInt(PlazaV3MinX);
            int plazaMaxX = Mathf.CeilToInt(PlazaV3MaxX);
            int plazaMinY = Mathf.FloorToInt(PlazaV3MinY);
            int plazaMaxY = Mathf.CeilToInt(PlazaV3MaxY);

            List<CleanedRoadSegment> roadSegments = BuildCleanedRoadSegments(trama, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY,
                out List<(Vector2 a, Vector2 b)> dirtTrailSegments);

            HashSet<Vector3Int> roadCells = new HashSet<Vector3Int>();
            Dictionary<Vector3Int, int> roadOrientMask = new Dictionary<Vector3Int, int>(); // 1=H, 2=V, 3=cruce
            Dictionary<Vector3Int, bool> yellowCenterIsH = new Dictionary<Vector3Int, bool>();

            for (int i = 0; i < roadSegments.Count; i++)
            {
                CleanedRoadSegment seg = roadSegments[i];
                RasterizeExactWidthRoadSegment(
                    seg,
                    roadCells,
                    roadOrientMask,
                    yellowCenterIsH,
                    minX, maxX, minY, maxY,
                    plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
            }

            // Rasterizar senderos de tierra (footway/path/track/steps >= 4 tiles fuera de plaza y fuera de asfalto)
            HashSet<Vector3Int> trailCells = new HashSet<Vector3Int>();
            for (int i = 0; i < dirtTrailSegments.Count; i++)
            {
                RasterizeSingleTileLine(
                    dirtTrailSegments[i].a,
                    dirtTrailSegments[i].b,
                    trailCells,
                    minX, maxX, minY, maxY,
                    plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
            }

            // 3. Rasterizar Río Elqui (trama.borders kind="waterway") dentro de world_bounds
            HashSet<Vector3Int> waterCells = new HashSet<Vector3Int>();
            if (riverWaterTile != null && trama.borders != null)
            {
                for (int b = 0; b < trama.borders.Length; b++)
                {
                    TramaBorder bd = trama.borders[b];
                    if (bd == null || bd.points == null || bd.points.Length < 10)
                        continue;
                    if (!string.Equals(bd.kind, "waterway", StringComparison.OrdinalIgnoreCase))
                        continue;

                    for (int p = 0; p < bd.points.Length - 1; p++)
                    {
                        Vector2 a = new Vector2(bd.points[p].x, bd.points[p].y);
                        Vector2 c = new Vector2(bd.points[p + 1].x, bd.points[p + 1].y);
                        if ((a.x < minX - 10 && c.x < minX - 10) || (a.x > maxX + 10 && c.x > maxX + 10) ||
                            (a.y < minY - 10 && c.y < minY - 10) || (a.y > maxY + 10 && c.y > maxY + 10))
                            continue;
                        RasterizeClampedSegmentCells(a, c, 3, waterCells, minX, maxX, minY, maxY, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                    }
                }

                if (waterCells.Count > 0)
                {
                    Vector3Int[] wPos = new Vector3Int[waterCells.Count];
                    TileBase[] wTiles = new TileBase[waterCells.Count];
                    int wIdx = 0;
                    foreach (Vector3Int cell in waterCells)
                    {
                        wPos[wIdx] = cell;
                        wTiles[wIdx] = riverWaterTile;
                        wIdx++;
                    }
                    waterMap.SetTiles(wPos, wTiles);
                }
            }

            // 4. Vereda de cemento de EXACTAMENTE 1 tile a ambos lados de cada calle con asfalto
            //    (dilatación morfológica de 1 celda alrededor de roadCells, sin veredas dobles ni franjas sobrantes).
            HashSet<Vector3Int> sidewalkCells = new HashSet<Vector3Int>();
            foreach (Vector3Int rCell in roadCells)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = rCell.x + dx;
                        int ny = rCell.y + dy;
                        if (nx < minX || nx > maxX || ny < minY || ny > maxY) continue;
                        if (nx >= plazaMinX && nx <= plazaMaxX && ny >= plazaMinY && ny <= plazaMaxY) continue;
                        Vector3Int nb = new Vector3Int(nx, ny, 0);
                        if (!roadCells.Contains(nb) && !waterCells.Contains(nb))
                            sidewalkCells.Add(nb);
                    }
                }
            }

            // Aplicar senderos de tierra (solo fuera de asfalto, veredas y río)
            if (dirtTrailTile != null && trailCells.Count > 0)
            {
                List<Vector3Int> tPos = new List<Vector3Int>(trailCells.Count);
                List<TileBase> tTiles = new List<TileBase>(trailCells.Count);
                foreach (Vector3Int cell in trailCells)
                {
                    if (roadCells.Contains(cell) || sidewalkCells.Contains(cell) || waterCells.Contains(cell))
                        continue;
                    tPos.Add(cell);
                    tTiles.Add(dirtTrailTile);
                }
                if (tPos.Count > 0)
                    trailMap.SetTiles(tPos.ToArray(), tTiles.ToArray());
            }

            // Aplicar veredas de cemento gris (1 tile exacto) y solera de andesita en el borde que da al asfalto
            if (cementTile != null && sidewalkCells.Count > 0)
            {
                Vector3Int[] swPos = new Vector3Int[sidewalkCells.Count];
                TileBase[] swTiles = new TileBase[sidewalkCells.Count];
                int idx = 0;
                foreach (Vector3Int cell in sidewalkCells)
                {
                    swPos[idx] = cell;
                    swTiles[idx] = cementTile;
                    idx++;
                }
                sidewalkMap.SetTiles(swPos, swTiles);

                if (soleraNorthTile != null)
                {
                    List<Vector3Int> curbPos = new List<Vector3Int>(sidewalkCells.Count);
                    List<TileBase> curbTiles = new List<TileBase>(sidewalkCells.Count);
                    foreach (Vector3Int cell in sidewalkCells)
                    {
                        bool roadN = roadCells.Contains(new Vector3Int(cell.x, cell.y + 1, 0));
                        bool roadS = roadCells.Contains(new Vector3Int(cell.x, cell.y - 1, 0));
                        bool roadE = roadCells.Contains(new Vector3Int(cell.x + 1, cell.y, 0));
                        bool roadW = roadCells.Contains(new Vector3Int(cell.x - 1, cell.y, 0));
                        if (!roadN && !roadS && !roadE && !roadW)
                            continue;

                        curbPos.Add(cell);
                        if (roadN) curbTiles.Add(soleraNorthTile);
                        else if (roadS) curbTiles.Add(soleraSouthTile);
                        else if (roadE) curbTiles.Add(soleraEastTile);
                        else curbTiles.Add(soleraWestTile);
                    }
                    if (curbPos.Count > 0)
                        curbMap.SetTiles(curbPos.ToArray(), curbTiles.ToArray());
                }
            }

            // 5. Aplicar asfalto vehicular (cero tiles dentro de la plaza R24):
            //    Línea amarilla discontinua ÚNICAMENTE en el eje central de calles de 3 tiles (primary/secondary) y nunca en cruces.
            if (asphaltPlainTile != null && roadCells.Count > 0)
            {
                Vector3Int[] rdPos = new Vector3Int[roadCells.Count];
                TileBase[] rdTiles = new TileBase[roadCells.Count];
                int idx = 0;
                foreach (Vector3Int cell in roadCells)
                {
                    rdPos[idx] = cell;
                    bool isIntersection = roadOrientMask.TryGetValue(cell, out int mask) && mask == 3;
                    if (!isIntersection && yellowCenterIsH.TryGetValue(cell, out bool isHoriz))
                    {
                        rdTiles[idx] = isHoriz
                            ? (asphaltYellowHTile != null ? (TileBase)asphaltYellowHTile : asphaltPlainTile)
                            : (asphaltYellowVTile != null ? (TileBase)asphaltYellowVTile : asphaltPlainTile);
                    }
                    else
                    {
                        rdTiles[idx] = asphaltPlainTile;
                    }
                    idx++;
                }
                roadMap.SetTiles(rdPos, rdTiles);
            }

            Debug.Log($"[PlazaCompositionBuilder] CALLES1 Tilemaps: segmentos_limpios={roadSegments.Count}, " +
                      $"asfalto={roadCells.Count}, veredas={sidewalkCells.Count}, senderos={trailCells.Count}, agua={waterCells.Count}.");

            return (totalW * totalH) + sidewalkCells.Count + roadCells.Count + waterCells.Count;
        }

        private static List<CleanedRoadSegment> BuildCleanedRoadSegments(
            VicunaTramaData trama,
            int plazaMinX,
            int plazaMaxX,
            int plazaMinY,
            int plazaMaxY,
            out List<(Vector2 a, Vector2 b)> dirtTrailSegments)
        {
            List<CleanedRoadSegment> segments = new List<CleanedRoadSegment>();
            dirtTrailSegments = new List<(Vector2 a, Vector2 b)>();

            // 1. Calles perimetrales canónicas de la Plaza Gabriela Mistral (60x50, R24/R25):
            //    San Martín (tertiary, 2t), Arturo Prat (tertiary, 2t), Gabriela Mistral (residential, 2t), Chacabuco (tertiary, 2t).
            //    Ubicadas exactamente a 1 tile de vereda del borde de la plaza (X: 26..86, Y: 2..52).
            segments.Add(new CleanedRoadSegment { A = new Vector2(23.5f, -12f), B = new Vector2(23.5f, 64f), WidthTiles = 2, HasYellowLine = false, IsPerimeter = true });
            segments.Add(new CleanedRoadSegment { A = new Vector2(88.5f, -12f), B = new Vector2(88.5f, 64f), WidthTiles = 2, HasYellowLine = false, IsPerimeter = true });
            segments.Add(new CleanedRoadSegment { A = new Vector2(18f, 54.5f), B = new Vector2(94f, 54.5f), WidthTiles = 2, HasYellowLine = false, IsPerimeter = true });
            segments.Add(new CleanedRoadSegment { A = new Vector2(18f, -0.5f), B = new Vector2(94f, -0.5f), WidthTiles = 2, HasYellowLine = false, IsPerimeter = true });

            if (trama.streets != null)
            {
                for (int s = 0; s < trama.streets.Length; s++)
                {
                    TramaStreet st = trama.streets[s];
                    if (st == null || st.points == null || st.points.Length < 2)
                        continue;

                    int widthTiles = ResolveOsmRoadWidthTiles(st.highway, st.kind, out bool isDirtTrail, out bool hasYellow);
                    if (isDirtTrail)
                    {
                        float polyLen = 0f;
                        for (int p = 0; p < st.points.Length - 1; p++)
                            polyLen += Vector2.Distance(new Vector2(st.points[p].x, st.points[p].y), new Vector2(st.points[p + 1].x, st.points[p + 1].y));
                        if (polyLen < 4.0f)
                            continue;
                        for (int p = 0; p < st.points.Length - 1; p++)
                        {
                            Vector2 a = new Vector2(st.points[p].x, st.points[p].y);
                            Vector2 b = new Vector2(st.points[p + 1].x, st.points[p + 1].y);
                            if (IsPointInsideExpandedPlaza(a, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, 1f) &&
                                IsPointInsideExpandedPlaza(b, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, 1f))
                                continue;
                            dirtTrailSegments.Add((a, b));
                        }
                        continue;
                    }

                    if (widthTiles <= 0)
                        continue;

                    for (int p = 0; p < st.points.Length - 1; p++)
                    {
                        Vector2 a = new Vector2(st.points[p].x, st.points[p].y);
                        Vector2 b = new Vector2(st.points[p + 1].x, st.points[p + 1].y);
                        if (Vector2.Distance(a, b) < 0.35f)
                            continue;
                        // Omitir tramos internos a la plaza
                        if (IsPointInsideExpandedPlaza(a, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, -0.5f) &&
                            IsPointInsideExpandedPlaza(b, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, -0.5f))
                            continue;

                        segments.Add(new CleanedRoadSegment
                        {
                            A = a,
                            B = b,
                            WidthTiles = widthTiles,
                            HasYellowLine = hasYellow,
                            IsPerimeter = false
                        });
                    }
                }
            }

            // 2. Unir segmentos duplicados o paralelos muy cercanos (elimina manchones de asfalto en columna oeste, NE, SO y doble vía paralela)
            segments = MergeCloseParallelSegments(segments);
            segments = MergeCloseParallelSegments(segments);

            // 3. Cerrar intersecciones reales en T o en cruz (snap de extremos sueltos a calles cercanas sin invadir la plaza)
            SnapEndpointsToIntersections(segments, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);

            // 4. Eliminar tramos cortos sueltos (< 4 tiles que no conectan por ambos extremos) y tramos aislados (< 8 tiles)
            segments = PruneDisconnectedShortSegments(segments);

            return segments;
        }

        private static int ResolveOsmRoadWidthTiles(string highway, string kind, out bool isDirtTrail, out bool hasYellowLine)
        {
            isDirtTrail = false;
            hasYellowLine = false;
            string hw = (highway ?? string.Empty).Trim().ToLowerInvariant();
            string kd = (kind ?? string.Empty).Trim().ToLowerInvariant();

            if (hw == "footway" || hw == "path" || hw == "track" || hw == "steps" || kd == "footpath")
            {
                isDirtTrail = true;
                return 0;
            }
            if (hw == "primary" || hw == "secondary" || hw == "trunk")
            {
                hasYellowLine = true;
                return 3;
            }
            if (hw == "tertiary" || hw == "residential" || hw == "unclassified")
            {
                return 2;
            }
            if (hw == "service" || hw == "living_street" || kd == "alley")
            {
                return 1;
            }
            return 2;
        }

        private static bool IsPointInsideExpandedPlaza(Vector2 p, int minX, int maxX, int minY, int maxY, float pad)
        {
            return p.x >= minX - pad && p.x <= maxX + pad && p.y >= minY - pad && p.y <= maxY + pad;
        }

        private static List<CleanedRoadSegment> MergeCloseParallelSegments(List<CleanedRoadSegment> input)
        {
            // Ordenar por prioridad: perímetro de plaza primero, luego mayor ancho, luego mayor longitud
            List<CleanedRoadSegment> sorted = new List<CleanedRoadSegment>(input);
            sorted.Sort((u, v) =>
            {
                if (u.IsPerimeter != v.IsPerimeter) return u.IsPerimeter ? -1 : 1;
                if (u.WidthTiles != v.WidthTiles) return v.WidthTiles.CompareTo(u.WidthTiles);
                return v.Length.CompareTo(u.Length);
            });

            bool[] consumed = new bool[sorted.Count];
            List<CleanedRoadSegment> result = new List<CleanedRoadSegment>(sorted.Count);
            List<CleanedRoadSegment> extraTails = new List<CleanedRoadSegment>();

            for (int i = 0; i < sorted.Count; i++)
            {
                if (consumed[i]) continue;
                CleanedRoadSegment cur = sorted[i];
                Vector2 ab = cur.B - cur.A;
                float len = ab.magnitude;
                if (len < 0.25f) continue;
                Vector2 dir = ab / len;
                Vector2 perp = new Vector2(-dir.y, dir.x);

                for (int j = i + 1; j < sorted.Count; j++)
                {
                    if (consumed[j]) continue;
                    CleanedRoadSegment other = sorted[j];
                    Vector2 cd = other.B - other.A;
                    float lenO = cd.magnitude;
                    if (lenO < 0.25f) { consumed[j] = true; continue; }
                    Vector2 dirO = cd / lenO;

                    // Paralelos dentro de ~18 grados
                    if (Mathf.Abs(Vector2.Dot(dir, dirO)) < 0.95f)
                        continue;

                    // Proyectar other sobre el sistema local de cur
                    Vector2 ra = other.A - cur.A;
                    Vector2 rb = other.B - cur.A;
                    float ta = Vector2.Dot(ra, dir);
                    float tb = Vector2.Dot(rb, dir);
                    float na = Vector2.Dot(ra, perp);
                    float nb = Vector2.Dot(rb, perp);

                    float tMin = Mathf.Min(ta, tb);
                    float tMax = Mathf.Max(ta, tb);
                    float avgN = 0.5f * (na + nb);

                    // Solapamiento longitudinal (o continuidad inmediata <= 1.5 tiles)
                    if (tMax < -1.5f || tMin > len + 1.5f)
                        continue;

                    // Distancia perpendicular umbral: si no caben 2 veredas de 1 tile entre ambas calzadas, se fusionan en 1 sola calle
                    float minSep = cur.IsPerimeter
                        ? 4.2f
                        : (0.5f * (cur.WidthTiles + other.WidthTiles) + 2.6f);

                    if (Mathf.Abs(avgN) > minSep || Mathf.Abs(na) > minSep + 1.2f || Mathf.Abs(nb) > minSep + 1.2f)
                        continue;

                    // Fusionar other dentro de cur
                    consumed[j] = true;

                    // Solo extender longitud si no es perímetro fijo o si sigue la misma arteria
                    if (!cur.IsPerimeter)
                    {
                        float newTMin = Mathf.Min(0f, tMin);
                        float newTMax = Mathf.Max(len, tMax);
                        float shiftN = 0f;
                        if (cur.WidthTiles == other.WidthTiles)
                            shiftN = avgN * (lenO / (len + lenO));

                        Vector2 newOrigin = cur.A + perp * shiftN;
                        cur.A = newOrigin + dir * newTMin;
                        cur.B = newOrigin + dir * newTMax;
                        ab = cur.B - cur.A;
                        len = ab.magnitude;
                        if (len > 0.01f)
                        {
                            dir = ab / len;
                            perp = new Vector2(-dir.y, dir.x);
                        }
                        if (other.WidthTiles > cur.WidthTiles)
                        {
                            cur.WidthTiles = other.WidthTiles;
                            cur.HasYellowLine = other.HasYellowLine;
                        }
                    }
                    else
                    {
                        // Si other sobresale fuera del tramo perimetral de la plaza (ej. Chacabuco o San Martín continuando),
                        // conservar las colas externas fuera de [0..len] sin duplicar el tramo junto a la plaza.
                        if (tMin < -4.0f)
                        {
                            Vector2 outerPt = (ta < tb) ? other.A : other.B;
                            Vector2 joinPt = cur.A;
                            if (Vector2.Distance(outerPt, joinPt) >= 3.5f)
                                extraTails.Add(new CleanedRoadSegment { A = outerPt, B = joinPt, WidthTiles = other.WidthTiles, HasYellowLine = other.HasYellowLine });
                        }
                        if (tMax > len + 4.0f)
                        {
                            Vector2 outerPt = (ta > tb) ? other.A : other.B;
                            Vector2 joinPt = cur.B;
                            if (Vector2.Distance(joinPt, outerPt) >= 3.5f)
                                extraTails.Add(new CleanedRoadSegment { A = joinPt, B = outerPt, WidthTiles = other.WidthTiles, HasYellowLine = other.HasYellowLine });
                        }
                    }
                }

                result.Add(cur);
            }

            if (extraTails.Count > 0)
                result.AddRange(extraTails);

            return result;
        }

        private static void SnapEndpointsToIntersections(
            List<CleanedRoadSegment> segments,
            int plazaMinX,
            int plazaMaxX,
            int plazaMinY,
            int plazaMaxY)
        {
            const float connectedTol = 1.2f;
            const float maxSnapDist = 4.5f;

            for (int i = 0; i < segments.Count; i++)
            {
                CleanedRoadSegment seg = segments[i];
                if (seg.IsPerimeter) continue;

                seg.A = TrySnapEndpoint(i, seg.A, (seg.A - seg.B).normalized, segments, connectedTol, maxSnapDist, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                seg.B = TrySnapEndpoint(i, seg.B, (seg.B - seg.A).normalized, segments, connectedTol, maxSnapDist, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY);
                segments[i] = seg;
            }
        }

        private static Vector2 TrySnapEndpoint(
            int selfIdx,
            Vector2 pt,
            Vector2 outwardDir,
            List<CleanedRoadSegment> segments,
            float connectedTol,
            float maxSnapDist,
            int plazaMinX,
            int plazaMaxX,
            int plazaMinY,
            int plazaMaxY)
        {
            float bestDist = float.MaxValue;
            Vector2 bestTarget = pt;

            for (int j = 0; j < segments.Count; j++)
            {
                if (j == selfIdx) continue;
                Vector2 closest = ClosestPointOnSegment(pt, segments[j].A, segments[j].B);
                float d = Vector2.Distance(pt, closest);
                if (d <= connectedTol)
                    return pt; // Ya está conectado
                if (d < bestDist && d <= maxSnapDist)
                {
                    Vector2 stepDir = (closest - pt) / d;
                    // Preferir extender hacia adelante (cerrar T/cruz) o a un ángulo razonable
                    if (Vector2.Dot(outwardDir, stepDir) > -0.15f &&
                        !IsPointInsideExpandedPlaza(closest, plazaMinX, plazaMaxX, plazaMinY, plazaMaxY, 0.5f))
                    {
                        bestDist = d;
                        bestTarget = closest;
                    }
                }
            }

            return bestDist <= maxSnapDist ? bestTarget : pt;
        }

        private static List<CleanedRoadSegment> PruneDisconnectedShortSegments(List<CleanedRoadSegment> segments)
        {
            List<CleanedRoadSegment> cur = new List<CleanedRoadSegment>(segments);
            const float touchTol = 1.6f;

            for (int pass = 0; pass < 4; pass++)
            {
                List<CleanedRoadSegment> next = new List<CleanedRoadSegment>(cur.Count);
                int removed = 0;

                for (int i = 0; i < cur.Count; i++)
                {
                    CleanedRoadSegment seg = cur[i];
                    if (seg.IsPerimeter)
                    {
                        next.Add(seg);
                        continue;
                    }

                    float len = seg.Length;
                    if (len < 0.5f)
                    {
                        removed++;
                        continue;
                    }

                    bool connA = false;
                    bool connB = false;
                    for (int j = 0; j < cur.Count; j++)
                    {
                        if (j == i) continue;
                        if (!connA && Vector2.Distance(seg.A, ClosestPointOnSegment(seg.A, cur[j].A, cur[j].B)) <= touchTol)
                            connA = true;
                        if (!connB && Vector2.Distance(seg.B, ClosestPointOnSegment(seg.B, cur[j].A, cur[j].B)) <= touchTol)
                            connB = true;
                        if (connA && connB) break;
                    }

                    // Eliminar tramos < 4 tiles que no conectan por ambos extremos, y tramos aislados < 8 tiles
                    if ((len < 4.0f && (!connA || !connB)) || (len < 8.0f && !connA && !connB))
                    {
                        removed++;
                        continue;
                    }

                    next.Add(seg);
                }

                cur = next;
                if (removed == 0) break;
            }

            return cur;
        }

        private static Vector2 ClosestPointOnSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float sqLen = ab.sqrMagnitude;
            if (sqLen < 1e-6f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / sqLen);
            return a + ab * t;
        }

        private static void RasterizeExactWidthRoadSegment(
            CleanedRoadSegment seg,
            HashSet<Vector3Int> roadCells,
            Dictionary<Vector3Int, int> roadOrientMask,
            Dictionary<Vector3Int, bool> yellowCenterIsH,
            int clampMinX,
            int clampMaxX,
            int clampMinY,
            int clampMaxY,
            int exclMinX,
            int exclMaxX,
            int exclMinY,
            int exclMaxY)
        {
            Vector2 delta = seg.B - seg.A;
            float len = delta.magnitude;
            if (len < 0.1f) return;

            Vector2 dir = delta / len;
            Vector2 perp = new Vector2(-dir.y, dir.x);
            bool isHoriz = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            int orientBit = isHoriz ? 1 : 2;

            float[] offsets;
            if (seg.WidthTiles >= 3)
                offsets = new[] { -1f, 0f, 1f };
            else if (seg.WidthTiles == 2)
                offsets = new[] { -0.5f, 0.5f };
            else
                offsets = new[] { 0f };

            int steps = Mathf.Max(1, Mathf.CeilToInt(len * 2.0f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Vector2 p = Vector2.Lerp(seg.A, seg.B, t);

                for (int o = 0; o < offsets.Length; o++)
                {
                    Vector2 sp = p + perp * offsets[o];
                    int x = Mathf.FloorToInt(sp.x);
                    int y = Mathf.FloorToInt(sp.y);
                    if (x < clampMinX || x > clampMaxX || y < clampMinY || y > clampMaxY)
                        continue;
                    if (x >= exclMinX && x <= exclMaxX && y >= exclMinY && y <= exclMaxY)
                        continue;

                    Vector3Int cell = new Vector3Int(x, y, 0);
                    roadCells.Add(cell);

                    if (roadOrientMask.TryGetValue(cell, out int prev))
                        roadOrientMask[cell] = prev | orientBit;
                    else
                        roadOrientMask[cell] = orientBit;

                    if (seg.HasYellowLine && seg.WidthTiles >= 3 && Mathf.Approximately(offsets[o], 0f))
                        yellowCenterIsH[cell] = isHoriz;
                }
            }
        }

        private static void RasterizeSingleTileLine(
            Vector2 a,
            Vector2 b,
            HashSet<Vector3Int> target,
            int clampMinX,
            int clampMaxX,
            int clampMinY,
            int clampMaxY,
            int exclMinX,
            int exclMaxX,
            int exclMinY,
            int exclMaxY)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len * 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int x = Mathf.FloorToInt(Mathf.Lerp(a.x, b.x, t));
                int y = Mathf.FloorToInt(Mathf.Lerp(a.y, b.y, t));
                if (x < clampMinX || x > clampMaxX || y < clampMinY || y > clampMaxY)
                    continue;
                if (x >= exclMinX && x <= exclMaxX && y >= exclMinY && y <= exclMaxY)
                    continue;
                target.Add(new Vector3Int(x, y, 0));
            }
        }

        private static Tile CreateScaledRuntimeTile(string spriteAssetPath, Color color, float uniformScale, float rotationZDeg = 0f, Vector3 offset = default)
        {
            Tile tile = CreateRuntimeTile(spriteAssetPath);
            if (tile != null)
            {
                tile.color = color;
                tile.transform = Matrix4x4.TRS(
                    offset,
                    Quaternion.Euler(0f, 0f, rotationZDeg),
                    new Vector3(uniformScale, uniformScale, 1f));
                tile.flags = TileFlags.LockTransform;
            }
            return tile;
        }

        private static void LogVicunaTramaSummary(VicunaTramaData trama)
        {
            int streetCount = trama.streets != null ? trama.streets.Length : 0;
            int namedCount = trama.named_streets != null ? trama.named_streets.Length : 0;
            int blockCount = trama.blocks != null ? trama.blocks.Length : 0;
            int centerBlocks = 0, transitionBlocks = 0, outerBlocks = 0;
            if (trama.blocks != null)
            {
                for (int i = 0; i < trama.blocks.Length; i++)
                {
                    string ring = trama.blocks[i] != null ? trama.blocks[i].ring : null;
                    if (string.Equals(ring, "center", StringComparison.OrdinalIgnoreCase)) centerBlocks++;
                    else if (string.Equals(ring, "transition", StringComparison.OrdinalIgnoreCase)) transitionBlocks++;
                    else outerBlocks++;
                }
            }
            int poiCount = trama.pois != null ? trama.pois.Length : 0;
            int borderCount = trama.borders != null ? trama.borders.Length : 0;
            Debug.Log($"[PlazaCompositionBuilder] Trama cargada desde {VicunaTramaJsonPath}: " +
                      $"calles={streetCount} (con nombre={namedCount}), manzanas={blockCount} " +
                      $"(anillos: center={centerBlocks}, transition={transitionBlocks}, outer={outerBlocks}), " +
                      $"POIs={poiCount}, bordes={borderCount}.");
        }

        private static void RasterizeClampedSegmentCells(
            Vector2 a,
            Vector2 b,
            int halfWidth,
            HashSet<Vector3Int> target,
            int clampMinX,
            int clampMaxX,
            int clampMinY,
            int clampMaxY,
            int exclMinX,
            int exclMaxX,
            int exclMinY,
            int exclMaxY)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len * 0.75f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                if (cx < clampMinX - halfWidth || cx > clampMaxX + halfWidth ||
                    cy < clampMinY - halfWidth || cy > clampMaxY + halfWidth)
                    continue;
                for (int dx = -halfWidth; dx <= halfWidth; dx++)
                {
                    int x = cx + dx;
                    if (x < clampMinX || x > clampMaxX) continue;
                    for (int dy = -halfWidth; dy <= halfWidth; dy++)
                    {
                        int y = cy + dy;
                        if (y < clampMinY || y > clampMaxY) continue;
                        if (x >= exclMinX && x <= exclMaxX && y >= exclMinY && y <= exclMaxY)
                            continue;
                        target.Add(new Vector3Int(x, y, 0));
                    }
                }
            }
        }

        private static Tile CreateTintedRuntimeTile(string spriteAssetPath, Color color)
        {
            Tile tile = CreateRuntimeTile(spriteAssetPath);
            if (tile != null)
                tile.color = color;
            return tile;
        }

        private static bool HasRoadNeighbor(Vector3Int cell, HashSet<Vector3Int> roadCells)
        {
            return roadCells.Contains(new Vector3Int(cell.x + 1, cell.y, 0)) ||
                   roadCells.Contains(new Vector3Int(cell.x - 1, cell.y, 0)) ||
                   roadCells.Contains(new Vector3Int(cell.x, cell.y + 1, 0)) ||
                   roadCells.Contains(new Vector3Int(cell.x, cell.y - 1, 0));
        }

        private static void RasterizeSegmentCells(
            Vector2 a,
            Vector2 b,
            int halfWidth,
            HashSet<Vector3Int> target,
            int exclMinX,
            int exclMaxX,
            int exclMinY,
            int exclMaxY)
        {
            float len = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(len * 1.5f));
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, t));
                for (int dx = -halfWidth; dx <= halfWidth; dx++)
                {
                    int x = cx + dx;
                    for (int dy = -halfWidth; dy <= halfWidth; dy++)
                    {
                        int y = cy + dy;
                        if (x >= exclMinX && x <= exclMaxX && y >= exclMinY && y <= exclMaxY)
                            continue;
                        target.Add(new Vector3Int(x, y, 0));
                    }
                }
            }
        }

        private static Tilemap CreateTilemapLayer(Transform gridParent, string name, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(gridParent, false);
            Tilemap tm = go.AddComponent<Tilemap>();
            TilemapRenderer tr = go.AddComponent<TilemapRenderer>();
            tr.sortingOrder = sortingOrder;
            return tm;
        }

        private static Tile CreateRuntimeTile(string spriteAssetPath)
        {
            if (string.IsNullOrEmpty(spriteAssetPath))
                return null;
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spriteAssetPath);
            if (s == null)
                return null;
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = s;
            tile.colliderType = Tile.ColliderType.None;
            return tile;
        }

        private static void BuildCity2026CrosswalksAndStreetSigns(Transform parent, VicunaTramaData trama)
        {
            string crosswalkPath = "Assets/_Projet/Art/Environment/Tiles/road_crosswalk_vicuna.png";
            string signPath = "Assets/_Projet/Art/Environment/Decorations/street_sign_vicuna.png";

            // Pasos de cebra contemporáneos (2026): SOLO en los cruces alrededor de la plaza y en el frente del restaurante
            (string name, Vector2 pos, float rotZ)[] crosswalks =
            {
                ("PasoCebra_Restaurante_Plaza",   new Vector2(56f, 0.0f), 90f),
                ("PasoCebra_Chacabuco_Oeste",     new Vector2(27f, 0.0f), 90f),
                ("PasoCebra_Chacabuco_Este",      new Vector2(85f, 0.0f), 90f),
                ("PasoCebra_GabrielaMistral_O",   new Vector2(27f, 55.0f), 90f),
                ("PasoCebra_GabrielaMistral_E",   new Vector2(85f, 55.0f), 90f),
                ("PasoCebra_SanMartin_Sur",       new Vector2(24.0f, 3.5f),  0f),
                ("PasoCebra_SanMartin_Norte",     new Vector2(24.0f, 50.5f), 0f),
                ("PasoCebra_ArturoPrat_Sur",      new Vector2(89.0f, 3.5f),  0f),
                ("PasoCebra_ArturoPrat_Norte",    new Vector2(89.0f, 50.5f), 0f)
            };

            for (int i = 0; i < crosswalks.Length; i++)
            {
                GameObject cw = CreatePlazaV3Sprite(parent, crosswalks[i].name, crosswalkPath,
                    crosswalks[i].pos.x, crosswalks[i].pos.y, -30);
                if (cw != null)
                {
                    cw.transform.localRotation = Quaternion.Euler(0f, 0f, crosswalks[i].rotZ);
                    cw.transform.localScale = new Vector3(0.50f, 0.90f, 1f);
                }
            }

            // Carteles de nombre de calle en cada arteria principal (con marcador TODO_ARTE_cartel_calle_<slug>)
            Dictionary<string, TramaAxis> axisByName = new Dictionary<string, TramaAxis>(StringComparer.OrdinalIgnoreCase);
            if (trama.major_axes != null)
            {
                for (int i = 0; i < trama.major_axes.Length; i++)
                {
                    if (trama.major_axes[i] != null && !string.IsNullOrEmpty(trama.major_axes[i].name))
                        axisByName[trama.major_axes[i].name] = trama.major_axes[i];
                }
            }

            for (int i = 0; i < RequiredCity2026StreetNames.Length; i++)
            {
                string streetName = RequiredCity2026StreetNames[i];
                Vector2 signPos = ResolveStreetSignPosition(streetName, axisByName);
                string slug = Slugify(streetName);

                GameObject signGo = CreatePlazaV3Sprite(parent, "Cartel_Calle_" + slug, signPath,
                    signPos.x, signPos.y, 12);
                if (signGo != null)
                    CreateTodoArtMarker(signGo.transform, "cartel_calle_" + slug, Vector2.zero);
            }
        }

        private static Vector2 ResolveStreetSignPosition(string streetName, Dictionary<string, TramaAxis> axisByName)
        {
            if (string.Equals(streetName, "San Martín", StringComparison.OrdinalIgnoreCase)) return new Vector2(24.5f, 52.8f);
            if (string.Equals(streetName, "Arturo Prat", StringComparison.OrdinalIgnoreCase)) return new Vector2(87.5f, 52.8f);
            if (string.Equals(streetName, "Gabriela Mistral", StringComparison.OrdinalIgnoreCase)) return new Vector2(56.0f, 53.2f);
            if (string.Equals(streetName, "Chacabuco", StringComparison.OrdinalIgnoreCase)) return new Vector2(56.0f, 1.2f);

            if (axisByName.TryGetValue(streetName, out TramaAxis axis))
            {
                return axis.orientation == "H"
                    ? new Vector2(24.5f, axis.coord + 2.8f)
                    : new Vector2(axis.coord + 2.8f, 53.2f);
            }
            return new Vector2(24.5f, 1.2f);
        }

        private static void BuildCity2026RestaurantAndSuppliers(Scene scene, Transform commercialGroup)
        {
            List<Transform> all = CollectAllTransforms(scene);

            // 1. RestaurantFacade: frente de 10 tiles (X: 51..61, Y: -11..-6) alineado a la vereda comercial
            //    frente a la plaza, sin lote gris vacío.
            GameObject facade = FindByName(all, "RestaurantFacade");
            if (facade == null)
            {
                facade = new GameObject("RestaurantFacade");
                if (facade.scene != scene)
                    SceneManager.MoveGameObjectToScene(facade, scene);
            }
            facade.transform.SetParent(null, false);
            facade.transform.position = City2026RestaurantFacadePosition;
            facade.transform.rotation = Quaternion.identity;
            facade.transform.localScale = Vector3.one;

            SpriteRenderer mainSr = facade.GetComponent<SpriteRenderer>();
            if (mainSr == null)
                mainSr = facade.AddComponent<SpriteRenderer>();
            mainSr.sortingOrder = 5;
            if (mainSr.sprite == null)
            {
                Sprite fallback = AssetDatabase.LoadAssetAtPath<Sprite>(
                    "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_vicuna.png");
                if (fallback != null)
                    mainSr.sprite = fallback;
            }

            // Alas laterales coloniales para completar los 10 tiles de frente del lote (sin lote gris vacío)
            EnsureRestaurantWing(facade.transform, mainSr, "RestaurantFacade_Wing_West", -3.0f);
            EnsureRestaurantWing(facade.transform, mainSr, "RestaurantFacade_Wing_East", 3.0f);

            // Colisionador sólido completo de 10×5 tiles
            AddSolidBox(facade, City2026RestaurantFrontageTiles, 5.0f, new Vector2(0f, 2.5f));

            if (facade.GetComponent<RestaurantFacadeStage>() == null)
                facade.AddComponent<RestaurantFacadeStage>();

            // Puerta de ingreso al restaurante mirando hacia la vereda comercial y el paso de cebra (Y = -5.6)
            Transform doorT = facade.transform.Find("RestaurantDoor");
            GameObject doorGo = doorT != null ? doorT.gameObject : new GameObject("RestaurantDoor");
            doorGo.transform.SetParent(facade.transform, false);
            doorGo.transform.localPosition = new Vector3(0f, 5.4f, 0f);
            BoxCollider2D doorCol = doorGo.GetComponent<BoxCollider2D>();
            if (doorCol == null)
                doorCol = doorGo.AddComponent<BoxCollider2D>();
            doorCol.isTrigger = true;
            doorCol.size = new Vector2(2.6f, 1.6f);
            doorCol.offset = Vector2.zero;
            if (doorGo.GetComponent<RestaurantDoorTrigger>() == null)
                doorGo.AddComponent<RestaurantDoorTrigger>();

            if (facade.transform.Find("TODO_ARTE_restaurant_facade") == null)
                CreateTodoArtMarker(facade.transform, "restaurant_facade", Vector2.zero);

            // 2. Mover las 7 Tienda_* preservando sus componentes VendorBuilding / ShopDoor y BoxCollider2D 4×5 (R21)
            foreach (KeyValuePair<string, Vector3> kvp in City2026StorefrontPositions)
            {
                GameObject tienda = FindByName(all, kvp.Key);
                if (tienda == null)
                {
                    tienda = new GameObject(kvp.Key);
                    if (tienda.scene != scene)
                        SceneManager.MoveGameObjectToScene(tienda, scene);
                }

                tienda.transform.position = kvp.Value;
                tienda.transform.rotation = Quaternion.identity;
                AddSolidBox(tienda, 4.0f, 5.0f, new Vector2(0f, 2.5f));
                EditorUtility.SetDirty(tienda);
            }

            // Relleno arquitectónico limpio en la vereda comercial para que no haya huecos grises entre locales
            CreatePlazaV3Sprite(commercialGroup, "VeredaComercial_Banca_Oeste",
                "Assets/_Projet/Resources/Decorations/decor_banca_vicuna.png", 48.2f, -5.2f, 6);
            CreatePlazaV3Sprite(commercialGroup, "VeredaComercial_Banca_Este",
                "Assets/_Projet/Resources/Decorations/decor_banca_vicuna.png", 61.5f, -5.2f, 6);
            CreatePlazaV3Sprite(commercialGroup, "VeredaComercial_Farol_Oeste",
                "Assets/_Projet/Resources/Decorations/street_lamp_vicuna.png", 45.5f, -5.0f, 10);
            CreatePlazaV3Sprite(commercialGroup, "VeredaComercial_Farol_Este",
                "Assets/_Projet/Resources/Decorations/street_lamp_vicuna.png", 66.5f, -5.0f, 10);
        }

        private static void EnsureRestaurantWing(Transform parent, SpriteRenderer mainSr, string wingName, float localX)
        {
            Transform existing = parent.Find(wingName);
            GameObject wing = existing != null ? existing.gameObject : new GameObject(wingName);
            wing.transform.SetParent(parent, false);
            wing.transform.localRotation = Quaternion.identity;
            wing.transform.localScale = Vector3.one;

            SpriteRenderer sr = wing.GetComponent<SpriteRenderer>();
            if (sr == null)
                sr = wing.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 4;
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_balcon.png");
            float baselineOffsetY = 0f;
            if (s != null)
            {
                sr.sprite = s;
                if (mainSr != null && mainSr.sprite != null)
                    baselineOffsetY = mainSr.sprite.bounds.min.y - s.bounds.min.y;
            }
            else
            {
                sr.enabled = false;
            }
            wing.transform.localPosition = new Vector3(localX, baselineOffsetY, 0f);
        }

        private static void BuildCity2026FastTravelStops(Transform parent, VicunaTramaData trama)
        {
            if (trama == null || trama.fast_travel_stops == null || trama.fast_travel_stops.Length == 0)
                return;

            string tempStopSprite = "Assets/_Projet/Art/Environment/Decorations/street_sign_vicuna.png";
            List<FastTravelStop> created = new List<FastTravelStop>(trama.fast_travel_stops.Length);

            for (int i = 0; i < trama.fast_travel_stops.Length; i++)
            {
                TramaFastTravelStop spec = trama.fast_travel_stops[i];
                if (spec == null || string.IsNullOrEmpty(spec.id))
                    continue;

                string slug = Slugify(spec.id.StartsWith("paradero_", StringComparison.OrdinalIgnoreCase)
                    ? spec.id.Substring("paradero_".Length)
                    : spec.id);

                GameObject stopGo = CreatePlazaV3Sprite(parent, "Paradero_" + slug, tempStopSprite,
                    spec.x, spec.y, 11);
                if (stopGo == null)
                {
                    stopGo = new GameObject("Paradero_" + slug);
                    stopGo.transform.SetParent(parent, false);
                    stopGo.transform.position = new Vector3(spec.x, spec.y, 0f);
                }

                BoxCollider2D trigger = stopGo.GetComponent<BoxCollider2D>();
                if (trigger == null)
                    trigger = stopGo.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2.4f, 2.4f);
                trigger.offset = Vector2.zero;

                FastTravelStop stop = stopGo.AddComponent<FastTravelStop>();
                stop.stopId = spec.id;
                stop.displayName = string.IsNullOrEmpty(spec.display_name) ? spec.id : spec.display_name;
                stop.sectorDescription = spec.sector ?? string.Empty;
                stop.isMiradorStop = spec.is_mirador;
                stop.arrivalOffset = new Vector2(spec.arrival_x - spec.x, spec.arrival_y - spec.y);

                // Marcador vacío TODO_ARTE_paradero_<slug> (R27: sin SpriteRenderer ni Collider2D)
                CreateTodoArtMarker(stopGo.transform, "paradero_" + slug, Vector2.zero);
                created.Add(stop);
            }

            // Enlazar mutuamente toda la red de paraderos
            for (int i = 0; i < created.Count; i++)
                created[i].SetLinkedStops(created);
        }

        private static void BuildCity2026LandmarksAndPois(
            Scene scene,
            Transform cityRoot,
            Transform chunksRoot,
            Dictionary<Vector2Int, Transform> chunkMap,
            VicunaTramaData trama)
        {
            if (trama.pois == null)
                return;

            List<Transform> all = CollectAllTransforms(scene);
            Transform coreLandmarksGroup = CreateGroup(cityRoot, "Hitos_Y_POIs_Centro");
            int genericIdx = 0;

            for (int i = 0; i < trama.pois.Length; i++)
            {
                TramaPoi poi = trama.pois[i];
                if (poi == null || string.IsNullOrEmpty(poi.id))
                    continue;

                // Bordes no caminables (Puente Fiscal) van al grupo de bordes;
                // Mirador Cerro de La Virgen (EXT-09, category="mirador") se ubica con marcador en la cumbre sin bloquear el sendero
                if (string.Equals(poi.category, "borde_no_caminable", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.Equals(poi.category, "mirador", StringComparison.OrdinalIgnoreCase))
                {
                    Transform miradorChunk = GetOrCreateChunkTransform(chunksRoot, chunkMap, new Vector2(poi.x, poi.y));
                    GameObject miradorGo = CreatePlazaV3Sprite(miradorChunk, "Mirador_Cerro_La_Virgen",
                        "Assets/_Projet/Resources/Decorations/decor_banca_vicuna.png", poi.x + 2.5f, poi.y + 2.0f, 6);
                    if (miradorGo != null)
                        CreateTodoArtMarker(miradorGo.transform, "mirador_cerro_la_virgen", Vector2.zero);
                    continue;
                }

                Vector2 targetPos = AdjustPoiPositionToAvoidConflicts(poi);

                // Patrimonio protegido: Torre Bauer v4 (solo reposicionar, nunca tocar sprite/.meta)
                if (string.Equals(poi.id, "VIC-001", StringComparison.OrdinalIgnoreCase))
                {
                    GameObject torre = FindByName(all, "Landmark_Torre_Bauer");
                    if (torre != null)
                    {
                        torre.transform.position = new Vector3(targetPos.x, targetPos.y, 0f);
                        EditorUtility.SetDirty(torre);
                    }
                    continue;
                }

                bool hasDedicated = DedicatedPoiFacadePaths.TryGetValue(poi.id, out string dedicatedPath);
                string spritePath = hasDedicated
                    ? dedicatedPath
                    : GenericSignlessFacadePaths[genericIdx++ % GenericSignlessFacadePaths.Length];

                // Determinar padre: centro cerca de la plaza en grupo siempre visible; periferia en chunk 32×32
                bool isNearPlaza = Mathf.Abs(targetPos.x - PlazaV3Center.x) <= 46f &&
                                   Mathf.Abs(targetPos.y - PlazaV3Center.y) <= 42f;
                Transform parent = isNearPlaza
                    ? coreLandmarksGroup
                    : GetOrCreateChunkTransform(chunksRoot, chunkMap, targetPos);

                GameObject go = null;
                if (PoiToExistingLandmarkName.TryGetValue(poi.id, out string existingName))
                    go = FindByName(all, existingName);

                string slug = Slugify(poi.id + "_" + poi.name);
                if (go == null)
                {
                    go = new GameObject("POI_" + slug);
                    go.transform.SetParent(parent, false);
                }

                go.transform.position = new Vector3(targetPos.x, targetPos.y, 0f);
                go.transform.rotation = Quaternion.identity;

                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr == null)
                    sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (sprite != null)
                {
                    sr.sprite = sprite;
                    sr.enabled = true;
                    WireTimeOfDayVariants(go, sprite, spritePath);
                }
                else
                {
                    sr.enabled = false;
                }

                AddSolidBox(go, 4.0f, 5.0f, new Vector2(0f, 2.5f));

                // Si no tiene fachada propia dedicada, agregar marcador TODO_ARTE_fachada_<slug> sin SpriteRenderer
                if (!hasDedicated)
                {
                    string markerName = TodoArtePrefix + "fachada_" + slug;
                    if (go.transform.Find(markerName) == null)
                        CreateTodoArtMarker(go.transform, "fachada_" + slug, Vector2.zero);
                }

                EditorUtility.SetDirty(go);
            }
        }

        private static Vector2 AdjustPoiPositionToAvoidConflicts(TramaPoi poi)
        {
            float x = poi.x;
            float y = poi.y;

            // Ajustar POIs de Calle Chacabuco para no solapar la fila comercial del restaurante (X 41..73, Y -11..-6)
            if (string.Equals(poi.id, "VIC-019", StringComparison.OrdinalIgnoreCase)) return new Vector2(29f, -11f); // Cruz Verde
            if (string.Equals(poi.id, "VIC-006", StringComparison.OrdinalIgnoreCase)) return new Vector2(34f, -11f); // Casa de la Cultura
            if (string.Equals(poi.id, "VIC-009", StringComparison.OrdinalIgnoreCase)) return new Vector2(38.5f, -11f); // Museo Entomológico
            if (string.Equals(poi.id, "VIC-021", StringComparison.OrdinalIgnoreCase)) return new Vector2(75.5f, -11f); // BancoEstado
            if (string.Equals(poi.id, "VIC-020", StringComparison.OrdinalIgnoreCase)) return new Vector2(33f, -20f); // Unimarc
            if (string.Equals(poi.id, "VIC-001", StringComparison.OrdinalIgnoreCase)) return new Vector2(16f, 53f); // Torre Bauer
            if (string.Equals(poi.id, "VIC-002", StringComparison.OrdinalIgnoreCase)) return new Vector2(14.5f, 45.5f); // Municipalidad
            if (string.Equals(poi.id, "VIC-007", StringComparison.OrdinalIgnoreCase)) return new Vector2(14.5f, 26f); // Teatro Municipal
            if (string.Equals(poi.id, "VIC-003", StringComparison.OrdinalIgnoreCase)) return new Vector2(31f, 61f); // Iglesia
            if (string.Equals(poi.id, "VIC-004", StringComparison.OrdinalIgnoreCase)) return new Vector2(40f, 61f); // Museo Arte Sacro
            if (string.Equals(poi.id, "VIC-005", StringComparison.OrdinalIgnoreCase)) return new Vector2(51f, 61f); // Pueblito Artesanos
            if (string.Equals(poi.id, "VIC-012", StringComparison.OrdinalIgnoreCase)) return new Vector2(67f, 61f); // Café Zamora
            if (string.Equals(poi.id, "VIC-010", StringComparison.OrdinalIgnoreCase)) return new Vector2(74f, 61f); // Heladería La Bilbaína

            // Evitar que cualquier POI caiga dentro del cuadrante peatonal de la plaza (26..86, 2..52)
            if (x >= PlazaV3MinX - 2f && x <= PlazaV3MaxX + 2f && y >= PlazaV3MinY - 2f && y <= PlazaV3MaxY + 2f)
            {
                if (x < PlazaV3Center.x) x = PlazaV3MinX - 10f;
                else x = PlazaV3MaxX + 10f;
            }

            return new Vector2(x, y);
        }

        private static void BuildCity2026BlockInteriorsInChunks(
            Transform chunksRoot,
            Dictionary<Vector2Int, Transform> chunkMap,
            VicunaTramaData trama)
        {
            if (trama.blocks == null)
                return;

            string roofArcilla = "Assets/_Projet/Art/Environment/SectoresV1/tejado_manzana_arcilla.png";
            string roofOcre = "Assets/_Projet/Art/Environment/SectoresV1/tejado_manzana_ocre.png";
            string patioPath = "Assets/_Projet/Art/Environment/SectoresV1/patio_parron.png";
            string pimientoTreePath = "Assets/_Projet/Resources/Decorations/decor_arbol_pimiento.png";

            // Fachadas coloniales sin letrero comercial para filas continuas de frente de manzana en anillo center
            string[] centerContinuousFacades =
            {
                "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_balcon.png",
                "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_porton.png",
                "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_reja.png",
                "Assets/_Projet/Art/Environment/SectoresV1/relleno_fachada_colonial_zaguan.png"
            };

            for (int i = 0; i < trama.blocks.Length; i++)
            {
                TramaBlock blk = trama.blocks[i];
                if (blk == null || blk.is_plaza)
                    continue;

                float w = blk.max_x - blk.min_x;
                float h = blk.max_y - blk.min_y;
                if (w < 8f || h < 8f)
                    continue;

                float cx = 0.5f * (blk.min_x + blk.max_x);
                float cy = 0.5f * (blk.min_y + blk.max_y);

                // Nunca invadir la Plaza 60×50
                if (cx >= PlazaV3MinX - 4f && cx <= PlazaV3MaxX + 4f &&
                    cy >= PlazaV3MinY - 4f && cy <= PlazaV3MaxY + 4f)
                    continue;

                bool isCenter = string.Equals(blk.ring, "center", StringComparison.OrdinalIgnoreCase);

                // En anillo center ajustamos la manzana hasta el borde de la vereda (margen 1 tile, sin franja gris vacía);
                // en barrios exteriores mantenemos margen de 2.5 tiles para holgura caminable.
                float edgeMargin = isCenter ? 1.0f : 2.5f;
                float effMinX = blk.min_x + edgeMargin;
                float effMaxX = blk.max_x - edgeMargin;
                float effMinY = blk.min_y + edgeMargin;
                float effMaxY = blk.max_y - edgeMargin;

                // Proteger las 4 calzadas perimetrales de la plaza (Arturo Prat X=88..94, San Martín X=18..24,
                // Gabriela Mistral Y=54..60, Chacabuco Y=-4..2) para que ninguna manzana corte una calle.
                bool overlapsPlazaYBand = effMaxY > -5f && effMinY < 59f;
                bool overlapsPlazaXBand = effMaxX > 18f && effMinX < 94f;
                if (overlapsPlazaYBand)
                {
                    // Manzana al este de Arturo Prat (ej. BLK_262, BLK_263): recortar al este de la vereda de Arturo Prat (X >= 94.5)
                    if (blk.min_x < 94.5f && blk.max_x > 94.5f)
                        effMinX = Mathf.Max(effMinX, 94.5f);
                    // Manzana al oeste de San Martín (ej. BLK_211): recortar al oeste de la vereda de San Martín (X <= 17.5)
                    if (blk.max_x > 17.5f && blk.min_x < 17.5f)
                        effMaxX = Mathf.Min(effMaxX, 17.5f);
                }
                if (overlapsPlazaXBand)
                {
                    // Manzana al norte de Gabriela Mistral: recortar al norte de la vereda (Y >= 60.0)
                    if (blk.min_y < 60.0f && blk.max_y > 60.0f)
                        effMinY = Mathf.Max(effMinY, 60.0f);
                }

                // Si la manzana es la inmediatamente al sur de Chacabuco (donde está el restaurante y la calle O'Higgins en Y=-17..-19),
                // retraer el interior al sur de O'Higgins (Y <= -20.5) para no tapar la calle ni el Terminal de Buses (78, -22)
                if (blk.max_y >= -12.5f && blk.min_y < -12.5f && blk.max_x > 24f && blk.min_x < 88f)
                {
                    effMaxY = Mathf.Min(effMaxY, -20.5f);
                }

                float insetW = effMaxX - effMinX;
                float insetH = effMaxY - effMinY;
                if (insetW < 4f || insetH < 4f)
                    continue;

                cx = 0.5f * (effMinX + effMaxX);
                cy = 0.5f * (effMinY + effMaxY);

                // Nunca colocar colisionador de interior de manzana sobre un paradero o su punto de llegada
                if (OverlapsAnyFastTravelStop(cx, cy, insetW * 0.5f + 3f, insetH * 0.5f + 3f, trama.fast_travel_stops))
                    continue;

                // Nunca invadir ni bloquear la vereda comercial oeste de San Martín (Quesería Sofía y Bazar Amelia en X=11, Y=12..18, acceso X=16)
                if (effMaxX > 8f && effMinX < 18.5f && effMaxY > 8.5f && effMinY < 22.5f)
                    continue;

                Transform chunkParent = GetOrCreateChunkTransform(chunksRoot, chunkMap, new Vector2(cx, cy));

                if (isCenter)
                {
                    // Anillo CENTER (CORR1):
                    // 1) Techo de tejas como fondo DETRÁS de las fachadas, llenando la manzana hasta las veredas (sin franja gris vacía)
                    string roofPath = (i % 2 == 0) ? roofArcilla : roofOcre;
                    float facadeHeight = Mathf.Min(4.0f, insetH * 0.45f);
                    GameObject roofGo = CreatePlazaV3TiledSprite(chunkParent, "Manzana_" + blk.id,
                        roofPath, cx, cy, insetW, insetH, -15);
                    if (roofGo != null)
                        AddSolidBox(roofGo, insetW, insetH, Vector2.zero);

                    // 2) Fila continua de fachadas coloniales (sin letreros repetidos) a lo largo del frente sur de la manzana
                    string southFacadePath = centerContinuousFacades[i % centerContinuousFacades.Length];
                    CreatePlazaV3TiledSprite(
                        chunkParent,
                        "FrenteSur_" + blk.id,
                        southFacadePath,
                        cx,
                        effMinY + facadeHeight * 0.5f,
                        insetW,
                        facadeHeight,
                        3);

                    // 3) Si la manzana tiene fondo suficiente (>= 11 tiles), agregar también frente continuo en el borde norte
                    if (insetH >= 11f)
                    {
                        string northFacadePath = centerContinuousFacades[(i + 2) % centerContinuousFacades.Length];
                        CreatePlazaV3TiledSprite(
                            chunkParent,
                            "FrenteNorte_" + blk.id,
                            northFacadePath,
                            cx,
                            effMaxY - facadeHeight * 0.5f,
                            insetW,
                            facadeHeight,
                            2);
                    }
                }
                else
                {
                    // Anillo exterior (1 tile = 5 m) y zona de transición: techo/patio + casas genéricas variadas (sin letreros) + arbolado
                    string spritePath = (i % 3 == 0) ? roofArcilla : ((i % 3 == 1) ? roofOcre : patioPath);
                    GameObject roofGo = CreatePlazaV3TiledSprite(chunkParent, "Manzana_" + blk.id,
                        spritePath, cx, cy, insetW, insetH, -15);
                    if (roofGo != null)
                        AddSolidBox(roofGo, insetW, insetH, Vector2.zero);

                    string housePathA = GenericSignlessFacadePaths[i % GenericSignlessFacadePaths.Length];
                    CreatePlazaV3Sprite(chunkParent, "Casa_" + blk.id + "_A",
                        housePathA, cx - Mathf.Min(3.5f, insetW * 0.25f), cy - insetH * 0.2f, 4);

                    if (insetW >= 14f)
                    {
                        string housePathB = GenericSignlessFacadePaths[(i + 3) % GenericSignlessFacadePaths.Length];
                        CreatePlazaV3Sprite(chunkParent, "Casa_" + blk.id + "_B",
                            housePathB, cx + Mathf.Min(3.5f, insetW * 0.25f), cy - insetH * 0.2f, 4);
                    }

                    if (i % 2 == 0)
                    {
                        CreatePlazaV3Sprite(chunkParent, "ArbolBarrio_" + blk.id,
                            pimientoTreePath, cx, cy + insetH * 0.28f, 6);
                    }
                }
            }
        }

        private static bool OverlapsAnyFastTravelStop(
            float cx,
            float cy,
            float halfW,
            float halfH,
            TramaFastTravelStop[] stops)
        {
            if (stops == null)
                return false;

            for (int i = 0; i < stops.Length; i++)
            {
                TramaFastTravelStop s = stops[i];
                if (s == null)
                    continue;

                if (Mathf.Abs(s.x - cx) <= halfW && Mathf.Abs(s.y - cy) <= halfH)
                    return true;
                if (Mathf.Abs(s.arrival_x - cx) <= halfW && Mathf.Abs(s.arrival_y - cy) <= halfH)
                    return true;
            }

            return false;
        }

        private static void BuildCity2026NonWalkableBorders(Transform bordersGroup, VicunaTramaData trama)
        {
            TramaBounds wb = trama.meta.world_bounds;
            TramaBounds pb = trama.meta.playable_bounds;

            string cerrosPath = "Assets/_Projet/Art/Environment/SectoresV1/telon_cerros_elqui.png";
            string parronalPath = "Assets/_Projet/Art/Environment/SectoresV1/parronal_borde.png";

            // Relieve de cerros al norte (incluyendo Cerro de La Virgen al NE) y borde surponiente/este
            float northW = wb.max_x - wb.min_x;
            float northH = Mathf.Max(20f, wb.max_y - pb.max_y);
            CreatePlazaV3TiledSprite(bordersGroup, "Borde_Cerros_Norte_Y_Virgen", cerrosPath,
                0.5f * (wb.min_x + wb.max_x), pb.max_y + northH * 0.5f, northW, northH, -55);

            // Parronales y valle en borde oeste y sur (sin colisión; la contención la hace WorldBounds)
            float westW = Mathf.Max(20f, pb.min_x - wb.min_x);
            CreatePlazaV3TiledSprite(bordersGroup, "Borde_Valle_Oeste_D463", parronalPath,
                wb.min_x + westW * 0.5f, 0.5f * (pb.min_y + pb.max_y), westW, pb.max_y - pb.min_y, -55);

            // Marcadores de hitos geográficos no caminables (ex-Línea Férrea, Cerro de La Virgen, Río Elqui, Puente Fiscal, Ruta 41)
            if (trama.pois != null)
            {
                for (int i = 0; i < trama.pois.Length; i++)
                {
                    TramaPoi poi = trama.pois[i];
                    if (poi != null && string.Equals(poi.category, "borde_no_caminable", StringComparison.OrdinalIgnoreCase))
                        CreateTodoArtMarker(bordersGroup, "borde_" + Slugify(poi.name), new Vector2(poi.x, poi.y));
                }
            }

            if (trama.borders != null)
            {
                int waterways = 0;
                int railways = 0;
                int ruta41 = 0;
                for (int i = 0; i < trama.borders.Length; i++)
                {
                    TramaBorder b = trama.borders[i];
                    if (b == null || b.points == null || b.points.Length < 2)
                        continue;

                    if (b.kind == "waterway") waterways++;
                    else if (b.kind == "railway") railways++;
                    else if (b.kind == "ruta_41") ruta41++;
                }

                GameObject metaGo = new GameObject("Borders_OSM_Summary_W" + waterways + "_R" + railways + "_H" + ruta41);
                metaGo.transform.SetParent(bordersGroup, false);
            }
        }

        private static void BuildCity2026WorldBounds(Transform cityRoot, TramaBounds pb)
        {
            Transform boundsGroup = CreateGroup(cityRoot, "WorldBounds_Vicuna2026");
            float w = pb.max_x - pb.min_x;
            float h = pb.max_y - pb.min_y;
            float cx = 0.5f * (pb.min_x + pb.max_x);
            float cy = 0.5f * (pb.min_y + pb.max_y);
            const float thickness = 4f;

            CreateBoundWall(boundsGroup, "WorldBounds_North", new Vector2(cx, pb.max_y + thickness * 0.5f), new Vector2(w + thickness * 2f, thickness));
            CreateBoundWall(boundsGroup, "WorldBounds_South", new Vector2(cx, pb.min_y - thickness * 0.5f), new Vector2(w + thickness * 2f, thickness));
            CreateBoundWall(boundsGroup, "WorldBounds_East",  new Vector2(pb.max_x + thickness * 0.5f, cy), new Vector2(thickness, h + thickness * 2f));
            CreateBoundWall(boundsGroup, "WorldBounds_West",  new Vector2(pb.min_x - thickness * 0.5f, cy), new Vector2(thickness, h + thickness * 2f));
        }

        private static void CreateBoundWall(Transform parent, string name, Vector2 pos, Vector2 size)
        {
            GameObject wall = new GameObject(name);
            wall.transform.SetParent(parent, false);
            wall.transform.position = new Vector3(pos.x, pos.y, 0f);
            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;
            col.offset = Vector2.zero;
        }

        private static Transform GetOrCreateChunkTransform(
            Transform chunksRoot,
            Dictionary<Vector2Int, Transform> chunkMap,
            Vector2 pos)
        {
            Vector2Int coord = new Vector2Int(
                Mathf.FloorToInt(pos.x / VicunaCityChunkSize),
                Mathf.FloorToInt(pos.y / VicunaCityChunkSize));

            if (!chunkMap.TryGetValue(coord, out Transform t) || t == null)
            {
                GameObject go = new GameObject("Chunk_" + coord.x + "_" + coord.y);
                go.transform.SetParent(chunksRoot, false);
                t = go.transform;
                chunkMap[coord] = t;
            }

            return t;
        }

        private static void RegisterChunksOnCuller(
            VicunaChunkCuller culler,
            Dictionary<Vector2Int, Transform> chunkMap)
        {
            List<VicunaChunkCuller.ChunkEntry> entries = new List<VicunaChunkCuller.ChunkEntry>(chunkMap.Count);
            foreach (KeyValuePair<Vector2Int, Transform> kvp in chunkMap)
            {
                Vector2 center = new Vector2(
                    (kvp.Key.x + 0.5f) * VicunaCityChunkSize,
                    (kvp.Key.y + 0.5f) * VicunaCityChunkSize);
                entries.Add(new VicunaChunkCuller.ChunkEntry
                {
                    coord = kvp.Key,
                    center = center,
                    root = kvp.Value.gameObject
                });
            }
            culler.SetChunks(entries);
        }

        private static string Slugify(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return "unnamed";

            StringBuilder sb = new StringBuilder(raw.Length);
            bool lastUnderscore = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = char.ToLowerInvariant(raw[i]);
                switch (c)
                {
                    case 'á': c = 'a'; break;
                    case 'é': c = 'e'; break;
                    case 'í': c = 'i'; break;
                    case 'ó': c = 'o'; break;
                    case 'ú': c = 'u'; break;
                    case 'ñ': c = 'n'; break;
                    case 'ü': c = 'u'; break;
                }

                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'))
                {
                    sb.Append(c);
                    lastUnderscore = false;
                }
                else if (!lastUnderscore && sb.Length > 0)
                {
                    sb.Append('_');
                    lastUnderscore = true;
                }
            }

            string res = sb.ToString().Trim('_');
            return res.Length > 48 ? res.Substring(0, 48).TrimEnd('_') : res;
        }
    }
}
#endif
