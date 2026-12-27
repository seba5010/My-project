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
    /// Pruebas EditMode para FIX_TUTORIAL_PASO0 y FIX_TUTPASO0_B (adaptadas al paso ComprarIngredientes):
    /// verifica guía visual en phoneTab y Tile_Tienda sin bloquear raycasts y su apagado,
    /// texto claro de teléfono y Directo con fuente >= 14 pt sin recorte en móvil y escritorio,
    /// aislamiento de órdenes viejas / pack inicial y reintento si InventoryManager es null en Start.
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
        private ExpansionManager previousExpansionManager;
        private PhoneUIController previousPhoneController;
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
            previousExpansionManager = ExpansionManager.Instance;
            previousPhoneController = PhoneUIController.Instance;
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
            SetStatic(typeof(PhoneUIController), "active", previousPhoneController);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(InventoryManager), "Instance", previousInventoryManager);
            SetStatic(typeof(SaveManager), "_instance", previousSaveManager);
            SetStatic(typeof(QuestManager), "Instance", previousQuestManager);
            SetStatic(typeof(ExpansionManager), "Instance", previousExpansionManager);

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

        [TestCase(640f, 960f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void ComprarIngredientesMessage_ExplainsPhoneAndDirectoInstant_AndFits14Pt(float width, float height)
        {
            GameObject tmGO = Track(new GameObject("Paso0_Msg_TM"));
            TutorialManager tm = tmGO.AddComponent<TutorialManager>();
            SetStatic(typeof(TutorialManager), "_instance", tm);
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.ComprarIngredientes;

            GameObject phoneGO = Track(new GameObject("Paso0_Msg_Phone"));
            PhoneUIController phone = phoneGO.AddComponent<PhoneUIController>();
            SetStatic(typeof(PhoneUIController), "active", phone);
            SetPrivateField(phone, "opened", false);
            SetPrivateField(phone, "currentView", PhoneUIController.View.Inicio);

            string msgClosed = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            StringAssert.Contains("teléfono", msgClosed.ToLowerInvariant());

            SetPrivateField(phone, "opened", true);
            SetPrivateField(phone, "currentView", PhoneUIController.View.Tienda);
            string msgTienda = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            StringAssert.Contains("Directo", msgTienda);
            StringAssert.Contains("al instante", msgTienda);

            GameObject canvasGO = Track(new GameObject("Paso0_Canvas", typeof(RectTransform), typeof(Canvas)));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.GetComponent<RectTransform>().sizeDelta = new Vector2(width, height);

            GameObject panelGO = Track(new GameObject("Paso0_TutorialUI", typeof(RectTransform)));
            panelGO.transform.SetParent(canvasGO.transform, false);
            TutorialUI ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "Instance", ui);
            ui.EnsureVisualHierarchy();

            foreach (string msg in new[] { msgClosed, msgTienda })
            {
                ui.ShowStep(TutorialStep.ComprarIngredientes, msg);

                Assert.GreaterOrEqual(ui.instructionText.fontSize, 14);
                Assert.GreaterOrEqual(ui.speakerNameText.fontSize, 14);
                Assert.GreaterOrEqual(ui.stepBadgeText.fontSize, 14);
                Assert.GreaterOrEqual(ui.instructionText.rectTransform.rect.height, ui.instructionText.preferredHeight,
                    $"Texto de ComprarIngredientes recortado en {width}x{height}.");

                RectTransform panelRT = panelGO.GetComponent<RectTransform>();
                Assert.LessOrEqual(panelRT.rect.width, width, $"El panel excede el ancho en {width}x{height}.");
                Assert.LessOrEqual(panelRT.rect.height, height, $"El panel excede el alto en {width}x{height}.");
            }
        }

        [Test]
        public void ComprarIngredientesTargetIndicator_HighlightsPhoneTabAndTiendaTile_AndHidesWhenInactiveOrNullManager()
        {
            GameObject questGO = Track(new GameObject("Paso0_QuestManager"));
            QuestManager qm = questGO.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "Instance", qm);

            GameObject saveGO = Track(new GameObject("Paso0_MockSave"));
            MockSaveManager saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = (int)TutorialStep.ComprarIngredientes,
                tutorialVersion = TutorialManager.CurrentTutorialVersion
            };
            SetStatic(typeof(SaveManager), "_instance", saveMgr);

            GameObject tmGO = Track(new GameObject("Paso0_TM"));
            TutorialManager tm = tmGO.AddComponent<TutorialManager>();
            InvokeMethod(tm, "Awake");
            SetStatic(typeof(TutorialManager), "_instance", tm);
            tm.isTutorialActive = true;
            tm.currentStep = TutorialStep.ComprarIngredientes;

            GameObject phoneCanvasGO = Track(new GameObject("Paso0_PhoneCanvas", typeof(RectTransform), typeof(Canvas)));
            RectTransform canvasRT = phoneCanvasGO.GetComponent<RectTransform>();

            GameObject phoneGO = Track(new GameObject("Paso0_PhoneController"));
            PhoneUIController phone = phoneGO.AddComponent<PhoneUIController>();
            SetStatic(typeof(PhoneUIController), "active", phone);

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

            indicator.UpdateTargetForStep(TutorialStep.ComprarIngredientes);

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

            // Al salir de ComprarIngredientes debe ocultarse el resaltado.
            tm.currentStep = TutorialStep.ExplainQuestsAndFinish;
            InvokeMethod(indicator, "RefreshPhoneTarget");
            Assert.IsNull(indicator.ActiveUIArrow, "Al avanzar de paso, la flecha del teléfono debe ocultarse.");
            Assert.IsNull(indicator.ActiveUIPulseHighlight, "Al avanzar de paso, el pulso del teléfono debe ocultarse.");

            // Al desactivar el tutorial debe ocultarse el resaltado.
            tm.currentStep = TutorialStep.ComprarIngredientes;
            indicator.UpdateTargetForStep(TutorialStep.ComprarIngredientes);
            Assert.IsNotNull(indicator.ActiveUIArrow);
            tm.isTutorialActive = false;
            InvokeMethod(indicator, "RefreshPhoneTarget");
            Assert.IsNull(indicator.ActiveUIArrow, "Si el tutorial está inactivo, la flecha debe ocultarse.");
            Assert.IsNull(indicator.ActiveUIPulseHighlight, "Si el tutorial está inactivo, el pulso debe ocultarse.");

            // B2: si TutorialManager.Instance pasa a ser null mientras guidingPhone está activo, debe apagarse.
            tm.isTutorialActive = true;
            indicator.UpdateTargetForStep(TutorialStep.ComprarIngredientes);
            Assert.IsNotNull(indicator.ActiveUIArrow);
            SetStatic(typeof(TutorialManager), "_instance", null);
            UnityEngine.Object.DestroyImmediate(tmGO);
            InvokeMethod(indicator, "RefreshPhoneTarget");
            Assert.IsNull(indicator.ActiveUIArrow, "Con TutorialManager.Instance == null, la flecha debe ocultarse.");
            Assert.IsNull(indicator.ActiveUIPulseHighlight, "Con TutorialManager.Instance == null, el pulso debe ocultarse.");
        }

        [Test]
        public void ComprarIngredientes_DoesNotAutoComplete_WithOldDeliveredOrderAndStarterPack()
        {
            SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm);

            // Pack inicial + orden vieja ya entregada antes de iniciar ComprarIngredientes (caso B1).
            inv.AddItem("ing_meat", 5);
            inv.AddItem("ing_tomate_picado", 4);
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_old_meat",
                itemID = "ing_meat",
                quantity = 2,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_transit",
                itemID = "ing_palta",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete,
                status = PhoneOrderStatus.EnCamino
            });

            InvokeMethod(tm, "Awake");
            InvokeMethod(tm, "Start");

            Assert.IsFalse(TutorialManager.HasDeliveredPhonePurchaseWithStock(),
                "Órdenes viejas y pack inicial no deben autocompletar ComprarIngredientes.");
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep,
                "Debe mantenerse en ComprarIngredientes cuando la orden entregada es previa al paso.");

            // Incluso si aparece una orden nueva del mismo ítem sin incremento real de stock, no debe usar el pack inicial.
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_no_stock_gain",
                itemID = "ing_meat",
                quantity = 2,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            Assert.IsFalse(tm.TryCompletePhonePurchaseStepFromStock(),
                "Sin incremento real sobre el stock inicial, no debe contar el pack inicial.");
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep);
        }

        [Test]
        public void ComprarIngredientes_CompletesViaTryComplete_OnlyWhenNewPurchaseDeliveredDuringTutorial()
        {
            SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm);

            inv.AddItem("ing_meat", 5);
            InvokeMethod(tm, "Awake");
            InvokeMethod(tm, "Start");
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep);

            // Compra entregada durante ComprarIngredientes con incremento real de stock.
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_tutorial_1",
                itemID = "ing_meat",
                quantity = 2,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            inv.AddItem("ing_meat", 2);

            Assert.IsTrue(tm.TryCompletePhonePurchaseStepFromStock(),
                "Una compra entregada durante el paso con stock adicional debe completar ComprarIngredientes.");
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tm.currentStep);
        }

        [Test]
        public void ComprarIngredientes_RetriesInventoryCheck_WhenInventoryManagerIsNullInStart()
        {
            GameObject saveGO = Track(new GameObject("Paso0_Save_LateInv"));
            MockSaveManager saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = (int)TutorialStep.ComprarIngredientes,
                tutorialVersion = TutorialManager.CurrentTutorialVersion
            };
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_old",
                itemID = "ing_meat",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            SetStatic(typeof(SaveManager), "_instance", saveMgr);

            GameObject questGO = Track(new GameObject("Paso0_Quest_LateInv"));
            QuestManager qm = questGO.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "Instance", qm);

            SetStatic(typeof(InventoryManager), "Instance", null);

            GameObject tmGO = Track(new GameObject("Paso0_TM_LateInv"));
            TutorialManager tm = tmGO.AddComponent<TutorialManager>();
            SetStatic(typeof(TutorialManager), "_instance", tm);
            InvokeMethod(tm, "Awake");
            InvokeMethod(tm, "Start");

            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep);

            // Aparece InventoryManager después de Start con el pack inicial: el reintento no debe autocompletar por ord_old.
            GameObject invGO = Track(new GameObject("Paso0_Inv_Late"));
            InventoryManager inv = invGO.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "Instance", inv);
            inv.AddItem("ing_meat", 5);

            InvokeMethod(tm, "Update");
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep);

            // Compra nueva entregada después de aparecer InventoryManager.
            saveMgr.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_late_new",
                itemID = "ing_tomate",
                quantity = 2,
                deliveryMode = PhoneDeliveryMode.Directo,
                status = PhoneOrderStatus.Entregado
            });
            inv.AddItem("ing_tomate", 2);

            Assert.IsTrue(tm.TryCompletePhonePurchaseStepFromStock());
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tm.currentStep);
        }

        private void SetupTutorialContext(out MockSaveManager saveMgr, out InventoryManager inv, out TutorialManager tm)
        {
            GameObject saveGO = Track(new GameObject("Paso0_Save"));
            saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = (int)TutorialStep.ComprarIngredientes,
                tutorialVersion = TutorialManager.CurrentTutorialVersion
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
            if (prop != null && prop.CanWrite) { prop.SetValue(null, value); return; }
            Assert.Fail($"Static member {type.Name}.{memberName} not found or not writable.");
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
