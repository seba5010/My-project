#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class PreparedDishPreservationEditModeTests
    {
        private readonly List<Object> created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void Counter_OffersColdStorageOptionsAndExplainsRejectedDish()
        {
            var counter = Track(new GameObject("Counter")).AddComponent<VillaDelChef.Restaurant.DeliveryCounter>();
            var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(Track(ScriptableObject.CreateInstance<RecipeSO>()));
            counter.readyDishes.Add(dish);
            StringAssert.Contains("Opciones de frío", counter.InteractionPrompt);
            var reason = typeof(VillaDelChef.UI.PreservationUI).GetMethod("StorageRestriction",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(reason);
            Assert.IsNull(reason.Invoke(null, new object[] { dish }));
            dish.ReheatDish();
            StringAssert.Contains("recalentado", (string)reason.Invoke(null, new object[] { dish }));
        }

        [Test]
        public void LegacyEntries_MigrateWithoutChangingRecipeIdentity()
        {
            var chilled = Entry("rec_cazuela", false, 1_000);
            var frozen = Entry("rec_completo", true, 2_000);

            Assert.AreEqual(PreparedDishState.Chilled,
                PreservationManager.EvaluatePreparedDishState(chilled, 1_001));
            Assert.AreEqual(PreparedDishState.Frozen,
                PreservationManager.EvaluatePreparedDishState(frozen, 2_001));
            Assert.AreEqual("rec_cazuela", chilled.recipeID);
            Assert.AreEqual("rec_completo", frozen.recipeID);
            Assert.AreEqual(1_000 + PreservationManager.ChilledLifetimeSeconds,
                chilled.expiresAtTimestampSeconds);
            Assert.AreEqual(2_000 + PreservationManager.FrozenLifetimeSeconds,
                frozen.expiresAtTimestampSeconds);
        }

        [Test]
        public void ChilledAndFrozenDishes_ExpireAtDefinedLimits()
        {
            var chilled = Entry("rec_chilled", false, 10_000);
            var frozen = Entry("rec_frozen", true, 10_000);

            Assert.AreEqual(PreparedDishState.Chilled,
                PreservationManager.EvaluatePreparedDishState(chilled,
                    10_000 + PreservationManager.ChilledLifetimeSeconds - 1));
            Assert.AreEqual(PreparedDishState.Expired,
                PreservationManager.EvaluatePreparedDishState(chilled,
                    10_000 + PreservationManager.ChilledLifetimeSeconds));

            Assert.AreEqual(PreparedDishState.Frozen,
                PreservationManager.EvaluatePreparedDishState(frozen,
                    10_000 + PreservationManager.FrozenLifetimeSeconds - 1));
            Assert.AreEqual(PreparedDishState.Expired,
                PreservationManager.EvaluatePreparedDishState(frozen,
                    10_000 + PreservationManager.FrozenLifetimeSeconds));
        }

        [Test]
        public void FrozenDish_TransitionsThroughThawingBeforeChilled()
        {
            var entry = Entry("rec_thaw", true, 5_000);
            entry.preservationState = PreparedDishState.Thawing;
            entry.stateChangedTimestampSeconds = 6_000;
            entry.expiresAtTimestampSeconds = 0;

            Assert.AreEqual(PreparedDishState.Thawing,
                PreservationManager.EvaluatePreparedDishState(entry,
                    6_000 + PreservationManager.ThawingDurationSeconds - 1));
            Assert.AreEqual(PreparedDishState.Chilled,
                PreservationManager.EvaluatePreparedDishState(entry,
                    6_000 + PreservationManager.ThawingDurationSeconds));
            Assert.IsFalse(entry.isFrozen);
        }

        [Test]
        public void FrozenDish_CannotSkipThawingBeforeReheat()
        {
            var entry = Entry("rec_thaw_gate", true, 50_000);
            Assert.IsFalse(PreservationManager.CanReheatPreparedDish(entry, 50_001),
                "No se puede recalentar un plato congelado directamente.");
            entry.preservationState = PreparedDishState.Thawing;
            entry.stateChangedTimestampSeconds = 50_020;
            entry.expiresAtTimestampSeconds = 50_020 + PreservationManager.ThawingDurationSeconds + PreservationManager.ChilledLifetimeSeconds;
            Assert.IsFalse(PreservationManager.CanReheatPreparedDish(entry,
                50_020 + PreservationManager.ThawingDurationSeconds - 1));
            Assert.IsTrue(PreservationManager.CanReheatPreparedDish(entry,
                50_020 + PreservationManager.ThawingDurationSeconds));
        }

        [Test]
        public void ReheatedDish_CannotBeStoredOrReheatedIndefinitely()
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_single_reheat";
            recipe.recipeName = "Plato de prueba";
            var dish = Track(new GameObject("PreparedDish_Test")).AddComponent<DishInstance>();
            dish.Setup(recipe);

            Assert.IsTrue(dish.IsSafeToServe(dish.stateChangedTimestampSeconds));
            Assert.IsTrue(dish.CanBeStored(dish.stateChangedTimestampSeconds));

            dish.ReheatDish();

            Assert.AreEqual(PreparedDishState.Reheated, dish.preservationState);
            Assert.AreEqual(1, dish.reheatCount);
            Assert.IsTrue(dish.IsSafeToServe(dish.stateChangedTimestampSeconds));
            Assert.IsFalse(dish.CanBeStored(dish.stateChangedTimestampSeconds),
                "Un plato recalentado no puede volver al frío y reiniciar su vida útil.");

            var stored = Entry(recipe.recipeID, false, 20_000);
            stored.preservationState = PreparedDishState.Chilled;
            stored.stateChangedTimestampSeconds = 20_000;
            stored.expiresAtTimestampSeconds = 20_000 + PreservationManager.ChilledLifetimeSeconds;
            stored.reheatCount = PreservationManager.MaxReheatCount;
            Assert.IsFalse(PreservationManager.CanReheatPreparedDish(stored, 20_001));
        }

        [Test]
        public void FreshAndReheatedServingWindows_RejectExpiredFood()
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_window";
            var dish = Track(new GameObject("ServingWindow_Test")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            long start = dish.stateChangedTimestampSeconds;

            Assert.IsTrue(dish.IsSafeToServe(start + PreservationManager.FreshServingWindowSeconds - 1));
            Assert.IsFalse(dish.IsSafeToServe(start + PreservationManager.FreshServingWindowSeconds));

            dish.preservationState = PreparedDishState.Reheated;
            dish.reheatCount = 1;
            dish.stateChangedTimestampSeconds = start;
            Assert.IsFalse(dish.IsSafeToServe(start + PreservationManager.ReheatedServingWindowSeconds));
        }

        private static StoredPreparedDishEntry Entry(string recipeId, bool frozen, long storedAt)
        {
            return new StoredPreparedDishEntry
            {
                storageID = "test_" + recipeId,
                recipeID = recipeId,
                isFrozen = frozen,
                storedTimestampSeconds = storedAt,
                preservationState = PreparedDishState.Legacy
            };
        }

        private T Track<T>(T value) where T : Object
        {
            created.Add(value);
            return value;
        }
    }
}
#endif
