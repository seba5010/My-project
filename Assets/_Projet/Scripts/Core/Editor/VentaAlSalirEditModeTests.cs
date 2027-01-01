using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Al salir del restaurante o cerrar el juego, quien ya recibió su comida paga antes de guardar.
    /// </summary>
    public class VentaAlSalirEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override bool SaveGame() => false;
        }

        private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const int Price = 1000;
        private readonly List<Object> created = new List<Object>();
        private object previousSave, previousEconomy;
        private EconomyManager economy;
        private SaveData save;
        private RecipeSO recipe;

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

            recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = "rec_prueba_salida";
            recipe.sellPrice = Price;
            recipe.experienceReward = 0;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
            InstanceField(typeof(SaveManager)).SetValue(null, previousSave);
            InstanceField(typeof(EconomyManager)).SetValue(null, previousEconomy);
        }

        private CustomerController Diner(Table table, CustomerState state = CustomerState.Eating)
        {
            var diner = Make<CustomerController>("Comensal");
            diner.enabled = false; // sin caminata de salida en modo editor
            diner.assignedTable = table;
            diner.assignedChair = Make<Chair>("Silla");
            diner.orderedDish = recipe;
            diner.currentState = state;
            return diner;
        }

        private static void AskForBill(CustomerController diner)
        {
            var routine = (IEnumerator)typeof(CustomerController).GetMethod("RequestBillRoutine", Any).Invoke(diner, null);
            Assert.IsTrue(routine.MoveNext());
            Assert.IsTrue(diner.BillRequested);
        }

        private int Collected => economy.Coins + save.cashPending;

        private void AssertPaidOnce(CustomerController diner)
        {
            Assert.AreEqual(1, RestaurantPayments.CobrarMesasServidas());
            Assert.GreaterOrEqual(Collected, Price);
            Assert.AreEqual(CustomerState.Leaving, diner.currentState);
        }

        [Test]
        public void Comiendo_PagaAlSalir() => AssertPaidOnce(Diner(Make<Table>("Mesa")));

        [Test]
        public void CuentaPedida_PagaAlSalir()
        {
            var diner = Diner(Make<Table>("Mesa"));
            AskForBill(diner);
            AssertPaidOnce(diner);
        }

        [Test]
        public void CuentaEscribiendose_PagaAlSalir()
        {
            var diner = Diner(Make<Table>("Mesa"));
            AskForBill(diner);
            typeof(CustomerController).GetProperty("Bill", Any).GetSetMethod(true)
                .Invoke(diner, new object[] { CustomerController.BillStage.Writing });
            AssertPaidOnce(diner);
        }

        [Test]
        public void SinComidaTodavia_NoPaga()
        {
            var diner = Diner(Make<Table>("Mesa"), CustomerState.WaitingForFood);
            Assert.AreEqual(0, RestaurantPayments.CobrarMesasServidas());
            Assert.AreEqual(0, Collected);
            Assert.AreEqual(CustomerState.WaitingForFood, diner.currentState);
        }

        [Test]
        public void LlamadoDosVeces_CobraUnaSola()
        {
            AssertPaidOnce(Diner(Make<Table>("Mesa")));
            int first = Collected;
            Assert.AreEqual(0, RestaurantPayments.CobrarMesasServidas());
            Assert.AreEqual(first, Collected);
        }

        [Test]
        public void Grupo_PagaCadaUnoQueYaComio()
        {
            var table = Make<Table>("Mesa");
            var first = Diner(table);
            var second = Diner(table);
            var party = Make<CustomerPartyController>("Grupo");
            party.Setup(PartyType.Pareja, new List<CustomerController> { first, second });
            table.currentParty = party;
            first.currentState = second.currentState = CustomerState.Eating;

            Assert.AreEqual(2, RestaurantPayments.CobrarMesasServidas());
            Assert.GreaterOrEqual(Collected, Price * 2);
            int total = Collected;
            Assert.AreEqual(0, RestaurantPayments.CobrarMesasServidas());
            Assert.AreEqual(total, Collected);
        }
    }
}
