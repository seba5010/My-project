#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_PANEL_PERSONAL")]
    public sealed class PanelPersonalEditModeTests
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
            public override bool SaveGame() => true;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private SaveManager previousSaveInstance;
        private WorkerManager previousWorkerInstance;
        private StaffMenuUI previousStaffInstance;
        private BuildManager previousBuildInstance;
        private InventoryUI previousInventoryInstance;
        private RecipeMasteryUI previousMasteryInstance;
        private PhoneUIController previousPhoneInstance;
        private CookStationUI previousCookInstance;
        private PauseMenuUI previousPauseInstance;
        private bool previousPaused;

        private MockSaveManager mockSaveManager;
        private WorkerManager workerManager;
        private Canvas testCanvas;

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();

            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousWorkerInstance = WorkerManager.Instance;
            previousStaffInstance = StaffMenuUI.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousInventoryInstance = GetStaticField<InventoryUI>(typeof(InventoryUI), "_instance");
            previousMasteryInstance = GetStaticField<RecipeMasteryUI>(typeof(RecipeMasteryUI), "_instance");
            previousPhoneInstance = GetStaticField<PhoneUIController>(typeof(PhoneUIController), "active");
            previousCookInstance = GetStaticField<CookStationUI>(typeof(CookStationUI), "_instance");
            previousPauseInstance = GetStaticField<PauseMenuUI>(typeof(PauseMenuUI), "instance");
            previousPaused = PauseMenuUI.IsPaused;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", null);
            SetStaticPropertyBacking(typeof(StaffMenuUI), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticField(typeof(InventoryUI), "_instance", null);
            SetStaticField(typeof(RecipeMasteryUI), "_instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticField(typeof(CookStationUI), "_instance", null);
            SetPauseState(false);

            var saveGo = Track(new GameObject("PanelPersonal_MockSave"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var workerMgrGo = Track(new GameObject("PanelPersonal_WorkerManager"));
            workerManager = workerMgrGo.AddComponent<WorkerManager>();
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", workerManager);

            var canvasGo = Track(new GameObject("PanelPersonal_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            testCanvas = canvasGo.GetComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();

            if (workerManager != null)
            {
                for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
                {
                    var w = workerManager.activeWorkers[i];
                    if (w != null) UnityEngine.Object.DestroyImmediate(w.gameObject);
                }
                workerManager.activeWorkers.Clear();
            }

            if (StaffMenuUI.Instance != null && StaffMenuUI.Instance != previousStaffInstance)
            {
                UnityEngine.Object.DestroyImmediate(StaffMenuUI.Instance.gameObject);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", previousWorkerInstance);
            SetStaticPropertyBacking(typeof(StaffMenuUI), "Instance", previousStaffInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticField(typeof(InventoryUI), "_instance", previousInventoryInstance);
            SetStaticField(typeof(RecipeMasteryUI), "_instance", previousMasteryInstance);
            SetStaticField(typeof(PhoneUIController), "active", previousPhoneInstance);
            SetStaticField(typeof(CookStationUI), "_instance", previousCookInstance);
            RestorePauseState(previousPauseInstance, previousPaused);
        }

        [Test]
        public void OpenWithoutHelper_OpensSelectionWithoutWhitePlaceholders_AndNoTruncatedTexts()
        {
            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            Assert.IsNotNull(staff);

            var menuRoot = GetInstanceField<GameObject>(staff, "menuRoot");
            var overviewPanel = GetInstanceField<GameObject>(staff, "overviewPanel");
            var selectionPanel = GetInstanceField<GameObject>(staff, "selectionPanel");
            var closeBtn = GetInstanceField<Button>(staff, "closeBtn");
            var overviewPreview = GetInstanceField<Image>(staff, "currentHelperPreview");
            var statusText = GetInstanceField<Text>(staff, "currentHelperStatusText");
            var gridContainer = GetInstanceField<Transform>(staff, "friendsGridContainer");

            Assert.IsTrue(menuRoot.activeSelf);
            Assert.IsFalse(overviewPanel.activeSelf, "Sin ayudante no debe mostrar ficha vacía.");
            Assert.IsTrue(selectionPanel.activeSelf, "Sin ayudante debe abrir selección.");
            Assert.AreEqual(menuRoot.transform.childCount - 1, closeBtn.transform.GetSiblingIndex(), "El botón cerrar debe quedar al frente.");
            Assert.IsFalse(overviewPreview.enabled, "Preview sin sprite no debe quedar enabled (R27).");

            Assert.IsNotNull(statusText);
            Assert.AreEqual(VerticalWrapMode.Overflow, statusText.verticalOverflow);
            Assert.GreaterOrEqual(statusText.rectTransform.sizeDelta.y, 68f);

            foreach (var btn in menuRoot.GetComponentsInChildren<Button>(true))
            {
                var lbl = btn.GetComponentInChildren<Text>(true);
                if (lbl == null) continue;
                Assert.GreaterOrEqual(lbl.fontSize, 14, $"Botón '{btn.name}' tiene fuente < 14pt.");
            }

            var cards = gridContainer.GetComponentsInChildren<CharacterCardUI>(true);
            foreach (var card in cards)
            {
                Assert.AreEqual(card.PreviewImage.sprite != null, card.PreviewImage.enabled);
            }
        }

        [Test]
        public void CloseByEscapeRouter_Dimmer_AndOnDisable_NeverLeavesHudBlocker()
        {
            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            var menuRoot = GetInstanceField<GameObject>(staff, "menuRoot");
            var backdropRoot = GetInstanceField<GameObject>(staff, "backdropRoot");

            Assert.AreSame(staff, EscapeRouter.PeekBackStack(), "StaffMenuUI debe registrarse en EscapeRouter al abrir.");

            bool handled = EscapeRouter.HandleBackPress(escapePressedOverride: true);
            Assert.IsTrue(handled, "EscapeRouter.HandleBackPress debe cerrar StaffMenuUI en Android.");
            Assert.IsFalse(menuRoot.activeSelf);
            Assert.IsFalse(backdropRoot.activeSelf);
            Assert.IsNull(EscapeRouter.PeekBackStack());

            staff.Open();
            Assert.IsTrue(menuRoot.activeSelf);
            Assert.IsTrue(backdropRoot.activeSelf);

            backdropRoot.GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(menuRoot.activeSelf);
            Assert.IsFalse(backdropRoot.activeSelf);

            staff.Open();
            Assert.IsTrue(menuRoot.activeSelf);
            staff.gameObject.SetActive(false);
            InvokeInstance(staff, "OnDisable");
            Assert.IsFalse(menuRoot.activeSelf, "OnDisable debe cerrar menuRoot.");
            Assert.IsFalse(backdropRoot.activeSelf, "OnDisable debe desactivar backdropRoot.");
            Assert.IsNull(EscapeRouter.PeekBackStack(), "OnDisable debe desregistrar EscapeRouter.");
        }

        [Test]
        public void Coexistence_BlockedByPauseBuildPhoneKitchen_AndClosesSiblingHudPanels()
        {
            var staffGo = Track(new GameObject("PanelPersonal_Staff"));
            staffGo.transform.SetParent(testCanvas.transform, false);
            var staff = staffGo.AddComponent<StaffMenuUI>();
            InvokeInstance(staff, "OnEnable");

            // 1. Pausa abierta bloquea apertura
            SetPauseState(true);
            Assert.IsTrue(PauseMenuUI.IsPaused);
            staff.Open();
            Assert.IsFalse(staff.IsOpen, "No debe abrirse mientras el juego está en pausa.");
            SetPauseState(false);

            // 2. Modo construcción activo bloquea apertura
            var buildGo = Track(new GameObject("PanelPersonal_BuildMgr"));
            var buildMgr = buildGo.AddComponent<BuildManager>();
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", buildMgr);
            buildMgr.isBuildMode = true;
            staff.Open();
            Assert.IsFalse(staff.IsOpen, "No debe abrirse en modo construcción.");
            buildMgr.isBuildMode = false;

            // 3. Cocina abierta (CookStationUI) bloquea apertura
            var cookGo = Track(new GameObject("PanelPersonal_CookStation"));
            var cookUI = cookGo.AddComponent<CookStationUI>();
            var cookView = Track(new GameObject("CookView"));
            cookView.SetActive(true);
            SetInstanceField(cookUI, "view", cookView);
            SetStaticField(typeof(CookStationUI), "_instance", cookUI);
            staff.Open();
            Assert.IsFalse(staff.IsOpen, "No debe abrirse con una estación de cocina abierta.");
            cookView.SetActive(false);

            // 4. Teléfono abierto bloquea apertura
            var phoneGo = Track(new GameObject("PanelPersonal_Phone"));
            var phone = phoneGo.AddComponent<PhoneUIController>();
            SetInstanceField(phone, "opened", true);
            SetStaticField(typeof(PhoneUIController), "active", phone);
            staff.Open();
            Assert.IsFalse(staff.IsOpen, "No debe abrirse con el teléfono abierto.");
            SetInstanceField(phone, "opened", false);

            // 5. Panel hermano abierto (InventoryUI) se cierra al abrir Personal
            var invGo = Track(new GameObject("PanelPersonal_Inventory"));
            invGo.transform.SetParent(testCanvas.transform, false);
            var inv = invGo.AddComponent<InventoryUI>();
            var invPanel = Track(new GameObject("InvPanel"));
            invPanel.transform.SetParent(testCanvas.transform, false);
            invPanel.SetActive(true);
            inv.panelRoot = invPanel;
            SetStaticField(typeof(InventoryUI), "_instance", inv);

            staff.Open();
            Assert.IsTrue(staff.IsOpen);
            Assert.IsFalse(inv.IsOpen(), "No deben quedar dos paneles del HUD abiertos a la vez.");

            // 6. Entrar en modo construcción cierra StaffMenuUI si estaba abierto
            GameEvents.TriggerBuildModeToggled(true);
            Assert.IsFalse(staff.IsOpen, "Activar modo construcción debe cerrar StaffMenuUI.");
            InvokeInstance(staff, "OnDisable");
        }

        [Test]
        public void DismissHelper_DespawnsWorkerAndReleasesTableAndDishReservations()
        {
            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            var available = GetInstanceField<List<CharacterSO>>(staff, "availableFriends");
            Assert.Greater(available.Count, 0);

            var friend = available[0];
            SetInstanceField(staff, "pendingSelectedFriend", friend);
            InvokeInstance(staff, "UpdateSelectionDisplay");
            InvokeInstance(staff, "OnConfirmSelectionClicked");

            Assert.AreEqual(1, workerManager.activeWorkers.Count);
            var worker = workerManager.activeWorkers[0];

            // Simular reservas activas en mesa y plato
            var tableGo = Track(new GameObject("PanelPersonal_Table"));
            var table = tableGo.AddComponent<Table>();
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;

            var dishGo = Track(new GameObject("PanelPersonal_Dish"));
            var dish = dishGo.AddComponent<DishInstance>();
            dish.isReserved = true;

            var order = new Table.DinerOrderInfo { isDeliveryReserved = true, isServed = false };

            SetInstanceField(worker, "currentlyReservedTable", table);
            SetInstanceField(worker, "currentlyReservedDish", dish);
            SetInstanceField(worker, "currentlyReservedDinerOrder", order);

            // Despedir ayudante
            InvokeInstance(staff, "OnDismissHelperClicked");

            Assert.AreEqual("", mockSaveManager.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "WorkerController debe ser removido de la cocina.");
            Assert.IsFalse(table.isCleaningReserved, "Debe liberar reserva de limpieza de mesa.");
            Assert.IsFalse(table.isOrderTakingReserved, "Debe liberar reserva de toma de orden.");
            Assert.AreEqual(TableState.Dirty, table.tableState, "Mesa en limpieza interrumpida vuelve a Dirty.");
            Assert.IsFalse(dish.isReserved, "Debe liberar reserva del plato.");
            Assert.IsFalse(order.isDeliveryReserved, "Debe liberar reserva de entrega de comanda.");
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static T GetInstanceField<T>(object target, string fieldName) where T : class
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            return field.GetValue(target) as T;
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            field.SetValue(target, value);
        }

        private static void InvokeInstance(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} not found");
            return field.GetValue(null) as T;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} not found");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            var field = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            Assert.Fail($"{type.Name}.{propName} backing field or writable property not found");
        }

        private void SetPauseState(bool paused)
        {
            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            var backing = typeof(PauseMenuUI).GetField("<IsPaused>k__BackingField", staticFlags);
            if (backing != null)
            {
                backing.SetValue(null, paused);
                return;
            }

            var prop = typeof(PauseMenuUI).GetProperty("IsPaused", staticFlags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, paused);
                return;
            }

            var instanceField = typeof(PauseMenuUI).GetField("instance", staticFlags);
            Assert.IsNotNull(instanceField, "PauseMenuUI.instance field not found");

            if (!paused)
            {
                var current = instanceField.GetValue(null) as PauseMenuUI;
                if (current != null)
                {
                    var isPausedField = typeof(PauseMenuUI).GetField("isPaused", instanceFlags);
                    Assert.IsNotNull(isPausedField, "PauseMenuUI.isPaused field not found");
                    isPausedField.SetValue(current, false);
                }
                instanceField.SetValue(null, null);
                return;
            }

            var pauseGo = Track(new GameObject("PanelPersonal_PauseMenu"));
            var pauseMenu = pauseGo.AddComponent<PauseMenuUI>();
            var pausedField = typeof(PauseMenuUI).GetField("isPaused", instanceFlags);
            Assert.IsNotNull(pausedField, "PauseMenuUI.isPaused field not found");
            pausedField.SetValue(pauseMenu, true);
            instanceField.SetValue(null, pauseMenu);
        }

        private static void RestorePauseState(PauseMenuUI prevInstance, bool prevPaused)
        {
            const BindingFlags staticFlags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
            const BindingFlags instanceFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            var instanceField = typeof(PauseMenuUI).GetField("instance", staticFlags);
            if (instanceField != null)
            {
                instanceField.SetValue(null, prevInstance);
                if (prevInstance != null)
                {
                    var pausedField = typeof(PauseMenuUI).GetField("isPaused", instanceFlags);
                    pausedField?.SetValue(prevInstance, prevPaused);
                }
            }
        }
    }
}
#endif
