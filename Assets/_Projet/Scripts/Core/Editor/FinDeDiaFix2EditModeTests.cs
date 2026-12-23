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
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_FIN_DE_DIA_FIX2")]
    public class FinDeDiaFix2EditModeTests
    {
        private GameObject saveObject;
        private SaveManager mockSaveManager;
        private GameObject economyObject;
        private EconomyManager economyManager;
        private GameObject operatingObject;
        private RestaurantOperatingManager operatingManager;
        private GameObject customerManagerObject;
        private CustomerManager customerManager;
        private GameObject activeCustomerObject;
        private int saveGameEventCount;
        private Action<SaveData> saveGameHandler;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveObject = new GameObject("FinDeDia2_MockSaveManager");
            SaveManager.SetSaveFilePathForTests(Path.Combine(Application.temporaryCachePath, "vdc_fin_de_dia_fix2_test.json"));
            mockSaveManager = saveObject.AddComponent<SaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            saveGameEventCount = 0;
            saveGameHandler = delegate { saveGameEventCount++; };
            mockSaveManager.OnSaveGame += saveGameHandler;

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            DayStatsTracker.DetachOperatingManager();

            if (mockSaveManager != null && saveGameHandler != null)
            {
                mockSaveManager.OnSaveGame -= saveGameHandler;
            }
            saveGameHandler = null;
            saveGameEventCount = 0;

            DestroyImmediateSafe(activeCustomerObject);
            activeCustomerObject = null;

            DestroyImmediateSafe(customerManager);
            DestroyImmediateSafe(customerManagerObject);
            customerManager = null;
            customerManagerObject = null;

            DestroyImmediateSafe(operatingManager);
            DestroyImmediateSafe(operatingObject);
            operatingManager = null;
            operatingObject = null;

            DestroyImmediateSafe(economyManager);
            DestroyImmediateSafe(economyObject);
            economyManager = null;
            economyObject = null;

            DestroyImmediateSafe(mockSaveManager);
            DestroyImmediateSafe(saveObject);
            mockSaveManager = null;
            saveObject = null;

            SetStaticPropertyOrField(typeof(CustomerManager), "Instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void DayStatsTracker_Initialize_ReparaSuscripcionesCuandoInitializedYaEraTrue()
        {
            // Simula el caso del hallazgo 7: initialized=true pero suscripciones perdidas.
            ForceClearStaticEvent(typeof(GameEvents), "OnCustomerServed");
            ForceClearStaticEvent(typeof(GameEvents), "OnQuestProgressMade");
            ForceClearStaticEvent(typeof(MiracleManager), "OnMiracleActivated");
            ForceClearStaticEvent(typeof(EconomyManager), "OnCoinsEarned");

            GameEvents.TriggerCustomerServed(null, true);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed, "Sin suscripción activa el contador no debe subir.");

            DayStatsTracker.Initialize();

            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, string.Empty, 1);
            RaiseStaticEvent(typeof(MiracleManager), "OnMiracleActivated", new object[] { null });

            Assert.AreEqual(1, DayStatsTracker.CustomersServed, "Initialize() debe re-suscribir contadores tras recarga.");
            Assert.AreEqual(1, DayStatsTracker.QuestsProgressed, "Initialize() debe re-suscribir progreso de misiones.");
            Assert.AreEqual(1, DayStatsTracker.MiraclesUsed, "Initialize() debe re-suscribir milagros.");
        }

        [Test]
        public void DayStatsTracker_Initialize_NoDuplicaSuscripcionesAlReparar()
        {
            DayStatsTracker.Initialize();
            DayStatsTracker.Initialize();

            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, string.Empty, 1);
            RaiseStaticEvent(typeof(MiracleManager), "OnMiracleActivated", new object[] { null });

            Assert.AreEqual(1, DayStatsTracker.CustomersServed);
            Assert.AreEqual(1, DayStatsTracker.QuestsProgressed);
            Assert.AreEqual(1, DayStatsTracker.MiraclesUsed);
        }

        [Test]
        public void RestaurantOperatingManager_CompletarCierre_GuardaUnaVezAlPasarDeClosingAClosed()
        {
            EnsureOperatingManager();
            EnsureActiveCustomer();

            operatingManager.OpenRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Open, operatingManager.State);

            saveGameEventCount = 0;
            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State, "Con clientes activos debe quedar en Closing.");
            Assert.AreEqual(1, saveGameEventCount, "La transición Open->Closing debe persistir una vez.");

            // Simula que el guardado de inicio de cierre ocurrió en otro frame.
            SetPrivateInstanceField(operatingManager, "lastPersistFrame", -1);

            SetActiveCustomerPresent(false);
            operatingManager.ReevaluateOperatingState();

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State, "Sin clientes activos debe completar el cierre.");
            Assert.AreEqual(2, saveGameEventCount, "Completar el cierre (Closing->Closed) debe guardar exactamente una vez más.");
        }

        [Test]
        public void RestaurantOperatingManager_CompletarCierre_NoGuardaDosVecesEnElMismoFrame()
        {
            EnsureOperatingManager();
            EnsureActiveCustomer();

            operatingManager.OpenRestaurant();
            saveGameEventCount = 0;

            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);
            Assert.AreEqual(1, saveGameEventCount, "El inicio de cierre guarda una vez.");

            SetActiveCustomerPresent(false);
            operatingManager.ReevaluateOperatingState();

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.AreEqual(1, saveGameEventCount, "Si ya se guardó en el mismo frame, no debe guardar de nuevo al completar el cierre.");
        }

        [Test]
        public void Cierre_GuardadoFallido_ReintentaEnElMismoFrame()
        {
            if (SaveManager.InMemoryFirstSession) Assert.Ignore("Requiere escritura en disco.");
            EnsureOperatingManager();
            EnsureActiveCustomer();
            operatingManager.OpenRestaurant();
            saveGameEventCount = 0;

            // El directorio inexistente fuerza un fallo después de OnSaveGame.
            SetPrivateInstanceField(mockSaveManager, "saveFilePath",
                Path.Combine(Application.temporaryCachePath, Guid.NewGuid().ToString("N"), "save.json"));
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                new System.Text.RegularExpressions.Regex(@"\[SaveManager\] Failed to save game:"));
            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);
            Assert.AreEqual(1, saveGameEventCount);

            SetPrivateInstanceField(mockSaveManager, "saveFilePath", null);
            SetActiveCustomerPresent(false);
            operatingManager.ReevaluateOperatingState();
            Assert.AreEqual(2, saveGameEventCount);
            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            string path = Path.Combine(Application.temporaryCachePath, "vdc_fin_de_dia_fix2_test.json");
            Assert.IsFalse(JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).restaurantOpen);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RestauracionTardia_TrasVencerPlazo_PublicaUnSoloCierre(bool enCurso)
        {
            EnsureOperatingManager();
            mockSaveManager.CurrentSave.restaurantOpen = false;
            mockSaveManager.CurrentSave.waitingDiners = new List<WaitingDinerSaveEntry> { new WaitingDinerSaveEntry() };
            int cierres = 0;
            operatingManager.OnOperatingPhaseChanged += phase =>
            {
                if (phase == RestaurantOperatingState.Closed) cierres++;
            };
            InvokePrivate(operatingManager, "Start");
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);

            EnsureCustomerManager();
            var restore = (System.Collections.IEnumerator)InvokePrivate(customerManager, "RestoreWaitingDiners");
            using ((IDisposable)restore)
            {
                Assert.IsTrue(restore.MoveNext(), "Primer frame de restauración.");
                if (!enCurso) ((IDisposable)restore).Dispose();
                Assert.AreEqual(enCurso, customerManager.IsRestoringWaitingDiners);
                SetPrivateInstanceField(operatingManager, "awaitingWaitingDinersRestoreSince",
                    Time.realtimeSinceStartup - RestaurantOperatingManager.WaitingDinersRestoreTimeoutSeconds - 1f);
                InvokePrivate(operatingManager, "LateUpdate");
                Assert.AreEqual(enCurso ? RestaurantOperatingState.Closing : RestaurantOperatingState.Closed,
                    operatingManager.State);
                Assert.AreEqual(enCurso ? 0 : 1, cierres);
            }

            Assert.IsFalse(customerManager.IsRestoringWaitingDiners);
            EnsureActiveCustomer();
            operatingManager.ReevaluateOperatingState();
            if (enCurso) Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);
            SetActiveCustomerPresent(false);
            InvokePrivate(operatingManager, "LateUpdate");
            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.AreEqual(1, cierres, "El mismo servicio no debe generar dos resúmenes.");

            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.AreEqual(2, cierres, "El siguiente servicio debe tener su propio cierre.");
        }

        private static object InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, name);
            return method.Invoke(target, null);
        }

        private void EnsureOperatingManager()
        {
            if (operatingManager != null) return;
            operatingObject = new GameObject("FinDeDia2_RestaurantOperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
        }

        private void EnsureCustomerManager()
        {
            if (customerManager == null)
            {
                customerManagerObject = new GameObject("FinDeDia2_CustomerManager");
                customerManager = customerManagerObject.AddComponent<CustomerManager>();
                SetStaticPropertyOrField(typeof(CustomerManager), "Instance", customerManager);
            }
        }

        private void EnsureActiveCustomer()
        {
            EnsureCustomerManager();
            if (activeCustomerObject == null)
            {
                activeCustomerObject = new GameObject("FinDeDia2_ActiveCustomer");
            }

            activeCustomerObject.SetActive(true);
            CustomerController controller = activeCustomerObject.GetComponent<CustomerController>();
            if (controller == null)
            {
                controller = activeCustomerObject.AddComponent<CustomerController>();
            }

            customerManager.activeCustomers.Clear();
            customerManager.activeCustomers.Add(controller);
            Assert.AreSame(customerManager, CustomerManager.Instance);
            Assert.AreEqual(1, CustomerManager.Instance.ActiveCustomerCount);
        }

        private void SetActiveCustomerPresent(bool present)
        {
            if (activeCustomerObject != null)
            {
                activeCustomerObject.SetActive(present);
            }
        }


        private static void ForceClearStaticEvent(Type type, string eventName)
        {
            FieldInfo field = type.GetField(eventName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el evento estático {type.Name}.{eventName}");
            field.SetValue(null, null);
        }

        private static void RaiseStaticEvent(Type type, string eventName, object[] args)
        {
            FieldInfo field = type.GetField(eventName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el evento estático {type.Name}.{eventName}");

            Delegate handler = field.GetValue(null) as Delegate;
            Assert.IsNotNull(handler, $"{type.Name}.{eventName} no tiene suscriptores; se esperaba suscripción activa.");
            handler.DynamicInvoke(args);
        }

        private static void SetPrivateInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo de instancia {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(Type type, string name, object value)
        {
            PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property != null)
            {
                MethodInfo setter = property.GetSetMethod(true);
                Assert.IsNotNull(setter, $"No se encontró setter para {type.Name}.{name}");
                setter.Invoke(null, new object[] { value });
                return;
            }

            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo/propiedad estático {type.Name}.{name}");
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
