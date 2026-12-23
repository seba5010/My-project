#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-03-DATA: contadores del día de <see cref="DayStatsTracker"/>.
    /// Cada contador sube con su evento real y <c>Reset()</c> los deja en cero.
    /// </summary>
    [Category("VDC_L3_03_DAY_STATS")]
    public class DayStatsTrackerEditModeTests
    {
        /// <summary>
        /// Mock de SaveManager en memoria siguiendo la regla R19 de AGENTS.md.
        /// Nunca escribe ni lee el archivo real villadelchef_save.json.
        /// </summary>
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

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveObject = new GameObject("L303_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            DayStatsTracker.DetachOperatingManager();

            DestroyImmediateSafe(economyManager);
            DestroyImmediateSafe(economyObject);
            economyManager = null;
            economyObject = null;

            DestroyImmediateSafe(operatingManager);
            DestroyImmediateSafe(operatingObject);
            operatingManager = null;
            operatingObject = null;

            DestroyImmediateSafe(mockSaveManager);
            DestroyImmediateSafe(saveObject);
            mockSaveManager = null;
            saveObject = null;

            // No se barren los managers de la escena abierta: solo se destruyen los
            // GameObjects creados por esta clase de pruebas (arriba).
            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
        }

        private void EnsureEconomyManager()
        {
            if (economyManager != null) return;
            economyObject = new GameObject("L303_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
        }

        private void EnsureOperatingManager()
        {
            if (operatingManager != null) return;
            operatingObject = new GameObject("L303_RestaurantOperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            DayStatsTracker.AttachOperatingManager(operatingManager);
        }

        [Test]
        public void ExpiredOrderDoesNotCountAsServed()
        {
            GameEvents.TriggerCustomerServed(null, false);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
        }

        [Test]
        public void CustomersServed_IncrementsOnCustomerServed()
        {
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);

            GameEvents.TriggerCustomerServed(null, true);
            Assert.AreEqual(1, DayStatsTracker.CustomersServed);

            GameEvents.TriggerCustomerServed(null, true);
            Assert.AreEqual(2, DayStatsTracker.CustomersServed);
        }

        [Test]
        public void Income_IncrementsOnVentaSource()
        {
            EnsureEconomyManager();

            economyManager.AddCoins(150, CoinSource.Venta);

            Assert.AreEqual(150, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
        }

        [Test]
        public void Tips_IncrementsOnPropinaSource()
        {
            EnsureEconomyManager();

            economyManager.AddCoins(40, CoinSource.Propina);

            Assert.AreEqual(40, DayStatsTracker.Tips);
            Assert.AreEqual(0, DayStatsTracker.Income);
        }

        [Test]
        public void ServiceIncome_SplitsDishSaleIntoIncomeAndTipsIntoTips()
        {
            EnsureEconomyManager();

            economyManager.RecordServiceIncome(100, 20, 5, 0, "test_customer");

            Assert.AreEqual(100, DayStatsTracker.Income, "La venta del plato cuenta como ingreso.");
            Assert.AreEqual(25, DayStatsTracker.Tips, "Propina normal + propina musical.");
        }

        [Test]
        public void RewardAndRefund_DoNotCountAsIncomeOrTips()
        {
            EnsureEconomyManager();

            economyManager.AddCoins(500, CoinSource.Recompensa);
            economyManager.AddCoins(300, CoinSource.Reembolso);
            economyManager.AddCoins(70, CoinSource.Otro);

            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
        }

        [Test]
        public void MiraclesUsed_IncrementsOnMiracleActivated()
        {
            Assert.AreEqual(0, DayStatsTracker.MiraclesUsed);

            RaiseStaticEvent(typeof(MiracleManager), "OnMiracleActivated", new object[] { null });

            Assert.AreEqual(1, DayStatsTracker.MiraclesUsed);
        }

        [Test]
        public void QuestsProgressed_IncrementsOnQuestProgress()
        {
            Assert.AreEqual(0, DayStatsTracker.QuestsProgressed);

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);

            Assert.AreEqual(1, DayStatsTracker.QuestsProgressed);
        }

        [Test]
        public void Reset_ClearsAllCounters()
        {
            EnsureEconomyManager();

            GameEvents.TriggerCustomerServed(null, true);
            economyManager.RecordServiceIncome(100, 20, 5, 0, "test_customer");
            RaiseStaticEvent(typeof(MiracleManager), "OnMiracleActivated", new object[] { null });
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);

            Assert.Greater(DayStatsTracker.CustomersServed, 0);
            Assert.Greater(DayStatsTracker.Income, 0);
            Assert.Greater(DayStatsTracker.Tips, 0);
            Assert.Greater(DayStatsTracker.MiraclesUsed, 0);
            Assert.Greater(DayStatsTracker.QuestsProgressed, 0);

            DayStatsTracker.Reset();

            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
            Assert.AreEqual(0, DayStatsTracker.MiraclesUsed);
            Assert.AreEqual(0, DayStatsTracker.QuestsProgressed);
        }

        [Test]
        public void OpeningRestaurant_ResetsCounters()
        {
            EnsureEconomyManager();
            EnsureOperatingManager();

            GameEvents.TriggerCustomerServed(null, true);
            economyManager.AddCoins(150, CoinSource.Venta);

            Assert.AreEqual(1, DayStatsTracker.CustomersServed);
            Assert.AreEqual(150, DayStatsTracker.Income);

            operatingManager.OpenRestaurant();

            Assert.AreEqual(RestaurantOperatingState.Open, operatingManager.State);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
            Assert.AreEqual(0, DayStatsTracker.MiraclesUsed);
            Assert.AreEqual(0, DayStatsTracker.QuestsProgressed);
        }

        [Test]
        public void Initialize_CalledTwice_SubscribesOnlyOnce()
        {
            DayStatsTracker.Initialize();

            GameEvents.TriggerCustomerServed(null, true);

            Assert.AreEqual(1, DayStatsTracker.CustomersServed);
        }

        private static void RaiseStaticEvent(Type type, string eventName, object[] args)
        {
            FieldInfo field = type.GetField(eventName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el evento estático {type.Name}.{eventName}");

            Delegate handler = field.GetValue(null) as Delegate;
            Assert.IsNotNull(handler, $"{type.Name}.{eventName} no tiene suscriptores; DayStatsTracker.Initialize() debió suscribirse.");

            handler.DynamicInvoke(args);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static void DestroyImmediateSafe(UnityEngine.Object target)
        {
            if (target == null) return;
            UnityEngine.Object.DestroyImmediate(target);
        }
    }
}
#endif
