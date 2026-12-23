#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using static VillaDelChef.EditorTests.EditModeStaticScope;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    public sealed class KitchenBugFixesEditModeTests
    {
        private const string StarterRecipeId = "rec_completo_italiano";

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private EditModeStaticScope scope;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(DeliveryCounter), typeof(WorkerManager), typeof(SaveManager));
            scope.IsolateActors();
            GameObject saveHost = Track(new GameObject("KitchenFix_SaveHost"));
            saveHost.SetActive(false);
            InstanceField(typeof(SaveManager)).SetValue(null, saveHost.AddComponent<KitchenTestSaveManager>());
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
        }

        [Test]
        public void H03_ConsumeCarriedDish_ClearsOnlyMatchingDish()
        {
            var actorGo = Track(new GameObject("Actor"));
            var actor = actorGo.AddComponent<KitchenActor>();
            var dish = CreateDish("dish_a");
            var other = CreateDish("dish_b");

            SetPrivateField(actor, "CarriedDish", dish);
            SetPrivateField(actor, "IsBusy", false);

            Assert.IsFalse(actor.ConsumeCarriedDish(other));
            Assert.AreSame(dish, actor.CarriedDish);

            Assert.IsTrue(actor.ConsumeCarriedDish(dish));
            Assert.IsNull(actor.CarriedDish);
        }

        [Test]
        public void H03_RequestDeposit_RejectsAlreadyServedDish()
        {
            var actorGo = Track(new GameObject("Actor"));
            var actor = actorGo.AddComponent<KitchenActor>();
            var dish = CreateDish("served");
            dish.targetCustomer = new object(); // ya servido/asignado

            SetPrivateField(actor, "CarriedDish", dish);
            SetPrivateField(actor, "IsBusy", false);

            var counterGo = Track(new GameObject("Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();

            Assert.IsFalse(actor.RequestDeposit(counter));
            Assert.AreSame(dish, actor.CarriedDish);
        }

        [Test]
        public void H03_RequestDeposit_RejectsDishParentedUnderTable()
        {
            var tableGo = Track(new GameObject("Table"));
            tableGo.AddComponent<Table>();
            var dish = CreateDish("on_table");
            dish.transform.SetParent(tableGo.transform);

            var actorGo = Track(new GameObject("Actor"));
            var actor = actorGo.AddComponent<KitchenActor>();
            SetPrivateField(actor, "CarriedDish", dish);
            SetPrivateField(actor, "IsBusy", false);

            var counterGo = Track(new GameObject("Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();

            Assert.IsFalse(actor.RequestDeposit(counter));
            Assert.AreSame(dish, actor.CarriedDish);
        }

        [Test]
        public void H02_ExpiredCounterDish_CanBeDiscardedAndFreesSpace()
        {
            var counterGo = Track(new GameObject("Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();
            counter.counterLevel = 1; // capacidad efectiva 2

            var stale = CreateDish("stale");
            stale.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600;
            stale.preservationState = PreparedDishState.Fresh;
            Assert.IsFalse(stale.IsSafeToServe());

            var stale2 = CreateDish("stale2");
            stale2.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600;
            stale2.preservationState = PreparedDishState.Fresh;

            // Insertar directo: AddDish ya poda caducados y no deja llenar el mostrador con ellos.
            counter.readyDishes.Add(stale);
            counter.readyDishes.Add(stale2);
            Assert.AreEqual(2, counter.readyDishes.Count);

            // HasSpace() poda los caducados y libera el espacio.
            Assert.IsTrue(counter.HasSpace());
            Assert.AreEqual(0, counter.readyDishes.Count);
        }

        [Test]
        public void H02_DiscardDish_RemovesUnsafeDishAndFreesSlot()
        {
            var counterGo = Track(new GameObject("Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();
            counter.counterLevel = 1;

            var stale = CreateDish("stale");
            stale.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600;
            stale.preservationState = PreparedDishState.Fresh;

            // Insertar directamente para no depender del auto-prune de AddDish.
            counter.readyDishes.Add(stale);
            Assert.AreEqual(1, counter.readyDishes.Count);

            Assert.IsTrue(counter.DiscardDish(stale));
            Assert.AreEqual(0, counter.readyDishes.Count);
        }

        [Test]
        public void Save1_HelperCarriedDish_IsSavedOnce_AndRestoreDoesNotDuplicate()
        {
            var counterGo = Track(new GameObject("Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();
            InstanceField(typeof(DeliveryCounter)).SetValue(null, counter); // Awake no corre en EditMode

            var workerGo = Track(new GameObject("Worker"));
            var worker = workerGo.AddComponent<WorkerController>();
            var dish = CreateDish("carry");
            SetPrivateField(worker, "carryingDish", dish);

            var wmGo = Track(new GameObject("WorkerManager"));
            wmGo.SetActive(false);
            var wm = wmGo.AddComponent<WorkerManager>();
            wm.activeWorkers = new List<WorkerController> { worker };
            InstanceField(typeof(WorkerManager)).SetValue(null, wm);

            var data = new SaveData();
            counter.PopulateSaveData(data);
            KitchenActor.PopulateCarrySaveData(data);

            Assert.AreEqual(0, data.deliveryCounterDishes.Count, "El plato en mano no debe guardarse como plato del mostrador.");
            Assert.AreEqual(1, data.kitchenCarriedDishes.Count, "El plato en mano debe guardarse una sola vez.");
            Assert.AreEqual(dish.recipeData.recipeID, data.kitchenCarriedDishes[0].recipeID);

            var restoreCounterGo = Track(new GameObject("CounterRestore"));
            var restoreCounter = restoreCounterGo.AddComponent<DeliveryCounter>();
            restoreCounter.RestoreFromSave(data);

            Assert.AreEqual(1, restoreCounter.readyDishes.Count, "La restauración no debe duplicar el plato.");
            Assert.AreEqual(dish.recipeData.recipeID, restoreCounter.readyDishes[0].recipeData.recipeID);
        }

        private DishInstance CreateDish(string name)
        {
            var go = Track(new GameObject(name));
            var dish = go.AddComponent<DishInstance>();
            RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{StarterRecipeId}");
            Assert.IsNotNull(recipe, "La receta de prueba debe existir en Resources/Recipes.");
            dish.Setup(recipe);
            return dish;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            created.Add(obj);
            return obj;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = target.GetType().GetField(fieldName, flags)
                ?? target.GetType().GetField($"<{fieldName}>k__BackingField", flags);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName}.");
            field.SetValue(target, value);
        }

    }
}
#endif
