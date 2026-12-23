#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_SERVICE_PARTY_001")]
    public sealed class RestaurantServicePartyEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private Table table;
        private CustomerPartyController party;
        private RecipeSO recipe;
        private object previousEconomyManagerInstance;

        [SetUp]
        public void SetUp()
        {
            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            previousEconomyManagerInstance = economyInstanceField.GetValue(null);

            table = Track(new GameObject("ServiceParty_Table")).AddComponent<Table>();
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.sizeX = furniture.sizeY = 2;
            furniture.maxDinersCapacity = 4;
            table.furnitureData = furniture;
            party = Track(new GameObject("ServiceParty_Group")).AddComponent<CustomerPartyController>();
            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_service_party";
            recipe.recipeName = "Servicio grupal";
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();

            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            economyInstanceField.SetValue(null, previousEconomyManagerInstance);
        }

        [Test]
        public void T1_InsufficientChairs_RejectsReservationWithoutPartialMutation()
        {
            AddChairs(1);
            party.members = CreateCustomers(2);

            List<Chair> reserved = table.ReserveForParty(party, 2);

            Assert.AreEqual(0, reserved.Count);
            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.chairs[0].isOccupied);
        }

        [Test]
        public void T2_ValidReservation_ClaimsExactlyRequestedChairs()
        {
            AddChairs(4);
            party.members = CreateCustomers(3);

            List<Chair> reserved = table.ReserveForParty(party, 3);

            Assert.AreEqual(3, reserved.Count);
            Assert.AreEqual(3, table.chairs.Count(chair => chair.isOccupied));
            Assert.AreSame(party, table.currentParty);
            Assert.IsTrue(table.isReserved);
            Assert.AreEqual(TableState.Reserved, table.tableState);
        }

        [Test]
        public void T3_DuplicateServedNotification_CountsEachMemberOnce()
        {
            party.members = CreateCustomers(2);
            party.targetTable = table;
            table.tableState = TableState.WaitingFood;

            party.NotifyMemberServed(party.members[0]);
            party.NotifyMemberServed(party.members[0]);

            Assert.AreEqual(1, party.dishesServedCount);
            Assert.AreEqual(TableState.WaitingFood, table.tableState);

            party.NotifyMemberServed(party.members[1]);
            Assert.AreEqual(2, party.dishesServedCount);
            Assert.AreEqual(TableState.Eating, table.tableState);
        }

        [Test]
        public void T4_CancelPartyReservation_ReleasesChairsAndRemovesAllPartyTickets()
        {
            AddChairs(4);
            party.members = CreateCustomers(4);
            party.assignedChairs = table.ReserveForParty(party, 4);
            foreach (CustomerController customer in party.members)
            {
                customer.assignedTable = table;
                table.RegisterDinerOrder(customer, recipe);
            }

            table.CancelPartyReservation(party);

            Assert.AreEqual(0, table.pendingDinerOrders.Count);
            Assert.IsFalse(table.isReserved);
            Assert.IsNull(table.currentParty);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsTrue(table.chairs.All(chair => !chair.isOccupied));
        }

        [Test]
        public void T5_CancellingReservation_NeverReopensDirtyTable()
        {
            AddChairs(2);
            party.members = CreateCustomers(2);
            party.assignedChairs = table.ReserveForParty(party, 2);
            table.MarkDirty();

            table.CancelPartyReservation(party);

            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsFalse(table.isReserved);
        }

        [Test]
        public void T6_AllMembersFinished_MarksTableDirtyExactlyOnce()
        {
            AddChairs(2);
            party.members = CreateCustomers(2);
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);
            foreach (CustomerController customer in party.members) customer.currentState = CustomerState.Eating;

            party.NotifyMemberFinishedEating(party.members[0]);
            Assert.IsFalse(party.hasFinishedEating);
            party.NotifyMemberFinishedEating(party.members[1]);
            party.NotifyMemberFinishedEating(party.members[1]);

            Assert.IsTrue(party.hasFinishedEating);
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
        }

        [Test]
        public void T7_CleaningCycle_TransitionsDirtyToCleaningToAvailable()
        {
            table.MarkDirty();
            table.StartCleaning();
            Assert.AreEqual(TableState.Cleaning, table.tableState);
            Assert.IsTrue(table.isCleaningReserved);

            table.FinishCleaning();

            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.AreEqual(0, table.pendingDinerOrders.Count);
        }

        [Test]
        public void T8_PaymentCommit_AllowsOneCommitPerPoolAppearance()
        {
            CustomerController customer = CreateCustomer("ServiceParty_Payer");

            Assert.IsTrue(InvokePaymentCommit(customer));
            Assert.IsFalse(InvokePaymentCommit(customer));

            customer.OnSpawnFromPool();
            Assert.IsTrue(InvokePaymentCommit(customer));
            Assert.IsFalse(InvokePaymentCommit(customer));
        }

        [Test]
        public void T9_OneHundredPartyCycles_SizesOneToFourLeaveNoReservationsOrTickets()
        {
            AddChairs(4);
            for (int cycle = 0; cycle < 100; cycle++)
            {
                int partySize = cycle % 4 + 1;
                party.members = CreateCustomers(partySize);
                List<Chair> reserved = table.ReserveForParty(party, partySize);
                Assert.AreEqual(partySize, reserved.Count, $"Reserva ciclo {cycle}");
                foreach (CustomerController customer in party.members)
                {
                    customer.assignedTable = table;
                    table.RegisterDinerOrder(customer, recipe);
                }

                table.CancelPartyReservation(party);

                Assert.AreEqual(0, table.pendingDinerOrders.Count, $"Tickets ciclo {cycle}");
                Assert.IsTrue(table.chairs.All(chair => !chair.isOccupied), $"Sillas ciclo {cycle}");
                Assert.AreEqual(TableState.Available, table.tableState, $"Estado ciclo {cycle}");
            }
        }

        [Test]
        public void T10_TenServiceTransactions_DeliverPayDirtyAndCleanExactlyOnce()
        {
            for (int cycle = 0; cycle < 10; cycle++)
            {
                CustomerController customer = CreateCustomer($"ServiceParty_Service_{cycle}");
                customer.assignedTable = table;
                customer.orderedDish = recipe;
                customer.currentState = CustomerState.WaitingForFood;
                table.RegisterDinerOrder(customer, recipe);
                DishInstance dish = Track(new GameObject($"ServiceParty_Dish_{cycle}")).AddComponent<DishInstance>();
                dish.recipeData = recipe;
                dish.isCooked = true;

                Assert.IsTrue(customer.ReceiveDish(dish), $"Entrega ciclo {cycle}");
                LogAssert.Expect(LogType.Warning, $"[CustomerController] Cliente no está esperando comida (Estado actual: {CustomerState.Eating}).");
                Assert.IsFalse(customer.ReceiveDish(dish), $"Entrega duplicada ciclo {cycle}");
                Assert.IsTrue(InvokePaymentCommit(customer), $"Pago ciclo {cycle}");
                Assert.IsFalse(InvokePaymentCommit(customer), $"Pago duplicado ciclo {cycle}");
                Assert.AreEqual(1, table.pendingDinerOrders.Count(order => order.isServed));

                table.MarkDirty();
                table.StartCleaning();
                table.FinishCleaning();
                Assert.AreEqual(TableState.Available, table.tableState, $"Limpieza ciclo {cycle}");
                Assert.AreEqual(0, table.pendingDinerOrders.Count, $"Tickets post-limpieza ciclo {cycle}");
            }
        }

        [Test]
        public void T11_OneHundredConsecutiveServiceCycles_FullFlowLeavesNoOrphanReservationsOrDuplicatePayments()
        {
            EconomyManager economy = Track(new GameObject("OneHundredService_Economy")).AddComponent<EconomyManager>();
            MethodInfo awakeMethod = typeof(EconomyManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(awakeMethod, "EconomyManager.Awake method not found");
            awakeMethod.Invoke(economy, null);
            AddChairs(2);
            int initialCoins = economy.Coins;
            int successfulServices = 0;

            for (int cycle = 0; cycle < 100; cycle++)
            {
                CustomerController customer = CreateCustomer($"OneHundredService_Cust_{cycle}");
                customer.assignedTable = table;
                customer.orderedDish = recipe;
                customer.currentState = CustomerState.WaitingForFood;
                table.RegisterDinerOrder(customer, recipe);

                DishInstance dish = Track(new GameObject($"OneHundredService_Dish_{cycle}")).AddComponent<DishInstance>();
                dish.recipeData = recipe;
                dish.isCooked = true;

                // Entrega
                bool delivered = customer.ReceiveDish(dish);
                Assert.IsTrue(delivered, $"Entrega debe ser exitosa en ciclo {cycle}");

                // Cobro
                bool paid = InvokePaymentCommit(customer);
                Assert.IsTrue(paid, $"Pago debe ser exitoso en ciclo {cycle}");
                bool duplicatePaid = InvokePaymentCommit(customer);
                Assert.IsFalse(duplicatePaid, $"Pago duplicado debe ser rechazado en ciclo {cycle}");
                economy.RecordServiceIncome(recipe.sellPrice, 0, 0, 0, customer.name);
                successfulServices++;

                // Transición a mesa sucia y limpieza completa
                table.MarkDirty();
                Assert.IsTrue(table.tableState == TableState.Dirty || table.needsCleaning, $"Mesa debe estar sucia tras comer en ciclo {cycle}");
                table.StartCleaning();
                table.FinishCleaning();

                // Verificaciones post-servicio
                Assert.AreEqual(TableState.Available, table.tableState, $"Mesa debe quedar disponible tras ciclo {cycle}");
                Assert.IsFalse(table.isCleaningReserved, $"isCleaningReserved no debe quedar retenida en ciclo {cycle}");
                Assert.IsFalse(table.isOrderTakingReserved, $"isOrderTakingReserved no debe quedar retenida en ciclo {cycle}");
                Assert.AreEqual(0, table.pendingDinerOrders.Count, $"No deben quedar órdenes huérfanas en ciclo {cycle}");
            }

            Assert.AreEqual(100, successfulServices, "Deben completarse exactamente 100 servicios consecutivos");
            Assert.AreEqual(initialCoins + (100 * recipe.sellPrice), economy.Coins, "El balance final debe reflejar exactamente 100 cobros sin duplicación");
        }

        private List<CustomerController> CreateCustomers(int count)
        {
            var customers = new List<CustomerController>();
            for (int index = 0; index < count; index++) customers.Add(CreateCustomer($"ServiceParty_Customer_{index}_{createdObjects.Count}"));
            return customers;
        }

        private CustomerController CreateCustomer(string name)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            return customer;
        }

        private void AddChairs(int count)
        {
            for (int index = 0; index < count; index++)
            {
                Chair chair = Track(new GameObject($"ServiceParty_Chair_{index}")).AddComponent<Chair>();
                table.chairs.Add(chair);
                chair.attachedTable = table;
            }
        }

        private static bool InvokePaymentCommit(CustomerController customer)
        {
            MethodInfo method = typeof(CustomerController).GetMethod("TryBeginPayment", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            return (bool)method.Invoke(customer, null);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
