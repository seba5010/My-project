#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_AYUDANTE (H06/H07/H08 de Reports/L4_12/AGY/AUDIT_AYUDANTE.md):
    /// - H06: ReturnDishRoutine no debe quedar en bucle infinito sin mostrador.
    /// - H07: al abortar una tarea por excepción se liberan reservas y estado.
    /// - H08: detener la tarea padre detiene y dispone la caminata hija.
    /// </summary>
    public sealed class WorkerTaskSafetyEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (Type type in new[] { typeof(DeliveryCounter), typeof(PreservationManager), typeof(InventoryManager) })
            {
                FieldInfo field = InstanceField(type);
                previousStatics[field] = field.GetValue(null);
                field.SetValue(null, null);
            }

            // Determinismo: una salida previa de PlayMode no debe silenciar la liberación del plato.
            FieldInfo quitting = typeof(RuntimeLifecycle).GetField("quitting", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (quitting != null)
            {
                previousStatics[quitting] = quitting.GetValue(null);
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
            {
                entry.Key.SetValue(null, entry.Value);
            }
            previousStatics.Clear();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DespawnWorker_ReturnsAutonomousDishBeforeRemoval(bool full)
        {
            var manager = Track(new GameObject("Roster")).AddComponent<WorkerManager>();
            var counter = Track(new GameObject("Counter")).AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");
            Assert.AreSame(counter, DeliveryCounter.Instance);
            counter.counterLevel = 1;
            int previousCount = full ? counter.GetEffectiveCapacity() : 0;
            for (int i = 0; i < previousCount; i++)
                Assert.IsTrue(counter.AddDish(Track(new GameObject("Other")).AddComponent<DishInstance>()));

            var worker = Track(new GameObject("Courier")).AddComponent<WorkerController>();
            manager.activeWorkers.Add(worker);
            var order = new Table.DinerOrderInfo { isDeliveryReserved = true };
            typeof(WorkerController).GetField("currentlyReservedDinerOrder",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).SetValue(worker, order);
            var dish = Track(new GameObject("InTransit")).AddComponent<DishInstance>();
            dish.transform.SetParent(worker.transform);
            worker.carryingDish = dish;

            // Observar PlaceDish antes de DestroyImmediate, sin depender de OnDisable en EditMode.
            bool returnedWhileActive = false;
            void ObserveReturn(object item)
            {
                if (ReferenceEquals(item, dish))
                    returnedWhileActive = worker.isActiveAndEnabled && manager.activeWorkers.Contains(worker)
                        && dish.transform.IsChildOf(counter.transform) && worker.carryingDish == null;
            }

            GameEvents.OnDishReady += ObserveReturn;
            try { manager.DespawnWorker(worker); }
            finally { GameEvents.OnDishReady -= ObserveReturn; }

            Assert.IsTrue(returnedWhileActive);
            Assert.IsTrue(worker == null);
            Assert.IsEmpty(manager.activeWorkers);
            Assert.IsFalse(order.isDeliveryReserved);
            Assert.IsFalse(order.isServed);
            Assert.IsTrue(dish != null && !dish.isReserved);
            Assert.AreEqual(previousCount + 1, counter.readyDishes.Count);
            Assert.AreEqual(1, counter.readyDishes.FindAll(d => d == dish).Count);
            Assert.AreEqual(!full, counter.HasSpace());
            Assert.AreSame(dish, counter.TakeSpecificDish(dish));
            Assert.AreEqual(!full, counter.HasSpace());
        }

        [Test]
        public void H06_ReturnDishWithoutDeliveryCounter_ExitsAndRefundsTheDish()
        {
            WorkerController worker = Track(new GameObject("Worker_H06")).AddComponent<WorkerController>();
            InventoryManager inventory = Track(new GameObject("Inventory_H06")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");

            Table table = Track(new GameObject("Table_H06")).AddComponent<Table>();
            CustomerController customer = Track(new GameObject("Customer_H06")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer), "Precondición: reserva de toma de orden.");
            table.isCleaningReserved = true;

            IngredientSO ingredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingredient.ingredientID = "ing_h06_test";

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 3 }
            };

            DishInstance dish = Track(new GameObject("Dish_H06")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isReserved = true;
            worker.carryingDish = dish;

            bool finished = false;
            IEnumerator wrapper = WorkerController.RunTaskRoutine(worker.ReturnDishRoutine(), () =>
            {
                finished = true;
                worker.ReleaseReservations();
            });

            Assert.IsFalse(wrapper.MoveNext(),
                "Sin mostrador, ReturnDishRoutine debe terminar en lugar de esperar para siempre.");

            Assert.IsTrue(finished, "La limpieza final de la tarea debe ejecutarse.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsNull(worker.carryingDish, "El plato no debe quedar retenido por el ayudante.");
            Assert.IsFalse(table.isCleaningReserved, "isCleaningReserved debe liberarse (R19).");
            Assert.IsFalse(table.isOrderTakingReserved, "isOrderTakingReserved debe liberarse (R19).");
            Assert.AreEqual(3, inventory.GetItemCount("ing_h06_test"),
                "Sin mostrador, los ingredientes del plato se reembolsan al inventario.");
        }

        [Test]
        public void H07_AbortedTask_ReleasesReservationsAndReturnsToIdle()
        {
            WorkerController worker = Track(new GameObject("Worker_H07")).AddComponent<WorkerController>();

            Table table = Track(new GameObject("Table_H07")).AddComponent<Table>();
            CustomerController customer = Track(new GameObject("Customer_H07")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer), "Precondición: reserva de toma de orden.");

            bool finished = false;
            IEnumerator wrapper = WorkerController.RunTaskRoutine(FaultingTask(), () =>
            {
                finished = true;
                worker.ReleaseReservations();
            });

            Assert.IsTrue(wrapper.MoveNext(), "El primer paso de la tarea debe propagarse normalmente.");
            Assert.Throws<InvalidOperationException>(() => wrapper.MoveNext());

            Assert.IsTrue(finished, "onFinished debe ejecutarse aunque la tarea lance una excepción.");
            Assert.AreEqual(WorkerState.Idle, worker.currentState);
            Assert.IsFalse(table.isOrderTakingReserved, "La reserva debe liberarse al abortar (R19).");
            Assert.IsTrue(worker.IsAvailableForKitchenCommand, "El ayudante debe quedar disponible.");
        }

        [Test]
        public void H08_StoppingParentTask_DisposesChildWalk()
        {
            var log = new List<string>();
            bool finished = false;
            IEnumerator wrapper = WorkerController.RunTaskRoutine(ParentWithChildTask(log), () => finished = true);

            Assert.IsTrue(wrapper.MoveNext(), "La caminata hija debe ejecutarse anidada dentro de la tarea padre.");
            CollectionAssert.AreEqual(new[] { "child-start" }, log);

            (wrapper as IDisposable).Dispose();

            CollectionAssert.Contains(log, "child-finally",
                "Detener la tarea padre debe detener y disponer la caminata hija.");
            Assert.IsTrue(finished, "La limpieza final debe ejecutarse al cancelar la tarea.");
        }

        private static IEnumerator FaultingTask()
        {
            yield return null;
            throw new InvalidOperationException("fallo intencional de la tarea");
        }

        private static IEnumerator ParentWithChildTask(List<string> log)
        {
            yield return ChildWalk(log);
            log.Add("parent-after-child");
        }

        private static IEnumerator ChildWalk(List<string> log)
        {
            try
            {
                log.Add("child-start");
                yield return null;
                log.Add("child-mid");
            }
            finally
            {
                log.Add("child-finally");
            }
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
    }
}
#endif
