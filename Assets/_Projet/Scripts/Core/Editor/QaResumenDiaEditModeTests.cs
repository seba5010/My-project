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
    /// QA_RESUMEN_DIA: Pruebas EditMode para DayStatsTracker y DaySummaryUI.
    /// Verifica cuadre de ingresos/propinas/gastos/clientes atendidos y enojados,
    /// deduplicación por sesión, unicidad diaria, no apertura si el local no abrió,
    /// cierre limpio sin pausa ni bloqueo de clics, layout móvil vertical/horizontal >= 14 pt
    /// sin cuadros blancos, y límite de historial.
    /// </summary>
    [Category("VDC_L4_12_QA_RESUMEN_DIA")]
    public class QaResumenDiaEditModeTests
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
        private GameObject clockObject;
        private WorldClockManager clockManager;
        private GameObject canvasObject;
        private GameObject summaryObject;
        private DaySummaryUI summaryUI;
        private readonly List<GameObject> tempObjects = new List<GameObject>();

        private SaveManager previousSaveInstance;
        private EconomyManager previousEconomyInstance;
        private RestaurantOperatingManager previousOperatingInstance;
        private WorldClockManager previousClockInstance;
        private DaySummaryUI previousSummaryInstance;
        private bool hadDayHistoryKey;
        private string previousDayHistory;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousEconomyInstance = GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance");
            previousOperatingInstance = RestaurantOperatingManager.Instance;
            previousClockInstance = WorldClockManager.Instance;
            previousSummaryInstance = DaySummaryUI.Instance;
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);
            DayStatsTracker.ClearDayHistory();

            saveObject = new GameObject("QaResumenDia_MockSave");
            SaveManager.SetSaveFilePathForTests(Path.Combine(Application.temporaryCachePath, "vdc_qa_resumen_dia_test.json"));
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();

            operatingObject = new GameObject("QaResumenDia_OperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", operatingManager);
            DayStatsTracker.AttachOperatingManager(operatingManager);

            canvasObject = new GameObject("QaResumenDia_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            summaryObject = new GameObject("QaResumenDia_DaySummaryUI", typeof(RectTransform));
            summaryObject.transform.SetParent(canvasObject.transform, false);
            summaryUI = summaryObject.AddComponent<DaySummaryUI>();
            summaryUI.EnsureUI();
            summaryUI.AttachOperatingManager(operatingManager);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = previousTimeScale;

            if (summaryUI != null)
            {
                summaryUI.DetachOperatingManager();
            }

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            for (int i = 0; i < tempObjects.Count; i++)
            {
                DestroyImmediateSafe(tempObjects[i]);
            }
            tempObjects.Clear();

            DestroyImmediateSafe(summaryObject);
            DestroyImmediateSafe(canvasObject);
            DestroyImmediateSafe(clockObject);
            DestroyImmediateSafe(economyObject);
            DestroyImmediateSafe(operatingObject);
            DestroyImmediateSafe(saveObject);

            summaryUI = null;
            summaryObject = null;
            canvasObject = null;
            clockManager = null;
            clockObject = null;
            economyManager = null;
            economyObject = null;
            operatingManager = null;
            operatingObject = null;
            mockSaveManager = null;
            saveObject = null;

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticField(typeof(EconomyManager), "_instance", previousEconomyInstance);
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", previousOperatingInstance);
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", previousClockInstance);
            SetStaticPropertyOrField(typeof(DaySummaryUI), "Instance", previousSummaryInstance);
            SaveManager.ClearSaveFilePathForTests();

            if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
            else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void ContadoresDelDia_CuadranIngresosPropinasGastosComprasAtendidosYEnojados()
        {
            EnsureEconomyManager();
            economyManager.AddCoins(10000, CoinSource.Recompensa); // capital inicial de prueba

            operatingManager.OpenRestaurant();

            economyManager.RecordServiceIncome(2500, 300, 100, 0, "cliente_1");
            economyManager.AddCoins(500, CoinSource.VentaMueble); // no cuenta como ingreso
            economyManager.SpendCoins(1200, CoinSpendSource.Compra);
            economyManager.SpendCoins(800, CoinSpendSource.Construccion); // no es compra de insumos
            economyManager.AddCoins(200, CoinSource.Reembolso); // resta de gastos de compras

            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerCustomerServed(null, false);

            operatingManager.CloseRestaurant();

            Assert.AreEqual(2500, DayStatsTracker.Income);
            Assert.AreEqual(400, DayStatsTracker.Tips);
            Assert.AreEqual(1000, DayStatsTracker.PurchaseExpenses);
            Assert.AreEqual(2, DayStatsTracker.CustomersServed);
            Assert.AreEqual(1, DayStatsTracker.AngryCustomers);

            Assert.IsTrue(summaryUI.IsVisible);
            Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(2500)}", summaryUI.IncomeText.text);
            Assert.AreEqual($"Propinas: {ChileanCurrency.Format(400)}", summaryUI.TipsText.text);
            Assert.AreEqual($"Gastos de compras: {ChileanCurrency.Format(1000)}", summaryUI.PurchaseExpensesText.text);
            Assert.AreEqual("Clientes atendidos: 2", summaryUI.CustomersServedText.text);
            Assert.AreEqual("Se fueron enojados: 1", summaryUI.AngryCustomersText.text);
        }

        [Test]
        public void GruposYPlatosRecalentados_NoSeCuentanDosVecesPorMismaSesion()
        {
            operatingManager.OpenRestaurant();

            CustomerController member1 = CreateCustomerWithSession("party_session_1");
            CustomerController member2 = CreateCustomerWithSession("party_session_2");
            CustomerController member3 = CreateCustomerWithSession("party_session_3");

            // Cada integrante del grupo tiene su propia sesión, y una segunda llamada en la misma sesión se ignora.
            GameEvents.TriggerCustomerServed(member1, true);
            GameEvents.TriggerCustomerServed(member1, true);
            GameEvents.TriggerCustomerServed(member2, true);
            GameEvents.TriggerCustomerServed(member3, false);
            GameEvents.TriggerCustomerServed(member3, false);

            // Recalentar un plato no debe duplicar clientes ni ingresos.
            GameEvents.TriggerDishReheated(null, false);

            Assert.AreEqual(2, DayStatsTracker.CustomersServed);
            Assert.AreEqual(1, DayStatsTracker.AngryCustomers);
        }

        [Test]
        public void Resumen_ApareceUnaSolaVezPorDia_YNoApareceSiLocalNoAbrio()
        {
            EnsureClockManager();

            // 1. Si el restaurante nunca abrió, cerrar no muestra el resumen.
            operatingManager.CloseRestaurant();
            Assert.IsFalse(summaryUI.IsVisible, "No debe mostrarse el resumen si el local no abrió.");

            // Incluso si pasa de Closing a Closed sin haber pasado por Open en el turno.
            SetStaticPropertyOrField(operatingManager, "State", RestaurantOperatingState.Closing);
            operatingManager.CloseRestaurant();
            Assert.IsFalse(summaryUI.IsVisible, "Un cierre residual sin apertura previa no debe mostrar resumen.");

            // 2. Primer cierre del Día 1 sí muestra el resumen.
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible, "El primer cierre del día debe mostrar el resumen.");

            summaryUI.Hide();
            Assert.IsFalse(summaryUI.IsVisible);

            // 3. Reabrir y volver a cerrar el mismo Día 1 NO debe mostrar el resumen una segunda vez.
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsFalse(summaryUI.IsVisible, "El resumen debe aparecer una sola vez por día.");

            // 4. Al avanzar al Día 2, volver a abrir y cerrar sí muestra el resumen del nuevo día.
            while (clockManager.CurrentMinutesOfDay < 1439)
            {
                clockManager.AdvanceGameMinute();
            }
            clockManager.AdvanceGameMinute();

            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible, "En el nuevo día el resumen debe volver a mostrarse al cerrar.");
        }

        [Test]
        public void CerrarResumen_NoDejaJuegoPausado_NiBloqueaClics()
        {
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);

            summaryUI.CloseButton.onClick.Invoke();

            Assert.IsFalse(summaryUI.IsVisible);
            Assert.IsFalse(summaryUI.OutsideCloseButton.gameObject.activeSelf, "El catcher exterior debe desactivarse al cerrar.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Cerrar el resumen no debe dejar el juego pausado.");
            Assert.IsFalse(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause),
                "No debe quedar ningún modal bloqueando después de cerrar el resumen.");
        }

        [TestCase(390f, 844f, true)]
        [TestCase(844f, 390f, false)]
        public void MovilVerticalYHorizontal_TextosCaben14PtOMas_SinCuadrosBlancos(float width, float height, bool expectSingleColumn)
        {
            RectTransform canvasRt = canvasObject.GetComponent<RectTransform>();
            canvasRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            canvasRt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);

            RectTransform panelRt = summaryUI.PanelRect;
            Assert.LessOrEqual(panelRt.sizeDelta.x, width, "El ancho del panel debe caber en pantalla.");
            Assert.LessOrEqual(panelRt.anchoredPosition.y + panelRt.sizeDelta.y, height,
                "La altura del panel más su margen inferior no debe salirse de la pantalla.");

            if (expectSingleColumn)
            {
                Assert.AreEqual(0f, summaryUI.IncomeText.rectTransform.anchorMin.x, 0.001f);
                Assert.AreEqual(1f, summaryUI.IncomeText.rectTransform.anchorMax.x, 0.001f,
                    "En móvil vertical debe usar 1 columna completa para que los textos no se aplasten.");
            }

            Text[] texts = panelRt.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, DaySummaryUI.MinFontSize,
                    $"Texto '{texts[i].name}' debe ser >= {DaySummaryUI.MinFontSize} pt.");
                Assert.IsNotNull(texts[i].font);
            }

            Image[] images = summaryObject.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Color c = images[i].color;
                bool isWhiteBox = c.a > 0.01f && c.r > 0.99f && c.g > 0.99f && c.b > 0.99f;
                Assert.IsFalse(isWhiteBox, $"Imagen '{images[i].name}' no debe ser un cuadro blanco.");
            }
        }

        [Test]
        public void HistorialDeDias_NoCreceSinLimite_Max7Entradas()
        {
            for (int day = 1; day <= 12; day++)
            {
                DayStatsTracker.RecordDayHistory(day, day * 100, day, day * 10, 0, 1, day * 25, 0);
            }

            List<DayStatsTracker.DayHistoryEntry> history = DayStatsTracker.LoadDayHistory();
            Assert.AreEqual(DayStatsTracker.MaxHistoryDays, history.Count);
            Assert.AreEqual(12, history[0].day);
            Assert.AreEqual(6, history[history.Count - 1].day);
        }

        private CustomerController CreateCustomerWithSession(string sessionId)
        {
            GameObject go = new GameObject("QaResumenDia_Customer_" + sessionId);
            tempObjects.Add(go);
            CustomerController cc = go.AddComponent<CustomerController>();
            FieldInfo sessionField = typeof(CustomerController).GetField(
                "<CustomerSessionId>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (sessionField != null)
            {
                sessionField.SetValue(cc, sessionId);
            }
            return cc;
        }

        private void EnsureEconomyManager()
        {
            if (economyManager != null) return;
            economyObject = new GameObject("QaResumenDia_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);
        }

        private void EnsureClockManager()
        {
            if (clockManager != null) return;
            clockObject = new GameObject("QaResumenDia_WorldClockManager");
            clockManager = clockObject.AddComponent<WorldClockManager>();
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", clockManager);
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

        private static void SetStaticPropertyOrField(Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            SetStaticField(type, memberName, value);
        }

        private static void SetStaticPropertyOrField(object instance, string memberName, object value)
        {
            if (instance == null) return;
            Type type = instance.GetType();
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(instance, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(instance, value);
            }
        }

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
#endif
