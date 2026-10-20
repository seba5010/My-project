#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_003_OC")]
    [Category("VDC_ORD_009_OC")]
    public sealed class OrderBoardServiceEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private OrderBoardService service;
        private Table table;
        private RecipeSO recipe;

        [SetUp]
        public void SetUp()
        {
            service = Track(new GameObject("OrderBoardService_Test")).AddComponent<OrderBoardService>();
            InvokeLifecycle(service, "OnEnable");
            table = Track(new GameObject("OrderBoard_Table")).AddComponent<Table>();
            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_order_board";
            recipe.recipeName = "Pedido pizarra";
        }

        [TearDown]
        public void TearDown()
        {
            if (service != null) InvokeLifecycle(service, "OnDisable");
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
        }

        [Test]
        public void T1_OrderEvent_CreatesOneProjectionWithStableSessionIdentity()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_A", recipe, 50f);
            table.RegisterDinerOrder(customer, recipe);

            GameEvents.TriggerCustomerOrdered(customer);

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual(customer.CustomerSessionId, active[0].customerSessionId);
            Assert.AreEqual($"{customer.CustomerSessionId}_{recipe.recipeID}", active[0].orderId);
            Assert.AreSame(table, active[0].table);
            Assert.AreSame(customer, active[0].customer);
            Assert.AreSame(recipe, active[0].recipe);
        }

        [Test]
        public void T2_DuplicateOrderEvent_UpdatesProjectionWithoutDuplicatingIt()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Duplicate", recipe, 45f);
            table.RegisterDinerOrder(customer, recipe);

            GameEvents.TriggerCustomerOrdered(customer);
            customer.currentPatience = 30f;
            GameEvents.TriggerCustomerOrdered(customer);

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual(30f, active[0].patienceRemaining);
        }

        [Test]
        public void T3_IdenticalRecipesForTwoCustomers_KeepIndependentOrderIds()
        {
            CustomerController customerA = CreateWaitingCustomer("Board_Customer_Group_A", recipe, 60f);
            CustomerController customerB = CreateWaitingCustomer("Board_Customer_Group_B", recipe, 60f);
            table.RegisterDinerOrder(customerA, recipe);
            table.RegisterDinerOrder(customerB, recipe);

            GameEvents.TriggerCustomerOrdered(customerA);
            GameEvents.TriggerCustomerOrdered(customerB);

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreEqual(2, active.Count);
            Assert.AreEqual(2, active.Select(order => order.orderId).Distinct().Count());
            Assert.AreEqual(2, active.Select(order => order.customerSessionId).Distinct().Count());
        }

        [Test]
        public void T4_Query_RefreshesPatienceAndSortsMostUrgentFirst()
        {
            CustomerController calm = CreateWaitingCustomer("Board_Customer_Calm", recipe, 60f);
            CustomerController urgent = CreateWaitingCustomer("Board_Customer_Urgent", recipe, 60f);
            table.RegisterDinerOrder(calm, recipe);
            table.RegisterDinerOrder(urgent, recipe);
            GameEvents.TriggerCustomerOrdered(calm);
            GameEvents.TriggerCustomerOrdered(urgent);

            calm.currentPatience = 40f;
            urgent.currentPatience = 5f;

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreSame(urgent, active[0].customer);
            Assert.AreEqual(5f, active[0].patienceRemaining);
            Assert.AreEqual("00:05", active[0].PatienceTimeText);
        }

        [Test]
        public void T5_FailedOrder_IsCancelledEvenAfterTableTicketWasRemoved()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Timeout", recipe, 0f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);
            table.RemoveDinerOrder(customer);

            GameEvents.TriggerCustomerServed(customer, false);

            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo projection));
            Assert.AreEqual(OrderBoardService.OrderState.Cancelled, projection.state);
        }

        [Test]
        public void T6_CustomerLeftThenPoolReuse_CreatesANewNonCollidingOrder()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Pool", recipe, 60f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);
            string firstOrderId = service.GetActiveOrders()[0].orderId;

            GameEvents.TriggerCustomerLeft(customer);
            customer.OnReturnToPool();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreEqual(1, active.Count);
            Assert.AreNotEqual(firstOrderId, active[0].orderId);
        }

        [Test]
        public void T7_SuccessEvent_IsIdempotentAndRemovesOrderFromActiveView()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Served", recipe, 35f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            GameEvents.TriggerCustomerServed(customer, true);
            GameEvents.TriggerCustomerServed(customer, true);

            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo projection));
            Assert.AreEqual(OrderBoardService.OrderState.Delivered, projection.state);
        }

        [Test]
        public void T8_Projection_DerivesCookingAndDeliveredStatesFromTableOrder()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_State", recipe, 40f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);
            Table.DinerOrderInfo source = table.pendingDinerOrders[0];

            source.isDeliveryReserved = true;
            Assert.AreEqual(OrderBoardService.OrderState.Cooking, service.GetActiveOrders()[0].state);

            source.isServed = true;
            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo projection));
            Assert.AreEqual(OrderBoardService.OrderState.Delivered, projection.state);
        }

        [Test]
        public void T9_ReenablingService_DoesNotDuplicateEventSubscriptions()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Subscription", recipe, 55f);
            table.RegisterDinerOrder(customer, recipe);
            int notifications = 0;
            System.Action listener = () => notifications++;
            OrderBoardService.OnOrdersChanged += listener;
            try
            {
                InvokeLifecycle(service, "OnEnable");
                InvokeLifecycle(service, "OnEnable");
                GameEvents.TriggerCustomerOrdered(customer);
                Assert.AreEqual(1, notifications);
            }
            finally
            {
                OrderBoardService.OnOrdersChanged -= listener;
            }
        }

        private CustomerController CreateWaitingCustomer(string name, RecipeSO orderedRecipe, float patience)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = orderedRecipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = patience;
            return customer;
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName}.");
            method.Invoke(target, null);
        }
    }
}
#endif
