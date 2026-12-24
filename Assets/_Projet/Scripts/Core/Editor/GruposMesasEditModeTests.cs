using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor.Tests
{
    [TestFixture]
    public class GruposMesasEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public int MarkDirtyCalls { get; private set; }
            public int RequestSaveSoonCalls { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                MarkDirtyCalls++;
                isSaveDirty = true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                RequestSaveSoonCalls++;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();
            var saveGo = CreateActiveGameObject("MockSaveManager");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStaticSingleton<SaveManager>("_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    var obj = createdObjects[i];
                    if (obj != null)
                    {
                        UnityEngine.Object.DestroyImmediate(obj);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                CleanupSingletons();
            }
        }

        private GameObject CreateActiveGameObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(true);
            createdObjects.Add(go);
            return go;
        }

        private T CreateScriptableObject<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            createdObjects.Add(so);
            return so;
        }

        private static void CleanupSingletons()
        {
            DestroyExistingSingleton<SaveManager>();
            DestroyExistingSingleton<CustomerManager>();
            DestroyExistingSingleton<BuildManager>();
            DestroyExistingSingleton<GridManager>();
            DestroyExistingSingleton<ProgressionManager>();
            DestroyExistingSingleton<RestaurantOperatingManager>();

            SetStaticSingleton<SaveManager>("_instance", null);
            SetStaticSingletonProperty<CustomerManager>("Instance", null);
            SetStaticSingletonProperty<BuildManager>("Instance", null);
            SetStaticSingletonProperty<GridManager>("Instance", null);
            SetStaticSingletonProperty<ProgressionManager>("Instance", null);
            SetStaticSingletonProperty<RestaurantOperatingManager>("Instance", null);
        }

        private static void DestroyExistingSingleton<T>() where T : MonoBehaviour
        {
            T[] found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(found[i].gameObject);
                }
            }
        }

        private static void SetStaticSingleton<T>(string fieldName, object value)
        {
            FieldInfo field = FindFieldInHierarchy(typeof(T), fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null)
            {
                field.SetValue(null, value);
            }
        }

        private static void SetStaticSingletonProperty<T>(string propertyName, object value)
        {
            PropertyInfo prop = typeof(T).GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
            }
        }

        private static FieldInfo FindFieldInHierarchy(Type type, string name, BindingFlags flags)
        {
            while (type != null)
            {
                FieldInfo field = type.GetField(name, flags);
                if (field != null) return field;
                type = type.BaseType;
            }
            return null;
        }

        private static PropertyInfo FindPropertyInHierarchy(Type type, string name, BindingFlags flags)
        {
            while (type != null)
            {
                PropertyInfo prop = type.GetProperty(name, flags);
                if (prop != null) return prop;
                type = type.BaseType;
            }
            return null;
        }

        private static MethodInfo FindMethodInHierarchy(Type type, string name, BindingFlags flags)
        {
            while (type != null)
            {
                MethodInfo method = type.GetMethod(name, flags);
                if (method != null) return method;
                type = type.BaseType;
            }
            return null;
        }

        private Table CreateTable(string name, int sizeX, int sizeY, int maxDinersCapacity, Vector2Int gridPos)
        {
            var go = CreateActiveGameObject(name);
            var table = go.AddComponent<Table>();
            var so = CreateScriptableObject<FurnitureSO>();
            so.furnitureID = name;
            so.category = FurnitureCategory.Mesa;
            so.sizeX = sizeX;
            so.sizeY = sizeY;
            so.maxDinersCapacity = maxDinersCapacity;
            table.furnitureData = so;
            table.overrideSizeX = sizeX;
            table.overrideSizeY = sizeY;
            table.gridPosition = gridPos;
            table.tableState = TableState.Available;
            return table;
        }

        private Chair CreateChair(string name, Vector2Int gridPos)
        {
            var go = CreateActiveGameObject(name);
            var chair = go.AddComponent<Chair>();
            var so = CreateScriptableObject<FurnitureSO>();
            so.furnitureID = "chair_wood";
            so.category = FurnitureCategory.Silla;
            so.sizeX = 1;
            so.sizeY = 1;
            chair.furnitureData = so;
            chair.gridPosition = gridPos;
            return chair;
        }

        [Test]
        public void TableCapacity_MatchesFootprintRules()
        {
            Table table1x1 = CreateTable("table_1x1", 1, 1, 2, new Vector2Int(8, 8));
            Table table2x2 = CreateTable("table_2x2", 2, 2, 4, new Vector2Int(10, 8));
            Table table3x2 = CreateTable("table_3x2", 3, 2, 6, new Vector2Int(13, 8));
            Table table4x2 = CreateTable("table_4x2", 4, 2, 8, new Vector2Int(17, 8));
            Table table2x2OverCap = CreateTable("table_2x2_over", 2, 2, 10, new Vector2Int(8, 12));

            Assert.AreEqual(2, table1x1.Capacity);
            Assert.AreEqual(4, table2x2.Capacity);
            Assert.AreEqual(6, table3x2.Capacity);
            Assert.AreEqual(8, table4x2.Capacity);
            Assert.AreEqual(4, table2x2OverCap.Capacity);
        }

        [Test]
        public void FindBestTableForParty_DoesNotAssignTableWithFewerChairsThanMembers()
        {
            var buildGo = CreateActiveGameObject("BuildManager");
            var build = buildGo.AddComponent<BuildManager>();
            SetStaticSingletonProperty<BuildManager>("Instance", build);

            Table smallTable = CreateTable("table_wood", 2, 2, 4, new Vector2Int(8, 8));
            Chair c1 = CreateChair("c1", new Vector2Int(7, 8));
            Chair c2 = CreateChair("c2", new Vector2Int(10, 8));
            smallTable.RegisterChair(c1);
            smallTable.RegisterChair(c2);

            Table longTable = CreateTable("table_long", 3, 2, 6, new Vector2Int(12, 8));
            for (int i = 0; i < 6; i++)
            {
                longTable.RegisterChair(CreateChair($"lc_{i}", new Vector2Int(12 + (i % 3), 7 + (i / 3) * 3)));
            }

            build.activeFurniture.Add(smallTable);
            build.activeFurniture.Add(longTable);

            Assert.IsFalse(smallTable.CanAccommodateParty(3));
            Assert.AreSame(longTable, CustomerPartyController.FindBestTableForParty(3));
            Assert.AreSame(smallTable, CustomerPartyController.FindBestTableForParty(2));
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(7));
        }

        [Test]
        public void DisbandPartyAndLeave_ReleasesTableAndChairs_WhenMemberLeavesAngry()
        {
            Table table = CreateTable("table_wood", 2, 2, 4, new Vector2Int(10, 10));
            Chair c1 = CreateChair("c1", new Vector2Int(9, 10));
            Chair c2 = CreateChair("c2", new Vector2Int(12, 10));
            table.RegisterChair(c1);
            table.RegisterChair(c2);

            var partyGo = CreateActiveGameObject("CustomerParty");
            var party = partyGo.AddComponent<CustomerPartyController>();
            var m1 = CreateActiveGameObject("Member1").AddComponent<CustomerController>();
            var m2 = CreateActiveGameObject("Member2").AddComponent<CustomerController>();
            m1.isPartyMember = true;
            m1.partyController = party;
            m2.isPartyMember = true;
            m2.partyController = party;
            party.members = new List<CustomerController> { m1, m2 };
            party.targetTable = table;

            List<Chair> reserved = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, reserved.Count);
            Assert.IsTrue(table.isReserved);
            Assert.AreEqual(TableState.Reserved, table.tableState);
            Assert.IsTrue(c1.isOccupied);
            Assert.IsTrue(c2.isOccupied);

            party.DisbandPartyAndLeave();

            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(c1.isOccupied);
            Assert.IsFalse(c2.isOccupied);
        }

        [Test]
        public void CustomerManager_SpawnLimit_CapsAtTwoInLevels1And2_WithGroups()
        {
            var gridGo = CreateActiveGameObject("GridManager");
            var grid = gridGo.AddComponent<GridManager>();
            SetStaticSingletonProperty<GridManager>("Instance", grid);

            var buildGo = CreateActiveGameObject("BuildManager");
            var build = buildGo.AddComponent<BuildManager>();
            SetStaticSingletonProperty<BuildManager>("Instance", build);

            Table table = CreateTable("table_long", 3, 2, 6, new Vector2Int(10, 10));
            for (int i = 0; i < 6; i++)
            {
                table.RegisterChair(CreateChair($"c_{i}", new Vector2Int(10 + (i % 3), 9 + (i / 3) * 3)));
            }
            build.activeFurniture.Add(table);

            var opGo = CreateActiveGameObject("RestaurantOperatingManager");
            var op = opGo.AddComponent<RestaurantOperatingManager>();
            SetStaticSingletonProperty<RestaurantOperatingManager>("Instance", op);
            FieldInfo isOpenField = FindFieldInHierarchy(typeof(RestaurantOperatingManager), "isOpen", BindingFlags.Instance | BindingFlags.NonPublic);
            isOpenField.SetValue(op, true);

            var progGo = CreateActiveGameObject("ProgressionManager");
            var prog = progGo.AddComponent<ProgressionManager>();
            SetStaticSingletonProperty<ProgressionManager>("Instance", prog);
            FieldInfo levelField = FindFieldInHierarchy(typeof(ProgressionManager), "currentLevel", BindingFlags.Instance | BindingFlags.NonPublic);

            var cmGo = CreateActiveGameObject("CustomerManager");
            var cm = cmGo.AddComponent<CustomerManager>();
            cm.maxSimultaneousCustomers = 5;
            SetStaticSingletonProperty<CustomerManager>("Instance", cm);

            PropertyInfo spawnLimitProp = FindPropertyInHierarchy(typeof(CustomerManager), "SpawnLimit", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo canAdmitMethod = FindMethodInHierarchy(typeof(CustomerManager), "CanAdmitCustomers", BindingFlags.Instance | BindingFlags.NonPublic);

            levelField.SetValue(prog, 1);
            Assert.AreEqual(2, (int)spawnLimitProp.GetValue(cm));
            Assert.IsTrue((bool)canAdmitMethod.Invoke(cm, new object[] { 2 }));
            Assert.IsFalse((bool)canAdmitMethod.Invoke(cm, new object[] { 3 }));

            var activeOne = CreateActiveGameObject("ActiveDiner").AddComponent<CustomerController>();
            cm.activeCustomers.Add(activeOne);
            Assert.IsFalse((bool)canAdmitMethod.Invoke(cm, new object[] { 2 }));
            Assert.IsTrue((bool)canAdmitMethod.Invoke(cm, new object[] { 1 }));

            levelField.SetValue(prog, 2);
            Assert.AreEqual(2, (int)spawnLimitProp.GetValue(cm));
            Assert.IsFalse((bool)canAdmitMethod.Invoke(cm, new object[] { 2 }));

            levelField.SetValue(prog, 3);
            Assert.AreEqual(5, (int)spawnLimitProp.GetValue(cm));
            Assert.IsTrue((bool)canAdmitMethod.Invoke(cm, new object[] { 4 }));
        }

        [Test]
        public void RegisterChair_And_AutoDetectAdjacentChairs_NeverShareChairBetweenTwoTables()
        {
            var gridGo = CreateActiveGameObject("GridManager");
            var grid = gridGo.AddComponent<GridManager>();
            SetStaticSingletonProperty<GridManager>("Instance", grid);
            MethodInfo initGrid = FindMethodInHierarchy(typeof(GridManager), "InitializeGrid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            initGrid.Invoke(grid, null);

            Table tableA = CreateTable("table_A", 2, 2, 4, new Vector2Int(8, 8));
            Table tableB = CreateTable("table_B", 2, 2, 4, new Vector2Int(11, 8));
            Chair sharedCandidate = CreateChair("shared_chair", new Vector2Int(10, 8));

            grid.SetOccupancy(8, 8, 2, 2, tableA);
            grid.SetOccupancy(11, 8, 2, 2, tableB);
            grid.SetOccupancy(10, 8, 1, 1, sharedCandidate, blocksWalkability: false);

            Assert.IsTrue(tableA.RegisterChair(sharedCandidate));
            Assert.AreSame(tableA, sharedCandidate.attachedTable);
            Assert.IsTrue(tableA.chairs.Contains(sharedCandidate));

            Assert.IsFalse(tableB.RegisterChair(sharedCandidate));
            Assert.IsFalse(tableB.chairs.Contains(sharedCandidate));
            Assert.AreSame(tableA, sharedCandidate.attachedTable);

            // Simular referencia duplicada/serializada antes de re-escanear la grilla.
            tableB.chairs.Add(sharedCandidate);
            tableB.AutoDetectAdjacentChairs();

            Assert.IsFalse(tableB.chairs.Contains(sharedCandidate));
            Assert.IsTrue(tableA.chairs.Contains(sharedCandidate));
            Assert.AreSame(tableA, sharedCandidate.attachedTable);
        }

        [Test]
        public void AutoDetectAdjacentChairs_StopsAtCapacity()
        {
            var gridGo = CreateActiveGameObject("GridManager");
            var grid = gridGo.AddComponent<GridManager>();
            SetStaticSingletonProperty<GridManager>("Instance", grid);
            MethodInfo initGrid = FindMethodInHierarchy(typeof(GridManager), "InitializeGrid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            initGrid.Invoke(grid, null);

            Table bistro = CreateTable("table_bistro", 1, 1, 2, new Vector2Int(10, 10));
            grid.SetOccupancy(10, 10, 1, 1, bistro);

            Vector2Int[] positions =
            {
                new Vector2Int(9, 10),
                new Vector2Int(11, 10),
                new Vector2Int(10, 9),
                new Vector2Int(10, 11)
            };
            var chairs = new List<Chair>();
            for (int i = 0; i < positions.Length; i++)
            {
                Chair ch = CreateChair($"ch_{i}", positions[i]);
                grid.SetOccupancy(positions[i].x, positions[i].y, 1, 1, ch, blocksWalkability: false);
                chairs.Add(ch);
            }

            bistro.AutoDetectAdjacentChairs();

            Assert.AreEqual(2, bistro.chairs.Count);
            int attachedCount = 0;
            foreach (var ch in chairs)
            {
                if (ch.attachedTable == bistro) attachedCount++;
            }
            Assert.AreEqual(2, attachedCount);
        }
    }
}
