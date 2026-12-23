#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("MisionesN15")]
    public class MisionesN15FixEditModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        EditModeStaticScope scope;
        GameObject root;
        QuestManager quests;
        TutorialManager tutorial;
        PhoneUIController phone;
        SaveData save;
        CityAccessConfig city;

        T Install<T>() where T : Component
        {
            T component = root.AddComponent<T>();
            EditModeStaticScope.InstanceField(typeof(T)).SetValue(null, component);
            return component;
        }

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(SaveManager), typeof(QuestManager), typeof(TutorialManager),
                typeof(ProgressionManager), typeof(ExpansionManager), typeof(EconomyManager), typeof(RecipeManager),
                typeof(DialogueManager), typeof(PlayerController), typeof(QuestHUDTrackerUI));
            scope.IsolateEvents(typeof(QuestManager));
            scope.IsolateEvents(typeof(EconomyManager));
            root = new GameObject("MisionesN15");
            var memory = root.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, memory);
            save = memory.CurrentSave;
            save.NormalizeCollections();
            save.level = 2;
            quests = Install<QuestManager>();
            tutorial = Install<TutorialManager>();
            tutorial.isTutorialActive = false;
            Install<EconomyManager>();
            Install<RecipeManager>();
            Install<DialogueManager>();
            city = ScriptableObject.CreateInstance<CityAccessConfig>();
            CityAccessConfig.SetOverrideForTests(city);
            phone = root.AddComponent<PhoneUIController>();
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                CityAccessConfig.ClearOverrideForTests();
                if (phone != null) typeof(PhoneUIController).GetMethod("OnDestroy", Private).Invoke(phone, null);
                Object.DestroyImmediate(city);
                Object.DestroyImmediate(root);
            }
        }

        QuestSO Add(string id)
        {
            var quest = Resources.Load<QuestSO>("Quests/" + id);
            Assert.IsNotNull(quest, id);
            quests.allQuests.Add(quest);
            return quest;
        }

        void Completed(string id)
        {
            Add(id);
            save.quests.Add(new QuestSaveData { questID = id, isCompleted = true });
        }

        List<QuestSO> Offers() => (List<QuestSO>)typeof(PhoneUIController)
            .GetMethod("CollectMerchantArcOffers", Private).Invoke(phone, null);

        Transform Find(string name)
        {
            var screen = (RectTransform)typeof(PhoneUIController).GetField("screenContent", Private).GetValue(phone);
            return screen.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        }

        [Test]
        public void Secundaria_FijarCobrarYLiberarCupo()
        {
            var story = Add("story_01_abrir");
            var legacy = Add("quest_serve_burgers");
            quests.ReloadQuests();
            var active = quests.activeQuests.Single(q => q.questData == legacy);
            Assert.IsTrue(quests.SetPinnedQuest(legacy.questID));
            Assert.AreSame(active, QuestHUDTrackerUI.SelectPrimaryActiveQuest(quests));
            quests.SetPinnedQuest("");
            Assert.AreSame(story, QuestHUDTrackerUI.SelectPrimaryActiveQuest(quests).questData);
            active.currentProgress = legacy.requiredAmount;
            Assert.AreSame(active, QuestHUDTrackerUI.SelectPrimaryActiveQuest(quests));
            phone.SelectMissionTab(PhoneUIController.MissionTab.Historia);
            var card = Find("QuestCard_" + legacy.questID);
            Assert.IsNotNull(card);
            Add("quest_amelia_kitchen");
            Add("quest_earn_coins");
            Add("quest_bake_pizzas");
            typeof(QuestManager).GetMethod("FillAvailableQuestSlots", Private).Invoke(quests, new object[] { 2 });
            var queued = quests.GetQueuedQuests().Single();
            int before = EconomyManager.Instance.Coins;
            card.GetComponentsInChildren<Button>(true).Single(b => b.name == "PillBtn_Cobrar").onClick.Invoke();
            quests.CompleteQuest(active);
            Assert.AreEqual(before + legacy.rewardCoins, EconomyManager.Instance.Coins);
            Assert.IsTrue(active.isCompleted);
            Assert.AreEqual(QuestState.Activa, quests.GetQuestState(queued.questID));
            CollectionAssert.DoesNotContain(PhoneUIController.FilterMissionsForTab(quests.activeQuests,
                PhoneUIController.MissionTab.Historia), active);
            CollectionAssert.Contains(PhoneUIController.FilterMissionsForTab(quests.activeQuests,
                PhoneUIController.MissionTab.Hechas), active);
        }

        [Test]
        public void Actitud_CambiaDesdeTarjetaYPermiteAceptar()
        {
            Completed("quest_elena_01");
            Completed("quest_elena_02");
            var last = Add("quest_elena_03");
            quests.ReloadQuests();
            Assert.IsFalse(quests.AcceptArcQuest(last));
            CollectionAssert.Contains(Offers(), last);
            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            var row = Find("AttitudeButtons");
            Assert.IsNotNull(row);
            Assert.AreEqual(3, row.childCount);
            row.Find("PillBtn_Curioso").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(NarrativeAttitude.Curioso, quests.playerAttitude);
            Assert.AreEqual(quests.playerAttitude, save.playerAttitude);
            Assert.IsNull(Find("AttitudeButtons"));
            Find("PillBtn_Aceptar").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(quests.IsArcQuestAccepted(last.questID));
        }

        [Test]
        public void Tutorial_OcultaOfertasYRechazaAceptacionDirecta()
        {
            tutorial.isTutorialActive = true;
            save.tutorialCompleted = false;
            save.tutorialStep = 0;
            var first = Add("HistoriasRestaurante/quest_hist_02");
            var locked = Add("HistoriasRestaurante/quest_hist_01");
            Assert.IsEmpty(Offers());
            Assert.IsFalse(quests.CheckArcOffer(locked, out _, out int level));
            Assert.AreEqual(0, level);
            Assert.IsFalse(quests.AcceptArcQuest(first));
            save.tutorialCompleted = true;
            CollectionAssert.AreEquivalent(new[] { first, locked }, Offers());
            Assert.IsTrue(quests.AcceptArcQuest(first));
            Assert.IsFalse(quests.AcceptArcQuest(locked));
        }

        [Test]
        public void Historias_NivelDeRecetaYVistaPrevia()
        {
            var all = Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante");
            Assert.AreEqual(20, all.Length);
            quests.allQuests.AddRange(all);
            var offers = Offers();
            foreach (var quest in all)
            {
                var recipe = Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
                Assert.IsNotNull(recipe, quest.questID);
                Assert.AreEqual(recipe.unlockLevel, quest.requiredLevel, quest.questID);
                CollectionAssert.Contains(offers, quest);
                bool available = quests.CheckArcOffer(quest, out _, out int level);
                Assert.AreEqual(save.level >= recipe.unlockLevel, available, quest.questID);
                Assert.AreEqual(available ? 0 : recipe.unlockLevel, level, quest.questID);
            }
        }

        [Test]
        public void Textos_IndicanCanalEquipoYObjetivoRetroactivo()
        {
            foreach (var id in new[] { "story_03_elena", "story_05_tomas", "story_07_bruno",
                "story_08_sofia", "story_10_lucas" })
            {
                var story = Add(id);
                StringAssert.Contains("Acepta el encargo", story.description);
                StringAssert.Contains("Misiones del teléfono", story.description);
                Assert.AreEqual(story.description, QuestManager.GetObjectiveText(story, true));
            }
            StringAssert.Contains("hervidor en Construir", Add("quest_tomas_02").hintText);
            StringAssert.Contains("Deja instalado 1 mesón", Add("quest_lucas_02").description);
        }

        [Test]
        public void GuardadoAntiguo_RecuperaReputacionTrasCobrarHuerta()
        {
            save.level = 3;
            Completed("story_03_elena");
            Completed("story_05_tomas");
            var huerta = Add("story_04_huerta");
            var rep = Add("story_06_reputacion");
            save.quests.Add(new QuestSaveData { questID = rep.questID, isAccepted = true, currentProgress = 7 });
            quests.ReloadQuests();
            Assert.AreEqual(QuestState.Bloqueada, quests.GetQuestState(rep.questID));
            Assert.AreSame(huerta, quests.GetNextObjective());
            StringAssert.Contains("HUERTO", QuestManager.GetObjectiveText(huerta, true));
            typeof(QuestManager).GetMethod("SyncToSave", Private).Invoke(quests, null);
            save.unlockedExpansions.Add("exp_crops");
            quests.ReloadQuests();
            quests.activeQuests.Single(q => q.questData == huerta).currentProgress = huerta.requiredAmount;
            quests.CompleteQuest(huerta);
            Assert.AreEqual(7, quests.activeQuests.Single(q => q.questData == rep).currentProgress);
        }
    }
}
#endif
