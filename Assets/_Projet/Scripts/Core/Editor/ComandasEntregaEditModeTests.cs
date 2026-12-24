#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("QA_COMANDAS_ENTREGA")]
    public sealed class ComandasEntregaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private GameObject root;
        private MockSaveManager mockSave;
        private DeliveryCounter counter;
        private OrderBoardService boardService;
        private EconomyManager economy;

        [SetUp]
        public void SetUp()
        {
            DestroyPreviousSingleton<OrderBoardService>();
            DestroyPreviousSingleton<OrderBoardUI>();
            DestroyPreviousSingleton<TableOrderNotesUI>();
            DestroyPreviousSingleton<DeliveryCounter>();
            DestroyPreviousSingleton<EconomyManager>();
            DestroyPreviousSingleton<SaveManager>("_instance");

            root = Track(new GameObject(nameof(ComandasEntregaEditModeTests)));

            var saveGo = new GameObject("MockSaveManager");
            saveGo.transform.SetParent(root.transform, false);
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStaticField<SaveManager>("_instance", mockSave);

            var econGo = new GameObject("EconomyManager");
            econGo.transform.SetParent(root.transform, false);
            economy = econGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");

            var counterGo = new GameObject("DeliveryCounter");
            counterGo.transform.SetParent(root.transform, false);
            counter = counterGo.AddComponent<DeliveryCounter>();
            counter.counterLevel = 3;
            InvokeLifecycle(counter, "Awake");

            var boardGo = new GameObject("OrderBoardService");
            boardGo.transform.SetParent(root.transform, false);
            boardService = boardGo.AddComponent<OrderBoardService>();
            InvokeLifecycle(boardService, "Awake");
            InvokeLifecycle(boardService, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (boardService != null)
                {
                    InvokeLifecycle(boardService, "OnDisable");
                    InvokeLifecycle(boardService, "OnDestroy");
                }
            }
            finally
            {
                try
                {
                    for (int i = createdObjects.Count - 1; i >= 0; i--)
                    {
                        if (createdObjects[i] != null)
                        {
                            UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                        }
                    }
                    createdObjects.Clear();
                }
                finally
                {
                    SetStaticField<SaveManager>("_instance", null);
                    SetStaticProperty<OrderBoardService>("Instance", null);
                    SetStaticProperty<OrderBoardUI>("Instance", null);
                    SetStaticProperty<TableOrderNotesUI>("Instance", null);
                    SetStaticProperty<DeliveryCounter>("Instance", null);
                    SetStaticProperty<EconomyManager>("Instance", null);
                }
            }
        }

        [Test]
        public void T1_DosMesasMismoPlato_EntregaEnOrdenDeUrgencia()
        {
            RecipeSO recipe = CreateRecipe("rec_completo_test", "Completo Test", 3500);
            Table table1 = CreateTable("Mesa_1", new Vector2Int(1, 1));
            Table table2 = CreateTable("Mesa_2", new Vector2Int(3, 1));

            CustomerController cust1 = CreateWaitingCustomer("Cliente_Mesa1", table1, recipe, 20f, 60f);
            CustomerController cust2 = CreateWaitingCustomer("Cliente_Mesa2", table2, recipe, 50f, 60f);

            table1.RegisterDinerOrder(cust1, recipe);
            table2.RegisterDinerOrder(cust2, recipe);
            GameEvents.TriggerCustomerOrdered(cust1);
            GameEvents.TriggerCustomerOrdered(cust2);

            DishInstance dish1 = CreateReadyDish("Plato_1", recipe);
            Assert.IsTrue(counter.AddDish(dish1));

            List<OrderBoardService.ActiveOrderInfo> orders = boardService.GetActiveOrders();
            Assert.AreEqual(2, orders.Count);
            Assert.AreSame(table1, orders[0].table, "La mesa que pidió primero debe tener mayor urgencia.");
            Assert.AreEqual(OrderBoardService.OrderState.Ready, orders[0].state);
            Assert.AreEqual(OrderBoardService.OrderState.Pending, orders[1].state);

            int prioCmp = WorkerOrderPriority.Compare(table1.pendingDinerOrders[0], table2.pendingDinerOrders[0]);
            Assert.Less(prioCmp, 0, "El ayudante debe priorizar la mesa 1 sobre la mesa 2.");
        }

        [Test]
        public void T2_PlatoEquivocadoONoPedido_NoCobraNoSirveYNoSePierde()
        {
            RecipeSO wanted = CreateRecipe("rec_cazuela_test", "Cazuela", 4500);
            RecipeSO wrong = CreateRecipe("rec_humita_test", "Humita", 3000);
            Table table = CreateTable("Mesa_Rechazo", new Vector2Int(2, 2));
            CustomerController cust = CreateWaitingCustomer("Cliente_Rechazo", table, wanted, 45f, 60f);
            table.RegisterDinerOrder(cust, wanted);

            DishInstance wrongDish = CreateReadyDish("Plato_Equivocado", wrong);
            int coinsBefore = economy.Coins;

            LogAssert.Expect(LogType.Warning, $"[CustomerController] Pedido no coincide. Esperado: {wanted.recipeID}, Recibido: {wrong.recipeID}");
            bool accepted = cust.ReceiveDishFrom(wrongDish, null);

            Assert.IsFalse(accepted);
            Assert.AreEqual(CustomerState.WaitingForFood, cust.currentState);
            Assert.IsNull(cust.personalDish);
            Assert.IsFalse(table.pendingDinerOrders[0].isServed);
            Assert.AreEqual(coinsBefore, economy.Coins);
            Assert.IsNotNull(wrongDish);
            Assert.IsTrue(counter.AddDish(wrongDish), "El plato rechazado debe poder volver al mostrador sin perderse.");
        }

        [Test]
        public void T3_GrupoDe4_Recibe4PlatosYPagaUnaSolaVezAlFinal()
        {
            RecipeSO recipe = CreateRecipe("rec_pastel_test", "Pastel de Choclo", 5000);
            Table table = CreateTable("Mesa_Grupo4", new Vector2Int(4, 4));
            var partyGo = Track(new GameObject("Party_4"));
            var party = partyGo.AddComponent<CustomerPartyController>();
            party.targetTable = table;
            table.currentParty = party;

            var members = new List<CustomerController>();
            for (int i = 0; i < 4; i++)
            {
                CustomerController member = CreateWaitingCustomer($"Comensal_{i}", table, recipe, 40f, 60f);
                member.isPartyMember = true;
                member.partyController = party;
                party.members.Add(member);
                table.RegisterDinerOrder(member, recipe);
                members.Add(member);
            }

            for (int i = 0; i < 4; i++)
            {
                DishInstance dish = CreateReadyDish($"Plato_Grupo_{i}", recipe);
                Assert.IsTrue(members[i].ReceiveDishFrom(dish, null));
                party.NotifyMemberServed(members[i]);
                Assert.AreEqual(CustomerState.Eating, members[i].currentState);
            }

            Assert.AreEqual(TableState.Eating, table.tableState);
            Assert.IsTrue(table.pendingDinerOrders.TrueForAll(o => o.isServed));

            int coinsBefore = economy.Coins;
            for (int i = 0; i < 4; i++)
            {
                object[] firstArgs = { true, 0f };
                Assert.IsTrue((bool)InvokeMethod(members[i], "TryPayForMeal", firstArgs), "Primer pago debe realizarse.");
                object[] secondArgs = { true, 0f };
                Assert.IsFalse((bool)InvokeMethod(members[i], "TryPayForMeal", secondArgs), "No debe permitir doble cobro.");
                party.NotifyMemberFinishedEating(members[i], true);
            }

            Assert.Greater(economy.Coins, coinsBefore);
            Assert.IsTrue(party.hasFinishedEating);
        }

        [Test]
        public void T4_ClienteSeVaEnojado_PlatoListoSeReasignaAOtroPedidoIgual()
        {
            RecipeSO recipe = CreateRecipe("rec_empanada_test", "Empanada", 2500);
            Table table1 = CreateTable("Mesa_Enojada", new Vector2Int(5, 1));
            Table table2 = CreateTable("Mesa_Espera", new Vector2Int(7, 1));

            CustomerController angryCust = CreateWaitingCustomer("Cliente_Enojado", table1, recipe, 10f, 60f);
            CustomerController waitingCust = CreateWaitingCustomer("Cliente_Espera", table2, recipe, 45f, 60f);

            table1.RegisterDinerOrder(angryCust, recipe);
            table2.RegisterDinerOrder(waitingCust, recipe);
            GameEvents.TriggerCustomerOrdered(angryCust);
            GameEvents.TriggerCustomerOrdered(waitingCust);

            DishInstance readyDish = CreateReadyDish("Plato_Empanada", recipe);
            Assert.IsTrue(counter.AddDish(readyDish));

            List<OrderBoardService.ActiveOrderInfo> beforeLeave = boardService.GetActiveOrders();
            Assert.AreEqual(OrderBoardService.OrderState.Ready, beforeLeave[0].state);
            Assert.AreSame(angryCust, beforeLeave[0].customer);

            // Cliente 1 se va enojado antes de recibir el plato
            table1.RemoveDinerOrder(angryCust);
            counter.StoreUnclaimedDishesForRecipe(recipe, false);
            GameEvents.TriggerCustomerServed(angryCust, false);
            GameEvents.TriggerCustomerLeft(angryCust);

            Assert.IsTrue(counter.readyDishes.Contains(readyDish), "El plato debe quedar disponible en el mostrador para la otra mesa.");
            List<OrderBoardService.ActiveOrderInfo> afterLeave = boardService.GetActiveOrders();
            Assert.AreEqual(1, afterLeave.Count);
            Assert.AreSame(waitingCust, afterLeave[0].customer);
            Assert.AreEqual(OrderBoardService.OrderState.Ready, afterLeave[0].state, "El plato listo debe reasignarse al pedido restante.");
        }

        [Test]
        public void T5_ComandasEnPantalla_CoincidenSinFantasmasNiFaltantes()
        {
            var canvasGo = Track(new GameObject("Canvas", typeof(Canvas)));
            var notesGo = Track(new GameObject("TableOrderNotesWidget", typeof(RectTransform), typeof(TableOrderNotesUI)));
            notesGo.transform.SetParent(canvasGo.transform, false);
            var notesUI = notesGo.GetComponent<TableOrderNotesUI>();
            InvokeLifecycle(notesUI, "Awake");
            InvokeLifecycle(notesUI, "OnEnable");
            notesUI.EnsureLayout();

            RecipeSO recipeA = CreateRecipe("rec_nota_a", "Nota A", 2000);
            RecipeSO recipeB = CreateRecipe("rec_nota_b", "Nota B", 2500);
            Table table = CreateTable("Mesa_Notas", new Vector2Int(6, 2));

            CustomerController custA = CreateWaitingCustomer("Cust_NotaA", table, recipeA, 30f, 60f);
            CustomerController custB = CreateWaitingCustomer("Cust_NotaB", table, recipeB, 40f, 60f);
            table.RegisterDinerOrder(custA, recipeA);
            table.RegisterDinerOrder(custB, recipeB);
            GameEvents.TriggerCustomerOrdered(custA);
            GameEvents.TriggerCustomerOrdered(custB);

            notesUI.RefreshNotes();
            Assert.AreEqual(2, boardService.GetActiveOrders().Count);
            Assert.AreEqual(2, CountActiveSlips(notesUI.notesContainer));

            // Entregar custA y marcar custB como Leaving -> 0 comandas visibles (sin fantasmas)
            DishInstance dishA = CreateReadyDish("Plato_NotaA", recipeA);
            Assert.IsTrue(custA.ReceiveDishFrom(dishA, null));
            GameEvents.TriggerDishDelivered(dishA, table);

            custB.currentState = CustomerState.Leaving;
            notesUI.RefreshNotes();

            Assert.AreEqual(0, CountActiveSlips(notesUI.notesContainer), "No debe haber fichas fantasma tras servir o al irse.");
            Assert.AreEqual(1, boardService.GetActiveOrders().Count, "custA servido ya no aparece en el tablero activo.");
        }

        [Test]
        public void T6_AyudanteYJugador_NoEntreganMismoPlatoDosVeces()
        {
            RecipeSO recipe = CreateRecipe("rec_reserva_test", "Lomo", 4000);
            Table table = CreateTable("Mesa_Reserva", new Vector2Int(8, 2));
            CustomerController cust = CreateWaitingCustomer("Cust_Reserva", table, recipe, 40f, 60f);
            table.RegisterDinerOrder(cust, recipe);

            DishInstance dish = CreateReadyDish("Plato_Unico", recipe);
            Assert.IsTrue(counter.AddDish(dish));

            // Simular reserva del ayudante (mismas banderas síncronas que WorkerController)
            dish.isReserved = true;
            table.pendingDinerOrders[0].isDeliveryReserved = true;

            Assert.IsNull(counter.FindMatchingDish(recipe), "Un plato reservado no debe ser encontrado como libre.");
            Assert.IsFalse(KitchenActor.TryFindReadyOrder(table, counter, out _, out _),
                "El jugador no debe poder reservar un pedido/plato ya reservado por el ayudante.");

            var otherActorGo = Track(new GameObject("OtroActor", typeof(KitchenActor)));
            var otherActor = otherActorGo.GetComponent<KitchenActor>();
            Assert.IsNull(counter.TakeReservedDish(dish, otherActor),
                "Un actor que no posee la reserva no puede retirar el plato reservado.");
        }

        private RecipeSO CreateRecipe(string id, string displayName, int price)
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = displayName;
            recipe.sellPrice = price;
            return recipe;
        }

        private Table CreateTable(string name, Vector2Int gridPos)
        {
            var go = Track(new GameObject(name));
            var table = go.AddComponent<Table>();
            table.gridPosition = gridPos;
            return table;
        }

        private CustomerController CreateWaitingCustomer(string name, Table table, RecipeSO recipe, float patience, float maxPatience)
        {
            var go = Track(new GameObject(name));
            var cust = go.AddComponent<CustomerController>();
            InvokeLifecycle(cust, "EnsureCustomerSessionId");
            cust.assignedTable = table;
            cust.orderedDish = recipe;
            cust.maxPatience = maxPatience;
            cust.currentPatience = patience;
            cust.currentState = CustomerState.WaitingForFood;
            return cust;
        }

        private DishInstance CreateReadyDish(string name, RecipeSO recipe)
        {
            var go = Track(new GameObject(name, typeof(SpriteRenderer)));
            var dish = go.AddComponent<DishInstance>();
            dish.Setup(recipe);
            dish.isCooked = true;
            dish.isReserved = false;
            SetInstanceField(dish, "pendingDishReady", true);
            return dish;
        }

        private static int CountActiveSlips(RectTransform container)
        {
            if (container == null) return 0;
            int active = 0;
            for (int i = 0; i < container.childCount; i++)
            {
                if (container.GetChild(i).gameObject.activeSelf) active++;
            }
            return active;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void DestroyPreviousSingleton<T>(string staticFieldName = null) where T : MonoBehaviour
        {
            PropertyInfo prop = typeof(T).GetProperty("Instance", StaticMembers);
            T existing = prop != null ? prop.GetValue(null) as T : null;
            if (existing == null && !string.IsNullOrEmpty(staticFieldName))
            {
                FieldInfo field = typeof(T).GetField(staticFieldName, StaticMembers);
                existing = field != null ? field.GetValue(null) as T : null;
            }
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            if (prop != null && prop.CanWrite) prop.SetValue(null, null);
            if (!string.IsNullOrEmpty(staticFieldName))
            {
                FieldInfo field = typeof(T).GetField(staticFieldName, StaticMembers);
                if (field != null) field.SetValue(null, null);
            }
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target?.GetType().GetField(fieldName, InstanceMembers);
            field?.SetValue(target, value);
        }

        private static void SetStaticField<T>(string fieldName, object value)
        {
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            field?.SetValue(null, value);
        }

        private static void SetStaticProperty<T>(string propName, object value)
        {
            PropertyInfo prop = typeof(T).GetProperty(propName, StaticMembers);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target?.GetType().GetMethod(methodName, InstanceMembers);
            method?.Invoke(target, null);
        }

        private static object InvokeMethod(object target, string methodName, object[] args)
        {
            MethodInfo method = target?.GetType().GetMethod(methodName, InstanceMembers);
            Assert.IsNotNull(method, $"Método {methodName} no encontrado en {target?.GetType().Name}.");
            return method.Invoke(target, args);
        }
    }
}
#endif
