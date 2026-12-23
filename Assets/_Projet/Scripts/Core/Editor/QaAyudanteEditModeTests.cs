using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    public class QaAyudanteEditModeTests
    {
        private readonly List<Object> created = new List<Object>();

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) created.Add(obj);
            return obj;
        }

        private T CreateComponent<T>(string name = null) where T : Component
        {
            GameObject go = Track(new GameObject(string.IsNullOrEmpty(name) ? typeof(T).Name : name));
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void ReleaseReservations_ClearsOrderTakingReservationAndRestoresIdleState()
        {
            WorkerController worker = CreateComponent<WorkerController>("Worker");
            Table table = CreateComponent<Table>("Table");
            CustomerController customer = CreateComponent<CustomerController>("Customer");

            table.tableState = TableState.Available;
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;

            bool reserved = worker.TryReserveOrderTaking(table, customer);

            Assert.IsTrue(reserved, "El ayudante debe poder reservar una toma de orden válida.");
            Assert.IsTrue(table.isOrderTakingReserved, "La mesa debe quedar reservada para toma de orden.");
            Assert.AreEqual(WorkerState.WalkingToTakeOrder, worker.currentState);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isCleaningReserved, "ReleaseReservations debe limpiar isCleaningReserved.");
            Assert.IsFalse(table.isOrderTakingReserved, "ReleaseReservations debe limpiar isOrderTakingReserved.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState, "El ayudante debe volver a Idle tras liberar reservas.");
            Assert.IsTrue(worker.IsAvailableForKitchenCommand, "El ayudante debe quedar disponible tras liberar reservas.");
        }

        [Test]
        public void ReleaseReservations_CancelsKitchenActorTask()
        {
            WorkerController worker = CreateComponent<WorkerController>("Worker");
            KitchenActor actor = worker.gameObject.AddComponent<KitchenActor>();

            worker.SetKitchenControl(true);

            Assert.IsTrue(actor != null, "KitchenActor debe existir.");
            Assert.IsFalse(worker.IsAvailableForKitchenCommand, "Con control de cocina activo no debe estar disponible.");

            worker.ReleaseReservations();

            Assert.IsFalse(actor.IsBusy, "ReleaseReservations debe cancelar la tarea del KitchenActor.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand, "Tras ReleaseReservations el ayudante debe quedar libre.");
        }

        [Test]
        public void CancelOrderTakingIfTargeting_ReleasesReservationWhenPlayerAttendsCustomer()
        {
            WorkerController worker = CreateComponent<WorkerController>("Worker");
            Table table = CreateComponent<Table>("Table");
            CustomerController customer = CreateComponent<CustomerController>("Customer");

            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;

            bool reserved = worker.TryReserveOrderTaking(table, customer);
            Assert.IsTrue(reserved);
            Assert.IsTrue(table.isOrderTakingReserved);

            worker.CancelOrderTakingIfTargeting(table, customer);

            Assert.IsFalse(table.isOrderTakingReserved, "La reserva de toma de orden debe liberarse al atender el jugador.");
            Assert.IsFalse(table.isCleaningReserved, "No debe quedar reserva de limpieza colgada.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void TryReserveOrderTaking_RejectsDestroyedOrMismatchedTargets()
        {
            WorkerController worker = CreateComponent<WorkerController>("Worker");
            Table table = CreateComponent<Table>("Table");
            Table otherTable = CreateComponent<Table>("OtherTable");
            CustomerController customer = CreateComponent<CustomerController>("Customer");

            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;

            bool reservedForWrongTable = worker.TryReserveOrderTaking(otherTable, customer);

            Assert.IsFalse(reservedForWrongTable, "No debe reservar si el cliente no pertenece a la mesa.");
            Assert.IsFalse(otherTable.isOrderTakingReserved);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.AreEqual(WorkerState.Idle, worker.currentState);

            customer.currentState = CustomerState.WaitingForFood;
            bool reservedWrongState = worker.TryReserveOrderTaking(table, customer);

            Assert.IsFalse(reservedWrongState, "No debe iniciar toma de orden si el cliente no está esperando toma de orden.");
            Assert.IsFalse(table.isOrderTakingReserved);
        }

        [Test]
        public void SyncWorkerBlockReasonsToSave_PersistsCurrentReasonAndClearsStaleEntries()
        {
            SaveData data = new SaveData();
            data.workerBlockReasons["stale_worker"] = (int)BlockReason.PathBlocked;

            WorkerSO workerData = Track(ScriptableObject.CreateInstance<WorkerSO>());
            workerData.workerID = "worker_friend_test";

            WorkerController worker = CreateComponent<WorkerController>("Worker");
            worker.workerData = workerData;
            worker.currentBlockReason = BlockReason.NoWaitingOrders;

            List<WorkerController> workers = new List<WorkerController>();
            workers.Add(worker);

            WorkerManager.SyncWorkerBlockReasonsToSave(data, workers);

            Assert.IsFalse(data.workerBlockReasons.ContainsKey("stale_worker"), "No deben quedar motivos stale al recargar/sincronizar.");
            Assert.IsTrue(data.workerBlockReasons.ContainsKey("worker_friend_test"));
            Assert.AreEqual((int)BlockReason.NoWaitingOrders, data.workerBlockReasons["worker_friend_test"]);

            WorkerManager.SyncWorkerBlockReasonsToSave(data, null);

            Assert.AreEqual(0, data.workerBlockReasons.Count, "Sin trabajadores activos no deben quedar reservas/motivos colgados en save.");
        }

        [Test]
        public void TryReserveOrderTaking_BlocksWhenWorkerAlreadyBusy()
        {
            WorkerController firstWorker = CreateComponent<WorkerController>("WorkerA");
            WorkerController secondWorker = CreateComponent<WorkerController>("WorkerB");
            Table table = CreateComponent<Table>("Table");
            CustomerController customer = CreateComponent<CustomerController>("Customer");
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;

            Assert.IsTrue(firstWorker.TryReserveOrderTaking(table, customer), "Primer ayudante debe reservar.");
            Assert.IsFalse(secondWorker.TryReserveOrderTaking(table, customer), "Segundo ayudante no debe tomar la misma tarea.");

            firstWorker.ReleaseReservations();
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsTrue(secondWorker.IsAvailableForKitchenCommand);
        }
    }
}
