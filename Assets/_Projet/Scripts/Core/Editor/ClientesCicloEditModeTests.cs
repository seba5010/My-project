#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_CLIENTES_CICLO")]
    public sealed class ClientesCicloEditModeTests
    {
        private readonly Stack<System.Action> restore = new Stack<System.Action>();
        private readonly List<Object> tracked = new List<Object>();
        private GameObject root;

        private static readonly BindingFlags PrivateInstance =
            BindingFlags.Instance | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject(nameof(ClientesCicloEditModeTests));
            BindStatic<CustomerManager>(null);
            BindStatic<RestaurantOperatingManager>(null);
            BindStatic<BuildManager>(null);
            BindStatic<ProgressionManager>(null);
            BindStatic<MiracleManager>(null);
            BindStatic<WorldClockManager>(null);
        }

        [TearDown]
        public void TearDown()
        {
            CookingStation.allActiveStations.RemoveAll(s => s == null || s.transform.IsChildOf(root.transform));

            while (restore.Count > 0)
            {
                restore.Pop()?.Invoke();
            }

            for (int i = tracked.Count - 1; i >= 0; i--)
            {
                if (tracked[i] != null)
                {
                    Object.DestroyImmediate(tracked[i]);
                }
            }
            tracked.Clear();

            if (root != null)
            {
                Object.DestroyImmediate(root);
            }
        }

        private T CreateComponent<T>(bool active = true) where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.SetActive(active);
            go.transform.SetParent(root.transform, false);
            tracked.Add(go);
            return go.AddComponent<T>();
        }

        private T Track<T>(T obj) where T : Object
        {
            tracked.Add(obj);
            return obj;
        }

        private void BindStatic<T>(T value, string fieldName = "<Instance>k__BackingField")
        {
            var field = typeof(T).GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field, $"{typeof(T).Name}.{fieldName}");
            object previous = field.GetValue(null);
            restore.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private Table CreateTableWithChairs(int capacity, int chairCount)
        {
            Table table = CreateComponent<Table>();
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"qa_clientes_table_{capacity}";
            furniture.sizeX = capacity > 2 ? 2 : 1;
            furniture.sizeY = capacity > 2 ? 2 : 1;
            furniture.maxDinersCapacity = capacity;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                AttachChair(table, CreateComponent<Chair>());
            }
            return table;
        }

        internal static void AttachChair(Table table, Chair chair)
        {
            chair.attachedTable = table;
            table.chairs.Add(chair);
        }

        private CustomerSO CreateCustomerSO(string id = "normal")
        {
            CustomerSO so = Track(ScriptableObject.CreateInstance<CustomerSO>());
            so.customerID = id;
            so.customerTitle = id;
            so.basePatienceSeconds = 60f;
            return so;
        }

        private CharacterSO CreateEligibleFriend(string id)
        {
            CharacterSO friend = Track(ScriptableObject.CreateInstance<CharacterSO>());
            friend.characterID = id;
            friend.displayName = id;
            friend.canAppearAsCustomer = true;
            friend.normalAnimator = Track(new AnimatorOverrideController());
            return friend;
        }

        [Test]
        public void ClosedRestaurant_RejectsSingleAndPartyAdmission()
        {
            var build = CreateComponent<BuildManager>();
            BindStatic(build);
            Table table = CreateTableWithChairs(4, 4);
            build.activeFurniture.Add(table);

            var operating = CreateComponent<RestaurantOperatingManager>(false);
            BindStatic(operating);
            operating.CloseRestaurant();
            Assert.IsFalse(operating.IsOpen);

            var cm = CreateComponent<CustomerManager>(false);
            BindStatic(cm);
            cm.availableCustomerTypes.Add(CreateCustomerSO());
            cm.availableFriends.Add(CreateEligibleFriend("friend_closed_1"));
            cm.availableFriends.Add(CreateEligibleFriend("friend_closed_2"));

            Assert.IsNull(cm.CreateSingleCustomerInstance());
            Assert.IsFalse(cm.TrySpawnCustomerParty(2));
            Assert.AreEqual(0, cm.ActiveCustomerCount);
        }

        [Test]
        public void Level1_NeverExceedsTwoSimultaneousCustomers()
        {
            var build = CreateComponent<BuildManager>();
            BindStatic(build);
            Table table = CreateTableWithChairs(4, 4);
            build.activeFurniture.Add(table);

            var operating = CreateComponent<RestaurantOperatingManager>(false);
            BindStatic(operating);
            operating.OpenRestaurant();

            var cm = CreateComponent<CustomerManager>(false);
            BindStatic(cm);
            cm.maxSimultaneousCustomers = 5;

            var c1 = CreateComponent<CustomerController>();
            var c2 = CreateComponent<CustomerController>();
            cm.activeCustomers.Add(c1);

            Assert.IsFalse(cm.TrySpawnCustomerParty(2), "Con 1 activo en nivel 1, un grupo de 2 superaria el tope de 2.");

            cm.activeCustomers.Add(c2);
            Assert.IsNull(cm.CreateSingleCustomerInstance(), "Con 2 activos en nivel 1, no debe admitirse un 3er cliente.");
        }

        [Test]
        public void Patience_DoesNotDecayWhileEatingOrPaused()
        {
            var diner = CreateComponent<CustomerController>();
            diner.OnSpawnFromPool();
            diner.maxPatience = 60f;
            diner.currentPatience = 42f;

            diner.currentState = CustomerState.Eating;
            Assert.IsFalse(diner.AdvancePatience(5f));
            Assert.AreEqual(42f, diner.currentPatience, 0.001f);

            diner.currentState = CustomerState.Paying;
            Assert.IsFalse(diner.AdvancePatience(5f));
            Assert.AreEqual(42f, diner.currentPatience, 0.001f);

            diner.currentState = CustomerState.WaitingForFood;
            Assert.IsFalse(diner.AdvancePatience(0f), "En pausa (deltaTime == 0) la paciencia no debe bajar.");
            Assert.AreEqual(42f, diner.currentPatience, 0.001f);
        }

        [Test]
        public void Patience_Applies06FactorWhileKitchenWorksOrder()
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "qa_rec_completo";
            recipe.recipeName = "Completo";

            var diner = CreateComponent<CustomerController>();
            diner.OnSpawnFromPool();
            diner.orderedDish = recipe;
            diner.maxPatience = 60f;
            diner.currentPatience = 60f;
            diner.currentState = CustomerState.WaitingForFood;

            float phaseMult = DayPhaseSchedule.GetPatienceDecayMultiplier(DayPhaseSchedule.GetCurrentHour());

            // Sin cocina trabajando: factor 1.0
            Assert.IsFalse(diner.AdvancePatience(1f));
            float expectedIdle = 60f - (1f * phaseMult * 1f);
            Assert.AreEqual(expectedIdle, diner.currentPatience, 0.001f);

            // Con estacion cocinando el pedido: factor 0.6 tras refrescar ventana de 0.25s
            CookingStation station = CreateComponent<CookingStation>();
            station.currentRecipe = recipe;
            station.currentState = StationState.Cooking;
            if (!CookingStation.allActiveStations.Contains(station))
                CookingStation.allActiveStations.Add(station);

            // Avanzar 0.30s para expirar cache de 0.25s y luego 1.0s con factor 0.6
            diner.AdvancePatience(0.30f);
            float beforeKitchen = diner.currentPatience;
            diner.AdvancePatience(1f);
            float expectedWithKitchen = beforeKitchen - (1f * phaseMult * 0.6f);
            Assert.AreEqual(expectedWithKitchen, diner.currentPatience, 0.001f);
        }

        [Test]
        public void CancelCustomerReservation_DoesNotClearActivePartyTable()
        {
            Table table = CreateTableWithChairs(4, 4);
            CustomerPartyController party = CreateComponent<CustomerPartyController>();
            List<Chair> reserved = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, reserved.Count);
            Assert.AreEqual(TableState.Reserved, table.tableState);

            CustomerController unrelatedSolo = CreateComponent<CustomerController>();
            table.CancelCustomerReservation(unrelatedSolo);

            Assert.AreSame(party, table.currentParty);
            Assert.AreEqual(TableState.Reserved, table.tableState);
            Assert.IsTrue(table.isReserved);
            Assert.IsTrue(reserved[0].isOccupied);
            Assert.IsTrue(reserved[1].isOccupied);
        }

        [Test]
        public void PartySeatRoutine_WithNullChairAndValidTable_LeavesWithoutSitting()
        {
            Table table = CreateTableWithChairs(2, 2);
            var diner = CreateComponent<CustomerController>();
            diner.OnSpawnFromPool();
            diner.assignedTable = table;
            diner.isPartyMember = true;

            var routineMethod = typeof(CustomerController).GetMethod("PartySeatRoutine", PrivateInstance);
            Assert.NotNull(routineMethod);
            IEnumerator routine = (IEnumerator)routineMethod.Invoke(diner, new object[] { null });
            Assert.IsFalse(routine.MoveNext(), "Sin silla asignada debe abortar el asiento de grupo inmediatamente.");
            Assert.AreNotEqual(CustomerState.DecidingOrder, diner.currentState);
        }

        [Test]
        public void OccupiedChairsTable_IsNotReturnedAsAvailableForSoloOrParty()
        {
            var build = CreateComponent<BuildManager>();
            BindStatic(build);
            Table table = CreateTableWithChairs(2, 2);
            table.chairs[0].SetOccupied(true);
            table.chairs[1].SetOccupied(true);
            build.activeFurniture.Add(table);

            Assert.IsFalse(table.HasAvailableChair());
            Assert.IsNull(table.GetFirstAvailableChair());
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(1));
        }
    }
}
#endif
