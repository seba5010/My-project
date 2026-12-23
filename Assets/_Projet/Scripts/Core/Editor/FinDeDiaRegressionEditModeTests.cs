#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_FIN_DE_DIA_REGRESSION")]
    public class FinDeDiaRegressionEditModeTests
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
        private GameObject questObject;
        private QuestManager questManager;
        private GameObject romObject;
        private RestaurantOperatingManager rom;
        private GameObject shiftSummaryObject;
        private ShiftSummaryService shiftSummaryService;
        private readonly List<ScriptableObject> createdScriptableObjects = new List<ScriptableObject>();

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveObject = new GameObject("FinDeDia_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
        }

        [TearDown]
        public void TearDown()
        {
            DestroyImmediateSafe(shiftSummaryService);
            DestroyImmediateSafe(shiftSummaryObject);
            shiftSummaryService = null;
            shiftSummaryObject = null;

            DestroyImmediateSafe(rom);
            DestroyImmediateSafe(romObject);
            rom = null;
            romObject = null;

            DestroyImmediateSafe(questManager);
            DestroyImmediateSafe(questObject);
            questManager = null;
            questObject = null;

            for (int i = 0; i < createdScriptableObjects.Count; i++)
            {
                ScriptableObject so = createdScriptableObjects[i];
                if (so != null) UnityEngine.Object.DestroyImmediate(so);
            }
            createdScriptableObjects.Clear();

            DestroyImmediateSafe(mockSaveManager);
            DestroyImmediateSafe(saveObject);
            mockSaveManager = null;
            saveObject = null;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void EnsureDailyQuestsForDay_SameDayEmptyIds_RegeneratesWithoutClearingCompletionOrBonus()
        {
            questManager = CreateQuestManagerWithDailyPool(3);
            SaveData save = mockSaveManager.CurrentSave;
            save.dailyQuestsDay = 5;
            save.dailyQuestIDs = new List<string>();
            save.dailyCompletedQuestIDs = new List<string> { "daily_a" };
            save.dailyBonusClaimedToday = true;
            save.dailyStreak = 4;
            save.lastDailyStreakDay = 5;
            save.level = 1;

            IReadOnlyList<QuestSO> selected = questManager.EnsureDailyQuestsForDay(5, 12345);

            Assert.IsNotNull(selected);
            Assert.AreEqual(3, selected.Count);
            Assert.AreEqual(5, save.dailyQuestsDay);
            Assert.AreEqual(3, save.dailyQuestIDs.Count);
            CollectionAssert.AreEquivalent(new List<string> { "daily_a" }, save.dailyCompletedQuestIDs);
            Assert.IsTrue(save.dailyBonusClaimedToday, "El bono del mismo día no debe poder volver a cobrarse.");
            Assert.AreEqual(4, save.dailyStreak, "La racha no debe reiniciarse por un estado inconsistente del mismo día.");
            Assert.AreEqual(5, save.lastDailyStreakDay);
        }

        [TestCase(5, 4)]
        [TestCase(6, 0)]
        public void EnsureDailyQuestsForDay_EmptyIds_RecoversOnlyMatchingSameDayProgress(int day, int expected)
        {
            questManager = CreateQuestManagerWithDailyPool(3);
            questManager.allQuests[1].requiredAmount = 6;
            SaveData save = mockSaveManager.CurrentSave;
            save.level = 1;
            save.dailyQuestsDay = 5;
            save.dailyQuestIDs = new List<string>();
            save.quests = new List<QuestSaveData>
            {
                new QuestSaveData { questID = "daily_b", currentProgress = 4 }
            };

            questManager.ReloadQuests();
            questManager.EnsureDailyQuestsForDay(day, 77);

            var active = questManager.GetActiveDailyQuests();
            Assert.AreEqual(expected, active.Find(q => q.questData.questID == "daily_b").currentProgress);
            Assert.AreEqual(0, active.Find(q => q.questData.questID == "daily_a").currentProgress);
            Assert.AreEqual(expected, save.quests.Find(q => q.questID == "daily_b").currentProgress);
        }

        [Test]
        public void EnsureDailyQuestsForDay_SameDayEmptyIds_DoesNotCreateDuplicateDailyActiveQuests()
        {
            questManager = CreateQuestManagerWithDailyPool(3);
            SaveData save = mockSaveManager.CurrentSave;
            save.dailyQuestsDay = 2;
            save.dailyQuestIDs = new List<string>();
            save.dailyCompletedQuestIDs = new List<string>();
            save.dailyBonusClaimedToday = false;
            save.level = 1;

            IReadOnlyList<QuestSO> first = questManager.EnsureDailyQuestsForDay(2, 77);
            Assert.AreEqual(3, first.Count);
            Assert.AreEqual(3, questManager.GetActiveDailyQuests().Count);

            save.dailyQuestIDs.Clear();
            IReadOnlyList<QuestSO> regenerated = questManager.EnsureDailyQuestsForDay(2, 77);

            Assert.AreEqual(3, regenerated.Count);
            Assert.AreEqual(3, save.dailyQuestIDs.Count);
            Assert.AreEqual(3, questManager.GetActiveDailyQuests().Count, "La regeneración del mismo día no debe duplicar diarias activas.");
        }

        [TestCase(6, 5)]
        [TestCase(0, 6)]
        public void ReloadQuestsFromSave_WithoutNewDay_UsesSavedDayOnce(int gameDay, int currentDay)
        {
            questManager = CreateQuestManagerWithDailyPool(3);
            SaveData save = mockSaveManager.CurrentSave;
            save.gameDay = gameDay;
            save.currentDay = currentDay;
            save.dailyQuestsDay = 5;
            save.dailyQuestIDs = new List<string> { "daily_a" };
            save.dailyCompletedQuestIDs = new List<string> { "daily_a" };
            save.dailyBonusClaimedToday = true;

            questManager.ReloadQuestsFromSave();

            Assert.AreEqual(6, save.dailyQuestsDay);
            Assert.AreEqual(3, questManager.GetActiveDailyQuests().Count);
            Assert.IsEmpty(save.dailyCompletedQuestIDs);
            Assert.IsFalse(save.dailyBonusClaimedToday);

            var ids = new List<string>(save.dailyQuestIDs);
            save.dailyBonusClaimedToday = true;
            questManager.ReloadQuestsFromSave();
            CollectionAssert.AreEqual(ids, save.dailyQuestIDs);
            Assert.IsTrue(save.dailyBonusClaimedToday);
        }

        [Test]
        public void EnsureDailyQuestsForDay_NewDay_ClearsCompletionAndBonus()
        {
            questManager = CreateQuestManagerWithDailyPool(3);
            SaveData save = mockSaveManager.CurrentSave;
            save.dailyQuestsDay = 5;
            save.dailyQuestIDs = new List<string> { "daily_a", "daily_b", "daily_c" };
            save.dailyCompletedQuestIDs = new List<string> { "daily_a", "daily_b", "daily_c" };
            save.dailyBonusClaimedToday = true;
            save.dailyStreak = 3;
            save.lastDailyStreakDay = 5;
            save.level = 1;

            IReadOnlyList<QuestSO> selected = questManager.EnsureDailyQuestsForDay(6, 99);

            Assert.AreEqual(3, selected.Count);
            Assert.AreEqual(6, save.dailyQuestsDay);
            Assert.AreEqual(0, save.dailyCompletedQuestIDs.Count, "Un día nuevo debe reiniciar el progreso diario.");
            Assert.IsFalse(save.dailyBonusClaimedToday, "Un día nuevo debe permitir cobrar el bono de ese nuevo día.");
        }

        [Test]
        public void ReevaluateOperatingState_ClosedWithoutCustomers_StaysClosedAndDoesNotThrow()
        {
            romObject = new GameObject("FinDeDia_ROM");
            rom = romObject.AddComponent<RestaurantOperatingManager>();

            rom.ReevaluateOperatingState();

            Assert.AreEqual(RestaurantOperatingState.Closed, rom.State);
            Assert.IsFalse(rom.IsOpen);
        }

        [Test]
        public void Start_ClosedSaveWithPendingWaitingDiners_StartsInClosingWithoutPublishingClosed()
        {
            SaveData save = mockSaveManager.CurrentSave;
            save.restaurantOpen = false;
            save.waitingDiners = new List<WaitingDinerSaveEntry>
            {
                new WaitingDinerSaveEntry()
            };

            romObject = new GameObject("FinDeDia_ROM_PendingDiners");
            rom = romObject.AddComponent<RestaurantOperatingManager>();

            List<RestaurantOperatingState> phases = new List<RestaurantOperatingState>();
            rom.OnOperatingPhaseChanged += phases.Add;

            MethodInfo startMethod = typeof(RestaurantOperatingManager).GetMethod(
                "Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod, "No se encontró RestaurantOperatingManager.Start");
            startMethod.Invoke(rom, null);

            Assert.AreEqual(RestaurantOperatingState.Closing, rom.State, "Debe arrancar en Closing para esperar la restauración de comensales.");
            Assert.IsFalse(rom.IsOpen, "La admisión debe seguir cerrada.");
            CollectionAssert.DoesNotContain(phases, RestaurantOperatingState.Closed,
                "No debe publicar Closed antes de que CustomerManager restaure las mesas.");
            CollectionAssert.Contains(phases, RestaurantOperatingState.Closing,
                "Debe publicar Closing para que la UI/servicios esperen el cierre real.");
        }

        [Test]
        public void Start_ClosedSaveWithPendingWaitingDiners_DoesNotCompleteCloseBeforeRestoreSignal()
        {
            SaveData save = mockSaveManager.CurrentSave;
            save.restaurantOpen = false;
            save.waitingDiners = new List<WaitingDinerSaveEntry>
            {
                new WaitingDinerSaveEntry()
            };

            romObject = new GameObject("FinDeDia_ROM_PendingDiners_Guard");
            rom = romObject.AddComponent<RestaurantOperatingManager>();

            List<RestaurantOperatingState> phases = new List<RestaurantOperatingState>();
            rom.OnOperatingPhaseChanged += phases.Add;

            MethodInfo startMethod = typeof(RestaurantOperatingManager).GetMethod(
                "Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod, "No se encontró RestaurantOperatingManager.Start");
            startMethod.Invoke(rom, null);

            Assert.AreEqual(RestaurantOperatingState.Closing, rom.State);
            Assert.IsTrue(rom.IsAwaitingWaitingDinersRestore, "Debe marcar restauración pendiente al arrancar con waitingDiners.");

            // Simula LateUpdate/CompleteCloseIfEmpty antes de que RestoreWaitingDiners restaure clientes.
            rom.CloseRestaurant();

            Assert.AreEqual(RestaurantOperatingState.Closing, rom.State,
                "No debe completar el cierre mientras la restauración de waitingDiners sigue pendiente.");
            Assert.IsFalse(rom.IsOpen);
            CollectionAssert.DoesNotContain(phases, RestaurantOperatingState.Closed,
                "No debe publicar Closed antes de la señal de fin de restauración.");

            // Simula fin de restauración sin comensales válidos restaurados.
            rom.ReevaluateOperatingState();

            Assert.IsFalse(rom.IsAwaitingWaitingDinersRestore, "La señal de reevaluación debe limpiar la guarda.");
            Assert.AreEqual(RestaurantOperatingState.Closed, rom.State,
                "Tras la restauración, si no hay clientes activos debe completar el cierre.");
            CollectionAssert.Contains(phases, RestaurantOperatingState.Closed);
        }

        [Test]
        public void Start_ClosedSaveWithPendingWaitingDiners_TimeoutAllowsCloseAsSafetyNet()
        {
            SaveData save = mockSaveManager.CurrentSave;
            save.restaurantOpen = false;
            save.waitingDiners = new List<WaitingDinerSaveEntry>
            {
                new WaitingDinerSaveEntry()
            };

            romObject = new GameObject("FinDeDia_ROM_PendingDiners_Timeout");
            rom = romObject.AddComponent<RestaurantOperatingManager>();

            MethodInfo startMethod = typeof(RestaurantOperatingManager).GetMethod(
                "Start", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod, "No se encontró RestaurantOperatingManager.Start");
            startMethod.Invoke(rom, null);

            Assert.AreEqual(RestaurantOperatingState.Closing, rom.State);
            Assert.IsTrue(rom.IsAwaitingWaitingDinersRestore);

            // Fuerza vencimiento del timeout de seguridad.
            FieldInfo sinceField = typeof(RestaurantOperatingManager).GetField(
                "awaitingWaitingDinersRestoreSince", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(sinceField, "No se encontró awaitingWaitingDinersRestoreSince");
            sinceField.SetValue(rom, Time.realtimeSinceStartup - (RestaurantOperatingManager.WaitingDinersRestoreTimeoutSeconds + 1f));

            rom.CloseRestaurant();

            Assert.AreEqual(RestaurantOperatingState.Closed, rom.State,
                "El timeout de seguridad debe evitar quedar en Closing para siempre si la restauración falla.");
            Assert.IsFalse(rom.IsAwaitingWaitingDinersRestore);
        }

        [Test]
        public void ShiftSummary_BeginShiftWhileOpen_KeepsCurrentShiftData()
        {
            shiftSummaryObject = new GameObject("FinDeDia_ShiftSummary");
            shiftSummaryService = shiftSummaryObject.AddComponent<ShiftSummaryService>();

            shiftSummaryService.BeginShift(10f);
            OrderBoardService.OrderOutcome outcome = new OrderBoardService.OrderOutcome
            {
                outcomeId = "late-outcome",
                recipeId = "rec_test",
                served = true,
                waitSeconds = 12f,
                wasPartyOrder = false
            };
            shiftSummaryService.RecordOutcome(outcome);
            shiftSummaryService.BeginShift(20f);
            ShiftSummary summary = shiftSummaryService.CloseShift(30f);

            Assert.IsNotNull(summary);
            Assert.AreEqual(1, summary.servedOrders);
            Assert.AreEqual(10f, summary.openedAt);
            Assert.AreEqual(30f, summary.closedAt);
        }

        private QuestManager CreateQuestManagerWithDailyPool(int count)
        {
            questObject = new GameObject("FinDeDia_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();

            for (int i = 0; i < count; i++)
            {
                QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
                quest.questID = "daily_" + (char)('a' + i);
                quest.title = "Daily " + (char)('A' + i);
                quest.category = QuestCategory.Diaria;
                quest.questType = QuestType.CookDishes;
                quest.requiredAmount = 1;
                quest.requiredLevel = 1;
                quest.isPartOfArc = false;
                quest.merchantID = string.Empty;
                questManager.allQuests.Add(quest);
                createdScriptableObjects.Add(quest);
            }

            return questManager;
        }

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }
    }
}
#endif
