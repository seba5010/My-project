#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de regresión para los hallazgos 1, 2, 3, 7, 8, 9, 10 y 11
    /// de AUDIT_SERVICIO_FLUJO.md.
    /// </summary>
    [Category("L4_12_SERVICIO_FLUJO")]
    public class ServicioFlujoFixEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<Object> created = new List<Object>();
        private InventoryManager prevInventory;
        private RecipeManager prevRecipeManager;

        [SetUp]
        public void SetUp()
        {
            prevInventory = GetStatic<InventoryManager>(typeof(InventoryManager), "<Instance>k__BackingField");
            prevRecipeManager = GetStatic<RecipeManager>(typeof(RecipeManager), "_instance");
            SetStatic(typeof(InventoryManager), "<Instance>k__BackingField", null);
            SetStatic(typeof(RecipeManager), "_instance", null);
            SetStatic(typeof(KitchenActor), "<Selected>k__BackingField", null);
            if (KitchenActor.ActiveActors != null) KitchenActor.ActiveActors.Clear();
            if (CookingStation.allActiveStations != null) CookingStation.allActiveStations.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            SetStatic(typeof(KitchenActor), "<Selected>k__BackingField", null);
            if (KitchenActor.ActiveActors != null) KitchenActor.ActiveActors.Clear();
            if (CookingStation.allActiveStations != null) CookingStation.allActiveStations.Clear();

            SetStatic(typeof(InventoryManager), "<Instance>k__BackingField", prevInventory);
            SetStatic(typeof(RecipeManager), "_instance", prevRecipeManager);
            SetStatic(typeof(SaveManager), "_instance", null);

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void Finding01_FinishTask_WithWorkerCarryingDish_TransfersToWorkerAndReleasesKitchenControl()
        {
            var go = NewGO("Worker_Finding01");
            var worker = go.AddComponent<WorkerController>();
            var actor = go.AddComponent<KitchenActor>();
            SetField(actor, "worker", worker);

            var recipe = NewRecipe("rec_f01", "Plato F01");
            var dish = NewDish(recipe);

            worker.SetKitchenControl(true);
            SetPropertyBacking(actor, "CarriedDish", dish);
            SetPropertyBacking(actor, "IsBusy", true);

            Invoke(actor, "FinishTask");

            Assert.IsNull(actor.CarriedDish, "KitchenActor.CarriedDish debe quedar vacío tras transferir al ayudante.");
            Assert.AreSame(dish, worker.carryingDish, "El plato debe pasar a WorkerController.carryingDish para ReturnDishRoutine.");
            Assert.IsFalse(actor.IsBusy, "KitchenActor.IsBusy debe quedar en false.");
            Assert.IsFalse(GetField<bool>(worker, "kitchenControlled"), "kitchenControlled debe liberarse para no bloquear WorkerThinkRoutine.");
        }

        [Test]
        public void Finding02_ExecuteMiseEnPlaceCookingStage_DoesNotConsumeIngredientsBeforeCommit()
        {
            var saveGo = NewGO("Save_Finding02");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData { level = 10 };
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            var invGo = NewGO("Inventory_Finding02");
            var inv = invGo.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "<Instance>k__BackingField", inv);

            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            created.Add(ing);
            ing.ingredientID = "ing_f02_tomate";
            ing.ingredientName = "Tomate F02";
            inv.AddItem(ing.ingredientID, 1);

            var recipe = NewRecipe("rec_f02", "Receta F02");
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 5f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };

            var recMgrGo = NewGO("RecipeMgr_Finding02");
            var recMgr = recMgrGo.AddComponent<RecipeManager>();
            SetStatic(typeof(RecipeManager), "_instance", recMgr);
            var unlocked = GetField<HashSet<string>>(recMgr, "unlockedRecipeIDs");
            unlocked.Add(recipe.recipeID);

            var stationGo = NewGO("Station_Finding02");
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            station.currentState = StationState.Idle;
            CookingStation.allActiveStations.Add(station);

            var workerGo = NewGO("Worker_Finding02");
            var worker = workerGo.AddComponent<WorkerController>();
            var actor = workerGo.AddComponent<KitchenActor>();

            // Construir PreparableStage por reflexión usando el tipo exacto del parámetro.
            MethodInfo execMethod = typeof(WorkerController).GetMethod(
                "ExecuteMiseEnPlaceCookingStage", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(execMethod);
            Type stageType = execMethod.GetParameters()[1].ParameterType;
            object stage = Activator.CreateInstance(stageType);
            SetFieldOrProperty(stage, "sourceRecipe", recipe);
            SetFieldOrProperty(stage, "requiredIngredients", recipe.requiredIngredients);

            // Sin GridManager, RequestCook falla en CanReach: los ingredientes NO deben consumirse.
            bool started = (bool)execMethod.Invoke(worker, new object[] { actor, stage });
            Assert.IsFalse(started, "RequestCook debe fallar sin GridManager/ruta.");
            Assert.AreEqual(1, inv.GetItemCount(ing.ingredientID),
                "ExecuteMiseEnPlaceCookingStage no debe consumir ingredientes antes de CommitCooking.");
        }

        [Test]
        public void Finding03_IsDeliveryOrderStillValid_HandlesNullOrderWithoutInfiniteLoop()
        {
            var tableGo = NewGO("Table_Finding03");
            var table = tableGo.AddComponent<Table>();
            var recipe = NewRecipe("rec_f03", "Plato F03");
            table.currentOrder = recipe;
            table.servedDish = null;
            table.tableState = TableState.WaitingFood;
            table.currentCustomer = null;

            bool validWithoutCustomer = (bool)InvokeStatic(
                typeof(WorkerController), "IsDeliveryOrderStillValid", table, null);
            Assert.IsFalse(validWithoutCustomer,
                "Sin currentCustomer ni DinerOrderInfo no debe validarse para evitar ciclo recoger/devolver.");

            var custGo = NewGO("Customer_Finding03");
            var customer = custGo.AddComponent<CustomerController>();
            customer.currentState = CustomerState.WaitingForFood;
            table.currentCustomer = customer;

            bool validWithCustomer = (bool)InvokeStatic(
                typeof(WorkerController), "IsDeliveryOrderStillValid", table, null);
            Assert.IsTrue(validWithCustomer,
                "Con currentCustomer en WaitingForFood y pedido de mesa válido debe permitirse la entrega.");
        }

        [Test]
        public void Finding07_CustomerInteract_DoesNotHijackDish_WhenActorIsBusy()
        {
            var recipe = NewRecipe("rec_f07", "Plato F07");
            var dish = NewDish(recipe);

            var actorGo = NewGO("Actor_Finding07");
            var actor = actorGo.AddComponent<KitchenActor>();
            SetPropertyBacking(actor, "CarriedDish", dish);
            SetPropertyBacking(actor, "IsBusy", true);
            SetStatic(typeof(KitchenActor), "<Selected>k__BackingField", actor);

            var tableGo = NewGO("Table_Finding07");
            var table = tableGo.AddComponent<Table>();
            table.surfaceSlots = new List<TableSurfaceSlot>
            {
                new TableSurfaceSlot { slotIndex = 0, slotId = "A" }
            };

            var custGo = NewGO("Customer_Finding07");
            var customer = custGo.AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;

            customer.Interact();

            Assert.AreSame(dish, actor.CarriedDish,
                "No debe retirarse el plato de un KitchenActor ocupado en otra rutina.");
            Assert.AreEqual(CustomerState.WaitingForFood, customer.currentState,
                "El comensal debe permanecer esperando comida si el actor estaba ocupado.");
        }

        [Test]
        public void Finding08_WorkerController_NullInventoryManager_DoesNotThrow()
        {
            SetStatic(typeof(InventoryManager), "<Instance>k__BackingField", null);

            var workerGo = NewGO("Worker_Finding08");
            var worker = workerGo.AddComponent<WorkerController>();

            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            created.Add(ing);
            ing.ingredientID = "ing_f08";
            ing.ingredientName = "Ing F08";

            var recipe = NewRecipe("rec_f08", "Receta F08");
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };

            string missingText = null;
            Assert.DoesNotThrow(() =>
            {
                missingText = (string)Invoke(worker, "GetMissingIngredientsText", recipe);
            });
            Assert.AreEqual("desconocidos", missingText);

            bool nextStage = true;
            Assert.DoesNotThrow(() =>
            {
                nextStage = (bool)Invoke(worker, "TryExecuteNextMiseEnPlaceStage");
            });
            Assert.IsFalse(nextStage);

            bool obtained = true;
            Assert.DoesNotThrow(() =>
            {
                obtained = (bool)Invoke(worker, "TryObtainMissingIngredientsForMiseEnPlace", recipe.requiredIngredients);
            });
            Assert.IsFalse(obtained);
        }

        [Test]
        public void Finding09_TablePlaceDish_ReturnsFalseOnMismatch_AndReceiveDishFromDoesNotEat()
        {
            var recipeA = NewRecipe("rec_f09_a", "Plato A");
            var recipeB = NewRecipe("rec_f09_b", "Plato B");

            var tableGo = NewGO("Table_Finding09");
            var table = tableGo.AddComponent<Table>();
            table.surfaceSlots = new List<TableSurfaceSlot>
            {
                new TableSurfaceSlot { slotIndex = 0, slotId = "A" },
                new TableSurfaceSlot { slotIndex = 1, slotId = "B" }
            };

            var custAGo = NewGO("CustomerA_Finding09");
            var custA = custAGo.AddComponent<CustomerController>();
            custA.assignedTable = table;
            custA.orderedDish = recipeA;
            custA.currentState = CustomerState.WaitingForFood;

            // Solo existe orden pendiente para A (recipeA).
            table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = custA,
                recipe = recipeA,
                isServed = false,
                isDeliveryReserved = false
            });

            var custBGo = NewGO("CustomerB_Finding09");
            var custB = custBGo.AddComponent<CustomerController>();
            custB.assignedTable = table;
            custB.orderedDish = recipeB;
            custB.currentState = CustomerState.WaitingForFood;

            var dishB = NewDish(recipeB);

            Assert.IsFalse(table.PlaceDish(dishB, custB),
                "Table.PlaceDish debe devolver false cuando el plato no coincide con ningún pedido pendiente.");
            Assert.IsFalse(custB.ReceiveDishFrom(dishB, null),
                "ReceiveDishFrom debe devolver false si Table.PlaceDish rechaza el plato.");
            Assert.AreEqual(CustomerState.WaitingForFood, custB.currentState,
                "El comensal no debe pasar a Eating cuando la mesa rechazó el plato.");
            Assert.IsNull(custB.personalDish,
                "personalDish no debe asignarse si la mesa rechazó el plato.");
        }

        [Test]
        public void Finding10_PartySeatRoutine_WithNullChairAndTable_ExitsSafely()
        {
            var custGo = NewGO("Customer_Finding10");
            var customer = custGo.AddComponent<CustomerController>();
            customer.assignedTable = null;

            IEnumerator routine = (IEnumerator)Invoke(customer, "PartySeatRoutine", new object[] { null });
            Assert.NotNull(routine);
            bool moved = true;
            Assert.DoesNotThrow(() => moved = routine.MoveNext());
            Assert.IsFalse(moved, "PartySeatRoutine debe terminar inmediatamente cuando chair y assignedTable son nulos.");
        }

        [Test]
        public void Finding11_SelectCustomerType_WhenEmpty_ReturnsNullWithoutException()
        {
            var mgrGo = NewGO("CustomerManager_Finding11");
            var mgr = mgrGo.AddComponent<CustomerManager>();
            mgr.availableCustomerTypes = new List<CustomerSO>();

            CustomerSO selected = null;
            Assert.DoesNotThrow(() =>
            {
                selected = (CustomerSO)Invoke(mgr, "SelectCustomerType");
            });
            Assert.IsNull(selected, "SelectCustomerType debe devolver null cuando availableCustomerTypes está vacío.");
        }

        private RecipeSO NewRecipe(string id, string name)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = id;
            recipe.recipeName = name;
            return recipe;
        }

        private DishInstance NewDish(RecipeSO recipe)
        {
            var go = NewGO("Dish_" + recipe.recipeID);
            var dish = go.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        private GameObject NewGO(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        private static T GetStatic<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            return field.GetValue(null) as T;
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static void SetFieldOrProperty(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) { field.SetValue(target, value); return; }
            PropertyInfo prop = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(prop, $"No se encontró campo ni propiedad {target.GetType().Name}.{name}");
            prop.SetValue(target, value);
        }

        private static void SetPropertyBacking(object target, string propertyName, object value)
        {
            FieldInfo backing = target.GetType().GetField($"<{propertyName}>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(backing, $"No se encontró backing field <{propertyName}>k__BackingField en {target.GetType().Name}");
            backing.SetValue(target, value);
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(method, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }

        private static object InvokeStatic(Type type, string methodName, params object[] args)
        {
            MethodInfo method = type.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(method, $"No se encontró el método estático {type.Name}.{methodName}");
            return method.Invoke(null, args);
        }
    }
}
#endif
