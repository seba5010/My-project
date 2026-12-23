#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_MESAS_COMEDOR: verifica capacidad por tamaño, vinculación mesa-silla sin exceder
    /// capacidad, orientación sin rotación en Z (AGENTS.md 4.7), bloqueo de mover/vender/guardar
    /// con clientes o pedidos abiertos, ciclo sucio/limpieza, re-vinculación al recargar partida
    /// y las 4 mesas iniciales humildes (table_wood).
    /// </summary>
    [TestFixture]
    [Category("QA_MESAS_COMEDOR")]
    public sealed class QaMesasComedorEditModeTests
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
        private DeliveryCounter previousDeliveryCounter;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        private FurnitureSO tableWoodSO;
        private FurnitureSO chairWoodSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;
            previousCustomerManager = CustomerManager.Instance;
            previousDeliveryCounter = DeliveryCounter.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", null);
            SetStaticPropertyBacking(typeof(DeliveryCounter), "Instance", null);
            KitchenRunContinuity.Clear();

            GameObject saveGo = Track(new GameObject("QaMesas_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            GameObject gridGo = Track(new GameObject("QaMesas_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            GameObject economyGo = Track(new GameObject("QaMesas_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            GameObject buildGo = Track(new GameObject("QaMesas_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            tableWoodSO = CreateFurnitureSO("table_wood", 2, 2, 4, FurnitureCategory.Mesa);
            chairWoodSO = CreateFurnitureSO("chair_wood", 1, 1, 0, FurnitureCategory.Silla);
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                List<GridObject> snapshot = new List<GridObject>(build.activeFurniture);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    GridObject obj = snapshot[i];
                    if (obj != null) Track(obj.gameObject);
                }
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                Object obj = createdObjects[i];
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            createdObjects.Clear();
            KitchenRunContinuity.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerManager);
            SetStaticPropertyBacking(typeof(DeliveryCounter), "Instance", previousDeliveryCounter);
        }

        [Test]
        public void Capacity_FollowsTableSizeAndMaxDinersCapacity()
        {
            FurnitureSO bistro1 = CreateFurnitureSO("test_bistro_1", 1, 1, 1, FurnitureCategory.Mesa);
            FurnitureSO bistro2 = CreateFurnitureSO("test_bistro_2", 1, 1, 6, FurnitureCategory.Mesa);
            FurnitureSO banquet3x2 = CreateFurnitureSO("test_banquet_3x2", 3, 2, 6, FurnitureCategory.Mesa);
            FurnitureSO banquet4x2 = CreateFurnitureSO("test_banquet_4x2", 4, 2, 8, FurnitureCategory.Mesa);

            Table t1 = CreateTable(bistro1, new Vector2Int(9, 8));
            Table t2 = CreateTable(bistro2, new Vector2Int(11, 8));
            Table t2x2 = CreateTable(tableWoodSO, new Vector2Int(13, 8));
            Table t3x2 = CreateTable(banquet3x2, new Vector2Int(16, 8));
            Table t4x2 = CreateTable(banquet4x2, new Vector2Int(10, 12));

            Assert.AreEqual(1, t1.Capacity);
            Assert.AreEqual(2, t2.Capacity);
            Assert.AreEqual(4, t2x2.Capacity);
            Assert.AreEqual(6, t3x2.Capacity);
            Assert.AreEqual(8, t4x2.Capacity);
        }

        [Test]
        public void AutoDetectAdjacentChairs_NeverExceedsTableCapacity()
        {
            Table table = CreateTable(tableWoodSO, new Vector2Int(11, 9));

            List<Chair> spawned = new List<Chair>
            {
                CreateChair(chairWoodSO, new Vector2Int(10, 9)),
                CreateChair(chairWoodSO, new Vector2Int(10, 10)),
                CreateChair(chairWoodSO, new Vector2Int(11, 8)),
                CreateChair(chairWoodSO, new Vector2Int(12, 8)),
                CreateChair(chairWoodSO, new Vector2Int(13, 9)),
                CreateChair(chairWoodSO, new Vector2Int(11, 11))
            };

            table.AutoDetectAdjacentChairs();

            Assert.AreEqual(4, table.chairs.Count);
            int linkedCount = 0;
            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i].attachedTable == table) linkedCount++;
                else Assert.IsNull(spawned[i].attachedTable);
            }
            Assert.AreEqual(4, linkedCount);
        }

        [Test]
        public void ChairFacing_NeverRotatesTransformZ()
        {
            Table table = CreateTable(tableWoodSO, new Vector2Int(11, 9));

            Chair south = CreateChair(chairWoodSO, new Vector2Int(11, 8));
            Chair north = CreateChair(chairWoodSO, new Vector2Int(11, 11));
            Chair west = CreateChair(chairWoodSO, new Vector2Int(10, 9));
            Chair east = CreateChair(chairWoodSO, new Vector2Int(13, 9));

            table.AutoDetectAdjacentChairs();

            Assert.AreEqual(180, south.rotationDegrees);
            Assert.AreEqual(0, north.rotationDegrees);
            Assert.AreEqual(90, west.rotationDegrees);
            Assert.AreEqual(270, east.rotationDegrees);

            Chair[] all = { south, north, west, east };
            for (int i = 0; i < all.Length; i++)
            {
                Assert.AreEqual(Quaternion.identity, all[i].transform.rotation);
                all[i].Rotate();
                Assert.AreEqual(Quaternion.identity, all[i].transform.rotation);
            }
        }

        [Test]
        public void BuildManager_BlocksOccupiedOrOpenOrderTable_AndReleasesChairsCleanly()
        {
            Table table = CreateTable(tableWoodSO, new Vector2Int(11, 9));
            Chair chair = CreateChair(chairWoodSO, new Vector2Int(10, 9));
            table.AutoDetectAdjacentChairs();
            Assert.AreEqual(table, chair.attachedTable);

            // Cliente sentado / silla ocupada bloquea mover, vender y guardar.
            chair.SetOccupied(true);
            table.tableState = TableState.Occupied;
            Assert.IsTrue(table.BlocksBuilding);

            build.StartMovingObject(table);
            Assert.IsFalse(build.IsMovingExistingObject);
            Assert.IsFalse(build.SellObject(table));
            Assert.IsFalse(build.StoreObject(table));
            Assert.IsFalse(build.SellObject(chair));
            Assert.IsFalse(build.StoreObject(chair));

            // Pedido abierto en mesa también bloquea incluso si la silla se desocupa.
            chair.SetOccupied(false);
            table.tableState = TableState.Available;
            table.pendingDinerOrders.Add(new Table.DinerOrderInfo());
            Assert.IsTrue(table.BlocksBuilding);
            Assert.IsFalse(build.SellObject(table));
            Assert.IsFalse(build.StoreObject(table));

            // Al liberar la mesa, mover + cancelar restaura el vínculo; vender desvincula la silla.
            table.pendingDinerOrders.Clear();
            Assert.IsFalse(table.BlocksBuilding);

            build.StartMovingObject(table);
            Assert.IsTrue(build.IsMovingExistingObject);
            Assert.IsNull(chair.attachedTable);

            build.CancelSelection();
            Assert.IsFalse(build.IsMovingExistingObject);
            Assert.AreEqual(table, chair.attachedTable);

            Assert.IsTrue(build.SellObject(table));
            Assert.IsNull(chair.attachedTable);
            Assert.AreEqual(0, chair.rotationDegrees);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation);
        }

        [Test]
        public void DirtyTable_BlocksBuildingUntilCleaned()
        {
            Table table = CreateTable(tableWoodSO, new Vector2Int(11, 9));
            table.MarkDirty();

            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsTrue(table.BlocksBuilding);
            Assert.IsFalse(build.SellObject(table));
            Assert.IsFalse(build.StoreObject(table));

            table.Interact();

            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.BlocksBuilding);
        }

        [Test]
        public void RestoreFromSave_RelinksChairsToTables()
        {
            SaveData save = new SaveData
            {
                hasSavedFurnitureLayout = true,
                placedFurniture = new List<PlacedFurnitureData>
                {
                    new PlacedFurnitureData { furnitureID = "table_wood", gridX = 11, gridY = 9, rotationDegrees = 0, instanceID = "tbl_1" },
                    new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 10, gridY = 9, rotationDegrees = 0, instanceID = "chr_1" },
                    new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 10, gridY = 10, rotationDegrees = 0, instanceID = "chr_2" },
                    new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 11, gridY = 8, rotationDegrees = 0, instanceID = "chr_3" },
                    new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 12, gridY = 8, rotationDegrees = 0, instanceID = "chr_4" }
                }
            };

            build.RestoreFromSave(save);

            Table restoredTable = null;
            List<Chair> restoredChairs = new List<Chair>();
            for (int i = 0; i < build.activeFurniture.Count; i++)
            {
                if (build.activeFurniture[i] is Table t) restoredTable = t;
                else if (build.activeFurniture[i] is Chair c) restoredChairs.Add(c);
            }

            Assert.IsNotNull(restoredTable);
            Assert.AreEqual(4, restoredChairs.Count);
            Assert.AreEqual(4, restoredTable.chairs.Count);
            for (int i = 0; i < restoredChairs.Count; i++)
            {
                Assert.AreEqual(restoredTable, restoredChairs[i].attachedTable);
                Assert.AreEqual(Quaternion.identity, restoredChairs[i].transform.rotation);
            }
        }

        [Test]
        public void StarterDiningPlan_UsesFourHumbleWoodTables()
        {
            Assert.AreEqual("table_wood", DiningLayoutPlan.StarterTableFurnitureId);
            Assert.AreEqual("chair_wood", DiningLayoutPlan.StarterChairFurnitureId);
            Assert.AreEqual(4, DiningLayoutPlan.Tables.Length);

            for (int i = 0; i < DiningLayoutPlan.Tables.Length; i++)
            {
                Assert.AreEqual("table_wood", DiningLayoutPlan.Tables[i].furnitureId);
                Assert.AreEqual(new Vector2Int(2, 2), DiningLayoutPlan.Tables[i].size);
            }

            for (int i = 0; i < DiningLayoutPlan.Chairs.Length; i++)
            {
                Assert.AreEqual("chair_wood", DiningLayoutPlan.Chairs[i].furnitureId);
            }
        }

        private Table CreateTable(FurnitureSO so, Vector2Int pos)
        {
            GameObject go = Track(new GameObject($"Table_{pos.x}_{pos.y}"));
            go.AddComponent<SpriteRenderer>();
            Table table = go.AddComponent<Table>();
            table.Setup(so, pos, 0);
            build.activeFurniture.Add(table);
            return table;
        }

        private Chair CreateChair(FurnitureSO so, Vector2Int pos)
        {
            GameObject go = Track(new GameObject($"Chair_{pos.x}_{pos.y}"));
            go.AddComponent<SpriteRenderer>();
            Chair chair = go.AddComponent<Chair>();
            chair.Setup(so, pos, 0);
            build.activeFurniture.Add(chair);
            return chair;
        }

        private FurnitureSO CreateFurnitureSO(string id, int sizeX, int sizeY, int maxDiners, FurnitureCategory category)
        {
            FurnitureSO so = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = sizeX;
            so.sizeY = sizeY;
            so.maxDinersCapacity = maxDiners;
            so.category = category;
            so.allowedZones = new List<ZoneType> { ZoneType.Dining };
            so.cost = 100;
            so.sellPrice = 50;
            return so;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(MonoBehaviour component, string methodName)
        {
            MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null)
            {
                method.Invoke(component, null);
            }
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo field = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }
    }
}
#endif
