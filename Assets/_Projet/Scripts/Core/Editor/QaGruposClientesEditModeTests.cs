#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA del ciclo de grupos de comensales (L4_12 / QA_GRUPOS_CLIENTES):
    /// asientos suficientes, tope de clientes en niveles 1-2, disolución al
    /// agotarse la paciencia, pago único por integrante, liberación y limpieza
    /// de la mesa y limpieza de burbujas/referencias al devolver el cliente al pool.
    /// </summary>
    [Category("VDC_QA_GRUPOS_CLIENTES")]
    public sealed class QaGruposClientesEditModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags StaticAny = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<Action> staticRestores = new List<Action>();
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            V8ConversationCoordinator coordinator = V8ConversationCoordinator.GetExistingInstance();
            if (coordinator != null) coordinator.ClearTemporary();
            if (V8ConversationBubbleUI.Instance != null)
                UnityEngine.Object.DestroyImmediate(V8ConversationBubbleUI.Instance.gameObject);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = staticRestores.Count - 1; i >= 0; i--) staticRestores[i]();
            staticRestores.Clear();

            Time.timeScale = previousTimeScale;
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        /// <summary>
        /// Fija una propiedad estática (Instance) y agenda su restauración exacta
        /// al terminar la prueba para no contaminar otras suites.
        /// </summary>
        private void SetStaticInstance(Type type, string propertyName, UnityEngine.Object value)
        {
            PropertyInfo property = type.GetProperty(propertyName, StaticAny);
            Assert.IsNotNull(property, $"{type.Name}.{propertyName} no encontrado");
            object previous = property.GetValue(null);
            property.SetValue(null, value);
            staticRestores.Add(() =>
            {
                object restore = previous;
                if (previous is UnityEngine.Object previousUnity && previousUnity == null) restore = null;
                property.SetValue(null, restore);
            });
        }

        private Table CreateTable(int capacity, int chairCount)
        {
            Table table = Track(new GameObject($"QA_Grupos_Table_{capacity}_{chairCount}_{createdObjects.Count}"))
                .AddComponent<Table>();
            FurnitureSO furniture = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = $"qa_grupos_table_{capacity}";
            if (capacity <= 2)
            {
                furniture.sizeX = 1;
                furniture.sizeY = 1;
            }
            else if (capacity <= 4)
            {
                furniture.sizeX = 2;
                furniture.sizeY = 2;
            }
            else if (capacity <= 6)
            {
                furniture.sizeX = 3;
                furniture.sizeY = 2;
            }
            else
            {
                furniture.sizeX = 4;
                furniture.sizeY = 2;
            }
            furniture.maxDinersCapacity = capacity;
            table.furnitureData = furniture;

            for (int i = 0; i < chairCount; i++)
            {
                Chair chair = Track(new GameObject($"QA_Grupos_Chair_{capacity}_{i}_{createdObjects.Count}"))
                    .AddComponent<Chair>();
                chair.attachedTable = table;
                table.chairs.Add(chair);
            }
            return table;
        }

        private CustomerController CreateCustomer(string label)
        {
            CustomerController customer = Track(new GameObject($"QA_Grupos_{label}_{createdObjects.Count}"))
                .AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            return customer;
        }

        private CustomerPartyController CreateParty(int size)
        {
            CustomerPartyController party = Track(new GameObject($"QA_Grupos_Party_{size}_{createdObjects.Count}"))
                .AddComponent<CustomerPartyController>();
            for (int i = 0; i < size; i++)
            {
                CustomerController member = CreateCustomer($"Member{size}_{i}");
                member.partyController = party;
                member.isPartyMember = true;
                party.members.Add(member);
            }
            return party;
        }

        // ------------------------------------------------------------------
        // 1) El grupo nunca se sienta en una mesa con menos sillas que integrantes
        // ------------------------------------------------------------------

        [Test]
        public void Grupo_ConMenosSillasQueIntegrantes_NoReservaMesa()
        {
            Table table = CreateTable(4, 1);
            CustomerPartyController party = CreateParty(2);

            List<Chair> reserved = table.ReserveForParty(party, 2);

            Assert.AreEqual(0, reserved.Count, "Con una sola silla no debe reservarse nada.");
            Assert.IsNull(table.currentParty);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.chairs[0].isOccupied);
        }

        [Test]
        public void BusquedaDeMesa_DescartaMesasSinSillasSuficientes()
        {
            BuildManager build = Track(new GameObject("QA_Grupos_Build")).AddComponent<BuildManager>();
            SetStaticInstance(typeof(BuildManager), "Instance", build);
            Table twoSeats = CreateTable(2, 2);
            Table fourSeats = CreateTable(4, 4);
            build.activeFurniture.Add(twoSeats);
            build.activeFurniture.Add(fourSeats);

            Assert.AreSame(twoSeats, CustomerPartyController.FindBestTableForParty(2));
            Assert.AreSame(fourSeats, CustomerPartyController.FindBestTableForParty(3));
            Assert.IsNull(CustomerPartyController.FindBestTableForParty(5),
                "Sin mesa de 5+ sillas el grupo no debe conformarse con una mesa menor.");
        }

        // ------------------------------------------------------------------
        // 2) Niveles 1 y 2: máximo 2 clientes, sin grupos mayores
        // ------------------------------------------------------------------

        [Test]
        public void Niveles1y2_SoloAdmitenDosClientes_YNoGruposMayores()
        {
            Table table = CreateTable(4, 4);
            BuildManager build = Track(new GameObject("QA_Grupos_BuildNivel")).AddComponent<BuildManager>();
            SetStaticInstance(typeof(BuildManager), "Instance", build);
            build.activeFurniture.Add(table);

            RestaurantOperatingManager operating =
                Track(new GameObject("QA_Grupos_Operating")).AddComponent<RestaurantOperatingManager>();
            SetStaticInstance(typeof(RestaurantOperatingManager), "Instance", operating);
            FieldInfo isOpenField = typeof(RestaurantOperatingManager).GetField("isOpen", PrivateInstance);
            Assert.IsNotNull(isOpenField, "RestaurantOperatingManager.isOpen no encontrado");
            isOpenField.SetValue(operating, true);

            ProgressionManager progression =
                Track(new GameObject("QA_Grupos_Progression")).AddComponent<ProgressionManager>();
            SetStaticInstance(typeof(ProgressionManager), "Instance", progression);
            FieldInfo levelField = typeof(ProgressionManager).GetField("currentLevel", PrivateInstance);
            Assert.IsNotNull(levelField, "ProgressionManager.currentLevel no encontrado");

            CustomerManager manager = Track(new GameObject("QA_Grupos_CustomerManager")).AddComponent<CustomerManager>();
            manager.maxSimultaneousCustomers = 5;

            MethodInfo canAdmit = typeof(CustomerManager).GetMethod("CanAdmitCustomers", PrivateInstance);
            Assert.IsNotNull(canAdmit, "CustomerManager.CanAdmitCustomers no encontrado");

            levelField.SetValue(progression, 1);
            Assert.IsTrue((bool)canAdmit.Invoke(manager, new object[] { 2 }),
                "Nivel 1 con 0 activos debe admitir un grupo de 2.");
            Assert.IsFalse((bool)canAdmit.Invoke(manager, new object[] { 3 }),
                "Nivel 1 nunca debe admitir un grupo de 3.");

            levelField.SetValue(progression, 2);
            Assert.IsFalse((bool)canAdmit.Invoke(manager, new object[] { 3 }),
                "Nivel 2 tampoco debe admitir un grupo de 3.");

            manager.activeCustomers.Add(CreateCustomer("ActivoNivel2"));
            Assert.IsFalse((bool)canAdmit.Invoke(manager, new object[] { 2 }),
                "Con 1 activo en nivel 2 no cabe un grupo de 2.");
            Assert.IsTrue((bool)canAdmit.Invoke(manager, new object[] { 1 }),
                "Con 1 activo en nivel 2 todavía cabe un cliente individual.");

            levelField.SetValue(progression, 3);
            Assert.IsTrue((bool)canAdmit.Invoke(manager, new object[] { 3 }),
                "Desde nivel 3 el grupo de 3 debe admitirse si hay mesa compatible.");
        }

        // ------------------------------------------------------------------
        // 3) Si un integrante se va por paciencia, el resto no queda sentado
        //    para siempre ni la mesa reservada.
        // ------------------------------------------------------------------

        [Test]
        public void MiembroSinPaciencia_DisuelveGrupo_YLiberaMesa()
        {
            Table table = CreateTable(4, 4);
            CustomerPartyController party = CreateParty(2);
            party.Setup(PartyType.Pareja, new List<CustomerController>(party.members));
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);
            Assert.AreEqual(2, party.assignedChairs.Count, "La mesa de 4 sillas debe reservar 2.");
            Assert.AreSame(party, table.currentParty);

            CustomerController impatient = party.members[0];
            for (int i = 0; i < party.members.Count; i++)
            {
                CustomerController member = party.members[i];
                member.assignedTable = table;
                member.assignedChair = party.assignedChairs[i];
                member.currentState = CustomerState.WaitingForFood;
                member.currentPatience = 0f;
                member.maxPatience = 30f;
            }

            MethodInfo waitRoutine = typeof(CustomerController).GetMethod("WaitEatPayAndLeave", PrivateInstance);
            Assert.IsNotNull(waitRoutine, "CustomerController.WaitEatPayAndLeave no encontrado");
            IEnumerator routine = (IEnumerator)waitRoutine.Invoke(impatient, new object[] { true });
            Assert.IsNotNull(routine);
            Assert.IsFalse(routine.MoveNext(), "La espera debe terminar al detectar la paciencia agotada.");

            Assert.IsNull(table.currentParty, "La mesa no debe quedar reservada por el grupo disuelto.");
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsTrue(table.chairs.TrueForAll(chair => chair == null || !chair.isOccupied),
                "Todas las sillas deben liberarse al disolverse el grupo.");
            Assert.IsNull(party.targetTable, "El grupo disuelto ya no debe retener la mesa.");
            foreach (CustomerController member in party.members)
            {
                Assert.IsNull(member.transform.parent,
                    "Cada integrante debe desprenderse del grupo para poder salir por su cuenta.");
            }
        }

        // ------------------------------------------------------------------
        // 4) Pago y propina una sola vez por integrante / grupo
        // ------------------------------------------------------------------

        [Test]
        public void Pago_SeComprometeUnaSolaVez_PorIntegrante()
        {
            CustomerController first = CreateCustomer("Pago_A");
            CustomerController second = CreateCustomer("Pago_B");
            MethodInfo tryBeginPayment = typeof(CustomerController).GetMethod("TryBeginPayment", PrivateInstance);
            Assert.IsNotNull(tryBeginPayment, "CustomerController.TryBeginPayment no encontrado");

            Assert.IsTrue((bool)tryBeginPayment.Invoke(first, null));
            Assert.IsFalse((bool)tryBeginPayment.Invoke(first, null),
                "El mismo integrante no puede cobrar dos veces.");
            Assert.IsTrue((bool)tryBeginPayment.Invoke(second, null),
                "Cada integrante conserva su propio cobro.");
            Assert.IsFalse((bool)tryBeginPayment.Invoke(second, null));

            first.OnSpawnFromPool();
            Assert.IsTrue((bool)tryBeginPayment.Invoke(first, null),
                "Una nueva visita desde el pool vuelve a habilitar el cobro una vez.");
        }

        // ------------------------------------------------------------------
        // 5) La mesa se libera y se puede limpiar al terminar el grupo
        // ------------------------------------------------------------------

        [Test]
        public void GrupoServido_AlTerminarTodos_MesaQuedaSuciaYLimpia()
        {
            Table table = CreateTable(4, 4);
            CustomerPartyController party = CreateParty(2);
            party.Setup(PartyType.Pareja, new List<CustomerController>(party.members));
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);

            party.NotifyMemberServed(party.members[0]);
            party.NotifyMemberServed(party.members[1]);
            Assert.AreEqual(2, party.dishesServedCount);

            party.NotifyMemberFinishedEating(party.members[0], true);
            Assert.IsFalse(party.hasFinishedEating, "Con un integrante pendiente la mesa sigue reservada.");
            Assert.AreSame(party, table.currentParty);

            party.NotifyMemberFinishedEating(party.members[1], true);
            Assert.IsTrue(party.hasFinishedEating);
            Assert.IsNull(table.currentParty);
            Assert.IsTrue(table.needsCleaning, "Tras el servicio la mesa debe quedar pendiente de limpieza.");
            Assert.AreEqual(TableState.Dirty, table.tableState);

            table.StartCleaning();
            table.FinishCleaning();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsFalse(table.isReserved);
            Assert.AreEqual(0, table.pendingDinerOrders.Count);
            Assert.IsTrue(table.chairs.TrueForAll(chair => chair == null || !chair.isOccupied));
        }

        // ------------------------------------------------------------------
        // 6) Sin burbujas ni referencias colgando al destruir/devolver el cliente
        // ------------------------------------------------------------------

        [Test]
        public void DevolverAlPool_QuitaBurbujaVinculosYSolicitudV8()
        {
            CustomerController customer = CreateCustomer("Pool");
            Table table = CreateTable(2, 2);
            Chair chair = table.chairs[0];
            chair.SetOccupied(true);
            CustomerPartyController party = CreateParty(2);

            customer.partyController = party;
            customer.isPartyMember = true;
            customer.assignedTable = table;
            customer.assignedChair = chair;
            customer.orderBubble.SetActive(true);

            V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
            Assert.IsNotNull(coordinator, "No se pudo crear el coordinador V8 de prueba.");
            coordinator.ClearTemporary();

            customer.currentState = CustomerState.DecidingOrder;
            var context = new V8DialogueContext
            {
                Topic = "solo_arrival",
                EventKey = "arrival",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "qa_grupos_pool_arrival"
            };
            bool requested = coordinator.TryRequestSolo("camilo", "solo_arrival", context, customer, 50,
                out _, null, isExplicitPlayerInteraction: false);
            if (!requested)
            {
                Assert.Ignore("El coordinador V8 no aceptó la solicitud en este entorno; no se puede demostrar la limpieza.");
            }
            Assert.IsTrue(coordinator.IsOwnerBusy(customer),
                "La solicitud V8 debe estar activa antes del retorno al pool.");

            customer.OnReturnToPool();

            Assert.IsFalse(coordinator.IsOwnerBusy(customer),
                "La solicitud V8 no debe sobrevivir al retorno al pool.");
            Assert.IsNull(customer.partyController);
            Assert.IsNull(customer.assignedTable, "El cliente no debe retener la mesa al volver al pool.");
            Assert.IsNull(customer.assignedChair, "El cliente no debe retener la silla al volver al pool.");
            Assert.IsFalse(chair.isOccupied, "La silla debe liberarse al volver al pool.");
            Assert.IsFalse(customer.orderBubble.activeSelf, "La burbuja debe ocultarse al volver al pool.");
        }

        // ------------------------------------------------------------------
        // 7) Reserva parcial: se toman solo sillas libres y nunca menos que
        //    los integrantes
        // ------------------------------------------------------------------

        [Test]
        public void ReservaConSillasParcialmenteOcupadas_SoloTomaLasLibres()
        {
            Table table = CreateTable(4, 4);
            table.chairs[0].SetOccupied(true);
            CustomerPartyController partyOfThree = CreateParty(3);

            List<Chair> reserved = table.ReserveForParty(partyOfThree, 3);

            Assert.AreEqual(3, reserved.Count, "Con 3 sillas libres el trío debe reservar exactamente 3.");
            Assert.IsFalse(reserved.Contains(table.chairs[0]), "La silla ya ocupada no puede reasignarse.");
            Assert.IsTrue(table.chairs[0].isOccupied, "La silla previa del otro comensal debe seguir ocupada.");
            Assert.AreEqual(4, table.chairs.FindAll(chair => chair.isOccupied).Count,
                "La reserva no debe tocar asientos ajenos ni reservar de más.");

            Table secondTable = CreateTable(4, 4);
            secondTable.chairs[0].SetOccupied(true);
            CustomerPartyController partyOfFour = CreateParty(4);

            List<Chair> rejected = secondTable.ReserveForParty(partyOfFour, 4);

            Assert.AreEqual(0, rejected.Count, "Con solo 3 sillas libres un grupo de 4 no puede reservar.");
            Assert.IsNull(secondTable.currentParty);
            Assert.IsFalse(secondTable.isReserved);
            Assert.AreEqual(TableState.Available, secondTable.tableState);
        }

        // ------------------------------------------------------------------
        // 8) Disolución por paciencia después de haber servido: la mesa no
        //    queda reservada ni limpia por accidente
        // ------------------------------------------------------------------

        [Test]
        public void GrupoServido_DisueltoPorPaciencia_MesaQuedaSuciaYLimpia()
        {
            Table table = CreateTable(4, 4);
            CustomerPartyController party = CreateParty(2);
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);
            Assert.AreSame(party, table.currentParty);

            party.NotifyMemberServed(party.members[0]);
            Assert.AreEqual(1, party.dishesServedCount);

            // En EditMode las corrutinas de salida no avanzan: marcar a los miembros
            // como Leaving evita iniciar caminatas y concentra la prueba en la
            // liberación de la mesa (que es lo que se quiere blindar).
            foreach (CustomerController member in party.members)
            {
                member.currentState = CustomerState.Leaving;
            }

            party.DisbandPartyAndLeave();

            Assert.IsNull(table.currentParty, "La mesa no debe quedar reservada por el grupo disuelto.");
            Assert.IsFalse(table.isReserved);
            Assert.IsTrue(table.needsCleaning, "Si ya hubo servicio, la mesa debe quedar pendiente de limpieza.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsTrue(table.chairs.TrueForAll(chair => chair == null || !chair.isOccupied));
            Assert.IsNull(party.targetTable, "El grupo disuelto ya no debe retener la mesa.");

            table.StartCleaning();
            table.FinishCleaning();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
        }

        // ------------------------------------------------------------------
        // 9) Devolución al pool de un miembro: sin pedido ni silla colgando
        // ------------------------------------------------------------------

        [Test]
        public void DevolverAlPool_MiembroDeGrupo_RetiraPedidoYLiberaSilla()
        {
            Table table = CreateTable(2, 2);
            CustomerPartyController party = CreateParty(2);
            party.targetTable = table;
            party.assignedChairs = table.ReserveForParty(party, 2);
            CustomerController member = party.members[0];
            member.assignedTable = table;
            member.assignedChair = party.assignedChairs[0];

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "qa_grupos_recipe";
            recipe.recipeName = "Plato QA";
            table.RegisterDinerOrder(member, recipe);
            Assert.IsTrue(table.pendingDinerOrders.Exists(order => order.customer == member));

            member.OnReturnToPool();

            Assert.IsNull(member.partyController, "El miembro no debe conservar el controlador del grupo.");
            Assert.IsNull(member.assignedTable, "El miembro no debe conservar la mesa al volver al pool.");
            Assert.IsNull(member.assignedChair, "El miembro no debe conservar la silla al volver al pool.");
            Assert.IsFalse(party.assignedChairs[0].isOccupied, "La silla del miembro debe liberarse.");
            Assert.IsFalse(table.pendingDinerOrders.Exists(order => order.customer == member),
                "El pedido del miembro no debe quedar colgado en la mesa.");
            Assert.IsNull(party.members[0], "El grupo no debe retener la referencia del miembro devuelto al pool.");
        }
    }
}
#endif
