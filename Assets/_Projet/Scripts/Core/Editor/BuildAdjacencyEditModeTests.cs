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
    /// VDC-L4-10 (GDD §14.1): construcción con grilla visible, adyacencia de muebles,
    /// invasión visual entre vecinos, aparatos de encimera compartiendo la casilla del mesón
    /// y validación del fantasma cuando una colocación cortaría rutas críticas.
    /// Usa mock polimórfico de <see cref="SaveManager"/> en memoria según regla R19.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_10_BUILD_ADJACENCY")]
    public sealed class BuildAdjacencyEditModeTests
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
        private FurnitureSO worktopSO;
        private FurnitureSO microwaveSO;
        private FurnitureSO millSO;
        private FurnitureSO processorSO;
        private FurnitureSO blockerSO;
        private FurnitureSO wideDecorSO;
        private FurnitureSO kitchenModuleSO;
        private FurnitureSO wideWallSO;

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

            var saveGo = Track(new GameObject("L410Adj_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var gridGo = Track(new GameObject("L410Adj_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            var economyGo = Track(new GameObject("L410Adj_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            var buildGo = Track(new GameObject("L410Adj_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            tableSO = CreateTestFurnitureSO("table_wood", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining });
            chairSO = CreateTestFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });
            worktopSO = CreateTestFurnitureSO("kitchen_worktop_test", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            worktopSO.workSurfaceSlots = 3;
            worktopSO.useKitchenModules = true;
            worktopSO.kitchenModuleWidth = 2;
            worktopSO.kitchenModuleDepth = 1;

            microwaveSO = CreateTestFurnitureSO("station_microondas", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            millSO = CreateTestFurnitureSO("station_molino", 1, 1, FurnitureCategory.EstacionCrafting, new List<ZoneType> { ZoneType.Kitchen });
            processorSO = CreateTestFurnitureSO("station_procesador", 1, 1, FurnitureCategory.EstacionCrafting, new List<ZoneType> { ZoneType.Kitchen });
            blockerSO = CreateTestFurnitureSO("test_blocker", 1, 1, FurnitureCategory.Decoracion, new List<ZoneType>());
            wideDecorSO = CreateTestFurnitureSO("test_wide_decor", 1, 1, FurnitureCategory.Decoracion, new List<ZoneType>(), CreateTestSprite(48, 48));
            wideWallSO = CreateTestFurnitureSO("test_wide_wall", 16, 1, FurnitureCategory.Decoracion, new List<ZoneType>());

            kitchenModuleSO = CreateTestFurnitureSO("station_test_low", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen }, CreateTestSprite(64, 64));
            kitchenModuleSO.useKitchenModules = true;
            kitchenModuleSO.kitchenModuleWidth = 1;
            kitchenModuleSO.kitchenModuleDepth = 1;
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                foreach (var obj in build.activeFurniture)
                    if (obj != null) Track(obj.gameObject);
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
            SetStaticPropertyBacking(typeof(DeliveryCounter), "Instance", previousDeliveryCounter);
        }

        // ------------------------------------------------------------------
        // 1. Adyacencia: dos muebles pegados conviven; nunca se enciman.
        // ------------------------------------------------------------------
        [Test]
        public void AdjacentFurniture_PlacedSideBySide_AndNeverOverlaps()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(12, 10)), "Dos mesas 2x2 contiguas deben poder colocarse sin error.");

            GridObject first = grid.GetCell(10, 10).occupyingObject;
            GridObject second = grid.GetCell(12, 10).occupyingObject;
            Assert.IsNotNull(first);
            Assert.IsNotNull(second);
            Assert.AreNotSame(first, second);
            Assert.AreSame(first, grid.GetCell(11, 10).occupyingObject);
            Assert.AreSame(second, grid.GetCell(13, 10).occupyingObject);

            // La misma casilla se rechaza (fantasma rojo y sin colocación).
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(11, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "Una casilla ya ocupada debe marcarse inválida.");
            Assert.IsFalse(build.TryPlaceObject(), "Nunca deben encimarse dos muebles en la misma casilla.");
            Assert.AreSame(first, grid.GetCell(11, 10).occupyingObject, "La ocupación original no debe alterarse.");

            // La ocupación de grilla jamás se roba a otro objeto.
            grid.SetOccupancy(10, 10, 2, 2, second, true);
            Assert.AreSame(first, grid.GetCell(10, 10).occupyingObject, "SetOccupancy debe conservar al dueño de la casilla.");
        }

        // ------------------------------------------------------------------
        // 2. El dibujo visible no invade la casilla del vecino.
        // ------------------------------------------------------------------
        [Test]
        public void VisibleDrawing_StaysInsideFootprint_ForKitchenModules()
        {
            var measured = KitchenModuleRules.ComputeModuleSize(kitchenModuleSO,
                kitchenModuleSO.shopIcon.bounds, 1, grid.cellSize, false);
            Assert.Greater(measured.x, 0f);
            Assert.LessOrEqual(measured.x, grid.cellSize);
            Assert.IsTrue(PlaceAt(kitchenModuleSO, new Vector2Int(10, 5)));
            Assert.IsTrue(PlaceAt(kitchenModuleSO, new Vector2Int(11, 5)));

            GridObject left = grid.GetCell(10, 5).occupyingObject;
            GridObject right = grid.GetCell(11, 5).occupyingObject;
            Assert.IsNotNull(left);
            Assert.IsNotNull(right);

            Bounds leftBounds = left.GetVisibleWorldBounds();
            Bounds rightBounds = right.GetVisibleWorldBounds();
            Assert.Greater(leftBounds.size.x, 0f);
            Assert.Greater(rightBounds.size.x, 0f);
            Assert.LessOrEqual(leftBounds.size.x, 1f + 0.05f,
                "ComputeModuleSize debe limitar el ancho visible de un módulo 1x1 a su huella.");
            Assert.LessOrEqual(rightBounds.size.x, 1f + 0.05f,
                "ComputeModuleSize debe limitar el ancho visible de un módulo 1x1 a su huella.");

            float horizontalOverlap = Mathf.Min(leftBounds.max.x, rightBounds.max.x) - Mathf.Max(leftBounds.min.x, rightBounds.min.x);
            Assert.LessOrEqual(horizontalOverlap, 0.05f,
                "Dos módulos contiguos no deben solaparse visualmente.");
        }

        [Test]
        public void MicrowaveAndCoffeeMaker_RequireSurface_ReleaseAndRemount()
        {
            var pos = new Vector2Int(10, 5);
            var coffee = CreateTestFurnitureSO("station_cafetera", 1, 1, FurnitureCategory.Cocina,
                new List<ZoneType> { ZoneType.Kitchen });
            worktopSO.workSurfaceSlots = 2;
            Assert.IsFalse(PlaceAt(microwaveSO, pos));
            Assert.IsFalse(PlaceAt(coffee, pos));
            Assert.IsTrue(PlaceAt(worktopSO, pos));
            var host = grid.GetCell(pos.x, pos.y).occupyingObject as KitchenWorkSurface;
            Assert.IsTrue(host != null);
            Assert.IsTrue(PlaceAt(microwaveSO, pos));
            Assert.IsTrue(PlaceAt(coffee, pos + Vector2Int.right));
            Assert.IsFalse(PlaceAt(millSO, pos));
            var microwave = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            var maker = build.activeFurniture.Find(o => o != null && o.furnitureData == coffee);
            Assert.IsTrue(microwave != null && maker != null);
            Assert.AreSame(host, microwave.SurfaceHost);
            Assert.AreSame(host, maker.SurfaceHost);
            Assert.AreNotEqual(microwave.SurfaceSlot, maker.SurfaceSlot);
            Assert.LessOrEqual(microwave.GetVisibleWorldBounds().max.x, maker.GetVisibleWorldBounds().min.x);
            Assert.AreSame(host, grid.GetCell(11, 5).occupyingObject);
            Assert.IsTrue(build.StoreObject(host));
            foreach (var item in new[] { microwave, maker })
            {
                Assert.IsTrue(item != null && item.AwaitingSurface && item.SurfaceHost == null);
                Assert.IsTrue(build.activeFurniture.Contains(item));
            }
            Assert.IsTrue(grid.IsAreaAvailable(10, 5, 2, 1));
            var next = new Vector2Int(16, 5);
            Assert.IsTrue(PlaceAt(worktopSO, next));
            build.StartMovingObject(microwave);
            build.UpdateHoverPosition(grid.GridToWorld(next));
            Assert.IsTrue(build.TryPlaceObject());
            Assert.AreSame(grid.GetCell(16, 5).occupyingObject, microwave.SurfaceHost);
            Assert.IsFalse(microwave.AwaitingSurface);
            Assert.IsTrue(maker.AwaitingSurface);
        }

        [Test]
        public void StarterCountertops_KeepCanonicalCellsAndAisle()
        {
            foreach (var id in new[] { "station_procesador", "station_molino", "station_microondas" })
            {
                var data = Resources.Load<FurnitureSO>("Furniture/" + id);
                Assert.IsTrue(data != null && data.requiresWorkSurface, id);
                var pos = KitchenLayoutPlan.PositionOf(id);
                var item = CreateGridObjectDirect(data, pos);
                build.activeFurniture.Add(item);
                Assert.IsTrue(build.EnsureCountertopSupport(item), id);
                Assert.IsTrue(item.SurfaceHost != null);
                Assert.AreSame(item.SurfaceHost, grid.GetCell(pos.x, pos.y).occupyingObject);
                Assert.AreEqual(pos, item.gridPosition);
                Assert.AreEqual(1, item.SurfaceHost.CurrentSizeX);
            }
            Assert.IsTrue(grid.IsAreaAvailable(8, 2, 16, 3));
            Assert.IsTrue(grid.IsAreaAvailable(13, 5, 1, 1));
        }

        [Test]
        public void DiningRepair_AutoDetectsFourAdjacentSeatsPerTable()
        {
            var root = Track(new GameObject("DiningGrid"));
            VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ApplyDiningPlan(root);
            var tables = root.GetComponentsInChildren<Table>();
            foreach (var table in tables) table.chairs.Clear();
            foreach (var chair in root.GetComponentsInChildren<Chair>())
            {
                chair.attachedTable = null;
                chair.RegisterWithGrid();
            }
            foreach (var table in tables)
            {
                table.AutoDetectAdjacentChairs();
                Assert.AreEqual(4, table.chairs.Count, table.name);
                foreach (var chair in table.chairs)
                {
                    Assert.AreSame(table, chair.attachedTable);
                    Assert.IsTrue(chair.name.StartsWith($"chair_{table.tableNumber}_"), chair.name);
                    if (chair.gridPosition.y < table.gridPosition.y)
                        Assert.AreEqual("chair_wood_back", chair.GetComponent<SpriteRenderer>().sprite.name);
                }
            }
        }

        [Test]
        public void DiningRepair_IsIdempotentAndPreservesUnrelatedChildren()
        {
            var root = Track(new GameObject("DiningRepair"));
            var extra = new GameObject("Extra", typeof(Table));
            extra.transform.SetParent(root.transform);
            var keep = new GameObject("Keep");
            keep.transform.SetParent(extra.transform);
            VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ApplyDiningPlan(root);
            int count = root.GetComponentsInChildren<Transform>(true).Length;
            VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ApplyDiningPlan(root);
            Assert.AreEqual(count, root.GetComponentsInChildren<Transform>(true).Length);
            Assert.IsTrue(keep != null && extra == null);
            Assert.AreEqual(4, root.GetComponentsInChildren<Table>(true).Length);
            Assert.AreEqual(16, root.GetComponentsInChildren<Chair>(true).Length);
            foreach (var seat in DiningLayoutPlan.Chairs)
            {
                var spec = DiningLayoutPlan.FindTable(seat.tableId);
                var child = root.transform.Find($"Table_{spec.origin.x}_{spec.origin.y}/{seat.id}");
                Assert.IsTrue(child != null);
                var chair = child.GetComponent<Chair>();
                Assert.AreEqual(seat.cell, chair.gridPosition);
                Assert.AreEqual(DiningLayoutPlan.RotationDegreesFor(seat.side), chair.rotationDegrees);
                Assert.AreEqual(spec.tableNumber, chair.attachedTable.tableNumber);
            }
            foreach (var decor in DiningLayoutPlan.Decorations)
                Assert.IsTrue(root.transform.Find(decor.id).GetComponent<SpriteRenderer>().sprite != null, decor.id);
        }

        [Test]
        public void VisibleDrawing_ThatInvadesNeighbourCell_IsRejected()
        {
            // Un mueble 1x1 con dibujo 3x3 cubre el centro de la casilla vecina.
            Assert.IsTrue(PlaceAt(wideDecorSO, new Vector2Int(10, 10)));

            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(11, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "El centro de la casilla vecina está cubierto por el dibujo del mueble contiguo.");
            Assert.IsFalse(build.TryPlaceObject());

            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(13, 10)));
            Assert.IsTrue(build.IsCurrentPosValid, "Más allá del dibujo del vecino sí debe permitirse colocar.");

            // Simétrico: el fantasma ancho tampoco puede invadir una casilla ocupada.
            Assert.IsTrue(PlaceAt(chairSO, new Vector2Int(18, 10)));
            build.SelectFurnitureToBuild(wideDecorSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(19, 10)));
            Assert.IsFalse(build.IsCurrentPosValid, "El dibujo del fantasma no debe cubrir una casilla ocupada.");
        }

        // ------------------------------------------------------------------
        // 3. Aparatos de encimera sobre el mesón, compartiendo su casilla.
        // ------------------------------------------------------------------
        [Test]
        public void CountertopAppliances_ShareWorktopCell_InsteadOfFloor()
        {
            Assert.IsTrue(PlaceAt(worktopSO, new Vector2Int(10, 5)));
            KitchenWorkSurface worktop = grid.GetCell(10, 5).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop, "El mesón debe ser un KitchenWorkSurface registrado en (10,5).");

            var appliances = new List<GridObject>();
            foreach (FurnitureSO applianceSO in new[] { microwaveSO, millSO, processorSO })
            {
                build.SelectFurnitureToBuild(applianceSO);
                build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 5)));
                Assert.IsTrue(build.IsCurrentPosValid, $"'{applianceSO.furnitureID}' debe poder colocarse sobre el mesón.");
                Assert.IsTrue(build.TryPlaceObject(), $"'{applianceSO.furnitureID}' debe montarse sobre el mesón.");

                GridObject mounted = build.activeFurniture.Find(o => o != null && o.furnitureData == applianceSO);
                Assert.IsNotNull(mounted, $"'{applianceSO.furnitureID}' debe existir como mueble activo.");
                Assert.AreSame(worktop, mounted.SurfaceHost, $"'{applianceSO.furnitureID}' debe apoyarse en el mesón.");
                Assert.AreEqual(worktop.gridPosition, mounted.gridPosition,
                    $"'{applianceSO.furnitureID}' debe compartir la casilla del mesón, no ocupar una propia.");
                Assert.IsFalse(mounted.AwaitingSurface);
                appliances.Add(mounted);
            }

            Assert.AreSame(worktop, grid.GetCell(10, 5).occupyingObject, "El mesón sigue siendo el dueño de la casilla.");
            Assert.AreSame(worktop, grid.GetCell(11, 5).occupyingObject, "El mesón sigue siendo el dueño de la casilla.");

            var usedSlots = new HashSet<int>();
            foreach (GridObject appliance in appliances) usedSlots.Add(appliance.SurfaceSlot);
            Assert.AreEqual(appliances.Count, usedSlots.Count, "Cada aparato debe ocupar una plaza distinta del mesón.");
        }

        [Test]
        public void SocketHost_AlCargarNoBorraElAparatoMontado()
        {
            GridObject mesonAnfitrion = CreateGridObjectDirect(worktopSO, new Vector2Int(15, 5));
            FurnitureSocketHost anfitrion = mesonAnfitrion.gameObject.AddComponent<FurnitureSocketHost>();
            anfitrion.EnsureSockets(false);
            string plaza = anfitrion.GetSlotIds()[0];
            GridObject molino = CreateGridObjectDirect(millSO, new Vector2Int(15, 5));
            Assert.IsTrue(anfitrion.MountGridObject(molino, plaza));

            Assert.AreEqual(0, anfitrion.PopulateSurfaceSlotsSaveEntry().slots.Count,
                "El aparato se guarda con los muebles, no como adorno de la cubierta.");

            // Partida guardada por una versión anterior: el aparato quedó anotado como adorno.
            var vieja = new VillaDelChef.Save.SurfaceSlotHostSaveEntry
            {
                hostName = mesonAnfitrion.name,
                slots = new List<VillaDelChef.Save.SurfaceSlotItemSaveEntry>
                {
                    new VillaDelChef.Save.SurfaceSlotItemSaveEntry { slotId = plaza, itemKind = "Prop", itemID = molino.name }
                }
            };
            anfitrion.RestoreSurfaceSlotsFromEntry(vieja);

            Assert.IsTrue(molino != null, "Cargar la partida no puede destruir el aparato del jugador.");
            Assert.AreSame(molino.gameObject, anfitrion.GetOccupant(plaza));
        }

        [Test]
        public void SocketHost_MountsApplianceOnHostCell_WithoutOwningFloorCell()
        {
            GridObject hostObject = CreateGridObjectDirect(worktopSO, new Vector2Int(15, 5));
            FurnitureSocketHost socketHost = hostObject.gameObject.AddComponent<FurnitureSocketHost>();
            socketHost.EnsureSockets(false);
            List<string> slotIds = socketHost.GetSlotIds();
            Assert.Greater(slotIds.Count, 0);

            GridObject mill = CreateGridObjectDirect(millSO, new Vector2Int(15, 5));
            Assert.AreSame(hostObject, grid.GetCell(15, 5).occupyingObject, "La casilla sigue siendo del mueble anfitrión.");

            Assert.IsTrue(socketHost.MountGridObject(mill, slotIds[0]), "El aparato debe montarse en el socket del mesón.");
            Assert.AreSame(socketHost, mill.SocketSurfaceHost);
            Assert.AreEqual(hostObject.gridPosition, mill.gridPosition, "El aparato comparte la casilla del anfitrión.");
            Assert.AreSame(hostObject, grid.GetCell(15, 5).occupyingObject, "El aparato montado no debe adueñarse de la casilla.");
        }

        // ------------------------------------------------------------------
        // 4. Rechazo de posiciones que cortan rutas críticas (fantasma rojo).
        // ------------------------------------------------------------------
        [Test]
        public void CriticalPath_Table_IsRejectedWhenLastAccessGapIsClosed()
        {
            Assert.IsTrue(PlaceAt(tableSO, new Vector2Int(10, 10)));
            Table table = grid.GetCell(10, 10).occupyingObject as Table;
            Assert.IsNotNull(table);

            Vector2Int gap = new Vector2Int(10, 9);
            foreach (Vector2Int cell in FootprintPerimeter(new Vector2Int(10, 10), 2, 2))
            {
                if (cell == gap) continue;
                PlaceBlockerDirectly(cell.x, cell.y);
            }

            build.SelectFurnitureToBuild(blockerSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(20, 12)));
            Assert.IsTrue(build.IsCurrentPosValid, "Una casilla libre lejos del anillo debe seguir siendo válida.");

            build.UpdateHoverPosition(grid.GridToWorld(gap));
            Assert.IsFalse(build.IsCurrentPosValid, "Cerrar el último acceso a la mesa debe pintar el fantasma rojo.");
            Assert.IsFalse(build.TryPlaceObject(), "No debe colocarse un mueble que deja la mesa sin camino.");
        }

        [Test]
        public void CriticalPath_KitchenStation_IsRejectedWhenLastAccessGapIsClosed()
        {
            FurnitureSO stationSO = CreateTestFurnitureSO("station_test_oven", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            // Sin ancho modular explícito una cocina genérica ocupa al menos 2x2.
            stationSO.kitchenModuleWidth = 1;
            stationSO.kitchenModuleDepth = 1;
            Assert.AreEqual(Vector2Int.one, KitchenModuleRules.Dimensions(stationSO));
            Assert.IsTrue(PlaceAt(stationSO, new Vector2Int(10, 6)));
            Assert.IsNotNull(grid.GetCell(10, 6).occupyingObject);

            Vector2Int gap = new Vector2Int(10, 7);
            foreach (Vector2Int cell in FootprintPerimeter(new Vector2Int(10, 6), 1, 1))
            {
                if (cell == gap) continue;
                PlaceBlockerDirectly(cell.x, cell.y);
            }

            build.SelectFurnitureToBuild(blockerSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(20, 12)));
            Assert.IsTrue(build.IsCurrentPosValid, "Con el acceso libre se puede construir lejos del horno.");
            Assert.IsFalse(build.IsNavigationSafeForPlacement(gap.x, gap.y, 1, 1));
            build.UpdateHoverPosition(grid.GridToWorld(gap));
            Assert.IsFalse(build.IsCurrentPosValid, "Cerrar el último acceso a la estación debe pintar el fantasma rojo.");
            Assert.IsFalse(build.TryPlaceObject(), "No debe colocarse un mueble que deja la estación sin camino.");
        }

        [Test]
        public void CriticalPath_KitchenDoor_IsRejectedWhenDiningApproachIsClosed()
        {
            // La escena real tiene el tabique y=6 con la puerta en x=13 (R15): se simula
            // el tabique para que la puerta sea el único paso cocina <-> comedor.
            for (int x = 8; x <= 23; x++)
            {
                if (x == 13) continue;
                PlaceBlockerDirectly(x, 6);
            }
            PlaceBlockerDirectly(12, 7);
            PlaceBlockerDirectly(14, 7);

            build.SelectFurnitureToBuild(blockerSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(13, 8)));
            Assert.IsFalse(build.IsCurrentPosValid, "Cerrar el acceso del comedor a la puerta de cocina debe invalidar la posición.");
            Assert.IsFalse(build.TryPlaceObject(), "No debe colocarse un mueble que aísla la puerta de la cocina.");
        }

        [Test]
        public void CriticalPath_Entrance_IsRejectedWhenSealedFromRestaurant()
        {
            build.SelectFurnitureToBuild(wideWallSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(8, 14)));
            Assert.IsFalse(build.IsCurrentPosValid, "Un muro completo frente a la entrada debe invalidarse.");
            Assert.IsFalse(build.TryPlaceObject(), "No debe sellarse la entrada del restaurante.");

            build.SelectFurnitureToBuild(blockerSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(10, 14)));
            Assert.IsTrue(build.IsCurrentPosValid, "Un bloqueo parcial no debe cortar la entrada.");
        }

        // ------------------------------------------------------------------
        // 5. Grilla visible solo dentro del modo construcción.
        // ------------------------------------------------------------------
        [Test]
        public void BuildGrid_IsVisibleOnlyInBuildMode()
        {
            Assert.IsFalse(build.isBuildMode);
            Assert.IsFalse(build.IsBuildGridVisible, "La grilla no debe verse fuera del modo construcción.");

            build.SetBuildMode(true);
            Assert.IsTrue(build.isBuildMode);
            Assert.IsTrue(build.IsBuildGridVisible, "La grilla debe verse al entrar al modo construcción.");
            Assert.IsNotNull(build.BuildGridOverlay);
            Assert.Greater(build.BuildGridOverlay.GetComponentsInChildren<LineRenderer>(true).Length, 0);

            build.SetBuildMode(false);
            Assert.IsFalse(build.IsBuildGridVisible, "La grilla debe ocultarse al salir del modo construcción.");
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

        private GridObject CreateGridObjectDirect(FurnitureSO furniture, Vector2Int origin)
        {
            var go = Track(new GameObject($"Direct_{furniture.furnitureID}_{origin.x}_{origin.y}"));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = furniture.shopIcon;
            var gridObj = go.AddComponent<GridObject>();
            gridObj.furnitureData = furniture;
            gridObj.Setup(furniture, origin, 0);
            return gridObj;
        }

        private GridObject PlaceBlockerDirectly(int x, int y)
        {
            var go = Track(new GameObject($"Blocker_{x}_{y}"));
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = CreateTestSprite(16, 16);
            var gridObj = go.AddComponent<GridObject>();
            gridObj.furnitureData = blockerSO;
            gridObj.Setup(blockerSO, new Vector2Int(x, y), 0);
            return gridObj;
        }

        private static List<Vector2Int> FootprintPerimeter(Vector2Int origin, int sizeX, int sizeY)
        {
            var cells = new List<Vector2Int>();
            for (int x = origin.x; x < origin.x + sizeX; x++)
            {
                cells.Add(new Vector2Int(x, origin.y - 1));
                cells.Add(new Vector2Int(x, origin.y + sizeY));
            }
            for (int y = origin.y; y < origin.y + sizeY; y++)
            {
                cells.Add(new Vector2Int(origin.x - 1, y));
                cells.Add(new Vector2Int(origin.x + sizeX, y));
            }
            return cells;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones, Sprite sprite = null)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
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

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            var tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.Apply();
            Track(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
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
