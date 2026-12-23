#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_002_OC")]
    public sealed class OrderLifecycleEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private Table table;
        private RecipeSO recipeA;
        private RecipeSO recipeB;

        [SetUp]
        public void SetUp()
        {
            table = Track(new GameObject("OrderLifecycle_Table")).AddComponent<Table>();
            recipeA = CreateRecipe("rec_order_a", "Pedido A");
            recipeB = CreateRecipe("rec_order_b", "Pedido B");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) UnityEngine.Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_RegisteringSameCustomerTwice_KeepsExactlyOneActiveOrder()
        {
            CustomerController customer = CreateCustomer("Customer_Unique");

            table.RegisterDinerOrder(customer, recipeA);
            table.RegisterDinerOrder(customer, recipeB);

            Assert.AreEqual(1, table.pendingDinerOrders.Count);
            Assert.AreSame(recipeB, table.pendingDinerOrders[0].recipe);
            Assert.IsFalse(table.pendingDinerOrders[0].isServed);
            Assert.AreEqual(TableState.WaitingFood, table.tableState);
        }

        [Test]
        public void T2_OrderEvent_IsPublishedOnlyOncePerPoolAppearance()
        {
            CustomerController customer = CreateCustomer("Customer_Event");
            customer.currentState = CustomerState.WaitingForFood;
            customer.orderedDish = recipeA;
            int eventCount = 0;
            Action<object> listener = emitted =>
            {
                if (ReferenceEquals(emitted, customer)) eventCount++;
            };
            GameEvents.OnCustomerOrdered += listener;
            try
            {
                InvokePrivate(customer, "PublishOrderEventOnce");
                InvokePrivate(customer, "PublishOrderEventOnce");
                Assert.AreEqual(1, eventCount);

                customer.OnSpawnFromPool();
                customer.currentState = CustomerState.WaitingForFood;
                InvokePrivate(customer, "PublishOrderEventOnce");
                Assert.AreEqual(2, eventCount);
            }
            finally
            {
                GameEvents.OnCustomerOrdered -= listener;
            }
        }

        [Test]
        public void T3_Patience_UsesScaledDeltaClampsAtZeroAndTimesOutOnce()
        {
            // L4-12: desde L3-11 el desgaste de paciencia se multiplica por la franja horaria
            // (DayPhaseSchedule.GetPatienceDecayMultiplier). Sin reloj, GetCurrentHour devuelve 12:00
            // (almuerzo, x1.15). Este test valida delta escalado, tope en cero y timeout único, así que
            // fija un reloj en 09:00 (franja neutra x1.0) para ser determinista.
            PropertyInfo clockInstanceProp = typeof(VillaDelChef.Managers.WorldClockManager).GetProperty("Instance",
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(clockInstanceProp, "WorldClockManager.Instance not found");
            var previousClock = VillaDelChef.Managers.WorldClockManager.Instance;
            var clock = Track(new GameObject("OrderLifecycle_NeutralClock")).AddComponent<VillaDelChef.Managers.WorldClockManager>();
            FieldInfo clockMinutesField = typeof(VillaDelChef.Managers.WorldClockManager)
                .GetField("currentMinutesOfDay", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(clockMinutesField, "WorldClockManager.currentMinutesOfDay not found");
            clockMinutesField.SetValue(clock, 9 * 60);
            clockInstanceProp.SetValue(null, clock);
            try
            {
                Assert.AreEqual(1f, VillaDelChef.Environment.DayPhaseSchedule.GetPatienceDecayMultiplier(
                    VillaDelChef.Environment.DayPhaseSchedule.GetCurrentHour()), 0.0001f,
                    "El reloj del test debe estar en una franja neutra.");

                CustomerController customer = CreateCustomer("Customer_Patience");
                customer.currentState = CustomerState.WaitingForFood;
                customer.maxPatience = 10f;
                customer.currentPatience = 10f;

                Assert.IsFalse(customer.AdvancePatience(0f));
                Assert.AreEqual(10f, customer.currentPatience);
                Assert.IsFalse(customer.AdvancePatience(3f));
                Assert.AreEqual(7f, customer.currentPatience);
                Assert.IsTrue(customer.AdvancePatience(20f));
                Assert.AreEqual(0f, customer.currentPatience);
                Assert.IsFalse(customer.AdvancePatience(1f));
                Assert.AreEqual(0f, customer.currentPatience);
            }
            finally
            {
                clockInstanceProp.SetValue(null, previousClock);
            }
        }

        [Test]
        public void T4_WrongDish_IsRejectedWithoutServingOrChangingTheOrder()
        {
            CustomerController customer = CreateWaitingCustomer("Customer_Wrong", recipeA);
            table.RegisterDinerOrder(customer, recipeA);
            DishInstance wrongDish = CreateDish("WrongDish", recipeB);
            LogAssert.Expect(LogType.Warning, "[CustomerController] Pedido no coincide. Esperado: rec_order_a, Recibido: rec_order_b");

            Assert.IsFalse(customer.ReceiveDish(wrongDish));

            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState);
            Assert.IsNull(customer.personalDish);
            Assert.IsFalse(table.pendingDinerOrders[0].isServed);
            Assert.IsNull(table.servedDish);
        }

        [Test]
        public void T5_ExplicitCustomerTarget_NeverRedirectsWrongDishToAnotherDiner()
        {
            CustomerController customerA = CreateWaitingCustomer("Customer_TargetA", recipeA);
            CustomerController customerB = CreateWaitingCustomer("Customer_TargetB", recipeB);
            table.RegisterDinerOrder(customerA, recipeA);
            table.RegisterDinerOrder(customerB, recipeB);
            DishInstance dishB = CreateDish("Dish_TargetedWrong", recipeB);
            LogAssert.Expect(LogType.Warning, "[Table] El plato no coincide con ningun pedido pendiente; la mesa lo rechazo.");

            table.PlaceDish(dishB, customerA);

            Assert.IsFalse(table.pendingDinerOrders[0].isServed);
            Assert.IsFalse(table.pendingDinerOrders[1].isServed);
            Assert.IsNull(table.servedDish);
            Assert.AreEqual(TableState.WaitingFood, table.tableState);
        }

        [Test]
        public void T6_IdenticalRecipes_AreResolvedByExactCustomerIdentity()
        {
            CustomerController customerA = CreateWaitingCustomer("Customer_SameA", recipeA);
            CustomerController customerB = CreateWaitingCustomer("Customer_SameB", recipeA);
            table.RegisterDinerOrder(customerA, recipeA);
            table.RegisterDinerOrder(customerB, recipeA);
            DishInstance dish = CreateDish("Dish_SameRecipe", recipeA);

            table.PlaceDish(dish, customerB);

            Table.DinerOrderInfo orderA = table.pendingDinerOrders.Find(order => order.customer == customerA);
            Table.DinerOrderInfo orderB = table.pendingDinerOrders.Find(order => order.customer == customerB);
            Assert.IsFalse(orderA.isServed);
            Assert.IsTrue(orderB.isServed);
            Assert.AreSame(dish, customerB.personalDish);
            Assert.IsNull(customerA.personalDish);
            Assert.AreEqual(TableState.WaitingFood, table.tableState);
        }

        [Test]
        public void T7_GroupOfFour_KeepsIndependentSubordersAfterOneServing()
        {
            var customers = new List<CustomerController>();
            for (int index = 0; index < 4; index++)
            {
                RecipeSO recipe = index % 2 == 0 ? recipeA : recipeB;
                CustomerController customer = CreateWaitingCustomer("Customer_Group_" + index, recipe);
                customers.Add(customer);
                table.RegisterDinerOrder(customer, recipe);
            }

            DishInstance dish = CreateDish("Dish_Group_One", recipeB);
            table.PlaceDish(dish, customers[3]);

            Assert.AreEqual(4, table.pendingDinerOrders.Count);
            Assert.AreEqual(1, table.pendingDinerOrders.Count(order => order.isServed));
            Assert.AreEqual(3, table.pendingDinerOrders.Count(order => !order.isServed));
            Assert.AreEqual(TableState.WaitingFood, table.tableState);
        }

        [Test]
        public void T8_PoolReuse_RemovesOldTicketAndResetsTransientOrderState()
        {
            CustomerController customer = CreateWaitingCustomer("Customer_Pool", recipeA);
            customer.maxPatience = 45f;
            customer.currentPatience = 0f;
            customer.isPartyMember = true;
            table.ReserveForCustomer(customer);
            table.RegisterDinerOrder(customer, recipeA);
            customer.EnsureOrderBubbleVisual();
            customer.orderBubble.SetActive(true);

            customer.OnReturnToPool();

            Assert.AreEqual(0, table.pendingDinerOrders.Count);
            Assert.IsNull(customer.assignedTable);
            Assert.IsNull(customer.orderedDish);
            Assert.AreEqual(45f, customer.currentPatience);
            Assert.IsFalse(customer.isPartyMember);
            Assert.IsFalse(customer.orderBubble.activeSelf);

            customer.OnSpawnFromPool();
            customer.currentState = CustomerState.WaitingForFood;
            customer.assignedTable = table;
            customer.orderedDish = recipeB;
            table.RegisterDinerOrder(customer, recipeB);

            Assert.AreEqual(1, table.pendingDinerOrders.Count);
            Assert.AreSame(recipeB, table.pendingDinerOrders[0].recipe);
        }

        [Test]
        public void T9_FulfillOrder_RejectsWrongDishAndDuplicateCommit()
        {
            CustomerController customer = CreateWaitingCustomer("Customer_Fulfill", recipeA);
            table.RegisterDinerOrder(customer, recipeA);
            Table.DinerOrderInfo order = table.pendingDinerOrders[0];
            DishInstance wrongDish = CreateDish("Dish_FulfillWrong", recipeB);
            DishInstance correctDish = CreateDish("Dish_FulfillCorrect", recipeA);

            Assert.IsFalse(table.FulfillDinerOrder(order, wrongDish));
            Assert.IsTrue(table.FulfillDinerOrder(order, correctDish));
            Assert.IsFalse(table.FulfillDinerOrder(order, correctDish));
            Assert.IsTrue(order.isServed);
            Assert.AreSame(correctDish, order.deliveredDish);
        }

        [Test]
        public void T10_PoolReuse_ResetsPrivateOrderAndIdentityState()
        {
            CustomerController customer = CreateWaitingCustomer("Customer_PrivateReset", recipeA);
            string previousSession = customer.CustomerSessionId;
            SetPrivateField(customer, "orderTaken", true);

            customer.OnReturnToPool();

            Assert.IsFalse(GetPrivateField<bool>(customer, "orderTaken"));
            Assert.IsNull(customer.assignedTable);
            Assert.IsNull(customer.orderedDish);

            customer.OnSpawnFromPool();

            Assert.AreEqual(CustomerState.Entering, customer.currentState);
            Assert.IsFalse(GetPrivateField<bool>(customer, "orderTaken"));
            Assert.AreNotEqual(previousSession, customer.CustomerSessionId,
                "Cada aparición debe usar un token transaccional nuevo.");
        }

        [Test]
        public void T11_ObjectPool_PrewarmAndDoubleReturnAreIdempotent()
        {
            var poolObject = Track(new GameObject("ObjectPool_Test"));
            var pool = poolObject.AddComponent<ObjectPoolManager>();
            var prefab = Track(new GameObject("CustomerPoolPrefab"));
            prefab.AddComponent<CustomerController>();

            pool.Prewarm("Customers", prefab, 2);
            pool.Prewarm("Customers", prefab, 2);
            Assert.AreEqual(2, pool.GetAvailableCount("Customers"),
                "Prewarm repetido no debe inflar el pool.");

            GameObject first = pool.Spawn("Customers", Vector3.zero, Quaternion.identity, prefab);
            Assert.IsNotNull(first);
            Assert.AreEqual(1, pool.GetAvailableCount("Customers"));

            pool.Despawn("Customers", first);
            pool.Despawn("Customers", first);
            Assert.AreEqual(2, pool.GetAvailableCount("Customers"),
                "Un retorno duplicado no puede encolar dos veces la misma instancia.");

            GameObject reusedA = pool.Spawn("Customers", Vector3.zero, Quaternion.identity, prefab);
            GameObject reusedB = pool.Spawn("Customers", Vector3.one, Quaternion.identity, prefab);
            Assert.AreNotSame(reusedA, reusedB);
            pool.Despawn("Customers", reusedA);
            pool.Despawn("Customers", reusedB);
        }

        private CustomerController CreateCustomer(string name)
        {
            return Track(new GameObject(name)).AddComponent<CustomerController>();
        }

        private CustomerController CreateWaitingCustomer(string name, RecipeSO recipe)
        {
            CustomerController customer = CreateCustomer(name);
            customer.currentState = CustomerState.WaitingForFood;
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.maxPatience = 60f;
            customer.currentPatience = 60f;
            return customer;
        }

        private RecipeSO CreateRecipe(string id, string displayName)
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = displayName;
            recipe.sellPrice = 100;
            return recipe;
        }

        private DishInstance CreateDish(string name, RecipeSO recipe)
        {
            DishInstance dish = Track(new GameObject(name)).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            return dish;
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontro el metodo interno " + methodName + ".");
            method.Invoke(target, null);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontró el campo interno " + fieldName + ".");
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontró el campo interno " + fieldName + ".");
            return (T)field.GetValue(target);
        }
    }
}
#endif
