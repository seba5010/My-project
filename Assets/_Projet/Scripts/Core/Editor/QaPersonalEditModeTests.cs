#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_PERSONAL")]
    public sealed class QaPersonalEditModeTests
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

        private MockSaveManager mockSaveManager;
        private WorkerManager workerManager;
        private Canvas testCanvas;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousWorkerInstance = WorkerManager.Instance;
            previousStaffInstance = StaffMenuUI.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", null);
            SetStaticPropertyBacking(typeof(StaffMenuUI), "Instance", null);

            var saveGo = Track(new GameObject("QA_PERSONAL_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var workerMgrGo = Track(new GameObject("QA_PERSONAL_WorkerManager"));
            workerManager = workerMgrGo.AddComponent<WorkerManager>();
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", workerManager);

            var canvasGo = Track(new GameObject("QA_PERSONAL_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            testCanvas = canvasGo.GetComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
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

        }

        [Test]
        public void OpenAndClose_XAndBackdropWorkInBothModes_WithoutLeavingBlockers()
        {
            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            Assert.IsNotNull(staff);

            var menuRoot = GetPrivateField<GameObject>(staff, "menuRoot");
            var backdropRoot = GetPrivateField<GameObject>(staff, "backdropRoot");
            var closeBtn = GetPrivateField<Button>(staff, "closeBtn");
            var selectionPanel = GetPrivateField<GameObject>(staff, "selectionPanel");

            Assert.IsNotNull(menuRoot);
            Assert.IsNotNull(backdropRoot);
            Assert.IsNotNull(closeBtn);
            Assert.IsTrue(menuRoot.activeSelf);
            Assert.IsTrue(backdropRoot.activeSelf);
            Assert.IsTrue(selectionPanel.activeSelf);
            Assert.IsTrue(closeBtn.gameObject.activeInHierarchy, "El botón X debe ser visible incluso en el panel de selección.");

            // Cerrar con X
            closeBtn.onClick.Invoke();
            Assert.IsFalse(menuRoot.activeSelf);
            Assert.IsFalse(backdropRoot.activeSelf, "El backdrop no debe quedar activo bloqueando clics tras cerrar.");

            // Reabrir y cerrar tocando afuera (backdrop)
            staff.Open();
            Assert.IsTrue(menuRoot.activeSelf);
            Assert.IsTrue(backdropRoot.activeSelf);

            var backdropBtn = backdropRoot.GetComponent<Button>();
            Assert.IsNotNull(backdropBtn);
            backdropBtn.onClick.Invoke();
            Assert.IsFalse(menuRoot.activeSelf);
            Assert.IsFalse(backdropRoot.activeSelf);
        }

        [Test]
        public void EligibleList_ExcludesProtagonist_RequiresChefUniform_UsesRectMask2D_AndMin14PtFonts()
        {
            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            var available = GetPrivateField<List<CharacterSO>>(staff, "availableFriends");
            var gridContainer = GetPrivateField<Transform>(staff, "friendsGridContainer");
            var menuRoot = GetPrivateField<GameObject>(staff, "menuRoot");

            Assert.IsNotNull(available);
            Assert.Greater(available.Count, 0);

            foreach (var ch in available)
            {
                Assert.IsNotNull(ch);
                Assert.IsFalse(string.Equals(ch.characterID, "alex", StringComparison.OrdinalIgnoreCase), "No debe listar al protagonista.");
                Assert.IsTrue(ch.selectableAsHelper);
                Assert.IsTrue(
                    ch.HasCompleteOutfit(CharacterOutfit.ChefWhite) || ch.HasCompleteOutfit(CharacterOutfit.ChefBlack),
                    $"'{ch.characterID}' debe tener uniforme de chef completo.");
            }

            // Verificar RectMask2D en el viewport del scroll
            Assert.IsNotNull(gridContainer);
            Assert.IsNotNull(gridContainer.parent.GetComponent<RectMask2D>(), "El scroll de amigos debe usar RectMask2D.");

            // Verificar fuentes >= 14 pt y retratos sin cuadros blancos
            var texts = menuRoot.GetComponentsInChildren<Text>(true);
            foreach (var txt in texts)
            {
                Assert.GreaterOrEqual(txt.fontSize, 14, $"Texto '{txt.name}' tiene fuente menor a 14 pt ({txt.fontSize}).");
            }

            var cards = gridContainer.GetComponentsInChildren<CharacterCardUI>(true);
            Assert.AreEqual(available.Count, cards.Length);
            foreach (var card in cards)
            {
                Assert.IsNotNull(card.PreviewImage);
                Assert.AreEqual(card.PreviewImage.sprite != null, card.PreviewImage.enabled, "No debe renderizar cuadros blancos con sprite nulo.");
            }
        }

        [Test]
        public void HireReplaceAndDismiss_WhenIntroWasSkipped_KeepSingleWorkerAndNoOrphans()
        {
            // Simular que el jugador omitió la invitación inicial
            mockSaveManager.CurrentSave.helperIntroTriggered = true;
            mockSaveManager.CurrentSave.helperSelectionSkipped = true;

            StaffMenuUI.CreateFallbackModal();
            var staff = StaffMenuUI.Instance;
            var available = GetPrivateField<List<CharacterSO>>(staff, "availableFriends");
            Assert.GreaterOrEqual(available.Count, 2, "Se requieren al menos 2 amigos elegibles para probar relevo.");

            var firstFriend = available[0];
            var secondFriend = available[1];

            // Contratar primer ayudante
            SetPrivateField(staff, "pendingSelectedFriend", firstFriend);
            InvokePrivate(staff, "UpdateSelectionDisplay");
            InvokePrivate(staff, "OnConfirmSelectionClicked");

            Assert.AreEqual(firstFriend.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID);
            Assert.IsFalse(mockSaveManager.CurrentSave.helperSelectionSkipped);
            Assert.AreEqual(1, workerManager.activeWorkers.Count);

            // Reemplazar por segundo ayudante
            InvokePrivate(staff, "OpenSelectionPanel");
            SetPrivateField(staff, "pendingSelectedFriend", secondFriend);
            InvokePrivate(staff, "UpdateSelectionDisplay");
            InvokePrivate(staff, "OnConfirmSelectionClicked");

            Assert.AreEqual(secondFriend.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(1, workerManager.activeWorkers.Count, "No deben quedar ayudantes duplicados al reemplazar.");
            Assert.AreEqual($"worker_{secondFriend.characterID}", workerManager.activeWorkers[0].workerData.workerID);

            // Despedir ayudante
            InvokePrivate(staff, "OnDismissHelperClicked");
            Assert.AreEqual("", mockSaveManager.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "Al despedir no debe quedar ningún trabajador activo.");
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            return field.GetValue(target) as T;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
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
            Assert.IsNotNull(field, $"{type.Name}.{propName} backing field not found");
            field.SetValue(null, value);
        }

    }
}
#endif
