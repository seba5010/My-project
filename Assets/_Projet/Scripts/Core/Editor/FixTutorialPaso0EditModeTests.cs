#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para FIX_TUTORIAL_PASO0:
    /// verifica guía visual en phoneTab y Tile_Tienda sin bloquear raycasts,
    /// texto claro Directo vs Paquete con fuente >= 14 pt sin recorte en PC y móvil,
    /// y autocompletado del paso 0 si ya existe compra entregada con stock.
    /// </summary>
    [Category("VDC_FIX_TUTORIAL_PASO0")]
    public class FixTutorialPaso0EditModeTests
    {
        private sealed class MockSaveManager : SaveManager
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

        private const string TutorialPrefKey = "VillaDelChef_TutorialCompleted";
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        private SaveManager previousSaveManager;
        private InventoryManager previousInventoryManager;
        private TutorialManager previousTutorialManager;
        private QuestManager previousQuestManager;
        private bool previousMemoryMode;
        private bool hadTutorialPref;
        private int originalTutorialPref;

        [SetUp]
        public void SetUp()
        {
            previousMemoryMode = SaveManager.InMemoryFirstSession;
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", true);

            hadTutorialPref = PlayerPrefs.HasKey(TutorialPrefKey);
            originalTutorialPref = PlayerPrefs.GetInt(TutorialPrefKey, 0);
            PlayerPrefs.SetInt(TutorialPrefKey, 0);

            previousSaveManager = SaveManager.ExistingInstance;
            previousInventoryManager = InventoryManager.Instance;
            previousTutorialManager = TutorialManager.Instance;
            previousQuestManager = QuestManager.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStatic(typeof(TutorialUI), "Instance", null);
            SetStatic(typeof(TutorialTargetIndicator), "Instance", null);
            SetStatic(typeof(PhoneUIController), "Instance", null);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(InventoryManager), "Instance", previousInventoryManager);
            SetStatic(typeof(SaveManager), "_instance", previousSaveManager);
            SetStatic(typeof(QuestManager), "Instance", previousQuestManager);

            if (hadTutorialPref) PlayerPrefs.SetInt(TutorialPrefKey, originalTutorialPref);
            else PlayerPrefs.DeleteKey(TutorialPrefKey);
            PlayerPrefs.Save();

            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", previousMemoryMode);
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        [TestCase(2400f, 1080f)]
        public void Step0Message_ExplainsDirectoInstantAndPaqueteDelay_AndFits14Pt(float width, float height)
        {
            string msg = TutorialManager.GetHarvestStepMessage(false);
            StringAssert.Contains("Directo", msg);
            StringAssert.Contains("al instante", msg);
            StringAssert.Contains("Paquete", msg);
            StringAssert.Contains("tarda", msg);

            GameObject canvasGO = Track(new GameObject("Paso0_Canvas", typeof(RectTransform), typeof(Canvas)));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            GameObject panelGO = Track(new GameObject("Paso0_TutorialUI", typeof(RectTransform)));
            panelGO.transform.SetParent(canvasGO.transform, false);
            TutorialUI ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "Instance", ui);
            ui.EnsureVisualHierarchy();

            ui.ShowStep(TutorialStep.HarvestFirstCrop, msg);

            Assert.GreaterOrEqual(ui.instructionText.fontSize, 14);
            Assert.GreaterOrEqual(ui.speakerNameText.fontSize, 14);
            Assert.GreaterOrEqual(ui.stepBadgeText.fontSize, 14);
            Assert.GreaterOrEqual(ui.instructionText.rectTransform.rect.height, ui.instructionText.preferredHeight,
                $"Texto del paso 0 recortado en {width}x{height}.");
        }

        [Test]
        public void Step0TargetIndicator_HighlightsPhoneTabAndTiendaTile_WithoutBlockingRaycasts()
        {
            GameObject questGO = Track(new GameObject("Paso0_QuestManager"));
            QuestManager qm = questGO.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "Instance", qm);

            GameObject saveGO = Track(new GameObject("Paso0_MockSave"));
            MockSaveManager saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData();
            SetStatic(typeof(SaveManager), "_instance", saveMgr);

            GameObject phoneCanvasGO = Track(new GameObject("Paso0_PhoneCanvas", typeof(RectTransform), typeof(Canvas)));
            RectTransform canvasRT = phoneCanvasGO.GetComponent<RectTransform>();

            GameObject phoneGO = Track(new GameObject("Paso0_PhoneController"));
            PhoneUIController phone = phoneGO.AddComponent<PhoneUIController>();
            SetStatic(typeof(PhoneUIController), "Instance", phone);

            GameObject tabGO = Track(new GameObject("PhoneTab", typeof(RectTransform), typeof(Image), typeof(Button)));
            tabGO.transform.SetParent(canvasRT, false);
            RectTransform tabRT = tabGO.GetComponent<RectTransform>();

            GameObject tileGO = Track(new GameObject("Tile_Tienda", typeof(RectTransform), typeof(Image), typeof(Button)));
            tileGO.transform.SetParent(canvasRT, false);

            SetPrivateField(phone, "phoneTab", tabRT);
            SetPrivateField(phone, "opened", false);

            GameObject indicatorGO = Track(new GameObject("Paso0_Indicator"));
            TutorialTargetIndicator indicator = indicatorGO.AddComponent<TutorialTargetIndicator>();
            InvokeMethod(indicator, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "Instance", indicator);

            indicator.UpdateTargetForStep(TutorialStep.HarvestFirstCrop);

            Assert.IsTrue(indicator.TryGetActiveUITarget(out RectTransform targetClosed));
            Assert.AreSame(tabRT, targetClosed, "Con el teléfono cerrado, el indicador debe apuntar a phoneTab.");
            Assert.IsNotNull(indicator.ActiveUIArrow, "Debe existir flecha visible sobre phoneTab.");
            Assert.IsNotNull(indicator.ActiveUIPulseHighlight, "Debe existir pulso visible sobre phoneTab.");
            Assert.IsFalse(indicator.ActiveUIArrow.GetComponent<Image>().raycastTarget,
                "La flecha no debe bloquear clics.");
            Assert.IsFalse(indicator.ActiveUIPulseHighlight.GetComponent<Image>().raycastTarget,
                "El pulso de resaltado no debe bloquear clics.");

            SetPrivateField(phone, "opened", true);
            InvokeMethod(indicator, "RefreshPhoneTarget");

            Assert.IsTrue(indicator.TryGetActiveUITarget(out RectTransform targetOpen));
            Assert.AreSame(tileGO.transform, targetOpen, "Con el teléfono abierto, debe resaltar Tile_Tienda.");
            Assert.IsNotNull(indicator.ActiveUIArrow, "Debe existir flecha visible sobre Tile_Tienda.");
            Assert.IsNotNull(indicator.ActiveUIPulseHighlight, "Debe existir pulso visible sobre Tile_Tienda.");
            Assert.IsFalse(indicator.ActiveUIArrow.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(indicator.ActiveUIPulseHighlight.GetComponent<Image>().raycastTarget);
        }

        [Test]
        public void Step0_AutoCompletes_WhenDeliveredPhonePurchaseStockAlreadyExists()
        {
            SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm);

            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_1",
                itemID = "ing_tomate",
                quantity = 2,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            inv.AddItem("ing_tomate", 2);

            InvokeMethod(tm, "Start");

            Assert.AreEqual(TutorialStep.CookFirstDish, tm.currentStep,
                "Si ya existe una compra entregada con stock al llegar al paso 0, debe avanzar a CookFirstDish.");
        }

        [Test]
        public void Step0_DoesNotAutoComplete_WithStarterPackOnly_OrInTransitParcel_OrZeroStock()
        {
            SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm);

            inv.AddItem("ing_tomate_picado", 4);
            inv.AddItem("ing_cebolla_picada", 2);
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_transit",
                itemID = "ing_palta",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete,
                status = PhoneOrderStatus.EnCamino
            });
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_empty",
                itemID = "ing_choclo",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });

            Assert.IsFalse(TutorialManager.HasDeliveredPhonePurchaseWithStock(),
                "No debe contar el starter pack, paquetes en camino ni órdenes con stock 0.");

            InvokeMethod(tm, "Start");

            Assert.AreEqual(TutorialStep.HarvestFirstCrop, tm.currentStep,
                "Sin compra entregada con stock real, debe mantenerse en el paso 0.");
        }

        private void SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm)
        {
            GameObject saveGO = Track(new GameObject("Paso0_Save"));
            saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = (int)TutorialStep.HarvestFirstCrop
            };
            SetStatic(typeof(SaveManager), "_instance", saveMgr);

            GameObject questGO = Track(new GameObject("Paso0_Quest"));
            QuestManager qm = questGO.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "Instance", qm);

            GameObject invGO = Track(new GameObject("Paso0_Inv"));
            inv = invGO.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "Instance", inv);

            GameObject tmGO = Track(new GameObject("Paso0_TM"));
            tm = tmGO.AddComponent<TutorialManager>();
            SetStatic(typeof(TutorialManager), "_instance", tm);
        }

        private static void SetStatic(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null) { field.SetValue(null, value); return; }
            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            field.SetValue(target, value);
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, args);
        }
    }
}
#endif
