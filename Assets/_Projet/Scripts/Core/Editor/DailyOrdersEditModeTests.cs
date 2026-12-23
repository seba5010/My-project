#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Contrato de aceptación VDC-L3-01 (encargos diarios), complementando la
    /// suite heredada DailyQuestsEditModeTests:
    /// - mismo día de juego -> mismo sorteo;
    /// - días distintos -> sorteos distintos;
    /// - nunca sale una diaria que exija ciudad (CityAccessConfig bloqueada)
    ///   o huerto (exp_crops sin comprar);
    /// - la racha sube y el bono se paga una sola vez por día.
    /// Usa mock polimórfico R19 de SaveManager, sin tocar el save real.
    /// </summary>
    [Category("VDC_L3_DAILY_ORDERS")]
    public class DailyOrdersEditModeTests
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
        private GameObject economyObject;
        private GameObject questObject;
        private MockSaveManager mockSaveManager;
        private EconomyManager economyManager;
        private QuestManager questManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        private SaveManager previousSaveManager;
        private EconomyManager previousEconomyManager;
        private QuestManager previousQuestManager;

        [SetUp]
        public void SetUp()
        {
            previousSaveManager = GetStatic<SaveManager>(typeof(SaveManager), "_instance");
            previousEconomyManager = GetStatic<EconomyManager>(typeof(EconomyManager), "Instance");
            previousQuestManager = GetStatic<QuestManager>(typeof(QuestManager), "Instance");

            saveObject = new GameObject("L3_01_DailyOrders_MockSave");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave(level: 1, coins: 1000);
            SetStatic(typeof(SaveManager), "_instance", mockSaveManager);

            economyObject = new GameObject("L3_01_DailyOrders_Economy");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetStatic(typeof(EconomyManager), "Instance", economyManager);
            SetPrivateField(economyManager, "coins", 1000);

            questObject = new GameObject("L3_01_DailyOrders_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "Instance", questManager);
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
            DestroyImmediateSafe(ref saveObject);

            mockSaveManager = null;
            economyManager = null;

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdQuests[i]);
                }
            }
            createdQuests.Clear();

            SetStatic(typeof(QuestManager), "Instance", previousQuestManager);
            SetStatic(typeof(EconomyManager), "Instance", previousEconomyManager);
            SetStatic(typeof(SaveManager), "_instance", previousSaveManager);
        }

        // ------------------------------------------------------------------
        // 1. Determinismo por día
        // ------------------------------------------------------------------

        [Test]
        public void SameGameDay_ProducesTheSameDailyDraw()
        {
            List<QuestSO> pool = CreateDailyPool(includeCityBound: true, includeHarvest: true);
            int seed = QuestManager.ComputeDailySeed(7);

            List<QuestSO> first = QuestManager.SelectDailyQuests(pool, 6, seed, 3, true, true);
            List<QuestSO> second = QuestManager.SelectDailyQuests(pool, 6, seed, 3, true, true);

            Assert.AreEqual(3, first.Count, "Deben sortearse 3 encargos.");
            CollectionAssert.AreEqual(ToIDs(first), ToIDs(second),
                "El mismo día y la misma semilla deben dar exactamente el mismo sorteo.");

            var reversedPool = new List<QuestSO>(pool);
            reversedPool.Reverse();
            List<QuestSO> fromReversed = QuestManager.SelectDailyQuests(reversedPool, 6, seed, 3, true, true);
            CollectionAssert.AreEqual(ToIDs(first), ToIDs(fromReversed),
                "El sorteo no debe depender del orden en que se cargue el pool.");
        }

        [Test]
        public void DifferentGameDays_ChangeTheDailyDraw()
        {
            List<QuestSO> pool = CreateDailyPool(includeCityBound: true, includeHarvest: true);

            Assert.AreNotEqual(
                QuestManager.ComputeDailySeed(1),
                QuestManager.ComputeDailySeed(2),
                "La semilla determinística debe cambiar con el día de juego.");

            var outcomes = new HashSet<string>();
            for (int day = 1; day <= 20; day++)
            {
                List<QuestSO> draw = QuestManager.SelectDailyQuests(
                    pool, 6, QuestManager.ComputeDailySeed(day), 3, true, true);
                Assert.AreEqual(3, draw.Count);
                outcomes.Add(string.Join("|", ToIDs(draw)));
            }

            Assert.Greater(outcomes.Count, 1,
                "Días distintos deben producir combinaciones distintas de encargos.");
        }

        // ------------------------------------------------------------------
        // 2. Exclusiones por ciudad y huerto bloqueados
        // ------------------------------------------------------------------

        [Test]
        public void LockedCityOrGarden_NeverAppearsInDailyDraw()
        {
            List<QuestSO> pool = CreateDailyPool(includeCityBound: true, includeHarvest: true);

            QuestSO cityDaily = pool.Find(q => QuestManager.IsCityBoundDailyQuest(q));
            Assert.IsNotNull(cityDaily, "El pool de prueba debe contener una diaria de ciudad.");
            Assert.IsTrue(QuestManager.IsHarvestDailyQuest(
                pool.Find(q => q.questType == QuestType.HarvestCrops)),
                "La clasificación de cosecha debe reconocer las diarias de huerto.");

            bool sawHarvestWhenOpen = false;
            bool sawCityWhenOpen = false;

            for (int day = 1; day <= 60; day++)
            {
                int seed = QuestManager.ComputeDailySeed(day);

                List<QuestSO> locked = QuestManager.SelectDailyQuests(
                    pool, 10, seed, 3, cropsExpansionUnlocked: false, cityAccessAllowed: false);
                Assert.AreEqual(3, locked.Count, "Aun con bloqueos debe haber 3 encargos elegibles.");
                foreach (QuestSO quest in locked)
                {
                    Assert.IsFalse(QuestManager.IsHarvestDailyQuest(quest),
                        "Sin exp_crops no debe salir una diaria de cosecha: " + quest.questID);
                    Assert.IsFalse(QuestManager.IsCityBoundDailyQuest(quest),
                        "Con la ciudad bloqueada no debe salir una diaria de ciudad: " + quest.questID);
                }

                List<QuestSO> open = QuestManager.SelectDailyQuests(
                    pool, 10, seed, 3, cropsExpansionUnlocked: true, cityAccessAllowed: true);
                foreach (QuestSO quest in open)
                {
                    if (QuestManager.IsHarvestDailyQuest(quest)) sawHarvestWhenOpen = true;
                    if (QuestManager.IsCityBoundDailyQuest(quest)) sawCityWhenOpen = true;
                }
            }

            Assert.IsTrue(sawHarvestWhenOpen,
                "Con el huerto abierto el sorteo debe poder incluir diarias de cosecha.");
            Assert.IsTrue(sawCityWhenOpen,
                "Con la ciudad abierta el sorteo debe poder incluir la diaria de ciudad.");
        }

        // ------------------------------------------------------------------
        // 3. Racha y bono único
        // ------------------------------------------------------------------

        [Test]
        public void StreakIncreases_AndBonusIsPaidOnlyOncePerDay()
        {
            questManager.allQuests = CreateDailyPool(includeCityBound: false, includeHarvest: false);

            int awards = 0;
            int lastBonus = -1;
            Action<int, int> onBonus = (streak, bonus) =>
            {
                awards++;
                lastBonus = bonus;
            };
            QuestManager.OnDailyStreakBonusAwarded += onBonus;

            try
            {
                // Día 1: completar las 3 -> racha 1, bono 2000.
                IReadOnlyList<QuestSO> day1 = questManager.EnsureDailyQuestsForDay(1, seedOverride: 111);
                Assert.AreEqual(3, day1.Count);

                int coinsBeforeDay1 = economyManager.Coins;
                int rewardsDay1 = CompleteAllDailies(day1);

                Assert.AreEqual(1, questManager.DailyStreak, "Completar 3/3 debe dejar la racha en 1.");
                Assert.IsTrue(questManager.DailyBonusClaimedToday);
                Assert.AreEqual(1, awards, "El bono debe anunciarse una vez.");
                Assert.AreEqual(2000, lastBonus);
                Assert.AreEqual(coinsBeforeDay1 + rewardsDay1 + 2000, economyManager.Coins,
                    "Debe acreditarse el bono de 2000 además de las recompensas.");

                // Reintentos del mismo día: no hay re-sorteo ni segundo pago.
                int coinsAfterBonus = economyManager.Coins;
                CompleteAllDailies(day1);
                InvokePrivate(questManager, "TryAdvanceDailyStreak", day1[0]);
                IReadOnlyList<QuestSO> sameDay = questManager.EnsureDailyQuestsForDay(1, seedOverride: 999);

                CollectionAssert.AreEqual(ToIDs(day1), ToIDs(sameDay),
                    "El mismo día debe conservar los encargos ya sorteados.");
                Assert.AreEqual(1, awards, "El bono se paga una sola vez por día.");
                Assert.AreEqual(coinsAfterBonus, economyManager.Coins, "No debe pagarse un segundo bono.");
                Assert.AreEqual(1, questManager.DailyStreak);

                // Día 2 consecutivo: la racha sube a 2 y el bono (4000) se paga una vez.
                IReadOnlyList<QuestSO> day2 = questManager.EnsureDailyQuestsForDay(2, seedOverride: 222);
                Assert.AreEqual(3, day2.Count);
                int coinsBeforeDay2 = economyManager.Coins;
                int rewardsDay2 = CompleteAllDailies(day2);

                Assert.AreEqual(2, questManager.DailyStreak, "Un día consecutivo debe subir la racha.");
                Assert.AreEqual(2, awards, "El bono del día 2 debe anunciarse una vez.");
                Assert.AreEqual(4000, lastBonus);
                Assert.AreEqual(coinsBeforeDay2 + rewardsDay2 + 4000, economyManager.Coins);
            }
            finally
            {
                QuestManager.OnDailyStreakBonusAwarded -= onBonus;
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private int CompleteAllDailies(IReadOnlyList<QuestSO> dailyQuests)
        {
            int rewardSum = 0;
            for (int i = 0; i < dailyQuests.Count; i++)
            {
                QuestSO quest = dailyQuests[i];
                ActiveQuest active = questManager.activeQuests.Find(a => a != null && a.questData == quest);
                Assert.IsNotNull(active, "La diaria " + quest.questID + " debe estar activa.");
                active.currentProgress = Mathf.Max(1, quest.requiredAmount);
                questManager.CompleteQuest(active);
                rewardSum += quest.rewardCoins;
            }
            return rewardSum;
        }

        private List<QuestSO> CreateDailyPool(bool includeCityBound, bool includeHarvest)
        {
            var pool = new List<QuestSO>
            {
                CreateQuest("daily_01_serve_3", QuestType.ServeCustomers, 1),
                CreateQuest("daily_02_earn_5000", QuestType.EarnCoins, 1),
                CreateQuest("daily_03_cook_completo", QuestType.CookDishes, 1, "rec_completo_italiano"),
                CreateQuest("daily_04_cook_pan_amasado", QuestType.CookDishes, 1, "rec_pan_amasado"),
                CreateQuest("daily_06_cook_ensalada", QuestType.CookDishes, 1, "rec_ensalada_chilena"),
                CreateQuest("daily_07_serve_6", QuestType.ServeCustomers, 2),
                CreateQuest("daily_08_cook_sopaipillas", QuestType.CookDishes, 2, "rec_sopaipillas"),
                CreateQuest("daily_10_cook_ave_palta", QuestType.CookDishes, 3, "rec_ave_palta"),
                CreateQuest("daily_11_earn_15000", QuestType.EarnCoins, 4),
                CreateQuest("daily_12_serve_10", QuestType.ServeCustomers, 5)
            };

            if (includeHarvest)
            {
                pool.Add(CreateQuest("daily_05_harvest_tomate", QuestType.HarvestCrops, 1, "crop_tomate"));
                pool.Add(CreateQuest("daily_09_harvest_any", QuestType.HarvestCrops, 2));
            }

            if (includeCityBound)
            {
                pool.Add(CreateQuest("daily_city_merchant", QuestType.ImproveMerchantRelationship, 1, "elena"));
            }

            return pool;
        }

        private QuestSO CreateQuest(string id, QuestType type, int requiredLevel, string targetID = "")
        {
            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = id;
            quest.category = QuestCategory.Diaria;
            quest.questType = type;
            quest.targetID = targetID;
            quest.requiredLevel = requiredLevel;
            quest.requiredAmount = 2;
            quest.rewardCoins = 100;
            quest.rewardXP = 20;
            createdQuests.Add(quest);
            return quest;
        }

        private static List<string> ToIDs(IReadOnlyList<QuestSO> quests)
        {
            var ids = new List<string>();
            for (int i = 0; i < quests.Count; i++)
            {
                ids.Add(quests[i].questID);
            }
            return ids;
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

        private static T GetStatic<T>(Type type, string memberName) where T : class
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(null) as T;
            FieldInfo field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStatic(Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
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
