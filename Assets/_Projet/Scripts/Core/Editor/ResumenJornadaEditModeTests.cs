#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_RESUMEN_JORNADA: Pruebas EditMode para verificar cuadre contable con EconomyManager,
    /// reinicio al abrir el día siguiente sin borrar monedas, no doble conteo al reabrir o recargar,
    /// formato ChileanCurrency, reglas R27 y 4.6.1, EscapeRouter y exclusión mutua con teléfono y cocina.
    /// </summary>
    [Category("VDC_L4_12_QA_RESUMEN_JORNADA")]
    public class ResumenJornadaEditModeTests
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
        private GameObject phoneObject;
        private PhoneUIController phoneUI;
        private GameObject cookObject;
        private CookStationUI cookUI;

        private SaveManager previousSaveInstance;
        private EconomyManager previousEconomyInstance;
        private RestaurantOperatingManager previousOperatingInstance;
        private WorldClockManager previousClockInstance;
        private DaySummaryUI previousSummaryInstance;
        private PhoneUIController previousPhoneInstance;
        private CookStationUI previousCookInstance;
        private bool hadDayHistoryKey;
        private string previousDayHistory;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousEconomyInstance = GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance");
            previousOperatingInstance = RestaurantOperatingManager.Instance;
            previousClockInstance = WorldClockManager.Instance;
            previousSummaryInstance = DaySummaryUI.Instance;
            previousPhoneInstance = GetStaticField<PhoneUIController>(typeof(PhoneUIController), "active");
            previousCookInstance = GetStaticField<CookStationUI>(typeof(CookStationUI), "_instance");

            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);
            DayStatsTracker.ClearDayHistory();
            EscapeRouter.ResetForTests();

            saveObject = new GameObject("QaResumenJornada_MockSave");
            SaveManager.SetSaveFilePathForTests(Path.Combine(Application.temporaryCachePath, "vdc_qa_resumen_jornada_test.json"));
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 1000, reputation = 20 };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            economyObject = new GameObject("QaResumenJornada_Economy");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();

            operatingObject = new GameObject("QaResumenJornada_Operating");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", operatingManager);
            DayStatsTracker.AttachOperatingManager(operatingManager);

            canvasObject = new GameObject("QaResumenJornada_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            summaryObject = new GameObject("QaResumenJornada_DaySummaryUI", typeof(RectTransform));
            summaryObject.transform.SetParent(canvasObject.transform, false);
            summaryUI = summaryObject.AddComponent<DaySummaryUI>();
            SetStaticPropertyOrField(typeof(DaySummaryUI), "Instance", summaryUI);
            summaryUI.EnsureUI();
            summaryUI.AttachOperatingManager(operatingManager);
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();

            if (summaryUI != null)
            {
                summaryUI.DetachOperatingManager();
            }

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            DestroyImmediateSafe(cookObject);
            DestroyImmediateSafe(phoneObject);
            DestroyImmediateSafe(summaryObject);
            DestroyImmediateSafe(canvasObject);
            DestroyImmediateSafe(clockObject);
            DestroyImmediateSafe(operatingObject);
            DestroyImmediateSafe(economyObject);
            DestroyImmediateSafe(saveObject);

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticField(typeof(EconomyManager), "_instance", previousEconomyInstance);
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", previousOperatingInstance);
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", previousClockInstance);
            SetStaticPropertyOrField(typeof(DaySummaryUI), "Instance", previousSummaryInstance);
            SetStaticField(typeof(PhoneUIController), "active", previousPhoneInstance);
            SetStaticField(typeof(CookStationUI), "_instance", previousCookInstance);
            SaveManager.ClearSaveFilePathForTests();

            if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
            else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void TotalesJornada_CoincidenConEconomyManager_YNoSeDuplicanAlReabrir()
        {
            operatingManager.OpenRestaurant();

            economyManager.RecordServiceIncome(3500, 400, 150, 250, "servicio_1");
            economyManager.SpendCoins(1000, CoinSpendSource.Compra);
            GameEvents.TriggerCustomerServed(null, true);

            operatingManager.CloseRestaurant();

            Assert.IsTrue(summaryUI.IsVisible);
            Assert.AreEqual(3500L, economyManager.TotalDishSales);
            Assert.AreEqual(400L, economyManager.TotalRegularTips);
            Assert.AreEqual(150L, economyManager.TotalMusicTips);
            Assert.AreEqual(250L, economyManager.TotalOtherBonuses);

            Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(3500)}", summaryUI.IncomeText.text);
            Assert.AreEqual($"Propinas: {ChileanCurrency.Format(550)}", summaryUI.TipsText.text);
            Assert.AreEqual($"Propina musical: {ChileanCurrency.Format(150)}", summaryUI.MusicTipsText.text);
            Assert.AreEqual($"Bonos: {ChileanCurrency.Format(250)}", summaryUI.OtherBonusesText.text);
            Assert.AreEqual($"Gastos de compras: {ChileanCurrency.Format(1000)}", summaryUI.PurchaseExpensesText.text);
            Assert.AreEqual("Clientes atendidos: 1", summaryUI.CustomersServedText.text);

            // Reabrir el panel no debe duplicar ningún total
            summaryUI.Hide();
            summaryUI.Show();
            Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(3500)}", summaryUI.IncomeText.text);
            Assert.AreEqual($"Propinas: {ChileanCurrency.Format(550)}", summaryUI.TipsText.text);
            Assert.AreEqual($"Propina musical: {ChileanCurrency.Format(150)}", summaryUI.MusicTipsText.text);
            Assert.AreEqual($"Bonos: {ChileanCurrency.Format(250)}", summaryUI.OtherBonusesText.text);
            Assert.AreEqual($"Gastos de compras: {ChileanCurrency.Format(1000)}", summaryUI.PurchaseExpensesText.text);
        }

        [Test]
        public void RecargaDePartida_ReiniciaContadoresYNoDuplica()
        {
            operatingManager.OpenRestaurant();
            economyManager.RecordServiceIncome(1800, 200, 50, 100, "servicio_reload");
            Assert.AreEqual(1800L, economyManager.TotalDishSales);
            Assert.AreEqual(1800, DayStatsTracker.Income);

            MethodInfo loadMethod = typeof(EconomyManager).GetMethod(
                "LoadFromSaveData", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(loadMethod, "EconomyManager.LoadFromSaveData debe existir.");
            loadMethod.Invoke(economyManager, new object[] { mockSaveManager.CurrentSave });

            Assert.AreEqual(0L, economyManager.TotalDishSales);
            Assert.AreEqual(0L, economyManager.TotalRegularTips);
            Assert.AreEqual(0L, economyManager.TotalMusicTips);
            Assert.AreEqual(0L, economyManager.TotalOtherBonuses);
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.Tips);
        }

        [Test]
        public void AbrirDiaSiguiente_LlamaResetAccountingUnaVez_YNoBorraMonedas()
        {
            clockObject = new GameObject("QaResumenJornada_Clock");
            clockManager = clockObject.AddComponent<WorldClockManager>();
            SetStaticPropertyOrField(typeof(WorldClockManager), "Instance", clockManager);

            operatingManager.OpenRestaurant();
            economyManager.RecordServiceIncome(2000, 300, 100, 50, "dia_1");
            int coinsAfterDay1 = economyManager.Coins;
            operatingManager.CloseRestaurant();

            Assert.AreEqual(2000L, economyManager.TotalDishSales);
            Assert.Greater(coinsAfterDay1, 0);

            // Avanzar al día siguiente con límite estricto (sin while infinito)
            for (int i = 0; i < 1445 && clockManager.CurrentMinutesOfDay < 1439; i++)
            {
                clockManager.AdvanceGameMinute();
            }
            clockManager.AdvanceGameMinute();

            operatingManager.OpenRestaurant();
            // Llamada redundante mientras ya está abierto no debe alterar saldo ni fallar
            operatingManager.OpenRestaurant();

            Assert.AreEqual(0L, economyManager.TotalDishSales, "ResetAccounting debe limpiar TotalDishSales al abrir el día siguiente.");
            Assert.AreEqual(0L, economyManager.TotalRegularTips);
            Assert.AreEqual(0L, economyManager.TotalMusicTips);
            Assert.AreEqual(0L, economyManager.TotalOtherBonuses);
            Assert.AreEqual(coinsAfterDay1, economyManager.Coins, "ResetAccounting jamás debe borrar las monedas.");
        }

        [Test]
        public void ReglasR27_461_EscapeRouter_Y_ExclusionMutuaConTelefonoYCocina()
        {
            phoneObject = new GameObject("QaResumenJornada_Phone", typeof(RectTransform));
            phoneObject.transform.SetParent(canvasObject.transform, false);
            phoneUI = phoneObject.AddComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phoneUI);

            cookObject = new GameObject("QaResumenJornada_Cook", typeof(RectTransform));
            cookObject.transform.SetParent(canvasObject.transform, false);
            cookUI = cookObject.AddComponent<CookStationUI>();
            SetStaticField(typeof(CookStationUI), "_instance", cookUI);

            // 1. Abrir teléfono y luego mostrar resumen -> el teléfono debe cerrarse
            phoneUI.TogglePhone();
            Assert.IsTrue(phoneUI.BlocksWorldInput, "El teléfono debe quedar abierto antes de mostrar el resumen.");

            summaryUI.Show();
            Assert.IsTrue(summaryUI.IsVisible);
            Assert.IsFalse(phoneUI.BlocksWorldInput, "Mostrar el resumen debe cerrar el teléfono (exclusión mutua).");
            Assert.AreEqual(1, EscapeRouter.BackStackCount, "El resumen visible debe registrarse en EscapeRouter.");

            // Botón cerrar al frente (4.6.1)
            Transform closeParent = summaryUI.CloseButton.transform.parent;
            Assert.AreEqual(closeParent.childCount - 1, summaryUI.CloseButton.transform.GetSiblingIndex(),
                "CloseButton debe quedar con SetAsLastSibling().");

            // Sin cuadros blancos ni fuentes < 14 pt (R27)
            Image[] images = summaryObject.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                Color c = images[i].color;
                bool isWhiteBox = c.a > 0.01f && c.r > 0.99f && c.g > 0.99f && c.b > 0.99f;
                Assert.IsFalse(isWhiteBox, $"Imagen '{images[i].name}' no debe ser un cuadro blanco.");
            }
            Text[] texts = summaryUI.PanelRect.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, DaySummaryUI.MinFontSize);
                Assert.IsNotNull(texts[i].font);
            }

            // 2. EscapeRouter cierra el resumen y no deja HUD bloqueado
            Assert.IsTrue(EscapeRouter.HandleBackPress(true));
            Assert.IsFalse(summaryUI.IsVisible);
            Assert.AreEqual(0, EscapeRouter.BackStackCount);
            Assert.IsFalse(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause));

            // 3. Si el resumen está abierto y se abre el teléfono -> el resumen se cierra
            summaryUI.Show();
            Assert.IsTrue(summaryUI.IsVisible);
            phoneUI.TogglePhone();
            Assert.IsTrue(phoneUI.BlocksWorldInput);
            Assert.IsFalse(summaryUI.IsVisible, "Abrir el teléfono debe cerrar el resumen del día (exclusión mutua).");
            phoneUI.ForceClosePhone();

            // 4. Si la cocina (CookStationUI) tiene vista activa y se muestra el resumen -> la cocina se cierra
            GameObject cookViewGo = new GameObject("View", typeof(RectTransform));
            cookViewGo.transform.SetParent(cookObject.transform, false);
            FieldInfo viewField = typeof(CookStationUI).GetField("view", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(viewField, "CookStationUI debe tener campo privado 'view'.");
            viewField.SetValue(cookUI, cookViewGo);
            cookViewGo.SetActive(true);
            Assert.IsTrue((bool)typeof(CookStationUI).GetProperty("IsVisible", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null));

            summaryUI.Show();
            Assert.IsTrue(summaryUI.IsVisible);
            Assert.IsFalse((bool)typeof(CookStationUI).GetProperty("IsVisible", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null), "Mostrar el resumen debe cerrar CookStationUI (exclusión mutua).");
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

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
#endif
