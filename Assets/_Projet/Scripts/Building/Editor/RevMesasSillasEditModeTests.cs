#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// REV_MESAS_SILLAS: contrato de mesas y sillas en modo construcción.
    /// - Capacidad acotada por la huella física (AGENTS.md 4.6).
    /// - AutoDetectAdjacentChairs sin sillas duplicadas ni huérfanas tras mover/vender.
    /// - Chair.UpdateChairFacing solo cambia visuals, nunca rota el transform en Z.
    /// - Corredor central de cocina (y=2..4) y exterior del restaurante rechazados.
    /// - Registro estático de mesas activas correcto al mover y vender.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_REV_MESAS_SILLAS")]
    public sealed class RevMesasSillasEditModeTests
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
        private FurnitureSO tableSO;
        private FurnitureSO chairSO;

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

            var saveGo = Track(new GameObject("REV_MS_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("REV_MS_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            var economyGo = Track(new GameObject("REV_MS_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(economy, 50000);

            var buildGo = Track(new GameObject("REV_MS_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            tableSO = CreateFurnitureSO("rev_table_wood", 2, 2, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, 4);
            chairSO = CreateFurnitureSO("rev_chair_wood", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, 2);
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
            SetStaticPropertyBacking(typeof(DeliveryCounter), "Instance", previousDeliveryCounter);
        }

        // ------------------------------------------------------------------
        // Capacidad por tamaño de mesa (AGENTS.md 4.6)
        // ------------------------------------------------------------------

        [Test]
        public void T01_Capacity_NeverExceedsFootprint_AndKeepsSmallerDeclaredValue()
        {
            var go = Track(new GameObject("T01_Table"));
            var table = go.AddComponent<Table>();
            var so = CreateFurnitureSO("t01_table", 1, 1, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Dining }, 4);
            table.furnitureData = so;

            Assert.AreEqual(2, table.Capacity, "Una mesa 1x1 no puede admitir 4 comensales.");

            so.sizeX = 2;
            so.sizeY = 2;
            Assert.AreEqual(4, table.Capacity, "Una mesa 2x2 admite hasta 4.");

            so.maxDinersCapacity = 8;
            Assert.AreEqual(4, table.Capacity, "El dato del SO no puede exceder la huella 2x2.");

            so.maxDinersCapacity = 2;
            Assert.AreEqual(2, table.Capacity, "Un valor menor declarado (mesa íntima) se respeta.");

            so.sizeX = 3;
            so.sizeY = 2;
            so.maxDinersCapacity = 0;
            Assert.AreEqual(6, table.Capacity, "Mesa larga 3x2 sin dato -> 6.");

            so.sizeX = 4;
            Assert.AreEqual(8, table.Capacity, "Mesa larga 4x2 sin dato -> 8.");

            so.sizeX = 1;
            so.sizeY = 1;
            so.maxDinersCapacity = 1;
            Assert.AreEqual(1, table.Capacity, "Mesa bistró con una sola silla declarada -> 1.");
        }

        // ------------------------------------------------------------------
        // Sillas: desvincular no debe re-adoptar la misma silla
        // ------------------------------------------------------------------

        [Test]
        public void T02_UnregisterChair_DoesNotReAdoptTheSameChair()
        {
            Table table = CreateTableDirect("T02_Table", new Vector2Int(10, 10), 2, 2, 4);

            // Silla hija del transform de la mesa: así se serializa el comedor real.
            var chairGo = Track(new GameObject("T02_Chair"));
            chairGo.transform.SetParent(table.transform, false);
            var chair = chairGo.AddComponent<Chair>();
            var chairData = CreateFurnitureSO("t02_chair", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, 2);
            chair.Setup(chairData, new Vector2Int(9, 10), 0);

            Assert.AreSame(table, chair.attachedTable, "La silla adyacente debe quedar vinculada.");
            Assert.IsTrue(table.chairs.Contains(chair));

            table.UnregisterChair(chair);

            Assert.IsNull(chair.attachedTable,
                "La silla desvinculada no debe ser re-adoptada por la mesa en la misma operación.");
            Assert.IsFalse(table.chairs.Contains(chair), "La mesa no debe conservar la silla desvinculada.");
            Assert.AreNotSame(table.transform, chair.transform.parent,
                "La silla retirada debe desparentarse del transform de la mesa.");
        }

        [Test]
        public void T03_MoveChair_ReleasesOldTable_AndLinksAtDestination()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)), "Mesa A debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(9, 10)), "Silla adyacente a A debe colocarse.");
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(14, 10)), "Mesa B debe colocarse.");

            Table tableA = grid.GetCell(10, 10).occupyingObject as Table;
            Table tableB = grid.GetCell(14, 10).occupyingObject as Table;
            Chair chair = grid.GetCell(9, 10).occupyingObject as Chair;
            Assert.IsNotNull(tableA);
            Assert.IsNotNull(tableB);
            Assert.IsNotNull(chair);
            Assert.AreSame(tableA, chair.attachedTable);

            build.StartMovingObject(chair);
            Assert.IsNull(chair.attachedTable, "Al mover la silla debe liberarse de la mesa A, no re-adoptarse.");

            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(13, 10)));
            Assert.IsTrue(build.TryPlaceObject(), "La silla debe poder recolocarse junto a la mesa B.");
            Assert.AreSame(tableB, chair.attachedTable, "La silla debe vincularse a la mesa B en su nueva celda.");
            Assert.IsFalse(tableA.chairs.Contains(chair), "La mesa A no debe conservar la silla movida.");
        }

        // ------------------------------------------------------------------
        // Vender mesa: sillas liberadas se reevalúan y no quedan huérfanas
        // ------------------------------------------------------------------

        [Test]
        public void T04_SellTable_ReevaluatesReleasedChairs()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)), "Mesa A debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(9, 10)), "Silla adyacente a A debe colocarse.");
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(8, 8)), "Mesa B debe colocarse cerca de la silla.");

            Table tableA = grid.GetCell(10, 10).occupyingObject as Table;
            Table tableB = grid.GetCell(8, 8).occupyingObject as Table;
            Chair chair = grid.GetCell(9, 10).occupyingObject as Chair;
            Assert.IsNotNull(tableA);
            Assert.IsNotNull(tableB);
            Assert.IsNotNull(chair);
            Assert.AreSame(tableA, chair.attachedTable, "Precondición: la silla pertenece a A.");

            Assert.IsTrue(build.SellObject(tableA));
            Assert.IsTrue(chair != null, "La silla no debe morir con la mesa vendida.");
            Assert.AreSame(tableB, chair.attachedTable,
                "La silla liberada debe re-vincularse a la mesa adyacente que aún existe.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void T05_RemoveMovingTable_ReevaluatesChairsUnlinkedAtMoveStart(bool store)
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)), "Mesa A debe colocarse.");
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(9, 10)), "Silla adyacente a A debe colocarse.");
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(8, 8)), "Mesa B debe colocarse cerca de la silla.");

            Table tableA = grid.GetCell(10, 10).occupyingObject as Table;
            Table tableB = grid.GetCell(8, 8).occupyingObject as Table;
            Chair chair = grid.GetCell(9, 10).occupyingObject as Chair;
            Assert.AreSame(tableA, chair.attachedTable);

            build.StartMovingObject(tableA);
            Assert.IsNull(chair.attachedTable, "Al mover la mesa, sus sillas se desvinculan.");

            if (store) Assert.IsTrue(build.StoreCurrentMovingObject());
            else build.SellCurrentMovingObject();

            Assert.IsTrue(tableA == null, "La mesa en movimiento debe retirarse.");
            Assert.IsTrue(chair != null, "La silla no debe morir con la mesa vendida.");
            Assert.AreSame(tableB, chair.attachedTable,
                "Al retirar la mesa en movimiento, sus sillas deben reevaluarse y vincularse a otra mesa.");
        }

        [Test]
        public void T06_SellRefund_IsCreditedExactlyOnce()
        {
            tableSO.cost = 100;
            tableSO.sellPrice = 50;

            int coinsBefore = GetCoins();
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            Assert.AreEqual(coinsBefore - 100, GetCoins(), "La compra descuenta el costo.");

            Table table = grid.GetCell(10, 10).occupyingObject as Table;
            bool? secondSale = null;
            void RepeatSale(int _)
            {
                if (secondSale.HasValue) return;
                secondSale = true;
                secondSale = build.SellObject(table);
            }
            VillaDelChef.Core.GameEvents.OnCoinsChanged += RepeatSale;
            try { Assert.IsTrue(build.SellObject(table)); }
            finally { VillaDelChef.Core.GameEvents.OnCoinsChanged -= RepeatSale; }
            Assert.AreEqual(false, secondSale, "No se debe poder revender durante el aviso del abono.");
            Assert.AreEqual(coinsBefore - 50, GetCoins(), "La venta devuelve exactamente sellPrice.");

            Assert.IsFalse(build.SellObject(table), "Una mesa ya vendida no puede volver a venderse.");
            Assert.AreEqual(coinsBefore - 50, GetCoins(), "La segunda venta no debe acreditar de nuevo.");
        }

        // ------------------------------------------------------------------
        // Mover mesa ocupada: se rechaza y conserva la reserva
        // ------------------------------------------------------------------

        [Test]
        public void T07_StartMovingTableWithCustomer_IsRejectedAndKeepsReservation()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            Table table = grid.GetCell(10, 10).occupyingObject as Table;
            CustomerController customer = Track(new GameObject("T07_Customer")).AddComponent<CustomerController>();

            table.ReserveForCustomer(customer);

            build.StartMovingObject(table);

            Assert.IsNull(build.MovingObject, "No se puede mover una mesa ocupada/reservada.");
            Assert.IsTrue(table.isReserved, "La reserva debe conservarse intacta.");
            Assert.AreSame(customer, table.currentCustomer);
            Assert.AreSame(table, grid.GetCell(10, 10).occupyingObject, "La mesa no debe salir de su celda.");
        }

        // ------------------------------------------------------------------
        // Orientación de silla: solo visuals, nunca rotación Z del transform
        // ------------------------------------------------------------------

        [Test]
        public void T08_ChairFacing_SwapsVisualsWithoutRotatingTransform()
        {
            Table table = CreateTableDirect("T08_Table", new Vector2Int(10, 10), 2, 2, 4);
            Chair chair = Track(new GameObject("T08_Chair")).AddComponent<Chair>();
            chair.furnitureData = CreateFurnitureSO("t08_chair", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType> { ZoneType.Dining }, 2);

            chair.gridPosition = new Vector2Int(10, 9); // sur de la mesa -> mira al norte (180)
            chair.UpdateChairFacing(table);
            Assert.AreEqual(180, chair.rotationDegrees);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation, "Nunca se rota el transform en Z.");

            chair.gridPosition = new Vector2Int(10, 12); // norte -> mira al sur (0)
            chair.UpdateChairFacing(table);
            Assert.AreEqual(0, chair.rotationDegrees);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation);

            chair.gridPosition = new Vector2Int(8, 10); // oeste -> perfil derecho (90)
            chair.UpdateChairFacing(table);
            Assert.AreEqual(90, chair.rotationDegrees);

            chair.gridPosition = new Vector2Int(13, 10); // este -> perfil izquierdo (270)
            chair.UpdateChairFacing(table);
            Assert.AreEqual(270, chair.rotationDegrees);
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation);
        }

        [Test]
        public void T09_RotateTable_RelinksChairThatBecomesAdjacent()
        {
            var tableGo = Track(new GameObject("T09_Table"));
            var table = tableGo.AddComponent<Table>();
            var tableLongSO = CreateFurnitureSO("t09_table_long", 3, 2, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Dining }, 6);
            table.Setup(tableLongSO, new Vector2Int(10, 10), 0);

            Chair previous = CreateChairDirect("T09_Previous", new Vector2Int(13, 10));
            Assert.AreSame(table, previous.attachedTable);
            Chair chair = CreateChairDirect("T09_Chair", new Vector2Int(10, 13));
            Assert.IsNull(chair.attachedTable, "Antes de rotar, la silla está a dos casillas de la huella.");

            table.Rotate();

            Assert.IsNull(previous.attachedTable);
            CollectionAssert.DoesNotContain(table.chairs, previous);
            Assert.AreEqual(90, table.rotationDegrees, "La mesa 3x2 debe quedar en 2x3.");
            Assert.AreSame(table, chair.attachedTable,
                "Tras rotar, la silla que pasa a ser adyacente debe vincularse.");
        }

        [Test]
        public void T10_RotateChair_RefacesAttachedTable()
        {
            Table table = CreateTableDirect("T10_Table", new Vector2Int(10, 10), 2, 2, 4);
            Chair chair = CreateChairDirect("T10_Chair", new Vector2Int(10, 9));
            Assert.AreSame(table, chair.attachedTable);
            Assert.AreEqual(180, chair.rotationDegrees, "Al sur de la mesa mira al norte.");

            chair.Rotate();

            Assert.AreEqual(180, chair.rotationDegrees,
                "Rotar una silla vinculada debe re-orientarla hacia su mesa, no dejarla de espaldas.");
            Assert.AreEqual(Quaternion.identity, chair.transform.rotation);
        }

        // ------------------------------------------------------------------
        // Corredor de cocina y exterior del restaurante
        // ------------------------------------------------------------------

        [Test]
        public void T11_KitchenCorridorAndExterior_RejectTablesAndChairs()
        {
            var kitchenTableSO = CreateFurnitureSO("t11_kitchen_table", 2, 2, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Kitchen }, 4);
            build.SelectFurnitureToBuild(kitchenTableSO);
            for (int y = BuildManager.KitchenCorridorMinY; y <= BuildManager.KitchenCorridorMaxY; y++)
            {
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, y)));
                Assert.IsFalse(build.IsCurrentPosValid, $"El corredor central (12,{y}) debe rechazar mesas.");
                Assert.IsFalse(build.TryPlaceObject(), $"No debe colocarse una mesa en el corredor (12,{y}).");
            }

            var kitchenChairSO = CreateFurnitureSO("t11_kitchen_chair", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType> { ZoneType.Kitchen, ZoneType.Dining }, 2);
            build.SelectFurnitureToBuild(kitchenChairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(12, 3)));
            Assert.IsFalse(build.IsCurrentPosValid, "El corredor central también rechaza sillas.");

            var diningTableSO = CreateFurnitureSO("t11_dining_table", 2, 2, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Dining }, 4);
            build.SelectFurnitureToBuild(diningTableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(2, 2)));
            Assert.IsFalse(build.IsCurrentPosValid, "Fuera del restaurante (zona exterior) no debe permitirse.");

            // Sin allowedZones el SO no restringe zona: la regla de "solo dentro del restaurante"
            // debe seguir aplicándose a mesas y sillas (R37), sin afectar a otras categorías.
            var unrestrictedTableSO = CreateFurnitureSO("t11_unrestricted_table", 2, 2, FurnitureCategory.Mesa,
                new List<ZoneType>(), 4);
            build.SelectFurnitureToBuild(unrestrictedTableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(2, 2)));
            Assert.IsFalse(build.IsCurrentPosValid, "Una mesa sin allowedZones tampoco puede ir al vacío exterior.");

            var unrestrictedChairSO = CreateFurnitureSO("t11_unrestricted_chair", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType>(), 2);
            build.SelectFurnitureToBuild(unrestrictedChairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(2, 3)));
            Assert.IsFalse(build.IsCurrentPosValid, "Una silla sin allowedZones tampoco puede ir al vacío exterior.");

            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
            Assert.IsTrue(build.IsCurrentPosValid, "Una celda libre del comedor sí debe ser válida.");
        }

        // ------------------------------------------------------------------
        // Registro estático de mesas activas (Table.cs)
        // ------------------------------------------------------------------

        [Test]
        public void T12_ActiveTablesRegistry_TracksMoveAndSell()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            Table table = grid.GetCell(10, 10).occupyingObject as Table;
            CollectionAssert.Contains(Table.ActiveTables, table, "La mesa colocada debe registrarse.");

            build.StartMovingObject(table);
            CollectionAssert.DoesNotContain(Table.ActiveTables, table, "Una mesa en movimiento está inactiva.");

            build.CancelSelection();
            CollectionAssert.Contains(Table.ActiveTables, table, "Al cancelar el movimiento debe re-registrarse.");

            build.StartMovingObject(table);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            CollectionAssert.Contains(Table.ActiveTables, table, "La mesa movida debe seguir registrada.");

            Assert.IsTrue(build.SellObject(table));
            CollectionAssert.DoesNotContain(Table.ActiveTables, table, "La mesa vendida no debe quedar registrada.");
        }

        [Test]
        public void T13_BuildTouch_PanCancelAndUIKeepSelection_DragAndTapPlaceOnce()
        {
            var cameraGo = Track(new GameObject("T13_Camera"));
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.pixelRect = new Rect(0, 0, 1200, 800);
            camera.transform.position = new Vector3(0, 0, -10);
            var controller = cameraGo.AddComponent<CameraController2D>();
            controller.targetCamera = camera;
            var touch = cameraGo.AddComponent<TouchInputManager>();
            typeof(TouchInputManager).GetField("mainCamera", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(touch, camera);
            var previous = CameraController2D.Instance;
            SetStaticPropertyBacking(typeof(CameraController2D), "Instance", controller);
            try
            {
                Vector2 ScreenCell(int x) => camera.WorldToScreenPoint(grid.GridToWorld(new Vector2Int(x, 10)));
                void Gesture(int start, int end, TouchPhase finish, bool overUI = false)
                {
                    touch.ProcessSingleTouch(TouchPhase.Began, ScreenCell(start), Vector2.zero, false);
                    if (start != end)
                        touch.ProcessSingleTouch(TouchPhase.Moved, ScreenCell(end), ScreenCell(end) - ScreenCell(start), false);
                    touch.ProcessSingleTouch(finish, ScreenCell(end), Vector2.zero, overUI);
                }

                int before = GetCoins();
                build.SelectFurnitureToBuild(chairSO);
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 10)));
                touch.ProcessSingleTouch(TouchPhase.Began, ScreenCell(16), Vector2.zero, false);
                touch.ProcessSingleTouch(TouchPhase.Ended, ScreenCell(18), Vector2.zero, false);
                Assert.AreEqual(before, GetCoins(), "Un deslizamiento sin frame intermedio no es un toque.");
                Gesture(16, 18, TouchPhase.Ended);
                Assert.IsFalse(controller.isFollowing);
                controller.isFollowing = true;
                Gesture(10, 11, TouchPhase.Canceled);
                Gesture(11, 12, TouchPhase.Ended, true);
                touch.ProcessSingleTouch(TouchPhase.Ended, ScreenCell(14), Vector2.zero, false);
                Assert.AreEqual(before, GetCoins());
                Assert.AreSame(chairSO, build.selectedFurniture);

                Gesture(12, 14, TouchPhase.Ended);
                Assert.IsTrue(controller.isFollowing);
                Assert.IsInstanceOf<Chair>(grid.GetCell(14, 10).occupyingObject);
                Assert.AreEqual(before - chairSO.cost, GetCoins());
                build.SelectFurnitureToBuild(chairSO);
                Gesture(18, 18, TouchPhase.Ended);
                Assert.IsInstanceOf<Chair>(grid.GetCell(18, 10).occupyingObject);
                Assert.AreEqual(before - 2 * chairSO.cost, GetCoins());
            }
            finally { SetStaticPropertyBacking(typeof(CameraController2D), "Instance", previous); }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private bool PlaceAt(FurnitureSO furniture, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(origin));
            return build.TryPlaceObject();
        }

        private Table CreateTableDirect(string name, Vector2Int pos, int w, int h, int maxDiners)
        {
            var go = Track(new GameObject(name));
            var table = go.AddComponent<Table>();
            var so = CreateFurnitureSO(name + "_so", w, h, FurnitureCategory.Mesa,
                new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, maxDiners);
            table.Setup(so, pos, 0);
            return table;
        }

        private Chair CreateChairDirect(string name, Vector2Int pos)
        {
            var go = Track(new GameObject(name));
            var chair = go.AddComponent<Chair>();
            var so = CreateFurnitureSO(name + "_so", 1, 1, FurnitureCategory.Silla,
                new List<ZoneType> { ZoneType.Dining, ZoneType.Kitchen }, 2);
            chair.Setup(so, pos, 0);
            return chair;
        }

        private int GetCoins()
        {
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            return coinsField != null ? (int)coinsField.GetValue(economy) : -1;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private FurnitureSO CreateFurnitureSO(string id, int w, int h, FurnitureCategory category,
            List<ZoneType> zones, int maxDiners)
        {
            FurnitureSO so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.allowedZones = zones;
            so.maxDinersCapacity = maxDiners;
            so.cost = 100;
            so.sellPrice = 50;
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
            if (m != null) m.Invoke(mb, null);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            return type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(null) as T;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)?.SetValue(null, value);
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
            prop?.SetValue(null, value);
        }
    }
}
#endif
