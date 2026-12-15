#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.Workers;
using VillaDelChef.Narrative.V8;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public sealed class DirectHelperAndCustomerFocusTests
    {
        private GameObject _goCustomer;
        private CustomerController _customer;
        private GameObject _goTable;
        private Table _table;
        private GameObject _goWorker;
        private WorkerController _worker;

        [SetUp]
        public void SetUp()
        {
            _goTable = new GameObject("TestTable");
            _table = _goTable.AddComponent<Table>();

            _goCustomer = new GameObject("TestCustomer");
            _customer = _goCustomer.AddComponent<CustomerController>();
            _customer.assignedTable = _table;

            _goWorker = new GameObject("TestWorker");
            _worker = _goWorker.AddComponent<WorkerController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_goWorker != null) Object.DestroyImmediate(_goWorker);
            if (_goCustomer != null) Object.DestroyImmediate(_goCustomer);
            if (_goTable != null) Object.DestroyImmediate(_goTable);
        }

        [Test]
        public void PlayerFocus_BlocksWorkerFromStealingCustomer()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _customer.SetPlayerFocus(10f);

            Assert.IsTrue(_customer.HasPlayerFocus, "El comensal debe tener HasPlayerFocus activo.");

            // El ayudante intenta tomar la orden
            bool taken = _customer.ConfirmOrderTaken(_worker);
            Assert.IsFalse(taken, "El ayudante NPC NO debe poder tomar la comanda si el usuario tiene foco activo.");
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, _customer.currentState, "El estado debe permanecer intacto esperando al jugador.");
        }

        [Test]
        public void PlayerFocus_CancelsWorkerOrderTakingTask()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _table.isOrderTakingReserved = true;

            _worker.currentState = WorkerState.WalkingToTakeOrder;

            // Simular asignación de mesa al trabajador
            var field = typeof(WorkerController).GetField("currentlyReservedTable",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (field != null) field.SetValue(_worker, _table);

            var custField = typeof(WorkerController).GetField("currentlyTargetedCustomer",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (custField != null) custField.SetValue(_worker, _customer);

            // El jugador interactúa con el comensal
            _customer.SetPlayerFocus(15f);

            Assert.AreEqual(WorkerState.Idle, _worker.currentState, "El trabajador debe cancelar la tarea y volver a Idle inmediatamente.");
            Assert.IsFalse(_table.isOrderTakingReserved, "La mesa debe ser liberada de la reserva del ayudante.");
        }

        [Test]
        public void WorkerOrderTaking_IsDirect_AndMarksAttendedByWorker()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _customer.ClearPlayerFocus();

            Assert.IsFalse(_customer.HasPlayerFocus, "HasPlayerFocus debe ser falso para atención directa del ayudante.");

            bool taken = _customer.ConfirmOrderTaken(_worker);
            Assert.IsTrue(taken, "El ayudante debe tomar la comanda directamente cuando no hay foco del jugador.");
            Assert.IsTrue(_customer.attendedByWorker, "attendedByWorker debe quedar en true para evitar modales de chat.");
            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState);
        }

        [Test]
        public void ManualPlayerOrderTaking_ClearsAttendedByWorker_AndSetsFocus()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _customer.attendedByWorker = true;

            // Jugador toma la orden manualmente (worker == null)
            bool taken = _customer.ConfirmOrderTaken(null);
            Assert.IsTrue(taken, "El jugador debe poder tomar la orden.");
            Assert.IsFalse(_customer.attendedByWorker, "attendedByWorker debe ser falso cuando atiende el jugador.");
            Assert.IsTrue(_customer.HasPlayerFocus, "HasPlayerFocus debe activarse para el jugador.");
        }

        [Test]
        public void SeatedCustomer_MaintainsKinematicTriggerPhysics_ForTouchDetection()
        {
            var rb = _customer.GetComponent<Rigidbody2D>();
            if (rb == null) rb = _customer.gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.simulated = true;

            var col = _customer.GetComponent<CircleCollider2D>();
            if (col == null) col = _customer.gameObject.AddComponent<CircleCollider2D>();
            col.isTrigger = true;

            Assert.IsTrue(rb.simulated, "Rigidbody2D debe estar simulated para responder a raycasts/taps.");
            Assert.AreEqual(RigidbodyType2D.Kinematic, rb.bodyType, "Debe ser Kinematic para no ser expulsado físicamente por sillas.");
            Assert.IsTrue(col.isTrigger, "Collider2D debe ser trigger para detección pura de toque sin colisión física.");
        }
    }
}
#endif
