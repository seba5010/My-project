#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;

namespace VillaDelChef.EditorTests
{
    public class RutasClientes2EditModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly List<GameObject> objects = new List<GameObject>();
        private GridManager previousGrid;
        private BuildManager previousBuild;
        private GridManager grid;

        private T Create<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            objects.Add(go);
            return go.AddComponent<T>();
        }

        private static void SetInstance<T>(T value)
        {
            typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public).SetValue(null, value);
        }

        [SetUp]
        public void SetUp()
        {
            previousGrid = GridManager.Instance;
            previousBuild = BuildManager.Instance;
            grid = Create<GridManager>();
            SetInstance(grid);
            grid.InitializeGrid();
            SetInstance(Create<BuildManager>());
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = objects.Count - 1; i >= 0; i--)
                if (objects[i] != null) Object.DestroyImmediate(objects[i]);
            objects.Clear();
            SetInstance(previousGrid);
            SetInstance(previousBuild);
        }

        private static IEnumerator Routine(CustomerController customer, string name, params object[] args)
        {
            var method = typeof(CustomerController).GetMethod(name, PrivateInstance);
            Assert.NotNull(method, name);
            return (IEnumerator)method.Invoke(customer, args);
        }

        [Test]
        public void OscilacionSinAvance_ReplanificaYLiberaAntesDeSalir()
        {
            var customer = Create<CustomerController>();
            var body = customer.gameObject.AddComponent<Rigidbody2D>();
            Vector2 origin = grid.GridToWorld(new Vector2Int(12, 10));
            body.position = origin;
            var table = Create<Table>();
            var chair = Create<Chair>();
            chair.gridPosition = new Vector2Int(13, 10);
            table.chairs.Add(chair);
            BuildManager.Instance.activeFurniture.Add(table);

            var lifecycle = Routine(customer, "CustomerLifecycleRoutine");
            Assert.True(lifecycle.MoveNext()); // Espera inicial.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                Assert.True(lifecycle.MoveNext());
                Assert.AreSame(customer, table.currentCustomer);
                Assert.True(table.isReserved && chair.isOccupied);
                var walk = (IEnumerator)lifecycle.Current;
                int ticks = 0;
                int segments = 0;
                bool moving = false;
                while (walk.MoveNext())
                {
                    if (walk.Current is WaitForFixedUpdate)
                    {
                        if (!moving) segments++;
                        moving = true;
                        // Desplazamiento de 0,1 por paso sin mejorar la distancia.
                        body.position = origin + Vector2.up * (++ticks % 2 == 0 ? 0.05f : -0.05f);
                        Assert.Less(ticks * Time.fixedDeltaTime, 9f, "Oscilación sin límite");
                    }
                    else moving = false;
                }
                Assert.Greater(segments, 1, "Debe volver a calcular la ruta");
                Assert.True(lifecycle.MoveNext());
                if (attempt == 0) Assert.IsInstanceOf<WaitForSeconds>(lifecycle.Current);
            }

            Assert.False(table.isReserved || chair.isOccupied);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsNull(table.currentCustomer);
            Assert.IsNull(customer.assignedTable);
            Assert.IsNull(customer.assignedChair);
            Assert.True(((IEnumerator)lifecycle.Current).MoveNext());
            Assert.AreEqual(CustomerState.Leaving, customer.currentState);
        }

        [Test]
        public void VisitaReutilizada_NoRetieneReservaNiEnsuciaMesaSinServicio()
        {
            var party = Create<CustomerPartyController>();
            var table = Create<Table>();
            party.targetTable = table;
            var a = Create<CustomerController>();
            var b = Create<CustomerController>();
            foreach (var customer in new[] { a, b })
            {
                customer.OnSpawnFromPool();
                customer.partyController = party;
                customer.isPartyMember = true;
                customer.assignedTable = table;
                customer.assignedChair = Create<Chair>();
                table.chairs.Add(customer.assignedChair);
                party.members.Add(customer);
            }
            party.assignedChairs = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, party.assignedChairs.Count);
            var firstVisit = a.CustomerSessionId;
            a.currentState = CustomerState.Leaving;
            party.NotifyMemberFinishedEating(a, false);
            a.OnReturnToPool();
            Assert.True(table.isReserved && b.assignedChair.isOccupied);
            Assert.False(party.hasFinishedEating);
            a.OnSpawnFromPool();
            Assert.AreNotEqual(firstVisit, a.CustomerSessionId);

            b.currentState = CustomerState.Leaving;
            party.NotifyMemberFinishedEating(b, false);
            Assert.True(party.hasFinishedEating);
            Assert.IsNull(table.currentParty);
            Assert.False(table.isReserved || table.needsCleaning);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.False(table.chairs.Exists(chair => chair.isOccupied));
            party.DisbandPartyAndLeave();
            Assert.AreEqual(CustomerState.Entering, a.currentState);
        }

        [Test]
        public void DisolverGrupo_IgnoraSesionNuevaAunqueConserveElVinculo()
        {
            var party = Create<CustomerPartyController>();
            var a = Create<CustomerController>();
            var b = Create<CustomerController>();
            party.members.Add(a);
            party.members.Add(b);
            a.partyController = party;
            party.NotifyMemberFinishedEating(a, false);
            Assert.False(party.hasFinishedEating);

            a.OnSpawnFromPool();
            a.partyController = party;
            a.transform.SetParent(party.transform);
            b.currentState = CustomerState.Leaving;
            party.DisbandPartyAndLeave();
            Assert.AreSame(party.transform, a.transform.parent);
            Assert.AreEqual(CustomerState.Entering, a.currentState);
        }

        [Test]
        public void DialogoInterrumpido_PierdeFocoAlDevolverYReutilizar()
        {
            var customer = Create<CustomerController>();
            customer.OnSpawnFromPool();
            var text = new GameObject("NarrativeDialogueText");
            text.transform.SetParent(customer.orderBubble.transform);
            var active = typeof(CustomerController).GetField("isDialogueActive", PrivateInstance);
            foreach (var change in new System.Action[] { customer.OnReturnToPool, customer.OnSpawnFromPool })
            {
                active.SetValue(customer, true);
                text.SetActive(true);
                change();
                Assert.False(customer.IsDialogueActive);
                Assert.False(text.activeSelf);
            }
        }

        [TestCase(true, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void VecinosDeSalidaConfigurada_RespondenUnaVez(bool withGrid, bool reachable)
        {
            var customer = Create<CustomerController>();
            customer.currentState = CustomerState.Leaving;
            customer.exitGridPos = new Vector2Int(12, 11);
            customer.transform.position = grid.GridToWorld(customer.exitGridPos + Vector2Int.down);
            if (!reachable)
                foreach (var offset in new[] { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right })
                {
                    var cell = customer.exitGridPos + offset;
                    grid.GetCell(cell.x, cell.y).isWalkable = false;
                }
            if (!withGrid) SetInstance<GridManager>(null);
            var answers = new List<bool>();
            var exit = Routine(customer, "WalkToExitAdjacentRoutine", new System.Action<bool>(answers.Add));
            while (exit.MoveNext())
            {
                Assert.IsEmpty(answers);
                Assert.False(((IEnumerator)exit.Current).MoveNext(), "El vecino inicial ya coincide con la posición");
            }
            CollectionAssert.AreEqual(new[] { reachable }, answers);
        }

        [Test]
        public void PerimetroLejano_NoCuentaComoSalida()
        {
            var customer = Create<CustomerController>();
            customer.currentState = CustomerState.Leaving;
            customer.exitGridPos = new Vector2Int(12, 11);
            grid.GetCell(12, 11).isWalkable = false;
            grid.GetCell(13, 11).isWalkable = false;
            customer.transform.position = grid.GridToWorld(new Vector2Int(14, 11));
            var answers = new List<bool>();
            var walk = Routine(customer, "WalkToRoutine", customer.exitGridPos, new System.Action<bool>(answers.Add));
            Assert.False(walk.MoveNext());
            CollectionAssert.AreEqual(new[] { false }, answers);
        }
    }
}
#endif
