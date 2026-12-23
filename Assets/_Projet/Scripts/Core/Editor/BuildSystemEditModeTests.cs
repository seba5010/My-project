#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_BUILD_001")]
    public sealed class FurnitureRecoveryEditModeTests
    {
        private BuildManager build;
        private SaveManager previousSaveManager;
        private SaveManagerMock counterSaveManager;
        private object previousGridManagerInstance;
        private object previousBuildManagerInstance;
        private object previousEconomyManagerInstance;

        [SetUp]
        public void SetUp()
        {
            FieldInfo gridInstanceField = typeof(GridManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(gridInstanceField, "GridManager.<Instance>k__BackingField field not found");
            previousGridManagerInstance = gridInstanceField.GetValue(null);

            FieldInfo buildInstanceField = typeof(BuildManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(buildInstanceField, "BuildManager.<Instance>k__BackingField field not found");
            previousBuildManagerInstance = buildInstanceField.GetValue(null);

            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            previousEconomyManagerInstance = economyInstanceField.GetValue(null);

            build = new GameObject("RecoveryTest_Manager").AddComponent<BuildManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (counterSaveManager != null)
            {
                typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                    .SetValue(null, previousSaveManager);
            }
            KitchenRunContinuity.Clear();
            foreach (var item in build.activeFurniture.ToArray())
                if (item != null) Object.DestroyImmediate(item.gameObject);
            Object.DestroyImmediate(build.gameObject);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void SavedLayout_ReplacingCounterKeepsCarriedDishExactlyOnce(int alreadyServed)
        {
            var save = new SaveData { hasSavedFurnitureLayout = true };
            // Aislar MarkDirty incluso si el runner tiene 00_Boot en PlayMode.
            previousSaveManager = SaveManager.ExistingInstance;
            var mock = new GameObject("RecoveryTest_Save");
            mock.SetActive(false); // Evitar Awake de SaveManager y la carga desde disco.
            mock.transform.SetParent(build.transform);
            counterSaveManager = mock.AddComponent<SaveManagerMock>();
            counterSaveManager.Initialize(save);
            save.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "counter_delivery", instanceID = "dispatch", gridX = 20, gridY = 1
            });
            const string recipe = "rec_completo_italiano";
            if (alreadyServed > 0)
                save.deliveryCounterDishes.Add(new ReadyDishSaveEntry { recipeID = recipe });
            save.kitchenCarriedDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = recipe, kitchenMasteryCredited = true
            });
            var original = new GameObject("SceneCounter").AddComponent<DeliveryCounter>();
            build.activeFurniture.Add(original);
            original.RestoreFromSave(save);
            Assert.AreEqual(alreadyServed + 1, original.readyDishes.Count);

            build.RestoreFromSave(save);
            // En PlayMode Destroy se completa al final del frame. En edición es inmediato.
            if (Application.isPlaying && original != null)
                Assert.IsFalse(original.gameObject.activeSelf, "El mostrador anterior sigue activo.");
            else
                Assert.IsTrue(original == null, "El mostrador anterior debe destruirse en EditMode.");
            var replacement = build.activeFurniture.OfType<DeliveryCounter>().Single();
            Assert.AreNotSame(original, replacement);
            Assert.IsTrue(replacement.gameObject.activeInHierarchy);
            Assert.AreEqual("dispatch", replacement.instanceID);
            Assert.AreEqual(alreadyServed + 1, replacement.readyDishes.Count);
            // Start vuelve a pedir la restauración. La segunda llamada debe ser inocua.
            replacement.RestoreFromSave(save);
            Assert.AreEqual(alreadyServed + 1, replacement.readyDishes.Count);
            Assert.IsTrue(replacement.readyDishes.Last().kitchenMasteryCredited);
            replacement.EnsureCanonicalTrayVisual();
            Assert.AreEqual(3, replacement.dishSlots.Count);
            Assert.AreSame(replacement.dishSlots[0], replacement.readyDishes[0].transform.parent);
            var module = replacement.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
            var tray = replacement.transform.Find("ServingVisuals/BandejaDespacho").GetComponent<SpriteRenderer>();
            var plate = replacement.transform.Find("ServingVisuals/PlatoLoza_bandeja_1").GetComponent<SpriteRenderer>();
            Assert.IsTrue(plate.gameObject.activeSelf);
            Assert.Less(module.sortingOrder, tray.sortingOrder);
            Assert.Less(tray.sortingOrder, plate.sortingOrder);
            Assert.Less(plate.sortingOrder, replacement.readyDishes[0].dishRenderer.sortingOrder);
            Assert.IsEmpty(save.kitchenCarriedDishes);
            replacement.PopulateSaveData(save);
            Assert.AreEqual(alreadyServed + 1, save.deliveryCounterDishes.Count);
            Assert.AreEqual(1, save.deliveryCounterDishes.Count(d => d.kitchenMasteryCredited));
            Assert.AreEqual(recipe, save.deliveryCounterDishes.Last().recipeID);
            Assert.AreEqual(alreadyServed, save.deliveryCounterDishes.Last().slotIndex);
        }

        [Test]
        public void PartialSnapshot_SkipsUnknownAndSavesRemainingLayout()
        {
            var save = new SaveData { hasSavedFurnitureLayout = true };
            save.placedFurniture = new List<PlacedFurnitureData>
            {
                new PlacedFurnitureData { furnitureID = "table_wood", instanceID = "known", gridX = 10, gridY = 10 },
                new PlacedFurnitureData { furnitureID = "missing_test_asset", gridX = 6, gridY = 7 },
                new PlacedFurnitureData { furnitureID = "table_wood", instanceID = "second", gridX = 14, gridY = 10 }
            };
            LogAssert.Expect(LogType.Warning, "[BuildManager] Muebles desconocidos omitidos: missing_test_asset@6,7");
            build.RestoreFromSave(save);
            Assert.IsTrue(build.FurnitureLayoutInitialized);
            Assert.AreEqual(2, build.activeFurniture.Count);
            build.PopulateSaveData(save);
            CollectionAssert.AreEquivalent(new[] { "known", "second" }, save.placedFurniture.Select(f => f.instanceID));
            Assert.AreEqual(14, save.placedFurniture.Single(f => f.instanceID == "second").gridX);
        }

        [Test]
        public void UnknownOnlySnapshot_KeepsSceneAndUnblocksService()
        {
            var table = build.CreateFunctionalFurniture(Resources.Load<FurnitureSO>("Furniture/table_wood"));
            build.activeFurniture.Add(table);
            table.instanceID = "scene-table";
            table.Setup(Resources.Load<FurnitureSO>("Furniture/table_wood"), new Vector2Int(10, 10));
            var save = new SaveData { hasSavedFurnitureLayout = true };
            save.placedFurniture.Add(new PlacedFurnitureData { furnitureID = "missing_test_asset", gridX = 6, gridY = 7 });
            LogAssert.Expect(LogType.Warning, "[BuildManager] Muebles desconocidos omitidos: missing_test_asset@6,7");
            build.RestoreFromSave(save);
            Assert.IsTrue(build.FurnitureLayoutInitialized);
            Assert.IsTrue(build.activeFurniture.Contains(table));
            build.PopulateSaveData(save);
            Assert.IsTrue(save.placedFurniture.Any(f => f.instanceID == "scene-table"));
        }
    }

    [Category("VDC_BUILD_001")]
    public sealed class BuildSystemEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private GridManager grid;
        private BuildManager build;
        private FurnitureSO tableSO;
        private FurnitureSO chairSO;
        private FurnitureSO stoveSO;
        private EconomyManager economy;
        private object previousGridManagerInstance;
        private object previousBuildManagerInstance;
        private object previousEconomyManagerInstance;

        [SetUp]
        public void SetUp()
        {
            previousGridManagerInstance = typeof(GridManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            previousBuildManagerInstance = typeof(BuildManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            previousEconomyManagerInstance = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            // Create GridManager
            grid = Track(new GameObject("BuildTest_Grid")).AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            // Create EconomyManager (no DontDestroyOnLoad)
            economy = Track(new GameObject("BuildTest_Economy")).AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(economy, 10000);

            // Mock SaveManager.Instance to avoid DontDestroyOnLoad in EditMode
            var mockSaveManager = new GameObject("MockSaveManager");
            var saveManagerComponent = mockSaveManager.AddComponent<SaveManagerMock>();
            saveManagerComponent.Initialize(new SaveData { coins = 10000, hasStartedGame = true });
            Track(mockSaveManager);

            // Create BuildManager
            build = Track(new GameObject("BuildTest_Manager")).AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            // Create test furniture
            tableSO = CreateTestFurnitureSO("table_wood", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining });
            chairSO = CreateTestFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });
            stoveSO = CreateTestFurnitureSO("stove_01", 2, 2, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();
            
            // Clean up static instances
            FieldInfo saveInstanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(saveInstanceField, "SaveManager._instance field not found");
            saveInstanceField.SetValue(null, null);

            FieldInfo gridInstanceField = typeof(GridManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(gridInstanceField, "GridManager.<Instance>k__BackingField field not found");
            gridInstanceField.SetValue(null, previousGridManagerInstance);

            FieldInfo buildInstanceField = typeof(BuildManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(buildInstanceField, "BuildManager.<Instance>k__BackingField field not found");
            buildInstanceField.SetValue(null, previousBuildManagerInstance);

            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            economyInstanceField.SetValue(null, previousEconomyManagerInstance);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory cat, List<ZoneType> zones)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = cat;
            so.allowedZones = zones;
            so.cost = 100;
            so.sellPrice = 50;
            so.shopIcon = CreateTestSprite();
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        private Sprite CreateTestSprite()
        {
            var tex = new Texture2D(16, 16);
            tex.hideFlags = HideFlags.DontSave;
            return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        // VDC-BUILD-001: Colocar mueble en grid válido
        [Test]
        public void Catalog_CardLabelsMeetMinimumSize()
        {
            var root = Track(new GameObject("Catalog", typeof(RectTransform)));
            root.SetActive(false);
            var ui = root.AddComponent<VillaDelChef.UI.BuildUI>();
            ui.itemsContainer = root.transform;
            ui.catalogItems.Add(tableSO);
            ui.PopulateCatalog();
            Assert.Greater(root.transform.childCount, 0);
            foreach (Transform card in root.transform)
                foreach (var label in new[] { "NameText", "PriceText" })
                    Assert.GreaterOrEqual(card.Find(label).GetComponent<UnityEngine.UI.Text>().fontSize, 14, label);
        }

        [Test]
        public void CancelMove_RestoresWorktopSlot()
        {
            var surface = Track(new GameObject("Surface")).AddComponent<KitchenWorkSurface>();
            surface.furnitureData = CreateTestFurnitureSO("kitchen_worktop", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            surface.furnitureData.workSurfaceSlots = 2;
            surface.playerMovable = true;
            surface.gridPosition = new Vector2Int(10, 5);
            var item = Track(new GameObject("Toaster")).AddComponent<GridObject>();
            item.furnitureData = CreateTestFurnitureSO("station_tostadora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            item.furnitureData.requiresWorkSurface = true;
            build.activeFurniture.Add(surface);
            build.activeFurniture.Add(item);
            Assert.IsTrue(surface.Mount(item, 1));
            build.StartMovingObject(surface);
            Assert.IsTrue(item.AwaitingSurface);
            build.CancelSelection();
            Assert.AreSame(surface, item.SurfaceHost);
            Assert.AreEqual(1, item.SurfaceSlot);
            Assert.IsFalse(item.AwaitingSurface);
        }

        [Test]
        public void T1_PlaceFurniture_ValidGridPosition_RegistersFootprintAndReturnsTrue()
        {
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));

            bool placed = build.TryPlaceObject();

            Assert.IsTrue(placed);
            Assert.IsNotNull(build.activeFurniture.Find(f => f.furnitureData == tableSO));
            GridObject placedObj = build.activeFurniture.Find(f => f.furnitureData == tableSO);
            Assert.AreEqual(new Vector2Int(10, 10), placedObj.gridPosition);
            Assert.AreSame(placedObj, grid.GetCell(10, 10).occupyingObject);
            Assert.AreSame(placedObj, grid.GetCell(11, 10).occupyingObject);
            Assert.AreSame(placedObj, grid.GetCell(10, 11).occupyingObject);
            Assert.AreSame(placedObj, grid.GetCell(11, 11).occupyingObject);
            Assert.IsFalse(grid.GetCell(10, 10).isWalkable);
        }

        // VDC-BUILD-001: Colocar mueble en zona incorrecta falla
        [Test]
        public void T2_PlaceFurniture_InvalidZone_ReturnsFalse()
        {
            build.SelectFurnitureToBuild(stoveSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));

            bool placed = build.TryPlaceObject();

            Assert.IsFalse(placed);
            Assert.IsNull(build.activeFurniture.Find(f => f.furnitureData == stoveSO));
        }

        // VDC-BUILD-001: Rotar 4 orientaciones
        [Test]
        public void T3_RotateSelection_FourOrientations_UpdatesGhostVisuals()
        {
            build.SelectFurnitureToBuild(tableSO);
            int initialRot = build.currentRotation;

            for (int i = 0; i < 4; i++)
            {
                build.RotateSelection();
                Assert.AreEqual((initialRot + 90 * (i + 1)) % 360, build.currentRotation);
                Assert.IsNotNull(build.ghostPreviewInstance);
            }
        }

        // VDC-BUILD-001: Mover mueble existente
        [Test]
        public void T4_MoveExistingObject_PreservesFootprint()
        {
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            GridObject placed = build.activeFurniture[0];
            Vector2Int originalPos = placed.gridPosition;

            build.StartMovingObject(placed);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            Assert.AreEqual(new Vector2Int(14, 10), placed.gridPosition);
            Assert.IsNull(grid.GetCell(originalPos.x, originalPos.y).occupyingObject);
        }

        // VDC-BUILD-001: Cancelar movimiento restaura posición
        [Test]
        public void T5_CancelMove_RestoresOriginalPosition()
        {
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            GridObject placed = build.activeFurniture[0];
            Vector2Int originalPos = placed.gridPosition;

            build.StartMovingObject(placed);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 10)));
            build.CancelSelection();

            Assert.AreEqual(originalPos, placed.gridPosition);
            Assert.AreSame(placed, grid.GetCell(originalPos.x, originalPos.y).occupyingObject);
        }

        // VDC-BUILD-001: Vender mueble libera celdas y devuelve monedas
        [Test]
        public void T6_SellFurniture_RefundsCoinsAndReleasesCells()
        {
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            GridObject placed = build.activeFurniture[0];
            Vector2Int placedPosition = placed.gridPosition;
            int coinsBefore = economy.Coins;
            int sellPrice = placed.furnitureData.sellPrice;

            build.SellObject(placed);

            Assert.AreEqual(coinsBefore + sellPrice, economy.Coins);
            Assert.IsFalse(build.activeFurniture.Contains(placed));
            Assert.IsNull(grid.GetCell(placedPosition.x, placedPosition.y).occupyingObject);
        }

        // VDC-BUILD-001: Restaurar desde save reconstruye muebles
        [Test]
        public void T7_RestoreFromSave_ReconstructsFurniture()
        {
            SaveData snapshot = new SaveData
            {
                hasSavedFurnitureLayout = true,
                placedFurniture = new List<PlacedFurnitureData>
                {
                    new PlacedFurnitureData
                    {
                        furnitureID = "table_wood",
                        gridX = 10,
                        gridY = 10,
                        rotationDegrees = 90,
                        instanceID = "build-test-table"
                    }
                }
            };

            build.RestoreFromSave(snapshot);

            GridObject restored = build.activeFurniture.Single(item => item.instanceID == "build-test-table");
            Assert.AreEqual(new Vector2Int(10, 10), restored.gridPosition);
            Assert.AreEqual(90, restored.rotationDegrees);
            Assert.AreSame(restored, grid.GetCell(10, 10).occupyingObject);
        }

        [Test]
        public void ExplicitEmptySnapshot_ClearsSceneOnInitialization()
        {
            var save = SaveManager.Instance.CurrentSave;
            save.hasSavedFurnitureLayout = true;
            save.placedFurniture = new List<PlacedFurnitureData>();
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            build.InitializeFurnitureLayout();
            Assert.IsTrue(build.FurnitureLayoutInitialized);
            Assert.IsEmpty(build.activeFurniture);
            build.PopulateSaveData(save);
            Assert.IsEmpty(save.placedFurniture);
        }

        // VDC-BUILD-001: Prevenir superposición
        [Test]
        public void T8_OverlapPrevention_SecondPlacementFails()
        {
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            bool placed = build.TryPlaceObject();

            Assert.IsFalse(placed);
        }

        // VDC-BUILD-001: Mesón con aparato montado no se puede vender
        [Test]
        public void T9_CountertopWithMountedAppliance_BlocksSale()
        {
            var counterSO = CreateTestFurnitureSO("kitchen_worktop", 2, 2, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            counterSO.workSurfaceSlots = 2;
            counterSO.useKitchenModules = true;
            build.SelectFurnitureToBuild(counterSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 5)));
            Assert.IsTrue(build.TryPlaceObject());
            KitchenWorkSurface counter = build.activeFurniture.Find(f => f.furnitureData == counterSO) as KitchenWorkSurface;

            var applianceSO = CreateTestFurnitureSO("station_tostadora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            applianceSO.requiresWorkSurface = true;
            applianceSO.useKitchenModules = true;
            build.SelectFurnitureToBuild(applianceSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 5)));
            Assert.IsTrue(build.TryPlaceObject());

            Assert.IsNotNull(counter);
            Assert.IsTrue(counter.HasMounted);
            Assert.IsTrue(build.activeFurniture.Count >= 2);

            build.SellObject(counter);

            Assert.IsTrue(build.activeFurniture.Contains(counter));
        }

        [Test]
        public void T10_SanitizeSnapshot_DuplicateTableIdentityRestoresOnlyOnce()
        {
            var first = new PlacedFurnitureData
            {
                furnitureID = "table_wood",
                gridX = 10,
                gridY = 8,
                instanceID = "same-table-instance"
            };
            var duplicate = new PlacedFurnitureData
            {
                furnitureID = "table_wood",
                gridX = 18,
                gridY = 8,
                instanceID = "same-table-instance"
            };

            List<PlacedFurnitureData> sanitized = BuildManager.SanitizeFurnitureSnapshot(
                new[] { first, duplicate });

            Assert.AreEqual(1, sanitized.Count);
            Assert.AreSame(first, sanitized[0]);
        }

        [Test]
        public void T11_SanitizeLegacySnapshot_DuplicateTableCellRestoresOnlyOnce()
        {
            var first = new PlacedFurnitureData
            {
                furnitureID = "table_wood",
                gridX = 10,
                gridY = 8,
                rotationDegrees = 0
            };
            var duplicate = new PlacedFurnitureData
            {
                furnitureID = "table_wood",
                gridX = 10,
                gridY = 8,
                rotationDegrees = 0
            };

            List<PlacedFurnitureData> sanitized = BuildManager.SanitizeFurnitureSnapshot(
                new[] { first, duplicate });

            Assert.AreEqual(1, sanitized.Count);
        }
    }
}
#endif
