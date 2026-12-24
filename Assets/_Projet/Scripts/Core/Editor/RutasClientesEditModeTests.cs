#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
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
    public class RutasClientesEditModeTests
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
        private CustomerManager customerManager;
        private WorkerManager workerManager;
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
            DestroyExistingSingleton(CustomerManager.Instance);
            DestroyExistingSingleton(WorkerManager.Instance);
            DestroyExistingSingleton(SaveManager.ExistingInstance);

            SetPublicInstance<GridManager>(null);
            SetPublicInstance<BuildManager>(null);
            SetPublicInstance<CustomerManager>(null);
            SetPublicInstance<WorkerManager>(null);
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

            customerManager = Create<CustomerManager>("CustomerManager");
            SetPublicInstance(customerManager);

            workerManager = Create<WorkerManager>("WorkerManager");
            SetPublicInstance(workerManager);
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
                SetPublicInstance<CustomerManager>(null);
                SetPublicInstance<WorkerManager>(null);
                SetSaveManagerInstance(null);
            }
        }

        private Table CreateTableWithChairs(Vector2Int origin, int sizeX, int sizeY, int chairCount)
        {
            var furn = ScriptableObject.CreateInstance<FurnitureSO>();
            furn.furnitureID = $"test_table_{sizeX}x{sizeY}";
            furn.sizeX = sizeX;
            furn.sizeY = sizeY;
            furn.maxDinersCapacity = (sizeX <= 1 && sizeY <= 1) ? 2 : sizeX * sizeY;
            createdAssets.Add(furn);

            var table = Create<Table>($"Table_{sizeX}x{sizeY}");
            table.furnitureData = furn;
            table.gridPosition = origin;
            table.transform.position = grid.GridToWorld(origin, sizeX, sizeY);
            grid.SetOccupancy(origin.x, origin.y, sizeX, sizeY, table, true);

            Vector2Int[] offsets =
            {
                new Vector2Int(0, -1),
                new Vector2Int(0, sizeY),
                new Vector2Int(-1, 0),
                new Vector2Int(sizeX, 0),
                new Vector2Int(1, -1),
                new Vector2Int(1, sizeY),
                new Vector2Int(2, -1),
                new Vector2Int(2, sizeY)
            };

            for (int i = 0; i < chairCount && i < offsets.Length; i++)
            {
                var chair = Create<Chair>($"Chair_{i}");
                chair.gridPosition = origin + offsets[i];
                chair.transform.position = grid.GridToWorld(chair.gridPosition);
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }

            build.activeFurniture.Add(table);
            return table;
        }

        [Test]
        public void Clientes_EntranYSalenPorUmbralInteriorEntranceDoubleDoors_16_15()
        {
            Assert.AreEqual(new Vector2Int(16, 15), customerManager.entranceGridPos);
            Assert.AreEqual(new Vector2Int(16, 15), customerManager.exitGridPos);

            customerManager.entranceGridPos = new Vector2Int(16, 16);
            customerManager.exitGridPos = new Vector2Int(16, 20);
            typeof(CustomerManager).GetMethod("Start", PrivateInstance)?.Invoke(customerManager, null);

            Assert.AreEqual(new Vector2Int(16, 15), customerManager.entranceGridPos);
            Assert.AreEqual(new Vector2Int(16, 15), customerManager.exitGridPos);

            var customer = Create<CustomerController>("Customer_Threshold");
            customer.Setup(null, customerManager.entranceGridPos, customerManager.exitGridPos);

            Vector3 expectedWorld = grid.GridToWorld(new Vector2Int(16, 15));
            Assert.Less(Vector3.Distance(customer.transform.position, expectedWorld), 0.01f);
            Assert.AreEqual(new Vector2Int(16, 15), customer.exitGridPos);
        }

        [Test]
        public void Clientes_IgnoranColisionesConAyudanteYOtroCliente()
        {
            var worker = Create<WorkerController>("Helper");
            var workerCol = worker.gameObject.AddComponent<CircleCollider2D>();
            workerManager.activeWorkers.Add(worker);

            var customerA = Create<CustomerController>("CustomerA");
            var customerB = Create<CustomerController>("CustomerB");

            var onEnable = typeof(CustomerController).GetMethod("OnEnable", PrivateInstance);
            Assert.NotNull(onEnable);
            onEnable.Invoke(customerA, null);
            onEnable.Invoke(customerB, null);

            var ensurePhysics = typeof(CustomerController).GetMethod("EnsureNavigationPhysics", PrivateInstance);
            Assert.NotNull(ensurePhysics);
            ensurePhysics.Invoke(customerA, null);
            ensurePhysics.Invoke(customerB, null);

            var colA = customerA.GetComponent<CircleCollider2D>();
            var colB = customerB.GetComponent<CircleCollider2D>();
            Assert.NotNull(colA);
            Assert.NotNull(colB);

            Assert.IsTrue(Physics2D.GetIgnoreCollision(colA, workerCol), "Cliente A debe ignorar colision con ayudante");
            Assert.IsTrue(Physics2D.GetIgnoreCollision(colB, workerCol), "Cliente B debe ignorar colision con ayudante");
            Assert.IsTrue(Physics2D.GetIgnoreCollision(colA, colB), "Clientes no deben empujarse entre si");
        }

        [Test]
        public void Grupo_SeSientaJuntoEnMesaConCapacidadSuficiente_SegunSeccion46()
        {
            var table1x1 = CreateTableWithChairs(new Vector2Int(9, 10), 1, 1, 2);
            var table2x2 = CreateTableWithChairs(new Vector2Int(12, 10), 2, 2, 4);
            var table3x2 = CreateTableWithChairs(new Vector2Int(16, 10), 3, 2, 6);

            Assert.AreEqual(2, table1x1.Capacity);
            Assert.AreEqual(4, table2x2.Capacity);
            Assert.AreEqual(6, table3x2.Capacity);

            Assert.AreSame(table2x2, CustomerPartyController.FindBestTableForParty(4));
            Assert.AreSame(table3x2, CustomerPartyController.FindBestTableForParty(6));
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(7));
        }

        [Test]
        public void MesaOcupada_SiSeRemueve_ClienteNoQuedaFlotandoYSeRetira()
        {
            var table = CreateTableWithChairs(new Vector2Int(12, 10), 2, 2, 2);
            var chair = table.chairs[0];
            var customer = Create<CustomerController>("SeatedCustomer");
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.assignedChair = chair;
            customer.currentState = CustomerState.WaitingForFood;
            table.ReserveForCustomer(customer);
            table.CustomerSeated(customer);

            var isSeatValid = typeof(CustomerController).GetMethod("IsAssignedSeatValid", PrivateInstance);
            var notifySeatRemoved = typeof(CustomerController).GetMethod("NotifySeatRemoved", PrivateInstance);
            var removalPendingProp = typeof(GridObject).GetProperty("RemovalPending", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(isSeatValid);
            Assert.NotNull(notifySeatRemoved);
            Assert.NotNull(removalPendingProp);

            Assert.IsTrue((bool)isSeatValid.Invoke(customer, null));

            removalPendingProp.SetValue(table, true);
            Assert.IsFalse((bool)isSeatValid.Invoke(customer, null));

            notifySeatRemoved.Invoke(customer, null);

            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
        }

        [Test]
        public void SinRutaPosible_ClienteNoSeQuedaCongelado_TieneSalidaDeEmergencia()
        {
            var table = CreateTableWithChairs(new Vector2Int(12, 10), 1, 1, 1);
            var chair = table.chairs[0];

            // Encerrar completamente la silla objetivo para que FindPath devuelva null.
            foreach (var dir in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                Vector2Int c = chair.gridPosition + dir;
                grid.GetCell(c.x, c.y).isWalkable = false;
            }

            var customer = Create<CustomerController>("BlockedCustomer");
            customer.OnSpawnFromPool();
            customer.Setup(null, new Vector2Int(16, 15), new Vector2Int(16, 15));

            var lifecycleMethod = typeof(CustomerController).GetMethod("CustomerLifecycleRoutine", PrivateInstance);
            Assert.NotNull(lifecycleMethod);
            var routine = (IEnumerator)lifecycleMethod.Invoke(customer, null);

            LogAssert.Expect(LogType.Warning, new Regex("No se pudo alcanzar la mesa|Ruta física bloqueada"));
            LogAssert.Expect(LogType.Warning, new Regex("Ruta física bloqueada"));

            int guard = 0;
            while (routine.MoveNext() && guard++ < 50)
            {
                if (routine.Current is IEnumerator nested)
                {
                    int nestedGuard = 0;
                    while (nested.MoveNext() && nestedGuard++ < 50) { }
                }
            }

            Assert.Less(guard, 50, "La rutina no debe quedar congelada");
            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
            Assert.IsNull(table.currentCustomer);
            Assert.IsFalse(chair.isOccupied);
        }

        [Test]
        public void Clientes_NuncaEntranACocinaNiPasilloCentral()
        {
            // Asegurar puerta interior abierta en (13, 6) y pasillo central (y=2..4) transitable para staff.
            grid.UnblockDoorwayCell(13, 6);
            var isCustomerNavigable = typeof(CustomerController).GetMethod("IsCustomerNavigableCell", PrivateStatic);
            Assert.NotNull(isCustomerNavigable);

            System.Func<int, int, bool> filter = (x, y) => (bool)isCustomerNavigable.Invoke(null, new object[] { grid, x, y });

            // Silla en el borde sur del comedor justo frente a la puerta de cocina (13, 7).
            var table = CreateTableWithChairs(new Vector2Int(13, 8), 1, 1, 0);
            var chair = Create<Chair>("ChairNearKitchenDoor");
            chair.gridPosition = new Vector2Int(13, 7);
            chair.transform.position = grid.GridToWorld(chair.gridPosition);
            grid.SetOccupancy(chair.gridPosition.x, chair.gridPosition.y, 1, 1, chair, true);

            List<Vector2Int> path = GridPathfinding.FindPath(new Vector2Int(16, 15), chair.gridPosition, 1, 1, filter);
            Assert.NotNull(path);
            Assert.IsNotEmpty(path);

            foreach (var cell in path)
            {
                Assert.IsFalse(grid.IsInsideKitchen(cell), $"Cliente entro a cocina en {cell}");
                Assert.AreNotEqual(ZoneType.Kitchen, grid.GetZoneAt(cell.x, cell.y));
            }

            // Intentar rutear hacia el pasillo central de la cocina (13, 3) debe ser bloqueado por el filtro.
            List<Vector2Int> kitchenPath = GridPathfinding.FindPath(new Vector2Int(16, 15), new Vector2Int(13, 3), 1, 1, filter);
            Assert.IsNull(kitchenPath, "Un cliente nunca debe poder rutear hacia el pasillo central de la cocina");
        }
    }
}
#endif
