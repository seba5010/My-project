#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Core.Editor;
using VillaDelChef.Save;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Preservation;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_REV_COCINAR_FLUJO")]
    public sealed class RevCocinarFlujoEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private InventoryManager inventory;
        private RecipeManager recipes;
        private KitchenActor actor;
        private InventoryManager previousInventory;
        private DeliveryCounter previousCounter;
        private readonly Dictionary<FieldInfo, object> previousInstances = new Dictionary<FieldInfo, object>();

        private void Bind<T>(T instance)
        {
            var field = typeof(T).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            previousInstances.Add(field, field.GetValue(null));
            field.SetValue(null, instance);
        }

        [SetUp]
        public void SetUp()
        {
            previousInventory = InventoryManager.Instance;
            previousCounter = DeliveryCounter.Instance;
            var root = Track(new GameObject("RevCocinar_Managers"));
            Bind<SaveManager>(root.AddComponent<RecipeTestSave>());
            Bind(root.AddComponent<RecipeMasteryManager>());
            SetStaticProperty(typeof(InventoryManager), "Instance", null);
            SetStaticProperty(typeof(DeliveryCounter), "Instance", null);

            inventory = Track(new GameObject("RevCocinar_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");
            recipes = Track(new GameObject("RevCocinar_Recipes")).AddComponent<RecipeManager>();
            Bind(recipes);
            actor = Track(new GameObject("RevCocinar_Actor")).AddComponent<KitchenActor>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();
            SetStaticProperty(typeof(InventoryManager), "Instance", previousInventory);
            SetStaticProperty(typeof(DeliveryCounter), "Instance", previousCounter);
            foreach (var pair in previousInstances) pair.Key.SetValue(null, pair.Value);
            previousInstances.Clear();
        }

        [Test]
        public void T1_CookingStation_FullInventory_DoesNotLoseOutputOrResetStation()
        {
            var input = CreateIngredient("ing_rev_in", "Insumo entrada");
            var output = CreateIngredient("ing_rev_out", "Insumo salida");
            var recipe = CreateRecipe("rec_rev_prep", StationType.Cocina, input, 1, output, 2);

            inventory.AddItem(input.ingredientID, 2);
            inventory.AddItem(output.ingredientID, int.MaxValue - 1);

            var station = Track(new GameObject("RevCocinar_Stove")).AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            Prepare(station, station.PreparationStepCount, station.AdvancePreparation);
            AssertSingleTransfer(() => station.CommitCooking(actor));
            Assert.AreEqual(1, inventory.GetItemCount(input.ingredientID));

            station.AdvanceSuspendedTime(recipe.cookTimeSeconds);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.finishedDish);

            Assert.IsTrue(station.ReservePickup(actor));
            Assert.IsFalse(station.CollectPreparedIngredient(actor));
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.finishedDish);
            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount(output.ingredientID));
            inventory.RemoveItem(output.ingredientID, 3);
            AssertSingleTransfer(() => station.CollectPreparedIngredient(actor));
            Assert.AreEqual(int.MaxValue - 2, inventory.GetItemCount(output.ingredientID));
            Assert.AreEqual(StationState.Idle, station.currentState);
        }

        [Test]
        public void T2_ApplianceWorkstation_FullInventory_DoesNotLoseOutputOrResetStation()
        {
            var input = CreateIngredient("ing_rev_wash_in", "Lechuga");
            var output = CreateIngredient("ing_rev_wash_out", "Lechuga lavada");
            input.washedVariant = output;

            inventory.AddItem(input.ingredientID, 1);
            inventory.AddItem(output.ingredientID, int.MaxValue);

            var washGo = Track(new GameObject("RevCocinar_Wash"));
            washGo.AddComponent<WashStation>();
            var appliance = ApplianceWorkstation.Ensure(washGo.GetComponent<WashStation>());
            var op = new ApplianceOperation
            {
                id = "wash:" + input.ingredientID,
                name = "Lavar " + input.ingredientName,
                kind = ApplianceOperationKind.Wash,
                action = ProductionAction.Wash,
                input = input,
                output = output,
                amount = 1,
                seconds = 1f,
                requirements = new List<IngredientRequirement> { new IngredientRequirement { ingredient = input, amount = 1 } }
            };

            Assert.IsTrue(appliance.Reserve(actor, op));
            appliance.Arrive(actor);
            Prepare(appliance, appliance.PreparationStepCount, appliance.AdvancePreparation);
            Assert.IsTrue(appliance.Commit(actor));

            InvokeMethod(appliance, "TickProduction", 1.5f);
            Assert.AreEqual(StationState.DishReady, appliance.State);

            Assert.IsTrue(appliance.ReserveCollection(actor));
            Assert.IsFalse(appliance.CollectIngredient(actor));
            Assert.AreEqual(StationState.DishReady, appliance.State);
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount(output.ingredientID));
            inventory.RemoveItem(output.ingredientID, 2);
            AssertSingleTransfer(() => appliance.CollectIngredient(actor));
            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount(output.ingredientID));
            Assert.AreEqual(StationState.Idle, appliance.State);
        }

        [Test]
        public void T3_FullDeliveryCounter_DoesNotLoseReadyDishOnStation()
        {
            var input = CreateIngredient("ing_rev_dish_in", "Masa");
            var recipe = CreateRecipe("rec_rev_dish", StationType.Parrilla, input, 1, null, 0);
            inventory.AddItem(input.ingredientID, 1);

            var counterGo = Track(new GameObject("RevCocinar_Counter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            for (int i = 0; i < counter.GetEffectiveCapacity(); i++)
                Assert.IsTrue(counter.TryReserveKitchenSlot(Track(new GameObject("Reserva")).AddComponent<KitchenActor>()));
            Assert.IsFalse(counter.HasSpace());

            var station = Track(new GameObject("RevCocinar_Grill")).AddComponent<CookingStation>();
            station.stationType = StationType.Parrilla;

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            Prepare(station, station.PreparationStepCount, station.AdvancePreparation);
            Assert.IsTrue(station.CommitCooking(actor));

            station.AdvanceSuspendedTime(recipe.cookTimeSeconds);
            Assert.AreEqual(StationState.DishReady, station.currentState);

            var previousGrid = GridManager.Instance;
            var grid = Track(new GameObject("RevCocinar_Grid")).AddComponent<GridManager>();
            try
            {
                SetStaticProperty(typeof(GridManager), "Instance", grid);
                grid.InitializeGrid();
                station.gridPosition = new Vector2Int(12, 3);
                actor.transform.position = grid.GridToWorld(station.gridPosition + Vector2Int.up);
                Assert.IsFalse(actor.TryRequestCollect(station, out string reason));
                StringAssert.StartsWith("Mostrador lleno", reason);
            }
            finally { SetStaticProperty(typeof(GridManager), "Instance", previousGrid); }
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.finishedDish);
            Assert.IsNull(station.TaskOwner);
        }

        [Test]
        public void T4_BusyStation_RejectsSecondRecipe_AndTwoStationsRunSimultaneously()
        {
            var input = CreateIngredient("ing_rev_multi", "Papa");
            var stoveRecipe = CreateRecipe("rec_rev_stove", StationType.Cocina, input, 1, null, 0);
            var fryerRecipe = CreateRecipe("rec_rev_fryer", StationType.Freidora, input, 1, null, 0);
            inventory.AddItem(input.ingredientID, 2);

            var stove = Track(new GameObject("RevCocinar_StoveMulti")).AddComponent<CookingStation>();
            stove.stationType = StationType.Cocina;
            var fryer = Track(new GameObject("RevCocinar_FryerMulti")).AddComponent<CookingStation>();
            fryer.stationType = StationType.Freidora;

            Assert.IsTrue(stove.ReservePreparation(actor, stoveRecipe));
            stove.ArriveForPreparation(actor);
            Prepare(stove, stove.PreparationStepCount, stove.AdvancePreparation);
            Assert.IsTrue(stove.CommitCooking(actor));
            Assert.AreEqual(StationState.Cooking, stove.currentState);

            Assert.IsFalse(stove.CanCook(stoveRecipe, out string busyReason));
            Assert.AreEqual("Estación ocupada", busyReason);
            Assert.IsFalse(stove.ReservePreparation(actor, stoveRecipe));

            Assert.IsTrue(fryer.ReservePreparation(actor, fryerRecipe));
            fryer.ArriveForPreparation(actor);
            Prepare(fryer, fryer.PreparationStepCount, fryer.AdvancePreparation);
            Assert.IsTrue(fryer.CommitCooking(actor));
            Assert.AreEqual(StationState.Cooking, fryer.currentState);

            stove.AdvanceSuspendedTime(stoveRecipe.cookTimeSeconds);
            fryer.AdvanceSuspendedTime(fryerRecipe.cookTimeSeconds);
            Assert.AreEqual(StationState.DishReady, stove.currentState);
            Assert.AreEqual(StationState.DishReady, fryer.currentState);
        }

        [Test]
        public void T5_CancelDuringPreparation_DoesNotConsumeIngredients_AndCommitConsumesOnce()
        {
            var input = CreateIngredient("ing_rev_cancel", "Harina");
            var recipe = CreateRecipe("rec_rev_cancel", StationType.HornoIndustrial, input, 2, null, 0);
            inventory.AddItem(input.ingredientID, 2);

            var oven = Track(new GameObject("RevCocinar_Oven")).AddComponent<CookingStation>();
            oven.stationType = StationType.HornoIndustrial;

            Assert.IsTrue(oven.ReservePreparation(actor, recipe));
            oven.ArriveForPreparation(actor);
            oven.AdvancePreparation(0);
            oven.ReleaseTask(actor);

            Assert.AreEqual(StationState.Idle, oven.currentState);
            Assert.AreEqual(2, inventory.GetItemCount(input.ingredientID));

            Assert.IsTrue(oven.ReservePreparation(actor, recipe));
            oven.ArriveForPreparation(actor);
            Prepare(oven, oven.PreparationStepCount, oven.AdvancePreparation);
            Assert.IsTrue(oven.CommitCooking(actor));
            Assert.AreEqual(0, inventory.GetItemCount(input.ingredientID));

            oven.AdvanceSuspendedTime(recipe.cookTimeSeconds);
            Assert.IsTrue(oven.ReservePickup(actor));
            var dish = oven.TakeFinishedDish(actor);
            Assert.IsNotNull(dish);
            createdObjects.Add(dish.gameObject);
            Assert.IsNull(oven.TakeFinishedDish(actor));
            Assert.AreEqual(StationState.Idle, oven.currentState);
        }

        [Test]
        public void T6_MissingIngredients_ReportsClearWarning_AndCraftingStationFullInventoryProtected()
        {
            var input = CreateIngredient("ing_rev_mill_in", "Trigo");
            var output = CreateIngredient("ing_rev_mill_out", "Harina molida");
            var stoveRecipe = CreateRecipe("rec_rev_missing", StationType.Cocina, input, 3, null, 0);
            inventory.AddItem(input.ingredientID, 1);

            var stove = Track(new GameObject("RevCocinar_StoveMissing")).AddComponent<CookingStation>();
            stove.stationType = StationType.Cocina;
            Assert.IsFalse(stove.CanCook(stoveRecipe, out string reason));
            Assert.AreEqual("Faltan ingredientes", reason);

            var craftGo = Track(new GameObject("RevCocinar_Mill"));
            var craft = craftGo.AddComponent<CraftingStation>();
            craft.stationType = CraftingStationType.Molino;
            InvokeLifecycle(craft, "Awake");
            var appliance = ApplianceWorkstation.Ensure(craft);

            var craftRecipe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            craftRecipe.craftID = "craft_rev_mill";
            craftRecipe.recipeName = "Moler trigo";
            craftRecipe.requiredStation = CraftingStationType.Molino;
            craftRecipe.availableInRecipeBook = true;
            craftRecipe.outputKind = CraftOutputKind.Ingredient;
            craftRecipe.resultIngredient = output;
            craftRecipe.resultAmount = 2;
            craftRecipe.craftTimeSeconds = 0.5f;
            craftRecipe.requiredPlayerLevel = 1;
            craftRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = input, amount = 1 }
            };

            inventory.AddItem(output.ingredientID, int.MaxValue - 1);
            var op = ApplianceWorkstation.FromCraft(craftRecipe);
            Assert.IsTrue(appliance.Reserve(actor, op));
            appliance.Arrive(actor);
            Prepare(appliance, appliance.PreparationStepCount, appliance.AdvancePreparation);
            Assert.IsTrue(appliance.Commit(actor));

            craft.TickCrafting(1f, 0);
            Assert.AreEqual(StationState.DishReady, appliance.State);
            Assert.IsTrue(appliance.ReserveCollection(actor));
            Assert.IsFalse(appliance.CollectIngredient(actor));
            Assert.AreEqual(StationState.DishReady, appliance.State);
            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount(output.ingredientID));
        }

        private IngredientSO CreateIngredient(string id, string name)
        {
            var ing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = id;
            ing.ingredientName = name;
            return ing;
        }

        private RecipeSO CreateRecipe(string id, StationType stationType, IngredientSO input, int amount, IngredientSO output, int outputAmount)
        {
            var r = Track(ScriptableObject.CreateInstance<RecipeSO>());
            r.recipeID = id;
            r.recipeName = id;
            r.requiredStation = stationType;
            r.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = input, amount = amount }
            };
            r.outputIngredient = output;
            r.outputAmount = outputAmount;
            r.cookTimeSeconds = 0.5f;
            r.canSpoilOnStation = false;
            recipes.allRecipes.Add(r);
            recipes.UnlockRecipe(r.recipeID);
            return r;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void AssertSingleTransfer(System.Func<bool> transfer)
        {
            bool? repeated = null;
            void Retry(string id, int stock)
            {
                GameEvents.OnInventoryUpdated -= Retry;
                repeated = transfer();
            }
            GameEvents.OnInventoryUpdated += Retry;
            try { Assert.IsTrue(transfer()); }
            finally { GameEvents.OnInventoryUpdated -= Retry; }
            Assert.AreEqual(false, repeated, "La notificación no debe permitir una segunda transferencia.");
        }

        // Time.time no avanza dentro de una prueba síncrona de EditMode.
        private static void Prepare(Component station, int count, System.Action<int> advance)
        {
            var delay = station.GetType().GetField(station is CookingStation ? "nextPrepTime" : "nextStepTime",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(delay);
            for (int i = 0; i < count; i++)
            {
                delay.SetValue(station, 0f);
                advance(i);
            }
        }

        private static void InvokeLifecycle(object target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{method} not found");
            info.Invoke(target, null);
        }

        private static void InvokeMethod(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(info, $"{target.GetType().Name}.{method} not found");
            info.Invoke(target, args);
        }

        private static void SetStaticProperty(System.Type type, string name, object value)
        {
            var property = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(property, $"{type.Name}.{name} not found");
            property.SetValue(null, value);
        }
    }
}
#endif
