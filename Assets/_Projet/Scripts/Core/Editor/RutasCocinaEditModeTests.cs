#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public class RutasCocinaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override bool SaveGame() => false;
        }

        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags PrivateStatic = BindingFlags.NonPublic | BindingFlags.Static;
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<Object> createdAssets = new List<Object>();

        private GridManager grid;
        private BuildManager build;
        private WorkerManager workerManager;
        private CustomerManager customerManager;
        private MockSaveManager saveManager;

        private T Create<T>(string name = null) where T : Component
        {
            var go = new GameObject(string.IsNullOrEmpty(name) ? typeof(T).Name : name);
            createdObjects.Add(go);
            return go.AddComponent<T>();
        }

        private static void SetPublicInstance<T>(T value)
        {
            typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, value);
        }

        private static void SetSaveManagerInstance(SaveManager value)
        {
            typeof(SaveManager).GetField("_instance", PrivateStatic)?.SetValue(null, value);
        }

        private static void DestroyExistingSingleton<T>(T instance) where T : Component
        {
            if (instance != null && instance.gameObject != null)
            {
                Object.DestroyImmediate(instance.gameObject);
            }
        }

        [SetUp]
        public void SetUp()
        {
            DestroyExistingSingleton(GridManager.Instance);
            DestroyExistingSingleton(BuildManager.Instance);
            DestroyExistingSingleton(WorkerManager.Instance);
            DestroyExistingSingleton(CustomerManager.Instance);
            DestroyExistingSingleton(PlayerController.Instance);
            DestroyExistingSingleton(SaveManager.ExistingInstance);

            SetPublicInstance<GridManager>(null);
            SetPublicInstance<BuildManager>(null);
            SetPublicInstance<WorkerManager>(null);
            SetPublicInstance<CustomerManager>(null);
            SetPublicInstance<PlayerController>(null);
            SetSaveManagerInstance(null);

            var saveGo = new GameObject("MockSaveManager");
            saveGo.SetActive(false);
            createdObjects.Add(saveGo);
            saveManager = saveGo.AddComponent<MockSaveManager>();
            saveManager.CurrentSave = new SaveData { hasStartedGame = true };
            SetSaveManagerInstance(saveManager);

            grid = Create<GridManager>("GridManager");
            SetPublicInstance(grid);
            grid.InitializeGrid();

            build = Create<BuildManager>("BuildManager");
            SetPublicInstance(build);

            workerManager = Create<WorkerManager>("WorkerManager");
            SetPublicInstance(workerManager);

            customerManager = Create<CustomerManager>("CustomerManager");
            SetPublicInstance(customerManager);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();

                for (int i = createdAssets.Count - 1; i >= 0; i--)
                {
                    if (createdAssets[i] != null)
                    {
                        Object.DestroyImmediate(createdAssets[i]);
                    }
                }
                createdAssets.Clear();
            }
            finally
            {
                SetPublicInstance<GridManager>(null);
                SetPublicInstance<BuildManager>(null);
                SetPublicInstance<WorkerManager>(null);
                SetPublicInstance<CustomerManager>(null);
                SetPublicInstance<PlayerController>(null);
                SetSaveManagerInstance(null);
            }
        }

        private void SetupCanonicalKitchenPartitionWalls()
        {
            // Muro divisor cocina/comedor en y = 6 (x = 8..23), dejando abierta la puerta de vaivén en (13, 6).
            for (int x = 8; x <= 23; x++)
            {
                if (x == 13)
                {
                    grid.UnblockDoorwayCell(13, 6);
                }
                else
                {
                    var cell = grid.GetCell(x, 6);
                    cell.isStaticObstacle = true;
                    cell.isWalkable = false;
                }
            }
        }

        private static Vector2Int ResolveCanonicalSize(string id)
        {
            switch (id)
            {
                case "stove_01":
                case "grill_01":
                case "station_horno_industrial":
                case "kitchen_worktop":
                case "station_fregadero":
                case "station_mesaamasado":
                case "station_refrigerador":
                    return new Vector2Int(2, 1);
                case "counter_delivery":
                    return new Vector2Int(3, 1);
                default:
                    return new Vector2Int(1, 1);
            }
        }

        private GridObject PlaceKitchenFurniture(string id, Vector2Int pos, int sizeX, int sizeY, bool blocksWalkability = true)
        {
            var furn = ScriptableObject.CreateInstance<FurnitureSO>();
            furn.furnitureID = id;
            furn.sizeX = sizeX;
            furn.sizeY = sizeY;
            createdAssets.Add(furn);

            var go = new GameObject($"Station_{id}_{pos.x}_{pos.y}");
            createdObjects.Add(go);
            GridObject obj = id == "counter_delivery"
                ? go.AddComponent<DeliveryCounter>()
                : go.AddComponent<GridObject>();

            obj.furnitureData = furn;
            obj.blocksWalkability = blocksWalkability;
            obj.gridPosition = pos;
            go.transform.position = grid.GridToWorld(pos, sizeX, sizeY);
            grid.SetOccupancy(pos.x, pos.y, sizeX, sizeY, obj, blocksWalkability);
            build.activeFurniture.Add(obj);
            return obj;
        }

        private List<GridObject> BuildCanonicalKitchen16x6()
        {
            SetupCanonicalKitchenPartitionWalls();
            var placed = new List<GridObject>();
            foreach (var slot in KitchenLayoutPlan.Slots)
            {
                Vector2Int size = ResolveCanonicalSize(slot.id);
                placed.Add(PlaceKitchenFurniture(slot.id, slot.position, size.x, size.y, true));
            }
            return placed;
        }

        [Test]
        public void Ayudante_LlegaACadaEstacion16x6PorCasillaDeAccesoSinAtravesarMuebles()
        {
            List<GridObject> stations = BuildCanonicalKitchen16x6();
            Vector2Int helperIdle = KitchenLayoutPlan.AisleProbe;

            foreach (var station in stations)
            {
                List<Vector2Int> path = GridPathfinding.FindPath(helperIdle, station);
                Assert.NotNull(path, $"No hay ruta desde {helperIdle} hacia {station.furnitureData.furnitureID} en {station.gridPosition}");
                Assert.IsNotEmpty(path, $"La ruta hacia {station.furnitureData.furnitureID} no debe ser vacía desde {helperIdle}");

                foreach (var step in path)
                {
                    Assert.IsTrue(grid.IsWalkable(step.x, step.y), $"Paso {step} atraviesa una celda no transitable");
                    Assert.IsNull(grid.GetCell(step.x, step.y).occupyingObject, $"Paso {step} atraviesa el mueble {grid.GetCell(step.x, step.y).occupyingObject?.name}");
                }

                Vector2Int accessCell = path[path.Count - 1];
                int dx = accessCell.x - station.gridPosition.x;
                int dy = accessCell.y - station.gridPosition.y;
                bool isOrthogonalPerimeter =
                    (dx >= 0 && dx < station.CurrentSizeX && (dy == -1 || dy == station.CurrentSizeY)) ||
                    (dy >= 0 && dy < station.CurrentSizeY && (dx == -1 || dx == station.CurrentSizeX));

                Assert.IsTrue(isOrthogonalPerimeter, $"El acceso {accessCell} no corresponde al perímetro ortogonal de {station.furnitureData.furnitureID}");
            }
        }

        [Test]
        public void Ayudante_NoSeQuedaAtascadoEnPuertaVaiven_13_6_NiEnPasilloCentral()
        {
            BuildCanonicalKitchen16x6();

            var doorGo = new GameObject("Door_Kitchen_13_6");
            createdObjects.Add(doorGo);
            doorGo.transform.position = grid.GridToWorld(new Vector2Int(13, 6));
            var door = doorGo.AddComponent<DoorController>();
            typeof(DoorController).GetMethod("Awake", PrivateInstance)?.Invoke(door, null);
            var doorCol = doorGo.GetComponent<BoxCollider2D>();
            Assert.NotNull(door);
            Assert.NotNull(doorCol);
            Assert.IsTrue(doorCol.isTrigger, "La puerta de vaivén debe ser trigger para no bloquear físicamente");

            for (int x = 8; x <= 23; x++)
            {
                for (int y = 2; y <= 4; y++)
                {
                    Assert.IsTrue(grid.IsWalkable(x, y), $"El pasillo central ({x},{y}) debe permanecer libre y transitable");
                }
            }

            Assert.IsTrue(grid.IsWalkable(13, 6), "La puerta de vaivén (13,6) debe ser transitable");

            var worker = Create<WorkerController>("Helper_DoorTest");
            workerManager.activeWorkers.Add(worker);
            Vector2Int kitchenOrigin = new Vector2Int(16, 4);
            Vector2Int diningTarget = new Vector2Int(13, 8);
            worker.transform.position = grid.GridToWorld(kitchenOrigin);

            // El ayudante (sin filtro de clientes) encuentra ruta cruzando el pasillo central y la puerta (13,6)
            List<Vector2Int> pathToDining = GridPathfinding.FindPath(kitchenOrigin, diningTarget);
            Assert.NotNull(pathToDining, "El ayudante debe encontrar ruta hacia el comedor sin filtro de clientes");
            Assert.IsNotEmpty(pathToDining, "La ruta del ayudante hacia el comedor no debe estar vacía");
            Assert.AreEqual(diningTarget, pathToDining[pathToDining.Count - 1]);
            Assert.IsTrue(pathToDining.Contains(new Vector2Int(13, 6)), "La ruta hacia el comedor debe cruzar la puerta (13,6)");
            Assert.IsTrue(pathToDining.Exists(p => p.y >= 2 && p.y <= 4), "La ruta debe transitar por el pasillo central");
            foreach (var step in pathToDining)
            {
                Assert.IsTrue(grid.IsWalkable(step.x, step.y), $"Paso {step} hacia comedor debe ser transitable");
            }

            List<Vector2Int> pathBackToKitchen = GridPathfinding.FindPath(diningTarget, kitchenOrigin);
            Assert.NotNull(pathBackToKitchen, "El ayudante debe encontrar ruta de regreso a la cocina por (13,6)");
            Assert.IsNotEmpty(pathBackToKitchen);
            Assert.AreEqual(kitchenOrigin, pathBackToKitchen[pathBackToKitchen.Count - 1]);
            Assert.IsTrue(pathBackToKitchen.Contains(new Vector2Int(13, 6)), "La ruta de regreso debe cruzar la puerta (13,6)");
            foreach (var step in pathBackToKitchen)
            {
                Assert.IsTrue(grid.IsWalkable(step.x, step.y), $"Paso {step} de regreso debe ser transitable");
            }
        }

        [Test]
        public void JugadorYAyudante_NoSeBloqueanMutuamenteEnPasillo()
        {
            var player = Create<PlayerController>("Player");
            typeof(PlayerController).GetMethod("Awake", PrivateInstance)?.Invoke(player, null);
            SetPublicInstance(player);
            var playerCol = player.GetComponent<CircleCollider2D>();
            Assert.NotNull(playerCol);

            var workerA = Create<WorkerController>("WorkerA");
            var workerB = Create<WorkerController>("WorkerB");
            workerManager.activeWorkers.Add(workerA);
            workerManager.activeWorkers.Add(workerB);

            var ensurePhysics = typeof(WorkerController).GetMethod("EnsureNavigationPhysics", PrivateInstance);
            var ignoreWorkersOnPlayer = typeof(PlayerController).GetMethod("IgnoreWorkerCollisions", PrivateInstance);
            Assert.NotNull(ensurePhysics);
            Assert.NotNull(ignoreWorkersOnPlayer);

            ensurePhysics.Invoke(workerA, null);
            ensurePhysics.Invoke(workerB, null);
            ignoreWorkersOnPlayer.Invoke(player, null);

            var workerACol = workerA.GetComponent<CircleCollider2D>();
            var workerBCol = workerB.GetComponent<CircleCollider2D>();
            Assert.NotNull(workerACol);
            Assert.NotNull(workerBCol);

            Assert.IsTrue(Physics2D.GetIgnoreCollision(playerCol, workerACol), "Jugador y ayudante A deben ignorar colisiones físicas entre sí");
            Assert.IsTrue(Physics2D.GetIgnoreCollision(playerCol, workerBCol), "Jugador y ayudante B deben ignorar colisiones físicas entre sí");
            Assert.IsTrue(Physics2D.GetIgnoreCollision(workerACol, workerBCol), "Dos ayudantes no deben bloquearse mutuamente en el pasillo");
        }

        [Test]
        public void Ayudante_SaleAlComedorParaLlevarPlatosOLimpiarMesasYVuelve()
        {
            BuildCanonicalKitchen16x6();
            var table = PlaceKitchenFurniture("table_wood", new Vector2Int(10, 10), 2, 2, true);

            Vector2Int idlePos = new Vector2Int(16, 4);
            Vector2Int counterPos = new Vector2Int(20, 1);

            // 1. Cocina -> Mostrador de despacho
            List<Vector2Int> toCounter = GridPathfinding.FindPath(idlePos, counterPos);
            Assert.NotNull(toCounter);
            Assert.IsNotEmpty(toCounter);

            // 2. Mostrador -> Mesa en comedor (cruzando puerta 13,6)
            List<Vector2Int> toTable = GridPathfinding.FindPath(toCounter[toCounter.Count - 1], table);
            Assert.NotNull(toTable);
            Assert.IsTrue(toTable.Contains(new Vector2Int(13, 6)), "Para llevar platos o limpiar mesas en el comedor debe cruzar la puerta (13,6)");

            // 3. Mesa en comedor -> Regreso a cocina (idlePos) cruzando puerta 13,6
            List<Vector2Int> backToKitchen = GridPathfinding.FindPath(toTable[toTable.Count - 1], idlePos);
            Assert.NotNull(backToKitchen);
            Assert.IsTrue(backToKitchen.Contains(new Vector2Int(13, 6)), "Para volver del comedor a la cocina debe cruzar la puerta (13,6)");
            Assert.AreEqual(idlePos, backToKitchen[backToKitchen.Count - 1]);
        }

        private void AssertValidReplannedPath(List<Vector2Int> newPath, Vector2Int blockedCell, GridObject targetStation, string ownerLabel)
        {
            Assert.NotNull(newPath, $"{ownerLabel} debe recalcular una ruta válida cuando se coloca un mueble nuevo");
            Assert.IsNotEmpty(newPath, $"{ownerLabel} debe obtener pasos válidos tras recalcular");
            Assert.IsFalse(newPath.Contains(blockedCell), $"{ownerLabel} no debe atravesar la casilla recién bloqueada {blockedCell}");

            foreach (var step in newPath)
            {
                Assert.IsTrue(grid.IsWalkable(step.x, step.y), $"{ownerLabel}: el paso recalculado {step} debe ser transitable");
            }

            Vector2Int accessCell = newPath[newPath.Count - 1];
            int dx = accessCell.x - targetStation.gridPosition.x;
            int dy = accessCell.y - targetStation.gridPosition.y;
            bool isOrthogonalPerimeter =
                (dx >= 0 && dx < targetStation.CurrentSizeX && (dy == -1 || dy == targetStation.CurrentSizeY)) ||
                (dy >= 0 && dy < targetStation.CurrentSizeY && (dx == -1 || dx == targetStation.CurrentSizeX));
            Assert.IsTrue(isOrthogonalPerimeter, $"{ownerLabel}: el destino recalculado {accessCell} debe quedar en el perímetro de {targetStation.furnitureData.furnitureID}");
        }

        [Test]
        public void MuebleNuevoEnCocina_AyudanteRecalculaRuta_WorkerYKitchenActor()
        {
            BuildCanonicalKitchen16x6();

            var stove = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == "stove_01");
            Assert.NotNull(stove);

            // Parte A: WorkerController detecta celda no transitable y recalcula ruta válida hacia stove.gridPosition
            var worker = Create<WorkerController>("Helper_Replan");
            workerManager.activeWorkers.Add(worker);
            Vector2Int workerStart = new Vector2Int(16, 3);
            worker.transform.position = grid.GridToWorld(workerStart);

            List<Vector2Int> initialPath = GridPathfinding.FindPath(grid.WorldToGrid(worker.transform.position), stove.gridPosition);
            Assert.NotNull(initialPath);
            Assert.Greater(initialPath.Count, 2);
            Vector2Int cellToBlock = initialPath[initialPath.Count - 2];

            PlaceKitchenFurniture("new_obstacle_1", cellToBlock, 1, 1, true);
            Assert.IsFalse(grid.IsWalkable(cellToBlock.x, cellToBlock.y), "La casilla bloqueada debe quedar no transitable para disparar el recálculo en WorkerController");

            List<Vector2Int> workerReplannedPath = GridPathfinding.FindPath(grid.WorldToGrid(worker.transform.position), stove.gridPosition);
            AssertValidReplannedPath(workerReplannedPath, cellToBlock, stove, "WorkerController");

            // Parte B: KitchenActor detecta celda no transitable y recalcula ruta válida hacia el GridObject stove
            var workerActor = worker.GetComponent<KitchenActor>();
            if (workerActor == null) workerActor = worker.gameObject.AddComponent<KitchenActor>();
            Assert.NotNull(workerActor);
            worker.transform.position = grid.GridToWorld(new Vector2Int(16, 4));
            List<Vector2Int> actorInitialPath = GridPathfinding.FindPath(grid.WorldToGrid(worker.transform.position), stove);
            Assert.NotNull(actorInitialPath);
            Assert.Greater(actorInitialPath.Count, 2);

            Vector2Int actorCellToBlock = actorInitialPath[actorInitialPath.Count - 2];
            if (!grid.IsWalkable(actorCellToBlock.x, actorCellToBlock.y))
            {
                actorCellToBlock = actorInitialPath[actorInitialPath.Count - 3];
            }

            PlaceKitchenFurniture("new_obstacle_2", actorCellToBlock, 1, 1, true);
            Assert.IsFalse(grid.IsWalkable(actorCellToBlock.x, actorCellToBlock.y), "La casilla bloqueada debe quedar no transitable para disparar el recálculo en KitchenActor");

            var canReachMethod = typeof(KitchenActor).GetMethod("CanReach", PrivateInstance);
            Assert.NotNull(canReachMethod);
            Assert.IsTrue((bool)canReachMethod.Invoke(workerActor, new object[] { stove }), "KitchenActor.CanReach debe confirmar ruta alternativa tras bloquear una celda");

            List<Vector2Int> actorReplannedPath = GridPathfinding.FindPath(grid.WorldToGrid(worker.transform.position), stove);
            AssertValidReplannedPath(actorReplannedPath, actorCellToBlock, stove, "KitchenActor");
        }

        [Test]
        public void ReglaClientesNoEntranACocina_AyudanteYJugadorSiPasanPorPuerta_13_6()
        {
            BuildCanonicalKitchen16x6();

            var isCustomerNavigable = typeof(CustomerController).GetMethod("IsCustomerNavigableCell", PrivateStatic);
            Assert.NotNull(isCustomerNavigable);
            System.Func<int, int, bool> customerFilter = (x, y) => (bool)isCustomerNavigable.Invoke(null, new object[] { grid, x, y });

            // Cliente NO puede pasar por (13,6) hacia el interior de la cocina (13,4)
            List<Vector2Int> customerPath = GridPathfinding.FindPath(new Vector2Int(13, 8), new Vector2Int(13, 4), 1, 1, customerFilter);
            Assert.IsNull(customerPath, "La regla de clientes debe seguir impidiendo que los clientes entren a la cocina por (13,6)");

            // Ayudante SÍ puede pasar por (13,6) en ambos sentidos
            List<Vector2Int> helperToDining = GridPathfinding.FindPath(new Vector2Int(13, 4), new Vector2Int(13, 8));
            List<Vector2Int> helperToKitchen = GridPathfinding.FindPath(new Vector2Int(13, 8), new Vector2Int(13, 4));
            Assert.NotNull(helperToDining);
            Assert.NotNull(helperToKitchen);
            Assert.IsTrue(helperToDining.Contains(new Vector2Int(13, 6)));
            Assert.IsTrue(helperToKitchen.Contains(new Vector2Int(13, 6)));

            // Jugador SÍ puede pasar por (13,6) (celda transitable y sin filtro de cliente)
            Assert.IsTrue(grid.IsWalkable(13, 6), "La puerta (13,6) debe seguir siendo transitable para el jugador");
            Assert.IsTrue(grid.IsCellFreeForCharacter(13, 6, true), "La puerta (13,6) debe estar libre para el movimiento del jugador");
        }
    }
}
#endif
