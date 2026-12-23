#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Regresiones L4_12: (3) entrega manual no debe completar el pedido de otro comensal
    /// con la misma receta; (9) la entrega manual debe emitir TriggerDishDelivered una vez
    /// y la elegibilidad de misión registrada en cocina debe consumirse al entregar.
    /// </summary>
    [Category("L4_12_MANUAL_DELIVERY")]
    public class ManualDeliveryQuestFixEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<Object> created = new List<Object>();
        private GameObject saveGo;
        private GameObject questGo;
        private GameObject actorGo;
        private MockSaveManager mockSave;
        private QuestManager questManager;
        private Action<object, object> dishDeliveredHandler;
        private KitchenActor actor;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            saveGo = NewGO("L4_12_Save");
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData { level = 10 };
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            questGo = NewGO("L4_12_QuestManager");
            questManager = questGo.AddComponent<QuestManager>();
            SetStatic(typeof(QuestManager), "<Instance>k__BackingField", questManager);
            questManager.activeQuests.Clear();
            questManager.allQuests.Clear();

            // En EditMode Start() no corre: la suscripcion a OnDishDelivered se hace a mano.
            var handler = typeof(QuestManager).GetMethod("HandleDishDelivered",
                BindingFlags.NonPublic | BindingFlags.Instance);
            dishDeliveredHandler = (Action<object, object>)Delegate.CreateDelegate(
                typeof(Action<object, object>), questManager, handler);
            GameEvents.OnDishDelivered += dishDeliveredHandler;
        }

        [TearDown]
        public void TearDown()
        {
            // Limpiar suscripción estática y singletons para no contaminar otras suites.
            if (dishDeliveredHandler != null)
            {
                GameEvents.OnDishDelivered -= dishDeliveredHandler;
                dishDeliveredHandler = null;
            }
            SetStatic(typeof(KitchenActor), "<Selected>k__BackingField", null);
            if (KitchenActor.ActiveActors != null) KitchenActor.ActiveActors.Clear();

            SetStatic(typeof(QuestManager), "<Instance>k__BackingField", null);
            SetStatic(typeof(SaveManager), "_instance", null);

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            if (actorGo != null) { Object.DestroyImmediate(actorGo); actorGo = null; }
            if (questGo != null) { Object.DestroyImmediate(questGo); questGo = null; }
            if (saveGo != null) { Object.DestroyImmediate(saveGo); saveGo = null; }
            mockSave = null;
            questManager = null;
            actor = null;
        }

        [Test]
        public void ManualInteract_DeliversOnlyTargetDiner_AndFiresDishDeliveredOnce()
        {
            RecipeSO recipe = NewRecipe("rec_test_manual", "Completo Test");
            Table table = NewTableWithSurface();
            CustomerController dinerA = NewCustomer("A", recipe, table);
            CustomerController dinerB = NewCustomer("B", recipe, table);

            RegisterOrder(table, dinerA, recipe);
            RegisterOrder(table, dinerB, recipe);

            DishInstance dish = NewDish(recipe);
            actor = NewKitchenActorWithDish(dish);

            int deliveredEvents = 0;
            object deliveredDish = null;
            object deliveredTable = null;
            Action<object, object> handler = (d, t) =>
            {
                deliveredEvents++;
                deliveredDish = d;
                deliveredTable = t;
            };
            GameEvents.OnDishDelivered += handler;
            try
            {
                dinerA.Interact();
            }
            finally
            {
                GameEvents.OnDishDelivered -= handler;
            }

            var orderA = table.pendingDinerOrders.Find(o => o.customer == dinerA);
            var orderB = table.pendingDinerOrders.Find(o => o.customer == dinerB);

            Assert.NotNull(orderA, "Debe existir la orden del comensal A.");
            Assert.NotNull(orderB, "Debe existir la orden del comensal B.");
            Assert.IsTrue(orderA.isServed, "La orden del comensal atendido debe quedar servida.");
            Assert.IsFalse(orderB.isServed, "La orden del otro comensal con la misma receta NO debe completarse.");
            Assert.AreSame(dish, orderA.deliveredDish, "El plato debe quedar asociado al pedido correcto.");
            Assert.IsNull(orderB.deliveredDish, "El otro comensal no debe recibir el mismo plato.");

            Assert.IsNull(actor.CarriedDish, "El actor debe consumir el plato de sus manos.");
            Assert.AreEqual(1, deliveredEvents, "La entrega manual debe emitir DishDelivered exactamente una vez.");
            Assert.AreSame(dish, deliveredDish, "El evento debe referenciar el plato entregado.");
            Assert.AreSame(table, deliveredTable, "El evento debe referenciar la mesa de entrega.");
        }

        [Test]
        public void AutomaticRecipeDelivery_ManualPathCountsOnlyEligibleCookedAfterAccept()
        {
            RecipeSO recipe = NewRecipe("rec_hist_test", "Humita Test");
            recipe.discoveryMode = RecipeDiscoveryMode.Automatico;

            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            created.Add(quest);
            quest.questID = "quest_auto_test";
            quest.questType = QuestType.DescubrirRecetaExperimentando;
            quest.targetID = recipe.recipeID;
            quest.requiredAmount = 1;
            quest.isPartOfArc = true;

            ActiveQuest active = new ActiveQuest
            {
                questData = quest,
                currentProgress = 0,
                isCompleted = false,
                isAccepted = true
            };
            questManager.activeQuests.Add(active);

            // Plato cocinado antes de aceptar: no debe ser elegible.
            DishInstance oldDish = NewDish(recipe);
            // No se registra oldDish (simula cocción previa).

            // Plato cocinado después de aceptar: se registra como elegible.
            DishInstance freshDish = NewDish(recipe);
            InvokePrivate(questManager, "RecordCookedDish", freshDish);

            // Entrega manual del plato viejo no debe contar.
            Table table = NewTableWithSurface();
            CustomerController dinerOld = NewCustomer("Old", recipe, table);
            RegisterOrder(table, dinerOld, recipe);
            actor = NewKitchenActorWithDish(oldDish);
            dinerOld.Interact();
            Assert.AreEqual(0, active.currentProgress, "Un plato cocinado antes de aceptar no debe contar.");

            // Entrega manual del plato elegible sí debe contar, y solo una vez.
            Table table2 = NewTableWithSurface();
            CustomerController dinerFresh = NewCustomer("Fresh", recipe, table2);
            RegisterOrder(table2, dinerFresh, recipe);
            SetPrivateProperty(actor, "CarriedDish", freshDish);
            dinerFresh.Interact();
            Assert.AreEqual(1, active.currentProgress, "El plato elegible cocinado tras aceptar debe contar.");
            Assert.IsTrue(questManager.IsReadyToClaim(active), "La misión debe quedar lista para cobrar.");

            // Reentrega/segundo evento del mismo plato no debe duplicar progreso.
            GameEvents.TriggerDishDelivered(freshDish, table2);
            Assert.AreEqual(1, active.currentProgress, "El mismo plato no debe contar dos veces.");
        }

        private KitchenActor NewKitchenActorWithDish(DishInstance dish)
        {
            actorGo = NewGO("L4_12_Actor");
            var kitchenActor = actorGo.AddComponent<KitchenActor>();
            // EditMode: Awake no corre; fijamos estado mínimo por reflexión.
            SetPrivateProperty(kitchenActor, "CarriedDish", dish);
            SetStatic(typeof(KitchenActor), "<Selected>k__BackingField", kitchenActor);
            return kitchenActor;
        }

        private Table NewTableWithSurface()
        {
            var go = NewGO("L4_12_Table");
            var table = go.AddComponent<Table>();
            // Evitar dependencias de muebles/recursos; una plaza basta para las pruebas.
            table.surfaceSlots = new List<TableSurfaceSlot>
            {
                new TableSurfaceSlot { slotIndex = 0, slotId = "A" }
            };
            return table;
        }

        private CustomerController NewCustomer(string id, RecipeSO recipe, Table table)
        {
            var go = NewGO($"L4_12_Customer_{id}");
            var customer = go.AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            return customer;
        }

        private static void RegisterOrder(Table table, CustomerController customer, RecipeSO recipe)
        {
            table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = customer,
                recipe = recipe,
                isServed = false,
                isDeliveryReserved = false,
                deliveredDish = null
            });
            table.currentOrder = recipe;
        }

        private DishInstance NewDish(RecipeSO recipe)
        {
            var go = NewGO("L4_12_Dish");
            var dish = go.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        private RecipeSO NewRecipe(string id, string name)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = id;
            recipe.recipeName = name;
            return recipe;
        }

        private GameObject NewGO(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static void SetPrivateProperty(object target, string propertyName, object value)
        {
            PropertyInfo prop = target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(prop, $"No se encontró la propiedad {target.GetType().Name}.{propertyName}");
            MethodInfo setter = prop.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(target, new[] { value });
                return;
            }

            FieldInfo backing = target.GetType().GetField($"<{propertyName}>k__BackingField",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(backing, $"No se encontró setter ni backing field para {propertyName}");
            backing.SetValue(target, value);
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(method, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }
    }
}
#endif
