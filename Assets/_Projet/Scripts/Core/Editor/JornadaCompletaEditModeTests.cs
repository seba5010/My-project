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
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("QA_JORNADA_COMPLETA")]
    public sealed class JornadaCompletaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;
            public int PaymentRequests;
            public int Writes;

            public override void MarkDirty() => isSaveDirty = true;
            public override bool SaveGame()
            {
                Writes++;
                return true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                if (motivo == "cobro_cliente") PaymentRequests++;
                base.RequestSaveSoon(motivo);
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly Stack<Action> restore = new Stack<Action>();
        private GameObject root;
        private MockSaveManager save;
        private EconomyManager economy;
        private GridManager grid;
        private BuildManager build;
        private CustomerManager customers;
        private RestaurantOperatingManager operating;
        private OrderBoardService board;
        private ShiftSummaryService shiftSummary;
        private DaySummaryUI daySummary;
        private DeliveryCounter deliveryCounter;
        private InventoryManager inventory;
        private RecipeManager recipes;
        private ProgressionManager progression;
        private WorkerManager workers;

        private bool hadDayHistoryKey;
        private string previousDayHistory;

        private T Create<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        private void Bind<T>(T value, string fieldName = "<Instance>k__BackingField")
        {
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            Assert.IsNotNull(field, $"{typeof(T).Name}.{fieldName}");
            object previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private T CreateAndAwake<T>(string fieldName = "<Instance>k__BackingField") where T : Component
        {
            foreach (var existing in UnityEngine.Object.FindObjectsOfType<T>(true))
            {
                if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            Bind<T>(null, fieldName);
            T instance = Create<T>();
            InvokeLifecycle(instance, "Awake");
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            if (field != null && field.GetValue(null) == null)
            {
                field.SetValue(null, instance);
            }
            return instance;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceMembers);
            method?.Invoke(target, null);
        }

        [SetUp]
        public void SetUp()
        {
            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);

            root = new GameObject(nameof(JornadaCompletaEditModeTests));

            var saveObject = new GameObject("MockSaveManager");
            saveObject.transform.SetParent(root.transform, false);
            saveObject.SetActive(false);
            save = saveObject.AddComponent<MockSaveManager>();
            Bind<SaveManager>(save, "_instance");

            Bind<PhoneUIController>(null, "active");
            Bind<FrenzyManager>(null);
            Bind<MiracleManager>(null);
            Bind<QuestManager>(null);
            Bind<FloatingTextManager>(null);
            Bind<WorldClockManager>(null);
            Bind<ObjectPoolManager>(null);
            Bind(Create<AudioManager>(), "_instance");
            Bind(Create<RecipeMasteryManager>(), "_instance");

            economy = CreateAndAwake<EconomyManager>("_instance");
            InvokeLifecycle(economy, "OnEnable");
            InvokeLifecycle(economy, "Start");

            grid = CreateAndAwake<GridManager>();
            build = CreateAndAwake<BuildManager>();
            inventory = CreateAndAwake<InventoryManager>();
            recipes = CreateAndAwake<RecipeManager>("_instance");
            progression = CreateAndAwake<ProgressionManager>();
            workers = CreateAndAwake<WorkerManager>();

            deliveryCounter = CreateAndAwake<DeliveryCounter>();
            InvokeLifecycle(deliveryCounter, "Start");

            operating = CreateAndAwake<RestaurantOperatingManager>();
            InvokeLifecycle(operating, "OnEnable");
            InvokeLifecycle(operating, "Start");

            customers = CreateAndAwake<CustomerManager>();
            InvokeLifecycle(customers, "Start");

            board = CreateAndAwake<OrderBoardService>();
            InvokeLifecycle(board, "OnEnable");
            board.Initialize();

            shiftSummary = CreateAndAwake<ShiftSummaryService>();
            InvokeLifecycle(shiftSummary, "OnEnable");
            InvokeLifecycle(shiftSummary, "Start");

            daySummary = CreateAndAwake<DaySummaryUI>();
            InvokeLifecycle(daySummary, "OnEnable");
            InvokeLifecycle(daySummary, "Start");

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
            DayStatsTracker.AttachOperatingManager(operating);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                DayStatsTracker.DetachOperatingManager();
                DayStatsTracker.Reset();

                if (customers != null)
                {
                    foreach (var c in customers.activeCustomers.ToArray())
                    {
                        if (c == null) continue;
                        c.StopAllCoroutines();
                        CustomerOrderDialoguePresenter.Shared.EndOrder(c.CustomerSessionId);
                    }
                    customers.activeCustomers.Clear();
                }

                if (board != null) board.Shutdown();
                CookingStation.allActiveStations.Clear();
                KitchenActor.ActiveActors.Clear();

                if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
                else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);

                if (root != null) UnityEngine.Object.DestroyImmediate(root);
            }
            finally
            {
                while (restore.Count > 0)
                {
                    restore.Pop().Invoke();
                }
            }
        }

        private Table CreateTableWithChair(Vector2Int pos)
        {
            var table = Create<Table>();
            table.gridPosition = pos;
            var chair = Create<Chair>();
            chair.gridPosition = pos + Vector2Int.down;
            chair.attachedTable = table;
            table.chairs.Add(chair);
            build.activeFurniture.Add(table);
            return table;
        }

        private RecipeSO StockRecipe(string id)
        {
            var recipe = Resources.Load<RecipeSO>("Recipes/" + id);
            Assert.IsNotNull(recipe, "Debe existir la receta " + id);
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);
            foreach (var req in recipe.requiredIngredients)
            {
                Assert.IsTrue(inventory.AddItem(req.ingredient.ingredientID, req.amount));
            }
            return recipe;
        }

        private DishInstance CookOnStation(CookingStation station, KitchenActor actor, RecipeSO recipe)
        {
            Assert.IsTrue(station.CanCook(recipe, out string reason), reason);
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            FieldInfo nextPrep = typeof(CookingStation).GetField("nextPrepTime", InstanceMembers);
            for (int i = 0; i < station.PreparationStepCount; i++)
            {
                nextPrep.SetValue(station, 0f);
                station.AdvancePreparation(i);
            }
            Assert.IsTrue(station.CommitCooking(actor));
            Assert.AreEqual(StationState.Cooking, station.currentState);
            station.AdvanceSuspendedTime(station.Duration);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.FinishedDish);
            return station.FinishedDish;
        }

        private static void SeedEligibleCustomers(CustomerManager mgr, int count)
        {
            var loadedTypes = Resources.LoadAll<CustomerSO>("Customers");
            if (loadedTypes != null && loadedTypes.Length > 0)
            {
                mgr.availableCustomerTypes.AddRange(loadedTypes);
            }
            else
            {
                var type = ScriptableObject.CreateInstance<CustomerSO>();
                type.customerID = "qa_normal";
                type.customerTitle = "Comensal QA";
                type.unlockLevel = 1;
                type.archetype = CustomerArchetype.Normal;
                type.tipProbability = 1f;
                type.tipMultiplier = 1f;
                type.reputationReward = 1;
                mgr.availableCustomerTypes.Add(type);
            }

            var ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            for (int i = 0; i < ids.Count && mgr.availableFriends.Count < count; i++)
            {
                var ch = CharacterCatalog.Load(ids[i]);
                if (ch != null && ch.canAppearAsCustomer && ch.HasValidWalkAndIdle() &&
                    ch.GetAnimator(CharacterOutfit.Normal, false) != null)
                {
                    mgr.availableFriends.Add(ch);
                }
            }
            Assert.GreaterOrEqual(mgr.availableFriends.Count, count, "Se requieren personajes elegibles en CharacterCatalog");
        }

        [Test]
        public void JornadaCompleta_AperturaLlegadaPedidoCoccionEntregaPagoSalidaCierreYResumen()
        {
            RecipeSO recipe = StockRecipe("rec_completo_italiano");
            Table table = CreateTableWithChair(new Vector2Int(10, 10));
            Chair chair = table.chairs[0];

            var station = Create<CookingStation>();
            station.stationType = recipe.requiredStation;
            InvokeLifecycle(station, "OnEnable");
            var actor = Create<KitchenActor>();
            InvokeLifecycle(actor, "Awake");
            InvokeLifecycle(actor, "OnEnable");

            operating.OpenRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Open, operating.State);
            Assert.IsTrue(operating.IsOpen);

            int startCoins = economy.Coins;

            // Llegada y asiento del cliente
            var customer = Create<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.assignedChair = chair;
            table.currentCustomer = customer;
            table.isReserved = true;
            chair.SetOccupied(true);
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = 50f;
            customer.eatingDuration = 0f;
            customers.activeCustomers.Add(customer);

            // Pedido registrado en mesa y tablero
            table.RegisterDinerOrder(customer, recipe);
            typeof(CustomerController).GetMethod("PublishOrderEventOnce", InstanceMembers).Invoke(customer, null);
            Assert.IsTrue(board.TryGetOrder(table, customer, recipe, out var pendingOrder));
            Assert.AreEqual(OrderBoardService.OrderState.Pending, pendingOrder.state);

            // Cocción en CookingStation y depósito en DeliveryCounter
            DishInstance dish = CookOnStation(station, actor, recipe);
            Assert.IsTrue(board.TryGetOrder(table, customer, recipe, out var readyOrder));
            Assert.AreEqual(OrderBoardService.OrderState.Ready, readyOrder.state);

            Assert.IsTrue(station.ReservePickup(actor));
            DishInstance taken = station.TakeFinishedDish(actor);
            Assert.AreSame(dish, taken);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);

            Assert.IsTrue(deliveryCounter.AddDish(taken));
            Assert.Contains(taken, deliveryCounter.readyDishes);
            DishInstance counterDish = deliveryCounter.TakeSpecificDish(taken);
            Assert.AreSame(taken, counterDish);
            Assert.IsEmpty(deliveryCounter.readyDishes);

            // Entrega al cliente
            Assert.IsTrue(customer.ReceiveDishFrom(counterDish, null));
            Assert.IsTrue(table.pendingDinerOrders[0].isServed);
            Assert.AreEqual(CustomerState.Eating, customer.currentState);

            // Pago y propina en EconomyManager
            var routine = (IEnumerator)typeof(CustomerController)
                .GetMethod("WaitEatPayAndLeave", InstanceMembers)
                .Invoke(customer, new object[] { false });
            routine.MoveNext();

            int coinsEarned = economy.Coins - startCoins;
            Assert.GreaterOrEqual(coinsEarned, recipe.sellPrice);
            Assert.AreEqual(coinsEarned,
                economy.TotalDishSales + economy.TotalRegularTips + economy.TotalMusicTips + economy.TotalOtherBonuses);
            Assert.AreEqual(economy.TotalDishSales, DayStatsTracker.Income);
            Assert.AreEqual(economy.TotalRegularTips + economy.TotalMusicTips, DayStatsTracker.Tips);
            Assert.AreEqual(1, DayStatsTracker.CustomersServed);

            // Salida del cliente y limpieza de mesa/silla/tablero
            InvokeLifecycle(customer, "RequestClosingExit");
            LogAssert.Expect(LogType.Error, new Regex(@"Destroy may not be called from edit mode! Use DestroyImmediate instead\."));
            InvokeLifecycle(customer, "FinishDeparture");
            Assert.AreEqual(0, customers.ActiveCustomerCount);
            Assert.IsEmpty(board.GetActiveOrders());
            Assert.IsNull(table.currentCustomer);
            Assert.IsFalse(chair.isOccupied);
            Assert.IsFalse(table.isReserved);

            // Cierre del local y resumen de jornada
            operating.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
            ShiftSummary summary = shiftSummary.CloseShift(Time.time);
            Assert.IsNotNull(summary);
            Assert.AreEqual(1, summary.servedOrders);
            Assert.AreEqual(0, summary.abandonedOrders);

            Assert.IsTrue(daySummary.IsVisible);
            Assert.IsTrue(daySummary.ServedOrdersText.text.Contains("1"));
            Assert.IsTrue(daySummary.CustomersServedText.text.Contains("1"));
        }

        [Test]
        public void CierreConClientesYAyudante_SinEstadosHuerfanos()
        {
            RecipeSO recipe = StockRecipe("rec_completo_italiano");
            Table table = CreateTableWithChair(new Vector2Int(12, 10));
            Chair chair = table.chairs[0];

            var station = Create<CookingStation>();
            station.stationType = recipe.requiredStation;
            InvokeLifecycle(station, "OnEnable");
            var workerActor = Create<KitchenActor>();
            InvokeLifecycle(workerActor, "Awake");
            InvokeLifecycle(workerActor, "OnEnable");
            var worker = workerActor.gameObject.AddComponent<WorkerController>();
            workers.activeWorkers.Add(worker);

            operating.OpenRestaurant();

            var customer = Create<CustomerController>();
            customer.OnSpawnFromPool();
            customer.enabled = false;
            customer.assignedTable = table;
            customer.assignedChair = chair;
            table.currentCustomer = customer;
            table.isReserved = true;
            chair.SetOccupied(true);
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = 40f;
            customers.activeCustomers.Add(customer);

            table.RegisterDinerOrder(customer, recipe);
            typeof(CustomerController).GetMethod("PublishOrderEventOnce", InstanceMembers).Invoke(customer, null);
            var order = table.pendingDinerOrders[0];
            order.isDeliveryReserved = true;
            typeof(WorkerController).GetField("currentlyReservedDinerOrder", InstanceMembers).SetValue(worker, order);

            // Estación en preparación reservada por el ayudante
            Assert.IsTrue(station.ReservePreparation(workerActor, recipe));
            Assert.AreEqual(StationState.Preparing, station.currentState);

            operating.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operating.State);

            MethodInfo tickClosing = typeof(RestaurantOperatingManager).GetMethod("TickClosing", InstanceMembers);
            LogAssert.Expect(LogType.Error, new Regex(@"Destroy may not be called from edit mode! Use DestroyImmediate instead\."));
            tickClosing.Invoke(operating, new object[] { 600f }); // Supera closingMinutes

            // Reservas de ayudante y estación liberadas
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.IsNull(typeof(WorkerController).GetField("currentlyReservedDinerOrder", InstanceMembers).GetValue(worker));
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);

            // Cliente expulsado y mesa/silla/tablero limpios
            Assert.IsEmpty(board.GetActiveOrders());
            Assert.IsNull(table.currentCustomer);
            Assert.IsFalse(table.isReserved);
            Assert.IsFalse(chair.isOccupied);

            tickClosing.Invoke(operating, new object[] { 20f }); // Supera exitGraceSeconds
            Assert.AreEqual(0, customers.ActiveCustomerCount);
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
            Assert.IsTrue(daySummary.IsVisible);
        }

        [Test]
        public void Nivel1y2_LimiteMaximoDosClientesSimultaneos()
        {
            SeedEligibleCustomers(customers, 4);
            for (int i = 0; i < 4; i++)
            {
                CreateTableWithChair(new Vector2Int(6 + i * 2, 10));
            }

            operating.OpenRestaurant();
            FieldInfo levelField = typeof(ProgressionManager).GetField("currentLevel", InstanceMembers);

            // Nivel 1: máximo 2 clientes
            levelField.SetValue(progression, 1);
            var c1 = customers.CreateSingleCustomerInstance();
            var c2 = customers.CreateSingleCustomerInstance();
            var c3 = customers.CreateSingleCustomerInstance();
            Assert.IsNotNull(c1);
            Assert.IsNotNull(c2);
            Assert.IsNull(c3);
            Assert.AreEqual(2, customers.ActiveCustomerCount);

            // Nivel 2: sigue máximo 2 clientes
            levelField.SetValue(progression, 2);
            Assert.IsNull(customers.CreateSingleCustomerInstance());
            Assert.AreEqual(2, customers.ActiveCustomerCount);

            // Nivel 3: se levanta el tope de 2
            levelField.SetValue(progression, 3);
            var c4 = customers.CreateSingleCustomerInstance();
            Assert.IsNotNull(c4);
            Assert.AreEqual(3, customers.ActiveCustomerCount);
        }

        [Test]
        public void EstadisticasDelDia_CuadranConOroGanadoYPropinas()
        {
            operating.OpenRestaurant();
            int initialCoins = economy.Coins;

            economy.RecordServiceIncome(2500, 300, 150, 50, "qa_cliente");
            economy.SpendCoins(400, CoinSpendSource.Compra);
            economy.AddCoins(100, CoinSource.Reembolso);

            int serviceEarned = 2500 + 300 + 150 + 50;
            Assert.AreEqual(initialCoins + serviceEarned - 400 + 100, economy.Coins);
            Assert.AreEqual(serviceEarned,
                economy.TotalDishSales + economy.TotalRegularTips + economy.TotalMusicTips + economy.TotalOtherBonuses);
            Assert.AreEqual(economy.TotalDishSales, DayStatsTracker.Income);
            Assert.AreEqual(economy.TotalRegularTips + economy.TotalMusicTips, DayStatsTracker.Tips);
            Assert.AreEqual(300, DayStatsTracker.PurchaseExpenses);

            operating.CloseRestaurant();
            daySummary.RefreshContent();
            Assert.IsTrue(daySummary.IsVisible);
            Assert.IsTrue(daySummary.IncomeText.text.Contains("2.500"));
            Assert.IsTrue(daySummary.TipsText.text.Contains("450"));
            Assert.IsTrue(daySummary.MusicTipsText.text.Contains("150"));
            Assert.IsTrue(daySummary.OtherBonusesText.text.Contains("50"));
            Assert.IsTrue(daySummary.PurchaseExpensesText.text.Contains("300"));
        }
    }
}
#endif
