#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_QA_PROGRESION_MISIONES")]
    public class ProgresionMisionesFlujoEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();
            var saveGo = new GameObject("MockSaveManager_FlujoQA");
            createdObjects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                experience = 0,
                coins = 1000,
                reputation = 10,
                gameDay = 1,
                currentDay = 1
            };
            SetField(typeof(SaveManager), "_instance", null, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            Cleanup();
        }

        [Test]
        public void Progression_LevelUp_FiresOnceAndUnlocksRecipes()
        {
            var prog = CreateProgressionManager();
            var rmGo = new GameObject("RecipeManager_FlujoQA");
            createdObjects.Add(rmGo);
            var rm = rmGo.AddComponent<RecipeManager>();
            SetField(typeof(RecipeManager), "_instance", null, rm);

            var r1 = CreateRecipe("qa_flujo_r1", "Plato N1", 1);
            var r2 = CreateRecipe("qa_flujo_r2", "Plato N2", 2);
            rm.allRecipes = new List<RecipeSO> { r1, r2 };
            InvokeMethod(rm, "Start");

            int levelUpEvents = 0;
            Action<int> onLevelUp = _ => levelUpEvents++;
            GameEvents.OnLevelUp += onLevelUp;
            try
            {
                prog.AddExperience(180);
            }
            finally
            {
                GameEvents.OnLevelUp -= onLevelUp;
            }

            Assert.AreEqual(2, prog.CurrentLevel);
            Assert.AreEqual(1, levelUpEvents);
            Assert.IsTrue(rm.IsRecipeUnlocked("qa_flujo_r2"));
        }

        [Test]
        public void LevelUpModal_AnchoredTopRight_AndDoesNotSelfCloseOnOpeningFrame()
        {
            var canvasGo = new GameObject("Canvas_FlujoQA", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(1920f, 1080f);

            var modalGo = new GameObject("LevelUpModal_FlujoQA", typeof(RectTransform), typeof(Image));
            createdObjects.Add(modalGo);
            modalGo.transform.SetParent(canvasGo.transform, false);

            var modal = modalGo.AddComponent<LevelUpModalUI>();
            modal.panelRoot = modalGo;
            modal.levelNumberText = CreateText("Level", modalGo.transform);
            modal.rewardText = CreateText("Reward", modalGo.transform);
            modal.descriptionText = CreateText("Desc", modalGo.transform);
            modal.ConfigureLayout();

            var rect = (RectTransform)modalGo.transform;
            Assert.AreEqual(Vector2.one, rect.anchorMin);
            Assert.AreEqual(Vector2.one, rect.anchorMax);
            Assert.AreEqual(Vector2.one, rect.pivot);

            modal.HandleLevelUp(2);
            Assert.IsTrue(modalGo.activeSelf);

            InvokeMethod(modal, "LateUpdate");
            Assert.IsTrue(modalGo.activeSelf, "No debe cerrarse en el mismo frame en que se abrió.");
            StringAssert.Contains("Desbloqueaste:", modal.descriptionText.text);
        }

        [Test]
        public void Quest_ClaimReward_GoldAndReputation_OnceOnly_AndPersistsOnReload()
        {
            var econ = CreateEconomyManager();
            var qm = CreateQuestManager();

            var q = CreateQuest("qa_flujo_q1", "Servir Clientes", QuestType.ServeCustomers, "", 2, 250, 15, 5);
            qm.allQuests = new List<QuestSO> { q };
            qm.ReloadQuestsFromSave();

            int startCoins = econ.Coins;
            int startRep = econ.Reputation;

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 2, "qa_origin_1");
            Assert.AreEqual(startCoins, econ.Coins, "No debe pagar antes de cobrar.");
            Assert.AreEqual(QuestState.ListaParaCobrar, qm.GetQuestState(q.questID));

            qm.CompleteQuest(q);
            Assert.AreEqual(startCoins + 250, econ.Coins);
            Assert.AreEqual(startRep + 5, econ.Reputation);
            Assert.AreEqual(QuestState.Completada, qm.GetQuestState(q.questID));

            // Segundo cobro no debe duplicar recompensas
            qm.CompleteQuest(q);
            Assert.AreEqual(startCoins + 250, econ.Coins);
            Assert.AreEqual(startRep + 5, econ.Reputation);

            // Recargar desde SaveData debe mantenerla Completada (no volver a En Curso)
            qm.ReloadQuestsFromSave();
            Assert.AreEqual(QuestState.Completada, qm.GetQuestState(q.questID));
        }

        [Test]
        public void PhoneMissions_TabsFilter_AndCityRemainsLocked()
        {
            CityAccessConfig.SetOverrideForTests(null);
            Assert.IsTrue(PhoneUIController.IsCityAccessLockedForPhone(), "La ciudad debe permanecer bloqueada por decisión del dueño.");

            var story = CreateQuest("story_flujo", "Historia", QuestType.ServeCustomers, "", 1, 100, 10, 1);
            story.category = QuestCategory.Historia;

            var merchant = CreateQuest("merc_flujo", "Comerciante", QuestType.CookDishes, "", 1, 100, 10, 1);
            merchant.category = QuestCategory.Comerciante;
            merchant.merchantID = "elena";

            var done = CreateQuest("done_flujo", "Hecha", QuestType.ServeCustomers, "", 1, 100, 10, 1);
            done.category = QuestCategory.Historia;

            var cityDaily = CreateQuest("daily_city_flujo", "Ciudad", QuestType.StartMerchantMission, "", 1, 50, 5, 1);
            cityDaily.category = QuestCategory.Diaria;

            var list = new List<ActiveQuest>
            {
                new ActiveQuest { questData = story, isAccepted = true, isCompleted = false },
                new ActiveQuest { questData = merchant, isAccepted = true, isCompleted = false, merchantID = "elena" },
                new ActiveQuest { questData = done, isAccepted = true, isCompleted = true },
                new ActiveQuest { questData = cityDaily, isAccepted = true, isCompleted = false }
            };

            var enCurso = PhoneUIController.FilterMissionsForTab(list, PhoneUIController.MissionTab.EnCurso);
            var completadas = PhoneUIController.FilterMissionsForTab(list, PhoneUIController.MissionTab.Completadas);
            var comerciantes = PhoneUIController.FilterMissionsForTab(list, PhoneUIController.MissionTab.Comerciantes);
            var diarias = PhoneUIController.FilterMissionsForTab(list, PhoneUIController.MissionTab.Diarias);

            Assert.AreEqual(1, enCurso.Count);
            Assert.AreEqual("story_flujo", enCurso[0].questData.questID);
            Assert.AreEqual(1, completadas.Count);
            Assert.AreEqual("done_flujo", completadas[0].questData.questID);
            Assert.AreEqual(1, comerciantes.Count);
            Assert.AreEqual("merc_flujo", comerciantes[0].questData.questID);
            Assert.AreEqual(0, diarias.Count, "Diarias de ciudad bloqueada deben quedar ocultas.");
        }

        [Test]
        public void DailyQuests_NewDay_ResetsProgressAndBonusFlag()
        {
            var econ = CreateEconomyManager();
            var pool = new List<QuestSO>();
            for (int i = 1; i <= 4; i++)
            {
                var d = CreateQuest($"daily_flujo_{i}", $"Diaria {i}", QuestType.ServeCustomers, "", 2, 50, 10, 1);
                d.category = QuestCategory.Diaria;
                pool.Add(d);
            }

            var qm = CreateQuestManager(beforeStart: mgr => mgr.allQuests = pool);
            mockSave.CurrentSave.dailyQuestsDay = 0;
            mockSave.CurrentSave.dailyQuestIDs.Clear();
            qm.EnsureDailyQuestsForDay(1, seedOverride: 42);

            var day1Dailies = qm.GetActiveDailyQuests();
            Assert.AreEqual(3, day1Dailies.Count);

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 2);
            foreach (var d in day1Dailies)
            {
                qm.CompleteQuest(d);
            }
            Assert.IsTrue(mockSave.CurrentSave.dailyBonusClaimedToday);
            Assert.AreEqual(1, mockSave.CurrentSave.dailyStreak);

            // Avanzar al día 2: debe limpiar completadas, reiniciar bandera y poner progreso en 0
            GameEvents.TriggerNewDay(2);

            Assert.IsFalse(mockSave.CurrentSave.dailyBonusClaimedToday);
            Assert.AreEqual(0, mockSave.CurrentSave.dailyCompletedQuestIDs.Count);
            var day2Dailies = qm.GetActiveDailyQuests();
            Assert.AreEqual(3, day2Dailies.Count);
            foreach (var d in day2Dailies)
            {
                Assert.IsFalse(d.isCompleted);
                Assert.AreEqual(0, d.currentProgress);
            }
            Assert.NotNull(econ);
        }

        [Test]
        public void RecipeMastery_StarsUpgrade_AndQuestSyncsRetroactively()
        {
            var masteryGo = new GameObject("RecipeMasteryManager_FlujoQA");
            createdObjects.Add(masteryGo);
            var mastery = masteryGo.AddComponent<RecipeMasteryManager>();
            SetProperty(typeof(RecipeMasteryManager), "Instance", null, mastery);

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(mastery.RecordSuccessfulServing("rec_completo_italiano", $"tok_{i}"));
            }
            Assert.AreEqual(1, mastery.GetStars("rec_completo_italiano"));

            var qm = CreateQuestManager();
            var starsQuest = CreateQuest("qa_stars_q", "Estrella Completo", QuestType.ReachRecipeStars, "rec_completo_italiano", 1, 100, 10, 1);
            qm.allQuests = new List<QuestSO> { starsQuest };
            qm.ReloadQuestsFromSave();

            Assert.AreEqual(QuestState.ListaParaCobrar, qm.GetQuestState(starsQuest.questID),
                "Una misión de estrellas activada después de alcanzar la estrella debe sincronizarse.");
        }

        [Test]
        public void QuestHUDTrackerUI_AnchoredTopRight_NoCentralModal()
        {
            var canvasGo = new GameObject("HUDCanvas_FlujoQA", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(1920f, 1080f);

            var trackerGo = new GameObject("QuestHUDTracker_FlujoQA", typeof(RectTransform));
            createdObjects.Add(trackerGo);
            trackerGo.transform.SetParent(canvasGo.transform, false);
            var tracker = trackerGo.AddComponent<QuestHUDTrackerUI>();
            tracker.EnsureLayout();

            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMin);
            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMax);
            Assert.AreEqual(Vector2.one, tracker.trackerCard.pivot);
            Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.anchorMin);
            Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.anchorMax);
            Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.pivot);
        }

        private ProgressionManager CreateProgressionManager()
        {
            var go = new GameObject("ProgressionManager_FlujoQA");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            InvokeMethod(prog, "Awake");
            InvokeMethod(prog, "Start");
            return prog;
        }

        private EconomyManager CreateEconomyManager()
        {
            var go = new GameObject("EconomyManager_FlujoQA");
            createdObjects.Add(go);
            var econ = go.AddComponent<EconomyManager>();
            SetField(typeof(EconomyManager), "_instance", null, econ);
            InvokeMethod(econ, "Start");
            return econ;
        }

        private QuestManager CreateQuestManager(Action<QuestManager> beforeStart = null)
        {
            var go = new GameObject("QuestManager_FlujoQA");
            createdObjects.Add(go);
            var qm = go.AddComponent<QuestManager>();
            InvokeMethod(qm, "Awake");
            beforeStart?.Invoke(qm);
            InvokeMethod(qm, "Start");
            return qm;
        }

        private RecipeSO CreateRecipe(string id, string name, int unlockLevel)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.unlockLevel = unlockLevel;
            r.discoveryMode = RecipeDiscoveryMode.Automatico;
            r.hiddenInV1 = false;
            createdAssets.Add(r);
            return r;
        }

        private QuestSO CreateQuest(string id, string title, QuestType type, string targetID, int required, int coins, int xp, int rep)
        {
            var q = ScriptableObject.CreateInstance<QuestSO>();
            q.questID = id;
            q.title = title;
            q.questType = type;
            q.targetID = targetID;
            q.requiredAmount = required;
            q.rewardCoins = coins;
            q.rewardXP = xp;
            q.rewardReputation = rep;
            q.requiredLevel = 1;
            q.category = QuestCategory.Historia;
            createdAssets.Add(q);
            return q;
        }

        private Text CreateText(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            createdObjects.Add(go);
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private void Cleanup()
        {
            CityAccessConfig.SetOverrideForTests(null);
            if (QuestManager.Instance != null) InvokeMethod(QuestManager.Instance, "OnDestroy");
            SetProperty(typeof(ProgressionManager), "Instance", null, null);
            SetProperty(typeof(QuestManager), "Instance", null, null);
            SetProperty(typeof(LevelUpModalUI), "Instance", null, null);
            SetProperty(typeof(QuestHUDTrackerUI), "Instance", null, null);
            SetProperty(typeof(RecipeMasteryManager), "Instance", null, null);
            SetField(typeof(EconomyManager), "_instance", null, null);
            SetField(typeof(RecipeManager), "_instance", null, null);
            SetField(typeof(SaveManager), "_instance", null, null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
        }

        private static void SetField(Type type, string name, object target, object value)
        {
            var f = type.GetField(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(target, value);
        }

        private static void SetProperty(Type type, string name, object target, object value)
        {
            var p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null) p.SetValue(target, value);
        }

        private static void InvokeMethod(object target, string name, params object[] args)
        {
            var m = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (m != null) m.Invoke(target, args);
        }
    }
}
#endif
