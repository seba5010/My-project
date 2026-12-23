#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_CIERRE_DIA: Verifica el ciclo completo de un día de servicio en EditMode:
    /// apertura/cierre, reloj del juego, bloqueo de admisión al cerrar y salida de clientes,
    /// resumen de fin de turno en formato chileno, unicidad del resumen, guardado al cerrar
    /// y reinicio de contadores al día siguiente.
    /// </summary>
    [Category("VDC_L4_12_QA_CIERRE_DIA")]
    public class QaCierreDiaEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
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
        private GameObject clockObject;
        private WorldClockManager clockManager;
        private GameObject clockUiObject;
        private DayNightClockUI clockUi;
        private GameObject customerManagerObject;
        private CustomerManager customerManager;
        private GameObject activeCustomerObject;
        private GameObject shiftSummaryObject;
        private ShiftSummaryService shiftSummaryService;
        private GameObject canvasObject;
        private GameObject daySummaryObject;
        private DaySummaryUI daySummaryUi;

        private int saveGameCount;
        private Action<SaveData> saveGameHandler;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveObject = new GameObject("QaCierreDia_MockSaveManager");
            SaveManager.SetSaveFilePathForTests(Path.Combine(Application.temporaryCachePath, "vdc_qa_cierre_dia_test.json"));
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            saveGameCount = 0;
            saveGameHandler = delegate { saveGameCount++; };
            mockSaveManager.OnSaveGame += saveGameHandler;

            DayStatsTracker.ClearDayHistory();
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.ClearDayHistory();

            if (daySummaryUi != null)
            {
                daySummaryUi.DetachOperatingManager();
            }

            if (mockSaveManager != null && saveGameHandler != null)
            {
                mockSaveManager.OnSaveGame -= saveGameHandler;
            }
            saveGameHandler = null;
            saveGameCount = 0;

            DestroyImmediateSafe(daySummaryObject);
            daySummaryObject = null;
            daySummaryUi = null;

            DestroyImmediateSafe(canvasObject);
            canvasObject = null;

            DestroyImmediateSafe(clockUiObject);
            clockUiObject = null;
            clockUi = null;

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
            SetStaticPropertyOrField(typeof(DayNightClockUI), "Instance", null);
            SetStaticPropertyOrField(typeof(DaySummaryUI), "Instance", null);
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void AperturaYCierre_ToggleOperatingState_ActualizaEstadoYGuarda()
        {
            EnsureOperatingManager();

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.IsFalse(operatingManager.IsOpen);

            operatingManager.ToggleOperatingState();
            Assert.AreEqual(RestaurantOperatingState.Open, operatingManager.State);
            Assert.IsTrue(operatingManager.IsOpen);
            Assert.IsTrue(mockSaveManager.SaveData.restaurantOpen);
            int savesAfterOpen = saveGameCount;
            Assert.GreaterOrEqual(savesAfterOpen, 1);

            operatingManager.ToggleOperatingState();
            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.IsFalse(operatingManager.IsOpen);
            Assert.IsFalse(mockSaveManager.SaveData.restaurantOpen);
            Assert.Greater(saveGameCount, savesAfterOpen, "Cerrar el restaurante debe guardar la partida.");
        }

        [Test]
        public void RelojDelJuego_AvanzaMedianoche_IncrementaDiaYActualizaHUD()
        {
            EnsureClockManager();
            EnsureClockUI();

            // Avanzar desde 23:59 (1439 min) a 00:00 del día siguiente
            while (clockManager.CurrentMinutesOfDay < 1439)
            {
                clockManager.AdvanceGameMinute();
            }
            int dayBeforeMidnight = clockManager.DayOfPlaythrough;

            clockManager.AdvanceGameMinute();

            Assert.AreEqual(0, clockManager.CurrentMinutesOfDay);
            Assert.AreEqual(0, clockManager.CurrentHour);
            Assert.AreEqual(0, clockManager.CurrentMinute);
            Assert.AreEqual(dayBeforeMidnight + 1, clockManager.DayOfPlaythrough);
            Assert.AreEqual("00:00", clockManager.GetFormattedTimeString());
            Assert.AreEqual(clockManager.DayOfPlaythrough, mockSaveManager.SaveData.gameDay);
            Assert.AreEqual(clockManager.DayOfPlaythrough, mockSaveManager.SaveData.currentDay);

            clockUi.UpdateDisplay();
            Assert.AreEqual("12:00 AM", clockUi.timeText.text);
            Assert.IsTrue(clockUi.dayText.text.Contains($"Día {clockManager.DayOfPlaythrough}"));
        }

        [Test]
        public void AlCerrarConClientesActivos_NoAdmiteNuevosYCierraAlSalirElUltimo()
        {
            EnsureOperatingManager();
            EnsureActiveCustomer();

            int closedEvents = 0;
            operatingManager.OnOperatingPhaseChanged += phase =>
            {
                if (phase == RestaurantOperatingState.Closed) closedEvents++;
            };

            operatingManager.OpenRestaurant();
            Assert.IsTrue(operatingManager.IsOpen);

            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closing, operatingManager.State);
            Assert.IsFalse(operatingManager.IsOpen, "En estado Closing no debe admitir nuevos clientes.");

            CustomerController singleAttempt = customerManager.CreateSingleCustomerInstance(false);
            bool partyAttempt = customerManager.TrySpawnCustomerParty(2);
            Assert.IsNull(singleAttempt, "No debe admitir clientes individuales mientras cierra.");
            Assert.IsFalse(partyAttempt, "No debe admitir grupos mientras cierra.");
            Assert.AreEqual(0, closedEvents, "No debe emitir Closed hasta que salga el último cliente.");

            // Simular salida del cliente activo
            activeCustomerObject.SetActive(false);
            GameEvents.TriggerCustomerLeft(activeCustomerObject.GetComponent<CustomerController>());
            operatingManager.ReevaluateOperatingState();

            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.AreEqual(1, closedEvents);
            Assert.IsFalse(mockSaveManager.SaveData.restaurantOpen);
        }

        [Test]
        public void ResumenFinDeTurno_MuestraIngresosClientesPropinasEnFormatoChilenoUnaSolaVez()
        {
            EnsureEconomyManager();
            EnsureOperatingManager();
            EnsureShiftSummaryService();
            EnsureDaySummaryUI();

            int summaryReadyCount = 0;
            Action<ShiftSummary> readyHandler = delegate { summaryReadyCount++; };
            ShiftSummaryService.OnSummaryReady += readyHandler;

            try
            {
                operatingManager.OpenRestaurant();
                DayStatsTracker.Initialize();
                shiftSummaryService.BeginShift(0f);

                // Registrar ingresos reales y excluir reembolso/venta de mueble
                economyManager.AddCoins(1250, CoinSource.Venta);
                economyManager.AddCoins(250, CoinSource.Propina);
                economyManager.AddCoins(500, CoinSource.Reembolso);
                economyManager.AddCoins(300, CoinSource.VentaMueble);

                GameEvents.TriggerCustomerServed(null, true);
                GameEvents.TriggerCustomerServed(null, true);
                GameEvents.TriggerCustomerServed(null, false); // expirado no suma

                shiftSummaryService.RecordOutcome(new OrderBoardService.OrderOutcome
                {
                    outcomeId = "qa_ord_1",
                    recipeId = "rec_completo_italiano",
                    served = true,
                    waitSeconds = 12f
                });
                shiftSummaryService.RecordOutcome(new OrderBoardService.OrderOutcome
                {
                    outcomeId = "qa_ord_2",
                    recipeId = "rec_empanada_pino",
                    served = true,
                    waitSeconds = 18f
                });

                Assert.IsFalse(daySummaryUi.IsVisible);

                operatingManager.CloseRestaurant();
                ShiftSummary closedSummary = shiftSummaryService.CloseShift(30f);
                ShiftSummary duplicateClose = shiftSummaryService.CloseShift(35f);
                operatingManager.CloseRestaurant(); // cierre repetido

                Assert.AreSame(closedSummary, duplicateClose);
                Assert.AreEqual(1, summaryReadyCount, "El resumen de turno debe emitirse una sola vez por cierre.");
                Assert.IsTrue(daySummaryUi.IsVisible, "DaySummaryUI debe mostrarse al cerrar el restaurante.");

                daySummaryUi.RefreshContent();
                Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(1250)}", daySummaryUi.IncomeText.text);
                Assert.IsTrue(daySummaryUi.IncomeText.text.Contains("$1.250"));
                Assert.AreEqual($"Propinas: {ChileanCurrency.Format(250)}", daySummaryUi.TipsText.text);
                Assert.IsTrue(daySummaryUi.TipsText.text.Contains("$250"));
                Assert.AreEqual("Clientes atendidos: 2", daySummaryUi.CustomersServedText.text);
                Assert.AreEqual("Pedidos atendidos: 2", daySummaryUi.ServedOrdersText.text);
                Assert.AreEqual("Espera promedio: 15 s", daySummaryUi.AverageWaitText.text);

                // Historial guardado al cerrar
                List<DayStatsTracker.DayHistoryEntry> history = DayStatsTracker.LoadDayHistory();
                Assert.AreEqual(1, history.Count);
                Assert.AreEqual(1250, history[0].income);
                Assert.AreEqual(250, history[0].tips);
                Assert.AreEqual(2, history[0].customers);

                // Si el usuario cierra el resumen y se re-evalúa el estado cerrado, no debe reabrirse solo
                daySummaryUi.Hide();
                Assert.IsFalse(daySummaryUi.IsVisible);
                operatingManager.ReevaluateOperatingState();
                Assert.IsFalse(daySummaryUi.IsVisible, "El resumen no debe volver a mostrarse en un estado ya cerrado.");
            }
            finally
            {
                ShiftSummaryService.OnSummaryReady -= readyHandler;
            }
        }

        [Test]
        public void DiaSiguiente_AlReabrirRestaurante_ReiniciaContadoresYOcultaResumen()
        {
            EnsureEconomyManager();
            EnsureOperatingManager();
            EnsureShiftSummaryService();
            EnsureDaySummaryUI();

            // Día 1
            operatingManager.OpenRestaurant();
            DayStatsTracker.Initialize();
            shiftSummaryService.BeginShift(0f);
            economyManager.AddCoins(2000, CoinSource.Venta);
            economyManager.AddCoins(350, CoinSource.Propina);
            GameEvents.TriggerCustomerServed(null, true);
            operatingManager.CloseRestaurant();
            shiftSummaryService.CloseShift(20f);

            Assert.IsTrue(daySummaryUi.IsVisible);
            Assert.AreEqual(2000, DayStatsTracker.Income);
            Assert.AreEqual(350, DayStatsTracker.Tips);
            Assert.AreEqual(1, DayStatsTracker.CustomersServed);

            // Día 2: reabrir restaurante
            operatingManager.OpenRestaurant();
            shiftSummaryService.BeginShift(25f);

            Assert.AreEqual(0, DayStatsTracker.Income, "Los ingresos deben volver a 0 al iniciar nuevo turno/día.");
            Assert.AreEqual(0, DayStatsTracker.Tips, "Las propinas deben volver a 0 al iniciar nuevo turno/día.");
            Assert.AreEqual(0, DayStatsTracker.CustomersServed, "Los clientes atendidos deben volver a 0.");
            Assert.AreEqual(0, DayStatsTracker.MiraclesUsed, "Los milagros usados deben volver a 0.");
            Assert.AreEqual(0, DayStatsTracker.QuestsProgressed, "Las misiones avanzadas deben volver a 0.");
            Assert.IsFalse(daySummaryUi.IsVisible, "El panel de resumen debe ocultarse al abrir un nuevo turno.");
            Assert.IsNull(shiftSummaryService.LatestSummary, "LatestSummary debe limpiarse al iniciar nuevo turno.");
        }

        private void EnsureEconomyManager()
        {
            if (economyManager != null) return;
            economyObject = new GameObject("QaCierreDia_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", economyManager);
        }

        private void EnsureOperatingManager()
        {
            if (operatingManager != null) return;
            operatingObject = new GameObject("QaCierreDia_OperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", operatingManager);
            DayStatsTracker.AttachOperatingManager(operatingManager);
        }

        private void EnsureClockManager()
        {
            if (clockManager != null) return;
            clockObject = new GameObject("QaCierreDia_WorldClockManager");
            clockManager = clockObject.AddComponent<WorldClockManager>();
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", clockManager);
        }

        private void EnsureClockUI()
        {
            if (clockUi != null) return;
            EnsureCanvas();
            clockUiObject = new GameObject("QaCierreDia_ClockUI", typeof(RectTransform));
            clockUiObject.transform.SetParent(canvasObject.transform, false);
            clockUi = clockUiObject.AddComponent<DayNightClockUI>();
            SetStaticPropertyOrField(typeof(DayNightClockUI), "Instance", clockUi);

            GameObject timeGo = new GameObject("TimeText", typeof(RectTransform), typeof(Text));
            timeGo.transform.SetParent(clockUiObject.transform, false);
            clockUi.timeText = timeGo.GetComponent<Text>();

            GameObject dayGo = new GameObject("DayText", typeof(RectTransform), typeof(Text));
            dayGo.transform.SetParent(clockUiObject.transform, false);
            clockUi.dayText = dayGo.GetComponent<Text>();
        }

        private void EnsureCustomerManager()
        {
            if (customerManager != null) return;
            customerManagerObject = new GameObject("QaCierreDia_CustomerManager");
            customerManager = customerManagerObject.AddComponent<CustomerManager>();
            SetStaticPropertyOrField(typeof(CustomerManager), "Instance", customerManager);
        }

        private void EnsureActiveCustomer()
        {
            EnsureCustomerManager();
            if (activeCustomerObject == null)
            {
                activeCustomerObject = new GameObject("QaCierreDia_ActiveCustomer");
            }
            activeCustomerObject.SetActive(true);
            CustomerController controller = activeCustomerObject.GetComponent<CustomerController>();
            if (controller == null) controller = activeCustomerObject.AddComponent<CustomerController>();
            customerManager.activeCustomers.Clear();
            customerManager.activeCustomers.Add(controller);
        }

        private void EnsureShiftSummaryService()
        {
            if (shiftSummaryService != null) return;
            shiftSummaryObject = new GameObject("QaCierreDia_ShiftSummaryService");
            shiftSummaryService = shiftSummaryObject.AddComponent<ShiftSummaryService>();
            SetStaticPropertyOrField(typeof(ShiftSummaryService), "Instance", shiftSummaryService);
        }

        private void EnsureCanvas()
        {
            if (canvasObject != null) return;
            canvasObject = new GameObject("QaCierreDia_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        private void EnsureDaySummaryUI()
        {
            if (daySummaryUi != null) return;
            EnsureCanvas();
            daySummaryObject = new GameObject("QaCierreDia_DaySummaryUI", typeof(RectTransform));
            daySummaryObject.transform.SetParent(canvasObject.transform, false);
            daySummaryUi = daySummaryObject.AddComponent<DaySummaryUI>();
            SetStaticPropertyOrField(typeof(DaySummaryUI), "Instance", daySummaryUi);
            daySummaryUi.EnsureUI();
            if (operatingManager != null)
            {
                daySummaryUi.AttachOperatingManager(operatingManager);
            }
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
