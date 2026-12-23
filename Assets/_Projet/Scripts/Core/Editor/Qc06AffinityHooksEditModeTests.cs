#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_L4_12_QC06")]
    public sealed class Qc06AffinityHooksEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private CharacterAffinityService previousAffinityInstance;

        [SetUp]
        public void SetUp()
        {
            previousAffinityInstance = CharacterAffinityService.Instance;
            SetStaticPropertyBacking(typeof(CharacterAffinityService), "Instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticPropertyBacking(typeof(CharacterAffinityService), "Instance", previousAffinityInstance);
        }

        [Test]
        public void QC06_NotifyMemberSeated_CallsAffinityService_WhenPartyBecomesFullySeated()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("ana", "bob");

            party.NotifyMemberSeated(a);
            Assert.AreEqual(0, affinity.GetAffinity("ana", "bob"),
                "El primer asiento no debe aplicar impulso porque la partida aún no está completamente sentada (según guard del servicio).");

            party.NotifyMemberSeated(b);

            Assert.IsTrue(party.isSeated, "La partida debe quedar sentada cuando todos los miembros se sientan.");
            Assert.AreEqual(1, affinity.GetAffinity("ana", "bob"),
                "Al sentarse el último miembro, el hook debe conectar con CharacterAffinityService.OnPartyFullySeated (+1) para todas las parejas.");
        }

        [Test]
        public void QC06_NotifyMemberFinishedEating_CallsAffinityService_PerMember()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("carla", "diego");
            party.isSeated = true;

            // Ambos deben haber comido para que sume afinidad de "comer juntos".
            a.HadEatenMeal = true;
            b.HadEatenMeal = true;

            party.NotifyMemberFinishedEating(a, true);
            Assert.AreEqual(2, affinity.GetAffinity("carla", "diego"),
                "Al terminar de comer un miembro, el hook debe conectar con CharacterAffinityService.OnMemberFinishedEating (+2) solo si ambos comieron.");

            // Llamada duplicada del mismo miembro no debe duplicar el efecto.
            party.NotifyMemberFinishedEating(a, true);
            Assert.AreEqual(2, affinity.GetAffinity("carla", "diego"),
                "Una notificación duplicada del mismo miembro no debe volver a aplicar el impulso de afinidad.");
        }

        [Test]
        public void QC06_InitializePartyAffinity_ComputesBaseAffinity_WhenRelationMissing()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("elena", "felipe");

            // Sin datos previos, la afinidad base debe calcularse y almacenarse.
            // El valor esperado se obtiene de la misma fórmula con los mismos argumentos (no hardcodeado).
            int expectedBaseAffinity = affinity.ComputeBaseAffinity(
                a.characterAppearance, a.customerData,
                b.characterAppearance, b.customerData,
                store: false);

            InvokePrivateMethod(party, "InitializePartyAffinity");

            Assert.IsTrue(affinity.HasAffinity("elena", "felipe"),
                "La inicialización de la partida debe crear la relación base cuando no existe.");
            Assert.AreEqual(expectedBaseAffinity, affinity.GetAffinity("elena", "felipe"),
                "La afinidad base almacenada debe coincidir con ComputeBaseAffinity para los mismos personajes/clientes (sin relación previa).");
        }

        [Test]
        public void QC06_InitializePartyAffinity_DoesNotOverwriteExistingAffinity()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("gema", "hugo");

            affinity.SetAffinity("gema", "hugo", 42);

            InvokePrivateMethod(party, "InitializePartyAffinity");

            Assert.AreEqual(42, affinity.GetAffinity("gema", "hugo"),
                "La inicialización no debe sobrescribir una afinidad ya existente.");
        }

        [Test]
        public void QC06_SeatedAffinityBonus_AppliesToAllPairsOnce_WhenGroupBecomesFullySeated()
        {
            CharacterAffinityService affinity = CreateAffinityService();

            var partyGo = Track(new GameObject("QC06_PartyTrio"));
            partyGo.SetActive(false);
            CustomerPartyController party = partyGo.AddComponent<CustomerPartyController>();

            CustomerController a = CreateCustomer("QC06_A", "ana");
            CustomerController b = CreateCustomer("QC06_B", "bob");
            CustomerController c = CreateCustomer("QC06_C", "carla");
            party.members = new List<CustomerController> { a, b, c };
            a.partyController = party;
            b.partyController = party;
            c.partyController = party;
            a.isPartyMember = true;
            b.isPartyMember = true;
            c.isPartyMember = true;

            party.NotifyMemberSeated(a);
            party.NotifyMemberSeated(b);

            Assert.IsFalse(party.isSeated, "Con 2 de 3 sentados la partida no debe estar completamente sentada.");
            Assert.AreEqual(0, affinity.GetAffinity("ana", "bob"), "No debe aplicarse bono antes de que el grupo esté completo.");
            Assert.AreEqual(0, affinity.GetAffinity("ana", "carla"), "No debe aplicarse bono antes de que el grupo esté completo.");
            Assert.AreEqual(0, affinity.GetAffinity("bob", "carla"), "No debe aplicarse bono antes de que el grupo esté completo.");

            party.NotifyMemberSeated(c);

            Assert.IsTrue(party.isSeated, "La partida debe quedar sentada cuando el último miembro se sienta.");
            Assert.AreEqual(1, affinity.GetAffinity("ana", "bob"), "La pareja A-B debe recibir bono al quedar el grupo completo (sin depender del orden).");
            Assert.AreEqual(1, affinity.GetAffinity("ana", "carla"), "La pareja A-C debe recibir bono al quedar el grupo completo.");
            Assert.AreEqual(1, affinity.GetAffinity("bob", "carla"), "La pareja B-C debe recibir bono al quedar el grupo completo.");

            party.NotifyMemberSeated(c);
            Assert.AreEqual(1, affinity.GetAffinity("ana", "bob"), "El bono de sentarse no debe duplicarse.");
            Assert.AreEqual(1, affinity.GetAffinity("ana", "carla"), "El bono de sentarse no debe duplicarse.");
            Assert.AreEqual(1, affinity.GetAffinity("bob", "carla"), "El bono de sentarse no debe duplicarse.");
        }

        [Test]
        public void QC06_DisbandWithoutEating_DoesNotGrantFinishedEatingAffinity()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("ines", "juan");

            party.NotifyMemberSeated(a);
            party.NotifyMemberSeated(b);

            int affinityAfterSeated = affinity.GetAffinity("ines", "juan");
            Assert.AreEqual(1, affinityAfterSeated, "Precondición: sentarse juntos da +1 una vez.");

            a.currentState = CustomerState.Leaving;
            b.currentState = CustomerState.Leaving;
            party.DisbandPartyAndLeave();

            Assert.AreEqual(affinityAfterSeated, affinity.GetAffinity("ines", "juan"),
                "Si el grupo se disuelve sin que los miembros hayan comido, no debe sumarse afinidad de 'comer juntos'.");
        }

        [Test]
        public void QC06_MemberLeavesWithoutRecipe_ReleasesPartyTableReservation()
        {
            CharacterAffinityService affinity = CreateAffinityService();
            (CustomerPartyController party, CustomerController a, CustomerController b) = CreateTwoMemberParty("laura", "mario");

            Table table = Track(new GameObject("QC06_Table").AddComponent<Table>());
            table.isReserved = true;
            table.currentParty = party;
            table.tableState = TableState.Reserved;
            party.targetTable = table;

            // Simula salida por receta nula: sin orden/plato, no comieron y quedan en Leaving.
            a.orderedDish = null;
            b.orderedDish = null;
            a.HadEatenMeal = false;
            b.HadEatenMeal = false;
            a.currentState = CustomerState.Leaving;
            b.currentState = CustomerState.Leaving;

            party.NotifyMemberFinishedEating(a, false);
            party.NotifyMemberFinishedEating(b, false);

            Assert.IsNull(table.currentParty, "La mesa no debe quedar reservada por un grupo cuyos miembros se fueron sin receta.");
            Assert.IsFalse(table.isReserved, "La reserva de mesa debe liberarse cuando todo el grupo se va sin comer.");
            Assert.IsTrue(party.hasFinishedEating, "El grupo debe quedar resuelto al irse todos sus miembros.");
            Assert.AreEqual(0, affinity.GetAffinity("laura", "mario"),
                "Salir sin comer/sin receta no debe sumar afinidad de 'comer juntos'.");
        }

        [Test]
        public void QC06_PartialService_OnlyBothEatenPairsGainAffinity()
        {
            CharacterAffinityService affinity = CreateAffinityService();

            GameObject partyGo = Track(new GameObject("QC06_PartyTrioPartial"));
            partyGo.SetActive(false);
            CustomerPartyController party = partyGo.AddComponent<CustomerPartyController>();

            CustomerController a = CreateCustomer("QC06_A", "ana");
            CustomerController b = CreateCustomer("QC06_B", "bob");
            CustomerController c = CreateCustomer("QC06_C", "carla");
            party.members = new List<CustomerController> { a, b, c };
            a.partyController = party;
            b.partyController = party;
            c.partyController = party;
            a.isPartyMember = true;
            b.isPartyMember = true;
            c.isPartyMember = true;
            party.isSeated = true;

            // Solo A comió; B y C se van sin plato.
            a.HadEatenMeal = true;
            b.HadEatenMeal = false;
            c.HadEatenMeal = false;
            a.currentState = CustomerState.Paying;
            b.currentState = CustomerState.Leaving;
            c.currentState = CustomerState.Leaving;

            party.NotifyMemberFinishedEating(a, true);
            party.NotifyMemberFinishedEating(b, false);
            party.NotifyMemberFinishedEating(c, false);

            Assert.AreEqual(0, affinity.GetAffinity("bob", "carla"),
                "B-C sin plato no debe sumar afinidad de 'comer juntos'.");
            Assert.AreEqual(0, affinity.GetAffinity("ana", "bob"),
                "No debe sumarse afinidad de comer juntos si B no comió.");
            Assert.AreEqual(0, affinity.GetAffinity("ana", "carla"),
                "No debe sumarse afinidad de comer juntos si C no comió.");
        }

        private CharacterAffinityService CreateAffinityService()
        {
            var go = Track(new GameObject("QC06_AffinityService"));
            go.SetActive(false);
            var service = go.AddComponent<CharacterAffinityService>();
            SetStaticPropertyBacking(typeof(CharacterAffinityService), "Instance", service);
            return service;
        }

        private (CustomerPartyController party, CustomerController a, CustomerController b) CreateTwoMemberParty(string idA, string idB)
        {
            var partyGo = Track(new GameObject("QC06_Party"));
            partyGo.SetActive(false);
            var party = partyGo.AddComponent<CustomerPartyController>();

            CustomerController a = CreateCustomer("QC06_A", idA);
            CustomerController b = CreateCustomer("QC06_B", idB);

            party.members = new List<CustomerController> { a, b };
            a.partyController = party;
            b.partyController = party;
            a.isPartyMember = true;
            b.isPartyMember = true;

            return (party, a, b);
        }

        private CustomerController CreateCustomer(string name, string characterId)
        {
            var go = Track(new GameObject(name));
            go.SetActive(false);
            var customer = go.AddComponent<CustomerController>();
            customer.OnSpawnFromPool();

            var character = ScriptableObject.CreateInstance<CharacterSO>();
            character.characterID = characterId;
            character.displayName = characterId;
            Track(character);

            customer.characterAppearance = character;
            return customer;
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            var m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"Método de ciclo de vida '{method}' no encontrado en {mb.GetType().Name}");
            m.Invoke(mb, null);
        }

        private static void InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método privado '{methodName}' no encontrado en {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }

            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
