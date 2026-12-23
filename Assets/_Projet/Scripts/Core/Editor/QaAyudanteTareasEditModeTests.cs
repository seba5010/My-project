#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_AYUDANTE_TAREAS: comportamiento del ayudante contratado durante el servicio.
    /// Cubre las cinco áreas del checklist:
    /// 1. Toma pedidos, entrega el plato del mostrador a la mesa correcta y limpia mesas sucias.
    /// 2. ReleaseReservations limpia isCleaningReserved/isOrderTakingReserved y cancela el KitchenActor (R19).
    /// 3. Si el comensal se va mientras el ayudante lleva su plato, el plato no se pierde ni queda reservado.
    /// 4. La navegación respeta la ocupación de muebles y aborta de forma segura sin teletransportarse.
    /// 5. La pausa no inicia otra tarea ni suelta las reservas de la tarea en curso; el cierre las libera.
    ///
    /// Convención del proyecto: se usa la API pública y se conducen las corrutinas privadas de tarea
    /// con RunTaskRoutine (igual que WorkerLifecycleEditModeTests), sin tocar miembros internal.
    /// </summary>
    [Category("L4_12_QA_AYUDANTE_TAREAS")]
    public sealed class QaAyudanteTareasEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            // Determinismo entre suites: ninguna instancia estática de otra prueba debe influir.
            Substitute(typeof(DeliveryCounter), null);
            Substitute(typeof(PreservationManager), null);

            FieldInfo quitting = typeof(RuntimeLifecycle).GetField("quitting",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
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
                entry.Key.SetValue(null, entry.Value);
            previousStatics.Clear();
        }

        // =====================================================================
        // 1) Ciclo de tareas: tomar pedido, entregar a la mesa correcta, limpiar
        // =====================================================================

        [Test]
        public void OrderTakingTask_TakesOrderAndReleasesTableReservation()
        {
            GridManager grid = CreateGrid();
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            RecipeSO recipe = MakeRecipe("rec_qa_tareas_order");
            CustomerController customer = Track(new GameObject("QA_OrderCustomer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForOrderTaking;

            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer),
                "El ayudante debe reservar la toma de la orden.");
            Assert.IsTrue(table.isOrderTakingReserved);

            IEnumerator task = WorkerController.RunTaskRoutine(
                (IEnumerator)InvokePrivate(worker, "TakeOrderTaskRoutine", table, customer),
                worker.ReleaseReservations);
            Drive(task);

            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState,
                "La comanda tomada por el ayudante debe pasar al comensal a espera de comida.");
            Assert.AreEqual(1, table.pendingDinerOrders.Count);
            Assert.AreSame(customer, table.pendingDinerOrders[0].customer);
            Assert.IsFalse(table.isOrderTakingReserved, "La reserva de toma de orden debe liberarse.");
            Assert.IsFalse(table.isCleaningReserved);
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void DeliveryTask_DeliversReservedDishToCorrectTable()
        {
            GridManager grid = CreateGrid();
            DeliveryCounter counter = CreateCounter(grid, new Vector2Int(12, 3));
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            Table otherTable = CreateTable(grid, new Vector2Int(14, 6));
            RecipeSO recipe = MakeRecipe("rec_qa_tareas_deliver");
            RecipeSO otherRecipe = MakeRecipe("rec_qa_tareas_other");
            CustomerController customer = CreateWaitingCustomer(table, recipe);
            CustomerController otherCustomer = CreateWaitingCustomer(otherTable, otherRecipe);
            Table.DinerOrderInfo order = table.pendingDinerOrders[0];
            Table.DinerOrderInfo otherOrder = otherTable.pendingDinerOrders[0];
            order.isDeliveryReserved = true;
            DishInstance dish = CreateDish(recipe);
            counter.readyDishes.Add(dish);
            dish.isReserved = true;
            SetPrivate(worker, "currentlyReservedDish", dish);
            SetPrivate(worker, "currentlyReservedDinerOrder", order);

            IEnumerator task = WorkerController.RunTaskRoutine(
                (IEnumerator)InvokePrivate(worker, "DeliveryTaskRoutine", table, dish, order),
                worker.ReleaseReservations);
            Drive(task);

            Assert.IsTrue(order.isServed, "El pedido del comensal atendido debe quedar servido.");
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.AreEqual(CustomerState.Eating, customer.currentState);
            Assert.AreSame(dish, table.servedDish);

            Assert.IsFalse(otherOrder.isServed, "El plato no debe entregarse a otro pedido.");
            Assert.AreEqual(CustomerState.WaitingForFood, otherCustomer.currentState);
            Assert.IsNull(otherTable.servedDish);

            Assert.IsNull(worker.carryingDish);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void CleaningTask_CleansDirtyTableAndReturnsToIdle()
        {
            GridManager grid = CreateGrid();
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            table.tableState = TableState.Dirty;
            table.needsCleaning = true;
            table.isCleaningReserved = true;
            SetPrivate(worker, "currentlyReservedTable", table);

            IEnumerator task = WorkerController.RunTaskRoutine(
                (IEnumerator)InvokePrivate(worker, "CleaningTaskRoutine", table),
                worker.ReleaseReservations);
            Drive(task);

            Assert.AreEqual(TableState.Available, table.tableState,
                "La mesa sucia debe quedar limpia y disponible.");
            Assert.IsFalse(table.needsCleaning);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        // =====================================================================
        // 2) R19: ReleaseReservations limpia flags y cancela KitchenActor
        // =====================================================================

        [Test]
        public void ReleaseReservations_ClearsBothTableFlagsAndRestoresDirtyState()
        {
            GridManager grid = CreateGrid();
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            table.tableState = TableState.Cleaning;
            table.needsCleaning = true;
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;
            SetPrivate(worker, "currentlyReservedTable", table);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isCleaningReserved, "R19: isCleaningReserved debe limpiarse.");
            Assert.IsFalse(table.isOrderTakingReserved, "R19: isOrderTakingReserved debe limpiarse.");
            Assert.AreEqual(TableState.Dirty, table.tableState,
                "Una limpieza interrumpida debe volver a Dirty, nunca quedar en Cleaning.");
            Assert.IsNull(GetPrivate(worker, "currentlyReservedTable"));
        }

        [Test]
        public void ReleaseReservations_CancelsKitchenActorAndReleasesServingReservation()
        {
            GridManager grid = CreateGrid();
            CreateCounter(grid, new Vector2Int(12, 3));
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            KitchenActor actor = GetOrAddActor(worker);
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            RecipeSO recipe = MakeRecipe("rec_qa_tareas_serving");
            CustomerController customer = Track(new GameObject("QA_ServingCustomer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            var order = new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isDeliveryReserved = true
            };
            table.pendingDinerOrders.Add(order);
            DishInstance dish = CreateDish(recipe);
            dish.isReserved = true;

            SetPrivate(actor, "servingTable", table);
            SetPrivate(actor, "servingOrder", order);
            SetPrivate(actor, "servingCustomer", customer);
            SetPrivate(actor, "servingRecipeID", recipe.recipeID);
            SetPrivate(actor, "servingReservedDish", dish);
            SetPrivate(actor, "<IsBusy>k__BackingField", true);

            worker.ReleaseReservations();

            Assert.IsFalse(actor.IsBusy, "R19: ReleaseReservations debe cancelar la tarea del KitchenActor.");
            Assert.IsFalse(order.isDeliveryReserved, "La comanda reservada por el actor debe liberarse.");
            Assert.IsFalse(dish.isReserved, "El plato reservado por el actor debe liberarse.");
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void ReleaseReservations_ReleasesKitchenSlotReservedByActor()
        {
            GridManager grid = CreateGrid();
            DeliveryCounter counter = CreateCounter(grid, new Vector2Int(12, 3));
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            KitchenActor actor = GetOrAddActor(worker);
            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            SetPrivate(actor, "reservedCounter", counter);
            SetPrivate(actor, "<IsBusy>k__BackingField", true);

            worker.ReleaseReservations();

            Assert.IsFalse(counter.HasKitchenReservations,
                "La plaza reservada en el mostrador debe liberarse al cancelar la tarea.");
            Assert.IsFalse(actor.IsBusy);
        }

        // =====================================================================
        // 3) Comensal que se va: el plato no se pierde ni queda reservado
        // =====================================================================

        [Test]
        public void ReleaseReservations_WhenCustomerLeftWhileCarrying_ReturnsDishToCounter()
        {
            GridManager grid = CreateGrid();
            DeliveryCounter counter = CreateCounter(grid, new Vector2Int(12, 3));
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            RecipeSO recipe = MakeRecipe("rec_qa_tareas_left");
            CustomerController customer = Track(new GameObject("QA_LeftCustomer")).AddComponent<CustomerController>();
            customer.currentState = CustomerState.Leaving;
            var order = new Table.DinerOrderInfo { customer = customer, recipe = recipe, isDeliveryReserved = true };
            DishInstance dish = CreateDish(recipe);
            worker.carryingDish = dish;
            SetPrivate(worker, "currentlyReservedDinerOrder", order);

            worker.ReleaseReservations();

            Assert.IsNull(worker.carryingDish, "El plato no debe quedar retenido por el ayudante.");
            Assert.IsTrue(counter.readyDishes.Contains(dish),
                "El plato debe quedar disponible en el mostrador para otra comanda.");
            Assert.IsFalse(dish.isReserved, "El plato no debe quedar reservado para siempre.");
            Assert.IsFalse(order.isDeliveryReserved, "La comanda abandonada no puede quedar reservada.");
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void ReleaseReservations_WithFullCounter_KeepsDishInOverflowInsteadOfLosingIt()
        {
            GridManager grid = CreateGrid();
            DeliveryCounter counter = CreateCounter(grid, new Vector2Int(12, 3));
            counter.counterLevel = 1; // capacidad 2
            for (int i = 0; i < counter.GetEffectiveCapacity(); i++)
            {
                Assert.IsTrue(counter.AddDish(CreateDish(MakeRecipe("rec_qa_fill_" + i))));
            }
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            DishInstance dish = CreateDish(MakeRecipe("rec_qa_overflow"));
            worker.carryingDish = dish;

            worker.ReleaseReservations();

            Assert.IsNull(worker.carryingDish);
            Assert.IsTrue(counter.readyDishes.Contains(dish),
                "Con el mostrador lleno el plato debe conservarse en el búfer de desborde.");
        }

        [Test]
        public void DeliveryTask_AbortedAfterPickup_ReturnsDishAndReleasesOrder()
        {
            GridManager grid = CreateGrid();
            DeliveryCounter counter = CreateCounter(grid, new Vector2Int(12, 3));
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(20, 3));
            BlockPerimeter(grid, table); // mesa inalcanzable: rodeada de muebles/obstáculos
            RecipeSO recipe = MakeRecipe("rec_qa_tareas_abort");
            CreateWaitingCustomer(table, recipe);
            Table.DinerOrderInfo order = table.pendingDinerOrders[0];
            order.isDeliveryReserved = true;
            DishInstance dish = CreateDish(recipe);
            counter.readyDishes.Add(dish);
            dish.isReserved = true;
            SetPrivate(worker, "currentlyReservedDish", dish);
            SetPrivate(worker, "currentlyReservedDinerOrder", order);
            Vector3 startPosition = worker.transform.position;

            IEnumerator task = WorkerController.RunTaskRoutine(
                (IEnumerator)InvokePrivate(worker, "DeliveryTaskRoutine", table, dish, order),
                worker.ReleaseReservations);
            Drive(task);

            Assert.IsNull(worker.carryingDish, "El plato no debe quedar retenido por el ayudante.");
            Assert.IsTrue(counter.readyDishes.Contains(dish), "El plato debe volver al mostrador.");
            Assert.IsFalse(dish.isReserved, "El plato no debe quedar reservado para siempre.");
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.AreEqual(0f, Vector3.Distance(startPosition, worker.transform.position), 0.001f,
                "Sin ruta el ayudante no debe teletransportarse a través de los muebles.");
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        // =====================================================================
        // 4) Navegación: respeta muebles y aborta de forma segura
        // =====================================================================

        [Test]
        public void Navigation_RoutesAroundFurnitureAndNeverCrossesBlockedCells()
        {
            GridManager grid = CreateGrid();
            grid.GetCell(12, 3).isWalkable = false; // mueble en el corredor de la cocina

            List<Vector2Int> path = GridPathfinding.FindPath(new Vector2Int(10, 3), new Vector2Int(14, 3));

            Assert.IsNotNull(path, "Debe existir una ruta alternativa por el corredor.");
            Assert.IsFalse(path.Contains(new Vector2Int(12, 3)),
                "La ruta del ayudante no puede cruzar la casilla del mueble.");
            foreach (Vector2Int cell in path)
            {
                Assert.IsTrue(grid.IsWalkable(cell.x, cell.y), $"Celda no transitable en la ruta: {cell}");
            }
            Assert.AreEqual(new Vector2Int(14, 3), path[path.Count - 1]);
        }

        [Test]
        public void Navigation_EnclosedFurnitureHasNoPath()
        {
            GridManager grid = CreateGrid();
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            BlockPerimeter(grid, table);

            Assert.IsNull(GridPathfinding.FindPath(new Vector2Int(10, 3), table),
                "Un mueble encerrado no debe tener ruta: el ayudante aborta en vez de atravesarlo.");
            Assert.IsNull(GridPathfinding.FindPath(new Vector2Int(10, 3), new Vector2Int(14, 3)),
                "La misma celda encerrada tampoco debe resolverse atravesando los muebles.");
        }

        // =====================================================================
        // 5) Pausa / cierre: se detiene sin dejar reservas
        // =====================================================================

        [Test]
        public void PausedTick_KeepsReservationAndDoesNotStartAnotherTask()
        {
            GridManager grid = CreateGrid();
            WorkerController worker = CreateWorker(grid, new Vector2Int(13, 3));
            Table table = CreateTable(grid, new Vector2Int(14, 3));
            CustomerController customer = Track(new GameObject("QA_PauseCustomer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer));
            SetPrivate(worker, "thinkDelay", 0.25f);

            InvokePrivate(worker, "TickWork", 0f); // pausa: Time.deltaTime == 0

            Assert.AreEqual(0.25f, (float)GetPrivate(worker, "thinkDelay"),
                "La pausa no debe consumir el temporizador de decisión.");
            Assert.IsTrue(table.isOrderTakingReserved,
                "La pausa no debe soltar la reserva de la tarea en curso.");
            Assert.AreEqual(WorkerState.WalkingToTakeOrder, worker.currentState);

            InvokePrivate(worker, "TickWork", 1f);

            Assert.IsTrue(table.isOrderTakingReserved,
                "Un ciclo normal no debe iniciar una segunda tarea sobre la misma reserva.");
            Assert.AreEqual(WorkerState.WalkingToTakeOrder, worker.currentState);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        // =====================================================================
        // Utilidades
        // =====================================================================

        private GridManager CreateGrid()
        {
            GridManager grid = Track(new GameObject("QA_Grid")).AddComponent<GridManager>();
            Substitute(typeof(GridManager), grid);
            grid.InitializeGrid();
            return grid;
        }

        private WorkerController CreateWorker(GridManager grid, Vector2Int cell)
        {
            WorkerController worker = Track(new GameObject("QA_Worker")).AddComponent<WorkerController>();
            worker.transform.position = grid.GridToWorld(cell);
            worker.idleGridPos = cell;
            return worker;
        }

        private DeliveryCounter CreateCounter(GridManager grid, Vector2Int cell)
        {
            DeliveryCounter counter = Track(new GameObject("QA_Counter")).AddComponent<DeliveryCounter>();
            counter.gridPosition = cell;
            Substitute(typeof(DeliveryCounter), counter);
            counter.RegisterWithGrid();
            return counter;
        }

        private Table CreateTable(GridManager grid, Vector2Int cell)
        {
            Table table = Track(new GameObject("QA_Table")).AddComponent<Table>();
            table.gridPosition = cell;
            table.RegisterWithGrid();
            return table;
        }

        private CustomerController CreateWaitingCustomer(Table table, RecipeSO recipe)
        {
            CustomerController customer = Track(new GameObject("QA_Customer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            table.RegisterDinerOrder(customer, recipe);
            return customer;
        }

        private RecipeSO MakeRecipe(string id)
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = id;
            recipe.requiredIngredients = new List<IngredientRequirement>();
            return recipe;
        }

        private DishInstance CreateDish(RecipeSO recipe)
        {
            DishInstance dish = Track(new GameObject("QA_Dish")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            return dish;
        }

        private static KitchenActor GetOrAddActor(WorkerController worker)
        {
            KitchenActor actor = worker.GetComponent<KitchenActor>();
            return actor != null ? actor : worker.gameObject.AddComponent<KitchenActor>();
        }

        private static void BlockPerimeter(GridManager grid, GridObject target)
        {
            for (int x = target.gridPosition.x - 1; x <= target.gridPosition.x + target.CurrentSizeX; x++)
            {
                for (int y = target.gridPosition.y - 1; y <= target.gridPosition.y + target.CurrentSizeY; y++)
                {
                    GridCell cell = grid.GetCell(x, y);
                    if (cell != null) cell.isWalkable = false;
                }
            }
        }

        private static void Drive(IEnumerator routine, int maxSteps = 2000)
        {
            int steps = 0;
            while (routine.MoveNext())
            {
                steps++;
                Assert.Less(steps, maxSteps, "La rutina del ayudante no terminó: posible bloqueo.");
            }
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            created.Add(value);
            return value;
        }

        private void Substitute(Type type, object value)
        {
            FieldInfo field = InstanceField(type);
            if (!previousStatics.ContainsKey(field)) previousStatics[field] = field.GetValue(null);
            field.SetValue(null, value);
        }

        private static FieldInfo InstanceField(Type type)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            return type.GetField("<Instance>k__BackingField", flags)
                ?? type.GetField("_instance", flags)
                ?? throw new MissingFieldException(type.FullName, "Instance");
        }

        private static object InvokePrivate(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(info, $"Método no encontrado: {target.GetType().Name}.{method}");
            return info.Invoke(target, args);
        }

        private static void SetPrivate(object target, string fieldName, object value)
        {
            FieldInfo field = FindField(target, fieldName);
            Assert.IsNotNull(field, $"Campo no encontrado: {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static object GetPrivate(object target, string fieldName)
        {
            FieldInfo field = FindField(target, fieldName);
            Assert.IsNotNull(field, $"Campo no encontrado: {target.GetType().Name}.{fieldName}");
            return field.GetValue(target);
        }

        private static FieldInfo FindField(object target, string fieldName)
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null) return field;
            }
            return null;
        }
    }
}
#endif
