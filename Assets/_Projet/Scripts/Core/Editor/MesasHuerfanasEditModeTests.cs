#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class MesasHuerfanasEditModeTests
    {
        private Table table;
        private FurnitureSO furniture;

        [SetUp]
        public void SetUp()
        {
            table = new GameObject("MesasHuerfanas_Table").AddComponent<Table>();
            furniture = ScriptableObject.CreateInstance<FurnitureSO>();
            furniture.maxDinersCapacity = 2;
            table.furnitureData = furniture;
        }

        private T CreateChild<T>() where T : Component
        {
            var child = new GameObject(typeof(T).Name);
            child.transform.SetParent(table.transform, false);
            return child.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(table.gameObject);
            Object.DestroyImmediate(furniture);
        }

        [Test]
        public void CancelCustomer_OnlyOwnerReleasesOrderTaking()
        {
            var customer = CreateChild<CustomerController>();
            table.ReserveForCustomer(customer);
            table.isOrderTakingReserved = true;

            table.CancelCustomerReservation(CreateChild<CustomerController>());
            Assert.IsTrue(table.isOrderTakingReserved);
            Assert.AreSame(customer, table.currentCustomer);

            table.CancelCustomerReservation(customer);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
        }

        [Test]
        public void CancelParty_OnlyOwnerReleasesOrderTaking()
        {
            var party = CreateChild<CustomerPartyController>();
            for (int i = 0; i < 2; i++)
            {
                var chair = CreateChild<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }
            Assert.AreEqual(2, table.ReserveForParty(party, 2).Count);
            table.isOrderTakingReserved = true;

            table.CancelPartyReservation(CreateChild<CustomerPartyController>());
            Assert.IsTrue(table.isOrderTakingReserved);
            Assert.AreSame(party, table.currentParty);

            table.CancelPartyReservation(party);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            foreach (var chair in table.chairs) Assert.IsFalse(chair.isOccupied);
        }

        [Test]
        public void MarkDirty_ReleasesOrderTakingAndKeepsTableDirty()
        {
            table.ReserveForCustomer(CreateChild<CustomerController>());
            table.isOrderTakingReserved = true;
            table.MarkDirty();

            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsTrue(table.needsCleaning);
            Assert.AreEqual(TableState.Dirty, table.tableState);
        }

        [Test]
        public void CancelCustomer_DuringCleaning_PreservesCleaningReservation()
        {
            var customer = CreateChild<CustomerController>();
            table.ReserveForCustomer(customer);
            table.isOrderTakingReserved = true;
            table.StartCleaning();
            table.CancelCustomerReservation(customer);

            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsTrue(table.isCleaningReserved);
            Assert.AreEqual(TableState.Cleaning, table.tableState);
        }
    }
}
#endif
