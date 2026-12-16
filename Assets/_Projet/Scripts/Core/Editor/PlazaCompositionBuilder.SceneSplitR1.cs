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
    /// R1 / R37: Separación canónica entre el mundo interior del restaurante (02_Restaurant.unity)
    /// y la ciudad de Vicuña (05_Vicuna.unity).
    /// - Mueve (sin duplicar) todos los objetos urbanos desde 02_Restaurant hacia 05_Vicuna.
    /// - Instala RestaurantFacade + RestaurantFacadeStage + RestaurantDoor + TODO_ARTE_restaurant_facade en 05_Vicuna.
    /// - Encierra 02_Restaurant con patio perimetral, expansiones adyacentes y WorldBounds propios (cero vacío negro).
    /// - Registra 05_Vicuna en EditorBuildSettings.
    /// - Nunca invoca EditorApplication.Exit (R30).
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        public const string RestaurantFacadeName = "RestaurantFacade";
        public const string RestaurantDoorName = "RestaurantDoor";
        public const string RestaurantFacadeTodoName = "TODO_ARTE_restaurant_facade";
        public const string RestaurantPatioRootName = "Restaurant_Patio_Enclosure";
        public const string RestaurantWorldBoundsRootName = "Restaurant_WorldBounds";
        public const string RestaurantPerimeterWallRootName = "Patio_Perimeter_Walls";
        public const string RestaurantValleyBackdropRootName = "Patio_Outer_Valley_Backdrop";
        public const string TodoArteQuitasolPrefix = "TODO_ARTE_quitasol_terraza_";

        /// <summary>
        /// Límites compactos del patio de casona elquina de 02_Restaurant (R1B / R37):
        /// 4 a 6 casillas alrededor del edificio (X -9..+9, Y -12..+5).
        /// </summary>
        public const float RestaurantWorldMinX = -15.5f;
        public const float RestaurantWorldMaxX = 15.5f;
        public const float RestaurantWorldMinY = -16.5f;
        public const float RestaurantWorldMaxY = 11.5f;

        /// <summary>Zonas de expansión diseñadas dentro del patio interior de 02_Restaurant (R1B).</summary>
        public static readonly Rect HuertoZoneBounds = new Rect(-15.0f, -6.5f, 6.0f, 9.0f);
        public static readonly Rect TerrazaZoneBounds = new Rect(-8.5f, 5.2f, 17.0f, 5.6f);
        public static readonly Rect TallerZoneBounds = new Rect(9.2f, -1.5f, 5.8f, 6.0f);
        public static readonly Rect MercadoZoneBounds = new Rect(9.2f, -11.0f, 5.8f, 7.5f);

        private static readonly string[] CityPavementRemnantPrefixes =
        {
            "Floor_Exterior_Ground",
            "Urban_Base_Cement",
            "PlazaTile_",
            "PlazaV3_",
            "RellenoVisualV5",
            "Entrance_Cobblestone_Walkway"
        };

        private static readonly string[] CityPavementRemnantSubstrings =
        {
            "_Sidewalk_",
            "_Road_",
            "floor_cement_vicuna"
        };

        /// <summary>Posiciones ordenadas 3x2 para las 6 parcelas CropPlot dentro de la zona HUERTO (oeste).</summary>
        private static readonly Vector3[] CanonicalHuertoCropPositions =
        {
            new Vector3(-13.3f, -4.2f, 0f),
            new Vector3(-11.1f, -4.2f, 0f),
            new Vector3(-13.3f, -2.2f, 0f),
            new Vector3(-11.1f, -2.2f, 0f),
            new Vector3(-13.3f, -0.2f, 0f),
            new Vector3(-11.1f, -0.2f, 0f)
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

        private static readonly Dictionary<string, Vector3> AdjacentExpansionSignPositions =
            new Dictionary<string, Vector3>(StringComparer.Ordinal)
            {
                { "ExpansionSign_exp_crops",    new Vector3(-10.5f,  2.2f, 0f) },
                { "ExpansionSign_exp_terrace",  new Vector3( -4.8f,  6.2f, 0f) },
                { "ExpansionSign_exp_crafting", new Vector3( 10.8f,  1.5f, 0f) },
                { "ExpansionSign_exp_market",   new Vector3( 10.8f, -7.2f, 0f) }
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
        /// Punto de entrada por lotes R1B (R30: nunca invoca EditorApplication.Exit).
        /// Abre 02_Restaurant.unity, elimina restos de pavimento de ciudad, construye el patio
        /// compacto de casona elquina con muro perimetral, telón de cerros/parronal, las 4 zonas
        /// de expansión (HUERTO 3x2, TERRAZA junto a la puerta, TALLER y MERCADO), limita la cámara
        /// al patio y guarda 02_Restaurant.unity.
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

            Debug.Log($"[PolishRestaurantInteriorBatch] Pulido R1B completado. saved={saved} ({RestaurantScenePath}).");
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
        /// Aplica el pulido R1B completo sobre una escena de restaurante ya cargada
        /// (reutilizable desde SplitRestaurantAndCityBatch, PolishRestaurantInteriorBatch y tests EditMode).
        /// Respeta R15 (cocina 16x6) y R18 (pisos y muros interiores del restaurante intactos).
        /// </summary>
        public static void PolishRestaurantInteriorScene(Scene restaurantScene)
        {
            if (!restaurantScene.IsValid())
            {
                Debug.LogError("[PolishRestaurantInteriorScene] Escena inválida.");
                return;
            }

            // 1. Eliminar definitivamente restos de pavimento de ciudad y raíces urbanos que no deban existir en 02_Restaurant
            RemoveCityRemnantsFromRestaurantScene(restaurantScene);

            // 2. Puerta principal Entrance_DoubleDoors (norte) despejada con RestaurantExitDoorTrigger (salida a 05_Vicuna)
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

            // 3. Reubicar carteles de expansión en sus 4 zonas pegadas al edificio (HUERTO, TERRAZA, TALLER, MERCADO)
            foreach (var kvp in AdjacentExpansionSignPositions)
            {
                GameObject signGO = FindAnyInSceneByName(restaurantScene, kvp.Key);
                if (signGO != null)
                {
                    signGO.transform.position = kvp.Value;
                }
            }

            // 4. Ordenar las 6 parcelas CropPlot en cuadrícula 3x2 dentro de la zona HUERTO (oeste)
            ArrangeHuertoCropPlots(restaurantScene);

            // 5. Patio compacto de casona elquina + muro perimetral con collider + telón de cerros/parronal + WorldBounds
            BuildRestaurantPatioEnclosure(restaurantScene);

            // 6. Limitar cámara del interior al rectángulo del patio (useCustomBounds = true para evitar override urbano en Start)
            Camera cam = FindComponentInScene<Camera>(restaurantScene);
            if (cam != null)
            {
                cam.backgroundColor = new Color(0.36f, 0.45f, 0.30f, 1f);
                CameraController2D camCtrl = cam.GetComponent<CameraController2D>();
                if (camCtrl != null)
                {
                    camCtrl.minBounds = new Vector2(RestaurantWorldMinX, RestaurantWorldMinY);
                    camCtrl.maxBounds = new Vector2(RestaurantWorldMaxX, RestaurantWorldMaxY);
                    camCtrl.useCustomBounds = true;
                }
            }

            // 7. Clientes: aparecen y salen por la puerta interior del restaurante (16, 16) dentro del patio (R37)
            CustomerManager customerMgr = FindComponentInScene<CustomerManager>(restaurantScene);
            if (customerMgr != null)
            {
                customerMgr.entranceGridPos = new Vector2Int(16, 16);
                customerMgr.exitGridPos = new Vector2Int(16, 16);
            }
        }

        private static void RemoveCityRemnantsFromRestaurantScene(Scene restaurantScene)
        {
            var toDestroy = new List<GameObject>();
            GameObject[] roots = restaurantScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                if (root == null) continue;

                if (Array.IndexOf(CityRootObjectNames, root.name) >= 0)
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

                    // Detectar cualquier renderer suelto con pavimento urbano floor_cement_vicuna en 02_Restaurant
                    SpriteRenderer sr = tf.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null &&
                        sr.sprite.name.IndexOf("floor_cement_vicuna", StringComparison.OrdinalIgnoreCase) >= 0)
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

        private static void BuildRestaurantPatioEnclosure(Scene restaurantScene)
        {
            GameObject existingPatio = FindRootByName(restaurantScene, RestaurantPatioRootName);
            if (existingPatio != null)
            {
                UnityEngine.Object.DestroyImmediate(existingPatio);
            }

            GameObject patioRoot = new GameObject(RestaurantPatioRootName);
            SceneManager.MoveGameObjectToScene(patioRoot, restaurantScene);

            float patioWidth = RestaurantWorldMaxX - RestaurantWorldMinX;
            float patioHeight = RestaurantWorldMaxY - RestaurantWorldMinY;
            float centerX = (RestaurantWorldMinX + RestaurantWorldMaxX) * 0.5f;
            float centerY = (RestaurantWorldMinY + RestaurantWorldMaxY) * 0.5f;

            // --- 1. Telón exterior del Valle del Elqui (cerros + parronal + prado, sin colliders, cero vacío negro) ---
            GameObject backdropRoot = new GameObject(RestaurantValleyBackdropRootName);
            backdropRoot.transform.SetParent(patioRoot.transform, false);

            Sprite grassSprite = LoadExistingSprite("Assets/_Projet/Art/Environment/PlazaV2/cesped_centro.png");
            CreateTiledPatch(backdropRoot.transform, "Valley_Grass_Base", grassSprite,
                new Vector3(centerX, centerY, 0f), new Vector2(96f, 84f), -75);

            Sprite hillsSprite = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/telon_cerros_elqui.png");
            if (hillsSprite != null)
            {
                float[] hillXs = { -32f, -16f, 0f, 16f, 32f };
                for (int i = 0; i < hillXs.Length; i++)
                {
                    CreatePropSprite(backdropRoot.transform, $"Valley_Cerros_Elqui_{i}", hillsSprite,
                        new Vector3(hillXs[i], RestaurantWorldMaxY + 5.5f, 0f), -68, Vector3.one);
                }
            }

            Sprite parronBorde = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/parronal_borde.png");
            Sprite patioParron = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/patio_parron.png");
            if (parronBorde != null)
            {
                CreateTiledPatch(backdropRoot.transform, "Valley_Parronal_North", parronBorde,
                    new Vector3(centerX, RestaurantWorldMaxY + 2.6f, 0f), new Vector2(patioWidth + 12f, 4.0f), -66);
                CreateTiledPatch(backdropRoot.transform, "Valley_Parronal_South", parronBorde,
                    new Vector3(centerX, RestaurantWorldMinY - 2.6f, 0f), new Vector2(patioWidth + 12f, 4.0f), -66);
            }
            if (patioParron != null)
            {
                CreateTiledPatch(backdropRoot.transform, "Valley_Parronal_West", patioParron,
                    new Vector3(RestaurantWorldMinX - 4.2f, centerY, 0f), new Vector2(7.0f, patioHeight + 8f), -66);
                CreateTiledPatch(backdropRoot.transform, "Valley_Parronal_East", patioParron,
                    new Vector3(RestaurantWorldMaxX + 4.2f, centerY, 0f), new Vector2(7.0f, patioHeight + 8f), -66);
            }

            Sprite pimientoSprite = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_arbol_pimiento.png");
            if (pimientoSprite != null)
            {
                Vector3[] outerTrees =
                {
                    new Vector3(RestaurantWorldMinX - 3.2f, RestaurantWorldMaxY + 1.2f, 0f),
                    new Vector3(RestaurantWorldMaxX + 3.2f, RestaurantWorldMaxY + 1.2f, 0f),
                    new Vector3(RestaurantWorldMinX - 3.2f, RestaurantWorldMinY - 1.2f, 0f),
                    new Vector3(RestaurantWorldMaxX + 3.2f, RestaurantWorldMinY - 1.2f, 0f)
                };
                for (int i = 0; i < outerTrees.Length; i++)
                {
                    CreatePropSprite(backdropRoot.transform, $"Valley_Outer_Pimiento_{i}", pimientoSprite, outerTrees[i], -62, Vector3.one);
                }
            }

            // --- 2. Suelo de patio interior de casona elquina (maicillo / greda, cero floor_cement_vicuna, sortingOrder -60 < R18 -30) ---
            Sprite maicilloSprite = LoadExistingSprite("Assets/_Projet/Art/Environment/PlazaV2/maicillo.png")
                                 ?? LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_clay_terracotta.png");
            CreateTiledPatch(patioRoot.transform, "Patio_Maicillo_Ground", maicilloSprite,
                new Vector3(centerX, centerY, 0f), new Vector2(patioWidth, patioHeight), -60);

            // --- 3. Zonas de expansión diseñadas alrededor del restaurante ---
            Sprite stonePatio = LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_stone_paving_patio.png");
            Sprite woodDeck = LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_wood_plank_rustic.png");
            Sprite terracottaFloor = LoadExistingSprite("Assets/_Projet/Art/Construction/Floors/floor_clay_terracotta.png");
            Sprite fenceRustic = LoadExistingSprite("Assets/_Projet/Art/Environment/fence_rustic.png");
            Sprite bougainvillea = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_planter_bougainvillea.png");
            Sprite lavender = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_lavanda.png");
            Sprite flowerPlanter = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_flores_jardinera.png");
            Sprite pottedPlant = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_potted.png");
            Sprite rosesRed = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_rosas_rojas.png");
            Sprite rosesPink = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_rosas_rosadas.png");
            Sprite vinedoTrellis = LoadExistingSprite("Assets/_Projet/Art/Furniture/Plants/plant_vinedo_trellis.png");
            Sprite barrelCask = LoadExistingSprite("Assets/_Projet/Art/Furniture/Decorations/deco_barrel_cask.png");
            Sprite tonelRiego = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/tonel_riego.png");
            Sprite carritoFeria = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_carrito_feria_elqui.png");
            Sprite bancaVicuna = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/decor_banca_vicuna.png");
            Sprite lampVicuna = LoadExistingSprite("Assets/_Projet/Art/Environment/Decorations/street_lamp_vicuna.png");

            // 3A. Acceso principal despejado frente a Entrance_DoubleDoors (norte)
            CreateTiledPatch(patioRoot.transform, "Patio_Entrance_Walkway", stonePatio,
                new Vector3(0f, 7.9f, 0f), new Vector2(4.2f, 5.8f), -48);
            if (lampVicuna != null)
            {
                CreatePropSprite(patioRoot.transform, "Patio_Entrance_Lamp_West", lampVicuna, new Vector3(-2.6f, 5.6f, 0f), 6, Vector3.one);
                CreatePropSprite(patioRoot.transform, "Patio_Entrance_Lamp_East", lampVicuna, new Vector3( 2.6f, 5.6f, 0f), 6, Vector3.one);
            }

            // 3B. TERRAZA (norte, a ambos lados de Entrance_DoubleDoors, sin obstruir la puerta)
            GameObject terrazaRoot = new GameObject("Zone_Terraza_North");
            terrazaRoot.transform.SetParent(patioRoot.transform, false);
            CreateTiledPatch(terrazaRoot.transform, "Terraza_Deck_West", woodDeck ?? terracottaFloor,
                new Vector3(-5.5f, 7.8f, 0f), new Vector2(6.0f, 4.4f), -50);
            CreateTiledPatch(terrazaRoot.transform, "Terraza_Deck_East", woodDeck ?? terracottaFloor,
                new Vector3( 5.5f, 7.8f, 0f), new Vector2(6.0f, 4.4f), -50);
            CreatePropSprite(terrazaRoot.transform, "Terraza_Bougainvillea_NW", bougainvillea, new Vector3(-8.2f, 9.8f, 0f), 4, Vector3.one);
            CreatePropSprite(terrazaRoot.transform, "Terraza_Bougainvillea_NE", bougainvillea, new Vector3( 8.2f, 9.8f, 0f), 4, Vector3.one);
            CreatePropSprite(terrazaRoot.transform, "Terraza_Lavanda_SW", lavender, new Vector3(-8.2f, 5.8f, 0f), 4, Vector3.one);
            CreatePropSprite(terrazaRoot.transform, "Terraza_Flores_SE", flowerPlanter, new Vector3( 8.2f, 5.8f, 0f), 4, Vector3.one);
            // Marcadores TODO_ARTE sin SpriteRenderer ni Collider2D para quitasoles de terraza (documentados en PIEZAS_FALTANTES_PV4.md)
            CreateEmptyTodoMarker(terrazaRoot.transform, TodoArteQuitasolPrefix + "1", new Vector3(-5.5f, 8.2f, 0f));
            CreateEmptyTodoMarker(terrazaRoot.transform, TodoArteQuitasolPrefix + "2", new Vector3( 5.5f, 8.2f, 0f));

            // 3C. HUERTO (oeste: tierra/prado de cultivo, 6 CropPlot en 3x2, cerco rústico y tonel de riego)
            GameObject huertoRoot = new GameObject("Zone_Huerto_West");
            huertoRoot.transform.SetParent(patioRoot.transform, false);
            CreateTiledPatch(huertoRoot.transform, "Huerto_Garden_Base", grassSprite,
                new Vector3(-12.2f, -2.0f, 0f), new Vector2(5.4f, 8.0f), -52);
            if (fenceRustic != null)
            {
                CreateTiledPatch(huertoRoot.transform, "Huerto_Fence_South", fenceRustic,
                    new Vector3(-12.2f, -6.0f, 0f), new Vector2(5.4f, 0.8f), 2);
                CreateTiledPatch(huertoRoot.transform, "Huerto_Fence_North_West", fenceRustic,
                    new Vector3(-13.4f, 2.0f, 0f), new Vector2(3.0f, 0.8f), 2);
            }
            CreatePropSprite(huertoRoot.transform, "Huerto_Tonel_Riego", tonelRiego, new Vector3(-14.2f, 1.3f, 0f), 4, Vector3.one);
            CreatePropSprite(huertoRoot.transform, "Huerto_Vinedo_Trellis", vinedoTrellis, new Vector3(-14.2f, -5.3f, 0f), 4, Vector3.one);

            // 3D. TALLER (este-norte, pegado al edificio)
            GameObject tallerRoot = new GameObject("Zone_Taller_East");
            tallerRoot.transform.SetParent(patioRoot.transform, false);
            CreateTiledPatch(tallerRoot.transform, "Taller_Terracotta_Pad", terracottaFloor,
                new Vector3(12.0f, 1.5f, 0f), new Vector2(5.2f, 5.4f), -50);
            CreatePropSprite(tallerRoot.transform, "Taller_Barrel_1", barrelCask, new Vector3(14.0f, 3.6f, 0f), 4, Vector3.one);
            CreatePropSprite(tallerRoot.transform, "Taller_Barrel_2", barrelCask, new Vector3(14.0f, 2.5f, 0f), 4, Vector3.one);
            CreatePropSprite(tallerRoot.transform, "Taller_Plant_Corner", pottedPlant, new Vector3(14.0f, -0.8f, 0f), 4, Vector3.one);

            // 3E. MERCADO (este-sur, pegado al edificio)
            GameObject mercadoRoot = new GameObject("Zone_Mercado_East");
            mercadoRoot.transform.SetParent(patioRoot.transform, false);
            CreateTiledPatch(mercadoRoot.transform, "Mercado_Stone_Pad", stonePatio,
                new Vector3(12.0f, -7.2f, 0f), new Vector2(5.2f, 6.8f), -50);
            CreatePropSprite(mercadoRoot.transform, "Mercado_Carrito_Elqui", carritoFeria, new Vector3(13.8f, -9.6f, 0f), 4, Vector3.one);
            CreatePropSprite(mercadoRoot.transform, "Mercado_Bougainvillea", bougainvillea, new Vector3(14.0f, -4.4f, 0f), 4, Vector3.one);

            // 3F. Patio trasero sur (plantas locales, banca y pimientos ornamentales en esquinas)
            GameObject southYard = new GameObject("Zone_Patio_South_Garden");
            southYard.transform.SetParent(patioRoot.transform, false);
            CreatePropSprite(southYard.transform, "Patio_South_Pimiento_SW", pimientoSprite, new Vector3(-13.4f, -14.2f, 0f), 4, new Vector3(0.85f, 0.85f, 1f));
            CreatePropSprite(southYard.transform, "Patio_South_Pimiento_SE", pimientoSprite, new Vector3( 13.4f, -14.2f, 0f), 4, new Vector3(0.85f, 0.85f, 1f));
            CreatePropSprite(southYard.transform, "Patio_South_Banca", bancaVicuna, new Vector3(0f, -14.6f, 0f), 4, Vector3.one);
            CreatePropSprite(southYard.transform, "Patio_South_Roses_West", rosesRed, new Vector3(-5.0f, -15.2f, 0f), 4, Vector3.one);
            CreatePropSprite(southYard.transform, "Patio_South_Roses_East", rosesPink, new Vector3( 5.0f, -15.2f, 0f), 4, Vector3.one);

            // --- 4. Muro perimetral de adobe/pirca con BoxCollider2D sólido en los 4 lados ---
            BuildPatioPerimeterWalls(patioRoot.transform, centerX, centerY, patioWidth, patioHeight);

            // --- 5. WorldBounds físicos propios del restaurante cerrando el mismo rectángulo ---
            GameObject existingBounds = FindRootByName(restaurantScene, RestaurantWorldBoundsRootName);
            if (existingBounds != null)
            {
                UnityEngine.Object.DestroyImmediate(existingBounds);
            }
            CreateWorldBoundsBox(
                restaurantScene,
                RestaurantWorldBoundsRootName,
                RestaurantWorldMinX,
                RestaurantWorldMaxX,
                RestaurantWorldMinY,
                RestaurantWorldMaxY);
        }

        private static void BuildPatioPerimeterWalls(Transform patioParent, float centerX, float centerY, float width, float height)
        {
            GameObject wallsRoot = new GameObject(RestaurantPerimeterWallRootName);
            wallsRoot.transform.SetParent(patioParent, false);

            Sprite adobeWall = LoadExistingSprite("Assets/_Projet/Art/Construction/Walls/wall_adobe_rustic.png")
                            ?? LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/pirca_baja_recta.png");
            Sprite pircaCorner = LoadExistingSprite("Assets/_Projet/Art/Environment/SectoresV1/pirca_baja_esquina.png");

            const float wallThickness = 1.0f;
            CreateSolidPerimeterSegment(wallsRoot.transform, "PatioWall_North", adobeWall,
                new Vector3(centerX, RestaurantWorldMaxY, 0f), new Vector2(width + wallThickness, wallThickness), -18);
            CreateSolidPerimeterSegment(wallsRoot.transform, "PatioWall_South", adobeWall,
                new Vector3(centerX, RestaurantWorldMinY, 0f), new Vector2(width + wallThickness, wallThickness), -18);
            CreateSolidPerimeterSegment(wallsRoot.transform, "PatioWall_West", adobeWall,
                new Vector3(RestaurantWorldMinX, centerY, 0f), new Vector2(wallThickness, height + wallThickness), -18);
            CreateSolidPerimeterSegment(wallsRoot.transform, "PatioWall_East", adobeWall,
                new Vector3(RestaurantWorldMaxX, centerY, 0f), new Vector2(wallThickness, height + wallThickness), -18);

            if (pircaCorner != null)
            {
                CreatePropSprite(wallsRoot.transform, "PatioCorner_NW", pircaCorner, new Vector3(RestaurantWorldMinX + 0.5f, RestaurantWorldMaxY - 0.5f, 0f), -15, Vector3.one);
                CreatePropSprite(wallsRoot.transform, "PatioCorner_NE", pircaCorner, new Vector3(RestaurantWorldMaxX - 0.5f, RestaurantWorldMaxY - 0.5f, 0f), -15, Vector3.one);
                CreatePropSprite(wallsRoot.transform, "PatioCorner_SW", pircaCorner, new Vector3(RestaurantWorldMinX + 0.5f, RestaurantWorldMinY + 0.5f, 0f), -15, Vector3.one);
                CreatePropSprite(wallsRoot.transform, "PatioCorner_SE", pircaCorner, new Vector3(RestaurantWorldMaxX - 0.5f, RestaurantWorldMinY + 0.5f, 0f), -15, Vector3.one);
            }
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
