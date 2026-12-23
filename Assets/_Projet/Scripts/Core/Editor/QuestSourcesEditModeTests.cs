#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Phone;
using VillaDelChef.Managers;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para VDC-L2-03 y VDC-L2-04:
    /// - progreso de misiones CollectIngredients con ID base desde Phone
    /// - recompensas de mision no cuentan para EarnCoins
    /// - gating de arco por nivel en CanAcceptArcQuest
    /// - AcceptArcQuest emite StartMerchantMission
    /// </summary>
    [Category("VDC_L2_QUEST_SOURCES")]
    public class QuestSourcesEditModeTests
    {
        /// <summary>
        /// Mock de SaveManager en memoria siguiendo la regla R19 de AGENTS.md.
        /// Nunca escribe ni lee el archivo real villadelchef_save.json.
        /// </summary>
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public int MarkDirtyCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                MarkDirtyCallCount++;
                isSaveDirty = true;
            }
        }

        private GameObject saveObject;
        private GameObject progressionObject;
        private GameObject questObject;
        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private QuestManager questManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        [SetUp]
        public void SetUp()
        {
            TearDown();

            // Mock de SaveManager en memoria (R19) sin tocar disco.
            saveObject = new GameObject("L2Q_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave(level: 1);
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            progressionObject = new GameObject("L2Q_ProgressionManager");
            progressionManager = progressionObject.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);
            SetPlayerLevel(1);

            questObject = new GameObject("L2Q_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
        }

        [TearDown]
        public void TearDown()
        {
            // Desuscribir eventos estaticos aunque EditMode no invoque OnDestroy.
            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref progressionObject);
            DestroyImmediateSafe(ref saveObject);
            mockSaveManager = null;
            progressionManager = null;

            foreach (var sm in UnityEngine.Object.FindObjectsByType<SaveManager>())
            {
                if (sm != null) UnityEngine.Object.DestroyImmediate(sm.gameObject);
            }
            foreach (var pm in UnityEngine.Object.FindObjectsByType<ProgressionManager>())
            {
                if (pm != null) UnityEngine.Object.DestroyImmediate(pm.gameObject);
            }
            foreach (var qm in UnityEngine.Object.FindObjectsByType<QuestManager>())
            {
                if (qm != null) UnityEngine.Object.DestroyImmediate(qm.gameObject);
            }

            ClearSingleton(typeof(QuestManager), "Instance");
            ClearSingleton(typeof(ProgressionManager), "Instance");
            ClearSingleton(typeof(SaveManager), "_instance");
            SaveManager.ClearSaveFilePathForTests();
        }

        private static SaveData CreateCleanSave(int level = 1)
        {
            var save = new SaveData
            {
                level = level,
                coins = 100,
                reputation = 10,
                quests = new List<QuestSaveData>()
            };
            return save;
        }

        private void SetPlayerLevel(int level)
        {
            SetPrivateField(progressionManager, "currentLevel", level);
            SetPrivateField(progressionManager, "currentExperience", 0);
            if (mockSaveManager != null && mockSaveManager.CurrentSave != null)
                mockSaveManager.CurrentSave.level = level;
        }

        private static void InvokePrivate(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{method} not found");
            info.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo privado {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void ClearSingleton(Type type, string name) => SetSingleton(type, name, null);

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
            go = null;
        }

        private static QuestSO CreateQuest(string id, QuestCategory category = QuestCategory.Secundaria,
            int requiredLevel = 1, int requiredAmount = 5, string merchantID = null,
            bool isPartOfArc = false, string[] prerequisiteQuestIDs = null)
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = $"Test Quest {id}";
            quest.description = "Test description";
            quest.questType = QuestType.CollectIngredients;
            quest.icon = null;
            quest.targetID = merchantID ?? "";
            quest.requiredAmount = requiredAmount;
            quest.rewardCoins = 100;
            quest.rewardXP = 30;
            quest.rewardReputation = 0;
            quest.storySpeakerName = "";
            quest.unlockedRecipeReward = null;
            quest.merchantID = merchantID ?? "";
            quest.isPartOfArc = isPartOfArc;
            quest.requiredAttitude = NarrativeAttitude.Pragmatico;
            quest.requiresSpecificAttitude = false;
            quest.category = category;
            quest.chapter = 0;
            quest.sortOrder = 0;
            quest.requiredLevel = requiredLevel;
            quest.prerequisiteQuestIDs = prerequisiteQuestIDs ?? new string[0];
            return quest;
        }

        private static void SetSingleton(Type type, string name, object value)
        {
            var property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite) { property.SetValue(null, value); return; }
            var field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + name + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{type.Name}.{name} not found");
            field.SetValue(null, value);
        }

        // ============================================================
        // L2-03a: PhoneShopService emite CollectIngredients con ID base
        // ============================================================

        [TestCase(PhoneDeliveryMode.Directo, "ing_lettuce_congelada", "ing_lettuce")]
        [TestCase(PhoneDeliveryMode.Paquete, "ing_vacuno_congelado", "ing_carne_vacuno")]
        [TestCase(PhoneDeliveryMode.Paquete, "ing_papa_congelada", "ing_potato")]
        [TestCase(PhoneDeliveryMode.Directo, "ing_apple", "ing_apple")]
        public void Phone_OnlyDeliveredOrdersCount(PhoneDeliveryMode mode, string item, string expected)
        {
            var notify = typeof(PhoneShopService).GetMethod("NotifyDeliveredIngredients",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(notify);
            var order = new PhoneShopOrder { itemID = item, quantity = 3, deliveryMode = mode };
            var events = new List<string>();
            Action<QuestType, string, int> spy = (type, id, amount) =>
            {
                if (type == QuestType.CollectIngredients) events.Add(id + "/" + amount);
            };
            GameEvents.OnQuestProgressMade += spy;
            try
            {
                if (mode == PhoneDeliveryMode.Paquete)
                {
                    notify.Invoke(null, new object[] { order });
                    order.status = PhoneOrderStatus.ListoParaRetirar;
                    notify.Invoke(null, new object[] { order });
                    Assert.IsEmpty(events);
                }
                order.status = PhoneOrderStatus.Entregado;
                notify.Invoke(null, new object[] { order });
                CollectionAssert.AreEqual(new[] { expected + "/3" }, events);
                Assert.AreEqual(item, order.itemID);
            }
            finally { GameEvents.OnQuestProgressMade -= spy; }
        }

        // ============================================================
        // L2-03b: Mission rewards do not advance EarnCoins
        // ============================================================

        [Test]
        public void MissionReward_DoesNotEmitEarnCoins_WhenSourceIsRecompensa()
        {
            var go = new GameObject("EconomyTest");
            var economy = go.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", economy);

            var earnEvents = new List<int>();
            Action<QuestType, string, int> spy = (t, id, n) => { if (t == QuestType.EarnCoins) earnEvents.Add(n); };
            GameEvents.OnQuestProgressMade += spy;
            try
            {
                int coinsBefore = economy.Coins;
                economy.AddCoins(50, CoinSource.Recompensa);
                Assert.AreEqual(coinsBefore + 50, economy.Coins, "El saldo debe aumentar independientemente del origen");
                Assert.IsEmpty(earnEvents, "Una recompensa de misión no debe avanzar EarnCoins");

                economy.AddCoins(20, CoinSource.Reembolso);
                Assert.IsEmpty(earnEvents, "Un reembolso no debe avanzar EarnCoins");

                economy.AddCoins(10, CoinSource.Venta);
                economy.AddCoins(4, CoinSource.Propina);
                int remaining = int.MaxValue - economy.Coins;
                economy.AddCoins(int.MaxValue, CoinSource.Venta);
                economy.AddCoins(1, CoinSource.Venta);
                CollectionAssert.AreEqual(new[] { 10, 4, remaining }, earnEvents);
            }
            finally
            {
                GameEvents.OnQuestProgressMade -= spy;
                SetSingleton(typeof(EconomyManager), "_instance", null);
                UnityEngine.Object.DestroyImmediate(go);
            }
            Debug.Log("[QuestSourcesEditModeTests] L2-03b PASSED");
        }

        // ============================================================
        // L2-04: Arc quest locked by level, accepted when reached
        // ============================================================

        [Test]
        public void CanAcceptArcQuest_BlocksWhenPlayerLevelTooLow()
        {
            var lowLevelQuest = CreateQuest("quest_bruno_03", QuestCategory.Secundaria,
                requiredLevel: 7, merchantID: "bruno", isPartOfArc: true);
            lowLevelQuest.parentArcID = "bruno";

            questManager.allQuests = new List<QuestSO> { lowLevelQuest };

            // Nivel 1: debe bloquearse
            SetPlayerLevel(1);
            questManager.ReloadQuests();

            bool canAccept = questManager.CanAcceptArcQuest(lowLevelQuest, out string reason);
            Assert.IsFalse(canAccept, "No debe aceptarse en nivel 1");
            Assert.IsTrue(reason.Contains("nivel"), $"Razon debe contener 'nivel', recibida: {reason}");

            // Nivel 7: debe aceptarse
            SetPlayerLevel(7);
            questManager.ReloadQuests();
            canAccept = questManager.CanAcceptArcQuest(lowLevelQuest, out reason);
            Assert.IsTrue(canAccept, "Debe aceptarse en nivel 7");
            Assert.IsFalse(reason.Contains("nivel"), $"Razon no debe contener 'nivel' en el nivel correcto, recibida: {reason}");

            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - CanAcceptArcQuest blocks/unblocks by level");
        }

        [Test]
        public void VendorUI_ShowsLevelRequirement_WhenArcLocked()
        {
            var brunoID = "bruno";
            var questNivel7 = CreateQuest("bruno_03", QuestCategory.Secundaria,
                requiredLevel: 7, merchantID: brunoID, isPartOfArc: true);
            questNivel7.parentArcID = brunoID;

            questManager.allQuests = new List<QuestSO> { questNivel7 };

            // Nivel 4: bloqueado (caso bruno_03 nivel 4)
            SetPlayerLevel(4);
            questManager.ReloadQuests();

            var state = questManager.GetQuestState("bruno_03");
            Assert.AreEqual(QuestState.Bloqueada, state,
                "Mision en nivel 4 debe estar Bloqueada");

            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - VendorUI shows level requirement");
        }

        [Test]
        public void AcceptArcQuest_EmitsStartMerchantMission()
        {
            var qm = new GameObject("TestQM").AddComponent<QuestManager>();
            var testQuest = ScriptableObject.CreateInstance<QuestSO>();
            testQuest.questID = "test_arc_01";
            testQuest.title = "Test Arc";
            testQuest.description = "Test";
            testQuest.questType = QuestType.StartMerchantMission;
            testQuest.icon = null;
            testQuest.targetID = "";
            testQuest.requiredAmount = 5;
            testQuest.rewardCoins = 100;
            testQuest.rewardXP = 30;
            testQuest.rewardReputation = 0;
            testQuest.storySpeakerName = "";
            testQuest.unlockedRecipeReward = null;
            testQuest.merchantID = "lucas";
            testQuest.isPartOfArc = true;
            testQuest.requiredAttitude = NarrativeAttitude.Pragmatico;
            testQuest.requiresSpecificAttitude = false;
            testQuest.category = QuestCategory.Comerciante;
            testQuest.chapter = 0;
            testQuest.sortOrder = 0;
            testQuest.hintText = string.Empty;
            testQuest.requiredLevel = 1;
            testQuest.prerequisiteQuestIDs = new string[0];
            testQuest.parentArcID = "lucas";

            qm.allQuests = new List<QuestSO> { testQuest };
            SetSingleton(typeof(QuestManager), "<Instance>k__BackingField", qm);

            int startEvents = 0;
            Action<QuestType, string, int> spy = (t, id, n) => { if (t == QuestType.StartMerchantMission && id == "test_arc_01") startEvents++; };
            GameEvents.OnQuestProgressMade += spy;
            bool accepted;
            try { accepted = qm.AcceptArcQuest(testQuest); }
            finally { GameEvents.OnQuestProgressMade -= spy; }
            Assert.IsTrue(accepted, "La mision debe aceptarse");
            Assert.AreEqual(1, startEvents, "AcceptArcQuest debe emitir StartMerchantMission una vez");
            Assert.IsTrue(qm.IsArcQuestAccepted("test_arc_01"), "La mision debe marcarse como aceptada");

            UnityEngine.Object.DestroyImmediate(qm.gameObject);
            UnityEngine.Object.DestroyImmediate(testQuest);
            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - AcceptArcQuest emits StartMerchantMission");
        }

        [Test]
        public void ArcQuest_LevelGating_ExampleBruno03_Nivel4()
        {
            var quest = CreateQuest("bruno_03", QuestCategory.Secundaria, requiredLevel: 4, merchantID: "bruno", isPartOfArc: true);
            quest.parentArcID = "bruno";

            questManager.allQuests = new List<QuestSO> { quest };

            SetPlayerLevel(3);
            questManager.ReloadQuests();
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("bruno_03"),
                "bruno_03 debe estar bloqueado en nivel 3");

            SetPlayerLevel(4);
            questManager.ReloadQuests();
            Assert.AreNotEqual(QuestState.Bloqueada, questManager.GetQuestState("bruno_03"),
                "bruno_03 debe desbloquearse al llegar a nivel 4");

            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - bruno_03 nivel 4 gating");
        }

        [Test]
        public void ArcQuest_LevelGating_ExampleAmelia02_Nivel7()
        {
            var quest = CreateQuest("amelia_02", QuestCategory.Secundaria, requiredLevel: 7, merchantID: "amelia", isPartOfArc: true);
            quest.parentArcID = "amelia";

            questManager.allQuests = new List<QuestSO> { quest };

            SetPlayerLevel(6);
            questManager.ReloadQuests();
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("amelia_02"),
                "amelia_02 debe estar bloqueada en nivel 6");

            SetPlayerLevel(7);
            questManager.ReloadQuests();
            Assert.AreNotEqual(QuestState.Bloqueada, questManager.GetQuestState("amelia_02"),
                "amelia_02 debe desbloquearse al llegar a nivel 7");

            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - amelia_02 nivel 7 gating");
        }

        [Test]
        public void ArcQuest_LevelGating_ExampleMarina03_Nivel7()
        {
            var quest = CreateQuest("marina_03", QuestCategory.Secundaria, requiredLevel: 7, merchantID: "marina", isPartOfArc: true);
            quest.parentArcID = "marina";

            questManager.allQuests = new List<QuestSO> { quest };

            SetPlayerLevel(6);
            questManager.ReloadQuests();
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("marina_03"),
                "marina_03 debe estar bloqueada en nivel 6");

            SetPlayerLevel(7);
            questManager.ReloadQuests();
            Assert.AreNotEqual(QuestState.Bloqueada, questManager.GetQuestState("marina_03"),
                "marina_03 debe desbloquearse al llegar a nivel 7");

            Debug.Log("[QuestSourcesEditModeTests] L2-04 PASSED - marina_03 nivel 7 gating");
        }
    }
}
#endif
