#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Cobertura mínima L4_12 (mesas/grupos):
    /// - capacidad por huella (1x1<=2, 2x2<=4, 3x2=6, 4x2=8)
    /// - no compartir mesa ni sentar grupo sin sillas libres
    /// - al cancelar/liberar grupo se liberan sillas y reservas
    /// - límite de 2 clientes simultáneos en niveles 1-2 cuenta integrantes
    /// </summary>
    [Category("L4_12_MESAS_GRUPOS")]
    public sealed class MesasGruposEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true, currentDay = 1 };
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() { isSaveDirty = true; }
            public override bool SaveGame() { isSaveDirty = false; return true; }
        }

        private static readonly BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly Stack<Action> restore = new Stack<Action>();
        private GameObject root;
        private MockSaveManager save;
        private CustomerManager customers;
        private ProgressionManager progression;
        private RestaurantOperatingManager operating;

        private T Create<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        private void BindStatic(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, Statics);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} no existe");
            object previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private void BindInstance(object instance, Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, Members);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} no existe");
            object previous = field.GetValue(instance);
            restore.Push(() => field.SetValue(instance, previous));
            field.SetValue(instance, value);
        }

        private static void SetInstance(object instance, Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, Members);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} no existe");
            field.SetValue(instance, value);
        }

        [SetUp]
        public void SetUp()
        {
            root = new GameObject(nameof(MesasGruposEditModeTests));
            var saveObject = new GameObject("MockSave");
            saveObject.transform.SetParent(root.transform, false);
            saveObject.SetActive(false);
            save = saveObject.AddComponent<MockSaveManager>();
            BindStatic(typeof(SaveManager), "_instance", save);

            progression = Create<ProgressionManager>();
            BindStatic(typeof(ProgressionManager), "<Instance>k__BackingField", progression);
            operating = Create<RestaurantOperatingManager>();
            BindStatic(typeof(RestaurantOperatingManager), "<Instance>k__BackingField", operating);
            operating.OpenRestaurant();
            customers = Create<CustomerManager>();
            BindStatic(typeof(CustomerManager), "<Instance>k__BackingField", customers);

            // Desactivar AutoDetect/Start side effects fuera de PlayMode: no llamamos Start.
        }

        [TearDown]
        public void TearDown()
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            while (restore.Count > 0) restore.Pop().Invoke();
        }

        private Table CreateTable(int sizeX, int sizeY)
        {
            var table = Create<Table>();
            SetInstance(table, typeof(Table), "overrideSizeX", sizeX);
            SetInstance(table, typeof(Table), "overrideSizeY", sizeY);
            for (int i = 0; i < Mathf.Max(1, sizeX * sizeY); i++)
            {
                var chair = Create<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }
            return table;
        }

        private CustomerController CreateCustomer()
        {
            var c = Create<CustomerController>();
            c.OnSpawnFromPool();
            c.currentState = CustomerState.WaitingForOrderTaking;
            c.maxPatience = 60f;
            c.currentPatience = 60f;
            return c;
        }

        [Test]
        public void Capacidad_PorHuella_RespetaRegla_1x1_2x2_3x2_4x2()
        {
            Assert.AreEqual(2, CreateTable(1, 1).Capacity, "Mesa 1x1 debe admitir hasta 2 comensales.");
            Assert.AreEqual(4, CreateTable(2, 2).Capacity, "Mesa 2x2 debe admitir hasta 4 comensales.");
            Assert.AreEqual(6, CreateTable(3, 2).Capacity, "Mesa 3x2 debe admitir hasta 6 comensales.");
            Assert.AreEqual(8, CreateTable(4, 2).Capacity, "Mesa 4x2 debe admitir hasta 8 comensales.");
        }

        [Test]
        public void Grupo_NoSeSienta_SinSillasLibres_NiComparteMesa()
        {
            Table table = CreateTable(2, 2); // capacidad 4, 4 sillas
            table.chairs[0].SetOccupied(true);
            table.chairs[1].SetOccupied(true);

            // Solo 2 sillas libres: un grupo de 3 no cabe.
            Assert.IsFalse(table.CanAccommodateParty(3));
            Assert.IsTrue(table.CanAccommodateParty(2));

            var partyA = Create<CustomerPartyController>();
            var partyB = Create<CustomerPartyController>();

            var reserved = table.ReserveForParty(partyA, 2);
            Assert.AreEqual(2, reserved.Count);
            Assert.AreSame(partyA, table.currentParty);
            Assert.IsTrue(table.isReserved);

            // Otra reserva no puede compartir la misma mesa.
            Assert.IsFalse(table.CanAccommodateParty(1));
            var second = table.ReserveForParty(partyB, 1);
            Assert.AreEqual(0, second.Count);
            Assert.AreSame(partyA, table.currentParty);
        }

        [Test]
        public void CancelarGrupo_LiberaSillas_Y_ReservaLimpiezaNoQuedaBloqueada()
        {
            Table table = CreateTable(2, 2);
            var party = Create<CustomerPartyController>();
            var members = new List<CustomerController> { CreateCustomer(), CreateCustomer() };
            SetInstance(party, typeof(CustomerPartyController), "members", members);
            SetInstance(party, typeof(CustomerPartyController), "targetTable", table);

            var reserved = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, reserved.Count);
            foreach (var chair in reserved) Assert.IsTrue(chair.isOccupied);

            // Simula servicio completado: la mesa debe quedar sucia pero liberable por limpieza.
            table.isCleaningReserved = true;
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_test";
            foreach (var member in members)
            {
                member.assignedTable = table;
                table.RegisterDinerOrder(member, recipe);
                var order = table.pendingDinerOrders.Find(o => o.customer == member);
                if (order != null) order.isServed = true;
            }

            table.CancelPartyReservation(party);

            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.IsFalse(table.isOrderTakingReserved);
            Assert.IsFalse(table.isCleaningReserved, "La reserva de limpieza no debe quedar atascada al liberar grupo.");
            Assert.IsTrue(table.needsCleaning);
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsFalse(table.chairs.Exists(c => c != null && c.isOccupied), "Todas las sillas deben liberarse al cancelar el grupo.");
        }

        [Test]
        public void CancelarGrupo_SinServicio_LiberaSillasYDejaMesaDisponible()
        {
            Table table = CreateTable(2, 2);
            var party = Create<CustomerPartyController>();
            var member = CreateCustomer();
            member.assignedTable = table;
            table.currentCustomer = member; // estado legado/miembro sentado
            SetInstance(party, typeof(CustomerPartyController), "members", new List<CustomerController> { member });

            var reserved = table.ReserveForParty(party, 1);
            Assert.AreEqual(1, reserved.Count);
            Assert.IsTrue(table.BlocksBuilding);

            table.CancelPartyReservation(party);

            Assert.IsNull(table.currentParty);
            Assert.IsNull(table.currentCustomer, "No debe quedar referencia de cliente de grupo tras cancelar.");
            Assert.IsFalse(table.isReserved);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.BlocksBuilding);
            Assert.IsTrue(table.chairs.TrueForAll(c => c == null || !c.isOccupied));
        }

        [Test]
        public void CancelarReservaCliente_NoBorraPedidoDeGrupoActivo()
        {
            Table table = CreateTable(2, 2);
            var party = Create<CustomerPartyController>();
            var member = CreateCustomer();
            SetInstance(party, typeof(CustomerPartyController), "members", new List<CustomerController> { member });
            table.currentParty = party;
            table.tableState = TableState.WaitingFood;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_test_group";
            table.RegisterDinerOrder(member, recipe);
            Assert.AreEqual(1, table.pendingDinerOrders.Count);

            table.CancelCustomerReservation(member);

            Assert.AreEqual(1, table.pendingDinerOrders.Count, "Una reserva de cliente no debe borrar pedidos de un grupo activo.");
            Assert.AreSame(party, table.currentParty);
        }

        [Test]
        public void LimiteClientes_Nivel1y2_CuentaIntegrantesDeGrupo()
        {
            Assert.IsNotNull(typeof(ProgressionManager).GetField("currentLevel", Members), "ProgressionManager.currentLevel debe existir.");
            Assert.IsNotNull(typeof(ProgressionManager).GetField("currentExperience", Members), "ProgressionManager.currentExperience debe existir.");

            SetInstance(progression, typeof(ProgressionManager), "currentLevel", 1);
            SetInstance(progression, typeof(ProgressionManager), "currentExperience", 0);
            operating.OpenRestaurant();

            var a = CreateCustomer();
            var b = CreateCustomer();
            customers.activeCustomers.Add(a);
            customers.activeCustomers.Add(b);

            Assert.AreEqual(2, customers.ActiveCustomerCount, "El conteo debe incluir integrantes, no solo grupos.");

            var spawnLimit = typeof(CustomerManager).GetProperty("SpawnLimit", Members);
            Assert.IsNotNull(spawnLimit, "CustomerManager.SpawnLimit debe existir.");
            Assert.AreEqual(2, (int)spawnLimit.GetValue(customers), "Nivel 1 debe limitar a 2 clientes simultáneos.");

            var canAdmit = typeof(CustomerManager).GetMethod("CanAdmitCustomers", Members);
            Assert.IsNotNull(canAdmit, "CustomerManager.CanAdmitCustomers(int) debe existir.");
            bool canAdmitOneMore = (bool)canAdmit.Invoke(customers, new object[] { 1 });
            Assert.IsFalse(canAdmitOneMore, "En nivel 1-2 no debe admitir un tercer cliente simultáneo.");

            SetInstance(progression, typeof(ProgressionManager), "currentLevel", 2);
            SetInstance(progression, typeof(ProgressionManager), "currentExperience", 0);

            Assert.AreEqual(2, customers.ActiveCustomerCount, "El conteo debe incluir integrantes, no solo grupos.");
            Assert.AreEqual(2, (int)spawnLimit.GetValue(customers), "Nivel 2 debe limitar a 2 clientes simultáneos.");
            canAdmitOneMore = (bool)canAdmit.Invoke(customers, new object[] { 1 });
            Assert.IsFalse(canAdmitOneMore, "En nivel 1-2 no debe admitir un tercer cliente simultáneo.");
        }
    }
}
#endif
