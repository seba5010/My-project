#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_012_OC")]
    public sealed class WorkerOrderPriorityEditModeTests
    {
        private readonly List<Object> tracked = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in tracked)
                if (item != null) Object.DestroyImmediate(item);
            tracked.Clear();
        }

        [Test]
        public void UrgentActionableTicketRanksFirst()
        {
            Table.DinerOrderInfo calm = CreateOrder(45f, 60f);
            Table.DinerOrderInfo urgent = CreateOrder(8f, 60f);
            var orders = new List<Table.DinerOrderInfo> { calm, urgent };

            WorkerOrderPriority.Sort(orders);

            Assert.AreSame(urgent, orders[0]);
        }

        [Test]
        public void LongerWaitingTicketBreaksEqualRatioTie()
        {
            Table.DinerOrderInfo shortWait = CreateOrder(30f, 60f);
            Table.DinerOrderInfo longWait = CreateOrder(60f, 120f);
            var orders = new List<Table.DinerOrderInfo> { shortWait, longWait };

            WorkerOrderPriority.Sort(orders);

            Assert.AreSame(longWait, orders[0]);
        }

        [Test]
        public void ServedReservedAndLeavingTicketsAreNotActionable()
        {
            Table.DinerOrderInfo served = CreateOrder(5f, 60f);
            served.isServed = true;
            Table.DinerOrderInfo reserved = CreateOrder(5f, 60f);
            reserved.isDeliveryReserved = true;
            Table.DinerOrderInfo leaving = CreateOrder(5f, 60f);
            leaving.customer.currentState = CustomerState.Leaving;

            Assert.IsFalse(WorkerOrderPriority.IsActionable(served));
            Assert.IsFalse(WorkerOrderPriority.IsActionable(reserved));
            Assert.IsFalse(WorkerOrderPriority.IsActionable(leaving));
        }

        [Test]
        public void ActionableTicketRanksBeforeZombieTicket()
        {
            Table.DinerOrderInfo zombie = CreateOrder(1f, 60f);
            zombie.customer.currentState = CustomerState.Leaving;
            Table.DinerOrderInfo valid = CreateOrder(50f, 60f);
            var orders = new List<Table.DinerOrderInfo> { zombie, valid };

            WorkerOrderPriority.Sort(orders);

            Assert.AreSame(valid, orders[0]);
        }

        private Table.DinerOrderInfo CreateOrder(float currentPatience, float maxPatience)
        {
            var customerObject = Track(new GameObject("Customer_OrderPriority"));
            var customer = customerObject.AddComponent<CustomerController>();
            customer.currentState = CustomerState.WaitingForFood;
            customer.currentPatience = currentPatience;
            customer.maxPatience = maxPatience;

            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_priority_" + tracked.Count;
            return new Table.DinerOrderInfo { customer = customer, recipe = recipe };
        }

        private T Track<T>(T item) where T : Object
        {
            tracked.Add(item);
            return item;
        }
    }
}
#endif
