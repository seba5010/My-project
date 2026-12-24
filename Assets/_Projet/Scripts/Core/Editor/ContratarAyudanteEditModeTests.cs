#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_CONTRATAR_AYUDANTE: pruebas EditMode del flujo de contratación del ayudante.
    /// </summary>
    [TestFixture]
    [Category("L4_12_QA_CONTRATAR_AYUDANTE")]
    public sealed class ContratarAyudanteEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();

            public override SaveData CurrentSave
            {
                get => data;
                set => data = value;
            }

            public override SaveData SaveData => data;
            public override bool SaveGame() => true;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        private MockSaveManager mockSave;
        private WorkerManager workerManager;
        private HelperIntroDialogUI previousDialogInstance;
        private string tempSavePath;

        [SetUp]
        public void SetUp()
        {
            previousDialogInstance = HelperIntroDialogUI.Instance;

            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "L4_12_qa_contratar_ayudante_test_save.json");
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            Capture(typeof(RuntimeLifecycle), "quitting");
            Capture(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles));
            Capture(typeof(SaveManager), "_instance");
            Capture(typeof(WorkerManager), "<Instance>k__BackingField");
            Capture(typeof(HelperIntroDialogUI), "<Instance>k__BackingField");
            Capture(typeof(CustomerManager), "<Instance>k__BackingField");

            SetStatic(typeof(RuntimeLifecycle), "quitting", false);
            SetStatic(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);
            SetStatic(typeof(HelperIntroDialogUI), "<Instance>k__BackingField", null);
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", null);

            mockSave = Track(new GameObject("QA_Contratar_SaveManager")).AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false,
                customersServedTotal = 0,
                coins = 500
            };
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            workerManager = Track(new GameObject("QA_Contratar_WorkerManager")).AddComponent<WorkerManager>();
            SetStatic(typeof(WorkerManager), "<Instance>k__BackingField", workerManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance != previousDialogInstance)
            {
                UnityEngine.Object.DestroyImmediate(HelperIntroDialogUI.Instance.gameObject);
            }

            if (workerManager != null)
            {
                for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
                {
                    var worker = workerManager.activeWorkers[i];
                    if (worker != null) UnityEngine.Object.DestroyImmediate(worker.gameObject);
                }
                workerManager.activeWorkers.Clear();
            }

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            foreach (var entry in previousStatics)
            {
                entry.Key.SetValue(null, entry.Value);
            }
            previousStatics.Clear();

            SaveManager.SetSaveFilePathForTests(null);
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
        }

        [Test]
        public void HelperIntroDialog_AppearsAfterRequiredCustomers_Once_AndDoesNotResetWhileVisible()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2, "Se requieren al menos 2 Friends elegibles.");
            mockSave.CurrentSave.selectedPlayerCharacterID = friends[0].characterID;

            var modalRoot = Track(new GameObject("Test_HelperModalRoot"));
            modalRoot.SetActive(false);
            var invitePanel = Track(new GameObject("Test_InvitePanel"));
            invitePanel.transform.SetParent(modalRoot.transform, false);
            var selectionPanel = Track(new GameObject("Test_SelectionPanel"));
            selectionPanel.transform.SetParent(modalRoot.transform, false);
            selectionPanel.SetActive(false);

            var dialog = modalRoot.AddComponent<HelperIntroDialogUI>();
            SetField(dialog, "modalRoot", modalRoot);
            SetField(dialog, "invitePanel", invitePanel);
            SetField(dialog, "selectionPanel", selectionPanel);
            SetStatic(typeof(HelperIntroDialogUI), "<Instance>k__BackingField", dialog);

            var customerMgr = Track(new GameObject("Test_CustomerManager")).AddComponent<CustomerManager>();
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", customerMgr);

            int required = customerMgr.HelperIntroCustomersRequired;
            Assert.Greater(required, 0);

            for (int i = 0; i < required - 1; i++)
            {
                Invoke(customerMgr, "HandleCustomerServed", null, true);
                Assert.IsFalse(dialog.IsModalVisible, "No debe abrir el diálogo antes de alcanzar helperIntroCustomersRequired.");
            }

            Invoke(customerMgr, "HandleCustomerServed", null, true);
            Assert.IsTrue(dialog.IsModalVisible, "Debe abrir el diálogo exactamente al alcanzar helperIntroCustomersRequired.");

            // Simular que el jugador pasó al panel de selección y llega otro cliente satisfecho
            dialog.OpenSelectionPanel();
            Assert.IsTrue(selectionPanel.activeSelf);
            Invoke(customerMgr, "HandleCustomerServed", null, true);
            Assert.IsTrue(selectionPanel.activeSelf, "No debe reiniciar el modal al panel de invitación mientras ya está visible.");

            // Rechazar marca el intro como visto y no vuelve a abrirse
            dialog.RejectStrangerOffer();
            Assert.IsFalse(dialog.IsModalVisible);
            Assert.IsTrue(mockSave.CurrentSave.helperIntroTriggered);

            Invoke(customerMgr, "HandleCustomerServed", null, true);
            Assert.IsFalse(dialog.IsModalVisible, "Tras responder la invitación, no debe mostrarse por segunda vez.");
        }

        [Test]
        public void EligibleHelperFriends_ExcludesPlayerTomasAndDummies_AndRejectsNormalOutfit()
        {
            List<CharacterSO> allEligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(allEligible.Count, 2);

            CharacterSO player = allEligible[0];
            CharacterSO candidate = allEligible[1];
            mockSave.CurrentSave.selectedPlayerCharacterID = player.characterID;

            List<CharacterSO> filtered = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.IsFalse(filtered.Exists(c => string.Equals(c.characterID, player.characterID, StringComparison.OrdinalIgnoreCase)),
                "El jugador no puede aparecer en el elenco de ayudantes.");
            Assert.IsFalse(filtered.Exists(c => string.Equals(c.characterID, "tomas", StringComparison.OrdinalIgnoreCase)),
                "El mono Tomás nunca debe aparecer como ayudante.");

            CharacterOutfit validOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(candidate);
            Assert.IsFalse(HelperIntroDialogUI.TryHireHelper(player, validOutfit),
                "No debe permitirse contratar al mismo personaje del jugador.");
            Assert.IsFalse(HelperIntroDialogUI.TryHireHelper(candidate, CharacterOutfit.Normal),
                "No debe permitirse contratar a un ayudante con uniforme Normal.");
        }

        [Test]
        public void NoHelperHired_NoWorkerInKitchen_AndHiringSpawnsSingleWorkerWithoutDoubleCharge()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2);
            mockSave.CurrentSave.selectedPlayerCharacterID = friends[0].characterID;
            int initialCoins = mockSave.CurrentSave.coins;

            workerManager.ReconcileHelper(mockSave.CurrentSave);
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "Sin ayudante contratado no debe haber NPC en la cocina.");

            var dummyWorkerData = ScriptableObject.CreateInstance<WorkerSO>();
            dummyWorkerData.workerID = "worker_tomas";
            created.Add(dummyWorkerData);
            workerManager.SpawnWorker(dummyWorkerData, new Vector2Int(16, 4));
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "SpawnWorker no debe instanciar un dummy sin contrato.");

            CharacterSO helper = friends[1];
            CharacterOutfit outfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(helper);
            bool hired = HelperIntroDialogUI.TryHireHelper(helper, outfit);
            Assert.IsTrue(hired);
            Assert.AreEqual(1, workerManager.activeWorkers.Count, "Al contratar debe existir exactamente un WorkerController.");
            Assert.AreEqual($"worker_{helper.characterID}", workerManager.activeWorkers[0].workerData.workerID);
            Assert.AreEqual(initialCoins, mockSave.CurrentSave.coins, "La contratación de Friend no cobra oro ni aplica cobro doble.");
        }

        [Test]
        public void CustomerPool_ExcludesPlayerAndActiveHelper_AndReplacementRestoresPreviousHelper()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 3, "Se requieren al menos 3 Friends elegibles para probar exclusión y relevo.");

            CharacterSO player = friends[0];
            CharacterSO helperA = friends[1];
            CharacterSO helperB = friends[2];

            mockSave.CurrentSave.selectedPlayerCharacterID = player.characterID;
            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(helperA, HelperIntroDialogUI.ResolveDefaultChefOutfit(helperA)));

            var customerMgr = Track(new GameObject("Test_CustomerManager_Pool")).AddComponent<CustomerManager>();
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", customerMgr);

            var poolA = Invoke<List<CharacterSO>>(customerMgr, "GetEligibleFriends");
            Assert.IsFalse(poolA.Exists(c => string.Equals(c.characterID, player.characterID, StringComparison.OrdinalIgnoreCase)),
                "El jugador debe quedar excluido del pool de clientes.");
            Assert.IsFalse(poolA.Exists(c => string.Equals(c.characterID, helperA.characterID, StringComparison.OrdinalIgnoreCase)),
                "El ayudante activo debe quedar excluido del pool de clientes.");

            // Cambio de ayudante a helperB
            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(helperB, HelperIntroDialogUI.ResolveDefaultChefOutfit(helperB)));
            Assert.AreEqual(1, workerManager.activeWorkers.Count, "El relevo no debe duplicar workers en la cocina.");
            Assert.AreEqual($"worker_{helperB.characterID}", workerManager.activeWorkers[0].workerData.workerID);

            var poolB = Invoke<List<CharacterSO>>(customerMgr, "GetEligibleFriends");
            Assert.IsFalse(poolB.Exists(c => string.Equals(c.characterID, helperB.characterID, StringComparison.OrdinalIgnoreCase)),
                "El nuevo ayudante debe quedar excluido del pool de clientes.");
            if (InvokeStatic<bool>(typeof(CustomerManager), "IsEligibleCustomerAppearance", helperA))
            {
                Assert.IsTrue(poolB.Exists(c => string.Equals(c.characterID, helperA.characterID, StringComparison.OrdinalIgnoreCase)),
                    "El ayudante anterior debe volver a ser elegible como cliente tras el relevo.");
            }
        }

        [Test]
        public void ChefOutfit_BlackOrWhite_PersistsAcrossReloadWithoutDuplicatingWorker()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2);
            mockSave.CurrentSave.selectedPlayerCharacterID = friends[0].characterID;

            CharacterSO helper = friends[1];
            CharacterOutfit chosenOutfit = helper.HasCompleteOutfit(CharacterOutfit.ChefBlack)
                ? CharacterOutfit.ChefBlack
                : CharacterOutfit.ChefWhite;

            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(helper, chosenOutfit));
            Assert.AreEqual(chosenOutfit, mockSave.CurrentSave.helperChefOutfit);
            Assert.AreEqual(1, workerManager.activeWorkers.Count);

            var appearanceBefore = workerManager.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearanceBefore);
            Assert.AreEqual(chosenOutfit, appearanceBefore.CurrentOutfit);

            // Simular recarga de partida mediante JSON + OnLoadGame
            string json = JsonUtility.ToJson(mockSave.CurrentSave);
            SaveData reloaded = JsonUtility.FromJson<SaveData>(json);
            mockSave.CurrentSave = reloaded;

            Invoke(workerManager, "OnLoadGame", reloaded);

            Assert.AreEqual(1, workerManager.activeWorkers.Count, "Al recargar no debe duplicarse el ayudante en la cocina.");
            Assert.AreEqual($"worker_{helper.characterID}", workerManager.activeWorkers[0].workerData.workerID);
            var appearanceAfter = workerManager.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearanceAfter);
            Assert.AreEqual(chosenOutfit, appearanceAfter.CurrentOutfit, "El uniforme de chef elegido debe persistir tras recargar.");
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            created.Add(obj);
            return obj;
        }

        private void Capture(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            if (field != null && !previousStatics.ContainsKey(field))
            {
                previousStatics[field] = field.GetValue(null);
            }
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }

        private static T Invoke<T>(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            return (T)method.Invoke(target, args);
        }

        private static T InvokeStatic<T>(Type type, string methodName, params object[] args)
        {
            MethodInfo method = type.GetMethod(methodName, StaticFlags);
            Assert.IsNotNull(method, $"No se encontró el método estático {methodName} en {type.Name}.");
            return (T)method.Invoke(null, args);
        }

        private static void TryDeleteFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
        }
    }
}
#endif
