#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    [Category("VDC_ORDER_TAKING")]
    public sealed class TableCustomerTapParityEditModeTests
    {
        private readonly List<UnityEngine.Object> _spawnedObjects = new List<UnityEngine.Object>();
        private Table _table;
        private CustomerController _customer;
        private RecipeSO _recipe;
        private KitchenActor _previousSelectedActor;
        private DeliveryCounter _previousDeliveryCounterInstance;
        private BuildManager _previousBuildManagerInstance;

        [SetUp]
        public void SetUp()
        {
            _previousSelectedActor = KitchenActor.Selected;
            _previousDeliveryCounterInstance = DeliveryCounter.Instance;
            _previousBuildManagerInstance = BuildManager.Instance;

            GameObject tableGO = new GameObject("TestTable");
            _table = tableGO.AddComponent<Table>();
            _table.gridPosition = new Vector2Int(2, 2);
            _spawnedObjects.Add(tableGO);

            _recipe = ScriptableObject.CreateInstance<RecipeSO>();
            _recipe.recipeID = "rec_test_tap";
            _recipe.recipeName = "Sopa de Prueba";
            _recipe.cookTimeSeconds = 5f;
            _spawnedObjects.Add(_recipe);

            GameObject customerGO = new GameObject("TestCustomer");
            _customer = customerGO.AddComponent<CustomerController>();
            _customer.orderedDish = _recipe;
            _customer.assignedTable = _table;
            _spawnedObjects.Add(customerGO);
        }

        [TearDown]
        public void TearDown()
        {
            SetStaticProperty(typeof(KitchenActor), "Selected", _previousSelectedActor);
            SetStaticProperty(typeof(DeliveryCounter), "Instance", _previousDeliveryCounterInstance);
            SetStaticProperty(typeof(BuildManager), "Instance", _previousBuildManagerInstance);

            for (int i = 0; i < _spawnedObjects.Count; i++)
            {
                UnityEngine.Object obj = _spawnedObjects[i];
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            _spawnedObjects.Clear();
        }

        [Test]
        public void Table_Interact_TakesOrder_WhenCustomerWaitingForOrderTaking()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;

            _table.Interact();

            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState,
                "Tocar la mesa debe tomar la comanda igual que tocar al cliente sentado.");
            Assert.IsTrue(_customer.HasPlayerFocus,
                "La interacción desde la mesa debe marcar foco del jugador sobre el cliente.");
        }

        [Test]
        public void Table_Interact_TakesOrder_ForPartyMemberWaitingForOrderTaking()
        {
            GameObject partyGO = new GameObject("TestParty");
            var party = partyGO.AddComponent<CustomerPartyController>();
            _spawnedObjects.Add(partyGO);

            GameObject memberGO = new GameObject("TestPartyMember");
            var member = memberGO.AddComponent<CustomerController>();
            member.orderedDish = _recipe;
            member.assignedTable = _table;
            member.currentState = CustomerState.WaitingForOrderTaking;
            _spawnedObjects.Add(memberGO);

            party.members.Add(member);
            _table.currentParty = party;
            _table.currentCustomer = null;

            _table.Interact();

            Assert.AreEqual(CustomerState.WaitingForFood, member.currentState,
                "Tocar la mesa debe tomar la comanda de un miembro del grupo sentado.");
            Assert.IsTrue(member.HasPlayerFocus,
                "El miembro atendido desde la mesa debe quedar con foco del jugador.");
        }

        [Test]
        public void Table_Interact_CleansDirtyTable_BeforeDelegatingToCustomer()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _table.tableState = TableState.Dirty;
            _table.needsCleaning = true;

            _table.Interact();

            Assert.AreEqual(TableState.Available, _table.tableState,
                "Una mesa sucia debe limpiarse al tocarla.");
            Assert.IsFalse(_table.needsCleaning, "La mesa no debe seguir marcada como sucia.");
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, _customer.currentState,
                "La limpieza de mesa no debe consumir la acción de toma de pedido del cliente.");
        }

        [Test]
        public void Table_Interact_DoesNotInterruptCleaningInProgress()
        {
            _table.currentCustomer = _customer;
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _table.needsCleaning = true;
            _table.StartCleaning();
            _table.SetPlayerFocus(20f);

            _table.Interact();

            Assert.AreEqual(TableState.Cleaning, _table.tableState,
                "Un toque no debe interrumpir la limpieza en curso del ayudante/jugador.");
            Assert.IsTrue(_table.needsCleaning,
                "La mesa debe seguir marcada como sucia mientras la limpieza está en curso.");
            Assert.AreEqual(CustomerState.WaitingForOrderTaking, _customer.currentState,
                "No debe ejecutar la acción del cliente al respetar la limpieza en curso.");
        }

        [Test]
        public void Table_FinishCleaning_ClearsPlayerFocus()
        {
            _table.SetPlayerFocus(20f);
            Assert.IsTrue(_table.HasPlayerFocus, "Precondición: la mesa debe tener foco del jugador.");

            _table.FinishCleaning();

            Assert.IsFalse(_table.HasPlayerFocus,
                "Al terminar la limpieza no debe quedar foco residual del jugador sobre la mesa vacía.");
        }

        [Test]
        public void Table_GetInteractionTargetCustomer_PrioritizesReadyCounterDishOverOtherWaitingOrder()
        {
            GameObject partyGO = new GameObject("TestParty");
            var party = partyGO.AddComponent<CustomerPartyController>();
            _spawnedObjects.Add(partyGO);

            RecipeSO recipeA = ScriptableObject.CreateInstance<RecipeSO>();
            recipeA.recipeID = "rec_a";
            recipeA.recipeName = "Sopa";
            _spawnedObjects.Add(recipeA);
            RecipeSO recipeB = ScriptableObject.CreateInstance<RecipeSO>();
            recipeB.recipeID = "rec_b";
            recipeB.recipeName = "Completo";
            _spawnedObjects.Add(recipeB);

            GameObject memberAGO = new GameObject("MemberA");
            var memberA = memberAGO.AddComponent<CustomerController>();
            memberA.orderedDish = recipeA;
            memberA.assignedTable = _table;
            memberA.currentState = CustomerState.WaitingForFood;
            _spawnedObjects.Add(memberAGO);

            GameObject memberBGO = new GameObject("MemberB");
            var memberB = memberBGO.AddComponent<CustomerController>();
            memberB.orderedDish = recipeB;
            memberB.assignedTable = _table;
            memberB.currentState = CustomerState.WaitingForFood;
            _spawnedObjects.Add(memberBGO);

            party.members.Add(memberA);
            party.members.Add(memberB);
            _table.currentParty = party;
            _table.currentCustomer = null;

            GameObject counterGO = new GameObject("TestDeliveryCounter");
            var counter = counterGO.AddComponent<DeliveryCounter>();
            _spawnedObjects.Add(counterGO);
            SetStaticProperty(typeof(DeliveryCounter), "Instance", counter);

            GameObject dishGO = new GameObject("ReadyDish");
            var dish = dishGO.AddComponent<DishInstance>();
            dish.recipeData = recipeB;
            dish.isCooked = true;
            dish.isReserved = false;
            _spawnedObjects.Add(dishGO);
            counter.readyDishes.Add(dish);

            SetStaticProperty(typeof(KitchenActor), "Selected", null);

            CustomerController target = InvokeGetInteractionTargetCustomer(_table);

            Assert.AreSame(memberB, target,
                "Con plato listo en mostrador y sin plato en mano, debe priorizar el comensal cuyo pedido ya está listo.");
        }

        [Test]
        public void Table_GetInteractionTargetCustomer_PrioritizesCarriedMatchingDishOverWaitingOrderTaking()
        {
            GameObject partyGO = new GameObject("TestParty");
            var party = partyGO.AddComponent<CustomerPartyController>();
            _spawnedObjects.Add(partyGO);

            RecipeSO recipeA = ScriptableObject.CreateInstance<RecipeSO>();
            recipeA.recipeID = "rec_a2";
            recipeA.recipeName = "Sopa";
            _spawnedObjects.Add(recipeA);
            RecipeSO recipeB = ScriptableObject.CreateInstance<RecipeSO>();
            recipeB.recipeID = "rec_b2";
            recipeB.recipeName = "Completo";
            _spawnedObjects.Add(recipeB);

            GameObject waitingOrderGO = new GameObject("MemberWaitingOrder");
            var waitingOrder = waitingOrderGO.AddComponent<CustomerController>();
            waitingOrder.orderedDish = recipeA;
            waitingOrder.assignedTable = _table;
            waitingOrder.currentState = CustomerState.WaitingForOrderTaking;
            _spawnedObjects.Add(waitingOrderGO);

            GameObject waitingFoodGO = new GameObject("MemberWaitingFood");
            var waitingFood = waitingFoodGO.AddComponent<CustomerController>();
            waitingFood.orderedDish = recipeB;
            waitingFood.assignedTable = _table;
            waitingFood.currentState = CustomerState.WaitingForFood;
            _spawnedObjects.Add(waitingFoodGO);

            party.members.Add(waitingOrder);
            party.members.Add(waitingFood);
            _table.currentParty = party;
            _table.currentCustomer = null;

            GameObject actorGO = new GameObject("PlayerActor");
            var actor = actorGO.AddComponent<KitchenActor>();
            _spawnedObjects.Add(actorGO);
            SetInstanceProperty(actor, "IsBusy", false);

            GameObject dishGO = new GameObject("CarriedDish");
            var dish = dishGO.AddComponent<DishInstance>();
            dish.recipeData = recipeB;
            dish.isCooked = true;
            _spawnedObjects.Add(dishGO);
            SetInstanceProperty(actor, "CarriedDish", dish);
            SetStaticProperty(typeof(KitchenActor), "Selected", actor);

            CustomerController target = InvokeGetInteractionTargetCustomer(_table);

            Assert.AreSame(waitingFood, target,
                "Si el jugador lleva en mano el plato de un comensal, debe priorizar entregarlo antes de tomar otra orden.");
        }

        [Test]
        public void Table_GetInteractionTargetCustomer_IgnoresCustomerWithNullAssignedTableReference()
        {
            GameObject partyGO = new GameObject("TestParty");
            var party = partyGO.AddComponent<CustomerPartyController>();
            _spawnedObjects.Add(partyGO);

            GameObject staleGO = new GameObject("StaleCustomer");
            var stale = staleGO.AddComponent<CustomerController>();
            stale.orderedDish = _recipe;
            stale.assignedTable = null;
            stale.currentState = CustomerState.WaitingForOrderTaking;
            _spawnedObjects.Add(staleGO);

            party.members.Add(stale);
            _table.currentParty = party;
            _table.currentCustomer = null;
            _table.pendingDinerOrders.Add(new Table.DinerOrderInfo
            {
                customer = stale,
                recipe = _recipe,
                isServed = false,
                isDeliveryReserved = false
            });

            SetStaticProperty(typeof(KitchenActor), "Selected", null);

            CustomerController target = InvokeGetInteractionTargetCustomer(_table);

            Assert.IsNull(target,
                "Un cliente con assignedTable null no debe considerarse objetivo de esta mesa.");
        }

        [Test]
        public void Player_TryInteractWithNearby_DoesNotInteractInBuildMode()
        {
            GameObject buildGO = new GameObject("BuildManager");
            var buildManager = buildGO.AddComponent<BuildManager>();
            buildManager.isBuildMode = true;
            _spawnedObjects.Add(buildGO);
            SetStaticProperty(typeof(BuildManager), "Instance", buildManager);

            GameObject playerGO = new GameObject("Player");
            playerGO.transform.position = Vector3.zero;
            var player = playerGO.AddComponent<PlayerController>();
            _spawnedObjects.Add(playerGO);

            GameObject tableGO = new GameObject("DirtyTable");
            tableGO.transform.position = new Vector3(0f, 0.2f, 0f);
            var table = tableGO.AddComponent<Table>();
            table.tableState = TableState.Dirty;
            table.needsCleaning = true;
            var collider = tableGO.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one;
            _spawnedObjects.Add(tableGO);

            Physics2D.SyncTransforms();
            player.TryInteractWithNearby();

            Assert.AreEqual(TableState.Dirty, table.tableState,
                "En modo construcción no se debe limpiar/interactuar con mesas desde TryInteractWithNearby.");
            Assert.IsTrue(table.needsCleaning,
                "La mesa sucia debe permanecer sucia cuando el modo construcción está activo.");
        }

        [Test]
        public void PickKitchenCollider_DoesNotPreferHelperOverActionableTable()
        {
            GameObject tableGO = new GameObject("ActionableTable");
            tableGO.transform.position = Vector3.zero;
            var table = tableGO.AddComponent<Table>();
            table.tableState = TableState.Dirty;
            table.needsCleaning = true;
            var tableCollider = tableGO.AddComponent<BoxCollider2D>();
            tableCollider.size = Vector2.one;
            _spawnedObjects.Add(tableGO);

            GameObject helperGO = new GameObject("HelperActor");
            helperGO.transform.position = Vector3.zero;
            var helperActor = helperGO.AddComponent<KitchenActor>();
            var helperCollider = helperGO.AddComponent<BoxCollider2D>();
            helperCollider.size = new Vector2(0.2f, 0.2f);
            _spawnedObjects.Add(helperGO);

            // Forzar IsHelper=true con WorkerController real (Awake/Start no corren en EditMode).
            var fakeWorker = helperGO.AddComponent<WorkerController>();
            SetPrivateField(helperActor, "worker", fakeWorker);
            PropertyInfo isHelperProp = typeof(KitchenActor).GetProperty("IsHelper", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(isHelperProp, "KitchenActor.IsHelper debe existir.");
            Assert.IsTrue((bool)isHelperProp.GetValue(helperActor), "Precondición: el actor de prueba debe comportarse como ayudante.");

            Physics2D.SyncTransforms();

            MethodInfo pickMethod = typeof(TouchInputManager).GetMethod("PickKitchenCollider", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(pickMethod, "Debe existir PickKitchenCollider para la selección de toques.");

            object result = pickMethod.Invoke(null, new object[] { Vector2.zero, 0.45f, false });
            var picked = result as Collider2D;

            Assert.NotNull(picked, "Debe seleccionar algún collider bajo el punto.");
            Assert.AreSame(tableCollider, picked,
                "El ayudante no debe robar el toque cuando hay una mesa con acción contextual bajo el punto.");
        }

        private static CustomerController InvokeGetInteractionTargetCustomer(Table table)
        {
            MethodInfo method = typeof(Table).GetMethod("GetInteractionTargetCustomer", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, "Table.GetInteractionTargetCustomer debe existir para la paridad de toque mesa/cliente.");
            return method.Invoke(table, null) as CustomerController;
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(prop, $"No se encontró la propiedad estática {type.Name}.{propertyName}.");
            prop.SetValue(null, value);
        }

        private static void SetInstanceProperty(object instance, string propertyName, object value)
        {
            PropertyInfo prop = instance.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(prop, $"No se encontró la propiedad {instance.GetType().Name}.{propertyName}.");
            prop.SetValue(instance, value);
        }

        private static void SetPrivateField(object instance, string fieldName, object value)
        {
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo {instance.GetType().Name}.{fieldName}.");
            field.SetValue(instance, value);
        }
    }
}
#endif
