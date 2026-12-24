#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de cierre de jornada en 02_Restaurant:
    /// cierre con comensales activos, bloqueo de llegadas tras el cierre,
    /// resumen del día (DayStatsTracker + DaySummaryUI) en múltiples turnos,
    /// cruce de medianoche en WorldClockManager, liberación del ayudante,
    /// cancelación de comandas en OrderBoardService y guardado sin tocar disco.
    /// </summary>
    [Category("QA_CIERRE_DIA")]
    public class CierreDiaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public int SaveGameCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                SaveGameCallCount++;
                isSaveDirty = false;
                return true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

        private MockSaveManager mockSave;
        private RestaurantOperatingManager operatingManager;
        private WorldClockManager clockManager;
        private CustomerManager customerManager;
        private OrderBoardService orderBoardService;
        private WorkerManager workerManager;
        private DaySummaryUI daySummaryUI;
        private EconomyManager economyManager;

        private bool hadDayHistoryKey;
        private string previousDayHistory;

        [SetUp]
        public void SetUp()
        {
            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);

            CleanupAllSingletons();

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            var saveGo = CreateTrackedObject("QA_MockSaveManager");
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (daySummaryUI != null) daySummaryUI.DetachOperatingManager();
                if (orderBoardService != null) orderBoardService.Shutdown();
                DayStatsTracker.DetachOperatingManager();
                DayStatsTracker.Reset();
            }
            finally
            {
                try
                {
                    for (int i = createdObjects.Count - 1; i >= 0; i--)
                    {
                        if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                    createdObjects.Clear();

                    for (int i = createdAssets.Count - 1; i >= 0; i--)
                    {
                        if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                    }
                    createdAssets.Clear();

                    CleanupAllSingletons();
                    SaveManager.ClearSaveFilePathForTests();

                    if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
                    else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);
                    PlayerPrefs.Save();
                }
                finally
                {
                    mockSave = null;
                    operatingManager = null;
                    clockManager = null;
                    customerManager = null;
                    orderBoardService = null;
                    workerManager = null;
                    daySummaryUI = null;
                    economyManager = null;
                }
            }
        }

        private GameObject CreateTrackedObject(string name, params Type[] components)
        {
            var go = new GameObject(name, components);
            createdObjects.Add(go);
            return go;
        }

        private static void CleanupAllSingletons()
        {
            DestroySingleton(RestaurantOperatingManager.Instance);
            DestroySingleton(WorldClockManager.Instance);
            DestroySingleton(CustomerManager.Instance);
            DestroySingleton(OrderBoardService.Instance);
            DestroySingleton(WorkerManager.Instance);
            DestroySingleton(DaySummaryUI.Instance);
            DestroySingleton(GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance"));
            DestroySingleton(GetStaticField<SaveManager>(typeof(SaveManager), "_instance"));

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(EconomyManager), "_instance", null);
        }

        private static void DestroySingleton(Component instance)
        {
            if (instance != null && instance.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(instance.gameObject);
            }
        }

        private RestaurantOperatingManager CreateOperatingManager()
        {
            var go = CreateTrackedObject("QA_OperatingManager");
            operatingManager = go.AddComponent<RestaurantOperatingManager>();
            InvokeMethod(operatingManager, "Awake");
            InvokeMethod(operatingManager, "OnEnable");
            return operatingManager;
        }

        private WorldClockManager CreateClockManager(int day = 1, int minutesOfDay = 540)
        {
            var go = CreateTrackedObject("QA_WorldClockManager");
            clockManager = go.AddComponent<WorldClockManager>();
            // No invocar Awake() en EditMode porque WorldClockManager.Awake llama DontDestroyOnLoad.
            SetStaticProperty(typeof(WorldClockManager), "Instance", clockManager);
            SetField(clockManager, "currentDay", day);
            SetField(clockManager, "currentMinutesOfDay", minutesOfDay);
            InvokeMethod(clockManager, "EvaluateInterval", true);
            return clockManager;
        }

        private CustomerManager CreateCustomerManager()
        {
            var go = CreateTrackedObject("QA_CustomerManager");
            customerManager = go.AddComponent<CustomerManager>();
            InvokeMethod(customerManager, "Awake");
            return customerManager;
        }

        private OrderBoardService CreateOrderBoardService()
        {
            var go = CreateTrackedObject("QA_OrderBoardService");
            orderBoardService = go.AddComponent<OrderBoardService>();
            InvokeMethod(orderBoardService, "Awake");
            InvokeMethod(orderBoardService, "OnEnable");
            return orderBoardService;
        }

        private WorkerManager CreateWorkerManager()
        {
            var go = CreateTrackedObject("QA_WorkerManager");
            workerManager = go.AddComponent<WorkerManager>();
            InvokeMethod(workerManager, "Awake");
            return workerManager;
        }

        private DaySummaryUI CreateDaySummaryUI(RestaurantOperatingManager opMgr)
        {
            var canvasGo = CreateTrackedObject("QA_Canvas", typeof(Canvas));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var go = CreateTrackedObject("QA_DaySummaryUI", typeof(RectTransform));
            go.transform.SetParent(canvasGo.transform, false);
            daySummaryUI = go.AddComponent<DaySummaryUI>();
            InvokeMethod(daySummaryUI, "Awake");
            InvokeMethod(daySummaryUI, "OnEnable");
            daySummaryUI.AttachOperatingManager(opMgr);
            return daySummaryUI;
        }

        [Test]
        public void CloseRestaurant_WithActiveCustomers_EntersClosing_ThenClosesAndSavesWhenEmpty()
        {
            CreateOperatingManager();
            CreateCustomerManager();

            var custGo = CreateTrackedObject("QA_ActiveCustomer");
            var customer = custGo.AddComponent<CustomerController>();
            customerManager.activeCustomers.Add(customer);

            operatingManager.OpenRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Open, operatingManager.State);
            Assert.IsTrue(mockSave.CurrentSave.restaurantOpen);
            int savesAfterOpen = mockSave.SaveGameCallCount;

            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State,
                "Con comensales activos debe entrar en fase Closing.");
            Assert.IsFalse(operatingManager.IsOpen, "Al iniciar cierre no debe admitir nuevos clientes.");
            Assert.IsFalse(mockSave.CurrentSave.restaurantOpen);
            Assert.Greater(mockSave.SaveGameCallCount, savesAfterOpen,
                "El cambio de admisión al cerrar debe persistirse en SaveManager.");

            // Simular salida del último comensal en un frame posterior (forzando CompleteCloseIfEmpty)
            customerManager.activeCustomers.Clear();
            SetField(operatingManager, "lastPersistFrame", -1);
            int savesBeforeComplete = mockSave.SaveGameCallCount;

            GameEvents.TriggerCustomerLeft(customer);

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State,
                "Al retirarse el último comensal debe completar el cierre a Closed.");
            Assert.Greater(mockSave.SaveGameCallCount, savesBeforeComplete,
                "Al completar Closing -> Closed debe guardarse el estado final.");
        }

        [Test]
        public void CustomerManager_BlocksNewArrivals_WhenClosingOrClosed()
        {
            CreateOperatingManager();
            CreateCustomerManager();

            var type = ScriptableObject.CreateInstance<CustomerSO>();
            type.customerID = "qa_normal";
            createdAssets.Add(type);
            customerManager.availableCustomerTypes.Add(type);

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.IsNull(customerManager.CreateSingleCustomerInstance(),
                "No deben llegar clientes individuales cuando el restaurante está Closed.");
            Assert.IsFalse(customerManager.TrySpawnCustomerParty(2),
                "No deben llegar grupos cuando el restaurante está Closed.");

            var custGo = CreateTrackedObject("QA_SeatedCustomer");
            customerManager.activeCustomers.Add(custGo.AddComponent<CustomerController>());
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);

            Assert.IsNull(customerManager.CreateSingleCustomerInstance(),
                "No deben llegar clientes individuales durante Closing.");
            Assert.IsFalse(customerManager.TrySpawnCustomerParty(2),
                "No deben llegar grupos durante Closing.");
        }

        [Test]
        public void DaySummaryUI_ShowsOnSecondShiftOfSameDay_AndStatsDoNotDuplicate()
        {
            CreateClockManager(day: 1, minutesOfDay: 600);
            CreateOperatingManager();
            DayStatsTracker.Initialize();
            DayStatsTracker.AttachOperatingManager(operatingManager);
            CreateDaySummaryUI(operatingManager);

            var econGo = CreateTrackedObject("QA_Economy");
            economyManager = econGo.AddComponent<EconomyManager>();
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);

            // Primer turno del día 1
            operatingManager.OpenRestaurant();
            economyManager.RecordServiceIncome(100, 20, 0, 0, "turno1");
            GameEvents.TriggerCustomerServed(null, true);
            operatingManager.CloseRestaurant();

            Assert.IsTrue(daySummaryUI.IsVisible, "Debe mostrarse el resumen en el primer cierre del día.");
            StringAssert.Contains("100", daySummaryUI.IncomeText.text);
            Assert.AreEqual("Clientes atendidos: 1", daySummaryUI.CustomersServedText.text);

            // Segundo turno en el mismo día 1 (por ejemplo, servicio de cena)
            operatingManager.OpenRestaurant();
            Assert.IsFalse(daySummaryUI.IsVisible, "Al reabrir debe ocultarse el resumen anterior.");
            Assert.AreEqual(0, DayStatsTracker.Income, "Al abrir nuevo turno deben reiniciarse los ingresos.");
            Assert.AreEqual(0, DayStatsTracker.CustomersServed, "Al abrir nuevo turno deben reiniciarse los clientes.");

            economyManager.RecordServiceIncome(250, 30, 0, 0, "turno2");
            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerCustomerServed(null, true);
            operatingManager.CloseRestaurant();

            Assert.IsFalse(daySummaryUI.IsVisible,
                "En el segundo cierre del mismo día NO debe volver a mostrarse el resumen.");
            Assert.AreEqual(250, DayStatsTracker.Income,
                "Los ingresos del segundo turno no deben duplicarse ni arrastrar los del primero.");
            Assert.AreEqual(2, DayStatsTracker.CustomersServed,
                "Los clientes del segundo turno no deben duplicarse ni arrastrar los del primero.");
        }

        [Test]
        public void WorldClockManager_MidnightCrossing_AdvancesDay_SyncsSave_AndFiresNewDay()
        {
            CreateClockManager(day: 1, minutesOfDay: 1439); // 23:59

            int observedNewDay = -1;
            Action<int> handler = d => observedNewDay = d;
            GameEvents.OnNewDay += handler;
            try
            {
                clockManager.AdvanceGameMinute();

                Assert.AreEqual(0, clockManager.CurrentMinutesOfDay, "A medianoche los minutos deben volver a 0.");
                Assert.AreEqual(0, clockManager.CurrentHour);
                Assert.AreEqual(0, clockManager.CurrentMinute);
                Assert.AreEqual(2, clockManager.DayOfPlaythrough, "Debe avanzar al día 2.");
                Assert.AreEqual(MealTimeInterval.Madrugada, clockManager.CurrentInterval);
                Assert.AreEqual(2, observedNewDay, "Debe dispararse GameEvents.OnNewDay(2).");
                Assert.AreEqual(2, mockSave.CurrentSave.gameDay, "SaveData.gameDay debe sincronizarse al día 2.");
                Assert.AreEqual(0, mockSave.CurrentSave.gameTimeMinutes, "SaveData.gameTimeMinutes debe sincronizarse a 0.");
            }
            finally
            {
                GameEvents.OnNewDay -= handler;
            }
        }

        [Test]
        public void Worker_ReleasesReservationsOnClose_AndDoesNotStartNewWorkWhileClosed()
        {
            CreateOperatingManager();
            CreateWorkerManager();

            var workerGo = CreateTrackedObject("QA_Worker");
            var worker = workerGo.AddComponent<WorkerController>();
            workerManager.activeWorkers.Add(worker);

            var tableGo = CreateTrackedObject("QA_DirtyTable");
            var table = tableGo.AddComponent<Table>();
            table.tableState = TableState.Dirty;
            table.isCleaningReserved = true;

            SetField(worker, "currentlyReservedTable", table);
            SetField(worker, "currentState", WorkerState.Cleaning);

            // Al cerrar el restaurante, WorkerManager libera todas las reservas
            workerManager.HandleOperatingPhaseChanged(RestaurantOperatingState.Closed);

            Assert.AreEqual(WorkerState.Idle, worker.currentState, "El ayudante debe volver a Idle al cerrar.");
            Assert.IsFalse(table.isCleaningReserved, "La reserva de mesa debe liberarse al cerrar.");
            Assert.IsNull(GetField<Table>(worker, "currentlyReservedTable"));

            // Simular tick de IA mientras el restaurante está Closed: no debe tomar nuevas tareas
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);

            InvokeMethod(worker, "TickWork", 0.5f);

            Assert.AreEqual(WorkerState.Idle, worker.currentState,
                "Con el restaurante Closed, el ayudante no debe iniciar nuevas tareas.");
            Assert.IsFalse(table.isCleaningReserved,
                "Con el restaurante Closed, el ayudante no debe volver a reservar mesas.");
        }

        [Test]
        public void OrderBoardService_CancelsPendingOrders_WhenRestaurantCloses()
        {
            CreateOperatingManager();
            CreateOrderBoardService();
            orderBoardService.AttachOperatingManager(operatingManager);

            var tableGo = CreateTrackedObject("QA_OrderTable");
            var table = tableGo.AddComponent<Table>();
            var custGo = CreateTrackedObject("QA_OrderCustomer");
            var customer = custGo.AddComponent<CustomerController>();
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_qa_cierre";
            recipe.recipeName = "Completo QA";
            createdAssets.Add(recipe);

            table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false
            });

            operatingManager.OpenRestaurant();
            Assert.IsTrue(orderBoardService.RestoreOrderFromTable(table, customer, recipe));
            Assert.AreEqual(1, orderBoardService.GetActiveOrders().Count, "Debe haber 1 comanda activa.");

            int finalizedCancelled = 0;
            Action<OrderBoardService.OrderOutcome> finalizedHandler = outcome =>
            {
                if (outcome != null && !outcome.served && outcome.recipeId == "rec_qa_cierre")
                    finalizedCancelled++;
            };
            OrderBoardService.OnOrderFinalized += finalizedHandler;
            try
            {
                operatingManager.CloseRestaurant();

                Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
                Assert.AreEqual(0, orderBoardService.GetActiveOrders().Count,
                    "Al cerrar por completo no deben quedar comandas pendientes en OrderBoardService.");
                Assert.AreEqual(1, finalizedCancelled,
                    "Las comandas huérfanas al cierre deben finalizarse como canceladas.");
            }
            finally
            {
                OrderBoardService.OnOrderFinalized -= finalizedHandler;
            }
        }

        private static object InvokeMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            return field.GetValue(target) as T;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"No se encontró la propiedad estática {type.Name}.{propertyName}");
            prop.SetValue(null, value);
        }
    }
}
#endif
