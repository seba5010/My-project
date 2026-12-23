#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-09: selección de la mesa libre compatible más pequeña y admisión de
    /// grupos de 5 a 8 comensales solo en mesas con capacidad suficiente.
    /// </summary>
    [Category("VDC_L4_09_PARTY_TABLE_SELECTION")]
    public sealed class PartyTableSelectionEditModeTests
    {
        /// <summary>
        /// Mock de SaveManager en memoria siguiendo la regla R19 de AGENTS.md.
        /// Nunca escribe ni lee el archivo real villadelchef_save.json.
        /// </summary>
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private GameObject saveObject;
        private MockSaveManager mockSaveManager;
        private GameObject buildObject;
        private BuildManager buildManager;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveObject = Track(new GameObject("PartyTable_MockSaveManager"));
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            buildObject = Track(new GameObject("PartyTable_BuildManager"));
            buildManager = buildObject.AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), "Instance", buildManager);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticProperty(typeof(BuildManager), "Instance", null);
            SetStaticProperty(typeof(RestaurantOperatingManager), "Instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SaveManager.ClearSaveFilePathForTests();
            mockSaveManager = null;
            saveObject = null;
            buildManager = null;
            buildObject = null;
        }

        [Test]
        public void PreselectedCouple_GetsTwoCustomerTypes()
        {
            var manager = CreateOpenCustomerManager();
            var type = Track(ScriptableObject.CreateInstance<CustomerSO>());
            manager.availableCustomerTypes = new List<CustomerSO> { type };
            var friends = new List<CharacterSO> { Track(ScriptableObject.CreateInstance<CharacterSO>()),
                Track(ScriptableObject.CreateInstance<CharacterSO>()) };
            var select = typeof(CustomerManager).GetMethod("SelectPartyTypes", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(select);
            var types = (List<CustomerSO>)select.Invoke(manager, new object[] { friends });
            CollectionAssert.AreEqual(new[] { type, type }, types);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PartyExit_DetachesWalkingMembers(bool disband)
        {
            var party = CreateParty(2);
            party.targetTable = CreateTable(2);
            party.targetTable.currentParty = party;
            foreach (var member in party.members)
            {
                member.transform.SetParent(party.transform, true);
                member.currentState = CustomerState.Leaving;
            }
            if (disband) party.DisbandPartyAndLeave();
            else party.NotifyMemberFinishedEating(party.members[0]);
            foreach (var member in party.members) Assert.IsNull(member.transform.parent);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void PartyAbandonment_RequiresCleaningOnlyAfterService(bool served)
        {
            var party = CreateParty(2);
            var table = CreateTable(2);
            party.targetTable = table;
            table.currentParty = party;
            foreach (var member in party.members) member.currentState = CustomerState.Leaving;
            if (served) party.NotifyMemberServed(party.members[0]);
            party.DisbandPartyAndLeave();
            Assert.AreEqual(served, table.needsCleaning);
            Assert.AreEqual(served ? TableState.Dirty : TableState.Available, table.tableState);
        }

        [Test]
        public void GroupOfTwo_ChoosesCapacityTwoBeforeCapacityFour()
        {
            Table capacityFour = CreateTable(4);
            Table capacityTwo = CreateTable(2);

            CustomerPartyController party = CreateParty(2);

            Assert.AreSame(capacityTwo, party.FindTableForParty());
            Assert.AreSame(capacityTwo, CustomerPartyController.FindBestTableForParty(2));
        }

        [Test]
        public void GroupOfSix_ChoosesCapacityEightTable()
        {
            Table capacityFour = CreateTable(4);
            Table capacityEight = CreateTable(8);

            CustomerPartyController party = CreateParty(6);

            Assert.AreSame(capacityEight, party.FindTableForParty());
            Assert.AreSame(capacityEight, CustomerPartyController.FindBestTableForParty(6));
        }

        [Test]
        public void GroupOfSix_WithoutLargeTable_DoesNotSitAtCapacityFourTable()
        {
            Table capacityFour = CreateTable(4);
            CustomerPartyController party = CreateParty(6);
            CustomerManager customerManager = CreateOpenCustomerManager();

            Assert.IsTrue(customerManager.HasAvailableTableForParty(4));
            Assert.IsFalse(customerManager.HasAvailableTableForParty(6));
            Assert.IsNull(party.FindTableForParty());
            Assert.IsNull(party.targetTable);
            Assert.IsFalse(customerManager.TrySpawnCustomerParty(6));
            Assert.IsFalse(capacityFour.isReserved);
            Assert.IsNull(capacityFour.currentParty);
            Assert.AreEqual(TableState.Available, capacityFour.tableState);
            Assert.IsTrue(capacityFour.chairs.TrueForAll(chair => !chair.isOccupied));
        }

        [Test]
        public void GroupOfSix_PrefersCapacitySixOverCapacityEight()
        {
            Table capacityEight = CreateTable(8);
            Table capacitySix = CreateTable(6);

            CustomerPartyController party = CreateParty(6);

            Assert.AreSame(capacitySix, party.FindTableForParty());
        }

        [Test]
        public void ReservedOrDirtyTable_IsSkippedForNextCompatibleTable()
        {
            Table dirtyCapacityTwo = CreateTable(2);
            dirtyCapacityTwo.MarkDirty();
            Table capacityFour = CreateTable(4);

            CustomerPartyController party = CreateParty(2);

            Assert.AreSame(capacityFour, party.FindTableForParty());
        }

        [Test]
        public void SingleCustomer_AlsoPrefersSmallestAvailableTable()
        {
            Table capacityFour = CreateTable(4);
            Table capacityTwo = CreateTable(2);

            Assert.AreSame(capacityTwo, CustomerPartyController.FindBestTableForParty(1));
            Assert.AreSame(capacityFour, CustomerPartyController.FindBestTableForParty(4));
        }

        [Test]
        public void PartySizesFiveThroughEight_AreSupportedAndRequireMatchingCapacity()
        {
            Table capacityEight = CreateTable(8);

            for (int size = 5; size <= 8; size++)
            {
                Assert.IsTrue(System.Enum.IsDefined(typeof(PartyType), size), $"PartyType falta para tamaño {size}");
                Assert.AreEqual(size, (int)(PartyType)size);
                Assert.AreSame(capacityEight, CustomerPartyController.FindBestTableForParty(size));
            }

            Assert.AreEqual(2, CustomerPartyController.MinPartySize);
            Assert.AreEqual(8, CustomerPartyController.MaxPartySize);
        }

        private Table CreateTable(int capacity)
        {
            GameObject tableObject = Track(new GameObject($"PartyTable_Table_Cap{capacity}_{createdObjects.Count}"));
            Table table = tableObject.AddComponent<Table>();

            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"party_table_cap{capacity}";
            furniture.furnitureName = $"Mesa capacidad {capacity}";
            furniture.maxDinersCapacity = capacity;
            furniture.sizeX = capacity <= 2 ? 1 : (capacity <= 4 ? 2 : (capacity <= 6 ? 3 : 4));
            furniture.sizeY = capacity <= 2 ? 1 : 2;
            table.furnitureData = furniture;

            for (int index = 0; index < capacity; index++)
            {
                GameObject chairObject = Track(new GameObject($"PartyTable_Chair_{capacity}_{index}_{createdObjects.Count}"));
                Chair chair = chairObject.AddComponent<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }

            buildManager.activeFurniture.Add(table);
            return table;
        }

        private CustomerPartyController CreateParty(int size)
        {
            GameObject partyObject = Track(new GameObject($"PartyTable_Group_{size}_{createdObjects.Count}"));
            CustomerPartyController party = partyObject.AddComponent<CustomerPartyController>();
            for (int index = 0; index < size; index++)
            {
                GameObject memberObject = Track(new GameObject($"PartyTable_Member_{size}_{index}_{createdObjects.Count}"));
                party.members.Add(memberObject.AddComponent<CustomerController>());
            }
            return party;
        }

        private CustomerManager CreateOpenCustomerManager()
        {
            GameObject operatingObject = Track(new GameObject("PartyTable_OperatingManager"));
            RestaurantOperatingManager operatingManager = operatingObject.AddComponent<RestaurantOperatingManager>();
            SetPrivateField(operatingManager, "isOpen", true);
            SetStaticProperty(typeof(RestaurantOperatingManager), "Instance", operatingManager);

            GameObject managerObject = Track(new GameObject("PartyTable_CustomerManager"));
            CustomerManager manager = managerObject.AddComponent<CustomerManager>();
            manager.maxSimultaneousCustomers = 10;
            return manager;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            PropertyInfo property = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo setter = property != null ? property.GetSetMethod(true) : null;
            if (setter != null) setter.Invoke(null, new object[] { value });
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
