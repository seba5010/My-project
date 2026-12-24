#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("PRUEBA_CICLO_SERVICIO_COMPLETO")]
    public sealed class CicloServicioCompletoEditModeTests
    {
        internal sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;
            public int PaymentRequests;
            public int Writes;
            public override void MarkDirty() => isSaveDirty = true;
            public override bool SaveGame() { Writes++; return true; }
            public override void RequestSaveSoon(string motivo)
            {
                if (motivo == "cobro_cliente") PaymentRequests++;
                base.RequestSaveSoon(motivo);
            }
        }

        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private readonly Stack<System.Action> restore = new Stack<System.Action>();
        private GameObject root;
        private MockSaveManager save;
        private EconomyManager economy;
        private OrderBoardService board;
        private CookingStation station;
        private KitchenActor actor;
        private Table table;
        private CustomerController customer;
        private RecipeSO recipe;
        private DishInstance dish;
        private int initialCoins, served, coinsAtEvent;
        private bool satisfied;

        internal T Create<T>() where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        // Leer el campo evita que el getter busque o cree gestores fuera de la prueba.
        internal void Bind<T>(T value, string name = "<Instance>k__BackingField")
        {
            var field = typeof(T).GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, typeof(T).Name + "." + name);
            object previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        [SetUp]
        public void SetUp()
        {
            InitializeService();
            recipe = StockRecipe("rec_completo_italiano");
            station = Create<CookingStation>();
            station.stationType = recipe.requiredStation;
            actor = Create<KitchenActor>();
            table = Create<Table>();
            customer = Create<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = 30f; // Sin propina aleatoria ni bono de aderezo.
            customer.eatingDuration = 0f;
            served = 0;
            GameEvents.OnCustomerServed += OnServed;
        }

        internal MockSaveManager InitializeService()
        {
            root = new GameObject(nameof(CicloServicioCompletoEditModeTests));
            // El cliente debe estar activo cuando la rutina de pago inicia la despedida.
            var saveObject = new GameObject("Guardado en memoria");
            saveObject.transform.SetParent(root.transform, false);
            saveObject.SetActive(false);
            save = saveObject.AddComponent<MockSaveManager>();
            Bind<SaveManager>(save, "_instance");
            Bind<CustomerManager>(null);
            Bind(Create<RecipeMasteryManager>(), "_instance");
            Bind<DeliveryCounter>(null);
            Bind<FrenzyManager>(null);
            Bind<MiracleManager>(null);
            Bind<ProgressionManager>(null);
            Bind<QuestManager>(null);
            Bind<FloatingTextManager>(null);
            economy = Create<EconomyManager>();
            Bind(economy, "_instance");
            initialCoins = save.CurrentSave.coins = economy.Coins;

            var inventory = Create<InventoryManager>();
            Bind(inventory);
            var recipes = Create<RecipeManager>();
            Bind(recipes, "_instance");
            board = Create<OrderBoardService>();
            Bind(board);
            board.Initialize();
            return save;
        }

        internal RecipeSO StockRecipe(string id)
        {
            var recipes = RecipeManager.Instance;
            var inventory = InventoryManager.Instance;
            var recipe = Resources.Load<RecipeSO>("Recipes/" + id);
            Assert.IsNotNull(recipe);
            Assert.AreEqual(1, recipe.unlockLevel);
            Assert.Greater(recipe.sellPrice, 0);
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);
            foreach (var req in recipe.requiredIngredients)
                Assert.IsTrue(inventory.AddItem(req.ingredient.ingredientID, req.amount));

            return recipe;
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnCustomerServed -= OnServed;
            if (customer != null)
            {
                customer.StopAllCoroutines();
                CustomerOrderDialoguePresenter.Shared.EndOrder(customer.CustomerSessionId);
            }
            if (board != null) board.Shutdown();
            if (station != null) CookingStation.allActiveStations.Remove(station);
            if (dish != null) Object.DestroyImmediate(dish.gameObject);
            if (root != null) Object.DestroyImmediate(root);
            while (restore.Count > 0) restore.Pop().Invoke();
        }

        private void OnServed(object diner, bool paid)
        {
            if (!ReferenceEquals(diner, customer)) return;
            served++;
            satisfied = paid;
            coinsAtEvent = economy.Coins;
        }

        private void CheckOrder(OrderBoardService.OrderState state, DishInstance expected = null)
        {
            Assert.IsTrue(board.TryGetOrder(table, customer, recipe, out var order));
            Assert.AreEqual(state, order.state);
            Assert.AreSame(expected, order.readyDish);
        }

        private void CheckUnpaid()
        {
            Assert.AreEqual(initialCoins, economy.Coins);
            Assert.AreEqual(initialCoins, save.CurrentSave.coins);
            Assert.Zero(served);
            Assert.Zero(save.PaymentRequests);
            Assert.Zero(save.Writes);
        }

        private void CookOrder()
        {
            table.RegisterDinerOrder(customer, recipe);
            typeof(CustomerController).GetMethod("PublishOrderEventOnce", Members).Invoke(customer, null);
            CheckOrder(OrderBoardService.OrderState.Pending);
            dish = Cook(station, actor, recipe);
            CheckOrder(OrderBoardService.OrderState.Ready, dish);
            CheckUnpaid();
        }

        internal static DishInstance Cook(CookingStation station, KitchenActor actor, RecipeSO recipe)
        {
            Assert.IsTrue(station.CanCook(recipe, out string reason), reason);
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            var nextPrep = typeof(CookingStation).GetField("nextPrepTime", Members);
            for (int i = 0; i < station.PreparationStepCount; i++)
            {
                nextPrep.SetValue(station, 0f);
                station.AdvancePreparation(i);
            }
            Assert.IsTrue(station.CommitCooking(actor));
            Assert.AreEqual(StationState.Cooking, station.currentState);
            station.AdvanceSuspendedTime(station.Duration);
            var dish = station.FinishedDish;
            Assert.IsNotNull(dish);
            Assert.AreSame(recipe, dish.recipeData);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            return dish;
        }

        [Test]
        public void Servicio_CobraPrecioDeRecetaAntesDelEventoYProgramaGuardado()
        {
            CookOrder();
            Assert.IsTrue(station.ReservePickup(actor));
            Assert.AreSame(dish, station.TakeFinishedDish(actor));
            Assert.IsTrue(customer.ReceiveDishFrom(dish, null));
            Assert.IsTrue(table.pendingDinerOrders[0].isServed);
            Assert.AreEqual(CustomerState.Eating, customer.currentState);
            CheckUnpaid();

            // Aislar el cobro de las marcas de inventario y de la entrega.
            save.isSaveDirty = false;
            var routine = (IEnumerator)typeof(CustomerController).GetMethod("WaitEatPayAndLeave", Members)
                .Invoke(customer, new object[] { false });
            routine.MoveNext(); // Con duracion cero llega al pago antes de ceder a la despedida.

            Assert.AreEqual(1, served);
            Assert.IsTrue(satisfied);
            Assert.AreEqual(initialCoins + recipe.sellPrice, coinsAtEvent);
            Assert.AreEqual(coinsAtEvent, economy.Coins);
            Assert.AreEqual(coinsAtEvent, save.CurrentSave.coins);
            CheckOrder(OrderBoardService.OrderState.Delivered);
            Assert.AreEqual(1, save.PaymentRequests);
            Assert.IsTrue(save.isSaveDirty);
            Assert.Zero(save.Writes);
        }

        [Test]
        public void Quemado_VuelveAPendienteYRechazaEntregaSinCobrar()
        {
            CookOrder();
            station.AdvanceSuspendedTime(station.GraceSeconds);
            Assert.AreEqual(StationState.Burnt, station.currentState);
            Assert.IsFalse(dish.isCooked);
            CheckOrder(OrderBoardService.OrderState.Pending);
            Assert.IsFalse(station.ReservePickup(actor));
            Assert.IsFalse(customer.ReceiveDishFrom(dish, null));
            Assert.IsFalse(table.pendingDinerOrders[0].isServed);
            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState);
            CheckOrder(OrderBoardService.OrderState.Pending);
            CheckUnpaid();
        }
    }
}
#endif
