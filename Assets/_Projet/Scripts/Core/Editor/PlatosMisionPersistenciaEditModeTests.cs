#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    public sealed class PlatosMisionPersistenciaEditModeTests
    {
        private EditModeStaticScope scope;
        private GameObject host;
        private KitchenTestSaveManager save;
        private QuestSO quest;
        private QuestSO later;
        private DeliveryCounter counter;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(SaveManager), typeof(QuestManager), typeof(DeliveryCounter),
                typeof(WorkerManager), typeof(GridManager), typeof(PreservationManager),
                typeof(VillaDelChef.Progression.ProgressionManager));
            scope.IsolateActors();
            scope.IsolateEvents(typeof(QuestManager));
            host = new GameObject("PlatosMision");
            host.SetActive(false);
            save = host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, save);
            counter = host.AddComponent<DeliveryCounter>();
            EditModeStaticScope.InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);
            quest = Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_01");
            later = Object.Instantiate(quest);
            later.questID = "otra_misma_receta";
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(later);
                KitchenActor.ActiveActors.Clear();
            }
        }

        private QuestManager NewManager()
        {
            var manager = host.AddComponent<QuestManager>();
            EditModeStaticScope.InstanceField(typeof(QuestManager)).SetValue(null, manager);
            manager.allQuests.Add(quest);
            manager.allQuests.Add(later);
            return manager;
        }

        private static void Invoke(QuestManager manager, string method, params object[] args)
        {
            var methodInfo = typeof(QuestManager).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(methodInfo, $"QuestManager.{method} method not found");
            methodInfo.Invoke(manager, args);
        }

        private static SaveData ReadSave(string json)
        {
            var readSaveMethod = typeof(SaveManager).GetMethod("ReadSave", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(readSaveMethod, "SaveManager.ReadSave method not found");
            return (SaveData)readSaveMethod.Invoke(null, new object[] { json });
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void GuardarRecargarEntregar_SoloCuentaParaLaMisionOriginal(bool trabajador, bool mostradorPrimero)
        {
            var data = save.CurrentSave;
            data.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            var original = NewManager();
            original.ReloadQuestsFromSave();
            var dish = host.AddComponent<DishInstance>();
            dish.recipeData = Resources.Load<RecipeSO>("Recipes/rec_humitas");
            Invoke(original, "RecordCookedDish", dish);
            if (trabajador)
            {
                var worker = host.AddComponent<WorkerController>();
                worker.carryingDish = dish;
                KitchenActor.ActiveActors.Add(host.AddComponent<KitchenActor>());
                KitchenActor.PopulateCarrySaveData(data);
                worker.carryingDish = null;
            }
            else
            {
                counter.readyDishes.Add(dish);
                counter.PopulateSaveData(data);
                counter.readyDishes.Clear();
            }

            data.quests.Add(new QuestSaveData { questID = later.questID, isAccepted = true });
            save.CurrentSave = ReadSave(JsonUtility.ToJson(data));
            var manager = NewManager();
            if (mostradorPrimero) counter.RestoreFromSave(save.CurrentSave);
            manager.ReloadQuestsFromSave();
            if (!mostradorPrimero) counter.RestoreFromSave(save.CurrentSave);
            Assert.AreEqual(1, counter.readyDishes.Count);
            var restored = counter.readyDishes[0];
            Assert.AreNotSame(dish, restored);
            var active = manager.activeQuests.Find(q => q.questData == quest);
            Assert.AreEqual(0, active.currentProgress);
            Invoke(manager, "HandleDishDelivered", restored, null);
            Assert.AreEqual(1, active.currentProgress);
            Assert.AreEqual(0, manager.activeQuests.Find(q => q.questData == later).currentProgress);
        }

        [Test]
        public void RestaurarPlatoYRecargarMisiones_ConservaVinculoAlGuardarYCuentaUnaSolaVez()
        {
            var data = save.CurrentSave;
            data.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = quest.targetID,
                linkedQuestIDs = new System.Collections.Generic.List<string> { quest.questID }
            });
            var manager = NewManager();
            manager.ReloadQuestsFromSave();
            counter.RestoreFromSave(data);
            Assert.AreEqual(1, counter.readyDishes.Count);
            var dish = counter.readyDishes[0];
            var original = manager.activeQuests.Find(q => q.questData == quest);
            Assert.IsNotNull(original);

            data.quests.Add(new QuestSaveData { questID = later.questID, isAccepted = true });
            manager.ReloadQuestsFromSave();
            var current = manager.activeQuests.Find(q => q.questData == quest);
            Assert.IsNotNull(current);
            Assert.AreNotSame(original, current);
            Assert.AreEqual(0, current.currentProgress);

            // Guardar mientras el plato sigue pendiente, antes de consumir el vínculo.
            counter.PopulateSaveData(data);
            Assert.AreEqual(1, data.deliveryCounterDishes.Count);
            CollectionAssert.AreEqual(new[] { quest.questID }, data.deliveryCounterDishes[0].linkedQuestIDs);

            Invoke(manager, "HandleDishDelivered", dish, null);
            Assert.AreEqual(1, current.currentProgress);
            Invoke(manager, "HandleDishDelivered", dish, null);
            Assert.AreEqual(1, current.currentProgress);
            Assert.AreEqual(0, original.currentProgress);
            Assert.AreEqual(0, manager.activeQuests.Find(q => q.questData == later).currentProgress);

            // El tope de progreso podría ocultar un vínculo sin consumir.
            current.currentProgress = 0;
            counter.PopulateSaveData(data);
            Assert.IsNull(data.deliveryCounterDishes[0].linkedQuestIDs);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DosMisionesPendientesDeLaMismaReceta_UnSoloVinculoYCredito(bool guardadoConVariosIDs)
        {
            var manager = NewManager();
            var first = new ActiveQuest { questData = quest, isAccepted = true };
            var second = new ActiveQuest { questData = later, isAccepted = true };
            manager.activeQuests.Add(first);
            manager.activeQuests.Add(second);
            var dish = host.AddComponent<DishInstance>();
            dish.recipeData = Resources.Load<RecipeSO>("Recipes/rec_humitas");
            if (guardadoConVariosIDs)
                Invoke(manager, "RestoreDishLinks", dish, new List<string> { later.questID, quest.questID });
            else
                Invoke(manager, "RecordCookedDish", dish);

            counter.readyDishes.Add(dish);
            counter.PopulateSaveData(save.CurrentSave);
            CollectionAssert.AreEqual(new[] { quest.questID }, save.CurrentSave.deliveryCounterDishes[0].linkedQuestIDs);
            Invoke(manager, "HandleDishDelivered", dish, null);
            Assert.AreEqual(1, first.currentProgress);
            Assert.AreEqual(0, second.currentProgress);
            Invoke(manager, "HandleDishDelivered", dish, null);
            Assert.AreEqual(0, second.currentProgress);
        }

        [TestCase("entrega")]
        [TestCase("frio")]
        [TestCase("descarte")]
        [TestCase("vencido")]
        [TestCase("retiroExterno")]
        public void RetirarAntesDeCargarMisiones_NoRestauraElVinculoDiferido(string salida)
        {
            var data = save.CurrentSave;
            data.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = quest.targetID,
                linkedQuestIDs = new List<string> { quest.questID }
            });
            var manager = NewManager();
            counter.RestoreFromSave(data);
            var dish = counter.readyDishes[0];
            var deferred = (Dictionary<DishInstance, List<string>>)typeof(DeliveryCounter)
                .GetField("deferredLinks", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(counter);
            Assert.IsTrue(deferred.ContainsKey(dish));
            try
            {
                switch (salida)
                {
                    case "entrega":
                        Assert.AreSame(dish, counter.TakeNextDish());
                        Invoke(manager, "HandleDishDelivered", dish, null);
                        break;
                    case "frio":
                        // StorePreparedDish usa este retiro antes de destruir el objeto en PlayMode.
                        Assert.IsTrue(dish.CanBeStored());
                        Assert.AreSame(dish, counter.TakeSpecificDish(dish));
                        break;
                    case "descarte":
                        Assert.IsTrue(counter.DiscardDish(dish));
                        break;
                    case "vencido":
                        dish.MarkExpired();
                        Assert.AreEqual(1, counter.DiscardUnsafeDishes());
                        break;
                    case "retiroExterno":
                        // Simular una entrada obsoleta que el restaurador debe ignorar.
                        counter.readyDishes.Remove(dish);
                        break;
                }
                Assert.IsEmpty(counter.readyDishes);
                if (salida != "retiroExterno") Assert.IsEmpty(deferred);
                manager.ReloadQuestsFromSave();
                Assert.IsEmpty(deferred);
                if (dish != null) Invoke(manager, "HandleDishDelivered", dish, null);
                Assert.AreEqual(0, manager.activeQuests.Find(q => q.questData == quest).currentProgress);
            }
            finally
            {
                if (dish != null) Object.DestroyImmediate(dish.gameObject);
            }
        }

        [Test]
        public void SaveAntiguoSinVinculo_CargaSinAcreditarPorReceta()
        {
            const string json = "{\"deliveryCounterDishes\":[{\"recipeID\":\"rec_humitas\"}]}";
            save.CurrentSave = ReadSave(json);
            save.CurrentSave.quests.Add(new QuestSaveData { questID = quest.questID, isAccepted = true });
            var manager = NewManager();
            manager.ReloadQuestsFromSave();
            Assert.DoesNotThrow(() => counter.RestoreFromSave(save.CurrentSave));
            Assert.AreEqual(1, counter.readyDishes.Count);
            Invoke(manager, "HandleDishDelivered", counter.readyDishes[0], null);
            Assert.AreEqual(0, manager.activeQuests.Find(q => q.questData == quest).currentProgress);
        }

        [TestCase(false, false)]
        [TestCase(true, true)]
        public void VinculoInactivoOCompletado_NoSeRegistra(bool aceptada, bool completada)
        {
            var manager = NewManager();
            manager.ReloadQuestsFromSave();
            var active = new ActiveQuest { questData = quest, isAccepted = aceptada, isCompleted = completada };
            manager.activeQuests.Add(active);
            save.CurrentSave.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = quest.targetID,
                linkedQuestIDs = new System.Collections.Generic.List<string> { quest.questID }
            });
            counter.RestoreFromSave(save.CurrentSave);
            // Reactivar después de cargar permite detectar un enlace indebido aunque la entrega filtre por estado.
            active.isAccepted = true;
            active.isCompleted = false;
            Invoke(manager, "HandleDishDelivered", counter.readyDishes[0], null);
            Assert.AreEqual(0, active.currentProgress);
        }
    }
}
#endif
