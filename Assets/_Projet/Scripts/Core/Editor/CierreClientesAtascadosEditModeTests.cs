#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Workers;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("CIERRE_SIN_CLIENTES_ATASCADOS")]
    public sealed class CierreClientesAtascadosEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;
            public int PaymentRequests;
            public int Writes;
            public override void MarkDirty() => isSaveDirty = true;
            public override bool SaveGame() { Writes++; return true; }
            public override void RequestSaveSoon(string motivo)
            {
                if (motivo == "cobro_cliente") PaymentRequests++;
                base.RequestSaveSoon(motivo);
            }
        }

        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly Stack<System.Action> restore = new Stack<System.Action>();
        private GameObject root;
        private CustomerManager customers;
        private RestaurantOperatingManager operating;
        private CustomerController customer;
        private Table table;
        private Chair chair;
        private MockSaveManager save;
        private OrderBoardService board;
        private EconomyManager economy;

        private T Create<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        // Leer el campo evita que el getter busque o cree gestores fuera de la prueba.
        private void Bind<T>(T value, string name = "<Instance>k__BackingField")
        {
            var field = typeof(T).GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, typeof(T).Name + "." + name);
            object previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject(nameof(CierreClientesAtascadosEditModeTests));
            var saveObject = new GameObject("Guardado en memoria");
            saveObject.transform.SetParent(root.transform, false);
            saveObject.SetActive(false);
            save = saveObject.AddComponent<MockSaveManager>();
            Bind<SaveManager>(save, "_instance");
            Bind(Create<RecipeMasteryManager>(), "_instance");
            Bind<DeliveryCounter>(null);
            Bind<FrenzyManager>(null);
            Bind<MiracleManager>(null);
            Bind<ProgressionManager>(null);
            Bind<QuestManager>(null);
            Bind<FloatingTextManager>(null);
            economy = Create<EconomyManager>();
            Bind(economy, "_instance");
            customers = Create<CustomerManager>();
            Bind(customers);
            Bind(Create<ObjectPoolManager>());
            Bind(Create<WorkerManager>());
            Bind(Create<AudioManager>(), "_instance");
            Bind<WorldClockManager>(null);
            operating = Create<RestaurantOperatingManager>();
            Bind(operating);
            board = Create<OrderBoardService>();
            Bind(board);
            board.Initialize();
            table = Create<Table>();
            chair = Create<Chair>();
            table.chairs.Add(chair);
            chair.SetOccupied(true);
            customer = Create<CustomerController>();
            customer.OnSpawnFromPool();
            customer.enabled = false; // Sin movimiento: simula una ruta que nunca termina.
            customer.assignedChair = chair;
            customer.assignedTable = table;
            table.currentCustomer = customer;
            table.isReserved = true;
            customer.orderedDish = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            Assert.NotNull(customer.orderedDish);
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = 30f;
            customers.activeCustomers.Add(customer);
            operating.OpenRestaurant();
            operating.CloseRestaurant();
        }

        [TearDown]
        public void TearDown()
        {
            if (board != null) board.Shutdown();
            if (customer != null) CustomerOrderDialoguePresenter.Shared.EndOrder(customer.CustomerSessionId);
            if (customers != null) customers.activeCustomers.Clear();
            if (root != null) Object.DestroyImmediate(root);
            while (restore.Count > 0) restore.Pop().Invoke();
        }

        private void Tick(float seconds) => TickClosing(operating, seconds);

        internal static void TickClosing(RestaurantOperatingManager operating, float seconds) =>
            typeof(RestaurantOperatingManager).GetMethod("TickClosing", Members)
                .Invoke(operating, new object[] { seconds });

        [Test]
        public void EsperaSinCobro_LiberaComandaMesaYSilla_YVuelveAlPoolSiNoCamina()
        {
            var recipe = customer.orderedDish;
            table.RegisterDinerOrder(customer, recipe);
            typeof(CustomerController).GetMethod("PublishOrderEventOnce", Members).Invoke(customer, null);
            var worker = Create<WorkerController>();
            WorkerManager.Instance.activeWorkers.Add(worker);
            var order = table.pendingDinerOrders[0];
            order.isDeliveryReserved = true;
            typeof(WorkerController).GetField("currentlyReservedDinerOrder", Members).SetValue(worker, order);
            int coins = economy.Coins;
            int reputation = economy.Reputation;
            Tick(16f);
            Assert.IsTrue(board.TryGetOrder(table, customer, recipe, out _));
            Assert.IsTrue(chair.isOccupied);
            operating.CloseRestaurant();
            Tick(1f);
            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
            Assert.IsFalse(board.TryGetOrder(table, customer, recipe, out _));
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.IsEmpty(table.pendingDinerOrders);
            Assert.IsFalse(table.isReserved);
            Assert.IsNull(table.currentCustomer);
            Assert.IsFalse(chair.isOccupied);
            Tick(14f);
            Assert.AreEqual(RestaurantOperatingState.Closing, operating.State);
            Tick(1f);
            Assert.IsFalse(customer.gameObject.activeSelf);
            Assert.IsEmpty(customers.activeCustomers);
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
            Assert.AreEqual(coins, economy.Coins);
            Assert.AreEqual(reputation, economy.Reputation);
            Assert.Zero(save.PaymentRequests);
        }

        [TestCase(CustomerState.Eating)]
        [TestCase(CustomerState.Paying)]
        public void ComidaServida_CobraUnaVezInclusoSiFallaLaSalida(CustomerState state)
        {
            customer.currentState = state;
            int coins = economy.Coins;
            Tick(17f);
            int paid = economy.Coins;
            Assert.Greater(paid, coins);
            Tick(15f);
            Assert.AreEqual(paid, economy.Coins);
            Assert.AreEqual(1, save.PaymentRequests);
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
        }

        [Test]
        public void DespedidaAtascada_NoRepiteCobroConfirmado()
        {
            customer.currentState = CustomerState.Paying;
            typeof(CustomerController).GetField("paymentCommitted", Members).SetValue(customer, true);
            int coins = economy.Coins;
            Tick(17f);
            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
            Assert.AreEqual(coins, economy.Coins);
            Assert.Zero(save.PaymentRequests);
        }

        [Test]
        public void Reabrir_ReiniciaElPlazo()
        {
            Tick(16f);
            operating.OpenRestaurant();
            Tick(100f);
            operating.CloseRestaurant();
            Tick(1f);
            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState);
            Assert.IsTrue(chair.isOccupied);
        }
    }
}
#endif
