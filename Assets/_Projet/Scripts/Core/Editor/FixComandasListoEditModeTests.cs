#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("FIX_COMANDAS_LISTO")]
    public sealed class FixComandasListoEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private OrderBoardService service;
        private Table table;
        private RecipeSO recipe;

        [SetUp]
        public void SetUp()
        {
            service = Track(new GameObject("FixComandasListo_Service")).AddComponent<OrderBoardService>();
            service.Initialize();
            table = Track(new GameObject("FixComandasListo_Table")).AddComponent<Table>();
            recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_fix_comandas_listo";
            recipe.recipeName = "Receta Fix Comandas";
        }

        [TearDown]
        public void TearDown()
        {
            if (service != null) service.Shutdown();
            foreach (Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
        }

        [Test]
        public void H4_BurntAfterReady_RevertsLinkedOrderEvenWhenDishMissingFromReadySet()
        {
            CustomerController customer = CreateWaitingCustomer("H4_Customer", 45f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            CookingStation station = Track(new GameObject("H4_Station")).AddComponent<CookingStation>();
            station.currentRecipe = recipe;
            DishInstance dish = CreateReadyDish("H4_Dish", recipe);
            SetPrivateField(station, "finishedDish", dish);

            GameEvents.TriggerDishReady(dish);

            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo readyInfo));
            Assert.AreEqual(OrderBoardService.OrderState.Ready, readyInfo.state);

            // Simula desincronización: el plato ya no está en _readyDishes pero la orden sigue vinculada/lista.
            HashSet<DishInstance> readyDishes = GetReadyDishesSet(service);
            Assert.IsTrue(readyDishes.Remove(dish), "Precondición: el plato debía estar en _readyDishes.");
            Assert.IsFalse(readyDishes.Contains(dish));

            GameEvents.TriggerDishBurnt(station);

            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo afterBurn));
            Assert.AreEqual(OrderBoardService.OrderState.Pending, afterBurn.state,
                "Una orden Ready vinculada debe volver a Pendiente aunque el plato no esté en _readyDishes.");
            Assert.IsFalse(readyDishes.Contains(dish), "El plato quemado no debe permanecer en _readyDishes.");
        }

        [Test]
        public void H6_DeliveredOrder_RemovesDishFromReadySet()
        {
            CustomerController customer = CreateWaitingCustomer("H6_Customer", 40f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            DishInstance dish = CreateReadyDish("H6_Dish", recipe);
            GameEvents.TriggerDishReady(dish);

            HashSet<DishInstance> readyDishes = GetReadyDishesSet(service);
            Assert.IsTrue(readyDishes.Contains(dish), "Precondición: plato listo debe estar en _readyDishes.");

            GameEvents.TriggerCustomerServed(customer, true);

            Assert.IsFalse(readyDishes.Contains(dish), "Tras entregar la orden, el plato no debe seguir en _readyDishes.");
            Assert.AreEqual(0, readyDishes.Count, "El set de platos listos debe quedar vacío tras la entrega.");
        }

        [Test]
        public void H3_HelperReservedReadyDish_RevertsOrderToPending()
        {
            CustomerController customer = CreateWaitingCustomer("H3_Customer", 35f);
            table.RegisterDinerOrder(customer, recipe);
            GameEvents.TriggerCustomerOrdered(customer);

            DishInstance dish = CreateReadyDish("H3_Dish", recipe);
            GameEvents.TriggerDishReady(dish);

            Assert.IsTrue(service.TryGetOrder(table, customer, recipe, out OrderBoardService.ActiveOrderInfo readyInfo));
            Assert.AreEqual(OrderBoardService.OrderState.Ready, readyInfo.state);

            // El ayudante reserva el plato después de que la comanda ya quedó en Ready.
            dish.isReserved = true;

            List<OrderBoardService.ActiveOrderInfo> active = service.GetActiveOrders();
            Assert.AreEqual(1, active.Count);
            Assert.AreEqual(OrderBoardService.OrderState.Pending, active[0].state,
                "Si el ayudante reserva el plato listo, la comanda no puede quedarse en Ready.");

            HashSet<DishInstance> readyDishes = GetReadyDishesSet(service);
            Assert.IsFalse(readyDishes.Contains(dish), "El plato reservado no debe permanecer en _readyDishes.");
        }

        private CustomerController CreateWaitingCustomer(string name, float patience)
        {
            CustomerController customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = patience;
            return customer;
        }

        private DishInstance CreateReadyDish(string name, RecipeSO dishRecipe)
        {
            DishInstance dish = Track(new GameObject(name)).AddComponent<DishInstance>();
            dish.Setup(dishRecipe);
            dish.isCooked = true;
            dish.isReserved = false;
            return dish;
        }

        private static HashSet<DishInstance> GetReadyDishesSet(OrderBoardService target)
        {
            FieldInfo field = typeof(OrderBoardService).GetField("_readyDishes", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "OrderBoardService._readyDishes no encontrado.");
            return (HashSet<DishInstance>)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Field {fieldName} not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private T Track<T>(T createdObject) where T : Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
#endif
