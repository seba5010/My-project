#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_COOK_001")]
    public sealed class CookingTransactionEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private InventoryManager inventory;
        private RecipeManager recipes;
        private CookingStation station;
        private KitchenActor actor;
        private RecipeSO recipe;
        private IngredientSO ingredient;

        [SetUp]
        public void SetUp()
        {
            PropertyInfo inventoryInstanceProp = typeof(InventoryManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(inventoryInstanceProp, "InventoryManager.Instance property not found");
            inventoryInstanceProp.SetValue(null, null);
            PropertyInfo recipeInstanceProp = typeof(RecipeManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(recipeInstanceProp, "RecipeManager.Instance property not found");
            recipeInstanceProp.SetValue(null, null);
            inventory = Track(new GameObject("CookingTest_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");
            recipes = Track(new GameObject("CookingTest_Recipes")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipes, "Awake");
            station = Track(new GameObject("CookingTest_Station")).AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            actor = Track(new GameObject("CookingTest_Actor")).AddComponent<KitchenActor>();

            ingredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingredient.ingredientID = "ing_cooking_transaction";
            ingredient.ingredientName = "Ingrediente transaccional";
            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_cooking_transaction";
            recipe.recipeName = "Receta transaccional";
            recipe.requiredStation = StationType.Cocina;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 2 }
            };
            recipe.requiredToolIDs = new List<string> { "lidded_pot" };
            recipe.cookTimeSeconds = 0.1f;
            recipe.canSpoilOnStation = false;
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
            PropertyInfo inventoryInstanceProp = typeof(InventoryManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(inventoryInstanceProp, "InventoryManager.Instance property not found");
            inventoryInstanceProp.SetValue(null, null);
            PropertyInfo recipeInstanceProp = typeof(RecipeManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(recipeInstanceProp, "RecipeManager.Instance property not found");
            recipeInstanceProp.SetValue(null, null);
        }

        [Test]
        public void T1_TenCycles_ConsumeExactlyOnceAndProduceTenDishes()
        {
            inventory.AddItem(ingredient.ingredientID, 20);
            int produced = 0;

            for (int cycle = 0; cycle < 10; cycle++)
            {
                PrepareAndCommit();
                Assert.AreEqual(18 - cycle * 2, inventory.GetItemCount(ingredient.ingredientID));
                station.AdvanceSuspendedTime(recipe.cookTimeSeconds);
                Assert.AreEqual(StationState.DishReady, station.currentState);
                Assert.IsTrue(station.ReservePickup(actor));
                DishInstance dish = station.TakeFinishedDish(actor);
                Assert.IsNotNull(dish);
                Assert.AreSame(recipe, dish.recipeData);
                createdObjects.Add(dish.gameObject);
                produced++;
            }

            Assert.AreEqual(10, produced);
            Assert.AreEqual(0, inventory.GetItemCount(ingredient.ingredientID));
            Assert.AreEqual(StationState.Idle, station.currentState);
        }

        [Test]
        public void T2_DuplicateCommit_NeverConsumesIngredientsTwice()
        {
            inventory.AddItem(ingredient.ingredientID, 4);
            PrepareForCommit();

            Assert.IsTrue(station.CommitCooking(actor));
            Assert.AreEqual(2, inventory.GetItemCount(ingredient.ingredientID));
            Assert.IsFalse(station.CommitCooking(actor));
            Assert.AreEqual(2, inventory.GetItemCount(ingredient.ingredientID));
        }

        [Test]
        public void T3_StockChangedDuringPreparation_FailsWithoutPartialConsumptionAndCanRelease()
        {
            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareForCommit();
            Assert.IsTrue(inventory.RemoveItem(ingredient.ingredientID, 2));

            Assert.IsFalse(station.CommitCooking(actor));
            Assert.AreEqual(0, inventory.GetItemCount(ingredient.ingredientID));
            Assert.AreEqual(StationState.Preparing, station.currentState);

            station.ReleaseTask(actor);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);
        }

        [Test]
        public void T4_FinishAndAdditionalTime_KeepSingleDishInstance()
        {
            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareAndCommit();
            station.AdvanceSuspendedTime(recipe.cookTimeSeconds);
            DishInstance first = station.FinishedDish;

            station.AdvanceSuspendedTime(30f);

            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.AreSame(first, station.FinishedDish);
            Assert.AreEqual(30f, station.readyElapsed, 0.001f);
        }

        [Test]
        public void T5_PickupReservation_IsExclusiveAndTakeResetsStation()
        {
            KitchenActor secondActor = Track(new GameObject("CookingTest_Actor_Second")).AddComponent<KitchenActor>();
            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareAndCommit();
            station.AdvanceSuspendedTime(recipe.cookTimeSeconds);

            Assert.IsTrue(station.ReservePickup(actor));
            Assert.IsFalse(station.ReservePickup(secondActor));
            DishInstance dish = station.TakeFinishedDish(actor);
            Assert.IsNotNull(dish);
            createdObjects.Add(dish.gameObject);
            Assert.IsNull(station.TakeFinishedDish(actor));
            Assert.AreEqual(StationState.Idle, station.currentState);
        }

        [Test]
        public void T6_DeliveryCounter_RespectsCapacityReservationsAndDuplicateDish()
        {
            DeliveryCounter counter = Track(new GameObject("CookingTest_Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            counter.counterLevel = 1;
            KitchenActor secondActor = Track(new GameObject("CookingTest_CounterActor2")).AddComponent<KitchenActor>();
            KitchenActor thirdActor = Track(new GameObject("CookingTest_CounterActor3")).AddComponent<KitchenActor>();
            DishInstance dishA = CreateDish("CookingTest_DishA");
            DishInstance dishB = CreateDish("CookingTest_DishB");

            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            Assert.IsTrue(counter.TryReserveKitchenSlot(secondActor));
            Assert.IsFalse(counter.TryReserveKitchenSlot(thirdActor));
            Assert.IsTrue(counter.DepositKitchenDish(actor, dishA));
            Assert.IsFalse(counter.AddDish(dishA));
            Assert.IsTrue(counter.DepositKitchenDish(secondActor, dishB));
            Assert.AreEqual(2, counter.readyDishes.Count);
            Assert.IsFalse(counter.HasSpace());
        }

        private void PrepareAndCommit()
        {
            PrepareForCommit();
            Assert.IsTrue(station.CommitCooking(actor));
        }

        private void PrepareForCommit()
        {
            Assert.IsTrue(station.CanCook(recipe, out string reason), $"CanCook failed: {reason}");
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetPrivateField(station, "nextPrepTime", 0f);
                station.AdvancePreparation(step);
            }
            Assert.AreEqual(station.PreparationStepCount, station.PreparationStep);
        }

        private DishInstance CreateDish(string name)
        {
            DishInstance dish = Track(new GameObject(name)).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            return dish;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName}.");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró {fieldName}.");
            field.SetValue(target, value);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
