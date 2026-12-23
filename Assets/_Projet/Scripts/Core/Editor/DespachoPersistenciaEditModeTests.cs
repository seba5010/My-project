#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using static VillaDelChef.EditorTests.EditModeStaticScope;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Preservation;
using VillaDelChef.Customers;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Workers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_DESPACHO: persistencia térmica del mostrador de despacho
    /// (QA_COCINA Bug 1 y Bug 4) y recuperación del plato huérfano cuando
    /// caduca la orden reservada (QA_COCINA Bug 2).
    /// </summary>
    public sealed class DespachoPersistenciaEditModeTests
    {
        private const string StarterRecipeId = "rec_completo_italiano";

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private EditModeStaticScope scope;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(DeliveryCounter), typeof(WorkerManager), typeof(SaveManager),
                typeof(PreservationManager), typeof(FloatingTextManager), typeof(InventoryManager),
                typeof(CraftingManager), typeof(GridManager), typeof(VillaDelChef.Progression.ProgressionManager));
            scope.IsolateActors();
            scope.Isolate(ApplianceWorkstation.Active);
            GameObject saveHost = Track(new GameObject("DespachoTest_SaveHost"));
            saveHost.SetActive(false);
            InstanceField(typeof(SaveManager)).SetValue(null, saveHost.AddComponent<KitchenTestSaveManager>());
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
        }

        [Test]
        public void TwoConsecutiveLoads_DoNotReheatOrResetAgeOfCounterDish()
        {
            RecipeSO recipe = LoadRecipe();
            long originalTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 120;

            var firstLoadData = new SaveData();
            firstLoadData.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = recipe.recipeID,
                heatLevel = 1f,
                slotIndex = 0,
                preservationState = PreparedDishState.Fresh,
                stateChangedTimestampSeconds = originalTimestamp,
                reheatCount = 0
            });

            DeliveryCounter firstCounter = Track(new GameObject("Counter_Load1")).AddComponent<DeliveryCounter>();
            firstCounter.RestoreFromSave(firstLoadData);

            Assert.AreEqual(1, firstCounter.readyDishes.Count);
            DishInstance firstDish = firstCounter.readyDishes[0];
            Assert.AreEqual(0, firstDish.reheatCount, "Cargar no debe marcar el plato como recalentado.");
            Assert.AreEqual(PreparedDishState.Fresh, firstDish.preservationState);
            Assert.AreEqual(originalTimestamp, firstDish.stateChangedTimestampSeconds,
                "La carga no debe reiniciar la edad del plato.");
            Assert.IsTrue(firstDish.CanBeStored(firstDish.stateChangedTimestampSeconds),
                "Un plato fresco debe poder refrigerarse tras cargar.");

            var secondLoadData = new SaveData();
            firstCounter.PopulateSaveData(secondLoadData);
            Assert.AreEqual(1, secondLoadData.deliveryCounterDishes.Count);

            UnityEngine.Object.DestroyImmediate(firstCounter.gameObject);

            DeliveryCounter secondCounter = Track(new GameObject("Counter_Load2")).AddComponent<DeliveryCounter>();
            secondCounter.RestoreFromSave(secondLoadData);

            Assert.AreEqual(1, secondCounter.readyDishes.Count);
            DishInstance secondDish = secondCounter.readyDishes[0];
            Assert.AreEqual(0, secondDish.reheatCount, "Dos cargas seguidas no deben acumular recalentamientos.");
            Assert.AreEqual(PreparedDishState.Fresh, secondDish.preservationState);
            Assert.AreEqual(originalTimestamp, secondDish.stateChangedTimestampSeconds,
                "La segunda carga debe conservar la edad original.");
            Assert.IsTrue(secondDish.CanBeStored(secondDish.stateChangedTimestampSeconds),
                "Tras dos cargas el plato fresco debe seguir siendo refrigerable.");
            Assert.IsTrue(secondDish.IsSafeToServe(), "Un plato fresco reciente debe seguir siendo servible.");
        }

        [Test]
        public void LoadedDish_KeepsOriginalAge_AndDoesNotRejuvenate()
        {
            RecipeSO recipe = LoadRecipe();
            long staleTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                - PreservationManager.FreshServingWindowSeconds - 5;

            var data = new SaveData();
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = recipe.recipeID,
                heatLevel = 1f,
                preservationState = PreparedDishState.Fresh,
                stateChangedTimestampSeconds = staleTimestamp,
                reheatCount = 0
            });

            DeliveryCounter counter = Track(new GameObject("Counter_Stale")).AddComponent<DeliveryCounter>();
            counter.RestoreFromSave(data);

            Assert.AreEqual(1, counter.readyDishes.Count);
            DishInstance dish = counter.readyDishes[0];
            Assert.AreEqual(staleTimestamp, dish.stateChangedTimestampSeconds);
            Assert.IsFalse(dish.IsSafeToServe(), "Un plato viejo no debe rejuvenecer al cargar.");
            Assert.IsNull(counter.FindMatchingDish(recipe), "Un plato caducado no debe ofrecerse a otra orden.");
        }

        [Test]
        public void LegacyEntryWithoutThermalFields_LoadsAsFreshWithoutReheatPenalty()
        {
            RecipeSO recipe = LoadRecipe();
            var data = new SaveData();
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry { recipeID = recipe.recipeID, heatLevel = 1f });

            DeliveryCounter counter = Track(new GameObject("Counter_Legacy")).AddComponent<DeliveryCounter>();
            counter.RestoreFromSave(data);

            Assert.AreEqual(1, counter.readyDishes.Count);
            DishInstance dish = counter.readyDishes[0];
            Assert.AreEqual(PreparedDishState.Fresh, dish.preservationState,
                "Un save viejo sin campos térmicos debe migrar sin marcarse como recalentado.");
            Assert.AreEqual(0, dish.reheatCount);
            Assert.IsTrue(dish.IsSafeToServe());
        }

        [Test]
        public void AbandonedServingReservation_LeavesReservedDishAvailableForAnotherOrder()
        {
            RecipeSO recipe = LoadRecipe();

            DeliveryCounter counter = Track(new GameObject("Counter_Orphan")).AddComponent<DeliveryCounter>();
            DishInstance dish = Track(new GameObject("Dish_Orphan")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            Assert.IsTrue(counter.AddDish(dish));
            dish.isReserved = true;

            Table table = Track(new GameObject("Table_Orphan")).AddComponent<Table>();
            CustomerController customer = Track(new GameObject("Customer_Orphan")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.Leaving; // el comensal ya abandonó la mesa

            var order = new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isDeliveryReserved = true
            };
            table.pendingDinerOrders.Add(order);

            KitchenActor actor = Track(new GameObject("Actor_Orphan")).AddComponent<KitchenActor>();
            SetPrivateField(actor, "servingTable", table);
            SetPrivateField(actor, "servingOrder", order);
            SetPrivateField(actor, "servingCustomer", customer);
            SetPrivateField(actor, "servingRecipeID", recipe.recipeID);
            SetPrivateField(actor, "servingReservedDish", dish);

            InvokePrivate(actor, "ReleaseServingReservations");

            Assert.IsFalse(dish.isReserved, "La reserva debe liberarse cuando el pedido desapareció.");
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.IsTrue(counter.readyDishes.Contains(dish), "El plato debe seguir en el mostrador.");
            Assert.AreSame(dish, counter.FindMatchingDish(recipe), "El plato debe quedar disponible para otra orden.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DisableWithDish_KeepsOneSavedPortionUntilCounterReturn(bool reactivate)
        {
            var actor = Track(new GameObject("Chef_Disable")).AddComponent<KitchenActor>();
            var dish = Track(new GameObject("Dish_Disable")).AddComponent<DishInstance>();
            dish.recipeData = LoadRecipe();
            dish.transform.SetParent(actor.transform);
            SetPrivateField(actor, "<CarriedDish>k__BackingField", dish);
            var data = new SaveData();
            try
            {
                actor.gameObject.SetActive(false);
                InvokePrivate(actor, "OnDisable");
                Assert.AreSame(actor.transform, dish.transform.parent);
                KitchenActor.PopulateCarrySaveData(data);
                Assert.AreEqual(1, data.kitchenCarriedDishes.Count);
                Assert.AreEqual(dish.recipeData.recipeID, data.kitchenCarriedDishes[0].recipeID);

                var counter = Track(new GameObject("Counter_Disable")).AddComponent<DeliveryCounter>();
                InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);
                var recovery = (System.Collections.IEnumerator)typeof(KitchenActor)
                    .GetMethod("ReturnAfterDisable", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                    .Invoke(actor, new object[] { counter });
                Assert.IsTrue(recovery.MoveNext());
                Assert.AreSame(actor.transform, dish.transform.parent);
                if (reactivate)
                {
                    actor.gameObject.SetActive(true);
                    InvokePrivate(actor, "OnEnable");
                }
                Assert.IsFalse(recovery.MoveNext());
                KitchenActor.PopulateCarrySaveData(data);
                Assert.AreEqual(reactivate ? 1 : 0, data.kitchenCarriedDishes.Count);
                Assert.AreEqual(reactivate ? 0 : 1, counter.readyDishes.Count);
                Assert.AreSame(dish, reactivate ? actor.CarriedDish : counter.readyDishes[0]);
            }
            finally
            {
                KitchenActor.ActiveActors.Remove(actor);
                InvokePrivate(actor, "OnDestroy");
            }
        }

        [TestCase("servingReservedDish")]
        [TestCase("applianceReservedDish")]
        [TestCase("currentlyReservedDish")]
        public void ReservedPickup_RejectsColdStorageAndOtherActors(string field)
        {
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);
            var cold = Track(new GameObject("Cold")).AddComponent<PreservationManager>();
            InstanceField(typeof(PreservationManager)).SetValue(null, cold);
            var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(LoadRecipe());
            Assert.IsTrue(counter.AddDish(dish));
            var go = Track(new GameObject("Owner"));
            MonoBehaviour owner = field == "currentlyReservedDish"
                ? (MonoBehaviour)go.AddComponent<WorkerController>() : go.AddComponent<KitchenActor>();
            SetPrivateField(owner, field, dish);
            dish.isReserved = true;
            Assert.IsFalse(dish.CanBeStored());
            Assert.IsFalse(DeliveryCounter.TryStoreCounterDish(dish));
            Assert.IsNull(counter.TakeSpecificDish(dish));
            Assert.IsNull(counter.TakeReservedDish(dish, Track(new GameObject("Other")).AddComponent<KitchenActor>()));
            Assert.IsTrue(dish.isReserved);
            Assert.AreSame(dish, counter.TakeReservedDish(dish, owner));
            SetPrivateField(owner, field, null);
            Assert.IsFalse(dish.isReserved);
            Assert.IsFalse(DeliveryCounter.TryStoreCounterDish(dish), "Tarjeta obsoleta");
            Assert.IsEmpty(cold.GetStoredDishes());
        }

        [Test]
        public void DirectReheat_WithoutActiveCounter_KeepsColdEntry()
        {
            var cold = Track(new GameObject("Cold")).AddComponent<PreservationManager>();
            InstanceField(typeof(PreservationManager)).SetValue(null, cold);
            var entry = new StoredPreparedDishEntry { recipeID = StarterRecipeId,
                preservationState = PreparedDishState.Chilled, storedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() };
            SetPrivateField(cold, "storedDishes", new List<StoredPreparedDishEntry> { entry });
            Assert.IsTrue(PreservationManager.CanReheatPreparedDish(entry, DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
            Assert.IsFalse(DeliveryCounter.TryReheatToCounter(entry));
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);
            counter.enabled = false;
            Assert.IsFalse(DeliveryCounter.TryReheatToCounter(entry));
            Assert.AreSame(entry, cold.GetStoredDishes()[0]);
        }

        [Test]
        public void Inventory_BeforeStart_HasSavedStockAndDoesNotReloadAfterSpoilage()
        {
            var data = new SaveData();
            data.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 3 });
            SaveManager.Instance.CurrentSave = data;
            var inventory = Track(new GameObject("Inventory")).AddComponent<InventoryManager>();
            InstanceField(typeof(InventoryManager)).SetValue(null, inventory);
            InvokePrivate(inventory, "OnEnable");
            try
            {
                Assert.AreEqual(3, inventory.GetItemCount("ing_tomate"));
                inventory.RemoveItem("ing_tomate", 2);
                InvokePrivate(inventory, "Start");
                Assert.AreEqual(1, inventory.GetItemCount("ing_tomate"));
            }
            finally { InvokePrivate(inventory, "OnDisable"); }
        }

        [Test]
        public void Crafting_WithoutManagerTick_AdvancesAndRespectsPause()
        {
            // Impedir que OnCraftFinished encuentre un gestor real de la escena.
            // Sin ticker ni registro de la estación, Drives sigue devolviendo false.
            Manager<CraftingManager>().enabled = false;
            var station = Track(new GameObject("Craft")).AddComponent<CraftingStation>();
            station.currentState = CraftingState.Crafting;
            station.totalCraftTime = 2f;
            var tick = typeof(CraftingStation).GetMethod("TickWithoutManager",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            float original = Time.timeScale;
            try
            {
                Time.timeScale = 0;
                tick.Invoke(station, new object[] { 2f });
                Assert.AreEqual(0f, station.currentCraftTimer);
                Time.timeScale = 1;
                tick.Invoke(station, new object[] { 2f });
                Assert.AreEqual(CraftingState.ReadyToCollect, station.currentState);
            }
            finally { Time.timeScale = original; }
        }

        [Test]
        public void Cooking_RebuiltSnapshot_NoSecondOfflineAdvance()
        {
            SetPrivateField(SaveManager.Instance, "<OfflineSecondsElapsed>k__BackingField", 30L);
            var data = new SaveData();
            var station = Track(new GameObject("Cook")).AddComponent<CookingStation>();
            station.stationType = LoadRecipe().requiredStation;
            station.instanceID = "offline";
            data.activeCookingStations.Add(new CookingStationSaveEntry { instanceID = station.instanceID,
                currentRecipeID = StarterRecipeId, currentTimer = 1f, totalTimer = 100f, isCooking = true });
            station.RestoreStationState(data);
            Assert.AreEqual(31f, station.currentCookTimer);
            var previous = CookingStation.allActiveStations;
            try
            {
                CookingStation.allActiveStations = new List<CookingStation> { station };
                CookingStation.PopulateAllStationsSaveData(data);
            }
            finally { CookingStation.allActiveStations = previous; }
            var restored = Track(new GameObject("CookReloaded")).AddComponent<CookingStation>();
            restored.instanceID = station.instanceID;
            restored.stationType = station.stationType;
            restored.RestoreStationState(data);
            Assert.AreEqual(31f, restored.currentCookTimer);
            Assert.AreEqual(30L, SaveManager.Instance.OfflineSecondsElapsed);
        }

        [Test]
        public void Crafting_RebuiltSnapshot_NoSecondOfflineAge()
        {
            SetPrivateField(SaveManager.Instance, "<OfflineSecondsElapsed>k__BackingField", 30L);
            var data = new SaveData();
            SaveManager.Instance.CurrentSave = data;
            var manager = Track(new GameObject("CraftManager")).AddComponent<CraftingManager>();
            InstanceField(typeof(CraftingManager)).SetValue(null, manager);
            var recipe = Resources.Load<CraftingRecipeSO>("CraftingRecipes/craft_flour");
            manager.allCraftRecipes.Add(recipe);
            var station = Track(new GameObject("Craft")).AddComponent<CraftingStation>();
            station.instanceID = "craft";
            station.stationType = recipe.requiredStation;
            data.craftingStations.Add(new CraftingStationSaveEntry { instanceID = station.instanceID,
                currentCraftID = recipe.craftID, isReadyToCollect = true, readyElapsed = 1f });
            manager.RegisterStation(station);
            Assert.AreEqual(31f, station.readyElapsed);
            manager.PopulateSaveData(data);
            station.readyElapsed = 0;
            manager.LoadFromSave();
            Assert.AreEqual(31f, station.readyElapsed);
        }

        private T Component<T>() where T : Component =>
            Track(new GameObject(typeof(T).Name)).AddComponent<T>();

        private T Manager<T>() where T : Component
        {
            var value = Component<T>();
            InstanceField(typeof(T)).SetValue(null, value);
            return value;
        }

        private DishInstance FreshDish()
        {
            var dish = Component<DishInstance>();
            dish.recipeData = LoadRecipe();
            dish.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return dish;
        }

        private DeliveryCounter FullCounter()
        {
            var counter = Manager<DeliveryCounter>();
            counter.counterLevel = 1;
            Assert.IsTrue(counter.AddDish(FreshDish()));
            Assert.IsTrue(counter.AddDish(FreshDish()));
            Assert.IsFalse(counter.HasSpace());
            return counter;
        }

        private ApplianceWorkstation Freezer()
        {
            var station = Component<ColdStorageStation>();
            station.stationData = Track(ScriptableObject.CreateInstance<StationSO>());
            station.stationData.stationType = StationType.Congelador;
            return ApplianceWorkstation.Ensure(station);
        }

        [Test]
        public void NestedScope_RestoresManagerAndBothCarrierCollections()
        {
            var counter = Manager<DeliveryCounter>();
            var active = Component<KitchenActor>();
            var suspended = Component<KitchenActor>();
            InvokePrivate(active, "OnEnable");
            var held = FreshDish();
            SetPrivateField(suspended, "<CarriedDish>k__BackingField", held);
            InvokePrivate(suspended, "OnDisable");
            using (var nested = new EditModeStaticScope(typeof(DeliveryCounter)))
            {
                nested.IsolateActors();
                Assert.IsNull(DeliveryCounter.Instance);
                Assert.IsEmpty(KitchenActor.ActiveActors);
                Manager<DeliveryCounter>();
                var empty = new SaveData();
                KitchenActor.PopulateCarrySaveData(empty);
                Assert.IsEmpty(empty.kitchenCarriedDishes);
            }
            Assert.AreSame(counter, DeliveryCounter.Instance);
            Assert.Contains(active, KitchenActor.ActiveActors);
            var restored = new SaveData();
            KitchenActor.PopulateCarrySaveData(restored);
            Assert.AreEqual(1, restored.kitchenCarriedDishes.Count);
        }

        [Test]
        public void Microwave_ThawsOnlySelectedPortion_ThenOffersReheat()
        {
            var cold = Manager<PreservationManager>();
            var actor = Component<KitchenActor>();
            var microwave = ApplianceWorkstation.Ensure(Component<MicrowaveStation>());
            var entries = new List<StoredPreparedDishEntry>();
            foreach (string id in new[] { "first", "second" })
                entries.Add(new StoredPreparedDishEntry { storageID = id, recipeID = StarterRecipeId,
                    storedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    preservationState = PreparedDishState.Frozen, isFrozen = true });
            SetPrivateField(cold, "storedDishes", entries);
            var op = microwave.Operations().Find(x => x.kind == ApplianceOperationKind.ThawDish &&
                x.storedDishID == "second");
            Assert.NotNull(op);
            Assert.IsTrue(microwave.Reserve(actor, op));
            microwave.Arrive(actor);
            microwave.AdvancePreparation(0);
            Assert.IsTrue(microwave.Commit(actor));
            Assert.AreEqual(StationState.Idle, microwave.State);
            Assert.AreEqual(2, cold.GetStoredDishes().Count);
            Assert.AreEqual(PreparedDishState.Frozen, entries[0].preservationState);
            Assert.AreEqual(PreparedDishState.Thawing, entries[1].preservationState);
            Assert.IsFalse(microwave.Reserve(actor, op));
            Assert.IsFalse(microwave.Operations().Exists(x => x.storedDishID == "second"));
            entries[1].stateChangedTimestampSeconds -= PreservationManager.ThawingDurationSeconds;
            Assert.IsTrue(microwave.Operations().Exists(x => x.kind == ApplianceOperationKind.ReheatDish &&
                x.storedDishID == "second"));
        }

        [Test]
        public void FullCounter_StorageFromHands_RejectsOtherActor_RecoversFailedCommit()
        {
            var counter = FullCounter();
            Manager<PreservationManager>();
            var actor = Component<KitchenActor>();
            actor.Select();
            var dish = FreshDish();
            SetPrivateField(actor, "<CarriedDish>k__BackingField", dish);
            var freezer = Freezer();
            var op = freezer.Operations().Find(x => x.sourceDish == dish);
            Assert.NotNull(op);
            Assert.IsTrue(op.fromHands && op.frozen);
            Assert.IsFalse(freezer.Reserve(Component<KitchenActor>(), op));
            Assert.IsTrue((bool)InvokePrivate(actor, "BeginAppliance", freezer, op));
            Assert.AreSame(actor, freezer.TaskOwner);
            Assert.IsFalse(dish.isReserved);
            freezer.Arrive(actor);
            freezer.AdvancePreparation(0);
            Assert.IsTrue(freezer.Check(op, out _, false));
            InstanceField(typeof(PreservationManager)).SetValue(null, null);
            Assert.IsFalse(freezer.Commit(actor));
            actor.CancelTask();
            Assert.IsNull(actor.CarriedDish);
            Assert.IsFalse(actor.IsBusy);
            Assert.AreEqual(1, counter.readyDishes.FindAll(d => d == dish).Count);
            Assert.AreEqual(StationState.Idle, freezer.State);
        }

        [Test]
        public void Freezer_RejectsReheatedPortion_EvenWithStaleCard()
        {
            Manager<PreservationManager>();
            var counter = Manager<DeliveryCounter>();
            var actor = Component<KitchenActor>();
            actor.Select();
            var freezer = Freezer();
            var dish = FreshDish();
            Assert.IsTrue(counter.AddDish(dish));
            var op = freezer.Operations().Find(x => x.sourceDish == dish);
            Assert.NotNull(op);
            dish.preservationState = PreparedDishState.Reheated;
            dish.reheatCount = PreservationManager.MaxReheatCount;
            Assert.IsTrue(dish.IsSafeToServe());
            Assert.IsFalse(freezer.Operations().Exists(x => x.sourceDish == dish));
            Assert.IsFalse(freezer.Reserve(actor, op));
            Assert.IsFalse(dish.isReserved);
            Assert.Contains(dish, counter.readyDishes);
        }

        [Test]
        public void Freezer_DishExpiresDuringPickup_ReleasesActorAndReservation()
        {
            var cold = Manager<PreservationManager>();
            var counter = Manager<DeliveryCounter>();
            var actor = Component<KitchenActor>();
            actor.Select();
            var freezer = Freezer();
            var dish = FreshDish();
            Assert.IsTrue(counter.AddDish(dish));
            var op = freezer.Operations().Find(x => x.sourceDish == dish);
            Assert.NotNull(op);
            Assert.IsTrue((bool)InvokePrivate(actor, "BeginAppliance", freezer, op));
            Assert.IsTrue(dish.isReserved);
            var routine = (System.Collections.IEnumerator)InvokePrivate(actor, "AppliancePrepareRoutine", op);
            Assert.IsTrue(routine.MoveNext());
            SetPrivateField(actor, "walkSucceeded", true);
            dish.stateChangedTimestampSeconds -= PreservationManager.FreshServingWindowSeconds;
            Assert.IsFalse(routine.MoveNext());
            Assert.IsTrue(dish == null);
            Assert.IsNull(actor.CarriedDish);
            Assert.IsFalse(actor.IsBusy);
            Assert.IsEmpty(counter.readyDishes);
            Assert.IsEmpty(cold.GetStoredDishes());
            Assert.AreEqual(StationState.Idle, freezer.State);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Worker_FullCounter_DiscardsExpiredOrReturnsReheatedOnce(bool expired)
        {
            var grid = Manager<GridManager>();
            grid.InitializeGrid();
            var counter = FullCounter();
            var worker = Component<WorkerController>();
            counter.gridPosition = worker.idleGridPos = grid.WorldToGrid(worker.transform.position);
            var dish = FreshDish();
            dish.preservationState = PreparedDishState.Reheated;
            dish.reheatCount = PreservationManager.MaxReheatCount;
            if (expired) dish.stateChangedTimestampSeconds -= PreservationManager.ReheatedServingWindowSeconds;
            worker.carryingDish = dish;
            var task = WorkerController.RunTaskRoutine(worker.ReturnDishRoutine(), () => { });
            int waits = 0;
            while (task.MoveNext())
            {
                Assert.AreEqual(WorkerState.WaitingCounterSpace, worker.currentState);
                Assert.LessOrEqual(++waits, 2);
            }
            Assert.AreEqual(expired ? 0 : 2, waits);
            Assert.IsNull(worker.carryingDish);
            Assert.AreEqual(expired ? 2 : 3, counter.readyDishes.Count);
            if (expired) Assert.IsTrue(dish == null);
            else Assert.AreSame(dish, counter.readyDishes[2]);
        }

        [Test]
        public void Appliance_PausedTickAndReload_UseRemainingSecondsOnce()
        {
            var station = ApplianceWorkstation.Ensure(Component<MicrowaveStation>());
            station.Object.instanceID = "micro";
            if (!ApplianceWorkstation.Active.Contains(station)) ApplianceWorkstation.Active.Add(station);
            var save = SaveManager.Instance;
            SetPrivateField(save, "<OfflineSecondsElapsed>k__BackingField", 3L);
            save.CurrentSave.applianceJobs.Add(new ApplianceJobSaveEntry {
                instanceID = "micro", family = nameof(MicrowaveStation), kind = (int)ApplianceOperationKind.Defrost,
                operationID = "defrost:ing_papa_congelada", action = (int)ProductionAction.Defrost,
                inputID = "ing_papa_congelada", outputID = "ing_potato", amount = 1,
                totalSeconds = 15f, remainingSeconds = 10.5f, hasRemainingSeconds = true, finishUtc = 1
            });
            InvokePrivate(station, "Restore");
            Assert.AreEqual(7.5f, station.Elapsed);
            InvokePrivate(station, "TickProduction", 0f);
            Assert.AreEqual(7.5f, station.Elapsed);
            InvokePrivate(station, "TickProduction", 1f);
            Assert.AreEqual(StationState.Cooking, station.State);
            ApplianceWorkstation.PopulateSaveData(save.CurrentSave);
            Assert.AreEqual(6.5f, save.CurrentSave.applianceJobs[0].remainingSeconds);
            InvokePrivate(station, "Restore");
            Assert.AreEqual(8.5f, station.Elapsed);
            InvokePrivate(station, "TickProduction", 6.5f);
            Assert.AreEqual(StationState.DishReady, station.State);
        }

        [TestCase(5, 15f, 0f)]
        [TestCase(25, 0f, 5f)]
        public void Crafting_PastUtcDeadline_OnlyAppliesActualAbsence(int offline, float remaining, float age)
        {
            SetPrivateField(SaveManager.Instance, "<OfflineSecondsElapsed>k__BackingField", (long)offline);
            var manager = Manager<CraftingManager>();
            var recipe = Resources.Load<CraftingRecipeSO>("CraftingRecipes/craft_flour");
            Assert.NotNull(recipe);
            manager.allCraftRecipes.Add(recipe);
            var station = Component<CraftingStation>();
            station.instanceID = "craft";
            station.stationType = recipe.requiredStation;
            SaveManager.Instance.CurrentSave.craftingStations.Add(new CraftingStationSaveEntry {
                instanceID = "craft", currentCraftID = recipe.craftID, totalDuration = 30f,
                remainingTime = 20f, craftFinishTimestampSeconds = 1, collectionGraceSeconds = 60f
            });
            manager.RegisterStation(station);
            Assert.AreEqual(remaining > 0 ? CraftingState.Crafting : CraftingState.ReadyToCollect, station.currentState);
            Assert.AreEqual(remaining, station.GetRemainingSeconds());
            Assert.AreEqual(age, station.readyElapsed);
        }

        private static RecipeSO LoadRecipe()
        {
            RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + StarterRecipeId);
            Assert.IsNotNull(recipe, "Falta la receta de Resources: " + StarterRecipeId);
            return recipe;
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            created.Add(value);
            return value;
        }

        private static void SetPrivateField(object target, string name, object value)
        {
            var type = target is SaveManager ? typeof(SaveManager) : target.GetType();
            FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo privado no encontrado: {name}");
            field.SetValue(target, value);
        }

        private static object InvokePrivate(object target, string name, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Método privado no encontrado: {name}");
            return method.Invoke(target, args);
        }

    }
}
#endif
