#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_REV_CONTRATAR_AYUDANTE")]
    public sealed class RevContratarAyudanteEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            // SaveGame serializa el campo de la clase base que alimenta CurrentSave.
            public override SaveData CurrentSave { get => base.CurrentSave; set => base.CurrentSave = value; }
            public override SaveData SaveData => CurrentSave;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private SaveManager previousSaveInstance;
        private WorkerManager previousWorkerInstance;
        private HelperIntroDialogUI previousDialogInstance;
        private string tempSavePath;

        private MockSaveManager mockSaveManager;
        private WorkerManager workerManager;
        private Canvas testCanvas;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousWorkerInstance = WorkerManager.Instance;
            previousDialogInstance = HelperIntroDialogUI.Instance;

            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "VDC_REV_CONTRATAR_AYUDANTE_test_save.json");
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", null);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", null);

            var saveGo = Track(new GameObject("REV_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            var workerMgrGo = Track(new GameObject("REV_WorkerManager"));
            workerManager = workerMgrGo.AddComponent<WorkerManager>();
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", workerManager);

            var canvasGo = Track(new GameObject("REV_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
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

            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance != previousDialogInstance)
            {
                UnityEngine.Object.DestroyImmediate(HelperIntroDialogUI.Instance.gameObject);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(WorkerManager), "Instance", previousWorkerInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousDialogInstance);

            SaveManager.ClearSaveFilePathForTests();
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".tmp");
            TryDeleteFile(tempSavePath + ".bak");
        }

        [Test]
        public void InviteDialog_FontsAtLeast14Pt_BestFitConfigured_AndButtonsInFront()
        {
            HelperIntroDialogUI.ShowIfAvailable();
            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);
            Assert.IsTrue(dialog.IsModalVisible);

            var titleField = typeof(HelperIntroDialogUI).GetField("inviteTitleText", BindingFlags.Instance | BindingFlags.NonPublic);
            var bodyField = typeof(HelperIntroDialogUI).GetField("inviteBodyText", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(titleField, "HelperIntroDialogUI.inviteTitleText not found");
            Assert.IsNotNull(bodyField, "HelperIntroDialogUI.inviteBodyText not found");
            var titleTxt = titleField.GetValue(dialog) as Text;
            var bodyTxt = bodyField.GetValue(dialog) as Text;

            Assert.IsNotNull(titleTxt);
            Assert.IsNotNull(bodyTxt);
            Assert.GreaterOrEqual(titleTxt.fontSize, 14);
            Assert.GreaterOrEqual(bodyTxt.fontSize, 14);
            Assert.IsTrue(titleTxt.resizeTextForBestFit);
            Assert.GreaterOrEqual(titleTxt.resizeTextMinSize, 14);
            Assert.IsTrue(bodyTxt.resizeTextForBestFit);
            Assert.GreaterOrEqual(bodyTxt.resizeTextMinSize, 14);

            Assert.IsNotNull(dialog.AcceptButton);
            Assert.IsNotNull(dialog.RejectButton);
            var acceptLabel = dialog.AcceptButton.GetComponentInChildren<Text>(true);
            var rejectLabel = dialog.RejectButton.GetComponentInChildren<Text>(true);
            Assert.IsNotNull(acceptLabel);
            Assert.IsNotNull(rejectLabel);
            Assert.GreaterOrEqual(acceptLabel.fontSize, 14);
            Assert.GreaterOrEqual(rejectLabel.fontSize, 14);

            int bodySibling = bodyTxt.transform.GetSiblingIndex();
            Assert.Greater(dialog.AcceptButton.transform.GetSiblingIndex(), bodySibling);
            Assert.Greater(dialog.RejectButton.transform.GetSiblingIndex(), bodySibling);
        }

        [Test]
        public void RejectOffer_DoesNotStickDialog_AndShowIfAvailableDoesNotReopen()
        {
            HelperIntroDialogUI.ShowIfAvailable();
            var dialog = HelperIntroDialogUI.Instance;
            Assert.IsNotNull(dialog);
            Assert.IsTrue(dialog.IsModalVisible);

            dialog.RejectButton.onClick.Invoke();

            Assert.IsFalse(dialog.IsModalVisible);
            Assert.IsTrue(mockSaveManager.SaveData.helperIntroTriggered);
            Assert.IsTrue(mockSaveManager.SaveData.helperSelectionSkipped);
            Assert.AreEqual(0, workerManager.activeWorkers.Count);

            // Al recargar o volver a invocar ShowIfAvailable, no debe reabrirse.
            HelperIntroDialogUI.ShowIfAvailable();
            Assert.IsFalse(dialog.IsModalVisible);
        }

        [Test]
        public void HireHelperOnce_ExcludesProtagonist_SpawnsChefInKitchen_AndExcludesFromCustomers()
        {
            var eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.Greater(eligible.Count, 0);
            Assert.IsFalse(eligible.Exists(c => string.Equals(c.characterID, "alex", StringComparison.OrdinalIgnoreCase)));

            var first = eligible[0];
            var outfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(first);

            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(first, outfit, allowReplace: false));
            Assert.AreEqual(1, workerManager.activeWorkers.Count);

            var worker = workerManager.activeWorkers[0];
            Assert.IsTrue(worker.idleGridPos.x >= 8 && worker.idleGridPos.x <= 23);
            Assert.IsTrue(worker.idleGridPos.y >= 1 && worker.idleGridPos.y <= 6);

            var appearance = worker.GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance);
            Assert.AreEqual(first, appearance.CurrentCharacter);
            Assert.IsTrue(appearance.CurrentOutfit == CharacterOutfit.ChefWhite || appearance.CurrentOutfit == CharacterOutfit.ChefBlack);

            // No permite contratar una segunda vez por el flujo de intro.
            if (eligible.Count > 1)
            {
                Assert.IsFalse(HelperIntroDialogUI.TryHireHelper(eligible[1], HelperIntroDialogUI.ResolveDefaultChefOutfit(eligible[1]), allowReplace: false));
                Assert.AreEqual(first.characterID, mockSaveManager.SaveData.selectedHelperCharacterID);
            }

            // El ayudante contratado sale del pool de comensales.
            var filter = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var excluded = (HashSet<string>)filter.Invoke(null, new object[] { mockSaveManager.CurrentSave });
            Assert.IsTrue(excluded.Contains(first.characterID));
        }

        [Test]
        public void ChangeHelper_DespawnsPrevious_AndReturnsPreviousToCustomerPool()
        {
            var eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            if (eligible.Count < 2)
            {
                Assert.Inconclusive("Se requieren al menos 2 Friends elegibles en Resources/Characters.");
            }

            var first = eligible[0];
            var second = eligible[1];

            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(first, HelperIntroDialogUI.ResolveDefaultChefOutfit(first), allowReplace: true));
            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(second, HelperIntroDialogUI.ResolveDefaultChefOutfit(second), allowReplace: true));

            Assert.AreEqual(1, workerManager.activeWorkers.Count);
            var appearance = workerManager.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.AreEqual(second, appearance.CurrentCharacter);

            var filter = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var excluded = (HashSet<string>)filter.Invoke(null, new object[] { mockSaveManager.CurrentSave });
            Assert.IsFalse(excluded.Contains(first.characterID));
            Assert.IsTrue(excluded.Contains(second.characterID));
        }

        [Test]
        public void SaveAndLoad_PreservesHiredHelperAndOutfit()
        {
            if (SaveManager.InMemoryFirstSession) Assert.Ignore("Requiere escritura en la ruta temporal.");
            var eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.Greater(eligible.Count, 0);
            var target = eligible[0];
            var outfit = target.HasCompleteOutfit(CharacterOutfit.ChefBlack)
                ? CharacterOutfit.ChefBlack
                : CharacterOutfit.ChefWhite;

            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(target, outfit, allowReplace: true));
            Assert.IsTrue(File.Exists(tempSavePath), "SaveGame debe persistir el archivo de guardado.");

            // Simular nueva carga desde disco
            for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
            {
                workerManager.DespawnWorker(workerManager.activeWorkers[i]);
            }
            Assert.AreEqual(0, workerManager.activeWorkers.Count);

            string json = File.ReadAllText(tempSavePath);
            var reloaded = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(reloaded);
            Assert.AreEqual(target.characterID, reloaded.selectedHelperCharacterID);
            Assert.AreEqual(outfit, reloaded.helperChefOutfit);
            Assert.IsTrue(reloaded.helperIntroTriggered);

            workerManager.ReconcileHelper(reloaded);
            Assert.AreEqual(1, workerManager.activeWorkers.Count);
            var appearance = workerManager.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.AreEqual(target, appearance.CurrentCharacter);
            Assert.AreEqual(outfit, appearance.CurrentOutfit);
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
            }
            catch
            {
            }
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (T)field.GetValue(null) : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} not found");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop?.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(null, new[] { value });
                return;
            }
            var backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(backing, $"{type.Name}.{propName} setter/backing field not found");
            backing.SetValue(null, value);
        }
    }
}
#endif
