#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("QA_LIMPIEZA_MESAS")]
    public sealed class LimpiezaMesasEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly Stack<Action> restoreActions = new Stack<Action>();
        private readonly List<UnityEngine.Object> trackedObjects = new List<UnityEngine.Object>();
        private GameObject root;
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject(nameof(LimpiezaMesasEditModeTests));

            // Limpiar singletons previos con DestroyImmediate antes de cualquier Awake.
            ClearPriorSingleton<BuildManager>("_instance");
            ClearPriorSingleton<CustomerManager>("<Instance>k__BackingField");
            ClearPriorSingleton<WorkerManager>("<Instance>k__BackingField");
            ClearPriorSingleton<RestaurantOperatingManager>("<Instance>k__BackingField");
            ClearPriorSingleton<DeliveryCounter>("<Instance>k__BackingField");
            ClearPriorSingleton<SaveManager>("_instance");

            FieldInfo quittingField = typeof(RuntimeLifecycle).GetField("quitting", StaticMembers);
            if (quittingField != null)
            {
                object prev = quittingField.GetValue(null);
                restoreActions.Push(() => quittingField.SetValue(null, prev));
                quittingField.SetValue(null, false);
            }

            GameObject saveGo = Track(new GameObject("MockSaveManager"));
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            BindStatic<SaveManager>(mockSave, "_instance");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                while (restoreActions.Count > 0)
                {
                    restoreActions.Pop()?.Invoke();
                }
            }
            finally
            {
                for (int i = trackedObjects.Count - 1; i >= 0; i--)
                {
                    if (trackedObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(trackedObjects[i]);
                    }
                }
                trackedObjects.Clear();

                if (root != null)
                {
                    UnityEngine.Object.DestroyImmediate(root);
                    root = null;
                }
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            trackedObjects.Add(obj);
            return obj;
        }

        private T CreateComponent<T>(string name = null, bool active = true) where T : Component
        {
            GameObject go = new GameObject(name ?? typeof(T).Name);
            go.SetActive(active);
            go.transform.SetParent(root.transform, false);
            trackedObjects.Add(go);
            return go.AddComponent<T>();
        }

        private void ClearPriorSingleton<T>(string fieldName) where T : Component
        {
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            if (field == null) return;
            T previous = field.GetValue(null) as T;
            restoreActions.Push(() => field.SetValue(null, previous));
            if (previous != null && previous.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(previous.gameObject);
            }
            field.SetValue(null, null);
        }

        private void BindStatic<T>(T value, string fieldName)
        {
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            Assert.NotNull(field, $"{typeof(T).Name}.{fieldName}");
            object previous = field.GetValue(null);
            restoreActions.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private static void InvokeLifecycle(Component target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceMembers);
            Assert.NotNull(method, $"{target.GetType().Name}.{methodName}");
            method.Invoke(target, args);
        }

        private BuildManager CreateBuildManager()
        {
            BuildManager build = CreateComponent<BuildManager>("BuildManager");
            InvokeLifecycle(build, "Awake");
            return build;
        }

        private Table CreateTable(BuildManager build, int sizeX, int sizeY, int chairCount, Vector2Int gridPos, string instanceId = "table_1")
        {
            Table table = CreateComponent<Table>($"Table_{gridPos.x}_{gridPos.y}");
            table.instanceID = instanceId;
            table.gridPosition = gridPos;

            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"qa_table_{sizeX}x{sizeY}";
            furniture.sizeX = sizeX;
            furniture.sizeY = sizeY;
            furniture.maxDinersCapacity = chairCount;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                Chair chair = CreateComponent<Chair>($"Chair_{i}");
                chair.gridPosition = gridPos + new Vector2Int(i, -1);
                table.RegisterChair(chair);
            }

            table.EnsureSurfaceSlots();
            if (build != null)
            {
                build.activeFurniture.Add(table);
            }
            return table;
        }

        [Test]
        public void AlIrseClienteTrasComer_MesaQuedaSuciaYNoRecibeClientesHastaLimpiarse()
        {
            BuildManager build = CreateBuildManager();
            Table table = CreateTable(build, 2, 2, 2, new Vector2Int(5, 5));
            Chair chair = table.chairs[0];

            CustomerController customer = CreateComponent<CustomerController>("Customer");
            customer.assignedTable = table;
            customer.assignedChair = chair;
            chair.SetOccupied(true);
            table.CustomerSeated(customer);
            customer.currentState = CustomerState.Paying;

            bool hadEaten = (bool)typeof(CustomerController).GetMethod("BeginDeparture", InstanceMembers).Invoke(customer, null);
            Assert.IsTrue(hadEaten);
            typeof(CustomerController).GetMethod("ReleaseSeatAndMeal", InstanceMembers).Invoke(customer, new object[] { hadEaten });

            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsFalse(table.HasAvailableChair());
            Assert.IsFalse(table.CanAccommodateParty(1));
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(1));

            // Al limpiarse vuelve a estar disponible para nuevos clientes
            table.Interact();

            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsTrue(table.HasAvailableChair());
            Assert.AreSame(table, CustomerPartyController.FindBestTableForParty(1));
        }

        [Test]
        public void JugadorYAyudante_NoLimpianALaVezNiCuentanDoble()
        {
            BuildManager build = CreateBuildManager();
            Table table = CreateTable(build, 2, 2, 2, new Vector2Int(6, 5));
            table.MarkDirty();

            WorkerController worker1 = CreateComponent<WorkerController>("Worker1");
            WorkerController worker2 = CreateComponent<WorkerController>("Worker2");

            // Ayudante 1 reserva la mesa sucia; Ayudante 2 no puede tomar la misma
            Table foundBy1 = (Table)typeof(WorkerController).GetMethod("FindDirtyTable", InstanceMembers).Invoke(worker1, null);
            Assert.AreSame(table, foundBy1);
            table.isCleaningReserved = true;
            typeof(WorkerController).GetField("currentlyReservedTable", InstanceMembers).SetValue(worker1, table);

            Table foundBy2 = (Table)typeof(WorkerController).GetMethod("FindDirtyTable", InstanceMembers).Invoke(worker2, null);
            Assert.IsNull(foundBy2);

            // Mientras el ayudante está limpiando activamente (TableState.Cleaning), el jugador no interrumpe ni limpia doble
            table.StartCleaning();
            Assert.AreEqual(TableState.Cleaning, table.tableState);
            table.Interact();
            Assert.AreEqual(TableState.Cleaning, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsTrue(table.isCleaningReserved);

            // Si el jugador limpia cuando el ayudante solo venía en camino (TableState.Dirty),
            // CleaningTaskRoutine detecta la limpieza y aborta sin limpiar doble ni mantener reserva
            table.tableState = TableState.Dirty;
            IEnumerator cleaningRoutine = (IEnumerator)typeof(WorkerController)
                .GetMethod("CleaningTaskRoutine", InstanceMembers)
                .Invoke(worker1, new object[] { table });
            Assert.IsTrue(cleaningRoutine.MoveNext());

            table.Interact();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsFalse(table.isCleaningReserved);

            // Avanzar la rutina del ayudante: debe abortar limpiamente sin volver a limpiar
            int guard = 0;
            while (cleaningRoutine.MoveNext() && guard++ < 10) { }
            worker1.ReleaseReservations();

            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsNull(typeof(WorkerController).GetField("currentlyReservedTable", InstanceMembers).GetValue(worker1));
        }

        [Test]
        public void AyudanteDespedidoAMitadDeLimpieza_LiberaReservaYRestauraMesaSucia()
        {
            BuildManager build = CreateBuildManager();
            WorkerManager workerManager = CreateComponent<WorkerManager>("WorkerManager");
            InvokeLifecycle(workerManager, "Awake");

            Table table = CreateTable(build, 2, 2, 2, new Vector2Int(7, 5));
            table.MarkDirty();

            WorkerController worker = CreateComponent<WorkerController>("Worker_ToFire");
            workerManager.activeWorkers.Add(worker);
            table.isCleaningReserved = true;
            typeof(WorkerController).GetField("currentlyReservedTable", InstanceMembers).SetValue(worker, table);
            table.StartCleaning();

            Assert.AreEqual(TableState.Cleaning, table.tableState);
            Assert.IsTrue(table.isCleaningReserved);

            workerManager.DespawnWorker(worker);

            Assert.IsTrue(worker == null);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);

            // Otro ayudante o el jugador pueden limpiarla normalmente
            table.Interact();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
        }

        [Test]
        public void MesaDeGrupo2x2OMas_SeLimpiaEnteraYTodasSusSillasQuedanLibres()
        {
            BuildManager build = CreateBuildManager();
            Table groupTable = CreateTable(build, 3, 2, 4, new Vector2Int(10, 5), "group_table_3x2");

            CustomerPartyController party = CreateComponent<CustomerPartyController>("Party");
            List<Chair> reservedChairs = groupTable.ReserveForParty(party, 4);
            Assert.AreEqual(4, reservedChairs.Count);
            foreach (Chair c in groupTable.chairs)
            {
                Assert.IsTrue(c.isOccupied);
            }

            // Simular servicio en todos los slots
            foreach (TableSurfaceSlot slot in groupTable.surfaceSlots)
            {
                slot.servingState = TableSlotServingState.EmptyDirty;
            }

            groupTable.MarkDirty();
            Assert.AreEqual(TableState.Dirty, groupTable.tableState);

            // Incluso si alguna silla hubiera quedado marcada como ocupada, FinishCleaning debe liberarla
            groupTable.chairs[2].SetOccupied(true);
            groupTable.FinishCleaning();

            Assert.AreEqual(TableState.Available, groupTable.tableState);
            Assert.IsFalse(groupTable.needsCleaning);
            Assert.IsFalse(groupTable.isReserved);
            Assert.IsFalse(groupTable.isCleaningReserved);
            Assert.IsFalse(groupTable.BlocksBuilding);
            Assert.IsTrue(groupTable.CanAccommodateParty(4));

            foreach (Chair c in groupTable.chairs)
            {
                Assert.IsFalse(c.isOccupied);
            }
            foreach (TableSurfaceSlot slot in groupTable.surfaceSlots)
            {
                Assert.AreEqual(TableSlotServingState.Empty, slot.servingState);
                Assert.IsNull(slot.placedDish);
            }
        }

        [Test]
        public void GuardarYRecargarConMesasSucias_MantieneMesasSucias()
        {
            BuildManager build = CreateBuildManager();
            Table dirtyTable = CreateTable(build, 2, 2, 2, new Vector2Int(12, 6), "persist_dirty_table");
            dirtyTable.MarkDirty();

            Table.PopulateAllTablesSaveData(mockSave.CurrentSave);
            Assert.AreEqual(1, mockSave.CurrentSave.tableServings.Count);
            Assert.IsTrue(mockSave.CurrentSave.tableServings[0].isDirty);

            // Simular recarga con una nueva instancia de mesa en escena
            UnityEngine.Object.DestroyImmediate(dirtyTable.gameObject);
            Table reloadedTable = CreateTable(build, 2, 2, 2, new Vector2Int(12, 6), "persist_dirty_table");
            Assert.AreEqual(TableState.Available, reloadedTable.tableState);

            Table.RestoreAllTablesFromSave(mockSave.CurrentSave);

            Assert.AreEqual(TableState.Dirty, reloadedTable.tableState);
            Assert.IsTrue(reloadedTable.needsCleaning);
            Assert.IsFalse(reloadedTable.isCleaningReserved);
            Assert.IsFalse(reloadedTable.HasAvailableChair());
            Assert.IsNotNull(reloadedTable.dirtyIndicator);
            Assert.IsTrue(reloadedTable.dirtyIndicator.activeSelf);
        }

        [Test]
        public void TodasLasMesasSuciasYSinAyudante_ClientesEsperanOSeVanSinTrabarseEnPuerta()
        {
            BuildManager build = CreateBuildManager();
            Table dirtyTable = CreateTable(build, 2, 2, 2, new Vector2Int(8, 5));
            dirtyTable.MarkDirty();

            RestaurantOperatingManager operating = CreateComponent<RestaurantOperatingManager>("Operating");
            InvokeLifecycle(operating, "Awake");
            operating.OpenRestaurant();

            CustomerManager customerManager = CreateComponent<CustomerManager>("CustomerManager");
            InvokeLifecycle(customerManager, "Awake");

            // Con todas las mesas sucias, CustomerManager no admite nuevos clientes
            bool canAdmit = (bool)typeof(CustomerManager)
                .GetMethod("CanAdmitCustomers", InstanceMembers)
                .Invoke(customerManager, new object[] { 1 });
            Assert.IsFalse(canAdmit);

            // Si un cliente ya está en puerta buscando mesa, al no hallar mesa libre se retira sin trabarse
            CustomerController customer = CreateComponent<CustomerController>("DoorCustomer");
            customer.exitGridPos = new Vector2Int(0, 0);

            Table found = (Table)typeof(CustomerController)
                .GetMethod("FindAvailableTable", InstanceMembers)
                .Invoke(customer, null);
            Assert.IsNull(found);

            IEnumerator leaveRoutine = (IEnumerator)typeof(CustomerController)
                .GetMethod("LeaveRestaurantRoutine", InstanceMembers)
                .Invoke(customer, null);

            int steps = 0;
            while (leaveRoutine.MoveNext() && steps++ < 20) { }
            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
        }

        [Test]
        public void AvisoVisualMesaSucia_ApareceYDesapareceCorrectamente()
        {
            BuildManager build = CreateBuildManager();
            Table table = CreateTable(build, 2, 2, 2, new Vector2Int(14, 5));

            Assert.AreEqual("Mesa del Restaurante", table.InteractionPrompt);

            table.MarkDirty();
            Assert.IsNotNull(table.dirtyIndicator);
            Assert.IsTrue(table.dirtyIndicator.activeSelf);
            Assert.AreEqual("Mesa Sucia (toca para limpiar)", table.InteractionPrompt);

            table.FinishCleaning();
            Assert.IsFalse(table.dirtyIndicator.activeSelf);
            Assert.AreEqual("Mesa del Restaurante", table.InteractionPrompt);
        }
    }
}
#endif
