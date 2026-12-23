#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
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
            service.Initialize();
            table = Track(new GameObject("OrderBoard_Table")).AddComponent<Table>();
            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_order_board";
            recipe.recipeName = "Pedido pizarra";
        }

        [TearDown]
        public void TearDown()
        {
            if (service != null) service.Shutdown();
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
        public void T8_Projection_ShowsReservationAndHidesServedTicketUntilPayment()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_State", recipe, 40f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);
            Table.DinerOrderInfo source = table.pendingDinerOrders[0];

            source.isDeliveryReserved = true;
            var cooking = service.GetActiveOrders()[0];
            Assert.AreEqual(OrderBoardService.OrderState.Cooking, cooking.state);

            source.isServed = true;
            Assert.AreEqual(0, service.GetActiveOrders().Count);
            Assert.AreEqual(OrderBoardService.OrderState.Cooking, cooking.state);
            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo projection));
            Assert.AreEqual(OrderBoardService.OrderState.Pending, projection.state);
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
                service.Initialize();
                service.Initialize();
                GameEvents.TriggerCustomerOrdered(customer);
                Assert.AreEqual(1, notifications);
            }
            finally
            {
                OrderBoardService.OnOrdersChanged -= listener;
            }
        }

        [Test]
        public void T10_RestoredWaitingDiner_RebuildsBoardEntryWithoutRepublishingOrderEvent()
        {
            CustomerController customer = CreateWaitingCustomer("Board_Customer_Resume", recipe, 42f);
            table.RegisterDinerOrder(customer, recipe);

            int orderedEvents = 0;
            int finalizedEvents = 0;
            OrderBoardService.OrderOutcome lastOutcome = null;
            System.Action<object> orderedListener = _ => orderedEvents++;
            System.Action<OrderBoardService.OrderOutcome> finalizedListener = outcome =>
            {
                finalizedEvents++;
                lastOutcome = outcome;
            };
            GameEvents.OnCustomerOrdered += orderedListener;
            OrderBoardService.OnOrderFinalized += finalizedListener;
            try
            {
                Assert.IsFalse(service.RestoreOrderFromTable(null, customer, recipe));
                Assert.IsFalse(service.RestoreOrderFromTable(table, customer, null));

                bool restored = service.RestoreOrderFromTable(table, customer, recipe);

                Assert.IsTrue(restored);
                Assert.AreEqual(0, orderedEvents);
                List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
                Assert.AreEqual(1, active.Count);
                Assert.AreEqual(customer.CustomerSessionId, active[0].customerSessionId);
                Assert.AreEqual($"{customer.CustomerSessionId}_{recipe.recipeID}", active[0].orderId);

                GameEvents.TriggerCustomerServed(customer, true);

                Assert.AreEqual(1, finalizedEvents);
                Assert.IsNotNull(lastOutcome);
                Assert.IsTrue(lastOutcome.served);
                Assert.AreEqual($"{customer.CustomerSessionId}_{recipe.recipeID}", lastOutcome.outcomeId);
                Assert.AreEqual(0, service.GetActiveOrders().Count);
            }
            finally
            {
                GameEvents.OnCustomerOrdered -= orderedListener;
                OrderBoardService.OnOrderFinalized -= finalizedListener;
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void T11_ReceiveDish_QueriesBeforePayment_FinalizesExactlyOnce(bool restored)
        {
            var customer = CreateWaitingCustomer("Board_Delivery", recipe, 42f);
            table.RegisterDinerOrder(customer, recipe);
            if (restored) Assert.IsTrue(service.RestoreOrderFromTable(table, customer, recipe));
            else GameEvents.TriggerCustomerOrdered(customer);

            var dish = Track(new GameObject("Board_Dish")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            var outcomes = new List<OrderBoardService.OrderOutcome>();
            OrderBoardService.OnOrderFinalized += outcomes.Add;
            try
            {
                string orderId = service.GetActiveOrders().Single().orderId;
                Assert.IsTrue(customer.ReceiveDish(dish));
                Assert.AreEqual(CustomerState.Eating, customer.currentState);
                Assert.IsTrue(table.pendingDinerOrders.Single().isServed);
                Assert.AreSame(dish, table.pendingDinerOrders.Single().deliveredDish);
                Assert.IsEmpty(service.GetActiveOrders());
                Assert.IsEmpty(service.GetActiveOrders());
                Assert.IsEmpty(outcomes);

                GameEvents.TriggerCustomerServed(customer, true);
                Assert.AreEqual(1, outcomes.Count);
                Assert.IsTrue(outcomes[0].served);
                Assert.AreEqual(orderId, outcomes[0].outcomeId);
                GameEvents.TriggerCustomerServed(customer, true);
                GameEvents.TriggerCustomerLeft(customer);
                Assert.AreEqual(1, outcomes.Count);
                Assert.IsEmpty(service.GetActiveOrders());
            }
            finally
            {
                OrderBoardService.OnOrderFinalized -= outcomes.Add;
            }
        }

        [Test]
        public void T12_LateInitialization_RecoversPendingOrdersWithoutRepublishing()
        {
            service.Shutdown();
            var customer = CreateWaitingCustomer("Board_EarlyResume", recipe, 40f);
            table.RegisterDinerOrder(customer, recipe);
            int orderedEvents = 0;
            System.Action<object> listener = _ => orderedEvents++;
            GameEvents.OnCustomerOrdered += listener;
            try
            {
                service.Initialize();
                service.Initialize();
                Assert.AreSame(customer, service.GetActiveOrders().Single().customer);
                Assert.AreEqual(0, orderedEvents);
            }
            finally
            {
                GameEvents.OnCustomerOrdered -= listener;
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
    }
}
#endif
