#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_REV_TURNO_DIA")]
    public class RevTurnoDiaEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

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
        }

        private GameObject saveObject;
        private MockSaveManager mockSaveManager;
        private GameObject economyObject;
        private EconomyManager economyManager;
        private GameObject operatingObject;
        private RestaurantOperatingManager operatingManager;
        private GameObject customerManagerObject;
        private CustomerManager customerManager;
        private GameObject activeCustomerObject;
        private GameObject shiftSummaryObject;
        private ShiftSummaryService shiftSummaryService;
        private GameObject clockObject;
        private WorldClockManager clockManager;
        private float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            TearDown();

            saveObject = new GameObject("RevTurnoDia_MockSaveManager");
            SaveManager.SetSaveFilePathForTests(Path.Combine(Application.temporaryCachePath, "vdc_rev_turno_dia_test.json"));
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            DayStatsTracker.ClearDayHistory();
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = originalTimeScale > 0f ? originalTimeScale : 1f;
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.ClearDayHistory();

            DestroyImmediateSafe(activeCustomerObject);
            activeCustomerObject = null;

            DestroyImmediateSafe(customerManager);
            DestroyImmediateSafe(customerManagerObject);
            customerManager = null;
            customerManagerObject = null;

            DestroyImmediateSafe(shiftSummaryService);
            DestroyImmediateSafe(shiftSummaryObject);
            shiftSummaryService = null;
            shiftSummaryObject = null;

            DestroyImmediateSafe(operatingManager);
            DestroyImmediateSafe(operatingObject);
            operatingManager = null;
            operatingObject = null;

            DestroyImmediateSafe(economyManager);
            DestroyImmediateSafe(economyObject);
            economyManager = null;
            economyObject = null;

            DestroyImmediateSafe(clockManager);
            DestroyImmediateSafe(clockObject);
            clockManager = null;
            clockObject = null;

            DestroyImmediateSafe(mockSaveManager);
            DestroyImmediateSafe(saveObject);
            mockSaveManager = null;
            saveObject = null;

            SetStaticPropertyOrField(typeof(CustomerManager), "Instance", null);
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", null);
            SetStaticPropertyOrField(typeof(ShiftSummaryService), "Instance", null);
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void OpenAndCloseRepeatedly_DoesNotDuplicateEventsOrDayStats()
        {
            EnsureEconomyManager();
            EnsureOperatingManager();

            int closedCount = 0;
            operatingManager.OnOperatingPhaseChanged += phase =>
            {
                if (phase == RestaurantOperatingState.Closed) closedCount++;
            };

            // Turno 1
            operatingManager.OpenRestaurant();
            DayStatsTracker.Initialize();
            GameEvents.TriggerCustomerServed(null, true);
            economyManager.AddCoins(120, CoinSource.Venta);
            economyManager.AddCoins(20, CoinSource.Propina);
            operatingManager.CloseRestaurant();
            operatingManager.CloseRestaurant(); // cierre repetido no debe duplicar

            Assert.AreEqual(1, closedCount);
            Assert.AreEqual(1, DayStatsTracker.LoadDayHistory().Count);
            Assert.AreEqual(120, DayStatsTracker.LoadDayHistory()[0].income);
            Assert.AreEqual(20, DayStatsTracker.LoadDayHistory()[0].tips);
            Assert.AreEqual(1, DayStatsTracker.LoadDayHistory()[0].customers);

            // Turno 2
            operatingManager.OpenRestaurant();
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);

            GameEvents.TriggerCustomerServed(null, true);
            economyManager.AddCoins(80, CoinSource.Venta);
            operatingManager.CloseRestaurant();

            Assert.AreEqual(2, closedCount);
            var history = DayStatsTracker.LoadDayHistory();
            Assert.AreEqual(2, history.Count);
            Assert.AreEqual(80, history[0].income);
            Assert.AreEqual(0, history[0].tips);
            Assert.AreEqual(1, history[0].customers);
        }

        [Test]
        public void CloseWithActiveCustomer_EntersClosingAndCompletesOnceWhenEmpty()
        {
            EnsureOperatingManager();
            EnsureActiveCustomer();

            int closedCount = 0;
            operatingManager.OnOperatingPhaseChanged += phase =>
            {
                if (phase == RestaurantOperatingState.Closed) closedCount++;
            };

            operatingManager.OpenRestaurant();
            Assert.IsTrue(operatingManager.IsOpen);

            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);
            Assert.IsFalse(operatingManager.IsOpen, "Al cerrar debe dejar de admitir nuevos clientes.");
            Assert.AreEqual(0, closedCount, "No debe publicar Closed mientras queden clientes activos.");

            SetActiveCustomerPresent(false);
            operatingManager.ReevaluateOperatingState();
            operatingManager.CloseRestaurant();

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.AreEqual(1, closedCount, "El cierre final debe publicarse una sola vez.");
        }

        [Test]
        public void ShiftSummary_RepeatedOutcomesAndOnEnable_DoNotDoubleCount()
        {
            EnsureShiftSummaryService();
            InvokePrivate(shiftSummaryService, "OnEnable");
            InvokePrivate(shiftSummaryService, "OnEnable");

            shiftSummaryService.BeginShift(5f);
            var served = new OrderBoardService.OrderOutcome
            {
                outcomeId = "ord_1",
                recipeId = "rec_completo_italiano",
                served = true,
                waitSeconds = 10f
            };
            var abandoned = new OrderBoardService.OrderOutcome
            {
                outcomeId = "ord_2",
                recipeId = "rec_charquican",
                served = false,
                waitSeconds = 20f
            };

            shiftSummaryService.RecordOutcome(served);
            shiftSummaryService.RecordOutcome(served);
            shiftSummaryService.RecordOutcome(abandoned);

            ShiftSummary firstClose = shiftSummaryService.CloseShift(30f);
            ShiftSummary secondClose = shiftSummaryService.CloseShift(40f);

            Assert.AreSame(firstClose, secondClose);
            Assert.AreEqual(1, firstClose.servedOrders);
            Assert.AreEqual(1, firstClose.abandonedOrders);
            Assert.AreEqual(15f, firstClose.averageWaitSeconds, 0.001f);
        }

        [Test]
        public void WorldClock_PausedAndZeroTimeScale_FreezesClock()
        {
            EnsureClockManager();
            SetPrivateField(clockManager, "currentMinutesOfDay", 600);
            SetPrivateField(clockManager, "minuteTimer", 0f);

            clockManager.isClockPaused = true;
            InvokePrivate(clockManager, "Update");
            Assert.AreEqual(600, clockManager.CurrentMinutesOfDay);

            clockManager.isClockPaused = false;
            Time.timeScale = 0f;
            InvokePrivate(clockManager, "Update");
            Assert.AreEqual(600, clockManager.CurrentMinutesOfDay);
        }

        [Test]
        public void OperatingManager_OnEnableCalledTwice_DoesNotDuplicateCloseOnCustomerLeft()
        {
            EnsureOperatingManager();
            EnsureActiveCustomer();

            InvokePrivate(operatingManager, "OnEnable");
            InvokePrivate(operatingManager, "OnEnable");

            int closedCount = 0;
            operatingManager.OnOperatingPhaseChanged += phase =>
            {
                if (phase == RestaurantOperatingState.Closed) closedCount++;
            };

            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);

            SetActiveCustomerPresent(false);
            GameEvents.TriggerCustomerLeft(null);

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.AreEqual(1, closedCount);
        }

        private void EnsureEconomyManager()
        {
            if (economyManager != null) return;
            economyObject = new GameObject("RevTurnoDia_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
        }

        private void EnsureOperatingManager()
        {
            if (operatingManager != null) return;
            operatingObject = new GameObject("RevTurnoDia_OperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", operatingManager);
            DayStatsTracker.AttachOperatingManager(operatingManager);
        }

        private void EnsureShiftSummaryService()
        {
            if (shiftSummaryService != null) return;
            shiftSummaryObject = new GameObject("RevTurnoDia_ShiftSummaryService");
            shiftSummaryService = shiftSummaryObject.AddComponent<ShiftSummaryService>();
            SetStaticPropertyOrField(typeof(ShiftSummaryService), "Instance", shiftSummaryService);
        }

        private void EnsureClockManager()
        {
            if (clockManager != null) return;
            clockObject = new GameObject("RevTurnoDia_WorldClockManager");
            clockManager = clockObject.AddComponent<WorldClockManager>();
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", clockManager);
        }

        private void EnsureCustomerManager()
        {
            if (customerManager != null) return;
            customerManagerObject = new GameObject("RevTurnoDia_CustomerManager");
            customerManager = customerManagerObject.AddComponent<CustomerManager>();
            SetStaticPropertyOrField(typeof(CustomerManager), "Instance", customerManager);
        }

        private void EnsureActiveCustomer()
        {
            EnsureCustomerManager();
            if (activeCustomerObject == null)
            {
                activeCustomerObject = new GameObject("RevTurnoDia_ActiveCustomer");
            }
            activeCustomerObject.SetActive(true);
            CustomerController controller = activeCustomerObject.GetComponent<CustomerController>();
            if (controller == null) controller = activeCustomerObject.AddComponent<CustomerController>();
            customerManager.activeCustomers.Clear();
            customerManager.activeCustomers.Add(controller);
        }

        private void SetActiveCustomerPresent(bool present)
        {
            if (activeCustomerObject != null) activeCustomerObject.SetActive(present);
        }

        private static object InvokePrivate(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {target.GetType().Name}.{name}");
            return method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (backing != null) backing.SetValue(null, value);
        }

        private static void DestroyImmediateSafe(UnityEngine.Object target)
        {
            if (target != null) UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
#endif
