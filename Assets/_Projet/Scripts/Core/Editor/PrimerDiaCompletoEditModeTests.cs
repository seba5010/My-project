#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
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
    /// <summary>
    /// Prueba de integración EditMode del primer día completo tras el tutorial en nivel 1:
    /// capital inicial de $250.000 CLP, apertura del restaurante, llegada de 3 clientes
    /// uno tras otro sin superar 2 simultáneos (decisión del dueño), servicio completo de 2
    /// recetas de cocina inicial, abandono de 1 cliente por paciencia, cierre del día,
    /// resumen del día en formato chileno, guardado, avance al día 2 y recarga verificando
    /// dinero, inventario y contadores en cero.
    /// </summary>
    [Category("L4_12_PRIMER_DIA")]
    public sealed class PrimerDiaCompletoEditModeTests
    {
        private readonly Stack<Action> restore = new Stack<Action>();
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<CustomerController> spawnedDiners = new List<CustomerController>();

        private GameObject root;
        private GameObject canvasObject;
        private UnityEngine.Random.State randomState;

        private string tempDirectory;
        private string savePath;
        private string previousSavePathOverride;
        private bool previousForceIgnoreBatchMode;
        private bool hadDayHistoryKey;
        private string previousDayHistory;

        private SaveManager saveManager;
        private EconomyManager economy;
        private InventoryManager inventory;
        private RecipeManager recipes;
        private RestaurantOperatingManager restaurant;
        private CustomerManager customerManager;
        private BuildManager buildManager;
        private WorldClockManager worldClock;
        private DeliveryCounter counter;
        private ShiftSummaryService shiftSummary;
        private DaySummaryUI summaryUI;

        private CookingStation fryStation;
        private CookingStation grillStation;
        private Table table1;
        private Table table2;
        private RecipeSO friesRecipe;
        private RecipeSO completoRecipe;
        private CustomerSO deterministicProfile;

        private int coinsChangedCount;
        private int servedSuccessCount;
        private int servedFailureCount;
        private int newDayObserved;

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

        private static object InvokeMethod(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            Assert.NotNull(method, target.GetType().Name + "." + name);
            return method.Invoke(target, args);
        }

        [SetUp]
        public void SetUp()
        {
            randomState = UnityEngine.Random.state;
            root = new GameObject(nameof(PrimerDiaCompletoEditModeTests));

            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_PrimerDia_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, SaveManager.SAVE_FILE_NAME);

            previousForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;
            var overrideField = typeof(SaveManager).GetField("saveFilePathOverride", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(overrideField);
            previousSavePathOverride = (string)overrideField.GetValue(null);
            SaveManager.SetSaveFilePathForTests(savePath);
            SaveManager.ForceIgnoreBatchModeForTests = true;

            var quittingField = typeof(SaveManager).GetField("_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic);
            if (quittingField != null)
            {
                var prevQuitting = quittingField.GetValue(null);
                restore.Push(() => quittingField.SetValue(null, prevQuitting));
                quittingField.SetValue(null, false);
            }

            hadDayHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            previousDayHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);
            DayStatsTracker.ClearDayHistory();

            // Desacoplar sistemas opcionales que no participan o que crearían objetos globales.
            Bind<QuestManager>(null);
            Bind<WorkerManager>(null);
            Bind<ProgressionManager>(null);
            Bind<FrenzyManager>(null);
            Bind<MiracleManager>(null);
            Bind<VillaDelChef.StoryEpisodes.StoryEpisodeService>(null);
            Bind<VillaDelChef.UI.FloatingTextManager>(null);
            Bind(new CustomerOrderDialoguePresenter(null), "shared");
            Bind(Create<RecipeMasteryManager>(false), "_instance");
            Bind(Create<AudioManager>(false), "_instance");

            saveManager = Create<SaveManager>(false);
            Bind(saveManager, "_instance");
            saveManager.LoadOrCreateData();
            saveManager.CurrentSave.hasStartedGame = true;
            saveManager.CurrentSave.tutorialCompleted = true;
            saveManager.CurrentSave.level = 1;
            saveManager.CurrentSave.gameDay = 1;
            saveManager.CurrentSave.currentDay = 1;
            saveManager.CurrentSave.coins = ChileEconomyPrices.InitialWorkingCapital;

            economy = Create<EconomyManager>(false);
            Bind(economy, "_instance");
            InvokeMethod(economy, "BindSaveManager");
            InvokeMethod(economy, "LoadFromSaveData", saveManager.CurrentSave);

            inventory = Create<InventoryManager>(false);
            Bind(inventory);
            InvokeMethod(inventory, "SubscribeToSaveManager");

            recipes = Create<RecipeManager>(false);
            Bind(recipes, "_instance");

            counter = Create<DeliveryCounter>(false);
            Bind(counter);
            counter.gameObject.SetActive(true);

            buildManager = Create<BuildManager>(false);
            Bind(buildManager);

            worldClock = Create<WorldClockManager>(false);
            Bind(worldClock);
            InvokeMethod(worldClock, "LoadClockFromSave");

            restaurant = Create<RestaurantOperatingManager>(false);
            Bind(restaurant);
            InvokeMethod(restaurant, "OnEnable");

            shiftSummary = Create<ShiftSummaryService>(false);
            Bind(shiftSummary);
            InvokeMethod(shiftSummary, "OnEnable");
            InvokeMethod(shiftSummary, "AttachOperatingManager");

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();
            DayStatsTracker.AttachOperatingManager(restaurant);

            canvasObject = new GameObject("PrimerDia_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(root.transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var summaryGo = new GameObject("PrimerDia_DaySummaryUI", typeof(RectTransform));
            summaryGo.transform.SetParent(canvasObject.transform, false);
            summaryUI = summaryGo.AddComponent<DaySummaryUI>();
            Bind(summaryUI);
            summaryUI.EnsureUI();
            summaryUI.AttachOperatingManager(restaurant);

            // Estaciones de la cocina inicial (Freidora y Parrilla)
            fryStation = Create<CookingStation>();
            fryStation.stationType = StationType.Freidora;
            if (!CookingStation.allActiveStations.Contains(fryStation))
                CookingStation.allActiveStations.Add(fryStation);

            grillStation = Create<CookingStation>();
            grillStation.stationType = StationType.Parrilla;
            if (!CookingStation.allActiveStations.Contains(grillStation))
                CookingStation.allActiveStations.Add(grillStation);

            friesRecipe = Resources.Load<RecipeSO>("Recipes/rec_fries");
            completoRecipe = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            Assert.NotNull(friesRecipe, "Debe existir Recipes/rec_fries");
            Assert.NotNull(completoRecipe, "Debe existir Recipes/rec_completo_italiano");
            Assert.AreEqual(1, friesRecipe.unlockLevel);
            Assert.AreEqual(1, completoRecipe.unlockLevel);

            recipes.allRecipes.Add(friesRecipe);
            recipes.allRecipes.Add(completoRecipe);
            recipes.UnlockRecipe(friesRecipe.recipeID);
            recipes.UnlockRecipe(completoRecipe.recipeID);

            StockIngredients(friesRecipe, 3);
            StockIngredients(completoRecipe, 3);
            Assert.IsTrue(recipes.IsRecipeOrderable(friesRecipe));
            Assert.IsTrue(recipes.IsRecipeOrderable(completoRecipe));

            // 2 mesas iniciales para que la limitación de 2 clientes simultáneos venga de la regla de nivel 1
            table1 = CreateTableWithChairs(new Vector2Int(4, 10));
            table2 = CreateTableWithChairs(new Vector2Int(8, 10));
            buildManager.activeFurniture.Add(table1);
            buildManager.activeFurniture.Add(table2);

            // Perfil determinista (sin propina aleatoria) para verificar cálculos exactos
            deterministicProfile = ScriptableObject.CreateInstance<CustomerSO>();
            deterministicProfile.customerID = "test_primer_dia";
            deterministicProfile.customerTitle = "Vecino";
            deterministicProfile.unlockLevel = 1;
            deterministicProfile.basePatienceSeconds = 60f;
            deterministicProfile.tipProbability = 0f;
            createdObjects.Add(deterministicProfile);

            customerManager = Create<CustomerManager>(false);
            Bind(customerManager);
            customerManager.availableCustomerTypes = new List<CustomerSO> { deterministicProfile };
            customerManager.gameObject.SetActive(true);
            InvokeMethod(customerManager, "Start");

            coinsChangedCount = 0;
            servedSuccessCount = 0;
            servedFailureCount = 0;
            newDayObserved = 0;
            GameEvents.OnCoinsChanged += HandleCoinsChanged;
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnNewDay += HandleNewDay;
        }

        [TearDown]
        public void TearDown()
        {
            GameEvents.OnCoinsChanged -= HandleCoinsChanged;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnNewDay -= HandleNewDay;

            try
            {
                if (summaryUI != null)
                {
                    summaryUI.DetachOperatingManager();
                    InvokeMethod(summaryUI, "OnDisable");
                }

                DayStatsTracker.DetachOperatingManager();
                DayStatsTracker.Reset();

                if (shiftSummary != null) InvokeMethod(shiftSummary, "OnDisable");
                if (restaurant != null) InvokeMethod(restaurant, "OnDisable");
                if (economy != null) InvokeMethod(economy, "UnbindSaveManager");
                if (inventory != null) InvokeMethod(inventory, "UnsubscribeFromSaveManager");
                if (customerManager != null) InvokeMethod(customerManager, "OnDestroy");

                foreach (var diner in spawnedDiners)
                {
                    if (diner != null)
                    {
                        InvokeMethod(diner, "OnDisable");
                        UnityEngine.Object.DestroyImmediate(diner.gameObject);
                    }
                }
                spawnedDiners.Clear();

                if (fryStation != null) CookingStation.allActiveStations.Remove(fryStation);
                if (grillStation != null) CookingStation.allActiveStations.Remove(grillStation);

                foreach (var obj in createdObjects)
                {
                    if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
                }
                createdObjects.Clear();

                if (root != null) UnityEngine.Object.DestroyImmediate(root);
            }
            finally
            {
                while (restore.Count > 0) restore.Pop()();
                UnityEngine.Random.state = randomState;

                SaveManager.SetSaveFilePathForTests(previousSavePathOverride);
                SaveManager.ForceIgnoreBatchModeForTests = previousForceIgnoreBatchMode;

                if (hadDayHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, previousDayHistory);
                else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);
                PlayerPrefs.Save();

                if (!string.IsNullOrEmpty(tempDirectory) && Directory.Exists(tempDirectory))
                {
                    try { Directory.Delete(tempDirectory, true); }
                    catch (Exception) { }
                }
            }
        }

        private void HandleCoinsChanged(int balance) => coinsChangedCount++;

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (satisfied) servedSuccessCount++;
            else servedFailureCount++;
        }

        private void HandleNewDay(int day) => newDayObserved = day;

        private Table CreateTableWithChairs(Vector2Int tablePos)
        {
            var table = Create<Table>();
            table.gridPosition = tablePos;
            table.transform.position = new Vector3(tablePos.x, tablePos.y, 0f);
            table.furnitureData = Resources.Load<FurnitureSO>("Furniture/table_wood");
            Assert.NotNull(table.furnitureData);

            foreach (var offset in new[] { Vector2Int.left, Vector2Int.right })
            {
                var chair = Create<Chair>();
                chair.gridPosition = tablePos + offset;
                chair.transform.position = new Vector3(chair.gridPosition.x, chair.gridPosition.y, 0f);
                Assert.IsTrue(table.RegisterChair(chair));
            }
            return table;
        }

        private void StockIngredients(RecipeSO recipe, int portions)
        {
            foreach (var req in recipe.requiredIngredients)
            {
                if (req.ingredient != null)
                {
                    Assert.IsTrue(inventory.AddItem(req.ingredient.ingredientID, portions * req.amount));
                }
            }
        }

        private Dictionary<string, int> SnapshotIngredientStock(params RecipeSO[] targetRecipes)
        {
            var stock = new Dictionary<string, int>();
            foreach (var rec in targetRecipes)
            {
                foreach (var req in rec.requiredIngredients)
                {
                    if (req.ingredient == null) continue;
                    string id = req.ingredient.ingredientID;
                    stock[id] = inventory.GetItemCount(id);
                }
            }
            return stock;
        }

        private CustomerController SpawnAndSeatCustomer(Table targetTable, out IEnumerator serviceRoutine)
        {
            var diner = customerManager.CreateSingleCustomerInstance(false);
            Assert.NotNull(diner, "Debe poder ingresar un comensal cuando hay cupo (máx 2 en nivel 1).");
            spawnedDiners.Add(diner);
            diner.transform.SetParent(root.transform, false);

            if (diner.orderBubble == null)
            {
                InvokeMethod(diner, "Awake");
                InvokeMethod(diner, "OnEnable");
            }

            Assert.IsTrue(targetTable.HasAvailableChair());
            diner.assignedTable = targetTable;
            diner.assignedChair = targetTable.GetFirstAvailableChair();
            diner.assignedChair.SetOccupied(true);
            targetTable.ReserveForCustomer(diner);
            InvokeMethod(diner, "SeatAtAssignedChair");
            targetTable.CustomerSeated(diner);

            var order = (IEnumerator)InvokeMethod(diner, "OrderAndEatRoutine", false);
            Assert.IsTrue(order.MoveNext());
            Assert.AreEqual(CustomerState.DecidingOrder, diner.currentState);
            Assert.IsTrue(order.MoveNext());
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, diner.currentState);
            Assert.NotNull(diner.orderedDish);
            Assert.IsTrue(diner.orderedDish == friesRecipe || diner.orderedDish == completoRecipe,
                "La receta pedida debe pertenecer a la cocina inicial.");

            Assert.IsTrue(targetTable.TakePendingOrderManual());
            targetTable.ClearPlayerFocus();
            Assert.IsFalse(diner.ConfirmOrderTaken());
            Assert.AreEqual(CustomerState.WaitingForFood, diner.currentState);
            Assert.IsTrue(order.MoveNext());

            serviceRoutine = (IEnumerator)order.Current;
            Assert.NotNull(serviceRoutine);
            return diner;
        }

        private CookingStation ResolveStationForRecipe(RecipeSO recipe)
        {
            if (recipe.requiredStation == StationType.Freidora) return fryStation;
            if (recipe.requiredStation == StationType.Parrilla) return grillStation;
            Assert.Fail($"Estación inesperada para cocina inicial: {recipe.requiredStation}");
            return null;
        }

        private void CookDeliverEatAndPay(CustomerController diner, Table targetTable, IEnumerator serviceRoutine,
            out int dishPrice, out int dishTip)
        {
            RecipeSO recipe = diner.orderedDish;
            CookingStation station = ResolveStationForRecipe(recipe);
            var actor = Create<KitchenActor>();

            Assert.IsTrue(station.CanCook(recipe, out string reason), reason);
            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);

            var nextPrepField = typeof(CookingStation).GetField("nextPrepTime", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(nextPrepField);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                nextPrepField.SetValue(station, 0f);
                station.AdvancePreparation(step);
            }

            Assert.IsTrue(station.CommitCooking(actor));
            Assert.IsFalse(diner.AdvancePatience(station.Duration));
            station.AdvanceSuspendedTime(station.Duration);
            Assert.AreEqual(StationState.DishReady, station.currentState);

            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            Assert.IsTrue(station.ReservePickup(actor));
            var dish = station.TakeFinishedDish(actor);
            Assert.NotNull(dish);
            createdObjects.Add(dish.gameObject);

            Assert.IsTrue(counter.DepositKitchenDish(actor, dish));
            var matched = counter.TakeSpecificDish(dish);
            Assert.AreSame(dish, matched);

            Assert.IsTrue(diner.ReceiveDish(dish));
            Assert.AreEqual(CustomerState.Eating, diner.currentState);

            // Avanzar comida y cobro
            Assert.IsTrue(serviceRoutine.MoveNext());
            diner.eatingDuration = 0f;
            Assert.IsTrue(serviceRoutine.MoveNext());
            Assert.IsTrue(diner.HadEatenMeal);

            // Retiro y limpieza de mesa
            if (diner.currentState != CustomerState.Leaving)
                Assert.IsTrue(((IEnumerator)InvokeMethod(diner, "LeaveRestaurantRoutine")).MoveNext());
            Assert.AreEqual(CustomerState.Leaving, diner.currentState);

            GameEvents.TriggerCustomerLeft(diner);
            diner.gameObject.SetActive(false);

            Assert.AreEqual(TableState.Dirty, targetTable.tableState);
            targetTable.StartCleaning();
            targetTable.FinishCleaning();
            Assert.AreEqual(TableState.Available, targetTable.tableState);

            dishPrice = recipe.sellPrice;
            // Bono manual (+10%) + aderezo base (+15%) en ambos casos deterministas
            dishTip = Mathf.RoundToInt(dishPrice * 0.10f) + Mathf.RoundToInt(dishPrice * 0.15f);
        }

        private void ExpirePatienceAndDepart(CustomerController diner, Table targetTable, IEnumerator serviceRoutine)
        {
            Assert.IsFalse(diner.AdvancePatience(1f));
            diner.currentPatience = 0f;
            Assert.IsTrue(serviceRoutine.MoveNext());
            Assert.IsFalse(diner.AdvancePatience(1f));

            if (diner.currentState != CustomerState.Leaving)
                Assert.IsTrue(((IEnumerator)InvokeMethod(diner, "LeaveRestaurantRoutine")).MoveNext());
            Assert.AreEqual(CustomerState.Leaving, diner.currentState);
            Assert.IsFalse(diner.HadEatenMeal);

            GameEvents.TriggerCustomerLeft(diner);
            diner.gameObject.SetActive(false);

            Assert.AreEqual(TableState.Available, targetTable.tableState);
        }

        [Test]
        public void PrimerDiaCompleto_Nivel1_Capital250Mil_TresClientesMax2_ResumenChileno_GuardadoYDiaSiguiente()
        {
            // 1. Verificar estado inicial: Día 1, Nivel 1, Capital inicial 250.000 CLP
            Assert.AreEqual(1, worldClock.DayOfPlaythrough);
            Assert.AreEqual(250000, economy.Coins);
            Assert.AreEqual("$250.000", economy.FormattedCoins);
            Assert.IsFalse(summaryUI.IsVisible);

            var initialStock = SnapshotIngredientStock(friesRecipe, completoRecipe);

            // 2. Abrir el restaurante
            restaurant.OpenRestaurant();
            Assert.IsTrue(restaurant.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Open, restaurant.State);
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
            Assert.AreEqual(0, DayStatsTracker.Tips);

            // 3. Llegan Cliente 1 y Cliente 2 (2 simultáneos, tope de nivel 1 por decisión del dueño)
            CustomerController c1 = SpawnAndSeatCustomer(table1, out IEnumerator service1);
            Assert.AreEqual(1, customerManager.ActiveCustomerCount);

            CustomerController c2 = SpawnAndSeatCustomer(table2, out IEnumerator service2);
            Assert.AreEqual(2, customerManager.ActiveCustomerCount);

            // Intentar admitir un 3er cliente mientras hay 2 activos: debe rechazarse
            Assert.IsNull(customerManager.CreateSingleCustomerInstance(false),
                "En nivel 1 no deben superarse 2 clientes simultáneos (decisión del dueño).");
            Assert.AreEqual(2, customerManager.ActiveCustomerCount);

            // Avanzar reloj durante la jornada (tick existente)
            for (int i = 0; i < 120; i++) worldClock.AdvanceGameMinute();

            // 4. Servir a Cliente 1 (cocina, entrega, pago y salida) -> libera cupo para Cliente 3
            CookDeliverEatAndPay(c1, table1, service1, out int price1, out int tip1);
            Assert.AreEqual(1, customerManager.ActiveCustomerCount);

            // 5. Llega Cliente 3 tras liberarse el cupo (sin superar 2 a la vez)
            CustomerController c3 = SpawnAndSeatCustomer(table1, out IEnumerator service3);
            Assert.AreEqual(2, customerManager.ActiveCustomerCount);

            // Avanzar reloj
            for (int i = 0; i < 120; i++) worldClock.AdvanceGameMinute();

            // 6. Servir a Cliente 2 (cocina, entrega, pago y salida)
            CookDeliverEatAndPay(c2, table2, service2, out int price2, out int tip2);
            Assert.AreEqual(1, customerManager.ActiveCustomerCount);

            // 7. Cliente 3 se va por paciencia sin pagar ni consumir ingredientes
            ExpirePatienceAndDepart(c3, table1, service3);
            Assert.AreEqual(0, customerManager.ActiveCustomerCount);

            int expectedIncome = price1 + price2;
            int expectedTips = tip1 + tip2;
            int expectedFinalCoins = 250000 + expectedIncome + expectedTips;

            Assert.AreEqual(2, servedSuccessCount);
            Assert.AreEqual(1, servedFailureCount);
            Assert.AreEqual(2, coinsChangedCount);
            Assert.AreEqual(expectedFinalCoins, economy.Coins);

            // Verificar descuento exacto de inventario: solo los platos cocinados (C1 y C2), no C3
            var expectedStock = new Dictionary<string, int>(initialStock);
            foreach (var req in c1.orderedDish.requiredIngredients)
                if (req.ingredient != null) expectedStock[req.ingredient.ingredientID] -= req.amount;
            foreach (var req in c2.orderedDish.requiredIngredients)
                if (req.ingredient != null) expectedStock[req.ingredient.ingredientID] -= req.amount;

            foreach (var kvp in expectedStock)
                Assert.AreEqual(kvp.Value, inventory.GetItemCount(kvp.Key), $"Stock tras servicio para {kvp.Key}");

            // 8. Cerrar el día y validar Resumen del Día en formato chileno
            restaurant.CloseRestaurant();
            Assert.IsFalse(restaurant.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Closed, restaurant.State);
            Assert.IsTrue(summaryUI.IsVisible, "Al cerrar el día debe mostrarse DaySummaryUI.");

            Assert.AreEqual($"Ingresos: {ChileanCurrency.Format(expectedIncome)}", summaryUI.IncomeText.text);
            Assert.AreEqual("Clientes atendidos: 2", summaryUI.CustomersServedText.text);
            Assert.AreEqual($"Propinas: {ChileanCurrency.Format(expectedTips)}", summaryUI.TipsText.text);

            // 9. Avanzar el reloj hasta el Día 2 usando AdvanceGameMinute() y guardar
            int minutesUntilMidnight = 1440 - worldClock.CurrentMinutesOfDay;
            for (int i = 0; i < minutesUntilMidnight; i++)
                worldClock.AdvanceGameMinute();

            Assert.AreEqual(2, worldClock.DayOfPlaythrough);
            Assert.AreEqual(2, newDayObserved);

            Assert.IsTrue(saveManager.SaveGame(), "Debe guardarse la partida en el archivo temporal de prueba.");
            Assert.IsTrue(File.Exists(savePath));

            // 10. Simular recarga completa desde disco y validar dinero, inventario, día 2 y contadores en cero
            economy.RestoreCoinsSnapshot(0);
            foreach (var kvp in expectedStock)
            {
                int current = inventory.GetItemCount(kvp.Key);
                if (current > 0) inventory.RemoveItem(kvp.Key, current);
            }
            // Restaurar SaveData desde el archivo guardado (RemoveItem modificó el CurrentSave en memoria)
            saveManager.LoadOrCreateData();
            InvokeMethod(worldClock, "LoadClockFromSave");

            Assert.AreEqual(expectedFinalCoins, economy.Coins, "Al recargar debe mantenerse el saldo exacto.");
            Assert.AreEqual(2, worldClock.DayOfPlaythrough, "Al recargar debe estar en el Día 2.");
            foreach (var kvp in expectedStock)
                Assert.AreEqual(kvp.Value, inventory.GetItemCount(kvp.Key), $"Al recargar debe mantenerse el stock de {kvp.Key}");

            // Abrir el restaurante en Día 2 y verificar contadores diarios y contables en cero
            restaurant.OpenRestaurant();
            Assert.IsFalse(summaryUI.IsVisible, "Al abrir el Día 2 el resumen debe ocultarse.");
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
            Assert.AreEqual(0, DayStatsTracker.Tips);
            Assert.AreEqual(0L, economy.TotalDishSales);
            Assert.AreEqual(0L, economy.TotalRegularTips);
        }
    }
}
#endif
