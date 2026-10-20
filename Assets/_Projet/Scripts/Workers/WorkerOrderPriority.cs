using System.Collections.Generic;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Workers
{
    public static class WorkerOrderPriority
    {
        public static bool IsActionable(Table.DinerOrderInfo order)
        {
            return order != null
                && !order.isServed
                && !order.isDeliveryReserved
                && order.recipe != null
                && order.customer != null
                && order.customer.currentState == CustomerState.WaitingForFood;
        }

        public static int Compare(Table.DinerOrderInfo left, Table.DinerOrderInfo right)
        {
            bool leftValid = IsActionable(left);
            bool rightValid = IsActionable(right);
            if (leftValid != rightValid) return leftValid ? -1 : 1;
            if (!leftValid) return 0;

            int urgency = PatienceRatio(left.customer).CompareTo(PatienceRatio(right.customer));
            if (urgency != 0) return urgency;

            int starvation = WaitedSeconds(right.customer).CompareTo(WaitedSeconds(left.customer));
            if (starvation != 0) return starvation;

            return string.CompareOrdinal(left.customer.CustomerSessionId, right.customer.CustomerSessionId);
        }

        public static void Sort(List<Table.DinerOrderInfo> orders)
        {
            orders?.Sort(Compare);
        }

        private static float PatienceRatio(CustomerController customer)
        {
            if (customer == null || customer.maxPatience <= 0f) return 0f;
            return UnityEngine.Mathf.Clamp01(customer.currentPatience / customer.maxPatience);
        }

        private static float WaitedSeconds(CustomerController customer)
        {
            if (customer == null) return 0f;
            return UnityEngine.Mathf.Max(0f, customer.maxPatience - customer.currentPatience);
        }
    }
}
