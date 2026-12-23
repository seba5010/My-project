using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    public sealed class WorkerLifecycleEditModeTests
    {
        private sealed class MemorySave : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() => isSaveDirty = true;
        }

        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<Object> created = new List<Object>();
        private readonly Dictionary<FieldInfo, object> previous = new Dictionary<FieldInfo, object>();
        private MemorySave save;
        private WorkerManager manager;
        private GridManager grid;
        private readonly Vector2Int start = new Vector2Int(13, 3);

        private T New<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private void Substitute(System.Type type, object value, string name = "<Instance>k__BackingField")
        {
            var field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (!previous.ContainsKey(field)) previous.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        private static object Call(object target, string method, params object[] args)
        {
            // Acepta métodos públicos o privados para tolerar refactors de visibilidad (ej. ReturnDishRoutine).
            var m = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(m, $"Método no encontrado por reflexión: {target.GetType().Name}.{method}");
            return m.Invoke(target, args);
        }

        private static void Set(object target, string field, object value) =>
            target.GetType().GetField(field, Private).SetValue(target, value);

        [SetUp]
        public void SetUp()
        {
            Substitute(typeof(RuntimeLifecycle), false, "quitting");
            Substitute(typeof(SaveManager), false, "_applicationQuitting");
            Substitute(typeof(WorkerController), false, nameof(WorkerController.ShowHelperBubbles));
            save = New<MemorySave>();
            Substitute(typeof(SaveManager), save, "_instance");
            manager = New<WorkerManager>();
            Substitute(typeof(WorkerManager), manager);
            grid = New<GridManager>();
            Substitute(typeof(GridManager), grid);
            grid.InitializeGrid();
            Substitute(typeof(DeliveryCounter), null);
            Substitute(typeof(PreservationManager), null);
            Substitute(typeof(BuildManager), null);
            Substitute(typeof(CustomerManager), null);
        }

        [TearDown]
        public void TearDown()
        {
            if (manager != null) manager.ReconcileHelper(new SaveData());
            for (int i = created.Count - 1; i >= 0; i--)
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            created.Clear();
            foreach (var pair in previous) pair.Key.SetValue(null, pair.Value);
            previous.Clear();
        }

        private WorkerController Worker()
        {
            var worker = New<WorkerController>();
            worker.transform.position = grid.GridToWorld(start);
            worker.idleGridPos = start;
            return worker;
        }

        private static IEnumerator Task(WorkerController worker, string name, params object[] args) =>
            WorkerController.RunTaskRoutine((IEnumerator)Call(worker, name, args), worker.ReleaseReservations);

        [TestCase("table")]
        [TestCase("customer")]
        [TestCase("grid")]
        public void TakingOrder_LosesTargetDuringWalk(string reason)
        {
            var worker = Worker();
            var table = New<Table>();
            table.gridPosition = start + Vector2Int.right * 3;
            var customer = New<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer));
            var task = Task(worker, "TakeOrderTaskRoutine", table, customer);
            Assert.IsTrue(task.MoveNext());
            Assert.IsInstanceOf<WaitForFixedUpdate>(task.Current);
            if (reason == "table") Object.DestroyImmediate(table.gameObject);
            if (reason == "customer") customer.enabled = false;
            if (reason == "grid") Substitute(typeof(GridManager), null);
            Assert.IsFalse(task.MoveNext());
            if (table != null) Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Cleaning_CancellationRestoresDirtyOrRespectsReoccupiedTable(bool cancel)
        {
            var worker = Worker();
            var table = New<Table>();
            table.gridPosition = start;
            table.tableState = TableState.Dirty;
            table.needsCleaning = table.isCleaningReserved = true;
            Set(worker, "currentlyReservedTable", table);
            var task = Task(worker, "CleaningTaskRoutine", table);
            Assert.IsTrue(task.MoveNext());
            Assert.AreEqual(TableState.Cleaning, table.tableState);
            if (cancel)
            {
                table.isOrderTakingReserved = true;
                ((System.IDisposable)task).Dispose();
            }
            else
            {
                table.tableState = TableState.Occupied;
                table.needsCleaning = table.isCleaningReserved = false;
                Assert.IsFalse(task.MoveNext());
            }
            Assert.AreEqual(cancel ? TableState.Dirty : TableState.Occupied, table.tableState);
            Assert.IsFalse(table.isCleaningReserved || table.isOrderTakingReserved);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        private Table.DinerOrderInfo Order(Table table)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = "worker_lifecycle";
            var customer = New<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            table.RegisterDinerOrder(customer, recipe);
            return table.pendingDinerOrders[0];
        }

        [TestCase("served")]
        [TestCase("expired")]
        [TestCase("removed")]
        [TestCase("reassigned")]
        public void Delivery_InvalidatedBeforePickup_ReleasesBothReservations(string reason)
        {
            var worker = Worker();
            var table = New<Table>();
            var order = Order(table);
            var counter = New<DeliveryCounter>();
            Substitute(typeof(DeliveryCounter), counter);
            counter.gridPosition = start + Vector2Int.right * 3;
            var dish = New<DishInstance>();
            dish.recipeData = order.recipe;
            counter.readyDishes.Add(dish);
            dish.isReserved = order.isDeliveryReserved = true;
            Set(worker, "currentlyReservedDish", dish);
            Set(worker, "currentlyReservedDinerOrder", order);
            var task = Task(worker, "DeliveryTaskRoutine", table, dish, order);
            Assert.IsTrue(task.MoveNext());
            Assert.IsInstanceOf<WaitForFixedUpdate>(task.Current);
            if (reason == "served") order.isServed = true;
            if (reason == "expired") dish.MarkExpired();
            if (reason == "removed") counter.readyDishes.Clear();
            if (reason == "reassigned") order.customer.assignedTable = New<Table>();
            Assert.IsFalse(task.MoveNext());
            Assert.IsFalse(dish.isReserved || order.isDeliveryReserved);
            Assert.IsNull(worker.carryingDish);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Delivery_AfterPickup_OnlyFreshDishReturnsOnce(bool expires)
        {
            var worker = Worker();
            var counter = New<DeliveryCounter>();
            Substitute(typeof(DeliveryCounter), counter);
            counter.gridPosition = start;
            var table = New<Table>();
            table.gridPosition = start + Vector2Int.right * 3;
            var order = Order(table);
            var dish = New<DishInstance>();
            dish.recipeData = order.recipe;
            counter.readyDishes.Add(dish);
            dish.isReserved = order.isDeliveryReserved = true;
            Set(worker, "currentlyReservedDish", dish);
            Set(worker, "currentlyReservedDinerOrder", order);
            var task = Task(worker, "DeliveryTaskRoutine", table, dish, order);
            Assert.IsTrue(task.MoveNext());
            Assert.AreSame(dish, worker.carryingDish);
            Assert.IsEmpty(counter.readyDishes);
            if (expires) dish.MarkExpired();
            else order.isServed = true;
            Assert.IsFalse(task.MoveNext());
            worker.ReleaseReservations();
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.AreEqual(expires, dish == null);
            Assert.AreEqual(expires ? 0 : 1, counter.readyDishes.Count);
            if (!expires) Assert.AreSame(dish, counter.readyDishes[0]);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void FullCounter_WaitEndsOnExpiryOrOverflow(bool expires)
        {
            var worker = Worker();
            var counter = New<DeliveryCounter>();
            Substitute(typeof(DeliveryCounter), counter);
            counter.gridPosition = start;
            int capacity = counter.GetEffectiveCapacity();
            for (int i = 0; i < capacity; i++) counter.readyDishes.Add(New<DishInstance>());
            var dish = worker.carryingDish = New<DishInstance>();
            var task = Task(worker, "ReturnDishRoutine");
            Assert.IsTrue(task.MoveNext());
            Assert.AreEqual(WorkerState.WaitingCounterSpace, worker.currentState);
            if (expires) dish.MarkExpired();
            else Assert.IsTrue(task.MoveNext());
            Assert.IsFalse(task.MoveNext());
            Assert.AreEqual(expires ? capacity : capacity + 1, counter.readyDishes.Count);
            Assert.AreEqual(expires, dish == null);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void WaitingRecipes_CustomerFallbackDoesNotReopenReservedOrServedOrder()
        {
            var worker = Worker();
            var table = New<Table>();
            var order = Order(table);
            var customers = New<CustomerManager>();
            Substitute(typeof(CustomerManager), customers);
            customers.activeCustomers.Add(order.customer);
            List<RecipeSO> Recipes() => (List<RecipeSO>)Call(worker, "CollectWaitingRecipes");
            CollectionAssert.Contains(Recipes(), order.recipe);
            order.isDeliveryReserved = true;
            Assert.IsEmpty(Recipes());
            order.isDeliveryReserved = false;
            order.isServed = true;
            Assert.IsEmpty(Recipes());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DespawnOrStationDisable_ReleasesStationAndKitchenControl(bool fire)
        {
            var worker = Worker();
            manager.activeWorkers.Add(worker);
            var actor = worker.gameObject.AddComponent<KitchenActor>();
            Set(actor, "worker", worker);
            var station = New<CookingStation>();
            station.currentState = StationState.DishReady;
            station.finishedDish = New<DishInstance>();
            Assert.IsTrue(station.ReservePickup(actor));
            Set(actor, "station", station);
            Set(actor, "<IsBusy>k__BackingField", true);
            worker.SetKitchenControl(true);
            if (fire) manager.DespawnWorker(worker);
            else
            {
                Call(station, "OnDisable");
                Assert.IsFalse(actor.IsBusy);
                Assert.IsTrue(worker.IsAvailableForKitchenCommand);
            }
            Assert.IsNull(station.TaskOwner);
            if (fire) Assert.IsEmpty(manager.activeWorkers);
        }

        [Test]
        public void NoContract_DummyAndPlayerAreRejected()
        {
            var dummy = ScriptableObject.CreateInstance<WorkerSO>();
            created.Add(dummy);
            dummy.workerID = "worker_tomas";
            manager.SpawnWorker(dummy, start);
            Assert.IsEmpty(manager.activeWorkers);
            var friend = HelperIntroDialogUI.GetEligibleHelperFriends()[0];
            HelperIntroDialogUI.ApplyHelperToRestaurant(friend, HelperIntroDialogUI.ResolveDefaultChefOutfit(friend));
            Assert.IsEmpty(manager.activeWorkers);
            save.CurrentSave.selectedPlayerCharacterID = save.CurrentSave.selectedHelperCharacterID = friend.characterID;
            manager.ReconcileHelper(save.CurrentSave);
            Assert.IsEmpty(manager.activeWorkers);
        }

        [Test]
        public void Reconcile_DeduplicatesReferencesAndReplacesDisabledHelper()
        {
            save.CurrentSave.selectedHelperCharacterID = HelperIntroDialogUI.GetEligibleHelperFriends()[0].characterID;
            manager.ReconcileHelper(save.CurrentSave);
            var worker = manager.GetActiveHelper(save.CurrentSave);
            manager.activeWorkers.Add(worker);
            manager.ReconcileHelper(save.CurrentSave);
            Assert.AreEqual(1, manager.activeWorkers.Count);
            Assert.AreSame(worker, manager.GetActiveHelper(save.CurrentSave));
            worker.enabled = false;
            manager.ReconcileHelper(save.CurrentSave);
            Assert.IsTrue(worker == null);
            Assert.AreEqual(1, manager.activeWorkers.Count);
            Assert.IsNotNull(manager.GetActiveHelper(save.CurrentSave));
            manager.ReconcileHelper(null);
            Assert.IsEmpty(manager.activeWorkers);
        }

        [Test]
        public void Pausing_FreezesThinkDelayAndResumesOnceTimeAdvances()
        {
            var worker = Worker();
            var delay = typeof(WorkerController).GetField("thinkDelay", Private);
            delay.SetValue(worker, 0.25f);
            Call(worker, "TickWork", 0f);
            Assert.AreEqual(0.25f, delay.GetValue(worker));
            Call(worker, "TickWork", 0.125f);
            Assert.AreEqual(0.125f, delay.GetValue(worker));
        }

        [Test]
        public void PauseSaveReloadThenReplaceAndFire_OneFriendNoStaleReservations()
        {
            var friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2);
            save.CurrentSave.selectedHelperCharacterID = friends[0].characterID;
            Call(manager, "Start");
            var worker = manager.GetActiveHelper(save.CurrentSave);
            Assert.IsNotNull(worker);
            var table = New<Table>();
            var customer = New<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer));
            Call(worker, "TickWork", 0f);
            typeof(SaveManager).GetMethod("NotifySaveGame", Private).Invoke(save, new object[] { save.CurrentSave });
            Assert.IsTrue(table.isOrderTakingReserved);
            Assert.IsTrue(save.CurrentSave.workerBlockReasons.ContainsKey(worker.workerData.workerID));
            save.CurrentSave = new SaveData { selectedHelperCharacterID = friends[0].characterID };
            typeof(SaveManager).GetMethod("NotifyLoadGame", Private).Invoke(save, new object[] { save.CurrentSave });
            manager.ReconcileHelper(save.CurrentSave);
            Assert.AreSame(worker, manager.GetActiveHelper(save.CurrentSave));
            Assert.AreEqual(1, manager.activeWorkers.Count);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer));
            save.CurrentSave.selectedHelperCharacterID = friends[1].characterID;
            manager.ReconcileHelper(save.CurrentSave);
            Assert.IsTrue(worker == null);
            Assert.IsFalse(table.isOrderTakingReserved);
            var replacement = manager.GetActiveHelper(save.CurrentSave);
            Assert.AreSame(friends[1], replacement.GetComponent<CharacterAppearanceController>().CurrentCharacter);
            Assert.IsTrue(replacement.TryReserveOrderTaking(table, customer));
            save.CurrentSave.selectedHelperCharacterID = "";
            manager.ReconcileHelper(save.CurrentSave);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsEmpty(manager.activeWorkers);
        }
    }
}
