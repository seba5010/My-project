#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_COCCION_FLUJO")]
    public sealed class CoccionFlujoEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private readonly Dictionary<PropertyInfo, object> previousProperties = new Dictionary<PropertyInfo, object>();
        private float previousTimeScale;

        private InventoryManager inventory;
        private RecipeManager recipes;
        private OrderBoardService orderBoard;
        private CookingStation station;
        private KitchenActor playerActor;
        private RecipeSO recipeA;
        private RecipeSO recipeB;
        private IngredientSO ingredient;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            SaveStaticProperty(typeof(InventoryManager), "Instance", null);
            SaveStaticProperty(typeof(RecipeManager), "Instance", null);
            SaveStaticProperty(typeof(OrderBoardService), "Instance", null);
            SaveStaticProperty(typeof(DeliveryCounter), "Instance", null);

            inventory = Track(new GameObject("CoccionFlujo_Inventory")).AddComponent<InventoryManager>();
            InvokeNonPublic(inventory, "Awake");
            recipes = Track(new GameObject("CoccionFlujo_Recipes")).AddComponent<RecipeManager>();
            InvokeNonPublic(recipes, "Awake");
            orderBoard = Track(new GameObject("CoccionFlujo_OrderBoard")).AddComponent<OrderBoardService>();
            orderBoard.Initialize();

            station = Track(new GameObject("CoccionFlujo_Station")).AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            playerActor = Track(new GameObject("CoccionFlujo_PlayerActor")).AddComponent<KitchenActor>();

            ingredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingredient.ingredientID = "ing_coccion_flujo";
            ingredient.ingredientName = "Ingrediente Flujo";

            recipeA = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipeA.recipeID = "rec_coccion_flujo_a";
            recipeA.recipeName = "Plato Flujo A";
            recipeA.requiredStation = StationType.Cocina;
            recipeA.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 2 }
            };
            recipeA.requiredToolIDs = new List<string> { "lidded_pot" };
            recipeA.cookTimeSeconds = 1f;
            recipeA.canSpoilOnStation = true;
            recipeA.collectionGraceSeconds = 2f;

            recipeB = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipeB.recipeID = "rec_coccion_flujo_b";
            recipeB.recipeName = "Plato Flujo B";
            recipeB.requiredStation = StationType.Cocina;
            recipeB.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 1 }
            };
            recipeB.requiredToolIDs = new List<string> { "lidded_pot" };
            recipeB.cookTimeSeconds = 1f;
            recipeB.canSpoilOnStation = false;

            recipes.allRecipes.Add(recipeA);
            recipes.allRecipes.Add(recipeB);
            recipes.UnlockRecipe(recipeA.recipeID);
            recipes.UnlockRecipe(recipeB.recipeID);
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = previousTimeScale;
            if (orderBoard != null) orderBoard.Shutdown();
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
            foreach (KeyValuePair<PropertyInfo, object> entry in previousProperties)
            {
                entry.Key.SetValue(null, entry.Value);
            }
            previousProperties.Clear();
        }

        [Test]
        public void CancelDuringPreparation_ResetsStationToIdleWithoutConsumingIngredients()
        {
            inventory.AddItem(ingredient.ingredientID, 2);

            Assert.IsTrue(station.ReservePreparation(playerActor, recipeA));
            Assert.AreEqual(StationState.Preparing, station.currentState);
            station.ArriveForPreparation(playerActor);
            SetPrivateField(station, "nextPrepTime", 0f);
            station.AdvancePreparation(0);

            station.ReleaseTask(playerActor);

            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);
            Assert.IsNull(station.currentRecipe);
            Assert.AreEqual(2, inventory.GetItemCount(ingredient.ingredientID));
            Assert.IsTrue(station.CanCook(recipeB, out _));
        }

        [Test]
        public void ClosingCookStationUI_DoesNotCancelActiveStationOrLoseDish()
        {
            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareAndCommit(station, playerActor, recipeA);

            CookStationUI ui = Track(new GameObject("CoccionFlujo_UI")).AddComponent<CookStationUI>();
            SetPrivateField(ui, "targetStation", station);
            SetPrivateField(ui, "selectedRecipe", recipeA);
            ui.Close();

            Assert.AreEqual(StationState.Cooking, station.currentState);
            Assert.AreSame(recipeA, station.currentRecipe);

            station.AdvanceSuspendedTime(recipeA.cookTimeSeconds);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.FinishedDish);
            createdObjects.Add(station.FinishedDish.gameObject);
        }

        [Test]
        public void Burn_RespectsPause_AndMarksDishUnusableAfterGrace()
        {
            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareAndCommit(station, playerActor, recipeA);
            station.AdvanceSuspendedTime(recipeA.cookTimeSeconds);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            DishInstance dish = station.FinishedDish;
            Assert.IsNotNull(dish);
            createdObjects.Add(dish.gameObject);

            Time.timeScale = 0f;
            InvokeNonPublic(station, "Update");
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.AreEqual(0f, station.readyElapsed, 0.001f);

            Time.timeScale = 1f;
            station.AdvanceSuspendedTime(station.GraceSeconds);
            Assert.AreEqual(StationState.Burnt, station.currentState);
            Assert.IsFalse(dish.isCooked);
        }

        [Test]
        public void OrderBoard_MarksSingleOrderReadyOnDishReady_AndRevertsIfBurnt()
        {
            Table table = Track(new GameObject("CoccionFlujo_Table")).AddComponent<Table>();
            CustomerController cust1 = CreateWaitingCustomer("Cust1", recipeA, 30f, table);
            CustomerController cust2 = CreateWaitingCustomer("Cust2", recipeA, 50f, table);
            table.RegisterDinerOrder(cust1, recipeA);
            table.RegisterDinerOrder(cust2, recipeA);
            GameEvents.TriggerCustomerOrdered(cust1);
            GameEvents.TriggerCustomerOrdered(cust2);

            inventory.AddItem(ingredient.ingredientID, 2);
            PrepareAndCommit(station, playerActor, recipeA);
            station.AdvanceSuspendedTime(recipeA.cookTimeSeconds);
            DishInstance dish = station.FinishedDish;
            Assert.IsNotNull(dish);
            createdObjects.Add(dish.gameObject);

            // Second DishReady for the exact same DishInstance (e.g. counter placement) must not mark a second order Ready.
            GameEvents.TriggerDishReady(dish);

            Assert.IsTrue(orderBoard.TryGetOrder(table, cust1, recipeA, out OrderBoardService.ActiveOrderInfo info1));
            Assert.IsTrue(orderBoard.TryGetOrder(table, cust2, recipeA, out OrderBoardService.ActiveOrderInfo info2));
            Assert.AreEqual(OrderBoardService.OrderState.Ready, info1.state);
            Assert.AreEqual(OrderBoardService.OrderState.Pending, info2.state);

            station.AdvanceSuspendedTime(station.GraceSeconds);
            Assert.AreEqual(StationState.Burnt, station.currentState);
            Assert.IsTrue(orderBoard.TryGetOrder(table, cust1, recipeA, out OrderBoardService.ActiveOrderInfo afterBurn));
            Assert.AreEqual(OrderBoardService.OrderState.Pending, afterBurn.state);
        }

        [Test]
        public void CustomerAndTable_RejectWrongRecipe_AndAcceptMatchingRecipe()
        {
            Table table = Track(new GameObject("CoccionFlujo_ServeTable")).AddComponent<Table>();
            CustomerController customer = CreateWaitingCustomer("CustMatch", recipeA, 45f, table);
            table.RegisterDinerOrder(customer, recipeA);

            DishInstance wrongDish = Track(new GameObject("WrongDish")).AddComponent<DishInstance>();
            wrongDish.Setup(recipeB);
            DishInstance rightDish = Track(new GameObject("RightDish")).AddComponent<DishInstance>();
            rightDish.Setup(recipeA);

            Assert.IsFalse(customer.ReceiveDishFrom(wrongDish, null));
            Assert.IsFalse(table.FulfillDinerOrder(table.pendingDinerOrders[0], wrongDish));
            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState);

            Assert.IsTrue(customer.ReceiveDishFrom(rightDish, null));
            Assert.AreEqual(CustomerState.Eating, customer.currentState);
            Assert.IsTrue(table.pendingDinerOrders[0].isServed);
        }

        private void PrepareAndCommit(CookingStation targetStation, KitchenActor actor, RecipeSO recipe)
        {
            Assert.IsTrue(targetStation.CanCook(recipe, out string reason), $"CanCook failed: {reason}");
            Assert.IsTrue(targetStation.ReservePreparation(actor, recipe));
            targetStation.ArriveForPreparation(actor);
            for (int step = 0; step < targetStation.PreparationStepCount; step++)
            {
                SetPrivateField(targetStation, "nextPrepTime", 0f);
                targetStation.AdvancePreparation(step);
            }
            Assert.IsTrue(targetStation.CommitCooking(actor));
        }

        private CustomerController CreateWaitingCustomer(string name, RecipeSO ordered, float patience, Table assignedTable)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            InvokeNonPublic(customer, "Awake");
            customer.assignedTable = assignedTable;
            customer.orderedDish = ordered;
            customer.maxPatience = 60f;
            customer.currentPatience = patience;
            customer.currentState = CustomerState.WaitingForFood;
            return customer;
        }

        private void SaveStaticProperty(System.Type type, string propertyName, object newValue)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Static);
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} not found");
            previousProperties[prop] = prop.GetValue(null);
            prop.SetValue(null, newValue);
        }

        private static void InvokeNonPublic(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Method {methodName} not found on {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Field {fieldName} not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }
    }
}
#endif
