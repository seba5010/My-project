#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using static VillaDelChef.EditorTests.FirstSessionFlowTests;
using static VillaDelChef.Managers.TutorialStep;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    public class TutorialCompletoEditModeTests
    {
        private sealed class MemorySave : MockSaveManager
        {
            public string Snapshot { get; private set; }
            public int Writes { get; private set; }

            public override bool SaveGame()
            {
                Snapshot = JsonUtility.ToJson(CurrentSave);
                Writes++;
                return true;
            }
        }

        private const string MemoryKey = "VDC.FirstSession.Memory";
        private const string Item = "ing_tomate";
        private readonly Stack<Action> restore = new Stack<Action>();
        private GameObject root;
        private MemorySave save;
        private InventoryManager inventory;
        private TutorialManager tutorial;
        private RecipeSO dish;
        private int finished;

        private void Replace<T>(T value, string name = "Instance") where T : class
        {
            var previous = GetSingleton<T>(typeof(T), name);
            restore.Push(() => SetSingleton(typeof(T), name, previous));
            SetSingleton(typeof(T), name, value);
        }

        [SetUp]
        public void SetUp()
        {
            bool memory = SessionState.GetBool(MemoryKey, false);
            restore.Push(() => SessionState.SetBool(MemoryKey, memory));
            SessionState.SetBool(MemoryKey, true);
            finished = 0;
            root = new GameObject("TutorialCompleto_Memoria");
            save = root.AddComponent<MemorySave>();
            save.CurrentSave = CreateFreshNewGameSave();
            save.CurrentSave.hasStartedGame = true;
            save.CurrentSave.prologueCompleted = true;
            Replace<SaveManager>(save, "_instance");
            Replace<TutorialManager>(null, "_instance");
            Replace<QuestManager>(null);
            Replace<MiracleManager>(null);
            Replace<RestaurantOperatingManager>(null);
            Replace(root.AddComponent<AudioManager>(), "_instance");
            Replace(root.AddComponent<EconomyManager>(), "_instance");
            Replace(root.AddComponent<ProgressionManager>());
            inventory = root.AddComponent<InventoryManager>();
            Replace(inventory);
            dish = ScriptableObject.CreateInstance<RecipeSO>();
            dish.recipeID = "rec_tutorial";
            StartTutorial();
            Check(HarvestFirstCrop);
        }

        private void StartTutorial()
        {
            tutorial = new GameObject("TutorialCompleto").AddComponent<TutorialManager>();
            tutorial.OnTutorialFinished += () => finished++;
            foreach (string method in new[] { "Awake", "OnEnable", "Start" })
                InvokeLifecycle(method);
            Assert.AreSame(tutorial, TutorialManager.Instance);
        }

        private void InvokeLifecycle(string method)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            typeof(TutorialManager).GetMethod(method, flags).Invoke(tutorial, null);
        }

        private void StopTutorial()
        {
            if (tutorial == null) return;
            // Desuscribir GameEvents incluso cuando EditMode omite los callbacks.
            InvokeLifecycle("OnDestroy");
            Object.DestroyImmediate(tutorial.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                StopTutorial();
                if (root != null)
                {
                    // Evitar que OnDestroy del audio de prueba reinicie la radio global.
                    if (AudioManager.ExistingInstance == root.GetComponent<AudioManager>())
                        SetSingleton(typeof(AudioManager), "_instance", null);
                    Object.DestroyImmediate(root);
                }
                if (dish != null) Object.DestroyImmediate(dish);
            }
            finally
            {
                while (restore.Count > 0) restore.Pop()();
            }
        }

        private void Check(TutorialStep expected)
        {
            bool done = expected == Completed;
            Assert.AreEqual(expected, tutorial.currentStep);
            Assert.AreEqual(!done, tutorial.isTutorialActive);
            Assert.AreEqual((int)expected, save.CurrentSave.tutorialStep);
            Assert.AreEqual(done, save.CurrentSave.tutorialCompleted);
            Assert.AreEqual(done ? 1 : 0, finished);
            Assert.AreEqual(done, RestaurantExitDoorTrigger.IsExitAllowedByTutorial());
            bool allowed = RestaurantExitDoorTrigger.IsCityAccessAllowed(out string reason);
            if (done)
            {
                Assert.AreEqual(CityAccessConfig.IsCityAccessAllowed(out string cityReason), allowed);
                Assert.AreEqual(cityReason, reason);
            }
            else
            {
                Assert.IsFalse(allowed);
                Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, reason);
            }
        }

        private void UnrelatedActions(TutorialStep step)
        {
            int writes = save.Writes;
            if (step != HarvestFirstCrop)
            {
                GameEvents.TriggerCropHarvested(null, null, 1);
                GameEvents.TriggerPhoneShopDelivered(Item, 1);
            }
            if (step != CookFirstDish) GameEvents.TriggerCookingStarted(null, dish);
            GameEvents.TriggerDishDelivered(dish, null);
            GameEvents.TriggerCustomerServed(null, false);
            if (step != ServeCustomer) GameEvents.TriggerCustomerServed(null, true);
            if (step == ServeCustomer || step == Completed) tutorial.NextStepFromButton();
            Check(step);
            Assert.AreEqual(writes, save.Writes, step.ToString());
        }

        // Las acciones anticipadas se recuerdan. Aislarlas del recorrido en orden.
        [TestCase(false)]
        [TestCase(true)]
        public void AccionesAnticipadasNoCambianElPasoActual(bool afterPurchase)
        {
            if (afterPurchase) Purchase();
            UnrelatedActions(afterPurchase ? CookFirstDish : HarvestFirstCrop);
        }

        private void Purchase()
        {
            Assert.IsTrue(inventory.AddItem(Item, 1));
            Check(HarvestFirstCrop);
            GameEvents.TriggerPhoneShopDelivered(Item, 1);
            Check(CookFirstDish);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void PartidaNuevaHastaSalida(bool resume)
        {
            Purchase();
            GameEvents.TriggerCookingStarted(null, dish);
            Check(ServeCustomer);
            if (resume)
            {
                var snapshot = JsonUtility.FromJson<SaveData>(save.Snapshot);
                Assert.AreNotSame(save.CurrentSave, snapshot);
                StopTutorial();
                save.CurrentSave = snapshot;
                Assert.IsFalse(snapshot.tutorialCompleted);
                // Sin el gestor de prueba, Instance puede encontrar otro de la escena, incluso inactivo.
                // Check verifica la puerta una vez restaurado el tutorial.
                StartTutorial();
                Check(ServeCustomer);
            }

            UnrelatedActions(ServeCustomer);
            GameEvents.TriggerCustomerServed(null, true);
            Check(ExplainMarketAndFarming);
            UnrelatedActions(ExplainMarketAndFarming);
            tutorial.NextStepFromButton();
            Check(ExplainQuestsAndFinish);
            UnrelatedActions(ExplainQuestsAndFinish);
            tutorial.NextStepFromButton();
            CheckFinalState();
        }

        [Test]
        public void SaltarDesdePartidaNuevaDejaElMismoEstado()
        {
            tutorial.SkipTutorial();
            CheckFinalState();
        }

        private void CheckFinalState()
        {
            Check(Completed);
            var persisted = JsonUtility.FromJson<SaveData>(save.Snapshot);
            Assert.IsTrue(persisted.tutorialCompleted);
            Assert.AreEqual((int)Completed, persisted.tutorialStep);
            Assert.AreEqual(ChileEconomyPrices.InitialWorkingCapital + 15000, persisted.coins);
            Assert.AreEqual(25, persisted.experience);
            UnrelatedActions(Completed);
            tutorial.SkipTutorial();
            Check(Completed);
            StopTutorial();
            save.CurrentSave = persisted;
            StartTutorial();
            Check(Completed);
        }
    }
}
#endif
