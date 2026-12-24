#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_AYUDANTE_TAREAS:
    /// - Prioridad de tareas (servir plato listo antes que limpiar o preparar).
    /// - Sin bloqueo en reposo cuando MiseEnPlace no tiene etapas o sin BuildManager.
    /// - Exclusión mutua de reservas entre jugador (KitchenActor) y ayudante (WorkerController).
    /// - Liberación atómica de reservas (R19) al cancelar tarea o al cerrar el restaurante.
    /// </summary>
    public sealed class AyudanteTareasEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (Type type in new[] { typeof(DeliveryCounter), typeof(PreservationManager), typeof(WorkerManager) })
            {
                FieldInfo field = InstanceField(type);
                previousStatics[field] = field.GetValue(null);
                field.SetValue(null, null);
            }

            FieldInfo quitting = typeof(RuntimeLifecycle).GetField("quitting", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (quitting != null)
            {
                previousStatics[quitting] = quitting.GetValue(null);
                quitting.SetValue(null, false);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            foreach (KeyValuePair<FieldInfo, object> entry in previousStatics)
            {
                entry.Key.SetValue(null, entry.Value);
            }
            previousStatics.Clear();
        }

        [Test]
        public void DecideNextTaskKind_DeliversReadyDishBeforeCleaningOrPrepOrOrderTaking()
        {
            WorkerController.WorkerTaskKind kind = WorkerController.DecideNextTaskKind(
                deliveryWeight: 0.2f,
                cookingWeight: 0.2f,
                cleaningWeight: 0.8f,
                prepWeight: 0.2f,
                orderTakingWeight: 0.5f,
                canDeliver: true,
                canCollectStation: true,
                canCollectAppliance: true,
                canRunMiseEnPlace: true,
                canTakeOrder: true,
                canClean: true,
                canCook: true,
                canPrep: true);

            Assert.AreEqual(WorkerController.WorkerTaskKind.DeliverDish, kind,
                "Entregar un plato listo del mostrador debe tener prioridad sobre limpiar mesas, tomar pedidos o preparar.");
        }

        [Test]
        public void DecideNextTaskKind_FallsThroughToCleaningWhenNoDeliveryOrOrdersAndMiseEnPlaceBlocked()
        {
            WorkerController.WorkerTaskKind kind = WorkerController.DecideNextTaskKind(
                deliveryWeight: 0.33f,
                cookingWeight: 0.33f,
                cleaningWeight: 0.2f,
                prepWeight: 0.14f,
                orderTakingWeight: 0.35f,
                canDeliver: false,
                canCollectStation: false,
                canCollectAppliance: false,
                canRunMiseEnPlace: false,
                canTakeOrder: false,
                canClean: true,
                canCook: false,
                canPrep: false);

            Assert.AreEqual(WorkerController.WorkerTaskKind.CleanTable, kind,
                "Si MiseEnPlace no tiene etapas ejecutables, el ayudante no debe quedarse quieto habiendo mesas sucias.");
        }

        [Test]
        public void PlayerAndWorker_DoNotReserveSameDishOrSameOrder()
        {
            DeliveryCounter counter = Track(new GameObject("Counter_MutualExclusion")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_empanada";
            recipe.recipeName = "Empanada";

            Table table = Track(new GameObject("Table_MutualExclusion")).AddComponent<Table>();
            CustomerController customer = Track(new GameObject("Customer_MutualExclusion")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForFood;
            customer.orderedDish = recipe;

            var order = new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = false
            };
            table.pendingDinerOrders.Add(order);
            table.tableState = TableState.WaitingFood;

            DishInstance dish = Track(new GameObject("Dish_MutualExclusion")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            Assert.IsTrue(counter.AddDish(dish));

            // 1. El ayudante reserva el plato y el pedido
            dish.isReserved = true;
            order.isDeliveryReserved = true;

            bool playerFound = KitchenActor.TryFindReadyOrder(table, counter, out Table.DinerOrderInfo playerOrder, out DishInstance playerDish);
            Assert.IsFalse(playerFound, "El jugador no debe poder reservar un pedido/plato ya reservado por el ayudante.");
            Assert.IsNull(playerOrder);
            Assert.IsNull(playerDish);

            // 2. Si el pedido está libre pero el plato está reservado, tampoco debe tomarlo
            order.isDeliveryReserved = false;
            Assert.IsFalse(KitchenActor.TryFindReadyOrder(table, counter, out _, out _),
                "El jugador no debe tomar un plato con isReserved == true.");
        }

        [Test]
        public void ReleaseReservations_ClearsTableFlagsAndDeliveryReservations_R19()
        {
            WorkerController worker = Track(new GameObject("Worker_R19")).AddComponent<WorkerController>();
            InvokeLifecycle(worker, "Awake");

            Table table = Track(new GameObject("Table_R19")).AddComponent<Table>();
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;

            var order = new Table.DinerOrderInfo { isDeliveryReserved = true, isServed = false };
            DishInstance dish = Track(new GameObject("Dish_R19")).AddComponent<DishInstance>();
            dish.isReserved = true;

            SetPrivateField(worker, "currentlyReservedTable", table);
            SetPrivateField(worker, "currentlyReservedDinerOrder", order);
            SetPrivateField(worker, "currentlyReservedDish", dish);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isCleaningReserved, "R19: ReleaseReservations debe limpiar isCleaningReserved.");
            Assert.IsFalse(table.isOrderTakingReserved, "R19: ReleaseReservations debe limpiar isOrderTakingReserved.");
            Assert.AreEqual(TableState.Dirty, table.tableState, "Si estaba en Cleaning, debe volver a Dirty al liberar.");
            Assert.IsFalse(order.isDeliveryReserved, "La reserva de entrega de la comanda debe quedar libre.");
            Assert.IsFalse(dish.isReserved, "La reserva del plato debe quedar libre.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
        }

        [Test]
        public void ReleaseReservations_ValidOrderLeavesDishOnCounterForReassignment()
        {
            DeliveryCounter counter = Track(new GameObject("Counter_ValidOrder")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            PreservationManager preservation = Track(new GameObject("Preservation_ValidOrder")).AddComponent<PreservationManager>();
            InstanceField(typeof(PreservationManager)).SetValue(null, preservation);

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_valid_order";
            recipe.recipeName = "Cazuela";

            Table table = Track(new GameObject("Table_ValidOrder")).AddComponent<Table>();
            table.tableState = TableState.WaitingFood;

            CustomerController customer = Track(new GameObject("Customer_ValidOrder")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForFood;
            customer.orderedDish = recipe;

            var order = new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = true
            };
            table.pendingDinerOrders.Add(order);

            DishInstance dish = Track(new GameObject("Dish_ValidOrder")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            Assert.IsTrue(counter.AddDish(dish));
            dish.isReserved = true;

            WorkerController worker = Track(new GameObject("Worker_ValidOrder")).AddComponent<WorkerController>();
            SetPrivateField(worker, "currentlyReservedDeliveryTable", table);
            SetPrivateField(worker, "currentlyReservedDinerOrder", order);
            SetPrivateField(worker, "currentlyReservedDish", dish);

            worker.ReleaseReservations();

            Assert.IsFalse(dish.isReserved);
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.IsTrue(counter.readyDishes.Contains(dish),
                "Si el pedido sigue siendo válido al interrumpir al ayudante, el plato debe permanecer disponible en el mostrador.");
        }

        [Test]
        public void WorkerManager_ClosingRestaurant_ReleasesAllWorkerReservations()
        {
            WorkerManager manager = Track(new GameObject("WorkerManager_Close")).AddComponent<WorkerManager>();
            WorkerController worker = Track(new GameObject("Worker_Close")).AddComponent<WorkerController>();
            manager.activeWorkers.Add(worker);

            Table table = Track(new GameObject("Table_Close")).AddComponent<Table>();
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;

            var order = new Table.DinerOrderInfo { isDeliveryReserved = true };
            SetPrivateField(worker, "currentlyReservedTable", table);
            SetPrivateField(worker, "currentlyReservedDinerOrder", order);
            worker.currentState = WorkerState.WalkingToDirtyTable;

            manager.HandleOperatingPhaseChanged(RestaurantOperatingState.Closed);

            Assert.IsFalse(table.isCleaningReserved, "Al cerrar el restaurante no deben quedar reservas de limpieza colgadas.");
            Assert.IsFalse(table.isOrderTakingReserved, "Al cerrar el restaurante no deben quedar reservas de toma de orden colgadas.");
            Assert.IsFalse(order.isDeliveryReserved, "Al cerrar el restaurante no deben quedar reservas de entrega colgadas.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
        }

        [Test]
        public void FindMatchingOrderAndDish_And_FindDirtyTable_WorkWithoutBuildManager()
        {
            DeliveryCounter counter = Track(new GameObject("Counter_NoBuild")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_nobuild";
            recipe.recipeName = "Humita";

            Table waitingTable = Track(new GameObject("WaitingTable_NoBuild")).AddComponent<Table>();
            waitingTable.tableState = TableState.WaitingFood;

            CustomerController customer = Track(new GameObject("Customer_NoBuild")).AddComponent<CustomerController>();
            customer.assignedTable = waitingTable;
            customer.currentState = CustomerState.WaitingForFood;
            customer.orderedDish = recipe;
            waitingTable.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = false
            });

            DishInstance dish = Track(new GameObject("Dish_NoBuild")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            Assert.IsTrue(counter.AddDish(dish));

            Table dirtyTable = Track(new GameObject("DirtyTable_NoBuild")).AddComponent<Table>();
            dirtyTable.tableState = TableState.Dirty;
            dirtyTable.needsCleaning = true;

            WorkerController worker = Track(new GameObject("Worker_NoBuild")).AddComponent<WorkerController>();

            MethodInfo findOrder = typeof(WorkerController).GetMethod("FindMatchingOrderAndDish",
                BindingFlags.Instance | BindingFlags.NonPublic);
            object[] args = new object[3];
            bool foundOrder = (bool)findOrder.Invoke(worker, args);

            Assert.IsTrue(foundOrder, "Debe encontrar el plato listo en mostrador aunque BuildManager sea nulo.");
            Assert.AreSame(waitingTable, args[0]);
            Assert.AreSame(dish, args[1]);

            MethodInfo findDirty = typeof(WorkerController).GetMethod("FindDirtyTable",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Table foundDirty = (Table)findDirty.Invoke(worker, null);
            Assert.AreSame(dirtyTable, foundDirty, "Debe encontrar la mesa sucia aunque BuildManager sea nulo.");
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            created.Add(value);
            return value;
        }

        private static void InvokeLifecycle(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Método de ciclo de vida no encontrado: {name}");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo no encontrado: {fieldName}");
            field.SetValue(target, value);
        }

        private static FieldInfo InstanceField(Type type)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            return type.GetField("<Instance>k__BackingField", flags)
                ?? type.GetField("_instance", flags)
                ?? throw new MissingFieldException(type.FullName, "Instance");
        }
    }
}
#endif
