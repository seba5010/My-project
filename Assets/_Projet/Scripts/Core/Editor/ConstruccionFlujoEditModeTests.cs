#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_CONSTRUCCION")]
    public sealed class ConstruccionFlujoEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private SaveManager previousSaveInstance;
        private GridManager previousGridInstance;
        private BuildManager previousBuildInstance;
        private EconomyManager previousEconomyInstance;
        private CustomerManager previousCustomerManager;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        private FurnitureSO table2x2SO;
        private FurnitureSO table1x1SO;
        private FurnitureSO table3x2SO;
        private FurnitureSO chairSO;
        private FurnitureSO kitchenStationSO;
        private FurnitureSO floorSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;
            previousCustomerManager = CustomerManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", null);
            KitchenRunContinuity.Clear();

            var saveGo = Track(new GameObject("QA_Const_MockSave"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("QA_Const_Grid"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            var econGo = Track(new GameObject("QA_Const_Economy"));
            economy = econGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField);
            coinsField.SetValue(economy, 50000);

            var buildGo = Track(new GameObject("QA_Const_Build"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            table2x2SO = CreateTestFurnitureSO("table_qa_2x2", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 200, 100, 4);
            table1x1SO = CreateTestFurnitureSO("table_qa_1x1", 1, 1, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 120, 60, 2);
            table3x2SO = CreateTestFurnitureSO("table_qa_3x2", 3, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 350, 175, 6);
            chairSO = CreateTestFurnitureSO("chair_qa", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining }, 50, 25, 1);
            kitchenStationSO = CreateTestFurnitureSO("station_freidora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen }, 300, 150, 1);
            floorSO = CreateTestFurnitureSO("floor_qa", 1, 1, FurnitureCategory.Piso, new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, 20, 10, 1);
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                var snapshot = new List<GridObject>(build.activeFurniture);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    if (snapshot[i] != null) Track(snapshot[i].gameObject);
                }
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerManager);
        }

        [Test]
        public void CannotPlaceFurniture_OnOccupiedCell_Customer_Door_KitchenCorridor_OrSealedExpansion()
        {
            // 1. Mueble encima de otro
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(10, 10)));
            Assert.IsFalse(PlaceAt(chairSO, new Vector2Int(10, 10)), "No debe colocarse un mueble encima de otro.");

            // 2. Corredor central de la cocina (y = 2, 3, 4 - regla R15)
            for (int y = BuildManager.KitchenCorridorMinY; y <= BuildManager.KitchenCorridorMaxY; y++)
            {
                Assert.IsFalse(PlaceAt(kitchenStationSO, new Vector2Int(11, y)),
                    $"No debe colocarse mobiliario en el corredor central de cocina y={y}.");
            }

            // 3. Puerta interior (13,7) y entrada principal (15,15)
            Assert.IsFalse(PlaceAt(chairSO, new Vector2Int(13, 7)), "No debe bloquearse la puerta interior.");
            Assert.IsFalse(PlaceAt(chairSO, new Vector2Int(15, 15)), "No debe bloquearse la entrada principal.");

            // 4. Sala de expansión sellada
            RectInt sealedRoom = new RectInt(8, 12, 4, 3);
            grid.LockZoneArea(sealedRoom, ZoneType.Dining);
            Assert.IsFalse(PlaceAt(chairSO, new Vector2Int(9, 13)),
                "No debe permitirse colocar muebles en una sala de expansión sellada.");

            // 5. Encima de un cliente (sentado o en celda del comedor)
            var custGo = Track(new GameObject("QA_Customer"));
            var customer = custGo.AddComponent<CustomerController>();
            custGo.transform.position = grid.GridToWorld(new Vector2Int(18, 10));
            Assert.IsFalse(PlaceAt(chairSO, new Vector2Int(18, 10)),
                "No debe colocarse un mueble encima de un cliente activo.");
        }

        [Test]
        public void SeatedCustomer_BlocksMovingAndSellingTableOrChair()
        {
            Assert.IsTrue(PlaceAt(table2x2SO, new Vector2Int(10, 10)));
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(9, 10)));

            var table = grid.GetCell(10, 10).occupyingObject as Table;
            var chair = grid.GetCell(9, 10).occupyingObject as Chair;
            Assert.IsNotNull(table);
            Assert.IsNotNull(chair);
            Assert.AreSame(table, chair.attachedTable);

            chair.SetOccupied(true);
            Assert.IsTrue(table.BlocksBuilding);

            build.StartMovingObject(table);
            Assert.IsNull(build.MovingObject, "No debe permitir mover una mesa con cliente sentado.");

            build.StartMovingObject(chair);
            Assert.IsNull(build.MovingObject, "No debe permitir mover una silla ocupada.");

            Assert.IsFalse(build.SellObject(table), "No debe permitir vender una mesa ocupada.");
            Assert.IsFalse(build.SellObject(chair), "No debe permitir vender una silla ocupada.");
        }

        [Test]
        public void SellFurniture_RefundsOnce_UnlinksChairs_AndClearsMovingState()
        {
            int startCoins = economy.Coins;
            Assert.IsTrue(PlaceAt(table2x2SO, new Vector2Int(10, 10)));
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(9, 10)));
            Assert.AreEqual(startCoins - 200 - 50, economy.Coins);

            var table = grid.GetCell(10, 10).occupyingObject as Table;
            var chair = grid.GetCell(9, 10).occupyingObject as Chair;
            Assert.IsNotNull(table);
            Assert.IsNotNull(chair);
            Assert.AreSame(table, chair.attachedTable);

            build.StartMovingObject(table);
            Assert.AreSame(table, build.MovingObject);

            // Vender directamente mientras estaba en movimiento debe reembolsar una sola vez y limpiar el estado
            Assert.IsTrue(build.SellObject(table));
            Assert.IsFalse(build.SellObject(table), "No debe permitir vender el mismo mueble dos veces.");
            Assert.AreEqual(startCoins - 200 - 50 + 100, economy.Coins, "El reembolso debe aplicarse una sola vez.");
            Assert.IsNull(build.MovingObject, "Debe limpiar movingObject al vender.");
            Assert.IsNull(chair.attachedTable, "La silla debe quedar desvinculada al retirar la mesa.");
        }

        [Test]
        public void RotateWithApplyRotationVisuals_DoesNotRotateTransform_AndPersistsAcrossSaveRestore()
        {
            Assert.IsTrue(PlaceAt(kitchenStationSO, new Vector2Int(10, 5), rotationSteps: 1));
            var station = grid.GetCell(10, 5).occupyingObject;
            Assert.IsNotNull(station);
            Assert.AreEqual(90, station.rotationDegrees);
            Assert.AreEqual(Quaternion.identity, station.transform.rotation,
                "ApplyRotationVisuals no debe rotar el Transform en Z.");

            var save = new SaveData { coins = economy.Coins, hasStartedGame = true };
            FieldInfo initField = typeof(BuildManager).GetField("furnitureLayoutInitialized", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(initField);
            initField.SetValue(build, true);

            build.PopulateSaveData(save);
            Assert.IsTrue(save.hasSavedFurnitureLayout);
            Assert.AreEqual(1, save.placedFurniture.Count);
            Assert.AreEqual(90, save.placedFurniture[0].rotationDegrees);

            build.RestoreFromSave(save);
            var restored = grid.GetCell(10, 5).occupyingObject;
            Assert.IsNotNull(restored);
            Assert.AreEqual(90, restored.rotationDegrees, "La rotación del mueble debe conservarse tras recargar.");
            Assert.AreEqual(Quaternion.identity, restored.transform.rotation,
                "El Transform debe mantenerse sin rotación al recargar.");
        }

        [Test]
        public void TableCapacity_MatchesFootprintRules_FromSection46()
        {
            Assert.IsTrue(PlaceAt(table1x1SO, new Vector2Int(10, 10)));
            var t1 = grid.GetCell(10, 10).occupyingObject as Table;
            Assert.AreEqual(2, t1.Capacity, "Mesa 1x1 admite hasta 2 comensales.");

            Assert.IsTrue(PlaceAt(table2x2SO, new Vector2Int(14, 10)));
            var t2 = grid.GetCell(14, 10).occupyingObject as Table;
            Assert.AreEqual(4, t2.Capacity, "Mesa 2x2 admite hasta 4 comensales.");

            Assert.IsTrue(PlaceAt(table3x2SO, new Vector2Int(19, 10)));
            var t3 = grid.GetCell(19, 10).occupyingObject as Table;
            Assert.AreEqual(6, t3.Capacity, "Mesa 3x2 admite hasta 6 comensales.");
        }

        private bool PlaceAt(FurnitureSO so, Vector2Int cell, int rotationSteps = 0)
        {
            build.SelectFurnitureToBuild(so);
            for (int i = 0; i < rotationSteps; i++) build.RotateSelection();
            build.UpdateHoverPosition(grid.GridToWorld(cell));
            bool placed = build.TryPlaceObject();
            if (!placed) build.CancelSelection();
            return placed;
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int width, int height, FurnitureCategory category,
            List<ZoneType> zones, int cost, int sellPrice, int maxCapacity)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = width;
            so.sizeY = height;
            so.category = category;
            so.allowedZones = zones;
            so.cost = cost;
            so.sellPrice = sellPrice;
            so.unlockLevel = 1;
            so.maxDinersCapacity = maxCapacity;
            so.useKitchenModules = false;
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var sp = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
            Track(tex);
            Track(sp);
            so.shopIcon = sp;
            so.spriteFront = sp;
            so.spriteBack = sp;
            so.spriteSideRight = sp;
            Track(so);
            return so;
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo mi = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (mi != null) mi.Invoke(mb, null);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return fi != null ? fi.GetValue(null) as T : null;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propName, object value)
        {
            FieldInfo fi = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (fi != null) fi.SetValue(null, value);
        }
    }
}
#endif
