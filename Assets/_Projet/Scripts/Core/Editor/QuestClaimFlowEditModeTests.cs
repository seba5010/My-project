#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_MISIONES_COBRO")]
    public class QuestClaimFlowEditModeTests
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

        private GameObject saveGO;
        private GameObject economyGO;
        private GameObject progressionGO;
        private GameObject questGO;
        private MockSaveManager save;
        private EconomyManager economy;
        private ProgressionManager progression;
        private QuestManager questMgr;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();
        private CityAccessConfig cityConfig;
        private object prevEconomyInstance;

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("QA_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 5, gameDay = 1, currentDay = 1, coins = 0, experience = 0, reputation = 0 };
            save.CurrentSave.NormalizeCollections();
            SetStaticField(typeof(SaveManager), "_instance", save);

            economyGO = new GameObject("QA_Economy");
            economy = economyGO.AddComponent<EconomyManager>();
            prevEconomyInstance = GetStaticField(typeof(EconomyManager), "Instance");
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", economy);

            progressionGO = new GameObject("QA_Progression");
            progression = progressionGO.AddComponent<ProgressionManager>();
            SetPrivateField(progression, "currentLevel", 5);
            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", progression);

            questGO = new GameObject("QA_QuestManager");
            questMgr = questGO.AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            questMgr.merchantRelationships = new Dictionary<string, int>();
            questMgr.merchantStoryChapters = new Dictionary<string, int>();
            SetStaticPropertyOrField(typeof(QuestManager), "Instance", questMgr);

            cityConfig = ScriptableObject.CreateInstance<CityAccessConfig>();
            cityConfig.mode = CityAccessMode.Bloqueada; // la partida de prueba está en nivel 5
            CityAccessConfig.SetOverrideForTests(cityConfig);
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            if (cityConfig != null) Object.DestroyImmediate(cityConfig);
            cityConfig = null;

            SetStaticPropertyOrField(typeof(QuestManager), "Instance", null);
            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", null);
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", prevEconomyInstance);
            SetStaticField(typeof(SaveManager), "_instance", null);

            DestroyImmediateSafe(ref questGO);
            DestroyImmediateSafe(ref progressionGO);
            DestroyImmediateSafe(ref economyGO);
            DestroyImmediateSafe(ref saveGO);

            for (int i = 0; i < createdQuests.Count; i++)
                if (createdQuests[i] != null) Object.DestroyImmediate(createdQuests[i]);
            createdQuests.Clear();
            save = null;
            economy = null;
            progression = null;
            questMgr = null;
        }

        [Test]
        public void CompleteQuest_DoubleCall_GrantsRewardOnlyOnce()
        {
            QuestSO quest = CreateQuest("q_reward_once", QuestType.ServeCustomers, "", 2, 1500, 40, 3);
            var active = AddActive(quest, progress: 2, completed: false);
            int coinsBefore = economy.Coins;
            int xpBefore = save.CurrentSave.experience;
            int repBefore = economy.Reputation;

            questMgr.CompleteQuest(active);
            questMgr.CompleteQuest(active);
            questMgr.CompleteQuest(quest);

            Assert.IsTrue(active.isCompleted);
            Assert.AreEqual(coinsBefore + 1500, economy.Coins, "El oro de recompensa debe cobrarse una sola vez.");
            Assert.AreEqual(xpBefore + 40, save.CurrentSave.experience, "La XP debe sumarse una sola vez.");
            Assert.AreEqual(repBefore + 3, save.CurrentSave.reputation, "La reputación debe sumarse una sola vez.");
        }

        [Test]
        public void ReadyToClaimQuest_SurvivesSaveAndReload()
        {
            QuestSO quest = CreateQuest("q_ready_reload", QuestType.ServeCustomers, "", 3, 1000, 20, 1);
            questMgr.allQuests = new List<QuestSO> { quest };

            save.CurrentSave.quests.Add(new QuestSaveData
            {
                questID = quest.questID,
                currentProgress = 3,
                isCompleted = false,
                isAccepted = true
            });

            questMgr.ReloadQuestsFromSave();

            ActiveQuest loaded = questMgr.activeQuests.Find(q => q.questData == quest);
            Assert.IsNotNull(loaded, "La misión lista para cobrar debe restaurarse.");
            Assert.IsFalse(loaded.isCompleted);
            Assert.IsTrue(questMgr.IsReadyToClaim(loaded));
            Assert.AreEqual(QuestState.ListaParaCobrar, questMgr.GetQuestState(quest.questID));
        }

        [Test]
        public void DuplicateQuestProgressEvent_SameOrigin_DoesNotDoubleCount()
        {
            QuestSO quest = CreateQuest("q_no_double", QuestType.ServeCustomers, "", 5, 500, 10, 0);
            var active = AddActive(quest, progress: 0, completed: false);

            var handler = questMgr.GetType().GetMethod("HandleQuestProgressWithOrigin", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handler, "QuestManager debe exponer HandleQuestProgressWithOrigin para deduplicar por origen.");

            handler.Invoke(questMgr, new object[] { QuestType.ServeCustomers, "", 1, "customer:same_origin" });
            handler.Invoke(questMgr, new object[] { QuestType.ServeCustomers, "", 1, "customer:same_origin" });

            Assert.AreEqual(1, active.currentProgress, "Un evento duplicado desde el mismo origen no debe contar dos veces.");
        }

        [Test]
        public void SameFrameFourServices_CountFour_AndDuplicateCustomerOrigin_CountsOne()
        {
            QuestSO questGroup = CreateQuest("q_group_four", QuestType.ServeCustomers, "", 10, 500, 10, 0);
            var activeGroup = AddActive(questGroup, progress: 0, completed: false);

            var handler = questMgr.GetType().GetMethod("HandleQuestProgressWithOrigin", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(handler, "QuestManager debe exponer HandleQuestProgressWithOrigin para deduplicar por origen.");

            // 4 servicios distintos en el mismo frame (p. ej. grupo de 4 comensales pagando a la vez) suman 4.
            for (int i = 0; i < 4; i++)
            {
                handler.Invoke(questMgr, new object[] { QuestType.ServeCustomers, "", 1, $"customer:party_member_{i}" });
            }
            Assert.AreEqual(4, activeGroup.currentProgress, "4 servicios distintos en el mismo frame deben sumar 4.");

            // El mismo evento emitido dos veces por el mismo cliente suma solo 1 adicional (5 en total).
            handler.Invoke(questMgr, new object[] { QuestType.ServeCustomers, "", 1, "customer:dup_client" });
            handler.Invoke(questMgr, new object[] { QuestType.ServeCustomers, "", 1, "customer:dup_client" });
            Assert.AreEqual(5, activeGroup.currentProgress, "Un mismo evento emitido dos veces por el mismo cliente debe sumar 1.");
        }

        [Test]
        public void RecipeQuest_RequiresRecipeUnlockLevel_NotOnlyQuestLevel()
        {
            QuestSO quest = CreateQuest("q_recipe_level", QuestType.CookDishes, "rec_late", 1, 100, 10, 0);
            quest.requiredLevel = 1;
            RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/rec_empanada_pino");
            if (recipe == null)
            {
                Assert.Pass("No se encontró receta Resources para validar unlockLevel en este entorno.");
                return;
            }

            quest.targetID = recipe.recipeID;
            quest.requiredLevel = 1;
            questMgr.allQuests = new List<QuestSO> { quest };
            questMgr.activeQuests = new List<ActiveQuest>();

            SetPlayerLevel(Mathf.Max(1, recipe.unlockLevel - 1));
            questMgr.ReloadQuestsFromSave();
            ActiveQuest active = questMgr.activeQuests.Find(q => q.questData == quest);
            if (recipe.unlockLevel <= 1)
            {
                Assert.Pass("La receta de referencia no exige nivel > 1 en este entorno.");
                return;
            }
            Assert.IsNull(active, "No debe activarse una misión de receta si el jugador no alcanza el unlockLevel de la receta.");
        }

        [Test]
        public void CityBoundDailyQuest_WhenCityLocked_IsNotCountedAsPending()
        {
            cityConfig.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(cityConfig);

            QuestSO daily = CreateQuest("daily_city_map", QuestType.StartMerchantMission, "npc_x", 1, 100, 10, 0);
            daily.category = QuestCategory.Diaria;
            var active = AddActive(daily, progress: 0, completed: false);

            int pending = PhoneUIController.GetPendingDailyMissionsCount(questMgr);
            var filtered = PhoneUIController.FilterMissionsForTab(questMgr.activeQuests, PhoneUIController.MissionTab.Diarias);

            Assert.AreEqual(0, pending, "Una diaria de mapa/ciudad bloqueada no debe contar como pendiente imposible.");
            Assert.IsFalse(filtered.Contains(active), "Una diaria de mapa/ciudad bloqueada no debe aparecer en la lista pendiente.");
        }

        [Test]
        public void ClaimableMissionCount_IgnoresCityBoundDaily_WhenCityLocked()
        {
            cityConfig.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(cityConfig);

            QuestSO daily = CreateQuest("daily_city_ready", QuestType.StartMerchantMission, "npc_x", 1, 100, 10, 0);
            daily.category = QuestCategory.Diaria;
            AddActive(daily, progress: 1, completed: false);

            int claimable = PhoneUIController.GetClaimableMissionsCount(questMgr);
            Assert.AreEqual(0, claimable);
        }

        private ActiveQuest AddActive(QuestSO quest, int progress, bool completed)
        {
            var aq = new ActiveQuest
            {
                questData = quest,
                currentProgress = progress,
                isCompleted = completed,
                isAccepted = true,
                merchantID = quest.merchantID,
                relationshipChange = quest.relationshipChange
            };
            questMgr.activeQuests.Add(aq);
            return aq;
        }

        private QuestSO CreateQuest(string id, QuestType type, string target, int required, int coins, int xp, int rep)
        {
            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = id;
            quest.description = id;
            quest.questType = type;
            quest.targetID = target;
            quest.requiredAmount = required;
            quest.rewardCoins = coins;
            quest.rewardXP = xp;
            quest.rewardReputation = rep;
            quest.requiredLevel = 1;
            createdQuests.Add(quest);
            return quest;
        }

        private void SetPlayerLevel(int level)
        {
            save.CurrentSave.level = level;
            SetPrivateField(progression, "currentLevel", level);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static object GetStaticField(System.Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) : null;
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (backing != null) backing.SetValue(null, value);
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                go = null;
            }
        }
    }
}
#endif
