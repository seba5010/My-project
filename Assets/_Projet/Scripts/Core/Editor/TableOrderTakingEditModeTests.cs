#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    [Category("VDC_ORDER_TAKING")]
    public sealed class TableOrderTakingEditModeTests
    {
        private readonly List<Object> _spawnedObjects = new List<Object>();
        private Table _table;
        private CustomerController _customer;
        private RecipeSO _testRecipe;

        [SetUp]
        public void SetUp()
        {
            // Crear mesa de prueba
            GameObject tableGO = new GameObject("TestTable");
            _table = tableGO.AddComponent<Table>();
            _table.gridPosition = new Vector2Int(5, 5);
            _spawnedObjects.Add(tableGO);

            // Crear receta de prueba
            _testRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            _testRecipe.recipeID = "rec_test_cazuela";
            _testRecipe.recipeName = "Cazuela de Prueba";
            _testRecipe.cookTimeSeconds = 10f;
            _spawnedObjects.Add(_testRecipe);

            // Crear comensal de prueba
            GameObject custGO = new GameObject("TestCustomer");
            _customer = custGO.AddComponent<CustomerController>();
            _customer.orderedDish = _testRecipe;
            _customer.assignedTable = _table;
            _spawnedObjects.Add(custGO);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var obj in _spawnedObjects)
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _spawnedObjects.Clear();
        }

        [Test]
        public void Table_AssignsSequentialNumberCorrectly()
        {
            _table.SetTableNumber(3);
            Assert.AreEqual(3, _table.tableNumber, "El número de mesa debe ser 3.");

            TableNumberDisplay display = _table.GetComponent<TableNumberDisplay>();
            Assert.IsNotNull(display, "La mesa debe tener adjunto el componente TableNumberDisplay.");
        }

        [Test]
        public void Customer_EntersWaitingForOrderTaking_State()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, _customer.currentState);
            Assert.IsTrue(_customer.CanInteract, "El comensal debe ser interactuable cuando está esperando que tomen su orden.");
        }

        [Test]
        public void Table_DetectsPendingOrderToTake()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            Assert.IsTrue(_table.HasPendingOrderToTake, "La mesa debe reportar que tiene una orden pendiente de tomar.");
            Assert.AreSame(_customer, _table.GetCustomerWaitingForOrderTaking(), "Debe retornar al cliente esperando toma de orden.");
        }

        [Test]
        public void Player_CanTakeOrderDirectly_FromTable()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            bool orderTakenEventFired = false;
            System.Action<object, object, RecipeSO> listener = (cust, tbl, rec) =>
            {
                if (ReferenceEquals(cust, _customer)) orderTakenEventFired = true;
            };
            GameEvents.OnOrderTaken += listener;

            try
            {
                bool success = _table.TakePendingOrderManual();
                Assert.IsTrue(success, "La toma manual de orden debe ser exitosa.");
                Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState, "El cliente debe pasar a WaitingForFood.");
                Assert.IsTrue(orderTakenEventFired, "Debe dispararse el evento GameEvents.OnOrderTaken.");
                Assert.IsFalse(_table.HasPendingOrderToTake, "La mesa ya no debe reportar orden pendiente de tomar.");
            }
            finally
            {
                GameEvents.OnOrderTaken -= listener;
            }
        }

        [Test]
        public void Customer_InteractDirectly_TakesOrder()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            _customer.Interact();
            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState, "Interactuar directamente con el cliente debe tomar su comanda.");
        }

        [Test]
        public void Worker_ConfirmOrderTaken_WorksWithWorkerReference()
        {
            GameObject workerGO = new GameObject("TestWorker");
            WorkerController worker = workerGO.AddComponent<WorkerController>();
            _spawnedObjects.Add(workerGO);

            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            bool confirmed = _customer.ConfirmOrderTaken(worker);
            Assert.IsTrue(confirmed, "ConfirmOrderTaken con referencia a WorkerController debe ser exitoso.");
            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState);
        }

        [Test]
        public void OrderNotesUI_BuildsLayoutAndSlipWithoutRaycastBlocking()
        {
            GameObject canvasGO = new GameObject("TestCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            _spawnedObjects.Add(canvasGO);

            GameObject notesGO = new GameObject("TestNotesUI", typeof(RectTransform), typeof(TableOrderNotesUI));
            notesGO.transform.SetParent(canvasGO.transform, false);
            _spawnedObjects.Add(notesGO);

            var notesUI = notesGO.GetComponent<TableOrderNotesUI>();
            notesUI.EnsureLayout();

            Assert.IsNotNull(notesUI.headerBoardImage, "Debe existir imagen de cabecera.");
            Assert.IsFalse(notesUI.headerBoardImage.raycastTarget, "La cabecera no debe bloquear raycasts.");
            Assert.IsNotNull(notesUI.notesContainer, "Debe existir contenedor de notas.");
        }

        [Test]
        public void OrderNotesUI_DisplaysTableOrdersAccurately()
        {
            GameObject canvasGO = new GameObject("TestCanvas", typeof(Canvas), typeof(GraphicRaycaster));
            _spawnedObjects.Add(canvasGO);

            GameObject notesGO = new GameObject("TestNotesUI", typeof(RectTransform), typeof(TableOrderNotesUI));
            notesGO.transform.SetParent(canvasGO.transform, false);
            _spawnedObjects.Add(notesGO);

            var notesUI = notesGO.GetComponent<TableOrderNotesUI>();
            notesUI.EnsureLayout();

            _table.SetTableNumber(5);
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            notesUI.RefreshNotes();

            Transform slip = notesUI.notesContainer.Find("Slip_Table_5");
            Assert.IsNotNull(slip, "Debe generarse una ficha de comanda para la Mesa #5.");
        }

        [Test]
        public void WhenCustomerHasPlayerFocus_WorkerCannotStealOrder()
        {
            GameObject workerGO = new GameObject("TestWorkerFocus");
            WorkerController worker = workerGO.AddComponent<WorkerController>();
            _spawnedObjects.Add(workerGO);

            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            // El jugador está viendo/atendiendo al cliente
            _customer.SetPlayerFocus(20f);

            Assert.IsTrue(_customer.HasPlayerFocus, "El comensal debe tener HasPlayerFocus activo.");
            Assert.IsTrue(_table.HasPlayerFocus, "La mesa debe heredar HasPlayerFocus del comensal.");

            // El ayudante intenta tomar la comanda: debe ser RECHAZADO
            bool workerConfirmed = _customer.ConfirmOrderTaken(worker);
            Assert.IsFalse(workerConfirmed, "El ayudante NO debe poder tomar la comanda si el usuario tiene el foco activo.");
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, _customer.currentState, "El comensal debe permanecer en WaitingForOrderTaking para el jugador.");

            // El jugador toma la comanda
            bool playerConfirmed = _customer.ConfirmOrderTaken(null);
            Assert.IsTrue(playerConfirmed, "El jugador sí debe poder tomar la comanda.");
            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState);
        }

        [Test]
        public void Customer_Interact_SetsPlayerFocus_AndTakesOrderDirectly()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            _customer.Interact();

            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState, "Interactuar directamente con el cliente debe tomar la orden.");
            Assert.IsTrue(_customer.HasPlayerFocus, "Interactuar directamente con el cliente debe activar HasPlayerFocus para proteger diálogos.");
        }
    }
}
#endif
