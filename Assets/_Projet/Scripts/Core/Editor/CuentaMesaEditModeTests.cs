using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pedido del dueño 2026-12-24: al terminar, el cliente llama, el jugador le lleva la boleta,
    /// que tarda de 3 a 5 segundos, y recién ahí paga y se va.
    /// </summary>
    public class CuentaMesaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override bool SaveGame() => false;
        }

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly List<Object> created = new List<Object>();
        private object previousSave, previousEconomy;
        private EconomyManager economy;
        private SaveData save;

        private T Make<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private static FieldInfo InstanceField(System.Type type) => type.GetField("_instance", Any);

        [SetUp]
        public void SetUp()
        {
            previousSave = InstanceField(typeof(SaveManager)).GetValue(null);
            previousEconomy = InstanceField(typeof(EconomyManager)).GetValue(null);
            var manager = Make<MockSaveManager>("Guardado");
            manager.CurrentSave = save = new SaveData { coins = 0, level = 1, starterItemsGranted = true };
            InstanceField(typeof(SaveManager)).SetValue(null, manager);
            economy = Make<EconomyManager>("Economia");
            InstanceField(typeof(EconomyManager)).SetValue(null, economy);
            economy.RestoreCoinsSnapshot(0);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            InstanceField(typeof(SaveManager)).SetValue(null, previousSave);
            InstanceField(typeof(EconomyManager)).SetValue(null, previousEconomy);
        }

        private CustomerController Diner(Table table, Chair chair)
        {
            var diner = Make<CustomerController>("Comensal");
            diner.assignedTable = table;
            diner.assignedChair = chair;
            diner.currentState = CustomerState.Eating;
            return diner;
        }

        private static IEnumerator AskForBill(CustomerController diner)
        {
            var routine = (IEnumerator)typeof(CustomerController).GetMethod("RequestBillRoutine", Any).Invoke(diner, null);
            Assert.IsTrue(routine.MoveNext());
            return routine;
        }

        [Test]
        public void EscribirLaBoleta_TomaEntreTresYCincoSegundos()
        {
            Assert.AreEqual(3f, CustomerController.BillSecondsFor(1));
            Assert.AreEqual(3.5f, CustomerController.BillSecondsFor(2));
            Assert.AreEqual(5f, CustomerController.BillSecondsFor(8));
        }

        [Test]
        public void Grupo_PideUnaSolaCuenta_CuandoTodosTerminaron()
        {
            var table = Make<Table>("Mesa");
            var first = Diner(table, Make<Chair>("SillaA"));
            var second = Diner(table, Make<Chair>("SillaB"));
            var party = Make<CustomerPartyController>("Grupo");
            party.Setup(PartyType.Pareja, new List<CustomerController> { first, second });
            table.currentParty = party;
            first.currentState = second.currentState = CustomerState.Eating;

            AskForBill(first);
            Assert.IsFalse(first.BillRequested, "Todavía hay alguien comiendo.");
            Assert.IsNull(table.GetCustomerWaitingForBill());

            AskForBill(second);
            Assert.IsTrue(first.BillRequested);
            Assert.AreSame(first, table.GetCustomerWaitingForBill());
            Assert.AreEqual(CustomerState.Eating, first.currentState, "Sigue ocupando la mesa hasta pagar.");
        }

        [Test]
        public void QuienSeVa_NoBloqueaLaCuentaDelGrupo()
        {
            var table = Make<Table>("Mesa");
            var stays = Diner(table, Make<Chair>("SillaA"));
            var leaves = Diner(table, Make<Chair>("SillaB"));
            var party = Make<CustomerPartyController>("Grupo");
            party.Setup(PartyType.Pareja, new List<CustomerController> { stays, leaves });
            stays.currentState = CustomerState.Eating;
            leaves.currentState = CustomerState.Leaving;
            AskForBill(stays);
            Assert.IsTrue(stays.BillRequested);
        }

        [Test]
        public void FilaDeCaja_NoDuplicaTurnosYLiberaAlSiguiente()
        {
            var caja = Make<RestaurantPayments>("Caja");
            var a = Diner(null, null);
            var b = Diner(null, null);
            foreach (var cliente in new[] { a, b })
                typeof(CustomerController).GetProperty("Bill", Any).SetValue(cliente, CustomerController.BillStage.EnCaja);
            Assert.AreEqual(0, caja.TomarTurno(a));
            Assert.AreEqual(0, caja.TomarTurno(a));
            Assert.AreEqual(1, caja.TomarTurno(b));
            caja.DejarTurno(a);
            Assert.AreEqual(0, caja.TomarTurno(b));
        }

        [Test]
        public void SillaRetirada_NoDejaAlClienteEsperando()
        {
            var diner = Diner(null, null);
            var routine = (IEnumerator)typeof(CustomerController).GetMethod("RequestBillRoutine", Any).Invoke(diner, null);
            Assert.IsFalse(routine.MoveNext());
            Assert.AreEqual(CustomerController.BillStage.Paid, diner.Bill);
        }

        [Test]
        public void LlevarLaCuenta_CobraDeInmediatoConExtra_YSiNoQuedaEnLaCaja()
        {
            var register = Make<RestaurantPayments>("Caja");
            register.Receive(3000, 0, 0, 0, "Ana", "Humita", "", Vector3.zero, false);
            Assert.AreEqual(3000, save.cashPending, "Sin atender, el efectivo espera en la caja.");
            Assert.AreEqual(0, economy.Coins);
            register.CollectCash(false);
            Assert.AreEqual(3000, economy.Coins);

            var instance = typeof(RestaurantPayments).GetProperty("Instance", Any);
            object previous = instance.GetValue(null);
            try
            {
                instance.GetSetMethod(true).Invoke(null, new object[] { register });
                if (!RestaurantPayments.IsReady) Assert.Ignore("Hay un tutorial en curso en este editor.");
                Assert.IsTrue(RestaurantPayments.TryReceive(3000, 0, 0, 0, "Ana", "Humita", "", Vector3.zero, false, true));
                Assert.AreEqual(0, save.cashPending);
                Assert.AreEqual(6000 + RestaurantPayments.QuickTipFor(3000), economy.Coins);
                Assert.AreEqual(3000 + RestaurantPayments.QuickTipFor(3000), save.receipts[0].total, "La boleta muestra lo que se cobró.");
            }
            finally { instance.GetSetMethod(true).Invoke(null, new[] { previous }); }
        }

        [Test]
        public void BoletaEnBorrador_NoMuestraElTotal()
        {
            var root = new GameObject("Raiz", typeof(RectTransform));
            created.Add(root);
            foreach (bool card in new[] { false, true })
            {
                var receipt = RestaurantPayments.AddReceipt(new SaveData(), "Millaray", "Humita", 900, 50, 0, "", card);
                string all = "";
                foreach (var text in ReceiptPaperUI.Build(root.transform, receipt, true).GetComponentsInChildren<UnityEngine.UI.Text>())
                    all += text.text + "|";
                StringAssert.Contains("Humita", all);
                StringAssert.DoesNotContain(ChileanCurrency.Format(950), all);
            }
        }

        [Test]
        public void Ayudante_PreparaUnPlatoPorCadaClienteQueLoPidio()
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = "rec_prueba_cuenta";
            var covered = typeof(WorkerProductionPlanner).GetMethod("IsOrderCovered", Any);
            Assert.IsFalse((bool)covered.Invoke(null, new object[] { recipe, new List<RecipeSO> { recipe, recipe } }));

            var station = Make<CookingStation>("Cocina");
            CookingStation.allActiveStations.Add(station);
            try
            {
                station.currentRecipe = recipe;
                station.currentState = StationState.Cooking;
                Assert.IsTrue((bool)covered.Invoke(null, new object[] { recipe, new List<RecipeSO> { recipe } }));
                Assert.IsFalse((bool)covered.Invoke(null, new object[] { recipe, new List<RecipeSO> { recipe, recipe } }),
                    "Dos clientes pidieron lo mismo: falta un plato.");
            }
            finally { CookingStation.allActiveStations.RemoveAll(s => s == station); }
        }
    }
}
