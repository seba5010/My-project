#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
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

        [SetUp]
        public void SetUp()
        {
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
            typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
            typeof(GridManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
            typeof(BuildManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
            typeof(EconomyManager).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            var m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m != null) m.Invoke(mb, null);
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
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 4)));
            Assert.IsTrue(build.TryPlaceObject());
            KitchenWorkSurface counter = build.activeFurniture.Find(f => f.furnitureData == counterSO) as KitchenWorkSurface;

            var applianceSO = CreateTestFurnitureSO("station_tostadora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            applianceSO.requiresWorkSurface = true;
            applianceSO.useKitchenModules = true;
            build.SelectFurnitureToBuild(applianceSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 4)));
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
