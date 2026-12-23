using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public sealed class ServiceLoopEditModeTests
    {
        private sealed class MemorySave : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() { }
            public override bool SaveGame() => true;
        }

        private readonly List<Object> created = new List<Object>();
        private readonly Dictionary<FieldInfo, object> previous = new Dictionary<FieldInfo, object>();
        private List<CookingStation> stations;
        private List<ApplianceWorkstation> appliances;
        private MemorySave save;

        private T Create<T>() where T : Component
        {
            var go = new GameObject("ServiceLoop_" + typeof(T).Name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private void Bind<T>(T instance, string field = "_instance")
        {
            var info = typeof(T).GetField(field, BindingFlags.Static | BindingFlags.NonPublic);
            previous.Add(info, info.GetValue(null));
            info.SetValue(null, instance);
        }

        [SetUp]
        public void SetUp()
        {
            stations = new List<CookingStation>(CookingStation.allActiveStations);
            appliances = new List<ApplianceWorkstation>(ApplianceWorkstation.Active);
            CookingStation.allActiveStations.Clear();
            ApplianceWorkstation.Active.Clear();
            save = Create<MemorySave>();
            Bind<SaveManager>(save);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; --i)
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            created.Clear();
            foreach (var pair in previous) pair.Key.SetValue(null, pair.Value);
            previous.Clear();
            CookingStation.allActiveStations.Clear();
            CookingStation.allActiveStations.AddRange(stations);
            ApplianceWorkstation.Active.Clear();
            ApplianceWorkstation.Active.AddRange(appliances);
        }

        private RecipeManager Menu(params RecipeSO[] recipes)
        {
            var manager = Create<RecipeManager>();
            manager.allRecipes = new List<RecipeSO>(recipes);
            var unlocked = (HashSet<string>)typeof(RecipeManager)
                .GetField("unlockedRecipeIDs", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            foreach (var recipe in recipes) unlocked.Add(recipe.recipeID);
            return manager;
        }

        [TestCase("prep_partir_papaya", false)]
        [TestCase("prep_cortar_papaya", true)]
        [TestCase("prep_amasar_churrasca", false)]
        public void SavedPreparationRestoresOutputAndProgress(string id, bool ready)
        {
            var prep = Resources.Load<RecipeSO>("Recipes/" + id);
            var manager = Create<CraftingManager>();
            Bind(manager);
            manager.LoadRecipesDatabase();
            var table = Create<CraftingStation>();
            table.stationType = CraftingStationType.MesaAmasado;
            table.instanceID = "test-mesa";
            save.CurrentSave.craftingStations.Add(new CraftingStationSaveEntry {
                instanceID = table.instanceID, currentCraftID = id, totalDuration = 4f,
                remainingTime = ready ? 0f : 2f, isReadyToCollect = ready
            });
            manager.RegisterStation(table);
            var appliance = ApplianceWorkstation.Ensure(table);
            Assert.AreEqual(ready ? StationState.DishReady : StationState.Cooking, appliance.State);
            Assert.AreEqual(ready ? 4f : 2f, appliance.Elapsed);
            Assert.AreSame(prep.outputIngredient, appliance.CurrentOperation.output);
            Assert.AreEqual(prep.outputAmount, appliance.CurrentOperation.amount);
            manager.PopulateSaveData(save.CurrentSave);
            Assert.AreEqual(id, save.CurrentSave.craftingStations[0].currentCraftID);
        }

        [Test]
        public void KneadingTableEnablesPapayaChainWithStove()
        {
            save.CurrentSave.level = 5;
            var dish = Resources.Load<RecipeSO>("Recipes/rec_dulce_papaya_elqui");
            var manager = Menu(dish, Resources.Load<RecipeSO>("Recipes/prep_almibar_papaya"),
                Resources.Load<RecipeSO>("Recipes/prep_cortar_papaya"),
                Resources.Load<RecipeSO>("Recipes/prep_partir_papaya"));
            var stove = Create<CookingStation>();
            stove.stationType = StationType.Cocina;
            if (!CookingStation.allActiveStations.Contains(stove)) CookingStation.allActiveStations.Add(stove);
            var table = Create<CraftingStation>();
            table.stationType = CraftingStationType.MesaAmasado;
            var appliance = ApplianceWorkstation.Ensure(table);
            if (!ApplianceWorkstation.Active.Contains(appliance)) ApplianceWorkstation.Active.Add(appliance);
            table.enabled = false;
            Assert.IsFalse(manager.IsRecipeOrderable(dish, false));
            table.enabled = true;
            Assert.IsTrue(manager.IsRecipeOrderable(dish, false));
        }

        [Test]
        public void ExpiredCounterDishCannotReplaceMissingStation()
        {
            var counter = Create<DeliveryCounter>();
            Bind(counter, "<Instance>k__BackingField");
            var recipe = Resources.Load<RecipeSO>("Recipes/rec_dulce_papaya_elqui");
            var manager = Menu(recipe);
            var dish = Create<DishInstance>();
            dish.recipeData = recipe;
            counter.readyDishes.Add(dish);
            Assert.IsTrue(manager.IsRecipeOrderable(recipe));
            CollectionAssert.Contains(manager.GetAvailableMenuRecipes(), recipe);
            dish.stateChangedTimestampSeconds = 1;
            Assert.IsNull(counter.FindMatchingDish(recipe));
            Assert.IsFalse(manager.IsRecipeOrderable(recipe));
            CollectionAssert.DoesNotContain(manager.GetAvailableMenuRecipes(), recipe);
        }

        [Test]
        public void TimeoutLeavesOneSafeDishForEachOtherPendingDiner()
        {
            var build = Create<BuildManager>();
            Bind(build, "<Instance>k__BackingField");
            var counter = Create<DeliveryCounter>();
            Bind(counter, "<Instance>k__BackingField");
            Bind(Create<PreservationManager>(), "<Instance>k__BackingField");
            var recipe = Resources.Load<RecipeSO>("Recipes/rec_dulce_papaya_elqui");
            var first = Create<Table>();
            var other = Create<Table>();
            build.activeFurniture.Add(first);
            build.activeFurniture.Add(other);

            CustomerController Seat(Table table)
            {
                var diner = Create<CustomerController>();
                diner.assignedTable = table;
                diner.orderedDish = recipe;
                diner.currentState = CustomerState.WaitingForFood;
                table.RegisterDinerOrder(diner, recipe);
                return diner;
            }
            DishInstance Plate()
            {
                var dish = Create<DishInstance>();
                dish.recipeData = recipe;
                counter.readyDishes.Add(dish);
                return dish;
            }

            var leaving = Seat(first);
            Seat(other);
            Seat(other);
            Plate().stateChangedTimestampSeconds = 1;
            Plate().isReserved = true;
            var next = Plate();
            var last = Plate();
            leaving.currentPatience = 0;
            Assert.IsTrue(leaving.AdvancePatience(0f));
            first.RemoveDinerOrder(leaving);
            Assert.AreEqual(0, counter.StoreUnclaimedDishesForRecipe(recipe));
            Assert.AreSame(next, counter.FindMatchingDish(recipe));
            next.isReserved = true;
            Assert.AreSame(last, counter.FindMatchingDish(recipe));
            Assert.AreEqual(4, counter.readyDishes.Count);

            // Comprobar la selección sin ejecutar Destroy diferido en EditMode.
            other.pendingDinerOrders[0].isDeliveryReserved = true;
            var surplus = Plate();
            var select = typeof(DeliveryCounter).GetMethod("GetSurplusDishes",
                BindingFlags.Instance | BindingFlags.NonPublic);
            List<DishInstance> Candidates() =>
                (List<DishInstance>)select.Invoke(counter, new object[] { recipe });
            CollectionAssert.AreEqual(new[] { surplus }, Candidates());
            other.pendingDinerOrders[1].isServed = true;
            CollectionAssert.AreEqual(new[] { last, surplus }, Candidates());
        }

        [Test]
        public void MusicMatchChangesWithTrackAndPooledDinerPreferences()
        {
            var diner = Create<CustomerController>();
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
            var preferences = typeof(CustomerController).GetField("preferredMusicGenres", flags);
            var matches = typeof(CustomerController).GetMethod("MatchesMusicPreferences", flags);
            bool Hears(string genre) => (bool)matches.Invoke(diner, new object[] { genre });

            preferences.SetValue(diner, new[] { "electrónica" });
            Assert.IsTrue(Hears("Jazz / EDM"));
            Assert.IsTrue(Hears("Jazz / EDM"));
            Assert.IsFalse(Hears("Cueca"));
            preferences.SetValue(diner, new[] { "folclore" });
            Assert.IsTrue(Hears("Cueca"));
            Assert.IsFalse(Hears("Jazz / EDM"));
        }

        [TestCase(PhoneDeliveryMode.Directo, false)]
        [TestCase(PhoneDeliveryMode.Paquete, false)]
        [TestCase(PhoneDeliveryMode.Directo, true)]
        [TestCase(PhoneDeliveryMode.Paquete, true)]
        public void PhoneVegetablesReachInventoryReadyForCrafting(PhoneDeliveryMode mode, bool cart)
        {
            var inventory = Create<InventoryManager>();
            Bind(inventory, "<Instance>k__BackingField");
            var economy = Create<EconomyManager>();
            Bind(economy);
            economy.RestoreCoinsSnapshot(1000000);
            save.CurrentSave.level = 1;
            var shop = Create<PhoneShopService>();
            var ids = new[] { "ing_cebolla", "ing_choclo" };
            foreach (string id in ids)
            {
                var item = Resources.Load<IngredientSO>("Ingredients/" + id);
                string message;
                bool ok = cart ? PhoneCartService.Add(item, 2, out message)
                               : shop.TryOrder(item, 2, mode, out message);
                Assert.IsTrue(ok, message);
            }
            if (cart)
                Assert.IsTrue(shop.TryCheckoutCart(mode, out string result, out _), result);

            var orders = save.CurrentSave.phoneShopOrders;
            CollectionAssert.AreEquivalent(ids, orders.ConvertAll(order => order.itemID));
            foreach (var order in orders)
            {
                if (mode == PhoneDeliveryMode.Paquete)
                {
                    Assert.AreEqual(0, inventory.GetItemCount(order.itemID));
                    order.availableAtUtc = 1;
                    Assert.IsTrue(shop.TryClaim(order.orderID, out string claim), claim);
                    Assert.IsFalse(shop.TryClaim(order.orderID, out _));
                }
                Assert.AreEqual(PhoneOrderStatus.Entregado, order.status);
                Assert.AreEqual(2, inventory.GetItemCount(order.itemID));
            }
            foreach (var id in new[] { "craft_cebolla_picada", "craft_choclo_pastelera" })
            {
                var craft = Resources.Load<CraftingRecipeSO>("CraftingRecipes/" + id);
                Assert.IsTrue(inventory.HasIngredients(craft.requiredIngredients), id);
            }
        }

        [Test]
        public void ManualConfirmationRegistersTicketBeforeDialogueOrImmediateDelivery()
        {
            var board = Create<OrderBoardService>();
            Bind(board, "<Instance>k__BackingField");
            board.Initialize();
            var outcomes = new List<OrderBoardService.OrderOutcome>();
            OrderBoardService.OnOrderFinalized += outcomes.Add;
            try
            {
                var diner = Create<CustomerController>();
                diner.OnSpawnFromPool();
                var table = Create<Table>();
                diner.assignedTable = table;
                table.currentCustomer = diner;
                diner.orderedDish = Resources.Load<RecipeSO>("Recipes/rec_dulce_papaya_elqui");
                diner.currentState = CustomerState.WaitingForOrderTaking;
                diner.currentPatience = 0;
                Assert.IsTrue(table.TakePendingOrderManual());
                Assert.IsFalse(diner.ConfirmOrderTaken());
                Assert.AreEqual(1, table.pendingDinerOrders.Count);
                Assert.AreSame(diner, table.pendingDinerOrders[0].customer);
                var orders = board.GetActiveOrders().FindAll(order => order.customer == diner);
                Assert.AreEqual(1, orders.Count);
                Assert.Greater(orders[0].patienceRemaining, 0f);
                Assert.AreEqual(diner.maxPatience, orders[0].patienceRemaining);
                diner.ClearPlayerFocus();
                var dish = Create<DishInstance>();
                dish.recipeData = diner.orderedDish;
                Assert.IsTrue(diner.ReceiveDish(dish));
                Assert.IsTrue(table.pendingDinerOrders[0].isServed);
                Assert.IsEmpty(outcomes);
                GameEvents.TriggerCustomerServed(diner, true);
                Assert.AreEqual(1, outcomes.Count);
                Assert.IsTrue(outcomes[0].served);
                Assert.AreEqual(orders[0].orderId, outcomes[0].outcomeId);
            }
            finally
            {
                OrderBoardService.OnOrderFinalized -= outcomes.Add;
                board.Shutdown();
            }
        }
    }
}
