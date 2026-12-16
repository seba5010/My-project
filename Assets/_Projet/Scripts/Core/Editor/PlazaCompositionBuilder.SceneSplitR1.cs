#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// R1 / R1C / R37: Separación canónica entre el mundo interior del restaurante (02_Restaurant.unity)
    /// y la ciudad de Vicuña (05_Vicuna.unity).
    /// - Mueve (sin duplicar) todos los objetos urbanos desde 02_Restaurant hacia 05_Vicuna.
    /// - Instala RestaurantFacade + RestaurantFacadeStage + RestaurantDoor + TODO_ARTE_restaurant_facade en 05_Vicuna.
    /// - Configura 02_Restaurant como SOLO EL INTERIOR DEL EDIFICIO rodeado de fondo negro sólido,
    ///   con las 4 expansiones como habitaciones interiores pegadas a los muros (bloqueadas hasta compra).
    /// - Registra 05_Vicuna en EditorBuildSettings.
    /// - Nunca invoca EditorApplication.Exit (R30).
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        public const string RestaurantFacadeName = "RestaurantFacade";
        public const string RestaurantDoorName = "RestaurantDoor";
        public const string RestaurantFacadeTodoName = "TODO_ARTE_restaurant_facade";
        public const string RestaurantPatioRootName = "Restaurant_Patio_Enclosure";
        public const string RestaurantExpansionRoomsRootName = "Restaurant_Expansion_Rooms";
        public const string RestaurantWorldBoundsRootName = "Restaurant_WorldBounds";
        public const string RestaurantPerimeterWallRootName = "Patio_Perimeter_Walls";
        public const string RestaurantValleyBackdropRootName = "Patio_Outer_Valley_Backdrop";
        public const string TodoArteQuitasolPrefix = "TODO_ARTE_quitasol_terraza_";
        public const string TodoArteTragaluzHuertoName = "TODO_ARTE_tragaluz_huerto";
        public const string TodoArteGaleriaTerrazaName = "TODO_ARTE_galeria_terraza_arco";
        public const string TodoArteSalaTallerName = "TODO_ARTE_sala_taller_mesones";
        public const string TodoArteSalaMercadoName = "TODO_ARTE_sala_mercado_estanterias";

        /// <summary>
        /// Límites base del edificio principal de 02_Restaurant (R1C / R37):
        /// Comedor + Cocina 16x6 + muros estructurales (X -9..+9, Y -12..+6). Todo fuera es negro.
        /// </summary>
        public const float RestaurantWorldMinX = -9.0f;
        public const float RestaurantWorldMaxX = 9.0f;
        public const float RestaurantWorldMinY = -12.0f;
        public const float RestaurantWorldMaxY = 6.0f;

        /// <summary>Zoom ortográfico por defecto en 02_Restaurant (cocina y comedor legibles en móvil).</summary>
        public const float DefaultRestaurantInteriorZoom = 5.0f;

        /// <summary>Umbral interior de Entrance_DoubleDoors donde aparecen y salen los clientes (R1C / R37).</summary>
        public static readonly Vector2Int CanonicalCustomerEntranceGridPos = new Vector2Int(16, 15);

        /// <summary>Huella del edificio principal del restaurante (incluyendo muros R18).</summary>
        public static readonly Rect RestaurantBuildingBounds = new Rect(
            RestaurantWorldMinX,
            RestaurantWorldMinY,
            RestaurantWorldMaxX - RestaurantWorldMinX,
            RestaurantWorldMaxY - RestaurantWorldMinY);

        /// <summary>Habitaciones de expansión pegadas a los muros del restaurante (R1C).</summary>
        public static readonly Rect HuertoZoneBounds = new Rect(-16.0f, -5.5f, 7.0f, 10.0f);
        public static readonly Rect TerrazaZoneBounds = new Rect(-9.0f, 6.0f, 7.0f, 5.5f);
        public static readonly Rect TallerZoneBounds = new Rect(9.0f, -2.0f, 6.5f, 6.5f);
        public static readonly Rect MercadoZoneBounds = new Rect(9.0f, -11.5f, 6.5f, 9.0f);

        private static readonly string[] CityPavementRemnantPrefixes =
        {
            "Floor_Exterior_Ground",
            "Urban_Base_Cement",
            "PlazaTile_",
            "PlazaV3_",
            "RellenoVisualV5",
            "Entrance_Cobblestone_Walkway",
            "Patio_",
            "Valley_",
            "PatioWall_",
            "PatioCorner_",
            "Zone_Patio_",
            "Zone_Terraza_",
            "Zone_Huerto_",
            "Zone_Taller_",
            "Zone_Mercado_"
        };

        private static readonly string[] CityPavementRemnantSubstrings =
        {
            "_Sidewalk_",
            "_Road_",
            "floor_cement_vicuna"
        };

        private static readonly string[] ForbiddenExteriorSpriteSubstrings =
        {
            "floor_cement_vicuna",
            "maicillo",
            "parronal_borde",
            "patio_parron",
            "telon_cerros_elqui",
            "fence_rustic",
            "decor_arbol_pimiento",
            "decor_banca_vicuna",
            "street_lamp_vicuna"
        };

        /// <summary>Posiciones ordenadas 3x2 para las 6 parcelas CropPlot dentro de la habitación HUERTO (patio interior techado oeste).</summary>
        private static readonly Vector3[] CanonicalHuertoCropPositions =
        {
            new Vector3(-13.4f, -3.0f, 0f),
            new Vector3(-11.0f, -3.0f, 0f),
            new Vector3(-13.4f, -0.5f, 0f),
            new Vector3(-11.0f, -0.5f, 0f),
            new Vector3(-13.4f,  2.0f, 0f),
            new Vector3(-11.0f,  2.0f, 0f)
        };

        /// <summary>Posición de RestaurantFacade en 05_Vicuna (donde se ubicaba el restaurante).</summary>
        public static readonly Vector3 CanonicalRestaurantFacadePosition = new Vector3(0f, 0f, 0f);

        /// <summary>Raíces estrictamente urbanos que se mueven desde 02_Restaurant hacia 05_Vicuna.</summary>
        public static readonly string[] CityRootObjectNames =
        {
            "Sectores_Vicuna_V1",
            "Plaza_Mistral_Composicion",
            "[City_Vicuna_World]",
            "00_Outer_Dense_Perimeter_Fog",
            "Scenery_Background"
        };

        /// <summary>Objetos comerciales/NPCs urbanos que se mueven desde --- EXTERIOR & FARMING --- hacia 05_Vicuna.</summary>
        public static readonly string[] CityExteriorChildNames =
        {
            "Tienda_Pescaderia_Marina",
            "Tienda_Carniceria_Bruno",
            "Tienda_Verduleria_Elena",
            "Tienda_Panaderia_Tomas",
            "Tienda_Especias_Condimentos",
            "Tienda_Bazar_Amelia",
            "Tienda_Queseria_Sofia",
            "NPC_Chef_Matias"
        };

        private static readonly string[] CityRecipeSpotNames =
        {
            "Spot_Atril_Mercado",
            "Spot_Tarro_Elena"
        };

        /// <summary>Escala compacta y legible para los carteles ExpansionSign pegados al muro de cada habitación (CORR1).</summary>
        private static readonly Vector3 CanonicalExpansionSignScale = new Vector3(0.55f, 0.55f, 1f);

        private static readonly Dictionary<string, Vector3> AdjacentExpansionSignPositions =
            new Dictionary<string, Vector3>(StringComparer.Ordinal)
            {
                // Pegados al muro de cada habitación, en el umbral de su puerta, sin solapar mesas, sillas ni cocina (R15)
                { "ExpansionSign_exp_crops",    new Vector3(-8.2f, -0.5f, 0f) },
                { "ExpansionSign_exp_terrace",  new Vector3(-5.5f,  4.15f, 0f) },
                { "ExpansionSign_exp_crafting", new Vector3( 8.2f,  1.25f, 0f) },
                { "ExpansionSign_exp_market",   new Vector3( 8.2f, -4.2f, 0f) }
            };

        [MenuItem("Tools/Villa del Chef/Urbanismo/R1: Separar Restaurante y Ciudad Vicuña (Batch)", false, 214)]
        public static void SplitRestaurantAndCityMenu()
        {
            SplitRestaurantAndCityBatch();
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/R1B: Pulir Patio Interior Restaurante (Batch)", false, 215)]
        public static void PolishRestaurantInteriorMenu()
        {
            PolishRestaurantInteriorBatch();
        }

        /// <summary>
        /// Punto de entrada por lotes R1C (R30: nunca invoca EditorApplication.Exit).
        /// Abre 02_Restaurant.unity, elimina todo patio/exterior R1B y restos de ciudad,
        /// configura fondo negro puro, construye las 4 expansiones como habitaciones interiores
        /// pegadas a los muros (bloqueadas hasta comprar), configura CameraController2D (seguimiento
        /// centrado + clamp dinámico + zoom cercano móvil) y umbral de clientes (16, 15), y guarda.
        /// </summary>
        public static bool PolishRestaurantInteriorBatch()
        {
            if (!File.Exists(RestaurantScenePath))
            {
                Debug.LogError("[PolishRestaurantInteriorBatch] No existe la escena: " + RestaurantScenePath);
                return false;
            }

            Scene restaurantScene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            PolishRestaurantInteriorScene(restaurantScene);
            EditorSceneManager.MarkSceneDirty(restaurantScene);
            bool saved = EditorSceneManager.SaveScene(restaurantScene, RestaurantScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[PolishRestaurantInteriorBatch] Pulido interior R1C completado. saved={saved} ({RestaurantScenePath}).");
            return saved;
        }

        /// <summary>
        /// Punto de entrada por lotes R1 (R30: nunca invoca EditorApplication.Exit).
        /// Abre 02_Restaurant.unity, mueve todos los objetos de ciudad hacia 05_Vicuna.unity,
        /// configura RestaurantFacade + RestaurantDoor en 05_Vicuna, encierra 02_Restaurant con
        /// patio y WorldBounds propios, registra 05_Vicuna en EditorBuildSettings y guarda ambas escenas.
        /// </summary>
        public static bool SplitRestaurantAndCityBatch()
        {
            if (!File.Exists(RestaurantScenePath))
            {
                Debug.LogError("[SplitRestaurantAndCityBatch] No existe la escena origen: " + RestaurantScenePath);
                return false;
            }

            Scene restaurantScene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            Scene cityScene;
            bool cityExisted = File.Exists(CityScenePath);
            if (cityExisted)
            {
                cityScene = EditorSceneManager.OpenScene(CityScenePath, OpenSceneMode.Additive);
            }
            else
            {
                cityScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            }

            SplitScenes(restaurantScene, cityScene);

            EditorSceneManager.MarkSceneDirty(cityScene);
            EditorSceneManager.MarkSceneDirty(restaurantScene);

            bool savedCity = EditorSceneManager.SaveScene(cityScene, CityScenePath);
            bool savedRestaurant = EditorSceneManager.SaveScene(restaurantScene, RestaurantScenePath);

            EnsureSceneInBuildSettings(CityScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[SplitRestaurantAndCityBatch] Separación R1 completada. " +
                      $"savedRestaurant={savedRestaurant} ({RestaurantScenePath}), " +
                      $"savedCity={savedCity} ({CityScenePath}).");
            return savedCity && savedRestaurant;
        }

        /// <summary>
        /// Ejecuta la separación lógica entre dos escenas ya cargadas (reutilizable en Batch y tests EditMode).
        /// </summary>
        public static void SplitScenes(Scene restaurantScene, Scene cityScene)
        {
            if (!restaurantScene.IsValid() || !cityScene.IsValid())
            {
                Debug.LogError("[SplitRestaurantAndCityBatch] Escenas inválidas para SplitScenes.");
                return;
            }

            // 1. Mover raíces de ciudad desde 02_Restaurant hacia 05_Vicuna (sin duplicar)
            MoveCityRootsToCityScene(restaurantScene, cityScene);

            // 2. Mover tiendas, Chef Matías y spots exteriores de recetas hacia 05_Vicuna
            MoveCityExteriorChildrenToCityScene(restaurantScene, cityScene);

            // 3. Configurar infraestructura esencial de 05_Vicuna (Cámara, EventSystem, Bootstrap, RestaurantFacade, pavimento, WorldBounds)
            EnsureCitySceneInfrastructure(cityScene);
            BuildRestaurantFacadeInCityScene(cityScene);
            EnsureRestaurantLotPavementInCityScene(cityScene);

            // 4. Configurar 02_Restaurant como mundo interior cerrado + expansiones adyacentes + puerta de salida
            ConfigureRestaurantInteriorScene(restaurantScene);
        }

        private static void MoveCityRootsToCityScene(Scene restaurantScene, Scene cityScene)
        {
            GameObject[] roots = restaurantScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;
                if (Array.IndexOf(CityRootObjectNames, root.name) < 0) continue;

                // Si ya existe uno con el mismo nombre en cityScene (re-ejecución), reemplazar limpio
                GameObject existingInCity = FindRootByName(cityScene, root.name);
                if (existingInCity != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingInCity);
                }

                SceneManager.MoveGameObjectToScene(root, cityScene);
            }
        }

        private static void MoveCityExteriorChildrenToCityScene(Scene restaurantScene, Scene cityScene)
        {
            GameObject cityMerchantsRoot = FindRootByName(cityScene, "--- CITY MERCHANTS & NPCS ---");
            if (cityMerchantsRoot == null)
            {
                cityMerchantsRoot = new GameObject("--- CITY MERCHANTS & NPCS ---");
                SceneManager.MoveGameObjectToScene(cityMerchantsRoot, cityScene);
            }

            for (int i = 0; i < CityExteriorChildNames.Length; i++)
            {
                string targetName = CityExteriorChildNames[i];
                GameObject found = FindAnyInSceneByName(restaurantScene, targetName);
                if (found == null) continue;

                GameObject existingInCity = FindAnyInSceneByName(cityScene, targetName);
                if (existingInCity != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingInCity);
                }

                found.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(found, cityScene);
                found.transform.SetParent(cityMerchantsRoot.transform, true);
            }

            // Separar los spots de recetas de la plaza (Atril y Tarro) hacia 05_Vicuna, dejando Spot_Caja_Restaurante en 02_Restaurant
            GameObject cityCachesRoot = FindRootByName(cityScene, "RecipeDiscovery_WorldCaches");
            for (int i = 0; i < CityRecipeSpotNames.Length; i++)
            {
                GameObject spot = FindAnyInSceneByName(restaurantScene, CityRecipeSpotNames[i]);
                if (spot == null) continue;

                if (cityCachesRoot == null)
                {
                    cityCachesRoot = new GameObject("RecipeDiscovery_WorldCaches");
                    SceneManager.MoveGameObjectToScene(cityCachesRoot, cityScene);
                }

                GameObject existingSpot = FindAnyInSceneByName(cityScene, CityRecipeSpotNames[i]);
                if (existingSpot != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingSpot);
                }

                spot.transform.SetParent(null, true);
                SceneManager.MoveGameObjectToScene(spot, cityScene);
                spot.transform.SetParent(cityCachesRoot.transform, true);
            }
        }

        /// <summary>
        /// Construye el edificio RestaurantFacade en 05_Vicuna con SpriteRenderer, BoxCollider2D sólido R21,
        /// RestaurantFacadeStage, hijo RestaurantDoor (trigger + RestaurantDoorTrigger) y marcador TODO_ARTE_restaurant_facade.
        /// </summary>
        public static GameObject BuildRestaurantFacadeInCityScene(Scene cityScene)
        {
            GameObject existing = FindAnyInSceneByName(cityScene, RestaurantFacadeName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject facadeGO = new GameObject(RestaurantFacadeName);
            SceneManager.MoveGameObjectToScene(facadeGO, cityScene);
            facadeGO.transform.position = CanonicalRestaurantFacadePosition;
            facadeGO.transform.rotation = Quaternion.identity;
            facadeGO.transform.localScale = Vector3.one;

            SpriteRenderer sr = facadeGO.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            Sprite fallbackSprite = AssetDatabase.LoadAssetAtPath<Sprite>(RestaurantFacadeStage.FallbackArtAssetPath)
                                 ?? Resources.Load<Sprite>("Decorations/" + RestaurantFacadeStage.FallbackSpriteName);
            sr.sprite = Resources.Load<Sprite>(RestaurantFacadeStage.StageResourcePrefix + "0") ?? fallbackSprite;

            // Colisionador sólido R21 (4x5 tiles, pivote BottomCenter)
            BoxCollider2D solidCol = facadeGO.AddComponent<BoxCollider2D>();
            solidCol.isTrigger = false;
            solidCol.size = new Vector2(4.0f, 5.0f);
            solidCol.offset = new Vector2(0.0f, 2.5f);

            RestaurantFacadeStage stageComp = facadeGO.AddComponent<RestaurantFacadeStage>();
            stageComp.targetRenderer = sr;
            stageComp.fallbackSprite = fallbackSprite;
            stageComp.RefreshVisualForCount(0);

            // Puerta trigger RestaurantDoor para entrar a 02_Restaurant
            GameObject doorGO = new GameObject(RestaurantDoorName);
            doorGO.transform.SetParent(facadeGO.transform, false);
            doorGO.transform.localPosition = new Vector3(0f, 0.35f, 0f);
            doorGO.transform.localRotation = Quaternion.identity;
            doorGO.transform.localScale = Vector3.one;

            BoxCollider2D doorCol = doorGO.AddComponent<BoxCollider2D>();
            doorCol.isTrigger = true;
            doorCol.size = new Vector2(1.6f, 1.4f);
            doorCol.offset = Vector2.zero;

            RestaurantDoorTrigger doorTrigger = doorGO.AddComponent<RestaurantDoorTrigger>();
            doorTrigger.exteriorReturnOffset = new Vector3(0f, -1.6f, 0f);
            doorTrigger.restaurantInteriorSpawn = ShopTransitionManager.DefaultRestaurantInteriorSpawn;

            // Marcador vacío de arte faltante para Codex (sin SpriteRenderer ni Collider2D, R27 / PV4)
            GameObject todoMarker = new GameObject(RestaurantFacadeTodoName);
            todoMarker.transform.SetParent(facadeGO.transform, false);
            todoMarker.transform.localPosition = Vector3.zero;

            return facadeGO;
        }

        private static void EnsureRestaurantLotPavementInCityScene(Scene cityScene)
        {
            const string lotName = "RestaurantLot_Pavement";
            GameObject existing = FindAnyInSceneByName(cityScene, lotName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
            }

            GameObject lotGO = new GameObject(lotName);
            SceneManager.MoveGameObjectToScene(lotGO, cityScene);
            lotGO.transform.position = new Vector3(0f, -3.25f, 0f);
            lotGO.transform.localScale = Vector3.one;

            SpriteRenderer sr = lotGO.AddComponent<SpriteRenderer>();
            Sprite cement = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_cement_vicuna.png")
                         ?? Resources.Load<Sprite>("Environment/Tiles/floor_cement_vicuna");
            if (cement != null)
            {
                sr.sprite = cement;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = new Vector2(17.5f, 17.0f);
            }
            else
            {
                sr.enabled = false;
            }
            sr.sortingOrder = -60;
        }

        private static void EnsureCitySceneInfrastructure(Scene cityScene)
        {
            // Main Camera
            Camera cam = FindComponentInScene<Camera>(cityScene);
            if (cam == null)
            {
                GameObject camGO = new GameObject("Main Camera");
                camGO.tag = "MainCamera";
                SceneManager.MoveGameObjectToScene(camGO, cityScene);
                camGO.transform.position = new Vector3(0f, 0f, -10f);
                cam = camGO.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 7.5f;
                cam.backgroundColor = new Color(0.52f, 0.54f, 0.56f, 1f);
                camGO.AddComponent<AudioListener>();
            }

            CameraController2D camCtrl = cam.GetComponent<CameraController2D>() ?? cam.gameObject.AddComponent<CameraController2D>();
            camCtrl.minBounds = new Vector2(WorldMinX, WorldMinY);
            camCtrl.maxBounds = new Vector2(WorldMaxX, WorldMaxY);

            // EventSystem
            if (FindComponentInScene<EventSystem>(cityScene) == null)
            {
                GameObject esGO = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                SceneManager.MoveGameObjectToScene(esGO, cityScene);
            }

            // Bootstrap en 05_Vicuna para inicializar managers persistentes, HUD, reloj, misiones, radio y avatar
            if (FindComponentInScene<RestaurantBootstrap>(cityScene) == null)
            {
                GameObject sysGO = new GameObject("--- VICUNA CITY SYSTEMS ---");
                SceneManager.MoveGameObjectToScene(sysGO, cityScene);
                var bootstrap = sysGO.AddComponent<RestaurantBootstrap>();
                bootstrap.buildMVPLayoutOnStart = true;
                bootstrap.respectAuthoredWorldLayout = true;
            }

            // WorldBounds de ciudad (si faltaran en escena de test o parcial)
            if (FindAnyInSceneByName(cityScene, "WorldBounds_North") == null)
            {
                CreateWorldBoundsBox(cityScene, "00_World_Boundaries", WorldMinX, WorldMaxX, WorldMinY, WorldMaxY);
            }
        }

        private static void ConfigureRestaurantInteriorScene(Scene restaurantScene)
        {
            PolishRestaurantInteriorScene(restaurantScene);
        }

        /// <summary>
        /// Aplica la configuración R1C completa sobre una escena de restaurante ya cargada
        /// (reutilizable desde SplitRestaurantAndCityBatch, PolishRestaurantInteriorBatch y tests EditMode).
        /// - 02_Restaurant = SOLO el interior del edificio rodeado de fondo negro puro.
        /// - Elimina definitivamente todo patio, parronales, cercos, árboles, banca, faroles y suelos exteriores R1B.
        /// - Construye las 4 expansiones como habitaciones interiores pegadas a los muros (bloqueadas hasta comprar).
        /// - Respeta estrictamente R15 (cocina 16x6) y R18 (pisos y muros interiores del restaurante intactos).
        /// </summary>
        public static void PolishRestaurantInteriorScene(Scene restaurantScene)
        {
            if (!restaurantScene.IsValid())
            {
                Debug.LogError("[PolishRestaurantInteriorScene] Escena inválida.");
                return;
            }

            // 1. Eliminar definitivamente todo patio R1B, objetos exteriores y restos urbanos de 02_Restaurant
            RemoveCityRemnantsFromRestaurantScene(restaurantScene);

            // 2. Puerta principal Entrance_DoubleDoors (norte) con RestaurantExitDoorTrigger (salida a 05_Vicuna bloqueada hasta fin de tutorial)
            GameObject entrance = FindAnyInSceneByName(restaurantScene, "Entrance_DoubleDoors");
            if (entrance != null)
            {
                if (entrance.GetComponent<DoorController>() == null)
                    entrance.AddComponent<DoorController>();

                RestaurantExitDoorTrigger exitTrigger = entrance.GetComponent<RestaurantExitDoorTrigger>()
                    ?? entrance.AddComponent<RestaurantExitDoorTrigger>();
                exitTrigger.defaultCitySpawn = ShopTransitionManager.DefaultCityRestaurantSpawn;

                BoxCollider2D col = entrance.GetComponent<BoxCollider2D>();
                if (col == null)
                {
                    col = entrance.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(2.4f, 1.4f);
                }
                col.isTrigger = true;
            }

            // 3. Reubicar carteles ExpansionSign pegados al muro en el umbral de cada habitación (sin solapar mesas/sillas/cocina)
            foreach (var kvp in AdjacentExpansionSignPositions)
            {
                GameObject signGO = FindAnyInSceneByName(restaurantScene, kvp.Key);
                if (signGO != null)
                {
                    signGO.transform.position = kvp.Value;
                    signGO.transform.localScale = CanonicalExpansionSignScale;
                    SpriteRenderer signSr = signGO.GetComponent<SpriteRenderer>();
                    if (signSr != null)
                    {
                        signSr.sortingOrder = 15;
                    }
                }
            }

            // 4. Ordenar las 6 parcelas CropPlot en cuadrícula 3x2 dentro de la habitación HUERTO (oeste)
            ArrangeHuertoCropPlots(restaurantScene);

            // 5. Construir las 4 habitaciones interiores de expansión (bloqueadas por defecto) + WorldBounds de seguridad
            BuildRestaurantExpansionRooms(restaurantScene);

            // 6. Cámara interior: fondo negro sólido, seguimiento centrado en jugador, clamp al edificio + habitaciones desbloqueadas y zoom cercano móvil
            Camera cam = FindComponentInScene<Camera>(restaurantScene);
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.orthographic = true;
                cam.orthographicSize = DefaultRestaurantInteriorZoom;
                CameraController2D camCtrl = cam.GetComponent<CameraController2D>();
                if (camCtrl != null)
                {
                    camCtrl.targetCamera = cam;
                    camCtrl.SetupInteriorFollowCamera(
                        RestaurantBuildingBounds.min,
                        RestaurantBuildingBounds.max,
                        DefaultRestaurantInteriorZoom,
                        3.5f,
                        7.5f);
                }
            }

            // 7. Clientes: aparecen y salen en el umbral interior de Entrance_DoubleDoors (16, 15) (R1C / R37)
            CustomerManager customerMgr = FindComponentInScene<CustomerManager>(restaurantScene);
            if (customerMgr != null)
            {
                customerMgr.entranceGridPos = CanonicalCustomerEntranceGridPos;
                customerMgr.exitGridPos = CanonicalCustomerEntranceGridPos;
            }
        }

        /// <summary>
        /// Verifica si un punto de mundo pertenece a la huella del edificio principal
        /// o a alguna de las 4 habitaciones de expansión pegadas a los muros (con margen opcional).
        /// </summary>
        public static bool IsPointInsideBuildingOrExpansionRooms(Vector2 point, float margin = 0.75f)
        {
            return ContainsWithMargin(RestaurantBuildingBounds, point, margin) ||
                   ContainsWithMargin(HuertoZoneBounds, point, margin) ||
                   ContainsWithMargin(TerrazaZoneBounds, point, margin) ||
                   ContainsWithMargin(TallerZoneBounds, point, margin) ||
                   ContainsWithMargin(MercadoZoneBounds, point, margin);
        }

        private static bool ContainsWithMargin(Rect rect, Vector2 point, float margin)
        {
            return point.x >= rect.xMin - margin &&
                   point.x <= rect.xMax + margin &&
                   point.y >= rect.yMin - margin &&
                   point.y <= rect.yMax + margin;
        }

        private static void RemoveCityRemnantsFromRestaurantScene(Scene restaurantScene)
        {
            var toDestroy = new List<GameObject>();
            GameObject[] roots = restaurantScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                // Eliminar definitivamente el patio exterior R1B, sus muros y telones de valle
                if (Array.IndexOf(CityRootObjectNames, root.name) >= 0 ||
                    string.Equals(root.name, RestaurantPatioRootName, StringComparison.Ordinal) ||
                    string.Equals(root.name, RestaurantPerimeterWallRootName, StringComparison.Ordinal) ||
                    string.Equals(root.name, RestaurantValleyBackdropRootName, StringComparison.Ordinal))
                {
                    toDestroy.Add(root);
                    continue;
                }

                Transform[] all = root.GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    Transform tf = all[j];
                    if (tf == null || tf.gameObject == null) continue;
                    string goName = tf.gameObject.name;

                    // Proteger estrictamente pisos y muros interiores del restaurante (R18)
                    if (IsProtectedRestaurantStructureName(goName)) continue;

                    if (Array.IndexOf(CityExteriorChildNames, goName) >= 0 ||
                        Array.IndexOf(CityRecipeSpotNames, goName) >= 0 ||
                        MatchesCityPavementRemnantName(goName))
                    {
                        toDestroy.Add(tf.gameObject);
                        continue;
                    }

                    // Detectar cualquier renderer exterior prohibido en 02_Restaurant (pavimento urbano, maicillo, parronales, cercos, árboles, banca, faroles)
                    SpriteRenderer sr = tf.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null && MatchesForbiddenExteriorSprite(sr.sprite.name))
                    {
                        toDestroy.Add(tf.gameObject);
                    }
                }
            }

            for (int i = 0; i < toDestroy.Count; i++)
            {
                if (toDestroy[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(toDestroy[i]);
                }
            }
        }

        private static bool MatchesForbiddenExteriorSprite(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName)) return false;
            for (int i = 0; i < ForbiddenExteriorSpriteSubstrings.Length; i++)
            {
                if (spriteName.IndexOf(ForbiddenExteriorSpriteSubstrings[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static bool IsProtectedRestaurantStructureName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            return string.Equals(name, "Floor_Dining", StringComparison.Ordinal) ||
                   string.Equals(name, "Floor_Kitchen", StringComparison.Ordinal) ||
                   string.Equals(name, "Wall_Left", StringComparison.Ordinal) ||
                   string.Equals(name, "Wall_Right", StringComparison.Ordinal) ||
                   string.Equals(name, "Wall_Bottom", StringComparison.Ordinal) ||
                   name.StartsWith("Wall_Kitchen_", StringComparison.Ordinal) ||
                   name.StartsWith("Wall_Top", StringComparison.Ordinal);
        }

        private static bool MatchesCityPavementRemnantName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            for (int i = 0; i < CityPavementRemnantPrefixes.Length; i++)
            {
                if (name.StartsWith(CityPavementRemnantPrefixes[i], StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            for (int i = 0; i < CityPavementRemnantSubstrings.Length; i++)
            {
                if (name.IndexOf(CityPavementRemnantSubstrings[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static void ArrangeHuertoCropPlots(Scene restaurantScene)
        {
            var plots = new List<CropPlot>();
            GameObject[] roots = restaurantScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                plots.AddRange(roots[i].GetComponentsInChildren<CropPlot>(true));
            }

            if (plots.Count == 0) return;

            plots.Sort((a, b) => string.CompareOrdinal(a.gameObject.name, b.gameObject.name));
            for (int i = 0; i < plots.Count; i++)
            {
                CropPlot plot = plots[i];
                if (plot == null) continue;
                int slotIdx = i < CanonicalHuertoCropPositions.Length ? i : i % CanonicalHuertoCropPositions.Length;
                plot.transform.position = CanonicalHuertoCropPositions[slotIdx];
            }
        }

        private static void BuildRestaurantExpansionRooms(Scene restaurantScene)
        {
            GameObject existingRooms = FindRootByName(restaurantScene, RestaurantExpansionRoomsRootName);
            if (existingRooms != null)
            {
                UnityEngine.Object.DestroyImmediate(existingRooms);
            }

            GameObject roomsRoot = new GameObject(RestaurantExpansionRoomsRootName);
            SceneManager.MoveGameObjectToScene(roomsRoot, restaurantScene);

            // Usar el mismo muro del edificio del restaurante (Wall_Left/Wall_Right o border_restaurant_wall.png)
            // para continuidad arquitectónica total (CORR1: reemplaza wall_adobe_rustic.png de 16px).
            Sprite buildingWallSprite =
                GetSpriteFromNamedObject(restaurantScene, "Wall_Left")
                ?? GetSpriteFromNamedObject(restaurantScene, "Wall_Right")
                ?? LoadExistingSprite("Assets/_Projet/Art/Construction/border_restaurant_wall.png");
            Sprite wallSeal = buildingWallSprite;
            Sprite doorClosed = LoadExistingSprite("Assets/_Projet/Art/Construction/Doors/door_wood_closed.png")
                             ?? LoadExistingSprite("Assets/_Projet/Art/Construction/Doors/door_cantina_wood_closed.png");
            Sprite doorOpen = LoadExistingSprite("Assets/_Projet/Art/Construction/Doors/door_wood_open.png");

            Sprite diningFloorSprite = GetSpriteFromNamedObject(restaurantScene, "Floor_Dining");
            Sprite grassSoil = LoadExistingSprite("Assets/_Projet/Art/Environment/PlazaV2/cesped_centro.png");
            Sprite terracottaFloor = LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_clay_terracotta.png");
            Sprite seamlessInteriorFloor = diningFloorSprite
                                        ?? terracottaFloor
                                        ?? LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_parquet_fine.png");

            Sprite bougainvillea = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_planter_bougainvillea.png");
            Sprite lavender = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_lavanda.png");
            Sprite pottedPlant = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_potted.png");
            Sprite vinedoTrellis = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_vinedo_trellis.png");
            Sprite barrelCask = LoadExistingSprite("Assets/_Projet/Art/Furniture/Decorations/deco_barrel_cask.png");
            Sprite tonelRiego = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/tonel_riego.png");
            Sprite carritoFeria = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_carrito_feria_elqui.png");
            Sprite terraceTable = LoadExistingSprite("Assets/_Projet/Art/Furniture/Tables/table_terrace_wicker.png")
                               ?? LoadExistingSprite("Assets/_Projet/Art/Furniture/Tables/table_bistro_small.png");
            Sprite terraceChairFront = LoadExistingSprite("Assets/_Projet/Art/Furniture/Chairs/chair_terrace_wicker.png");
            Sprite terraceChairBack = LoadExistingSprite("Assets/_Projet/Art/Furniture/Chairs/chair_terrace_wicker_back.png") ?? terraceChairFront;
            Sprite workTable = LoadExistingSprite("Assets/_Projet/Art/Furniture/Kitchen/Stations/station_mesaamasado.png")
                            ?? LoadExistingSprite("Assets/_Projet/Art/Kitchen/station_dough_table.png");
            Sprite grainMill = LoadExistingSprite("Assets/_Projet/Art/Furniture/Kitchen/Stations/station_molino.png")
                            ?? LoadExistingSprite("Assets/_Projet/Art/Kitchen/station_mill.png");
            Sprite marketShelf = LoadExistingSprite("Assets/_Projet/Art/Furniture/Kitchen/Lote04/shelf_pantry_wood_front.png")
                              ?? LoadExistingSprite("Assets/_Projet/Art/Furniture/Decorations/deco_bookshelf_wood.png");
            Sprite marketShelfAlt = LoadExistingSprite("Assets/_Projet/Art/Furniture/Decorations/deco_bookshelf_wood.png") ?? marketShelf;

            // 1. HUERTO (exp_crops): patio de luz / patio interior techado pegado a Wall_Left (Oeste)
            {
                GameObject room = CreateExpansionRoomShell(
                    roomsRoot.transform,
                    "Room_Huerto",
                    "exp_crops",
                    HuertoZoneBounds,
                    "Wall_Left",
                    new Vector3(-8.5f, -0.5f, 0f),
                    new Vector2(1.4f, 2.0f),
                    grassSoil,
                    buildingWallSprite,
                    wallSeal,
                    doorClosed,
                    doorOpen,
                    out Transform unlockedGroup,
                    skipEastWall: true);
                CreatePropSprite(unlockedGroup, "Huerto_Tonel_Riego", tonelRiego, new Vector3(-14.2f, 2.8f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Huerto_Vinedo_Trellis", vinedoTrellis, new Vector3(-14.2f, -3.8f, 0f), 4, Vector3.one);
                CreateEmptyTodoMarker(room.transform, TodoArteTragaluzHuertoName, new Vector3(-12.5f, -0.5f, 0f));
            }

            // 2. TERRAZA (exp_terrace): galería interior con piso de baldosa de greda pegada a Wall_Top_Left (Norte-Oeste, despejando Entrance_DoubleDoors)
            {
                GameObject room = CreateExpansionRoomShell(
                    roomsRoot.transform,
                    "Room_Terraza",
                    "exp_terrace",
                    TerrazaZoneBounds,
                    "Wall_Top_Left",
                    new Vector3(-5.5f, 5.0f, 0f),
                    new Vector2(2.0f, 2.4f),
                    terracottaFloor,
                    buildingWallSprite,
                    wallSeal,
                    doorClosed,
                    doorOpen,
                    out Transform unlockedGroup,
                    skipSouthWall: true);
                CreatePropSprite(unlockedGroup, "Terraza_Mesa_Oeste", terraceTable, new Vector3(-7.0f, 8.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Silla_Oeste_N", terraceChairFront, new Vector3(-7.0f, 9.2f, 0f), 3, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Silla_Oeste_S", terraceChairBack, new Vector3(-7.0f, 7.2f, 0f), 5, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Mesa_Este", terraceTable, new Vector3(-4.0f, 8.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Silla_Este_N", terraceChairFront, new Vector3(-4.0f, 9.2f, 0f), 3, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Silla_Este_S", terraceChairBack, new Vector3(-4.0f, 7.2f, 0f), 5, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Bougainvillea_NW", bougainvillea, new Vector3(-7.6f, 10.0f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Terraza_Lavanda_NE", lavender, new Vector3(-3.4f, 10.0f, 0f), 4, Vector3.one);
                CreateEmptyTodoMarker(room.transform, TodoArteGaleriaTerrazaName, new Vector3(-5.5f, 8.75f, 0f));
            }

            // 3. TALLER (exp_crafting): sala interior pegada a Wall_Right (Este-Norte)
            {
                GameObject room = CreateExpansionRoomShell(
                    roomsRoot.transform,
                    "Room_Taller",
                    "exp_crafting",
                    TallerZoneBounds,
                    "Wall_Right",
                    new Vector3(8.5f, 1.25f, 0f),
                    new Vector2(1.4f, 2.0f),
                    seamlessInteriorFloor,
                    buildingWallSprite,
                    wallSeal,
                    doorClosed,
                    doorOpen,
                    out Transform unlockedGroup,
                    skipWestWall: true);
                CreatePropSprite(unlockedGroup, "Taller_Mesa_Trabajo", workTable, new Vector3(11.4f, 2.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Taller_Molino", grainMill, new Vector3(13.6f, 2.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Taller_Barrel_1", barrelCask, new Vector3(13.8f, 0.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Taller_Plant_Corner", pottedPlant, new Vector3(11.0f, -0.4f, 0f), 4, Vector3.one);
                CreateEmptyTodoMarker(room.transform, TodoArteSalaTallerName, new Vector3(12.25f, 1.25f, 0f));
            }

            // 4. MERCADO (exp_market): sala interior pegada a Wall_Right (Este-Sur, acceso desde comedor)
            {
                GameObject room = CreateExpansionRoomShell(
                    roomsRoot.transform,
                    "Room_Mercado",
                    "exp_market",
                    MercadoZoneBounds,
                    "Wall_Right",
                    new Vector3(8.5f, -4.2f, 0f),
                    new Vector2(1.4f, 2.0f),
                    seamlessInteriorFloor,
                    buildingWallSprite,
                    wallSeal,
                    doorClosed,
                    doorOpen,
                    out Transform unlockedGroup,
                    skipWestWall: true);
                CreatePropSprite(unlockedGroup, "Mercado_Estante_Norte", marketShelf, new Vector3(11.4f, -4.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Mercado_Estante_Este", marketShelfAlt, new Vector3(13.4f, -4.2f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Mercado_Carrito_Elqui", carritoFeria, new Vector3(12.4f, -8.5f, 0f), 4, Vector3.one);
                CreatePropSprite(unlockedGroup, "Mercado_Bougainvillea", bougainvillea, new Vector3(13.8f, -6.4f, 0f), 4, Vector3.one);
                CreateEmptyTodoMarker(room.transform, TodoArteSalaMercadoName, new Vector3(12.25f, -7.0f, 0f));
            }

            // 5. WorldBounds físicos de respaldo envolviendo el edificio + las 4 habitaciones
            GameObject existingBounds = FindRootByName(restaurantScene, RestaurantWorldBoundsRootName);
            if (existingBounds != null)
            {
                UnityEngine.Object.DestroyImmediate(existingBounds);
            }
            float totalMinX = Mathf.Min(RestaurantBuildingBounds.xMin, HuertoZoneBounds.xMin);
            float totalMaxX = Mathf.Max(RestaurantBuildingBounds.xMax, Mathf.Max(TallerZoneBounds.xMax, MercadoZoneBounds.xMax));
            float totalMinY = Mathf.Min(RestaurantBuildingBounds.yMin, MercadoZoneBounds.yMin);
            float totalMaxY = Mathf.Max(RestaurantBuildingBounds.yMax, TerrazaZoneBounds.yMax);
            CreateWorldBoundsBox(
                restaurantScene,
                RestaurantWorldBoundsRootName,
                totalMinX,
                totalMaxX,
                totalMinY,
                totalMaxY);
        }

        private static GameObject CreateExpansionRoomShell(
            Transform parent,
            string roomName,
            string expansionId,
            Rect roomBounds,
            string sharedWallName,
            Vector3 doorwayWorldPos,
            Vector2 doorwaySize,
            Sprite floorSprite,
            Sprite wallSprite,
            Sprite wallSealSprite,
            Sprite closedDoorSprite,
            Sprite openDoorSprite,
            out Transform unlockedInteriorGroupTransform,
            bool skipNorthWall = false,
            bool skipSouthWall = false,
            bool skipWestWall = false,
            bool skipEastWall = false)
        {
            GameObject roomGO = new GameObject(roomName);
            roomGO.transform.SetParent(parent, false);
            roomGO.transform.position = doorwayWorldPos;

            // Piso interior de la habitación (sortingOrder = -35, debajo de muebles/props y sin interferir con R18 -30)
            const float wallThick = 1.0f;
            float floorMinX = roomBounds.xMin + (skipWestWall ? 0f : wallThick);
            float floorMaxX = roomBounds.xMax - (skipEastWall ? 0f : wallThick);
            float floorMinY = roomBounds.yMin + (skipSouthWall ? 0f : wallThick);
            float floorMaxY = roomBounds.yMax - (skipNorthWall ? 0f : wallThick);
            Vector3 floorCenter = new Vector3((floorMinX + floorMaxX) * 0.5f, (floorMinY + floorMaxY) * 0.5f, 0f);
            Vector2 floorSize = new Vector2(Mathf.Max(1f, floorMaxX - floorMinX), Mathf.Max(1f, floorMaxY - floorMinY));
            CreateTiledPatch(roomGO.transform, $"{roomName}_Floor", floorSprite, floorCenter, floorSize, -35);

            // Sombreado/interior cerrado mientras está bloqueada (textura del propio piso oscurecida, sin parches negros planos)
            GameObject lockedOverlay = CreateTiledPatch(
                roomGO.transform,
                $"{roomName}_LockedInteriorShade",
                floorSprite,
                floorCenter,
                floorSize,
                -25);
            SpriteRenderer shadeSr = lockedOverlay.GetComponent<SpriteRenderer>();
            if (shadeSr != null)
            {
                shadeSr.color = new Color(0.14f, 0.11f, 0.09f, 0.72f);
            }

            // Grupo de mobiliario interior coherente (activo al desbloquear la habitación)
            GameObject unlockedGroupGO = new GameObject($"{roomName}_UnlockedFurniture");
            unlockedGroupGO.transform.SetParent(roomGO.transform, false);
            unlockedGroupGO.transform.position = Vector3.zero;
            unlockedInteriorGroupTransform = unlockedGroupGO.transform;

            // Muros exteriores de la habitación (solid BoxCollider2D, sortingOrder = -20)
            if (!skipNorthWall)
            {
                CreateSolidPerimeterSegment(roomGO.transform, $"{roomName}_Wall_North", wallSprite,
                    new Vector3(roomBounds.center.x, roomBounds.yMax - wallThick * 0.5f, 0f),
                    new Vector2(roomBounds.width, wallThick), -20);
            }
            if (!skipSouthWall)
            {
                CreateSolidPerimeterSegment(roomGO.transform, $"{roomName}_Wall_South", wallSprite,
                    new Vector3(roomBounds.center.x, roomBounds.yMin + wallThick * 0.5f, 0f),
                    new Vector2(roomBounds.width, wallThick), -20);
            }
            if (!skipWestWall)
            {
                CreateSolidPerimeterSegment(roomGO.transform, $"{roomName}_Wall_West", wallSprite,
                    new Vector3(roomBounds.xMin + wallThick * 0.5f, roomBounds.center.y, 0f),
                    new Vector2(wallThick, roomBounds.height), -20);
            }
            if (!skipEastWall)
            {
                CreateSolidPerimeterSegment(roomGO.transform, $"{roomName}_Wall_East", wallSprite,
                    new Vector3(roomBounds.xMax - wallThick * 0.5f, roomBounds.center.y, 0f),
                    new Vector2(wallThick, roomBounds.height), -20);
            }

            // Bloqueador sellado mientras la habitación NO está comprada (muro sólido + puerta cerrada)
            GameObject lockedBlocker = CreateSolidPerimeterSegment(
                roomGO.transform,
                $"{roomName}_LockedDoorBlocker",
                wallSealSprite,
                doorwayWorldPos,
                doorwaySize,
                -18);
            if (closedDoorSprite != null)
            {
                GameObject closedDoorVisual = new GameObject($"{roomName}_ClosedDoorVisual");
                closedDoorVisual.transform.SetParent(lockedBlocker.transform, false);
                closedDoorVisual.transform.position = doorwayWorldPos;
                SpriteRenderer closedSr = closedDoorVisual.AddComponent<SpriteRenderer>();
                closedSr.sprite = closedDoorSprite;
                closedSr.sortingOrder = -14;
            }

            // Visual de puerta interior abierta (inactivo hasta comprar)
            GameObject openDoorGO = new GameObject($"{roomName}_OpenDoorVisual");
            openDoorGO.transform.SetParent(roomGO.transform, false);
            openDoorGO.transform.position = doorwayWorldPos;
            SpriteRenderer doorSr = openDoorGO.AddComponent<SpriteRenderer>();
            doorSr.sprite = openDoorSprite;
            doorSr.sortingOrder = -15;
            if (openDoorSprite == null) doorSr.enabled = false;
            openDoorGO.SetActive(false);

            // Trigger de paso en el umbral de la puerta interior (desactivado mientras está cerrada)
            BoxCollider2D passTrigger = roomGO.AddComponent<BoxCollider2D>();
            passTrigger.isTrigger = true;
            passTrigger.size = doorwaySize + new Vector2(0.4f, 0.4f);
            passTrigger.offset = Vector2.zero;
            passTrigger.enabled = false;

            // Controlador runtime de bloqueo/apertura de habitación
            RestaurantExpansionRoom roomCtrl = roomGO.AddComponent<RestaurantExpansionRoom>();
            roomCtrl.expansionID = expansionId;
            roomCtrl.roomBounds = roomBounds;
            roomCtrl.sharedWallName = sharedWallName;
            roomCtrl.lockedDoorBlocker = lockedBlocker;
            roomCtrl.openDoorVisual = openDoorGO;
            roomCtrl.openDoorTrigger = passTrigger;
            roomCtrl.lockedInteriorOverlay = lockedOverlay;
            roomCtrl.unlockedInteriorGroup = unlockedGroupGO;
            roomCtrl.ApplyLockState(false, notifyCamera: false);

            return roomGO;
        }

        private static Sprite GetSpriteFromNamedObject(Scene scene, string objectName)
        {
            GameObject go = FindAnyInSceneByName(scene, objectName);
            if (go != null && go.TryGetComponent<SpriteRenderer>(out SpriteRenderer sr) && sr != null)
            {
                return sr.sprite;
            }
            return null;
        }

        private static Sprite LoadExistingSprite(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath)) return null;
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static GameObject CreateTiledPatch(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;
            if (sprite != null)
            {
                sr.sprite = sprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.size = size;
            }
            else
            {
                sr.enabled = false;
            }
            return go;
        }

        private static GameObject CreateSolidPerimeterSegment(Transform parent, string name, Sprite sprite, Vector3 pos, Vector2 size, int sortingOrder)
        {
            GameObject go = CreateTiledPatch(parent, name, sprite, pos, size, sortingOrder);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;
            col.offset = Vector2.zero;
            return go;
        }

        private static GameObject CreatePropSprite(Transform parent, string name, Sprite sprite, Vector3 pos, int sortingOrder, Vector3 scale)
        {
            if (sprite == null) return null;
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateEmptyTodoMarker(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            return go;
        }

        private static void CreateWorldBoundsBox(Scene scene, string rootName, float minX, float maxX, float minY, float maxY)
        {
            GameObject boundsRoot = new GameObject(rootName);
            SceneManager.MoveGameObjectToScene(boundsRoot, scene);

            float width = maxX - minX;
            float height = maxY - minY;
            float midX = (minX + maxX) * 0.5f;
            float midY = (minY + maxY) * 0.5f;
            const float thickness = 2.0f;

            CreateBoundWall(boundsRoot.transform, "WorldBounds_North", new Vector3(midX, maxY + thickness * 0.5f, 0f), new Vector2(width + thickness * 2f, thickness));
            CreateBoundWall(boundsRoot.transform, "WorldBounds_South", new Vector3(midX, minY - thickness * 0.5f, 0f), new Vector2(width + thickness * 2f, thickness));
            CreateBoundWall(boundsRoot.transform, "WorldBounds_East",  new Vector3(maxX + thickness * 0.5f, midY, 0f), new Vector2(thickness, height + thickness * 2f));
            CreateBoundWall(boundsRoot.transform, "WorldBounds_West",  new Vector3(minX - thickness * 0.5f, midY, 0f), new Vector2(thickness, height + thickness * 2f));
        }

        private static void CreateBoundWall(Transform parent, string wallName, Vector3 pos, Vector2 size)
        {
            GameObject go = new GameObject(wallName);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = size;
            col.offset = Vector2.zero;
        }

        public static void EnsureSceneInBuildSettings(string scenePath)
        {
            if (string.IsNullOrEmpty(scenePath)) return;
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (string.Equals(scenes[i].path, scenePath, StringComparison.OrdinalIgnoreCase))
                {
                    if (!scenes[i].enabled)
                    {
                        scenes[i].enabled = true;
                        EditorBuildSettings.scenes = scenes.ToArray();
                    }
                    return;
                }
            }

            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static GameObject FindRootByName(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && string.Equals(roots[i].name, name, StringComparison.Ordinal))
                    return roots[i];
            }
            return null;
        }

        private static GameObject FindAnyInSceneByName(Scene scene, string name)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    if (all[j] != null && string.Equals(all[j].name, name, StringComparison.Ordinal))
                        return all[j].gameObject;
                }
            }
            return null;
        }

        private static T FindComponentInScene<T>(Scene scene) where T : Component
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                T found = roots[i].GetComponentInChildren<T>(true);
                if (found != null) return found;
            }
            return null;
        }
    }
}
#endif
