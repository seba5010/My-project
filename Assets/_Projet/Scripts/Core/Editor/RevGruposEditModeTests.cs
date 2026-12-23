#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_REV_GRUPOS")]
    public sealed class RevGruposEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private static readonly BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private Table CreateTableWithChairs(int capacity, int chairCount)
        {
            GameObject tableGo = Track(new GameObject($"RevGrupos_Table_Cap{capacity}"));
            Table table = tableGo.AddComponent<Table>();
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"rev_grupos_table_{capacity}";
            if (capacity > 4)
            {
                furniture.sizeX = 4;
                furniture.sizeY = 2;
            }
            else if (capacity > 2)
            {
                furniture.sizeX = 2;
                furniture.sizeY = 2;
            }
            furniture.maxDinersCapacity = capacity;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                GameObject chairGo = Track(new GameObject($"RevGrupos_Chair_{i}"));
                Chair chair = chairGo.AddComponent<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }

            return table;
        }

        private CustomerController CreateCustomer(string name)
        {
            GameObject go = Track(new GameObject(name));
            CustomerController customer = go.AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            return customer;
        }

        private RecipeSO CreateRecipe(string id, int sellPrice)
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = id;
            recipe.sellPrice = sellPrice;
            return recipe;
        }

        [Test]
        public void T1_GroupOnlySitsAtTableWithSufficientCapacity()
        {
            BuildManager build = Track(new GameObject("RevGrupos_Build")).AddComponent<BuildManager>();
            var buildInstanceProp = typeof(BuildManager).GetProperty("Instance");
            Assert.IsNotNull(buildInstanceProp, "BuildManager.Instance property not found");
            buildInstanceProp.SetValue(null, build);
            Table table2 = CreateTableWithChairs(2, 2);
            Table table4 = CreateTableWithChairs(4, 4);
            build.activeFurniture.Add(table2);
            build.activeFurniture.Add(table4);

            Assert.AreSame(table4, CustomerPartyController.FindBestTableForParty(3));
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(5));

            CustomerPartyController party = Track(new GameObject("RevGrupos_Party")).AddComponent<CustomerPartyController>();
            List<Chair> rejected = table2.ReserveForParty(party, 3);
            Assert.AreEqual(0, rejected.Count);
            Assert.IsNull(table2.currentParty);
            Assert.IsFalse(table2.isReserved);
            Assert.AreEqual(TableState.Available, table2.tableState);
        }

        [Test]
        public void T2_EachMemberOrdersAndReceivesOwnDish()
        {
            Table table = CreateTableWithChairs(2, 2);
            CustomerPartyController party = Track(new GameObject("RevGrupos_Party")).AddComponent<CustomerPartyController>();
            CustomerController m1 = CreateCustomer("RevGrupos_M1");
            CustomerController m2 = CreateCustomer("RevGrupos_M2");
            party.members = new List<CustomerController> { m1, m2 };
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);

            RecipeSO r1 = CreateRecipe("rec_a", 1500);
            RecipeSO r2 = CreateRecipe("rec_b", 2000);

            foreach (var (member, chair, recipe) in new[] { (m1, party.assignedChairs[0], r1), (m2, party.assignedChairs[1], r2) })
            {
                member.isPartyMember = true;
                member.partyController = party;
                member.assignedTable = table;
                member.assignedChair = chair;
                member.orderedDish = recipe;
                member.currentState = CustomerState.WaitingForFood;
                table.RegisterDinerOrder(member, recipe);
            }

            DishInstance d1 = Track(new GameObject("Dish_1")).AddComponent<DishInstance>();
            d1.recipeData = r1;
            DishInstance d2 = Track(new GameObject("Dish_2")).AddComponent<DishInstance>();
            d2.recipeData = r2;

            Assert.IsFalse(m1.ReceiveDishFrom(d2, null), "No debe aceptar plato de otro integrante.");
            Assert.IsTrue(m1.ReceiveDishFrom(d1, null));
            Assert.AreEqual(CustomerState.Eating, m1.currentState);
            party.NotifyMemberServed(m1);
            Assert.AreEqual(1, party.dishesServedCount);
            Assert.AreEqual(TableState.WaitingFood, table.tableState);

            Assert.IsTrue(m2.ReceiveDishFrom(d2, null));
            Assert.AreEqual(CustomerState.Eating, m2.currentState);
            party.NotifyMemberServed(m2);
            Assert.AreEqual(2, party.dishesServedCount);
            Assert.AreEqual(TableState.Eating, table.tableState);
        }

        [Test]
        public void T3_EachMemberCommitsPaymentOnce_WithoutDuplicateCharge()
        {
            CustomerController m1 = CreateCustomer("RevGrupos_Pay1");
            CustomerController m2 = CreateCustomer("RevGrupos_Pay2");
            MethodInfo tryBeginPayment = typeof(CustomerController).GetMethod("TryBeginPayment", PrivateInstance);
            Assert.IsNotNull(tryBeginPayment);

            Assert.IsTrue((bool)tryBeginPayment.Invoke(m1, null));
            Assert.IsFalse((bool)tryBeginPayment.Invoke(m1, null));
            Assert.IsTrue((bool)tryBeginPayment.Invoke(m2, null));
            Assert.IsFalse((bool)tryBeginPayment.Invoke(m2, null));
        }

        [Test]
        public void T4_PatienceDisband_ReleasesTableAndMarksDirtyOnlyIfServed()
        {
            Table cleanTable = CreateTableWithChairs(2, 2);
            CustomerPartyController unservedParty = Track(new GameObject("RevGrupos_UnservedParty")).AddComponent<CustomerPartyController>();
            CustomerController u1 = CreateCustomer("U1");
            CustomerController u2 = CreateCustomer("U2");
            unservedParty.Setup(PartyType.Pareja, new List<CustomerController> { u1, u2 });
            unservedParty.targetTable = cleanTable;
            unservedParty.assignedChairs = cleanTable.ReserveForParty(unservedParty, 2);
            u1.assignedTable = cleanTable;
            u2.assignedTable = cleanTable;
            RecipeSO recipe = CreateRecipe("rec_test", 1000);
            cleanTable.RegisterDinerOrder(u1, recipe);
            cleanTable.RegisterDinerOrder(u2, recipe);

            unservedParty.DisbandPartyAndLeave();
            Assert.IsNull(cleanTable.currentParty);
            Assert.IsFalse(cleanTable.isReserved);
            Assert.IsFalse(cleanTable.needsCleaning);
            Assert.AreEqual(TableState.Available, cleanTable.tableState);
            Assert.AreEqual(0, cleanTable.pendingDinerOrders.Count);
            Assert.IsTrue(cleanTable.chairs.All(c => !c.isOccupied));

            Table dirtyTable = CreateTableWithChairs(2, 2);
            CustomerPartyController servedParty = Track(new GameObject("RevGrupos_ServedParty")).AddComponent<CustomerPartyController>();
            CustomerController s1 = CreateCustomer("S1");
            CustomerController s2 = CreateCustomer("S2");
            servedParty.Setup(PartyType.Pareja, new List<CustomerController> { s1, s2 });
            servedParty.targetTable = dirtyTable;
            servedParty.assignedChairs = dirtyTable.ReserveForParty(servedParty, 2);
            servedParty.NotifyMemberServed(s1);

            servedParty.DisbandPartyAndLeave();
            Assert.IsNull(dirtyTable.currentParty);
            Assert.IsFalse(dirtyTable.isReserved);
            Assert.IsTrue(dirtyTable.needsCleaning);
            Assert.AreEqual(TableState.Dirty, dirtyTable.tableState);
            Assert.IsTrue(dirtyTable.chairs.All(c => !c.isOccupied));
        }

        [Test]
        public void T5_AllMembersFinishEating_FreesChairsAndMarksTableDirty()
        {
            Table table = CreateTableWithChairs(2, 2);
            CustomerPartyController party = Track(new GameObject("RevGrupos_FinishParty")).AddComponent<CustomerPartyController>();
            CustomerController m1 = CreateCustomer("F1");
            CustomerController m2 = CreateCustomer("F2");
            party.Setup(PartyType.Pareja, new List<CustomerController> { m1, m2 });
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);
            party.NotifyMemberServed(m1);
            party.NotifyMemberServed(m2);

            party.NotifyMemberFinishedEating(m1, true);
            Assert.IsFalse(party.hasFinishedEating);
            Assert.AreSame(party, table.currentParty);

            party.NotifyMemberFinishedEating(m2, true);
            Assert.IsTrue(party.hasFinishedEating);
            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.IsTrue(table.needsCleaning);
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.chairs.All(c => !c.isOccupied));
        }

        [Test]
        public void T6_Level1And2_CapsSimultaneousCustomersAtTwo()
        {
            BuildManager build = Track(new GameObject("RevGrupos_BuildL1")).AddComponent<BuildManager>();
            var buildInstanceProp = typeof(BuildManager).GetProperty("Instance");
            Assert.IsNotNull(buildInstanceProp, "BuildManager.Instance property not found");
            buildInstanceProp.SetValue(null, build);
            Table table4 = CreateTableWithChairs(4, 4);
            build.activeFurniture.Add(table4);

            ProgressionManager progression = Track(new GameObject("RevGrupos_Prog")).AddComponent<ProgressionManager>();
            var progressionInstanceProp = typeof(ProgressionManager).GetProperty("Instance");
            Assert.IsNotNull(progressionInstanceProp, "ProgressionManager.Instance property not found");
            progressionInstanceProp.SetValue(null, progression);
            var progressionLevelField = typeof(ProgressionManager).GetField("currentLevel", PrivateInstance);
            Assert.IsNotNull(progressionLevelField, "ProgressionManager.currentLevel field not found");
            progressionLevelField.SetValue(progression, 1);

            RestaurantOperatingManager operating = Track(new GameObject("RevGrupos_Op")).AddComponent<RestaurantOperatingManager>();
            var operatingInstanceProp = typeof(RestaurantOperatingManager).GetProperty("Instance");
            Assert.IsNotNull(operatingInstanceProp, "RestaurantOperatingManager.Instance property not found");
            operatingInstanceProp.SetValue(null, operating);
            var operatingIsOpenField = typeof(RestaurantOperatingManager).GetField("isOpen", PrivateInstance);
            Assert.IsNotNull(operatingIsOpenField, "RestaurantOperatingManager.isOpen field not found");
            operatingIsOpenField.SetValue(operating, true);
            var operatingStateProp = typeof(RestaurantOperatingManager).GetProperty("State");
            Assert.IsNotNull(operatingStateProp, "RestaurantOperatingManager.State property not found");
            operatingStateProp.SetValue(operating, RestaurantOperatingState.Open);

            CustomerManager manager = Track(new GameObject("RevGrupos_CustMgr")).AddComponent<CustomerManager>();
            manager.maxSimultaneousCustomers = 5;

            MethodInfo canAdmit = typeof(CustomerManager).GetMethod("CanAdmitCustomers", PrivateInstance);
            Assert.IsNotNull(canAdmit);

            Assert.IsTrue((bool)canAdmit.Invoke(manager, new object[] { 2 }), "Nivel 1 con 0 activos debe admitir grupo de 2.");
            Assert.IsFalse((bool)canAdmit.Invoke(manager, new object[] { 3 }), "Nivel 1 nunca debe admitir grupo de 3.");

            CustomerController active1 = CreateCustomer("Active1");
            manager.activeCustomers.Add(active1);
            Assert.IsTrue((bool)canAdmit.Invoke(manager, new object[] { 1 }), "Nivel 1 con 1 activo debe admitir 1 más.");
            Assert.IsFalse((bool)canAdmit.Invoke(manager, new object[] { 2 }), "Nivel 1 con 1 activo no debe admitir grupo de 2.");
        }

        [Test]
        public void T7_PartySeatRoutine_WithoutChairTableOrParty_DoesNotStall()
        {
            CustomerController orphan = CreateCustomer("RevGrupos_Orphan");
            orphan.currentState = CustomerState.WalkingToTable;
            orphan.assignedTable = null;
            orphan.assignedChair = null;
            orphan.partyController = null;

            MethodInfo partySeatRoutine = typeof(CustomerController).GetMethod("PartySeatRoutine", PrivateInstance);
            Assert.IsNotNull(partySeatRoutine);

            IEnumerator routine = (IEnumerator)partySeatRoutine.Invoke(orphan, new object[] { null });
            Assert.IsNotNull(routine);
            routine.MoveNext();

            Assert.AreEqual(CustomerState.Leaving, orphan.currentState);
        }
    }
}
#endif
