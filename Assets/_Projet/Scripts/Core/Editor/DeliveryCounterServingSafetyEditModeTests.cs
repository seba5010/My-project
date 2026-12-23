#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_MOSTRADOR_ENTREGA: regresiones de mostrador/entrega.
    /// - Plato reservado no puede ser tomado por otro actor.
    /// - Plato devuelto al mostrador no conserva destino obsoleto.
    /// - Si el pedido se abandona antes del pickup, el plato reservado no queda bloqueando.
    /// - Estación lista con mostrador lleno no duplica ni pierde el plato.
    /// </summary>
    public sealed class DeliveryCounterServingSafetyEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<FieldInfo, object> previousQuitting = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (Type type in new[] { typeof(BuildManager), typeof(DeliveryCounter), typeof(PreservationManager), typeof(QuestManager), typeof(RecipeManager) })
            {
                FieldInfo field = InstanceField(type);
                previousStatics[field] = field.GetValue(null);
                field.SetValue(null, null);
            }

            FieldInfo quitting = typeof(RuntimeLifecycle).GetField("quitting", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (quitting != null)
            {
                previousQuitting[quitting] = quitting.GetValue(null);
                quitting.SetValue(null, false);
            }
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            foreach (KeyValuePair<FieldInfo, object> entry in previousStatics)
                entry.Key.SetValue(null, entry.Value);
            previousStatics.Clear();

            foreach (KeyValuePair<FieldInfo, object> entry in previousQuitting)
                entry.Key.SetValue(null, entry.Value);
            previousQuitting.Clear();
        }

        [Test]
        public void PlaceDish_ClearsStaleTargetMetadata_AndReservation()
        {
            DeliveryCounter counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            DishInstance dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(MakeRecipe("rec_test_stale", "Test"));
            dish.targetCustomer = Track(new GameObject("Customer")).AddComponent<CustomerController>();
            dish.targetTable = Track(new GameObject("Table")).AddComponent<Table>();
            dish.targetDinerOrder = new Table.DinerOrderInfo();
            dish.isReserved = true;

            Assert.IsTrue(counter.AddDish(dish));

            Assert.IsNull(dish.targetCustomer);
            Assert.IsNull(dish.targetTable);
            Assert.IsNull(dish.targetDinerOrder);
            Assert.IsFalse(dish.isReserved);
            Assert.AreSame(dish, counter.TakeNextDish(), "Plato devuelto debe quedar disponible para otra comanda.");
        }

        [Test]
        public void ReservedDish_CannotBeTakenByAnotherActor()
        {
            DeliveryCounter counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            DishInstance dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(MakeRecipe("rec_test_race", "Race"));
            Assert.IsTrue(counter.AddDish(dish));

            var owner = Track(new GameObject("Owner")).AddComponent<KitchenActor>();
            var other = Track(new GameObject("Other")).AddComponent<KitchenActor>();
            dish.isReserved = true;
            SetPrivate(owner, "servingReservedDish", dish);

            Assert.IsNull(counter.TakeNextDish(), "TakeNextDish no debe entregar platos reservados.");
            Assert.IsNull(counter.TakeSpecificDish(dish), "TakeSpecificDish no debe entregar platos reservados.");
            Assert.IsNull(counter.TakeReservedDish(dish, other), "Otro actor no puede tomar reserva ajena.");
            Assert.AreSame(dish, counter.TakeReservedDish(dish, owner), "El dueño de la reserva sí puede retirar.");
            Assert.IsFalse(dish.isReserved);
        }

        [Test]
        public void ReleaseReservations_AbandonedOrder_ReleasesReservedCounterDish()
        {
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            var recipe = MakeRecipe("rec_test_abandon", "Abandon");
            var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            Assert.IsTrue(counter.AddDish(dish));

            var worker = Track(new GameObject("Worker")).AddComponent<WorkerController>();
            var table = Track(new GameObject("Table")).AddComponent<Table>();
            var order = new Table.DinerOrderInfo
            {
                recipe = recipe,
                isDeliveryReserved = true,
                isServed = false,
                customer = null // pedido inválido/abandonado
            };

            dish.isReserved = true;
            SetPrivate(worker, "currentlyReservedDish", dish);
            SetPrivate(worker, "currentlyReservedDinerOrder", order);
            SetPrivate(worker, "currentlyReservedTable", table);

            worker.ReleaseReservations();

            Assert.IsFalse(dish.isReserved, "La reserva debe liberarse.");
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.AreSame(dish, counter.TakeNextDish(), "Sin almacenamiento debe poder retirarse el mismo plato.");
        }

        [Test]
        public void FindMatchingDish_SkipsReservedAndUnsafe_ReturnsOldestAvailableMatch()
        {
            DeliveryCounter counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            counter.counterLevel = 3;

            RecipeSO recipe = MakeRecipe("rec_test_same", "Mismo");
            var first = Track(new GameObject("Dish1")).AddComponent<DishInstance>();
            first.Setup(recipe);
            var second = Track(new GameObject("Dish2")).AddComponent<DishInstance>();
            second.Setup(recipe);

            Assert.IsTrue(counter.AddDish(first));
            Assert.IsTrue(counter.AddDish(second));

            first.isReserved = true;
            Assert.AreSame(second, counter.FindMatchingDish(recipe), "Debe elegir el primer plato disponible no reservado.");

            second.isReserved = true;
            Assert.IsNull(counter.FindMatchingDish(recipe), "Si ambos están reservados, no debe asignarse ninguno.");
        }

        [Test]
        public void FullCounter_RejectsKitchenSlotReservation()
        {
            DeliveryCounter counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            counter.counterLevel = 1;
            // Llenar mostrador.
            for (int i = 0; i < counter.GetEffectiveCapacity(); i++)
            {
                var filler = Track(new GameObject("Filler" + i)).AddComponent<DishInstance>();
                filler.Setup(MakeRecipe("rec_fill_" + i, "Fill" + i));
                Assert.IsTrue(counter.AddDish(filler));
            }
            Assert.IsFalse(counter.HasSpace());

            var stationGo = Track(new GameObject("Station"));
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;

            RecipeSO recipe = MakeRecipe("rec_station_full", "StationFull");
            recipe.canSpoilOnStation = false;

            // Simular estado DishReady con plato ya generado (caso de fin de cocción).
            SetPrivate(station, "currentState", StationState.DishReady);
            SetPrivate(station, "currentRecipe", recipe);
            var dish = Track(new GameObject("DishOnStation")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            SetPrivate(station, "finishedDish", dish);

            var actor = Track(new GameObject("Actor")).AddComponent<KitchenActor>();
            Assert.IsFalse(counter.TryReserveKitchenSlot(actor));
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.AreSame(dish, station.finishedDish);
            Assert.IsNotNull(counter.TakeNextDish());
            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            Assert.AreEqual(counter.GetEffectiveCapacity() - 1, counter.readyDishes.Count, "El plato de estación no debe duplicarse en mostrador.");
        }

        [Test]
        public void WorkerReleaseReservations_AbandonedOrderWithCarriedDish_ReturnsDishToCounter()
        {
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            var recipe = MakeRecipe("rec_carried_abandon", "Carry");
            var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(recipe);

            var worker = Track(new GameObject("Worker")).AddComponent<WorkerController>();
            var table = Track(new GameObject("Table")).AddComponent<Table>();
            var order = new Table.DinerOrderInfo
            {
                recipe = recipe,
                isDeliveryReserved = true,
                isServed = false,
                customer = null
            };

            worker.carryingDish = dish;
            dish.isReserved = false;
            SetPrivate(worker, "currentlyReservedDinerOrder", order);
            SetPrivate(worker, "currentlyReservedTable", table);

            worker.ReleaseReservations();

            Assert.IsNull(worker.carryingDish);
            Assert.IsTrue(counter.readyDishes.Contains(dish), "El plato en manos del ayudante debe volver al mostrador si el pedido se canceló.");
            Assert.IsFalse(dish.isReserved);
        }

        [Test]
        public void ReleaseServingReservations_AbandonedOrder_DoesNotStealDishNeededByOtherOrder()
        {
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            RecipeSO recipe = MakeRecipe("rec_shared", "Shared");
            var dish = Track(new GameObject("Dish")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            Assert.IsTrue(counter.AddDish(dish));

            // Mesa con otro pedido pendiente de la misma receta.
            var table = Track(new GameObject("Table")).AddComponent<Table>();
            var otherCustomer = Track(new GameObject("OtherCust")).AddComponent<CustomerController>();
            otherCustomer.currentState = CustomerState.WaitingForFood;
            otherCustomer.assignedTable = table;
            otherCustomer.orderedDish = recipe;
            table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = otherCustomer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = false
            });

            var actor = Track(new GameObject("Actor")).AddComponent<KitchenActor>();
            var abandonedOrder = new Table.DinerOrderInfo
            {
                customer = null,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = true
            };

            // Simular plato reservado para pedido abandonado, aún en mostrador.
            dish.isReserved = true;
            SetPrivate(actor, "servingReservedDish", dish);
            SetPrivate(actor, "servingOrder", abandonedOrder);
            SetPrivate(actor, "servingTable", table);
            SetPrivate(actor, "servingRecipeID", recipe.recipeID);

            var build = Track(new GameObject("Build")).AddComponent<BuildManager>();
            InstanceField(typeof(BuildManager)).SetValue(null, build);
            build.activeFurniture.Add(table);
            var preservation = Track(new GameObject("Cold")).AddComponent<PreservationManager>();
            InstanceField(typeof(PreservationManager)).SetValue(null, preservation);
            Assert.IsTrue(counter.IsRecipeStillNeeded(recipe));
            InvokePrivate(actor, "ReleaseServingReservations");
            Assert.IsTrue(dish.CanBeStored());

            Assert.IsFalse(dish.isReserved);
            Assert.IsTrue(counter.readyDishes.Contains(dish), "No debe desaparecer: otro cliente activo necesita la misma receta.");
        }

        private RecipeSO MakeRecipe(string id, string name)
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = name;
            recipe.requiredIngredients = new List<IngredientRequirement>();
            return recipe;
        }

        private T Track<T>(T value) where T : UnityEngine.Object
        {
            created.Add(value);
            return value;
        }

        private static void InvokeLifecycle(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Método de ciclo de vida no encontrado: {name}");
            method.Invoke(target, null);
        }

        private static FieldInfo InstanceField(Type type)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            return type.GetField("<Instance>k__BackingField", flags)
                ?? type.GetField("_instance", flags)
                ?? throw new MissingFieldException(type.FullName, "Instance");
        }

        private static void SetPrivate(object target, string name, object value)
        {
            Type type = target.GetType();
            while (type != null)
            {
                FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
            throw new MissingFieldException(target.GetType().FullName, name);
        }

        private static void InvokePrivate(object target, string name)
        {
            Type type = target.GetType();
            while (type != null)
            {
                MethodInfo method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (method != null)
                {
                    method.Invoke(target, null);
                    return;
                }
                type = type.BaseType;
            }
            throw new MissingMethodException(target.GetType().FullName, name);
        }
    }
}
#endif
