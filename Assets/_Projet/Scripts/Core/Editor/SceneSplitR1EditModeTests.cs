#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.EditorTools;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Suite R1 / R37: separación de mundo interior del restaurante (02_Restaurant)
    /// y ciudad de Vicuña (05_Vicuna), RestaurantFacade + RestaurantDoor, transiciones
    /// ida y vuelta con preservación de posición, bloqueo de salida por tutorial y
    /// compatibilidad retroactiva con saves antiguos sin campos nuevos.
    /// </summary>
    [TestFixture]
    [Category("VDC_R1_SCENE_SPLIT")]
    public sealed class SceneSplitR1EditModeTests
    {
        private const string AnchorSavedScenePath = "Assets/_Projet/Scenes/00_Boot.unity";
        private string previousScenePath;
        private Scene mockRestaurantScene;
        private Scene mockCityScene;

        [SetUp]
        public void SetUp()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            previousScenePath = EditorSceneManager.GetActiveScene().path;

            // Abrir primero una escena guardada en modo Single para evitar
            // "Cannot create a new scene additively with an untitled scene unsaved."
            string anchorPath = File.Exists(AnchorSavedScenePath)
                ? AnchorSavedScenePath
                : PlazaCompositionBuilder.RestaurantScenePath;
            if (File.Exists(anchorPath))
            {
                mockRestaurantScene = EditorSceneManager.OpenScene(anchorPath, OpenSceneMode.Single);
                mockCityScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                ClearSceneRootsInMemory(mockRestaurantScene);
            }
            else
            {
                mockRestaurantScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                mockCityScene = mockRestaurantScene;
            }
        }

        [TearDown]
        public void TearDown()
        {
            ShopTransitionManager.ResetTransitionStateForTests();
            if (mockCityScene.IsValid() && mockCityScene.isLoaded && mockCityScene != mockRestaurantScene)
                EditorSceneManager.CloseScene(mockCityScene, true);

            if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }
            else
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
        }

        [Test]
        public void RestaurantScene_ContainsNoCityObjects_AndHasPatioBoundsAndExitDoor()
        {
            // Escenario sintético que replica la estructura previa de 02_Restaurant
            CreateRootInScene(mockRestaurantScene, "Plaza_Mistral_Composicion");
            CreateRootInScene(mockRestaurantScene, "Sectores_Vicuna_V1");
            CreateRootInScene(mockRestaurantScene, "[City_Vicuna_World]");
            CreateRootInScene(mockRestaurantScene, "00_Outer_Dense_Perimeter_Fog");
            CreateRootInScene(mockRestaurantScene, "Scenery_Background");

            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            CreateChild(extRoot, "Tienda_Verduleria_Elena");
            CreateChild(extRoot, "Tienda_Carniceria_Bruno");
            CreateChild(extRoot, "NPC_Chef_Matias");
            CreateChild(extRoot, "Entrance_DoubleDoors");
            CreateChild(extRoot, "ExpansionSign_exp_crops");
            CreateChild(extRoot, "ExpansionSign_exp_terrace");
            CreateChild(extRoot, "ExpansionSign_exp_crafting");
            CreateChild(extRoot, "ExpansionSign_exp_market");

            PlazaCompositionBuilder.SplitScenes(mockRestaurantScene, mockCityScene);

            // 02_Restaurant no debe contener ningún objeto urbano
            foreach (string cityRoot in PlazaCompositionBuilder.CityRootObjectNames)
            {
                Assert.IsNull(FindInScene(mockRestaurantScene, cityRoot),
                    $"02_Restaurant no debe contener el raíz urbano {cityRoot}.");
            }
            foreach (string cityChild in PlazaCompositionBuilder.CityExteriorChildNames)
            {
                Assert.IsNull(FindInScene(mockRestaurantScene, cityChild),
                    $"02_Restaurant no debe contener el objeto urbano {cityChild}.");
            }

            // Debe conservar Entrance_DoubleDoors con RestaurantExitDoorTrigger, expansiones y WorldBounds propios
            GameObject entrance = FindInScene(mockRestaurantScene, "Entrance_DoubleDoors");
            Assert.IsNotNull(entrance, "02_Restaurant debe conservar Entrance_DoubleDoors.");
            Assert.IsNotNull(entrance.GetComponent<RestaurantExitDoorTrigger>(),
                "Entrance_DoubleDoors debe tener RestaurantExitDoorTrigger.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "ExpansionSign_exp_crops"),
                "02_Restaurant debe conservar ExpansionSign_exp_crops.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, PlazaCompositionBuilder.RestaurantPatioRootName),
                "02_Restaurant debe tener patio perimetral cerrado.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, PlazaCompositionBuilder.RestaurantWorldBoundsRootName),
                "02_Restaurant debe tener WorldBounds propios.");

            // Si 05_Vicuna.unity ya fue horneada en disco, validar también 02_Restaurant.unity real
            if (File.Exists(PlazaCompositionBuilder.CityScenePath) && File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                foreach (string cityRoot in PlazaCompositionBuilder.CityRootObjectNames)
                {
                    Assert.IsNull(FindInScene(realRest, cityRoot),
                        $"02_Restaurant.unity en disco no debe contener {cityRoot}.");
                }
                foreach (string cityChild in PlazaCompositionBuilder.CityExteriorChildNames)
                {
                    Assert.IsNull(FindInScene(realRest, cityChild),
                        $"02_Restaurant.unity en disco no debe contener {cityChild}.");
                }
            }
        }

        [Test]
        public void VicunaScene_ContainsRestaurantFacadeWithSolidR21ColliderAndDoorTrigger()
        {
            PlazaCompositionBuilder.SplitScenes(mockRestaurantScene, mockCityScene);

            GameObject facade = FindInScene(mockCityScene, PlazaCompositionBuilder.RestaurantFacadeName);
            Assert.IsNotNull(facade, "05_Vicuna debe contener RestaurantFacade.");

            SpriteRenderer sr = facade.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr, "RestaurantFacade debe tener SpriteRenderer.");

            BoxCollider2D solidCol = facade.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(solidCol, "RestaurantFacade debe tener BoxCollider2D.");
            Assert.IsFalse(solidCol.isTrigger, "RestaurantFacade BoxCollider2D debe ser sólido (R21).");
            Assert.AreEqual(4.0f, solidCol.size.x, 0.05f, "RestaurantFacade ancho R21 = 4.0.");
            Assert.AreEqual(5.0f, solidCol.size.y, 0.05f, "RestaurantFacade alto R21 = 5.0.");
            Assert.AreEqual(2.5f, solidCol.offset.y, 0.05f, "RestaurantFacade offset.y R21 = 2.5.");

            RestaurantFacadeStage stage = facade.GetComponent<RestaurantFacadeStage>();
            Assert.IsNotNull(stage, "RestaurantFacade debe tener componente RestaurantFacadeStage.");
            Assert.AreEqual(0, RestaurantFacadeStage.ComputeStage(0));
            Assert.AreEqual(1, RestaurantFacadeStage.ComputeStage(1));
            Assert.AreEqual(2, RestaurantFacadeStage.ComputeStage(2));
            Assert.AreEqual(3, RestaurantFacadeStage.ComputeStage(3));
            Assert.AreEqual(3, RestaurantFacadeStage.ComputeStage(5));

            Transform doorTf = facade.transform.Find(PlazaCompositionBuilder.RestaurantDoorName);
            Assert.IsNotNull(doorTf, "RestaurantFacade debe tener hijo RestaurantDoor.");
            BoxCollider2D doorCol = doorTf.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(doorCol, "RestaurantDoor debe tener BoxCollider2D.");
            Assert.IsTrue(doorCol.isTrigger, "RestaurantDoor BoxCollider2D debe ser trigger.");
            Assert.IsNotNull(doorTf.GetComponent<RestaurantDoorTrigger>(), "RestaurantDoor debe tener RestaurantDoorTrigger.");

            Transform todoTf = facade.transform.Find(PlazaCompositionBuilder.RestaurantFacadeTodoName);
            Assert.IsNotNull(todoTf, "Debe existir el marcador TODO_ARTE_restaurant_facade.");
            Assert.IsNull(todoTf.GetComponent<SpriteRenderer>(), "TODO_ARTE_restaurant_facade no debe tener SpriteRenderer.");
            Assert.IsNull(todoTf.GetComponent<Collider2D>(), "TODO_ARTE_restaurant_facade no debe tener Collider2D.");

            // Si 05_Vicuna.unity ya existe en disco, verificar también allí
            if (File.Exists(PlazaCompositionBuilder.CityScenePath))
            {
                Scene realCity = OpenRealSceneSingle(PlazaCompositionBuilder.CityScenePath);
                GameObject realFacade = FindInScene(realCity, PlazaCompositionBuilder.RestaurantFacadeName);
                Assert.IsNotNull(realFacade, "05_Vicuna.unity en disco debe contener RestaurantFacade.");
                Assert.IsNotNull(realFacade.transform.Find(PlazaCompositionBuilder.RestaurantDoorName),
                    "05_Vicuna.unity en disco debe contener RestaurantDoor.");
            }
        }

        [Test]
        public void Transition_RoundTrip_PreservesExteriorPosition()
        {
            Vector3 cityFrontPos = new Vector3(1.25f, -1.25f, 0f);
            Vector3 interiorSpawn = ShopTransitionManager.DefaultRestaurantInteriorSpawn;

            // 1. Salir del restaurante hacia 05_Vicuna frente a RestaurantDoor
            ShopTransitionManager.PrepareTransitionToCity(cityFrontPos);
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition(ShopTransitionManager.CitySceneName, out Vector3 spawnedInCity));
            Assert.AreEqual(cityFrontPos.x, spawnedInCity.x, 0.01f);
            Assert.AreEqual(cityFrontPos.y, spawnedInCity.y, 0.01f);

            // 2. Entrar desde 05_Vicuna a 02_Restaurant guardando la posición exterior
            Vector3 customExteriorPos = new Vector3(4.5f, 2.25f, 0f);
            ShopTransitionManager.PrepareTransitionToRestaurant(customExteriorPos, interiorSpawn);
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition(ShopTransitionManager.RestaurantSceneName, out Vector3 spawnedInRest));
            Assert.AreEqual(interiorSpawn.x, spawnedInRest.x, 0.01f);
            Assert.AreEqual(interiorSpawn.y, spawnedInRest.y, 0.01f);

            // 3. Al volver a consultar posición exterior guardada, se conserva intacta
            Assert.IsTrue(ShopTransitionManager.TryGetSavedExteriorPosition(out Vector3 recoveredExterior));
            Assert.AreEqual(customExteriorPos.x, recoveredExterior.x, 0.01f);
            Assert.AreEqual(customExteriorPos.y, recoveredExterior.y, 0.01f);
        }

        [Test]
        public void RestaurantExitDoor_BlockedBeforeTutorialCompleted_AllowedAfterTutorialCompleted()
        {
            SceneManager.SetActiveScene(mockRestaurantScene);
            GameObject tmGO = new GameObject("Test_TutorialManager");
            TutorialManager tm = tmGO.AddComponent<TutorialManager>();
            GameObject doorGO = new GameObject("Test_ExitDoor");
            RestaurantExitDoorTrigger exitDoor = doorGO.AddComponent<RestaurantExitDoorTrigger>();

            try
            {
                // Tutorial en curso -> salida bloqueada con mensaje en español
                tm.isTutorialActive = true;
                tm.currentStep = TutorialStep.CookFirstDish;

                Assert.IsFalse(RestaurantExitDoorTrigger.IsExitAllowedByTutorial(),
                    "La salida a Vicuña debe bloquearse mientras el tutorial está activo.");
                bool exited = exitDoor.TryExitToVicuna(out string blockedReason);
                Assert.IsFalse(exited, "TryExitToVicuna debe retornar false antes de terminar el tutorial.");
                Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, blockedReason);

                // Tutorial completado -> salida permitida
                tm.isTutorialActive = false;
                tm.currentStep = TutorialStep.Completed;
                Assert.IsTrue(RestaurantExitDoorTrigger.IsExitAllowedByTutorial(),
                    "La salida a Vicuña debe permitirse al completar el tutorial.");
            }
            finally
            {
                Object.DestroyImmediate(doorGO);
                Object.DestroyImmediate(tmGO);
            }
        }

        [Test]
        public void LegacySaveWithoutSceneFields_NormalizesSafely_AndLoadsInRestaurant()
        {
            // JSON legacy sin currentSceneName ni hasExteriorPosition
            const string legacyJson = "{\"saveVersion\":12,\"hasStartedGame\":true,\"prologueCompleted\":true,\"tutorialCompleted\":true}";
            SaveData legacy = JsonUtility.FromJson<SaveData>(legacyJson);
            Assert.IsNotNull(legacy);
            legacy.NormalizeCollections();

            Assert.AreEqual(string.Empty, legacy.currentSceneName);
            Assert.IsFalse(legacy.hasExteriorPosition);

            GameObject smGO = new GameObject("Test_SaveManager");
            MockSceneSplitSaveManager sm = smGO.AddComponent<MockSceneSplitSaveManager>();
            try
            {
                sm.InjectSave(legacy);
                Assert.AreEqual("02_Restaurant", sm.GetTargetGameplayScene(),
                    "Un save antiguo sin campos de escena debe arrancar en 02_Restaurant.");

                // Save nuevo con currentSceneName = 05_Vicuna -> carga 05_Vicuna
                legacy.currentSceneName = "05_Vicuna";
                legacy.hasExteriorPosition = true;
                legacy.exteriorPosX = 12.5f;
                legacy.exteriorPosY = 18.0f;
                Assert.AreEqual("05_Vicuna", sm.GetTargetGameplayScene(),
                    "Un save guardado en 05_Vicuna debe retomar en 05_Vicuna.");
            }
            finally
            {
                Object.DestroyImmediate(smGO);
            }
        }

        [Test]
        public void RestaurantInterior_HasNoCityPavementObjects_AndNoFloorCementVicuna()
        {
            GameObject structRoot = CreateRootInScene(mockRestaurantScene, "--- RESTAURANT STRUCTURE & FLOORS ---");
            CreateChild(structRoot, "Floor_Dining");
            CreateChild(structRoot, "Floor_Kitchen");
            CreateChild(structRoot, "Floor_Exterior_Ground");
            CreateChild(structRoot, "Floor_Exterior_Ground (1)");
            CreateChild(structRoot, "Floor_Exterior_Ground (2)");
            CreateChild(structRoot, "Floor_Exterior_Ground (3)");

            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            CreateChild(extRoot, "Entrance_Cobblestone_Walkway");

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertNoCityPavementInRestaurant(mockRestaurantScene, "sintética");

            // Conservar pisos interiores protegidos (R18)
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "Floor_Dining"), "Floor_Dining (R18) debe permanecer intacto.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "Floor_Kitchen"), "Floor_Kitchen (R18) debe permanecer intacto.");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertNoCityPavementInRestaurant(realRest, "02_Restaurant.unity en disco");
            }
        }

        [Test]
        public void RestaurantInterior_CameraBounds_StayInsidePatioPerimeterWall()
        {
            GameObject camGO = CreateRootInScene(mockRestaurantScene, "Main Camera");
            camGO.AddComponent<Camera>();
            CameraController2D camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.minBounds = new Vector2(-28f, -23f);
            camCtrl.maxBounds = new Vector2(91f, 61f);
            camCtrl.useCustomBounds = false;

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertCameraBoundsWithinPatio(mockRestaurantScene, "sintética");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertCameraBoundsWithinPatio(realRest, "02_Restaurant.unity en disco");
            }
        }

        [Test]
        public void RestaurantInterior_PatioIsClosed_BfsFromDoorCannotEscapePerimeterWall()
        {
            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            GameObject door = CreateChild(extRoot, "Entrance_DoubleDoors");
            door.transform.position = new Vector3(0f, 4.75f, 0f);

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertPatioClosedByBfs(mockRestaurantScene, "sintética");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertPatioClosedByBfs(realRest, "02_Restaurant.unity en disco");
            }
        }

        [Test]
        public void RestaurantInterior_SixCropPlots_ArePositionedInsideHuertoZone()
        {
            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            string[] plotNames =
            {
                "CropPlot_West_Row2_1", "CropPlot_West_Row2_2", "CropPlot_West_Row2_3",
                "CropPlot_8_17", "CropPlot_13_17", "CropPlot_18_17"
            };
            for (int i = 0; i < plotNames.Length; i++)
            {
                GameObject p = CreateChild(extRoot, plotNames[i]);
                p.AddComponent<CropPlot>();
                p.transform.position = new Vector3(-25f, 15f, 0f);
            }

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertSixCropPlotsInsideHuerto(mockRestaurantScene, "sintética");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertSixCropPlotsInsideHuerto(realRest, "02_Restaurant.unity en disco");
            }
        }

        private static void AssertNoCityPavementInRestaurant(Scene scene, string label)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    GameObject go = all[j].gameObject;
                    string n = go.name;
                    Assert.IsFalse(n.StartsWith("Floor_Exterior_Ground", StringComparison.OrdinalIgnoreCase),
                        $"[{label}] No debe existir pavimento urbano remanente '{n}' en 02_Restaurant.");
                    Assert.IsFalse(n.StartsWith("Urban_Base_Cement", StringComparison.OrdinalIgnoreCase),
                        $"[{label}] No debe existir '{n}' en 02_Restaurant.");

                    SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                    if (sr != null && sr.sprite != null)
                    {
                        bool isCityCement = sr.sprite.name.IndexOf("floor_cement_vicuna", StringComparison.OrdinalIgnoreCase) >= 0;
                        Assert.IsFalse(isCityCement,
                            $"[{label}] '{n}' usa pavimento de ciudad floor_cement_vicuna en 02_Restaurant.");
                    }
                }
            }
        }

        private static void AssertCameraBoundsWithinPatio(Scene scene, string label)
        {
            CameraController2D camCtrl = FindComponentInScene<CameraController2D>(scene);
            Assert.IsNotNull(camCtrl, $"[{label}] Main Camera debe tener CameraController2D.");
            Assert.IsTrue(camCtrl.useCustomBounds, $"[{label}] CameraController2D.useCustomBounds debe ser true en 02_Restaurant.");
            Assert.GreaterOrEqual(camCtrl.minBounds.x, PlazaCompositionBuilder.RestaurantWorldMinX - 0.05f,
                $"[{label}] minBounds.x debe quedar dentro del muro oeste.");
            Assert.LessOrEqual(camCtrl.maxBounds.x, PlazaCompositionBuilder.RestaurantWorldMaxX + 0.05f,
                $"[{label}] maxBounds.x debe quedar dentro del muro este.");
            Assert.GreaterOrEqual(camCtrl.minBounds.y, PlazaCompositionBuilder.RestaurantWorldMinY - 0.05f,
                $"[{label}] minBounds.y debe quedar dentro del muro sur.");
            Assert.LessOrEqual(camCtrl.maxBounds.y, PlazaCompositionBuilder.RestaurantWorldMaxY + 0.05f,
                $"[{label}] maxBounds.y debe quedar dentro del muro norte.");
        }

        private static void AssertPatioClosedByBfs(Scene scene, string label)
        {
            var wallBoxes = new List<Bounds>();
            CollectSolidBoxBounds(FindInScene(scene, PlazaCompositionBuilder.RestaurantPerimeterWallRootName), wallBoxes);
            CollectSolidBoxBounds(FindInScene(scene, PlazaCompositionBuilder.RestaurantWorldBoundsRootName), wallBoxes);
            Assert.GreaterOrEqual(wallBoxes.Count, 4,
                $"[{label}] El patio debe tener al menos 4 colliders perimetrales sólidos.");

            // BFS sobre grilla de 0.5u iniciando frente a Entrance_DoubleDoors (0, 6.5) dentro del patio
            const float step = 0.5f;
            float minLimitX = PlazaCompositionBuilder.RestaurantWorldMinX - 1.5f;
            float maxLimitX = PlazaCompositionBuilder.RestaurantWorldMaxX + 1.5f;
            float minLimitY = PlazaCompositionBuilder.RestaurantWorldMinY - 1.5f;
            float maxLimitY = PlazaCompositionBuilder.RestaurantWorldMaxY + 1.5f;

            var startCell = new Vector2Int(0, Mathf.RoundToInt(6.5f / step));
            var visited = new HashSet<Vector2Int> { startCell };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(startCell);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                float wx = cur.x * step;
                float wy = cur.y * step;

                bool escaped = wx < minLimitX || wx > maxLimitX || wy < minLimitY || wy > maxLimitY;
                Assert.IsFalse(escaped,
                    $"[{label}] BFS desde la puerta escapó del muro perimetral en ({wx:F1}, {wy:F1}).");

                for (int d = 0; d < dirs.Length; d++)
                {
                    Vector2Int nxt = cur + dirs[d];
                    if (visited.Contains(nxt)) continue;

                    Vector3 pt = new Vector3(nxt.x * step, nxt.y * step, 0f);
                    if (IsBlockedByWall(pt, wallBoxes)) continue;

                    visited.Add(nxt);
                    queue.Enqueue(nxt);
                }
            }

            Assert.Greater(visited.Count, 20, $"[{label}] El área transitable frente a la puerta debe estar despejada.");
        }

        private static void CollectSolidBoxBounds(GameObject root, List<Bounds> output)
        {
            if (root == null) return;
            BoxCollider2D[] cols = root.GetComponentsInChildren<BoxCollider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                BoxCollider2D col = cols[i];
                if (col == null || !col.enabled || col.isTrigger) continue;
                Vector3 center = col.transform.TransformPoint(col.offset);
                Vector3 lossy = col.transform.lossyScale;
                Vector3 size = new Vector3(Mathf.Abs(col.size.x * lossy.x), Mathf.Abs(col.size.y * lossy.y), 2f);
                output.Add(new Bounds(new Vector3(center.x, center.y, 0f), size));
            }
        }

        private static bool IsBlockedByWall(Vector3 point, List<Bounds> wallBoxes)
        {
            for (int i = 0; i < wallBoxes.Count; i++)
            {
                if (wallBoxes[i].Contains(point)) return true;
            }
            return false;
        }

        private static void AssertSixCropPlotsInsideHuerto(Scene scene, string label)
        {
            var plots = new List<CropPlot>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                plots.AddRange(roots[i].GetComponentsInChildren<CropPlot>(true));
            }

            Assert.AreEqual(6, plots.Count, $"[{label}] 02_Restaurant debe contener exactamente 6 CropPlot.");
            Rect huerto = PlazaCompositionBuilder.HuertoZoneBounds;
            for (int i = 0; i < plots.Count; i++)
            {
                Vector3 pos = plots[i].transform.position;
                Assert.IsTrue(huerto.Contains(new Vector2(pos.x, pos.y)),
                    $"[{label}] CropPlot '{plots[i].name}' en ({pos.x:F2}, {pos.y:F2}) debe estar dentro de la zona HUERTO {huerto}.");
            }
        }

        private Scene OpenRealSceneSingle(string scenePath)
        {
            if (mockCityScene.IsValid() && mockCityScene.isLoaded && mockCityScene != mockRestaurantScene)
            {
                EditorSceneManager.CloseScene(mockCityScene, true);
            }
            mockRestaurantScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            mockCityScene = mockRestaurantScene;
            return mockRestaurantScene;
        }

        private static void ClearSceneRootsInMemory(Scene scene)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null) Object.DestroyImmediate(roots[i]);
            }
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

        private sealed class MockSceneSplitSaveManager : SaveManager
        {
            public void InjectSave(SaveData data)
            {
                var field = typeof(SaveManager).GetField("currentSaveData",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                field?.SetValue(this, data);
            }
        }

        private static GameObject CreateRootInScene(Scene scene, string name)
        {
            GameObject go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static GameObject CreateChild(GameObject parent, string name)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            return go;
        }

        private static GameObject FindInScene(Scene scene, string exactName)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Transform[] all = roots[i].GetComponentsInChildren<Transform>(true);
                for (int j = 0; j < all.Length; j++)
                {
                    if (all[j] != null && string.Equals(all[j].name, exactName, StringComparison.Ordinal))
                        return all[j].gameObject;
                }
            }
            return null;
        }
    }
}
#endif
