#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_SMOKE_DIA")]
    public sealed class SmokeDiaEditModeTests
    {
        private const string Path = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const BindingFlags PrivateInstance = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly Stack<Action> restore = new Stack<Action>();
        private readonly List<string> errors = new List<string>();

        private sealed class MemorySave : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData
            {
                hasStartedGame = true, prologueCompleted = true, tutorialCompleted = true,
                restaurantOpen = false
            };
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() => isSaveDirty = true;
            public override bool SaveGame() { isSaveDirty = false; return true; }
        }

        // EditMode no ejecuta Awake. Evitar getters que buscan o crean managers en otras escenas.
        private void Bind<T>(T manager) where T : Component
        {
            var type = typeof(T);
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            var field = type.GetField("_instance", flags) ?? type.GetField("<Instance>k__BackingField", flags);
            Assert.NotNull(field, type.Name);
            var previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, manager);
        }

        private void Capture(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                errors.Add(message + "\n" + trace);
        }

        // Initialize conecta cuatro eventos estáticos. Devolver los observadores y contadores
        // al estado de entrada evita que este smoke afecte a la siguiente prueba de la suite.
        private void BeginDayStats()
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            void Preserve(FieldInfo field)
            {
                Assert.NotNull(field);
                var value = field.GetValue(null);
                restore.Push(() => field.SetValue(null, value));
            }
            Preserve(typeof(GameEvents).GetField(nameof(GameEvents.OnCustomerServed), flags));
            Preserve(typeof(GameEvents).GetField(nameof(GameEvents.OnQuestProgressMade), flags));
            Preserve(typeof(EconomyManager).GetField(nameof(EconomyManager.OnCoinsEarned), flags));
            Preserve(typeof(MiracleManager).GetField(nameof(MiracleManager.OnMiracleActivated), flags));
            foreach (var field in typeof(DayStatsTracker).GetFields(flags))
                if (!field.IsInitOnly && !field.IsLiteral) Preserve(field);

            var attached = typeof(DayStatsTracker).GetField("attachedOperatingManager", flags);
            var previous = (RestaurantOperatingManager)attached.GetValue(null);
            restore.Push(() =>
            {
                DayStatsTracker.DetachOperatingManager();
                if (previous != null) DayStatsTracker.AttachOperatingManager(previous);
            });
            DayStatsTracker.Initialize();
        }

        [Test, MaxTime(59000)]
        public void DosClientesPaganYElCierreMuestraLasVentas()
        {
            errors.Clear();
            var random = Random.state;
            var original = SceneManager.GetActiveScene();
            var source = SceneManager.GetSceneByPath(Path);
            bool opened = false;
            Scene sandbox = default;
            const string memoryKey = "VDC.Service.Memory";
            bool previousMemory = UnityEditor.SessionState.GetBool(memoryKey, false);
            Application.logMessageReceived += Capture;
            try
            {
                // Protege también los callbacks de apertura/cierre con referencias previas.
                UnityEditor.SessionState.SetBool(memoryKey, true);
                Assert.IsTrue(SaveManager.InMemoryFirstSession);
                var quitting = typeof(SaveManager).GetField("_applicationQuitting", BindingFlags.NonPublic | BindingFlags.Static);
                var previousQuitting = quitting.GetValue(null);
                restore.Push(() => quitting.SetValue(null, previousQuitting));
                quitting.SetValue(null, false);
                sandbox = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                Assert.IsTrue(sandbox.IsValid() && sandbox.isLoaded);
                var root = new GameObject("VDC_SMOKE_DIA");
                SceneManager.MoveGameObjectToScene(root, sandbox);
                var save = root.AddComponent<MemorySave>();
                Bind<SaveManager>(save);
                Assert.AreSame(save, SaveManager.Instance);
                if (!source.isLoaded)
                {
                    source = EditorSceneManager.OpenScene(Path, OpenSceneMode.Additive);
                    opened = true;
                    Assert.IsTrue(source.IsValid() && source.isLoaded);
                }
                Random.InitState(12022);
                RunService(source, root, save.CurrentSave, useCopies: !opened);
            }
            finally
            {
                try
                {
                    if (original.IsValid() && original.isLoaded) SceneManager.SetActiveScene(original);
                    if (opened && source.isLoaded) EditorSceneManager.CloseScene(source, true);
                    if (sandbox.isLoaded) EditorSceneManager.CloseScene(sandbox, true);
                }
                finally
                {
                    try { while (restore.Count > 0) restore.Pop()(); }
                    finally
                    {
                        UnityEditor.SessionState.SetBool(memoryKey, previousMemory);
                        Random.state = random;
                        Application.logMessageReceived -= Capture;
                    }
                }
            }
            Assert.IsEmpty(errors, string.Join("\n", errors));
        }

        private void RunService(Scene source, GameObject root, SaveData data, bool useCopies)
        {
            var recipe = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            var profile = Resources.Load<CustomerSO>("Customers/cust_normal");
            Assert.NotNull(recipe);
            Assert.NotNull(profile);
            var roots = source.GetRootGameObjects();
            var station = roots.SelectMany(r => r.GetComponentsInChildren<CookingStation>())
                .Single(s => s.stationType == recipe.requiredStation);
            var table = roots.SelectMany(r => r.GetComponentsInChildren<Table>())
                .OrderBy(t => t.tableNumber).First(t => t.HasAvailableChair());
            // Si ya estaba abierta, preservar incluso los cambios sin guardar del usuario.
            if (useCopies)
            {
                station = Object.Instantiate(station, root.transform);
                table = Object.Instantiate(table, root.transform);
                Assert.IsTrue(table.chairs.All(c => c != null && c.transform.IsChildOf(table.transform)));
            }

            var operating = root.AddComponent<RestaurantOperatingManager>();
            var customers = root.AddComponent<CustomerManager>();
            var clock = root.AddComponent<WorldClockManager>();
            var economy = root.AddComponent<EconomyManager>();
            var inventory = root.AddComponent<InventoryManager>();
            var recipes = root.AddComponent<RecipeManager>();
            var actor = root.AddComponent<KitchenActor>();
            Bind(operating);
            Bind(customers);
            Bind(clock);
            Bind(economy);
            Bind(inventory);
            Bind(recipes);
            Bind(root.AddComponent<RecipeMasteryManager>());
            Bind(root.AddComponent<AudioManager>());
            economy.RestoreCoinsSnapshot(data.coins);
            int initial = economy.Coins;
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);
            foreach (var item in recipe.requiredIngredients)
                Assert.IsTrue(inventory.AddItem(item.ingredient.ingredientID, 2 * item.amount));

            BeginDayStats();
            var canvas = new GameObject("Canvas", typeof(Canvas));
            SceneManager.MoveGameObjectToScene(canvas, root.scene);
            var panel = new GameObject("Resumen", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            var summary = panel.AddComponent<DaySummaryUI>();
            summary.EnsureUI();
            summary.AttachOperatingManager(operating);
            operating.OpenRestaurant();
            Assert.IsTrue(operating.IsOpen && data.restaurantOpen);
            Assert.IsFalse(summary.IsVisible);
            Assert.Zero(DayStatsTracker.Income);
            // Enlazar los eventos de servicio. Start también arrancaría el generador aleatorio.
            var left = (Action<object>)Delegate.CreateDelegate(typeof(Action<object>), customers,
                typeof(CustomerManager).GetMethod("HandleCustomerLeft", PrivateInstance));
            var served = (Action<object, bool>)Delegate.CreateDelegate(typeof(Action<object, bool>), customers,
                typeof(CustomerManager).GetMethod("HandleCustomerServed", PrivateInstance));
            GameEvents.OnCustomerLeft += left;
            GameEvents.OnCustomerServed += served;
            try
            {
                foreach (int hour in new[] { 12, 20 })
                {
                    AdvanceTo(clock, hour);
                    Serve(customers, profile, table, recipe, station, actor, economy);
                    Assert.Zero(customers.ActiveCustomerCount);
                }
            }
            finally
            {
                GameEvents.OnCustomerLeft -= left;
                GameEvents.OnCustomerServed -= served;
            }
            AdvanceTo(clock, 22);
            clock.SyncToSave();
            Assert.AreEqual(22 * 60, data.gameTimeMinutes);
            Assert.AreEqual(2, DayStatsTracker.CustomersServed);
            Assert.AreEqual(2, data.customersServedTotal);
            foreach (var item in recipe.requiredIngredients)
                Assert.Zero(inventory.GetItemCount(item.ingredient.ingredientID));

            // El historial escribe PlayerPrefs. El panel tiene su propia suscripción al cierre.
            DayStatsTracker.DetachOperatingManager();
            operating.CloseRestaurant();
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
            Assert.IsFalse(data.restaurantOpen);
            Assert.Greater(economy.Coins, initial);
            Assert.AreEqual(economy.Coins, data.coins);
            Assert.Greater(DayStatsTracker.Income, 0);
            Assert.AreEqual(economy.TotalDishSales, (long)DayStatsTracker.Income);
            Assert.IsTrue(summary.IsVisible);
            Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(DayStatsTracker.Income)}", summary.IncomeText.text);
        }

        private static void AdvanceTo(WorldClockManager clock, int hour)
        {
            int minutes = hour * 60 - clock.CurrentMinutesOfDay;
            Assert.That(minutes, Is.InRange(1, 1440));
            for (int i = 0; i < minutes; i++) clock.AdvanceGameMinute();
            Assert.AreEqual(hour, clock.CurrentHour);
        }

        private static void Serve(CustomerManager customers, CustomerSO profile, Table table, RecipeSO recipe,
            CookingStation station, KitchenActor actor, EconomyManager economy)
        {
            Assert.IsTrue(RestaurantOperatingManager.Instance.IsOpen);
            Assert.IsTrue(table.HasAvailableChair());
            var chair = table.GetFirstAvailableChair();
            // resuming=true inicializa y registra al cliente sin arrancar navegación ni elegir al azar.
            var spawn = typeof(CustomerManager).GetMethod("InstantiateCustomer", PrivateInstance);
            Assert.NotNull(spawn);
            var customer = (CustomerController)spawn.Invoke(customers, new object[] { profile, null, false, true });
            Assert.NotNull(customer);
            GameEvents.TriggerCustomerArrived(customer);
            Assert.AreEqual(1, customers.ActiveCustomerCount);
            table.ReserveForCustomer(customer);
            customer.assignedTable = table;
            customer.assignedChair = chair;
            chair.SetOccupied(true);
            table.CustomerSeated(customer);
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(customer.ConfirmOrderTaken());
            Assert.AreSame(customer, table.FindPendingOrderForRecipe(recipe)?.customer);

            Assert.IsTrue(station.CanCook(recipe, out string reason), reason);
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            var delay = typeof(CookingStation).GetField("nextPrepTime", PrivateInstance);
            Assert.NotNull(delay);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                delay.SetValue(station, 0f);
                station.AdvancePreparation(step);
            }
            Assert.IsTrue(station.CommitCooking(actor));
            Assert.Greater(station.totalCookTime, 0f);
            Assert.IsFalse(customer.AdvancePatience(station.totalCookTime));
            station.AdvanceSuspendedTime(station.totalCookTime);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsTrue(station.ReservePickup(actor));
            var dish = station.TakeFinishedDish(actor);
            Assert.NotNull(dish);
            Assert.AreSame(recipe, dish.recipeData);
            Assert.IsTrue(customer.ReceiveDish(dish));
            Assert.AreEqual(CustomerState.Eating, customer.currentState);

            int before = economy.Coins;
            long sales = economy.TotalDishSales;
            customer.eatingDuration = 0f;
            // Avanzar hasta el primer yield tras el cobro, sin esperar frames de despedida.
            Step(customer, "WaitEatPayAndLeave", false);
            Assert.IsTrue(customer.HadEatenMeal);
            Assert.Greater(economy.TotalDishSales, sales);
            Assert.Greater(economy.Coins, before);
            if (customer.assignedTable != null) Step(customer, "LeaveRestaurantRoutine");
            Assert.IsNull(customer.assignedTable);
            Assert.IsNull(table.currentCustomer);
            Assert.IsFalse(chair.isOccupied);
            Assert.AreEqual(TableState.Dirty, table.tableState);
            GameEvents.TriggerCustomerLeft(customer);
            customer.gameObject.SetActive(false);
            Assert.IsEmpty(customers.activeCustomers);
            table.StartCleaning();
            table.FinishCleaning();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsTrue(table.HasAvailableChair());
            Assert.IsEmpty(table.pendingDinerOrders);
        }

        private static void Step(CustomerController customer, string method, params object[] args)
        {
            var routine = typeof(CustomerController).GetMethod(method, PrivateInstance);
            Assert.NotNull(routine, method);
            var iterator = (IEnumerator)routine.Invoke(customer, args);
            try { iterator.MoveNext(); }
            finally { (iterator as IDisposable)?.Dispose(); }
        }
    }
}
#endif
