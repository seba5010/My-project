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
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("SceneSplitR1");
            previousScenePath = EditorSceneManager.GetActiveScene().path;
            if (IsTempScenePath(previousScenePath))
                previousScenePath = null;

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

            if (!string.IsNullOrEmpty(previousScenePath) && !IsTempScenePath(previousScenePath) && File.Exists(previousScenePath))
            {
                try
                {
                    EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
                    return;
                }
                catch (ArgumentException)
                {
                    // Fallback a escena vacia si la ruta previa no es reabrible
                }
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        private static bool IsTempScenePath(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   (path.StartsWith("Temp/", StringComparison.OrdinalIgnoreCase) ||
                    path.StartsWith("Temp\\", StringComparison.OrdinalIgnoreCase));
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

            // Debe conservar Entrance_DoubleDoors con RestaurantExitDoorTrigger, expansiones como habitaciones y WorldBounds propios
            GameObject entrance = FindInScene(mockRestaurantScene, "Entrance_DoubleDoors");
            Assert.IsNotNull(entrance, "02_Restaurant debe conservar Entrance_DoubleDoors.");
            Assert.IsNotNull(entrance.GetComponent<RestaurantExitDoorTrigger>(),
                "Entrance_DoubleDoors debe tener RestaurantExitDoorTrigger.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "ExpansionSign_exp_crops"),
                "02_Restaurant debe conservar ExpansionSign_exp_crops.");
            Assert.IsNull(FindInScene(mockRestaurantScene, PlazaCompositionBuilder.RestaurantPatioRootName),
                "R1C: 02_Restaurant no debe tener patio exterior (Restaurant_Patio_Enclosure eliminado).");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, PlazaCompositionBuilder.RestaurantExpansionRoomsRootName),
                "R1C: 02_Restaurant debe tener las 4 habitaciones interiores de expansión.");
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

                // Save nuevo con currentSceneName = 05_Vicuna -> restaurante por R37
                legacy.currentSceneName = "05_Vicuna";
                legacy.hasExteriorPosition = true;
                legacy.exteriorPosX = 12.5f;
                legacy.exteriorPosY = 18.0f;
                var config = ScriptableObject.CreateInstance<VillaDelChef.Core.CityAccessConfig>();
                try
                {
                    VillaDelChef.Core.CityAccessConfig.SetOverrideForTests(config);
                    config.mode = VillaDelChef.Core.CityAccessMode.Bloqueada;
                    Assert.AreEqual("02_Restaurant", sm.GetTargetGameplayScene());
                    Assert.IsTrue(legacy.hasExteriorPosition);
                    Assert.AreEqual(12.5f, legacy.exteriorPosX);
                    Assert.AreEqual(18f, legacy.exteriorPosY);
                    config.mode = VillaDelChef.Core.CityAccessMode.Abierta;
                    Assert.AreEqual("02_Restaurant", sm.GetTargetGameplayScene());
                }
                finally
                {
                    VillaDelChef.Core.CityAccessConfig.ClearOverrideForTests();
                    Object.DestroyImmediate(config);
                }
            }
            finally
            {
                Object.DestroyImmediate(smGO);
            }
        }

        [Test]
        public void RestaurantInterior_HasNoExteriorRenderersOutsideBuildingAndRooms_AndNoCityPavement()
        {
            GameObject structRoot = CreateRootInScene(mockRestaurantScene, "--- RESTAURANT STRUCTURE & FLOORS ---");
            CreateChild(structRoot, "Floor_Dining");
            CreateChild(structRoot, "Floor_Kitchen");
            CreateChild(structRoot, "Floor_Exterior_Ground");
            CreateChild(structRoot, "Floor_Exterior_Ground (1)");
            CreateChild(structRoot, "Floor_Exterior_Ground (2)");
            CreateChild(structRoot, "Floor_Exterior_Ground (3)");

            // Simular restos de patio R1B que deben ser destruidos definitivamente
            GameObject oldPatio = CreateRootInScene(mockRestaurantScene, PlazaCompositionBuilder.RestaurantPatioRootName);
            CreateChild(oldPatio, "Patio_Maicillo_Ground");
            CreateChild(oldPatio, "Valley_Parronal_North");

            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            CreateChild(extRoot, "Entrance_Cobblestone_Walkway");

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertNoExteriorOrCityRenderersOutsideBuilding(mockRestaurantScene, "sintética");

            // Conservar pisos interiores protegidos (R18)
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "Floor_Dining"), "Floor_Dining (R18) debe permanecer intacto.");
            Assert.IsNotNull(FindInScene(mockRestaurantScene, "Floor_Kitchen"), "Floor_Kitchen (R18) debe permanecer intacto.");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertNoExteriorOrCityRenderersOutsideBuilding(realRest, "02_Restaurant.unity en disco");
            }
        }

        [Test]
        public void RestaurantInterior_CameraIsBlackBackground_FollowsPlayer_AndClampsToBuildingAndUnlockedRooms()
        {
            GameObject camGO = CreateRootInScene(mockRestaurantScene, "Main Camera");
            Camera cam = camGO.AddComponent<Camera>();
            cam.backgroundColor = new Color(0.36f, 0.45f, 0.30f, 1f);
            CameraController2D camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.minBounds = new Vector2(-28f, -23f);
            camCtrl.maxBounds = new Vector2(91f, 61f);
            camCtrl.useCustomBounds = false;

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertInteriorCameraContract(mockRestaurantScene, "sintética");

            // Al desbloquear Room_Huerto, los límites dinámicos deben expandirse hacia el oeste
            GameObject huertoRoomGO = FindInScene(mockRestaurantScene, "Room_Huerto");
            Assert.IsNotNull(huertoRoomGO, "Debe existir Room_Huerto.");
            RestaurantExpansionRoom huertoRoom = huertoRoomGO.GetComponent<RestaurantExpansionRoom>();
            Assert.IsNotNull(huertoRoom, "Room_Huerto debe tener RestaurantExpansionRoom.");
            huertoRoom.ApplyLockState(true, notifyCamera: false);
            camCtrl.RefreshInteriorRoomBounds();
            Assert.AreEqual(PlazaCompositionBuilder.HuertoZoneBounds.xMin, camCtrl.minBounds.x, 0.05f,
                "Al desbloquear Room_Huerto, CameraController2D debe expandir minBounds.x a la habitación.");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertInteriorCameraContract(realRest, "02_Restaurant.unity en disco");
            }
        }

        [Test]
        public void RestaurantInterior_CustomerSpawnAtDoorThreshold_AndExpansionRoomsClosedWithoutPurchase()
        {
            GameObject extRoot = CreateRootInScene(mockRestaurantScene, "--- EXTERIOR & FARMING ---");
            GameObject door = CreateChild(extRoot, "Entrance_DoubleDoors");
            door.transform.position = new Vector3(0f, 4.75f, 0f);

            GameObject cmGO = CreateRootInScene(mockRestaurantScene, "CustomerManager");
            CustomerManager cm = cmGO.AddComponent<CustomerManager>();
            cm.entranceGridPos = new Vector2Int(16, 16);
            cm.exitGridPos = new Vector2Int(16, 16);

            PlazaCompositionBuilder.PolishRestaurantInteriorScene(mockRestaurantScene);

            AssertCustomerSpawnAndClosedRooms(mockRestaurantScene, "sintética");

            if (File.Exists(PlazaCompositionBuilder.RestaurantScenePath))
            {
                Scene realRest = OpenRealSceneSingle(PlazaCompositionBuilder.RestaurantScenePath);
                AssertCustomerSpawnAndClosedRooms(realRest, "02_Restaurant.unity en disco");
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

        private static void AssertNoExteriorOrCityRenderersOutsideBuilding(Scene scene, string label)
        {
            Assert.IsNull(FindInScene(scene, PlazaCompositionBuilder.RestaurantPatioRootName),
                $"[{label}] Restaurant_Patio_Enclosure (R1B) debe haberse eliminado de 02_Restaurant.");
            Assert.IsNull(FindInScene(scene, PlazaCompositionBuilder.RestaurantValleyBackdropRootName),
                $"[{label}] Patio_Outer_Valley_Backdrop (R1B) debe haberse eliminado de 02_Restaurant.");
            Assert.IsNull(FindInScene(scene, PlazaCompositionBuilder.RestaurantPerimeterWallRootName),
                $"[{label}] Patio_Perimeter_Walls (R1B) debe haberse eliminado de 02_Restaurant.");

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
                    if (sr != null && sr.enabled)
                    {
                        if (sr.sprite != null)
                        {
                            string sName = sr.sprite.name;
                            Assert.IsFalse(sName.IndexOf("floor_cement_vicuna", StringComparison.OrdinalIgnoreCase) >= 0,
                                $"[{label}] '{n}' usa pavimento de ciudad floor_cement_vicuna en 02_Restaurant.");
                            Assert.IsFalse(sName.IndexOf("maicillo", StringComparison.OrdinalIgnoreCase) >= 0,
                                $"[{label}] '{n}' usa maicillo exterior en 02_Restaurant.");
                            Assert.IsFalse(sName.IndexOf("parronal", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                           sName.IndexOf("patio_parron", StringComparison.OrdinalIgnoreCase) >= 0,
                                $"[{label}] '{n}' usa parronal exterior en 02_Restaurant.");
                            Assert.IsFalse(sName.IndexOf("decor_arbol_pimiento", StringComparison.OrdinalIgnoreCase) >= 0,
                                $"[{label}] '{n}' usa árbol exterior en 02_Restaurant.");
                        }

                        Vector3 pos = go.transform.position;
                        Assert.IsTrue(
                            PlazaCompositionBuilder.IsPointInsideBuildingOrExpansionRooms(new Vector2(pos.x, pos.y), 1.0f),
                            $"[{label}] SpriteRenderer '{n}' en ({pos.x:F2}, {pos.y:F2}) queda fuera del edificio y sus 4 habitaciones de expansión.");
                    }
                }
            }
        }

        private static void AssertInteriorCameraContract(Scene scene, string label)
        {
            Camera cam = FindComponentInScene<Camera>(scene);
            Assert.IsNotNull(cam, $"[{label}] Debe existir Main Camera en 02_Restaurant.");
            Assert.AreEqual(CameraClearFlags.SolidColor, cam.clearFlags,
                $"[{label}] Main Camera debe usar SolidColor para fondo negro puro.");
            Assert.AreEqual(0f, cam.backgroundColor.r, 0.01f, $"[{label}] Fondo de cámara debe ser negro (R=0).");
            Assert.AreEqual(0f, cam.backgroundColor.g, 0.01f, $"[{label}] Fondo de cámara debe ser negro (G=0).");
            Assert.AreEqual(0f, cam.backgroundColor.b, 0.01f, $"[{label}] Fondo de cámara debe ser negro (B=0).");

            CameraController2D camCtrl = FindComponentInScene<CameraController2D>(scene);
            Assert.IsNotNull(camCtrl, $"[{label}] Main Camera debe tener CameraController2D.");
            Assert.IsTrue(camCtrl.useCustomBounds, $"[{label}] CameraController2D.useCustomBounds debe ser true en 02_Restaurant.");
            Assert.IsTrue(camCtrl.dynamicRoomBounds, $"[{label}] CameraController2D.dynamicRoomBounds debe ser true en 02_Restaurant.");
            Assert.IsTrue(camCtrl.isFollowing, $"[{label}] CameraController2D debe seguir al jugador centrado.");
            Assert.LessOrEqual(camCtrl.defaultZoom, 5.5f, $"[{label}] Zoom por defecto debe ser cercano para legibilidad móvil.");
            Assert.AreEqual(PlazaCompositionBuilder.RestaurantBuildingBounds.xMin, camCtrl.minBounds.x, 0.05f,
                $"[{label}] minBounds.x inicial debe ajustarse al muro oeste del edificio.");
            Assert.AreEqual(PlazaCompositionBuilder.RestaurantBuildingBounds.xMax, camCtrl.maxBounds.x, 0.05f,
                $"[{label}] maxBounds.x inicial debe ajustarse al muro este del edificio.");
            Assert.AreEqual(PlazaCompositionBuilder.RestaurantBuildingBounds.yMin, camCtrl.minBounds.y, 0.05f,
                $"[{label}] minBounds.y inicial debe ajustarse al muro sur del edificio.");
            Assert.AreEqual(PlazaCompositionBuilder.RestaurantBuildingBounds.yMax, camCtrl.maxBounds.y, 0.05f,
                $"[{label}] maxBounds.y inicial debe ajustarse al muro norte del edificio.");
        }

        private static void AssertCustomerSpawnAndClosedRooms(Scene scene, string label)
        {
            CustomerManager cm = FindComponentInScene<CustomerManager>(scene);
            if (cm != null)
            {
                Assert.AreEqual(PlazaCompositionBuilder.CanonicalCustomerEntranceGridPos, cm.entranceGridPos,
                    $"[{label}] CustomerManager.entranceGridPos debe estar en el umbral interior de Entrance_DoubleDoors (16, 15).");
                Assert.AreEqual(PlazaCompositionBuilder.CanonicalCustomerEntranceGridPos, cm.exitGridPos,
                    $"[{label}] CustomerManager.exitGridPos debe estar en el umbral interior de Entrance_DoubleDoors (16, 15).");
            }

            string[] expectedRooms = { "Room_Huerto", "Room_Terraza", "Room_Taller", "Room_Mercado" };
            for (int i = 0; i < expectedRooms.Length; i++)
            {
                GameObject roomGO = FindInScene(scene, expectedRooms[i]);
                Assert.IsNotNull(roomGO, $"[{label}] Debe existir la habitación de expansión '{expectedRooms[i]}'.");
                RestaurantExpansionRoom room = roomGO.GetComponent<RestaurantExpansionRoom>();
                Assert.IsNotNull(room, $"[{label}] '{expectedRooms[i]}' debe tener componente RestaurantExpansionRoom.");
                Assert.IsFalse(room.IsUnlocked, $"[{label}] '{expectedRooms[i]}' debe iniciar bloqueada sin compra.");
                Assert.IsNotNull(room.lockedDoorBlocker, $"[{label}] '{expectedRooms[i]}' debe tener bloqueador de muro sellado.");
                Assert.IsTrue(room.lockedDoorBlocker.activeSelf, $"[{label}] Bloqueador de '{expectedRooms[i]}' debe estar activo sin compra.");
                Assert.IsNotNull(room.openDoorVisual, $"[{label}] '{expectedRooms[i]}' debe tener referencia a puerta interior abierta.");
                Assert.IsFalse(room.openDoorVisual.activeSelf, $"[{label}] Puerta interior abierta de '{expectedRooms[i]}' debe estar oculta sin compra.");
                Assert.IsNotNull(room.openDoorTrigger, $"[{label}] '{expectedRooms[i]}' debe tener trigger de puerta interior.");
                Assert.IsFalse(room.openDoorTrigger.enabled, $"[{label}] Trigger de puerta de '{expectedRooms[i]}' debe estar deshabilitado sin compra.");
            }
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
                Assert.IsNotNull(field, "SaveManager.currentSaveData not found");
                field.SetValue(this, data);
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
