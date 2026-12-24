#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para Encargos Diarios (VDC-L3-01):
    /// - Sorteo determinístico con semilla y filtrado por nivel del jugador.
    /// - Conteo de diarias aparte del tope 1 Historia + 3 otras de QuestManager.
    /// - Racha consecutiva al completar las 3 diarias, bono 2000 * racha con tope 20000 y reinicio al omitir un día.
    /// - Migración segura de un SaveData antiguo sin campos diarios.
    /// Usa mock polimórfico R19 de SaveManager y directorio temporal aislado para el test de migración.
    /// </summary>
    [Category("VDC_L3_DAILY_QUESTS")]
    public class DailyQuestsEditModeTests
    {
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
        private GameObject economyObject;
        private GameObject questObject;
        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private EconomyManager economyManager;
        private QuestManager questManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        private SaveManager previousSaveManager;
        private ProgressionManager previousProgressionManager;
        private EconomyManager previousEconomyManager;
        private QuestManager previousQuestManager;

        [SetUp]
        public void SetUp()
        {
            previousSaveManager = GetSingleton<SaveManager>(typeof(SaveManager), "_instance");
            previousProgressionManager = GetSingleton<ProgressionManager>(typeof(ProgressionManager), "Instance");
            previousEconomyManager = GetSingleton<EconomyManager>(typeof(EconomyManager), "Instance");
            previousQuestManager = GetSingleton<QuestManager>(typeof(QuestManager), "Instance");

            saveObject = new GameObject("L3_01_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave(level: 1, coins: 1000);
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            progressionObject = new GameObject("L3_01_ProgressionManager");
            progressionManager = progressionObject.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);
            SetPlayerLevel(1);

            economyObject = new GameObject("L3_01_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "Instance", economyManager);
            SetPrivateField(economyManager, "coins", 1000);

            questObject = new GameObject("L3_01_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref economyObject);
            DestroyImmediateSafe(ref progressionObject);
            DestroyImmediateSafe(ref saveObject);

            mockSaveManager = null;
            progressionManager = null;
            economyManager = null;

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdQuests[i]);
                }
            }
            createdQuests.Clear();

            SetSingleton(typeof(QuestManager), "Instance", previousQuestManager);
            SetSingleton(typeof(EconomyManager), "Instance", previousEconomyManager);
            SetSingleton(typeof(ProgressionManager), "Instance", previousProgressionManager);
            SetSingleton(typeof(SaveManager), "_instance", previousSaveManager);
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void SelectDailyQuests_WithSameSeed_IsDeterministic_AndRespectsPlayerLevel()
        {
            var pool = CreateDailyPool12();

            const int seed = 20261215;
            var firstDraw = QuestManager.SelectDailyQuests(pool, playerLevel: 1, seed: seed);
            var secondDraw = QuestManager.SelectDailyQuests(pool, playerLevel: 1, seed: seed);

            Assert.AreEqual(3, firstDraw.Count, "Debe sortear exactamente 3 misiones diarias.");
            Assert.AreEqual(3, secondDraw.Count);

            var uniqueIDs = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(firstDraw[i].questID, secondDraw[i].questID,
                    "Misma semilla debe producir exactamente el mismo orden y selección.");
                Assert.LessOrEqual(firstDraw[i].requiredLevel, 1,
                    "En nivel 1 no debe sortear misiones con requiredLevel > 1.");
                Assert.IsTrue(uniqueIDs.Add(firstDraw[i].questID),
                    "No debe haber misiones duplicadas en el sorteo diario.");
            }

            // Determinismo independiente del orden de entrada del pool.
            var reversedPool = new List<QuestSO>(pool);
            reversedPool.Reverse();
            var reversedDraw = QuestManager.SelectDailyQuests(reversedPool, playerLevel: 1, seed: seed);
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(firstDraw[i].questID, reversedDraw[i].questID,
                    "El sorteo determinístico no debe depender del orden de carga del pool.");
            }

            // En nivel 5 las 12 misiones son elegibles y al variar la semilla deben aparecer misiones de nivel > 1.
            bool sawHigherLevel = false;
            for (int day = 1; day <= 20; day++)
            {
                var drawLvl5 = QuestManager.SelectDailyQuests(pool, playerLevel: 5, seed: QuestManager.ComputeDailySeed(day));
                Assert.AreEqual(3, drawLvl5.Count);
                foreach (var q in drawLvl5)
                {
                    if (q.requiredLevel > 1) sawHigherLevel = true;
                }
            }
            Assert.IsTrue(sawHigherLevel, "En nivel 5 el sorteo debe incluir misiones del pool de niveles 2-5.");
        }

        [Test]
        public void DailyQuests_CountSeparatelyFromOnePlusThreeCap()
        {
            var all = new List<QuestSO>
            {
                CreateQuest("story_01", QuestCategory.Historia, chapter: 1, sortOrder: 1),
                CreateQuest("story_02", QuestCategory.Historia, chapter: 1, sortOrder: 2),
                CreateQuest("sec_01", QuestCategory.Secundaria, chapter: 1, sortOrder: 1),
                CreateQuest("sec_02", QuestCategory.Secundaria, chapter: 1, sortOrder: 2),
                CreateQuest("sec_03", QuestCategory.Secundaria, chapter: 1, sortOrder: 3),
                CreateQuest("sec_04", QuestCategory.Secundaria, chapter: 1, sortOrder: 4)
            };
            all.AddRange(CreateDailyPool12());

            questManager.allQuests = all;
            questManager.ReloadQuests();
            var rolled = questManager.EnsureDailyQuestsForDay(1, seedOverride: 777);

            Assert.AreEqual(3, rolled.Count, "Deben sortearse 3 encargos diarios.");
            Assert.AreEqual(7, questManager.activeQuests.Count,
                "Deben coexistir 1 Historia + 3 Secundarias + 3 Diarias = 7 activas.");

            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("story_02"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_01"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_02"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_03"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("sec_04"));

            var queued = questManager.GetQueuedQuests();
            foreach (var q in queued)
            {
                Assert.AreNotEqual(QuestCategory.Diaria, QuestManager.GetEffectiveCategory(q),
                    "Las diarias no sorteadas no deben entrar a la cola secuencial de 1+3.");
            }
        }

        [Test]
        public void DailyStreak_IncrementsOnConsecutiveDays_AwardsCappedGoldBonus_AndResetsOnMissedDay()
        {
            questManager.allQuests = CreateDailyPool12();

            int lastEventStreak = -1;
            int lastEventBonus = -1;
            Action<int, int> onBonus = (streak, bonus) =>
            {
                lastEventStreak = streak;
                lastEventBonus = bonus;
            };
            QuestManager.OnDailyStreakBonusAwarded += onBonus;

            try
            {
                // Día 1: completar las 3 diarias -> racha 1, bono = 2000
                int coinsBeforeDay1 = economyManager.Coins;
                var day1Quests = questManager.EnsureDailyQuestsForDay(1, seedOverride: 101);
                Assert.AreEqual(3, day1Quests.Count);
                int questRewardSum1 = CompleteAllDailyQuests(day1Quests);

                Assert.AreEqual(1, questManager.DailyStreak, "Completar 3/3 en día 1 debe dejar racha en 1.");
                Assert.IsTrue(questManager.DailyBonusClaimedToday);
                Assert.AreEqual(1, lastEventStreak);
                Assert.AreEqual(2000, lastEventBonus, "Bono de racha 1 debe ser 2000.");
                Assert.AreEqual(coinsBeforeDay1 + questRewardSum1 + 2000, economyManager.Coins,
                    "EconomyManager debe acreditar las recompensas + 2000 de bono de racha.");

                // Re-entrar el mismo día 1 no vuelve a sortear ni cobra doble bono
                var sameDay = questManager.EnsureDailyQuestsForDay(1, seedOverride: 999);
                Assert.AreEqual(3, sameDay.Count);
                Assert.AreEqual(day1Quests[0].questID, sameDay[0].questID);
                Assert.AreEqual(1, questManager.DailyStreak);

                // Día 2 consecutivo: completar las 3 -> racha 2, bono = 4000
                int coinsBeforeDay2 = economyManager.Coins;
                var day2Quests = questManager.EnsureDailyQuestsForDay(2, seedOverride: 202);
                int questRewardSum2 = CompleteAllDailyQuests(day2Quests);

                Assert.AreEqual(2, questManager.DailyStreak, "Día consecutivo debe incrementar la racha a 2.");
                Assert.AreEqual(2, lastEventStreak);
                Assert.AreEqual(4000, lastEventBonus, "Bono de racha 2 debe ser 4000.");
                Assert.AreEqual(coinsBeforeDay2 + questRewardSum2 + 4000, economyManager.Coins);

                // Tope de 20000: simular racha previa de 10 en día 10 y completar día 11 -> racha 11, bono topado en 20000
                mockSaveManager.CurrentSave.dailyStreak = 10;
                mockSaveManager.CurrentSave.lastDailyStreakDay = 10;
                mockSaveManager.CurrentSave.dailyQuestsDay = 10;
                int coinsBeforeDay11 = economyManager.Coins;
                var day11Quests = questManager.EnsureDailyQuestsForDay(11, seedOverride: 1111);
                int questRewardSum11 = CompleteAllDailyQuests(day11Quests);

                Assert.AreEqual(11, questManager.DailyStreak);
                Assert.AreEqual(11, lastEventStreak);
                Assert.AreEqual(20000, lastEventBonus, "El bono de racha debe tener tope máximo de 20000.");
                Assert.AreEqual(coinsBeforeDay11 + questRewardSum11 + 20000, economyManager.Coins);
                Assert.AreEqual(20000, QuestManager.CalculateDailyStreakBonus(10));
                Assert.AreEqual(20000, QuestManager.CalculateDailyStreakBonus(25));

                // Omitir día 12 y saltar al día 13 -> la racha debe reiniciarse a 0
                var day13Quests = questManager.EnsureDailyQuestsForDay(13, seedOverride: 1313);
                Assert.AreEqual(0, questManager.DailyStreak, "Saltar un día sin completar las 3 debe reiniciar la racha a 0.");
                Assert.IsFalse(questManager.DailyBonusClaimedToday);

                // Completar las 3 del día 13 reinicia la racha en 1 (bono 2000)
                CompleteAllDailyQuests(day13Quests);
                Assert.AreEqual(1, questManager.DailyStreak);
                Assert.AreEqual(2000, lastEventBonus);
            }
            finally
            {
                QuestManager.OnDailyStreakBonusAwarded -= onBonus;
            }
        }

        [Test]
        public void LegacySaveWithoutDailyFields_LoadsAndMigratesSafelyWithoutError()
        {
            // JSON de una partida antigua que no contiene ningún campo daily*
            const string legacyJson = "{\"saveVersion\":12,\"economyPriceVersion\":1,\"coins\":999,\"level\":2,\"gameDay\":4,\"worldClockInitialized\":true,\"hasStartedGame\":true}";

            // 1) Deserialización directa + NormalizeCollections
            SaveData direct = JsonUtility.FromJson<SaveData>(legacyJson);
            Assert.IsNotNull(direct);
            direct.NormalizeCollections();

            Assert.AreEqual(999, direct.coins);
            Assert.AreEqual(2, direct.level);
            Assert.AreEqual(0, direct.dailyQuestsDay);
            Assert.IsNotNull(direct.dailyQuestIDs);
            Assert.AreEqual(0, direct.dailyQuestIDs.Count);
            Assert.IsNotNull(direct.dailyCompletedQuestIDs);
            Assert.AreEqual(0, direct.dailyCompletedQuestIDs.Count);
            Assert.AreEqual(0, direct.dailyStreak);
            Assert.AreEqual(0, direct.lastDailyStreakDay);
            Assert.IsFalse(direct.dailyBonusClaimedToday);

            // 2) Carga real a través de SaveManager en directorio temporal aislado (sin tocar el save real)
            string tempDir = Path.Combine(Path.GetTempPath(), "VDC_DailyMigrationTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            GameObject realSaveGo = null;
            try
            {
                string tempSavePath = Path.Combine(tempDir, "villadelchef_save.json");
                File.WriteAllText(tempSavePath, legacyJson);
                SaveManager.SetSaveFilePathForTests(tempSavePath);

                realSaveGo = new GameObject("L3_01_RealSaveManagerForMigration");
                realSaveGo.SetActive(false);
                var realSaveManager = realSaveGo.AddComponent<SaveManager>();
                SetPrivateField(realSaveManager, "saveFilePath", tempSavePath);

                Assert.DoesNotThrow(() => realSaveManager.LoadOrCreateData(),
                    "Un save antiguo sin campos diarios debe cargarse y migrarse sin lanzar excepciones.");

                SaveData loaded = realSaveManager.CurrentSave;
                Assert.IsNotNull(loaded);
                Assert.AreEqual(999, loaded.coins, "Debe preservar el oro del save antiguo.");
                Assert.AreEqual(2, loaded.level, "Debe preservar el nivel del save antiguo.");
                Assert.AreEqual(0, loaded.dailyQuestsDay);
                Assert.IsNotNull(loaded.dailyQuestIDs);
                Assert.AreEqual(0, loaded.dailyQuestIDs.Count);
                Assert.IsNotNull(loaded.dailyCompletedQuestIDs);
                Assert.AreEqual(0, loaded.dailyCompletedQuestIDs.Count);
                Assert.AreEqual(0, loaded.dailyStreak);
                Assert.AreEqual(0, loaded.lastDailyStreakDay);
                Assert.IsFalse(loaded.dailyBonusClaimedToday);
            }
            finally
            {
                SaveManager.ClearSaveFilePathForTests();
                if (realSaveGo != null) UnityEngine.Object.DestroyImmediate(realSaveGo);
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private int CompleteAllDailyQuests(IReadOnlyList<QuestSO> dailyQuests)
        {
            int rewardSum = 0;
            for (int i = 0; i < dailyQuests.Count; i++)
            {
                var qSO = dailyQuests[i];
                var aq = questManager.activeQuests.Find(a => a != null && a.questData == qSO);
                Assert.IsNotNull(aq, $"La misión diaria {qSO.questID} debe estar en activeQuests.");
                aq.currentProgress = Mathf.Max(1, qSO.requiredAmount);
                questManager.CompleteQuest(aq);
                rewardSum += qSO.rewardCoins;
            }
            return rewardSum;
        }

        private List<QuestSO> CreateDailyPool12()
        {
            return new List<QuestSO>
            {
                CreateQuest("daily_01_serve_3", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.ServeCustomers, requiredAmount: 3, rewardCoins: 100),
                CreateQuest("daily_02_earn_5000", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.EarnCoins, requiredAmount: 5000, rewardCoins: 100),
                CreateQuest("daily_03_cook_completo", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.CookDishes, targetID: "rec_completo_italiano", requiredAmount: 2, rewardCoins: 120),
                CreateQuest("daily_04_cook_pan", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.CookDishes, targetID: "rec_pan_amasado", requiredAmount: 2, rewardCoins: 120),
                CreateQuest("daily_05_harvest_tomate", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.HarvestCrops, targetID: "crop_tomate", requiredAmount: 3, rewardCoins: 110),
                CreateQuest("daily_06_cook_ensalada", QuestCategory.Diaria, requiredLevel: 1, questType: QuestType.CookDishes, targetID: "rec_ensalada_chilena", requiredAmount: 2, rewardCoins: 120),
                CreateQuest("daily_07_serve_6", QuestCategory.Diaria, requiredLevel: 2, questType: QuestType.ServeCustomers, requiredAmount: 6, rewardCoins: 150),
                CreateQuest("daily_08_cook_sopaipillas", QuestCategory.Diaria, requiredLevel: 2, questType: QuestType.CookDishes, targetID: "rec_sopaipillas", requiredAmount: 3, rewardCoins: 160),
                CreateQuest("daily_09_harvest_any", QuestCategory.Diaria, requiredLevel: 2, questType: QuestType.HarvestCrops, requiredAmount: 4, rewardCoins: 140),
                CreateQuest("daily_10_cook_ave_palta", QuestCategory.Diaria, requiredLevel: 3, questType: QuestType.CookDishes, targetID: "rec_ave_palta", requiredAmount: 2, rewardCoins: 180),
                CreateQuest("daily_11_earn_15000", QuestCategory.Diaria, requiredLevel: 4, questType: QuestType.EarnCoins, requiredAmount: 15000, rewardCoins: 200),
                CreateQuest("daily_12_serve_10", QuestCategory.Diaria, requiredLevel: 5, questType: QuestType.ServeCustomers, requiredAmount: 10, rewardCoins: 250)
            };
        }

        private QuestSO CreateQuest(
            string id,
            QuestCategory category,
            int requiredLevel = 1,
            int chapter = 0,
            int sortOrder = 0,
            QuestType questType = QuestType.ServeCustomers,
            string targetID = "",
            int requiredAmount = 3,
            int rewardCoins = 100)
        {
            var q = ScriptableObject.CreateInstance<QuestSO>();
            q.questID = id;
            q.title = id;
            q.category = category;
            q.requiredLevel = requiredLevel;
            q.chapter = chapter;
            q.sortOrder = sortOrder;
            q.questType = questType;
            q.targetID = targetID;
            q.requiredAmount = requiredAmount;
            q.rewardCoins = rewardCoins;
            q.rewardXP = 20;
            createdQuests.Add(q);
            return q;
        }

        private static SaveData CreateCleanSave(int level, int coins)
        {
            var data = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                economyPriceVersion = 1,
                level = level,
                coins = coins,
                gameDay = 1,
                currentDay = 1
            };
            data.NormalizeCollections();
            return data;
        }

        private void SetPlayerLevel(int level)
        {
            if (mockSaveManager != null && mockSaveManager.CurrentSave != null)
            {
                mockSaveManager.CurrentSave.level = level;
            }
            if (progressionManager != null)
            {
                SetPrivateProperty(progressionManager, "CurrentLevel", level);
            }
        }

        private static T GetSingleton<T>(Type type, string memberName) where T : class
        {
            var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(null) as T;
            var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null)
            {
                prop.SetValue(null, value);
                return;
            }
            var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró propiedad ni campo '{memberName}' en {type.Name}.");
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }

        private static void SetPrivateProperty(object target, string propName, object value)
        {
            var prop = target.GetType().GetProperty(propName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) prop.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null) method.Invoke(target, args);
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
                go = null;
            }
        }
    }
}
#endif
