#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    public sealed class OwnerDecisionsEditModeTests
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly List<Object> created = new List<Object>();
        private EditModeStaticScope scope;
        private float previousScale;

        [SetUp]
        public void SetUp()
        {
            previousScale = Time.timeScale;
            scope = new EditModeStaticScope(typeof(ProgressionManager), typeof(BuildManager),
                typeof(RestaurantOperatingManager), typeof(WorkerManager), typeof(MiracleManager),
                typeof(WorldClockManager), typeof(AudioManager), typeof(CustomRadioManager), typeof(SaveManager));
            scope.IsolateActors();
            scope.Isolate(CookingStation.activeStations);
            scope.Isolate(ApplianceWorkstation.Active);
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                for (int i = created.Count - 1; i >= 0; i--)
                    if (created[i] != null) Object.DestroyImmediate(created[i]);
                created.Clear();
                Time.timeScale = previousScale;
            }
        }

        private T Track<T>(T obj) where T : Object { created.Add(obj); return obj; }

        private T Make<T>(bool singleton = false) where T : Component
        {
            var component = Track(new GameObject(typeof(T).Name)).AddComponent<T>();
            if (singleton) EditModeStaticScope.InstanceField(typeof(T)).SetValue(null, component);
            return component;
        }

        private static void Set(object obj, string name, object value) =>
            obj.GetType().GetField(name, Flags).SetValue(obj, value);

        private static object Call(object obj, string name, params object[] args) =>
            obj.GetType().GetMethod(name, Flags).Invoke(obj, args);

        private CustomerController Waiting()
        {
            var diner = Make<CustomerController>();
            diner.currentState = CustomerState.WaitingForFood;
            diner.orderedDish = Track(ScriptableObject.CreateInstance<RecipeSO>());
            diner.orderedDish.recipeID = "pedido";
            return diner;
        }

        private static void CheckDecay(CustomerController diner, float multiplier)
        {
            diner.currentPatience = 30f;
            Assert.IsFalse(diner.AdvancePatience(0f));
            Assert.AreEqual(30f, diner.currentPatience);
            Assert.IsFalse(diner.AdvancePatience(1f));
            float phase = DayPhaseSchedule.GetPatienceDecayMultiplier(DayPhaseSchedule.GetCurrentHour());
            Assert.AreEqual(30f - phase * multiplier, diner.currentPatience, 0.0001f);
        }

        [Test]
        public void Patience_OnlyMatchingCookingRecipeSlowsDecay()
        {
            var diner = Waiting();
            var stove = Make<CookingStation>();
            CookingStation.activeStations.Add(stove);
            stove.currentState = StationState.Cooking;
            stove.currentRecipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            stove.currentRecipe.recipeID = "otro";
            CheckDecay(diner, 1f);
            stove.currentRecipe.recipeID = diner.orderedDish.recipeID;
            CheckDecay(diner, 0.6f);
            stove.currentState = StationState.DishReady;
            CheckDecay(diner, 1f);
        }

        [Test]
        public void Patience_CraftingAndReheatingCountButStorageDoesNot()
        {
            var diner = Waiting();
            var craft = Make<CraftingStation>();
            craft.currentRecipe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            craft.currentRecipe.outputKind = CraftOutputKind.PreparedDish;
            craft.currentRecipe.resultDish = diner.orderedDish;
            craft.currentState = CraftingState.Crafting;
            var adapter = ApplianceWorkstation.Ensure(craft);
            ApplianceWorkstation.Active.Add(adapter);
            CheckDecay(diner, 0.6f);
            craft.currentState = CraftingState.ReadyToCollect;
            var appliance = Make<ApplianceWorkstation>();
            ApplianceWorkstation.Active.Add(appliance);
            Set(appliance, "state", StationState.Cooking);
            var operation = new ApplianceOperation { kind = ApplianceOperationKind.StoreDish, dishRecipe = diner.orderedDish };
            Set(appliance, "pending", operation);
            CheckDecay(diner, 1f);
            operation.kind = ApplianceOperationKind.ReheatDish;
            CheckDecay(diner, 0.6f);
        }

        [Test]
        public void Patience_CarriersAndIndividualDeliveryReservation()
        {
            var diner = Waiting();
            var dish = Make<DishInstance>();
            dish.recipeData = diner.orderedDish;
            var chef = Make<KitchenActor>();
            KitchenActor.ActiveActors.Add(chef);
            Set(chef, "<CarriedDish>k__BackingField", dish);
            CheckDecay(diner, 0.6f);
            Set(chef, "<CarriedDish>k__BackingField", null);
            var helper = Make<WorkerController>();
            Make<WorkerManager>(true).activeWorkers.Add(helper);
            helper.carryingDish = dish;
            try { CheckDecay(diner, 0.6f); }
            finally { helper.carryingDish = null; }
            diner.assignedTable = Make<Table>();
            var order = new Table.DinerOrderInfo { customer = Waiting(), recipe = diner.orderedDish, isDeliveryReserved = true };
            diner.assignedTable.pendingDinerOrders.Add(order);
            CheckDecay(diner, 1f);
            order.customer = diner;
            CheckDecay(diner, 0.6f);
            order.isDeliveryReserved = false;
            CheckDecay(diner, 1f);
        }

        [TestCase(1, 5, 1, 1, true)]
        [TestCase(1, 5, 2, 1, false)]
        [TestCase(2, 5, 0, 2, true)]
        [TestCase(2, 5, 1, 2, false)]
        [TestCase(2, 1, 1, 1, false)]
        [TestCase(3, 5, 2, 2, true)]
        [TestCase(3, 5, 4, 2, false)]
        public void Admission_RespectsLevelAndWholeParty(int level, int limit, int active, int incoming, bool allowed)
        {
            Set(Make<ProgressionManager>(true), "currentLevel", level);
            Set(Make<RestaurantOperatingManager>(true), "isOpen", true);
            var table = Make<Table>();
            table.furnitureData = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            table.furnitureData.maxDinersCapacity = 2;
            table.chairs.Add(Make<Chair>());
            table.chairs.Add(Make<Chair>());
            Make<BuildManager>(true).activeFurniture.Add(table);
            var manager = Make<CustomerManager>();
            manager.maxSimultaneousCustomers = limit;
            for (int i = 0; i < active; i++) manager.activeCustomers.Add(Make<CustomerController>());
            try { Assert.AreEqual(allowed, Call(manager, "CanAdmitCustomers", incoming)); }
            finally { manager.activeCustomers.Clear(); }
        }

        [Test]
        public void Pause_BlocksTrackEndAndPreservesManualPauseAndVolumes()
        {
            var save = Make<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, save);
            save.CurrentSave.musicVolume = 0.37f;
            save.CurrentSave.sfxVolume = 0.52f;
            var audio = Make<AudioManager>(true);
            audio.musicSource = Make<AudioSource>();
            audio.musicSource.volume = 0.37f;
            var radio = Make<CustomRadioManager>(true);
            var source = Make<AudioSource>();
            source.clip = Track(AudioClip.Create("Radio", 44100, 1, 44100, false));
            Set(radio, "radioSource", source);
            Set(radio, "startedClip", true);
            Set(radio, "unifiedPlayback", true);
            int ended = 0;
            radio.OnUnifiedTrackEnded += () => ended++;
            var menu = Make<PauseMenuUI>();
            Call(menu, "Pause");
            Call(radio, "Update");
            Assert.AreEqual(0, ended);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(0.37f, audio.musicSource.volume, 0.001f);
            Call(menu, "Resume");
            // Congelar el mundo fuera del menú (p. ej. teléfono) no debe frenar la cola.
            Time.timeScale = 0f;
            Call(radio, "Update");
            Assert.AreEqual(1, ended);
            Set(radio, "isPaused", true);
            Call(menu, "Pause");
            Call(menu, "Resume");
            Assert.IsTrue(radio.CanSeek);
            Assert.IsFalse(radio.IsPlaying);
            Assert.AreEqual(0.37f, save.CurrentSave.musicVolume);
            Assert.AreEqual(0.52f, save.CurrentSave.sfxVolume);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Pause_ResumesSamePositionForActiveSource(bool playingRadio)
        {
            if (Application.isBatchMode || AudioSettings.outputSampleRate <= 0)
                Assert.Ignore("Requiere salida de audio.");
            var audio = Make<AudioManager>(true);
            audio.musicSource = Make<AudioSource>();
            var radio = Make<CustomRadioManager>(true);
            var radioSource = Make<AudioSource>();
            Set(radio, "radioSource", radioSource);
            var source = playingRadio ? radioSource : audio.musicSource;
            source.clip = Track(AudioClip.Create("Pausa", 441000, 1, 44100, false));
            source.Play();
            if (!source.isPlaying) Assert.Ignore("El editor no dispone de reproducción activa.");
            source.timeSamples = 88200;
            var menu = Make<PauseMenuUI>();
            Call(menu, "Pause");
            Assert.IsFalse(source.isPlaying);
            Call(menu, "Resume");
            Assert.IsTrue(source.isPlaying);
            Assert.That(source.timeSamples, Is.InRange(88000, 110250));
            Assert.IsFalse((playingRadio ? audio.musicSource : radioSource).isPlaying);
            source.Stop();
        }
    }
}
#endif
