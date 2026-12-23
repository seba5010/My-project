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
    /// <summary>
    /// QA_MODO_CONSTRUCCION: Pruebas EditMode de los 7 escenarios clave del modo construcción
    /// del restaurante (colocar, mover, rotar, vender, corredor/muros, vínculo de sillas,
    /// clientes sentados, oro, cancelar con ESC/Atrás y restricción de escena 02_Restaurant).
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_MODO_CONSTRUCCION")]
    public sealed class BuildModeQASuiteEditModeTests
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

        private FurnitureSO tableSO;
        private FurnitureSO wideTableSO;
        private FurnitureSO chairSO;
        private FurnitureSO stoveSO;
        private FurnitureSO decorFreeZoneSO;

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

            var saveGo = Track(new GameObject("QA_Build_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("QA_Build_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            var economyGo = Track(new GameObject("QA_Build_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            SetCoins(50000);

            var buildGo = Track(new GameObject("QA_Build_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            tableSO = CreateTestFurnitureSO("table_qa_2x2", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 400, 200);
            tableSO.maxDinersCapacity = 4;

            wideTableSO = CreateTestFurnitureSO("table_qa_3x2", 3, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining }, 600, 300);
            wideTableSO.maxDinersCapacity = 6;

            chairSO = CreateTestFurnitureSO("chair_qa_1x1", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining }, 150, 75);

            stoveSO = CreateTestFurnitureSO("stove_qa_2x1", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen }, 500, 250);

            decorFreeZoneSO = CreateTestFurnitureSO("table_qa_freezone", 2, 2, FurnitureCategory.Mesa, new List<ZoneType>(), 200, 100);
            decorFreeZoneSO.maxDinersCapacity = 4;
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
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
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
        public void Case1_PlaceMoveRotateAndSellFurniture_UpdatesGridAndGoldCorrectly()
        {
            int initialCoins = economy.Coins;

            // Colocar mesa 3x2 en comedor (10, 10)
            Assert.IsTrue(PlaceAt(wideTableSO, new Vector2Int(10, 10)), "Debe poder colocar mesa 3x2 en (10,10).");
            Assert.AreEqual(initialCoins - wideTableSO.cost, economy.Coins, "Debe descontar el costo al colocar.");
            Assert.AreEqual(1, build.activeFurniture.Count);

            GridObject placed = build.activeFurniture[0];
            Assert.AreEqual(3, placed.CurrentSizeX);
            Assert.AreEqual(2, placed.CurrentSizeY);

            // Rotar mueble colocado (3x2 -> 2x3)
            placed.Rotate();
            Assert.AreEqual(90, placed.rotationDegrees);
            Assert.AreEqual(2, placed.CurrentSizeX);
            Assert.AreEqual(3, placed.CurrentSizeY);

            // Mover mueble a (16, 10) sin costo adicional
            build.StartMovingObject(placed);
            Assert.IsTrue(build.IsMovingExistingObject);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(16, 10)));
            Assert.IsTrue(build.TryPlaceObject(), "Debe poder mover el mueble a (16,10).");
            Assert.AreEqual(new Vector2Int(16, 10), placed.gridPosition);
            Assert.AreEqual(initialCoins - wideTableSO.cost, economy.Coins, "Mover no debe cobrar ni reembolsar oro.");
            Assert.IsNull(grid.GetCell(10, 10).occupyingObject, "La celda anterior debe quedar libre.");
            Assert.AreSame(placed, grid.GetCell(16, 10).occupyingObject, "La nueva celda debe quedar ocupada.");

            // Vender mueble y verificar reembolso y liberación de grilla
            Assert.IsTrue(build.SellObject(placed), "Debe poder vender el mueble.");
            Assert.AreEqual(initialCoins - wideTableSO.cost + wideTableSO.sellPrice, economy.Coins, "Debe reembolsar sellPrice.");
            Assert.IsNull(grid.GetCell(16, 10).occupyingObject, "La celda vendida debe quedar libre.");
            Assert.AreEqual(0, build.activeFurniture.Count);
        }

        [Test]
        public void Case2_KitchenCorridorOccupiedCellAndOutsideWalls_AreBlockedForPlacementAndRotation()
        {
            // Corredor libre de cocina: filas y = 2, 3, 4 entre x = 8 y 23
            for (int y = BuildManager.KitchenCorridorMinY; y <= BuildManager.KitchenCorridorMaxY; y++)
            {
                build.SelectFurnitureToBuild(stoveSO);
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, y)));
                Assert.IsFalse(build.IsCurrentPosValid, $"No debe permitir colocar en corredor de cocina y={y}.");
                Assert.IsFalse(build.TryPlaceObject());
            }

            // Colocar cocina 2x1 en pared sur (9, 1): válido
            Assert.IsTrue(PlaceAt(stoveSO, new Vector2Int(9, 1)), "Debe permitir colocar cocina en (9,1).");
            GridObject stove = build.activeFurniture[0];

            // Rotar cocina 2x1 -> 1x2 en (9,1) invadiría (9,2) del corredor libre: debe bloquearse
            Assert.IsFalse(stove.TryRotate(), "Rotar en (9,1) invadiría el corredor libre (y=2) y debe rechazarse.");
            Assert.AreEqual(0, stove.rotationDegrees);
            Assert.IsNull(grid.GetCell(9, 2).occupyingObject);

            // No colocar sobre otro mueble
            build.SelectFurnitureToBuild(stoveSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(9, 1)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar sobre otro mueble.");
            Assert.IsFalse(build.TryPlaceObject());

            // No colocar fuera de los muros (Exterior x=2,y=10 y Market/calle x=15,y=20)
            build.SelectFurnitureToBuild(decorFreeZoneSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(2, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar mesa en Exterior fuera de los muros.");
            Assert.IsFalse(build.TryPlaceObject());

            build.SelectFurnitureToBuild(decorFreeZoneSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(15, 20)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar mesa en Market/calle fuera de los muros.");
            Assert.IsFalse(build.TryPlaceObject());

            // Tampoco sobre muro estático (x=7, y=10)
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(7, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "No debe permitir colocar sobre muro estático.");
            Assert.IsFalse(build.TryPlaceObject());
        }

        [Test]
        public void Case3_ChairsLinkAndUnlink_WhenMovingOrSellingTable()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            var tableA = build.activeFurniture[0] as Table;
            Assert.IsNotNull(tableA);

            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(10, 9)));
            var chair = build.activeFurniture[1] as Chair;
            Assert.IsNotNull(chair);

            Assert.AreSame(tableA, chair.attachedTable, "La silla debe vincularse automáticamente a la mesa adyacente.");
            Assert.IsTrue(tableA.chairs.Contains(chair));

            // Mover la mesa lejos (18, 10): la silla que quedó atrás debe desvincularse
            build.StartMovingObject(tableA);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(18, 10)));
            Assert.IsTrue(build.TryPlaceObject());

            Assert.IsNull(chair.attachedTable, "La silla que quedó atrás debe desvincularse tras mover la mesa.");
            Assert.IsFalse(tableA.chairs.Contains(chair));

            // Colocar nueva silla junto a la mesa movida en (18, 9) y luego vender la mesa
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(18, 9)));
            var chair2 = build.activeFurniture[2] as Chair;
            Assert.AreSame(tableA, chair2.attachedTable);

            Assert.IsTrue(build.SellObject(tableA));
            Assert.IsNull(chair2.attachedTable, "Al vender la mesa, sus sillas deben desvincularse.");
        }

        [Test]
        public void Case4_MovingOrRotatingOccupiedTableOrChair_IsBlockedWithoutBreakingCustomer()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            var table = build.activeFurniture[0] as Table;
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(10, 9)));
            var chair = build.activeFurniture[1] as Chair;

            var customerGo = Track(new GameObject("QA_Customer"));
            var customer = customerGo.AddComponent<CustomerController>();
            table.tableState = TableState.Occupied;
            table.currentCustomer = customer;
            chair.SetOccupied(true);

            // Intentar mover, vender y rotar mesa ocupada: todo debe bloquearse limpiamente
            build.StartMovingObject(table);
            Assert.IsFalse(build.IsMovingExistingObject, "No debe permitir mover una mesa con cliente.");
            Assert.IsTrue(table.gameObject.activeSelf, "La mesa debe seguir activa.");
            Assert.IsFalse(build.SellObject(table), "No debe permitir vender una mesa con cliente.");

            int prevRot = table.rotationDegrees;
            table.Rotate();
            Assert.AreEqual(prevRot, table.rotationDegrees, "No debe rotar una mesa ocupada.");

            // Intentar mover, vender y rotar silla ocupada: debe bloquearse
            build.StartMovingObject(chair);
            Assert.IsFalse(build.IsMovingExistingObject, "No debe permitir mover una silla ocupada.");
            Assert.IsFalse(build.SellObject(chair), "No debe permitir vender una silla ocupada.");

            // El vínculo mesa-cliente-silla permanece intacto
            Assert.AreSame(customer, table.currentCustomer);
            Assert.AreSame(table, chair.attachedTable);
            Assert.IsTrue(chair.isOccupied);
        }

        [Test]
        public void Case5_GoldIsDeductedAndRefundedAccurately_IncludingClampedSellPrice()
        {
            SetCoins(1000);

            // Sin fondos suficientes no debe permitir colocar
            FurnitureSO expensiveSO = CreateTestFurnitureSO("chair_expensive", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining }, 2000, 1000);
            build.SelectFurnitureToBuild(expensiveSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, 10)));
            Assert.IsFalse(build.TryPlaceObject(), "No debe colocar si no alcanza el oro.");
            Assert.AreEqual(1000, economy.Coins);

            // Compra válida: 1000 - 400 = 600
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(12, 10)));
            Assert.AreEqual(600, economy.Coins);

            // Venta con sellPrice > cost debe clampearse a cost
            tableSO.sellPrice = 9999;
            var table = build.activeFurniture[0];
            Assert.IsTrue(build.SellObject(table));
            Assert.AreEqual(600 + tableSO.cost, economy.Coins, "El reembolso nunca debe superar el costo pagado.");
        }

        [Test]
        public void Case6_CancelWithEscapeOrCancelSelection_ReturnsMovingFurnitureToOriginalSpot()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            var table = build.activeFurniture[0] as Table;
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(10, 9)));
            var chair = build.activeFurniture[1] as Chair;

            Vector3 originalPos = table.transform.position;
            int originalRot = table.rotationDegrees;

            build.StartMovingObject(table);
            Assert.IsTrue(build.IsMovingExistingObject);
            Assert.IsFalse(table.gameObject.activeSelf);

            // Simular rotación y hover en otra celda antes de cancelar con ESC (SetBuildMode(false))
            build.RotateSelection();
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(16, 12)));
            build.SetBuildMode(false);

            Assert.IsFalse(build.IsMovingExistingObject);
            Assert.IsFalse(build.HasSelection);
            Assert.IsNull(build.ghostPreviewInstance);
            Assert.IsTrue(table.gameObject.activeSelf, "Al cancelar con ESC/Atrás la mesa debe volver a estar activa.");
            Assert.AreEqual(new Vector2Int(10, 10), table.gridPosition, "Debe volver a su celda original.");
            Assert.AreEqual(originalRot, table.rotationDegrees, "Debe conservar su rotación original.");
            Assert.AreEqual(originalPos, table.transform.position, "Debe volver a su posición en mundo original.");
            Assert.AreSame(table, grid.GetCell(10, 10).occupyingObject, "Debe re-registrar su ocupación en la grilla.");
            Assert.AreSame(table, chair.attachedTable, "Debe restaurar el vínculo con su silla original.");
        }

        [Test]
        public void Case7_BuildModeIsOnlyAllowedInRestaurantScene()
        {
            Assert.IsTrue(BuildManager.IsBuildModeAllowedInScene("02_Restaurant"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("05_Vicuna"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("04_ShopInterior"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("01_MainMenu"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("03_Prologue"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("00_Boot"));
        }

        private bool PlaceAt(FurnitureSO furniture, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(origin));
            return build.TryPlaceObject();
        }

        private void SetCoins(int amount)
        {
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, amount);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones, int cost, int sellPrice)
        {
            FurnitureSO so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.allowedZones = zones;
            so.cost = cost;
            so.sellPrice = sellPrice;
            so.shopIcon = CreateTestSprite(16, 16);
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.Apply();
            Track(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            return Track(sprite);
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            return field.GetValue(null) as T;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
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
