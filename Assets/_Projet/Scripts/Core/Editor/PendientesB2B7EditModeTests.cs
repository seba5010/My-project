#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class PendientesB2B7EditModeTests
    {
        private EditModeStaticScope scope;
        private GameObject host;
        private KitchenTestSaveManager save;
        private QuestSO later;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(SaveManager), typeof(QuestManager), typeof(DeliveryCounter),
                typeof(RecipeMasteryManager), typeof(RecipeManager), typeof(GridManager),
                typeof(PreservationManager), typeof(VillaDelChef.Progression.ProgressionManager),
                typeof(VillaDelChef.UI.FloatingTextManager));
            scope.IsolateEvents(typeof(QuestManager));
            scope.Isolate(CookingStation.allActiveStations);
            scope.IsolateActors();
            host = new GameObject("PendientesB2B7");
            host.SetActive(false);
            save = host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, save);
            AddManager<RecipeManager>();
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                Object.DestroyImmediate(host);
                if (later != null) Object.DestroyImmediate(later);
            }
        }

        private T AddManager<T>() where T : Component
        {
            var manager = host.AddComponent<T>();
            EditModeStaticScope.InstanceField(typeof(T)).SetValue(null, manager);
            return manager;
        }

        private CookingStation NewStation()
        {
            var station = host.AddComponent<CookingStation>();
            CookingStation.allActiveStations.Add(station);
            return station;
        }

        private void LoadJson(string json)
        {
            save.CurrentSave = (SaveData)typeof(SaveManager)
                .GetMethod("ReadSave", BindingFlags.Static | BindingFlags.NonPublic)
                .Invoke(null, new object[] { json });
        }

        private static void Deliver(QuestManager manager, DishInstance dish)
        {
            typeof(QuestManager).GetMethod("HandleDishDelivered", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(manager, new object[] { dish, null });
        }

        [TestCase(true, PreparedDishState.Fresh)]
        [TestCase(false, PreparedDishState.Reheated)]
        public void Estacion_ConservaEdadYEntregaUnaVezSoloALaMisionOriginal(bool stationFirst, PreparedDishState state)
        {
            var quest = Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_01");
            var first = AddManager<QuestManager>();
            first.allQuests.Add(quest);
            save.CurrentSave.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            first.ReloadQuestsFromSave();
            var station = NewStation();
            station.currentRecipe = Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
            station.totalCookTime = 20;
            typeof(CookingStation).GetMethod("OnCookingFinished", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(station, null);
            station.readyElapsed = 4;
            int reheats = state == PreparedDishState.Reheated ? 1 : 0;
            station.finishedDish.RestoreThermalState(state, 0.83f, reheats, 1700000000L);
            CookingStation.PopulateAllStationsSaveData(save.CurrentSave);
            CookingStation.allActiveStations.Clear();

            later = Object.Instantiate(quest);
            later.questID = "otra_mision_b2";
            save.CurrentSave.quests.Add(new QuestSaveData { questID = later.questID, isAccepted = true });
            LoadJson(JsonUtility.ToJson(save.CurrentSave));
            var current = AddManager<QuestManager>();
            current.allQuests.Add(quest);
            current.allQuests.Add(later);
            var restored = NewStation();
            if (!stationFirst) current.ReloadQuestsFromSave();
            restored.RestoreStationState(save.CurrentSave);
            Assert.AreEqual(StationState.DishReady, restored.currentState);
            Assert.AreEqual(4f, restored.readyElapsed);
            var dish = restored.finishedDish;
            Assert.AreNotSame(station.finishedDish, dish);
            Assert.AreEqual(state, dish.preservationState);
            Assert.AreEqual(1700000000L, dish.stateChangedTimestampSeconds);
            Assert.AreEqual(0.83f, dish.heatLevel, 0.001f);
            Assert.AreEqual(reheats, dish.reheatCount);

            // Guardar incluso antes de cargar las misiones debe conservar el vínculo.
            CookingStation.PopulateAllStationsSaveData(save.CurrentSave);
            CollectionAssert.AreEqual(new[] { quest.questID }, save.CurrentSave.activeCookingStations[0].readyDish.linkedQuestIDs);
            current.ReloadQuestsFromSave();
            var active = current.activeQuests.Find(q => q.questData == quest);
            Assert.AreEqual(0, active.currentProgress);
            var actor = host.AddComponent<KitchenActor>();
            Assert.IsTrue(restored.ReservePickup(actor));
            var taken = restored.TakeFinishedDish(actor);
            if (taken != null) taken.transform.SetParent(host.transform);
            Assert.AreSame(dish, taken);
            Deliver(current, taken);
            Assert.AreEqual(1, active.currentProgress);
            Assert.AreEqual(0, current.activeQuests.Find(q => q.questData == later).currentProgress);
            active.currentProgress = 0;
            Deliver(current, taken);
            Assert.AreEqual(0, active.currentProgress);
        }

        [Test]
        public void Estacion_GuardadoAntiguoSinPlatoNoDaCreditoRetroactivo()
        {
            LoadJson("{\"activeCookingStations\":[{\"currentRecipeID\":\"rec_humitas\",\"isReadyToCollect\":true}]}");
            var quest = Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_01");
            save.CurrentSave.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            var manager = AddManager<QuestManager>();
            manager.allQuests.Add(quest);
            manager.ReloadQuestsFromSave();
            var station = NewStation();
            station.RestoreStationState(save.CurrentSave);
            Assert.AreEqual(PreparedDishState.Fresh, station.finishedDish.preservationState);
            Deliver(manager, station.finishedDish);
            Assert.AreEqual(0, manager.activeQuests.Find(q => q.questData == quest).currentProgress);
        }

        [Test]
        public void Historia11_AlCambiarPartidaIgnoraEstrellasDelGestorAnterior()
        {
            var previousSave = new SaveData();
            previousSave.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "a", successfulServings = 40 });
            AddManager<RecipeMasteryManager>().LoadFromSaveData(previousSave);
            var story = Resources.Load<QuestSO>("Quests/story_11_maestria");
            var previous = Resources.Load<QuestSO>("Quests/story_10_lucas");
            var data = save.CurrentSave;
            data.level = story.requiredLevel;
            data.quests.Add(new QuestSaveData { questID = previous.questID, isCompleted = true, isAccepted = true });
            data.quests.Add(new QuestSaveData { questID = story.questID, isAccepted = true });
            data.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "b", successfulServings = 8 });
            var manager = AddManager<QuestManager>();
            manager.allQuests.Add(previous);
            manager.allQuests.Add(story);
            manager.ReloadQuestsFromSave();
            var active = manager.activeQuests.Find(q => q.questData == story);
            Assert.AreEqual(2, active.currentProgress);
            Assert.IsFalse(manager.IsReadyToClaim(active));
        }

        [TestCase(8, 3, false)]
        [TestCase(25, 5, true)]
        [TestCase(40, 5, false)]
        public void Historia11_AlActivarseRecuperaEstrellasSinDuplicarNiCobrar(int servings, int expected, bool masteryFirst)
        {
            var previous = Resources.Load<QuestSO>("Quests/story_10_lucas");
            var story = Resources.Load<QuestSO>("Quests/story_11_maestria");
            var data = save.CurrentSave;
            data.level = story.requiredLevel;
            data.quests.Add(new QuestSaveData { questID = previous.questID, isCompleted = true, isAccepted = true });
            data.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "a", successfulServings = servings });
            data.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "a", successfulServings = 3 });
            data.recipeMastery.Add(new RecipeMasteryEntry { recipeID = "b", preparationCount = 3 });
            if (masteryFirst) AddManager<RecipeMasteryManager>().LoadFromSaveData(data);
            var manager = AddManager<QuestManager>();
            manager.allQuests.Add(previous);
            manager.allQuests.Add(story);
            int ready = 0;
            GameEvents.OnQuestReadyToClaim += quest => { if (quest == story) ready++; };
            manager.ReloadQuestsFromSave();
            var active = manager.activeQuests.Find(q => q.questData == story);
            Assert.IsNotNull(active);
            Assert.IsTrue(active.isAccepted);
            Assert.IsFalse(active.isCompleted);
            Assert.AreEqual(expected, active.currentProgress);
            Assert.AreEqual(expected == 5, manager.IsReadyToClaim(active));
            Assert.AreEqual(expected, data.quests.Find(q => q.questID == story.questID).currentProgress);
            manager.ReloadQuestsFromSave();
            Assert.AreEqual(expected == 5 ? 1 : 0, ready);
        }
    }
}
#endif
