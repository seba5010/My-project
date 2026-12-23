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
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class ServicioCompletoEditModeTests
    {
        private readonly Stack<System.Action> restore = new Stack<System.Action>();
        private GameObject root;
        private Random.State randomState;
        private InventoryManager inventory;
        private EconomyManager economy;
        private CookingStation station;
        private DeliveryCounter counter;
        private CustomerController diner;
        private Table table;
        private RecipeSO recipe;
        private CustomerSO profile;
        private IEnumerator service;
        private int credits, successes, failures;

        private T Create<T>(bool active = true) where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(active);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        private void Bind<T>(T value, string name = "<Instance>k__BackingField")
        {
            var field = typeof(T).GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field, typeof(T).Name + "." + name);
            var previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private object Call(string name, params object[] args)
        {
            var method = typeof(CustomerController).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(method, name);
            return method.Invoke(diner, args);
        }

        [SetUp]
        public void Open()
        {
            randomState = Random.state;
            root = new GameObject(nameof(ServicioCompletoEditModeTests));
            // Los gestores se usan por referencia. Evitar Awake, carga de partida y altas autom?ticas.
            Bind<CustomerManager>(null);
            // Sin partida cargada, OpenRestaurant no persiste en disco.
            Bind(Create<SaveManager>(false), "_instance");
            Bind(Create<RecipeMasteryManager>(false), "_instance");
            // El getter de audio crea un objeto global si no hay instancia.
            Bind(Create<AudioManager>(false), "_instance");
            Bind<QuestManager>(null);
            Bind<WorkerManager>(null);
            Bind<WorldClockManager>(null);
            Bind<VillaDelChef.Progression.ProgressionManager>(null);
            Bind<FrenzyManager>(null);
            Bind<MiracleManager>(null);
            Bind<VillaDelChef.StoryEpisodes.StoryEpisodeService>(null);
            Bind<VillaDelChef.UI.FloatingTextManager>(null);
            Bind(new CustomerOrderDialoguePresenter(null), "shared");
            Bind(economy = Create<EconomyManager>(false), "_instance");
            Bind(inventory = Create<InventoryManager>(false));
            Bind(counter = Create<DeliveryCounter>(false));
            counter.gameObject.SetActive(true);
            var recipes = Create<RecipeManager>(false);
            Bind(recipes, "_instance");
            var restaurant = Create<RestaurantOperatingManager>(false);
            Bind(restaurant);
            restaurant.OpenRestaurant();
            Assert.IsTrue(restaurant.IsOpen);

            station = Create<CookingStation>();
            station.stationType = StationType.Freidora;
            if (!CookingStation.allActiveStations.Contains(station))
                CookingStation.allActiveStations.Add(station);
            recipe = Resources.Load<RecipeSO>("Recipes/rec_fries");
            Assert.NotNull(recipe);
            Assert.AreEqual(StationType.Freidora, recipe.requiredStation);
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);
            foreach (var req in recipe.requiredIngredients)
                Assert.IsTrue(inventory.AddItem(req.ingredient.ingredientID, 2 * req.amount));
            AssertStock(2);
            Assert.IsTrue(recipes.IsRecipeOrderable(recipe));

            table = Create<Table>();
            table.furnitureData = Resources.Load<FurnitureSO>("Furniture/table_wood");
            Assert.NotNull(table.furnitureData);
            foreach (var offset in new[] { Vector2Int.left, Vector2Int.right })
            {
                var chair = Create<Chair>();
                chair.gridPosition = offset;
                chair.transform.position = new Vector3(offset.x, offset.y);
                Assert.IsTrue(table.RegisterChair(chair));
                Assert.AreSame(table, chair.attachedTable);
            }
            credits = successes = failures = 0;
        }

        [TearDown]
        public void Close()
        {
            GameEvents.OnCoinsChanged -= CountCredit;
            GameEvents.OnCustomerServed -= CountService;
            try
            {
                if (diner != null) Call("OnDisable");
                if (station != null) CookingStation.allActiveStations.Remove(station);
                if (root != null) Object.DestroyImmediate(root);
                if (profile != null) Object.DestroyImmediate(profile);
            }
            finally
            {
                while (restore.Count > 0) restore.Pop()();
                Random.state = randomState;
            }
        }

        private void CountCredit(int balance) => credits++;
        private void CountService(object customer, bool satisfied)
        {
            if (!ReferenceEquals(customer, diner)) return;
            if (satisfied) successes++;
            else failures++;
        }

        private void TakeOrder(int balance)
        {
            economy.RestoreCoinsSnapshot(balance);
            GameEvents.OnCoinsChanged += CountCredit;
            GameEvents.OnCustomerServed += CountService;
            diner = Create<CustomerController>(false);
            profile = ScriptableObject.CreateInstance<CustomerSO>();
            profile.tipProbability = 0f; // Solo bonos deterministas por atención manual y aderezo.
            diner.customerData = profile;
            // Awake asigna CustomerSessionId. Si Unity activ? al cliente, OnEnable ya corri?.
            diner.gameObject.SetActive(true);
            if (string.IsNullOrEmpty(diner.CustomerSessionId))
            {
                Call("Awake");
                Call("OnEnable");
            }
            Assert.IsTrue(table.HasAvailableChair());
            diner.assignedTable = table;
            diner.assignedChair = table.GetFirstAvailableChair();
            diner.assignedChair.SetOccupied(true);
            table.ReserveForCustomer(diner);
            Assert.AreEqual(TableState.Reserved, table.tableState);
            Call("SeatAtAssignedChair");
            table.CustomerSeated(diner);
            Assert.AreEqual(TableState.Occupied, table.tableState);
            Assert.AreEqual(diner.assignedChair.GetSitPosition(), diner.transform.position);

            var order = (IEnumerator)Call("OrderAndEatRoutine", false);
            Assert.IsTrue(order.MoveNext());
            Assert.AreEqual(CustomerState.DecidingOrder, diner.currentState);
            Assert.IsTrue(order.MoveNext());
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, diner.currentState);
            Assert.AreSame(recipe, diner.orderedDish);
            Assert.IsTrue(diner.orderBubble.activeSelf);
            Assert.IsTrue(table.TakePendingOrderManual());
            table.ClearPlayerFocus();
            Assert.IsFalse(diner.ConfirmOrderTaken());
            Assert.AreEqual(CustomerState.WaitingForFood, diner.currentState);
            Assert.AreEqual(1, table.pendingDinerOrders.Count);
            Assert.AreSame(diner, table.FindPendingOrderForRecipe(recipe).customer);
            Assert.IsTrue(order.MoveNext());
            service = (IEnumerator)order.Current;
            Assert.IsTrue(diner.patienceBar.activeSelf);
            Assert.AreEqual(0, credits);
        }

        private void AssertStock(int portions)
        {
            foreach (var req in recipe.requiredIngredients)
                Assert.AreEqual(portions * req.amount, inventory.GetItemCount(req.ingredient.ingredientID),
                    req.ingredient.ingredientID);
        }

        private void CookAndServe()
        {
            var actor = Create<KitchenActor>();
            Assert.IsTrue(station.CanCook(recipe, out string reason), reason);
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            var next = typeof(CookingStation).GetField("nextPrepTime", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(next);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                next.SetValue(station, 0f);
                station.AdvancePreparation(step);
            }
            AssertStock(2);
            Assert.IsTrue(station.CommitCooking(actor));
            Assert.IsFalse(station.CommitCooking(actor));
            AssertStock(1);
            Assert.IsFalse(diner.AdvancePatience(station.Duration));
            station.AdvanceSuspendedTime(station.Duration);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            Assert.IsTrue(station.ReservePickup(actor));
            var dish = station.TakeFinishedDish(actor);
            Assert.NotNull(dish);
            restore.Push(() => { if (dish != null) Object.DestroyImmediate(dish.gameObject); });
            Assert.AreSame(recipe, dish.recipeData);
            Assert.IsNull(station.TakeFinishedDish(actor));
            Assert.IsTrue(counter.DepositKitchenDish(actor, dish));
            Assert.AreSame(dish, counter.FindMatchingDish(recipe));
            Assert.AreSame(dish, counter.TakeSpecificDish(dish));
            Assert.IsFalse(dish.isReserved);
            Assert.IsTrue(diner.ReceiveDish(dish));
            Assert.IsTrue(table.pendingDinerOrders[0].isServed);
            Assert.IsFalse(table.pendingDinerOrders[0].isDeliveryReserved);
            Assert.AreSame(dish, diner.personalDish);
            Assert.AreEqual(CustomerState.Eating, diner.currentState);
            Assert.AreEqual(0, credits);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Servicio_CobraUnaVezYLimpiaLaMesa(bool nearLimit)
        {
            int price = recipe.sellPrice;
            int balance = nearLimit ? int.MaxValue - price - 3 : 500;
            int tip = Mathf.RoundToInt(price * 0.10f) + Mathf.RoundToInt(price * 0.15f);
            int creditedTip = nearLimit ? 3 : tip;
            TakeOrder(balance);
            CookAndServe();
            // Ejecutar una iteración de comida antes de acortar la espera sin reloj.
            Assert.IsTrue(service.MoveNext());
            Assert.AreEqual(CustomerState.Eating, diner.currentState);
            Assert.AreEqual(0, credits);
            diner.eatingDuration = 0f;
            Assert.IsTrue(service.MoveNext());
            Assert.IsTrue(diner.HadEatenMeal);
            Assert.IsFalse((bool)Call("TryBeginPayment"));
            Depart();
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.needsCleaning);
            Assert.IsFalse(table.HasAvailableChair());
            table.StartCleaning();
            Assert.AreEqual(TableState.Cleaning, table.tableState);
            table.FinishCleaning();
            AssertReleased();
            AssertStock(1);
            Assert.AreEqual(1, credits);
            Assert.AreEqual(1, successes);
            Assert.AreEqual(0, failures);
            Assert.AreEqual(price, economy.TotalDishSales);
            Assert.AreEqual(creditedTip, economy.TotalRegularTips);
            Assert.AreEqual(balance + price + creditedTip, economy.Coins);
        }

        [Test]
        public void PacienciaAgotada_AbandonaSinPagarNiReservar()
        {
            TakeOrder(500);
            Assert.IsFalse(diner.AdvancePatience(1f));
            Assert.Less(diner.currentPatience, diner.maxPatience);
            // El iterador debe consumir el único flanco de timeout en su propio tick.
            diner.currentPatience = 0f;
            Assert.IsTrue(service.MoveNext());
            Assert.IsFalse(diner.AdvancePatience(1f));
            Depart();
            AssertReleased();
            AssertStock(2);
            Assert.IsFalse(diner.HadEatenMeal);
            Assert.AreEqual(0, credits);
            Assert.AreEqual(0, successes);
            Assert.AreEqual(1, failures);
            Assert.AreEqual(500, economy.Coins);
            Assert.AreEqual(0, economy.TotalDishSales);
            Assert.AreEqual(0, economy.TotalRegularTips);
        }

        private void Depart()
        {
            // En EditMode StartCoroutine puede dejar la salida sin iniciar.
            // Avanzar hasta el primer tramo de navegación, sin mapa ni despawn.
            if (diner.currentState != CustomerState.Leaving)
                Assert.IsTrue(((IEnumerator)Call("LeaveRestaurantRoutine")).MoveNext());
            Assert.AreEqual(CustomerState.Leaving, diner.currentState);
        }

        private void AssertReleased()
        {
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsTrue(table.HasAvailableChair());
            Assert.IsFalse(table.needsCleaning || table.isReserved || table.isCleaningReserved || table.isOrderTakingReserved);
            Assert.IsNull(table.currentCustomer);
            Assert.IsNull(table.currentOrder);
            Assert.IsNull(table.currentParty);
            Assert.IsEmpty(table.pendingDinerOrders);
            Assert.IsFalse(table.HasAnyActiveServingVisuals());
            foreach (var chair in table.chairs) Assert.IsFalse(chair.isOccupied);
            Assert.IsNull(diner.assignedChair);
            Assert.IsNull(diner.assignedTable);
            Assert.IsNull(diner.personalDish);
            Assert.IsFalse(diner.orderBubble.activeSelf);
            Assert.IsFalse(diner.patienceBar.activeSelf);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);
            Assert.IsEmpty(counter.readyDishes);
            var slots = typeof(DeliveryCounter).GetField("kitchenSlots", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(slots);
            Assert.IsEmpty((HashSet<KitchenActor>)slots.GetValue(counter));
        }
    }
}
#endif
