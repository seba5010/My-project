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
    [TestFixture]
    [Category("VDC_L4_12_BUILD_SELL_REFUND_TABLE_MOVE")]
    public sealed class BuildManagerSellRefundAndTableMoveEditModeTests
    {
        public sealed class MockSaveManager : SaveManager
        {
            public SaveData mockData = new SaveData();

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

        public readonly List<Object> createdObjects = new List<Object>();
        public SaveManager previousSaveInstance;
        public GridManager previousGridInstance;
        public BuildManager previousBuildInstance;
        public EconomyManager previousEconomyInstance;
        public CustomerManager previousCustomerManager;

        public GridManager grid;
        public BuildManager build;
        public EconomyManager economy;
        public MockSaveManager mockSaveManager;

        public FurnitureSO worktopSO;
        public FurnitureSO microwaveSO;
        public FurnitureSO tableSO;
        public FurnitureSO chairSO;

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

            GameObject saveGo = Track(new GameObject("L412B_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            GameObject gridGo = Track(new GameObject("L412B_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            GameObject economyGo = Track(new GameObject("L412B_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            GameObject buildGo = Track(new GameObject("L412B_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            worktopSO = CreateTestFurnitureSO("kitchen_worktop_test", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            worktopSO.workSurfaceSlots = 2;
            worktopSO.useKitchenModules = true;
            worktopSO.kitchenModuleWidth = 2;
            worktopSO.kitchenModuleDepth = 1;

            microwaveSO = CreateTestFurnitureSO("station_microondas", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });

            tableSO = CreateTestFurnitureSO("table_test", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen });
            tableSO.maxDinersCapacity = 4;

            chairSO = CreateTestFurnitureSO("chair_test", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen });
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

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerManager);
        }

        [Test]
        public void SellObject_ClampsRefundToPurchaseCost_WhenSellPriceIsHigher()
        {
            tableSO.cost = 100;
            tableSO.sellPrice = 500;

            int coinsBeforePurchase = GetCoins();
            bool placed = PlaceAt(tableSO, new Vector2Int(10, 5));
            Assert.IsTrue(placed, "La mesa debe colocarse para poder venderla.");

            int coinsAfterPurchase = GetCoins();
            Assert.AreEqual(coinsBeforePurchase - 100, coinsAfterPurchase, "La compra debe descontar el costo real.");

            Table table = grid.GetCell(10, 5).occupyingObject as Table;
            Assert.IsNotNull(table, "La mesa debe quedar registrada en la grilla.");

            bool sold = build.SellObject(table);

            Assert.IsTrue(sold, "La venta debe completarse.");
            Assert.AreEqual(coinsBeforePurchase, GetCoins(), "El reembolso no debe superar el costo pagado.");
            Assert.IsFalse(build.activeFurniture.Contains(table), "La mesa vendida no debe quedar activa.");
        }

        [Test]
        public void MoveTable_LeavesBehindOldChairsCleanly_AndLinksAdjacentChairsAtNewPosition()
        {
            Vector2Int tableOrigin = new Vector2Int(10, 5);
            Vector2Int leftChairPos = new Vector2Int(9, 5);
            Vector2Int rightChairPos = new Vector2Int(12, 5);
            Vector2Int destination = new Vector2Int(14, 5);
            // (13,5) es puerta interior bloqueada (IsDiningDoorwayCell). Usamos (16,5): adyacente al destino (14,5) y válido.
            Vector2Int newLeftChairPos = new Vector2Int(16, 5);

            Assert.IsTrue(PlaceAt(tableSO, tableOrigin), "La mesa debe colocarse.");
            Table table = grid.GetCell(tableOrigin.x, tableOrigin.y).occupyingObject as Table;
            Assert.IsNotNull(table, "Debe existir la mesa en el origen.");

            Assert.IsTrue(PlaceAt(chairSO, leftChairPos), "La silla izquierda original debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, rightChairPos), "La silla derecha original debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, newLeftChairPos), "La silla de la nueva posición debe colocarse.");

            table.AutoDetectAdjacentChairs();

            Chair oldLeft = grid.GetCell(leftChairPos.x, leftChairPos.y).occupyingObject as Chair;
            Chair oldRight = grid.GetCell(rightChairPos.x, rightChairPos.y).occupyingObject as Chair;
            Chair newLeft = grid.GetCell(newLeftChairPos.x, newLeftChairPos.y).occupyingObject as Chair;

            Assert.IsNotNull(oldLeft, "Debe existir la silla izquierda original.");
            Assert.IsNotNull(oldRight, "Debe existir la silla derecha original.");
            Assert.IsNotNull(newLeft, "Debe existir la silla de la nueva posición.");
            Assert.AreSame(table, oldLeft.attachedTable, "La silla izquierda original debe quedar vinculada antes de mover.");
            Assert.AreSame(table, oldRight.attachedTable, "La silla derecha original debe quedar vinculada antes de mover.");
            Assert.IsNull(newLeft.attachedTable, "La silla de destino no debe estar vinculada antes del movimiento.");

            build.StartMovingObject(table);
            build.UpdateHoverPosition(grid.GridToWorld(destination));
            bool moved = build.TryPlaceObject();

            Assert.IsTrue(moved, "Mover la mesa a una celda libre debe confirmarse.");
            Assert.AreSame(table, grid.GetCell(destination.x, destination.y).occupyingObject, "La mesa debe quedar en la nueva posición.");

            Assert.IsNull(oldLeft.attachedTable, "La silla izquierda original debe quedar desvinculada limpiamente.");
            Assert.IsNull(oldRight.attachedTable, "La silla derecha original debe quedar desvinculada limpiamente.");
            Assert.IsFalse(table.chairs.Contains(oldLeft), "La mesa no debe conservar la silla izquierda original.");
            Assert.IsFalse(table.chairs.Contains(oldRight), "La mesa no debe conservar la silla derecha original.");

            Assert.AreSame(table, newLeft.attachedTable, "La silla adyacente en la nueva posición debe vincularse.");
            Assert.IsTrue(table.chairs.Contains(newLeft), "La mesa debe registrar la silla adyacente en la nueva posición.");
        }

        [Test]
        public void CancelMovingTable_RestoresExactlyOriginalChairs()
        {
            Vector2Int tableOrigin = new Vector2Int(10, 5);
            Vector2Int leftChairPos = new Vector2Int(9, 5);
            Vector2Int rightChairPos = new Vector2Int(12, 5);
            Vector2Int destination = new Vector2Int(14, 5);
            // (13,5) es puerta interior bloqueada (IsDiningDoorwayCell). Usamos (16,5): adyacente al destino (14,5) y válido.
            Vector2Int newLeftChairPos = new Vector2Int(16, 5);

            Assert.IsTrue(PlaceAt(tableSO, tableOrigin), "La mesa debe colocarse.");
            Table table = grid.GetCell(tableOrigin.x, tableOrigin.y).occupyingObject as Table;
            Assert.IsNotNull(table, "Debe existir la mesa en el origen.");

            Assert.IsTrue(PlaceAt(chairSO, leftChairPos), "La silla izquierda original debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, rightChairPos), "La silla derecha original debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, newLeftChairPos), "La silla de la nueva posición debe colocarse.");

            table.AutoDetectAdjacentChairs();

            Chair oldLeft = grid.GetCell(leftChairPos.x, leftChairPos.y).occupyingObject as Chair;
            Chair oldRight = grid.GetCell(rightChairPos.x, rightChairPos.y).occupyingObject as Chair;
            Chair newLeft = grid.GetCell(newLeftChairPos.x, newLeftChairPos.y).occupyingObject as Chair;

            Assert.IsNotNull(oldLeft);
            Assert.IsNotNull(oldRight);
            Assert.IsNotNull(newLeft);

            List<Chair> original = new List<Chair>(table.chairs);

            build.StartMovingObject(table);
            build.UpdateHoverPosition(grid.GridToWorld(destination));
            build.CancelSelection();

            Assert.IsNull(build.MovingObject, "Cancelar debe limpiar el estado de movimiento.");
            Assert.AreSame(table, grid.GetCell(tableOrigin.x, tableOrigin.y).occupyingObject, "La mesa debe volver a su celda original.");

            Assert.AreEqual(original.Count, table.chairs.Count, "La mesa debe recuperar la misma cantidad de sillas originales.");
            for (int i = 0; i < original.Count; i++)
            {
                Assert.AreSame(original[i], table.chairs[i], "La mesa debe recuperar exactamente la silla original en el mismo orden.");
                Assert.AreSame(table, original[i].attachedTable, "La silla original debe quedar vinculada a la mesa original.");
            }

            Assert.IsNull(newLeft.attachedTable, "Una silla ajena a la mesa original no debe quedar vinculada al cancelar.");
            Assert.IsFalse(table.chairs.Contains(newLeft), "La mesa no debe adoptar sillas nuevas al cancelar.");
        }

        public bool PlaceAt(FurnitureSO furniture, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(origin));
            bool placed = build.TryPlaceObject();
            return placed;
        }

        public int GetCoins()
        {
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            if (coinsField != null)
            {
                return (int)coinsField.GetValue(economy);
            }
            return -1;
        }

        public T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        public FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones, Sprite sprite = null)
        {
            FurnitureSO so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.allowedZones = zones;
            so.cost = 100;
            so.sellPrice = 50;
            so.shopIcon = sprite != null ? sprite : CreateTestSprite(16, 16);
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        public Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.Apply();
            Track(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            return Track(sprite);
        }

        public static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        public static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            return field.GetValue(null) as T;
        }

        public static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            field.SetValue(null, value);
        }

        public static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} property not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
