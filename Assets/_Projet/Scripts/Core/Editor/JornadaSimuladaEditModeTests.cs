#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("PRUEBA_JORNADA_SIMULADA")]
    public sealed class JornadaSimuladaEditModeTests
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private CicloServicioCompletoEditModeTests service;
        private CicloServicioCompletoEditModeTests.MockSaveManager save;
        private CustomerManager customers;
        private RestaurantOperatingManager restaurant;
        private WorldClockManager clock;
        private WorkerController helper;
        private KitchenActor player;
        private readonly List<Table> tables = new List<Table>();
        private readonly List<CustomerController> diners = new List<CustomerController>();
        private readonly List<CookingStation> stations = new List<CookingStation>();
        private readonly List<DishInstance> dishes = new List<DishInstance>();
        private readonly List<int> days = new List<int>();
        private System.Action<object> left;
        private System.Action<object, bool> served;
        private Random.State randomState;

        private static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, Members).Invoke(target, args);

        private T Manager<T>(string field = "<Instance>k__BackingField") where T : Component
        {
            var manager = service.Create<T>();
            service.Bind(manager, field);
            return manager;
        }

        [SetUp]
        public void SetUp()
        {
            randomState = Random.state;
            service = new CicloServicioCompletoEditModeTests();
            save = service.InitializeService();
            var data = save.CurrentSave;
            data.selectedHelperCharacterID = "test_helper";
            data.helperIntroTriggered = true;
            data.gameDay = data.currentDay = 1;
            data.worldClockInitialized = true;
            data.gameTimeMinutes = 1438;
            clock = Manager<WorldClockManager>();
            JornadaGuardadosEditModeTests.LoadClock(clock);
            GameEvents.OnNewDay += days.Add;
            Manager<AudioManager>("_instance");
            Manager<ObjectPoolManager>();
            restaurant = Manager<RestaurantOperatingManager>();
            customers = Manager<CustomerManager>();
            customers.maxSimultaneousCustomers = 5;
            // Suscribir sólo los dos manejadores de Start, sin restaurar clientes de una partida.
            left = (System.Action<object>)typeof(CustomerManager).GetMethod("HandleCustomerLeft", Members)
                .CreateDelegate(typeof(System.Action<object>), customers);
            served = (System.Action<object, bool>)typeof(CustomerManager).GetMethod("HandleCustomerServed", Members)
                .CreateDelegate(typeof(System.Action<object, bool>), customers);
            GameEvents.OnCustomerLeft += left;
            GameEvents.OnCustomerServed += served;
            helper = service.Create<WorkerController>();
            Manager<WorkerManager>().activeWorkers.Add(helper);
            player = service.Create<KitchenActor>();
            var build = Manager<BuildManager>();
            for (int i = 0; i < 3; i++)
            {
                var table = service.Create<Table>();
                table.gridPosition = new Vector2Int(i * 3, 0);
                ClientesCicloEditModeTests.AttachChair(table, service.Create<Chair>());
                build.activeFurniture.Add(table);
                tables.Add(table);
            }
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnNewDay -= days.Add;
            GameEvents.OnCustomerLeft -= left;
            GameEvents.OnCustomerServed -= served;
            foreach (var diner in diners)
            {
                if (diner == null) continue;
                diner.StopAllCoroutines();
                CustomerOrderDialoguePresenter.Shared.EndOrder(diner.CustomerSessionId);
                // OnSpawnFromPool lo separa de la raíz incluso si falla la prueba antes de salir.
                Object.DestroyImmediate(diner.gameObject);
            }
            foreach (var dish in dishes)
                if (dish != null) Object.DestroyImmediate(dish.gameObject);
            dishes.Clear();
            KitchenActor.ActiveActors.Remove(player);
            foreach (var station in stations)
                CookingStation.allActiveStations.Remove(station);
            if (customers != null) customers.activeCustomers.Clear();
            service.TearDown();
            tables.Clear();
            stations.Clear();
            diners.Clear();
            days.Clear();
            Random.state = randomState;
        }

        private bool CanEnter() => (bool)Call(customers, "CanAdmitCustomers", 1);

        private CustomerController Seat(Table table, RecipeSO recipe, WorkerController worker = null)
        {
            Assert.IsTrue(CanEnter());
            Assert.IsTrue(table.HasAvailableChair());
            var diner = service.Create<CustomerController>();
            diners.Add(diner);
            diner.OnSpawnFromPool();
            customers.activeCustomers.Add(diner);
            GameEvents.TriggerCustomerArrived(diner);
            Assert.LessOrEqual(customers.ActiveCustomerCount, 2);
            table.ReserveForCustomer(diner);
            diner.assignedTable = table;
            diner.assignedChair = table.GetFirstAvailableChair();
            diner.assignedChair.SetOccupied(true);
            table.CustomerSeated(diner);
            diner.orderedDish = recipe;
            diner.currentState = CustomerState.WaitingForOrderTaking;
            if (worker != null) Assert.IsTrue(worker.TryReserveOrderTaking(table, diner));
            // El jugador entrega una comanda automática, sin bono de toma manual.
            Assert.IsTrue(diner.ConfirmOrderTaken(worker, worker == null));
            if (worker != null) worker.ReleaseReservations();
            Assert.IsTrue(OrderBoardService.Instance.TryGetOrder(table, diner, recipe, out _));
            return diner;
        }

        private static void StepMeal(CustomerController diner)
        {
            var routine = (IEnumerator)Call(diner, "WaitEatPayAndLeave", false);
            routine.MoveNext();
        }

        private void Serve(CustomerController diner, WorkerController server)
        {
            var recipe = diner.orderedDish;
            var table = diner.assignedTable;
            var station = service.Create<CookingStation>();
            stations.Add(station);
            station.stationType = recipe.requiredStation;
            var actor = server == null ? player : server.GetComponent<KitchenActor>();
            if (actor == null) actor = server.gameObject.AddComponent<KitchenActor>();
            var dish = CicloServicioCompletoEditModeTests.Cook(station, actor, recipe);
            dishes.Add(dish);
            Assert.IsTrue(station.ReservePickup(actor));
            Assert.AreSame(dish, station.TakeFinishedDish(actor));
            diner.currentPatience = diner.maxPatience * 0.5f;
            diner.eatingDuration = 0f;
            Assert.IsTrue(diner.ReceiveDishFrom(dish, server));
            save.isSaveDirty = false;
            StepMeal(diner);
            Assert.IsTrue(save.isSaveDirty);
            // EditMode no avanza el paseo hasta la puerta.
            if (diner.currentState != CustomerState.Leaving)
                ((IEnumerator)Call(diner, "LeaveRestaurantRoutine")).MoveNext();
            Assert.IsTrue(table.needsCleaning);
            Call(diner, "FinishDeparture");
            table.StartCleaning();
            table.FinishCleaning();
        }

        [TestCase(1)]
        [TestCase(2)]
        public void Jornada_DosCobrosUnAbandonoYCierreConSalidaAtascada(int level)
        {
            var progression = Manager<ProgressionManager>();
            typeof(ProgressionManager).GetField("currentLevel", Members).SetValue(progression, level);
            save.CurrentSave.level = level;
            var completo = service.StockRecipe("rec_completo_italiano");
            var tea = service.StockRecipe("rec_te");
            int initial = EconomyManager.Instance.Coins;
            int expected = initial + completo.sellPrice + tea.sellPrice;
            restaurant.OpenRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Open, restaurant.State);
            int writes = save.Writes;
            var first = Seat(tables[0], completo);
            var second = Seat(tables[1], tea, helper);
            Assert.AreEqual(2, customers.ActiveCustomerCount);
            Assert.IsTrue(tables[2].HasAvailableChair());
            Assert.IsFalse(CanEnter());
            Assert.AreEqual(2, OrderBoardService.Instance.GetActiveOrders().Count);

            Serve(first, null);
            Assert.AreEqual(initial + completo.sellPrice, EconomyManager.Instance.Coins);
            Assert.AreEqual(1, customers.ActiveCustomerCount);
            clock.AdvanceGameMinute();
            Assert.AreEqual(1439, clock.CurrentMinutesOfDay);
            Assert.IsEmpty(days);
            var third = Seat(tables[2], completo);
            Serve(second, helper);
            Assert.AreEqual(expected, EconomyManager.Instance.Coins);
            Assert.AreEqual(2, save.PaymentRequests);
            Assert.AreEqual(2, save.CurrentSave.customersServedTotal);
            Assert.AreEqual(writes, save.Writes);
            Assert.IsTrue((bool)typeof(VillaDelChef.Save.SaveManager)
                .GetField("saveSoonPending", Members).GetValue(save));

            // Dejar un instante de paciencia y cruzar el umbral dentro de la rutina real.
            third.currentPatience = 1f;
            Assert.IsFalse(third.AdvancePatience(0.1f));
            third.currentPatience = 0f;
            StepMeal(third);
            Assert.IsTrue(OrderBoardService.Instance.TryGetOrder(tables[2], third, completo, out var abandoned));
            Assert.AreEqual(OrderBoardService.OrderState.Cancelled, abandoned.state);
            Assert.IsEmpty(tables[2].pendingDinerOrders);
            if (third.currentState != CustomerState.Leaving)
                ((IEnumerator)Call(third, "LeaveRestaurantRoutine")).MoveNext();
            Assert.AreEqual(CustomerState.Leaving, third.currentState);
            Assert.AreEqual(expected, EconomyManager.Instance.Coins);
            third.enabled = false;
            restaurant.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, restaurant.State);
            Assert.IsFalse(CanEnter());
            CierreClientesAtascadosEditModeTests.TickClosing(restaurant, 17f);
            Assert.AreEqual(CustomerState.Leaving, third.currentState);
            Assert.AreEqual(RestaurantOperatingState.Closing, restaurant.State);
            clock.AdvanceGameMinute();
            CierreClientesAtascadosEditModeTests.TickClosing(restaurant, 15f);
            Assert.AreEqual(RestaurantOperatingState.Closed, restaurant.State);
            Assert.IsEmpty(customers.activeCustomers);
            Assert.IsEmpty(OrderBoardService.Instance.GetActiveOrders());
            // GetActiveOrders filtra las canceladas y entregadas aunque sigan en el tablero.
            Assert.IsEmpty((IDictionary)typeof(OrderBoardService).GetField("_activeOrders", Members)
                .GetValue(OrderBoardService.Instance));
            foreach (var diner in diners) Assert.IsFalse(diner.gameObject.activeSelf);
            foreach (var table in tables)
            {
                Assert.IsTrue(table.HasAvailableChair());
                Assert.IsFalse(table.chairs[0].isOccupied);
                Assert.IsFalse(table.isOrderTakingReserved || table.isCleaningReserved || table.isReserved);
                Assert.IsNull(table.currentCustomer);
                Assert.IsNull(table.currentOrder);
                Assert.IsEmpty(table.pendingDinerOrders);
            }
            Assert.IsTrue(helper.IsAvailableForKitchenCommand);
            foreach (string field in new[] { "currentlyReservedTable", "currentlyReservedDeliveryTable",
                "currentlyReservedDinerOrder", "currentlyReservedDish", "currentlyTargetedCustomer" })
                Assert.IsNull(typeof(WorkerController).GetField(field, Members).GetValue(helper), field);
            Assert.AreEqual(expected, EconomyManager.Instance.Coins);
            Assert.AreEqual(expected, save.CurrentSave.coins);
            Assert.AreEqual(2, save.PaymentRequests);
            Assert.AreEqual(2, save.CurrentSave.customersServedTotal);
            CollectionAssert.AreEqual(new[] { 2 }, days);
            Assert.AreEqual(2, clock.DayOfPlaythrough);
            Assert.AreEqual(0, clock.CurrentMinutesOfDay);
            Assert.AreEqual(2, save.CurrentSave.gameDay);
            Assert.AreEqual(2, save.CurrentSave.currentDay);
            Assert.AreEqual(0, save.CurrentSave.gameTimeMinutes);
        }
    }
}
#endif
