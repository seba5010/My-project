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

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousQuestInstance = QuestManager.Instance;
            previousSummaryInstance = DaySummaryUI.Instance;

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
            SaveManager.ClearSaveFilePathForTests();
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
        public void DaySummary_ContainsAllSixRequiredFields_WithTrackedStatsAndTomorrowObjective()
        {
            economyObject = new GameObject("L303UI_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();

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
            Assert.IsNotNull(summaryUI.QuestsProgressedText);
            Assert.IsNotNull(summaryUI.TomorrowObjectiveText);

            StringAssert.Contains("Ingresos", summaryUI.IncomeText.text);
            StringAssert.Contains("240", summaryUI.IncomeText.text);

            StringAssert.Contains("Clientes atendidos", summaryUI.CustomersServedText.text);
            StringAssert.Contains("2", summaryUI.CustomersServedText.text);

            StringAssert.Contains("Propinas", summaryUI.TipsText.text);
            StringAssert.Contains("45", summaryUI.TipsText.text);

            StringAssert.Contains("Milagros usados", summaryUI.MiraclesUsedText.text);
            StringAssert.Contains("1", summaryUI.MiraclesUsedText.text);

            StringAssert.Contains("Misiones avanzadas", summaryUI.QuestsProgressedText.text);
            StringAssert.Contains("3", summaryUI.QuestsProgressedText.text);

            StringAssert.StartsWith("Mañana:", summaryUI.TomorrowObjectiveText.text);
            StringAssert.Contains("Servir 3 completos en Vicuña", summaryUI.TomorrowObjectiveText.text);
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

            // Botón cerrar debe estar al frente (SetAsLastSibling)
            Transform parent = closeBtn.transform.parent;
            Assert.AreEqual(parent.childCount - 1, closeBtn.transform.GetSiblingIndex(),
                "El botón cerrar debe ser el último hermano (SetAsLastSibling).");

            // Todos los demás Graphic deben tener raycastTarget = false
            Graphic[] graphics = summaryUI.PanelRect.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
            {
                Graphic g = graphics[i];
                if (g == closeBtn.targetGraphic) continue;
                Assert.IsFalse(g.raycastTarget,
                    $"El gráfico '{g.name}' no es el botón cerrar y debe tener raycastTarget = false.");
            }

            // Todas las fuentes >= 14 pt con fuente válida de UIFontHelper
            Text[] texts = summaryUI.PanelRect.GetComponentsInChildren<Text>(true);
            Assert.GreaterOrEqual(texts.Length, 6, "Debe haber al menos los 6 textos de campos del resumen.");
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, 14,
                    $"Texto '{texts[i].name}' tiene fontSize {texts[i].fontSize} < 14.");
                Assert.IsNotNull(texts[i].font, $"Texto '{texts[i].name}' debe tener fuente asignada por UIFontHelper.");
            }

            // Clic en botón cerrar oculta el panel
            closeBtn.onClick.Invoke();
            Assert.IsFalse(summaryUI.IsVisible, "Pulsar el botón cerrar debe ocultar el panel.");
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
