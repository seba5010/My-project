#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-03: Tests EditMode para el panel inferior de resumen del día (<see cref="DaySummaryUI"/>).
    /// Valida aparición al cerrar el restaurante, anclas inferiores (R14), los 6 campos requeridos,
    /// higiene de raycasts, botón cerrar al frente (<c>SetAsLastSibling</c>) y tipografía mínima 14 pt.
    /// </summary>
    [Category("VDC_L3_03_DAY_SUMMARY")]
    public class DaySummaryUIEditModeTests
    {
        /// <summary>
        /// Mock de SaveManager en memoria siguiendo la regla R19 de AGENTS.md.
        /// Nunca escribe ni lee villadelchef_save.json.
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
        private GameObject questObject;
        private QuestManager questManager;
        private GameObject canvasObject;
        private GameObject summaryObject;
        private DaySummaryUI summaryUI;
        private readonly List<UnityEngine.Object> createdScriptableObjects = new List<UnityEngine.Object>();

        private SaveManager previousSaveInstance;
        private QuestManager previousQuestInstance;
        private DaySummaryUI previousSummaryInstance;
        private EconomyManager previousEconomyInstance;
        private bool hadDayHistoryKey;
        private string previousDayHistory;

        // [SetUp]/[TearDown] deben permanecer como métodos de instancia (nunca static)
        // y la clase no debe ser static: NUnit invoca el fixture sobre un objeto real y,
        // si no lo hay, la pasada falla con "Non-static method requires a target".
        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousQuestInstance = QuestManager.Instance;
            previousSummaryInstance = DaySummaryUI.Instance;
            previousEconomyInstance = GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance");

            // El cierre del restaurante escribe el historial del día en PlayerPrefs:
            // se respalda y se restaura para no tocar los datos reales del jugador.
            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);

            saveObject = new GameObject("L303UI_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();

            operatingObject = new GameObject("L303UI_OperatingManager");
            operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            DayStatsTracker.AttachOperatingManager(operatingManager);

            canvasObject = new GameObject("L303UI_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            summaryObject = new GameObject("L303UI_DaySummaryUI", typeof(RectTransform));
            summaryObject.transform.SetParent(canvasObject.transform, false);
            summaryUI = summaryObject.AddComponent<DaySummaryUI>();
            summaryUI.EnsureUI();
            summaryUI.AttachOperatingManager(operatingManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (summaryUI != null)
            {
                summaryUI.DetachOperatingManager();
            }

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            for (int i = 0; i < createdScriptableObjects.Count; i++)
            {
                DestroyImmediateSafe(createdScriptableObjects[i]);
            }
            createdScriptableObjects.Clear();

            DestroyImmediateSafe(summaryObject);
            DestroyImmediateSafe(canvasObject);
            DestroyImmediateSafe(questObject);
            DestroyImmediateSafe(economyObject);
            DestroyImmediateSafe(operatingObject);
            DestroyImmediateSafe(saveObject);

            summaryUI = null;
            summaryObject = null;
            canvasObject = null;
            questManager = null;
            questObject = null;
            economyManager = null;
            economyObject = null;
            operatingManager = null;
            operatingObject = null;
            mockSaveManager = null;
            saveObject = null;

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticProperty(typeof(QuestManager), "Instance", previousQuestInstance);
            SetStaticProperty(typeof(DaySummaryUI), "Instance", previousSummaryInstance);
            SetStaticField(typeof(EconomyManager), "_instance", previousEconomyInstance);
            SaveManager.ClearSaveFilePathForTests();

            if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
            else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void DaySummary_ShowsOnRestaurantClose_AndStartsHidden()
        {
            Assert.IsFalse(summaryUI.IsVisible, "El panel debe iniciar oculto por defecto (Regla 4.6.1).");

            operatingManager.OpenRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Open, operatingManager.State);
            Assert.IsFalse(summaryUI.IsVisible, "Al abrir el restaurante no debe mostrarse el resumen.");

            operatingManager.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closed, operatingManager.State);
            Assert.IsTrue(summaryUI.IsVisible, "Al cerrar el restaurante debe mostrarse el panel de resumen del día.");
        }

        [Test]
        public void DaySummary_UsesBottomCenterAnchors_NeverAbsoluteCenter()
        {
            RectTransform rt = summaryUI.PanelRect;
            Assert.IsNotNull(rt, "El panel debe tener RectTransform.");

            Assert.AreEqual(new Vector2(0.5f, 0f), rt.anchorMin, "anchorMin debe ser abajo-centro (0.5, 0).");
            Assert.AreEqual(new Vector2(0.5f, 0f), rt.anchorMax, "anchorMax debe ser abajo-centro (0.5, 0).");
            Assert.AreEqual(new Vector2(0.5f, 0f), rt.pivot, "pivot debe ser abajo-centro (0.5, 0).");

            bool isAbsoluteCenter = rt.anchorMin == new Vector2(0.5f, 0.5f) &&
                                    rt.anchorMax == new Vector2(0.5f, 0.5f);
            Assert.IsFalse(isAbsoluteCenter, "R14: el resumen del día nunca puede anclarse al centro absoluto.");
        }

        [Test]
        public void DaySummary_ContainsAllRequiredFields_WithTrackedStatsAndTomorrowObjective()
        {
            economyObject = new GameObject("L303UI_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);
            // 40 de reputación = 2 estrellas (ReputationMilestones: 20 puntos por estrella).
            // Se fija el campo serializado directamente para no disparar eventos de hito
            // ni escribir PlayerPrefs reales durante la prueba.
            FieldInfo reputationField = typeof(EconomyManager).GetField(
                "reputation", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(reputationField, "EconomyManager debe conservar el campo serializado 'reputation'.");
            reputationField.SetValue(economyManager, 40);
            // Si Start() llegara a correr en EditMode, lee la reputación del save: se deja el mock coherente.
            mockSaveManager.CurrentSave.reputation = 40;

            questObject = new GameObject("L303UI_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetStaticProperty(typeof(QuestManager), "Instance", questManager);

            QuestSO nextQuest = ScriptableObject.CreateInstance<QuestSO>();
            nextQuest.questID = "story_test_tomorrow";
            nextQuest.title = "Servir 3 completos en Vicuña";
            nextQuest.questType = QuestType.ServeCustomers;
            nextQuest.requiredAmount = 3;
            createdScriptableObjects.Add(nextQuest);

            questManager.activeQuests.Add(new ActiveQuest
            {
                questData = nextQuest,
                currentProgress = 1,
                isCompleted = false,
                isAccepted = true
            });

            // Abrir el día (reinicia contadores) y acumular eventos reales del día
            operatingManager.OpenRestaurant();
            economyManager.RecordServiceIncome(240, 35, 10, 0, "cliente_test");
            GameEvents.TriggerCustomerServed(null, false); // Abandono por espera.
            GameEvents.TriggerCustomerServed(null, true);
            GameEvents.TriggerCustomerServed(null, true);
            RaiseStaticEvent(typeof(MiracleManager), "OnMiracleActivated", new object[] { null });
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);

            // Cerrar restaurante -> debe abrir el resumen con los 6 campos poblados
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);

            Assert.IsNotNull(summaryUI.IncomeText);
            Assert.IsNotNull(summaryUI.CustomersServedText);
            Assert.IsNotNull(summaryUI.TipsText);
            Assert.IsNotNull(summaryUI.MiraclesUsedText);
            Assert.IsNotNull(summaryUI.StarsText);
            Assert.IsNotNull(summaryUI.QuestsProgressedText);
            Assert.IsNotNull(summaryUI.TomorrowObjectiveText);

            StringAssert.Contains("Ingresos", summaryUI.IncomeText.text);
            StringAssert.Contains("240", summaryUI.IncomeText.text);

            StringAssert.Contains("Clientes atendidos", summaryUI.CustomersServedText.text);
            Assert.AreEqual("Clientes atendidos: 2", summaryUI.CustomersServedText.text);

            StringAssert.Contains("Propinas", summaryUI.TipsText.text);
            StringAssert.Contains("45", summaryUI.TipsText.text);

            StringAssert.Contains("Milagros usados", summaryUI.MiraclesUsedText.text);
            StringAssert.Contains("1", summaryUI.MiraclesUsedText.text);

            StringAssert.Contains("Estrellas", summaryUI.StarsText.text);
            StringAssert.Contains("2/5", summaryUI.StarsText.text,
                "La reputación de 40 puntos debe mostrarse como 2 de 5 estrellas.");

            StringAssert.Contains("Misiones avanzadas", summaryUI.QuestsProgressedText.text);
            StringAssert.Contains("3", summaryUI.QuestsProgressedText.text);

            StringAssert.StartsWith("Mañana:", summaryUI.TomorrowObjectiveText.text);
            StringAssert.Contains("Servir 3 completos en Vicuña", summaryUI.TomorrowObjectiveText.text);
        }

        [Test]
        public void DaySummary_FormatStars_IsCultureSafeAndClamped()
        {
            Assert.AreEqual("Estrellas: 2/5", DaySummaryUI.FormatStars(2f));
            Assert.AreEqual("Estrellas: 0/5", DaySummaryUI.FormatStars(-3f));
            Assert.AreEqual("Estrellas: 5/5", DaySummaryUI.FormatStars(9f));
        }

        [Test]
        public void DaySummary_OutsideTap_HidesPanel_AndCatcherOnlyActiveWhileVisible()
        {
            Button outside = summaryUI.OutsideCloseButton;
            Assert.IsNotNull(outside, "Debe existir el catcher de toque exterior.");
            Assert.IsFalse(outside.gameObject.activeSelf, "El catcher debe iniciar inactivo.");

            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);
            Assert.IsTrue(outside.gameObject.activeSelf,
                "Con el resumen visible el catcher exterior debe estar activo.");

            Assert.Less(outside.transform.GetSiblingIndex(), summaryUI.PanelRect.GetSiblingIndex(),
                "El catcher debe quedar detrás del panel para no taparlo.");

            outside.onClick.Invoke();
            Assert.IsFalse(summaryUI.IsVisible, "El toque exterior debe cerrar el resumen.");
            Assert.IsFalse(outside.gameObject.activeSelf,
                "Al cerrar el resumen, el catcher exterior debe desactivarse.");
        }

        [Test]
        public void DaySummary_EscapeKey_HidesPanel()
        {
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);

            summaryUI.HandleEscapePressed();

            Assert.IsFalse(summaryUI.IsVisible, "ESC debe cerrar el resumen del día.");
        }

        [Test]
        public void DaySummary_RaycastHygiene_CloseButtonLastSibling_AndMinFontSize14()
        {
            operatingManager.OpenRestaurant();
            operatingManager.CloseRestaurant();
            Assert.IsTrue(summaryUI.IsVisible);

            Button closeBtn = summaryUI.CloseButton;
            Assert.IsNotNull(closeBtn, "Debe existir botón cerrar.");
            Assert.IsNotNull(closeBtn.targetGraphic, "El botón cerrar debe tener targetGraphic.");
            Assert.IsTrue(closeBtn.targetGraphic.raycastTarget, "El botón cerrar debe aceptar raycasts.");

            // AGENTS.md 4.6.1: la X debe quedar siempre al frente, también tras cada refresco dinámico.
            AssertCloseButtonIsLastSibling(closeBtn, "al mostrar el resumen");
            summaryUI.RefreshContent();
            AssertCloseButtonIsLastSibling(closeBtn, "tras refrescar el contenido");

            // Catcher de toque exterior: transparente, receptor de raycasts y activo solo mientras se ve.
            Button outside = summaryUI.OutsideCloseButton;
            Assert.IsNotNull(outside, "Debe existir el catcher de toque exterior.");
            Image outsideImg = outside.GetComponent<Image>();
            Assert.IsNotNull(outsideImg);
            Assert.IsTrue(outsideImg.raycastTarget, "El catcher exterior debe aceptar raycasts.");
            Assert.AreEqual(0f, outsideImg.color.a, 0.001f, "El catcher exterior debe ser invisible.");
            Assert.IsTrue(outside.gameObject.activeSelf,
                "Con el resumen visible, el catcher exterior debe estar activo.");

            // AGENTS.md 4.6.1: el fondo del panel ES la superficie del modal y sí puede
            // bloquear clics (un clic dentro del panel no debe llegar al catcher y cerrarlo);
            // textos, iconos y decoraciones NO deben interceptar raycasts.
            Graphic panelBackground = summaryUI.PanelRect.GetComponent<Graphic>();
            Assert.IsNotNull(panelBackground);
            Assert.AreSame(summaryUI.PanelRect.gameObject, panelBackground.gameObject,
                "El gráfico del panel debe ser el fondo de DaySummaryPanel.");
            Assert.IsTrue(panelBackground.raycastTarget,
                "El fondo del panel debe bloquear el clic para que no lo atraviese el catcher exterior.");

            Graphic[] graphics = summaryUI.PanelRect.GetComponentsInChildren<Graphic>(true);
            int nonInteractiveChecked = 0;
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic g = graphics[i];
                if (g == null) continue;
                if (g == closeBtn.targetGraphic) continue;
                if (g == panelBackground) continue;
                Assert.IsFalse(g.raycastTarget,
                    $"El gráfico '{g.name}' no es interactivo y debe tener raycastTarget = false.");
                nonInteractiveChecked++;
            }
            Assert.Greater(nonInteractiveChecked, 0,
                "La jerarquía debe contener textos o decoraciones no interactivos que auditar.");

            // Todas las fuentes >= 14 pt con fuente válida de UIFontHelper
            Text[] texts = summaryUI.PanelRect.GetComponentsInChildren<Text>(true);
            Assert.GreaterOrEqual(texts.Length, 6, "Debe haber al menos los 6 textos de campos del resumen.");
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, 14,
                    $"Texto '{texts[i].name}' tiene fontSize {texts[i].fontSize} < 14.");
                Assert.IsNotNull(texts[i].font, $"Texto '{texts[i].name}' debe tener fuente asignada por UIFontHelper.");
            }

            // Clic en botón cerrar oculta el panel y desactiva el catcher exterior.
            closeBtn.onClick.Invoke();
            Assert.IsFalse(summaryUI.IsVisible, "Pulsar el botón cerrar debe ocultar el panel.");
            Assert.IsFalse(outside.gameObject.activeSelf,
                "Al ocultar el resumen, el catcher exterior debe desactivarse.");
        }

        private static void AssertCloseButtonIsLastSibling(Button closeBtn, string context)
        {
            Transform parent = closeBtn.transform.parent;
            Assert.IsNotNull(parent, "El botón cerrar debe tener un padre.");
            Assert.AreEqual(parent.childCount - 1, closeBtn.transform.GetSiblingIndex(),
                $"El botón cerrar debe ser el último hermano (SetAsLastSibling) {context}.");
        }

        private static void RaiseStaticEvent(Type type, string eventName, object[] args)
        {
            FieldInfo field = type.GetField(eventName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el evento estático {type.Name}.{eventName}");

            Delegate handler = field.GetValue(null) as Delegate;
            Assert.IsNotNull(handler, $"{type.Name}.{eventName} no tiene suscriptores.");

            handler.DynamicInvoke(args);
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(null, value);
            }
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
            }
        }

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj != null)
            {
                UnityEngine.Object.DestroyImmediate(obj);
            }
        }
    }
}
#endif
