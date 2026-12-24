using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Customers
{
    public enum PartyType
    {
        Pareja = 2,
        Familia = 3,
        GrupoAmigos = 4,
        Grupo5 = 5,
        Grupo6 = 6,
        Grupo7 = 7,
        Grupo8 = 8
    }

    /// <summary>
    /// Controlador de Grupo de Clientes / Reservas por Mesas Completas (Customer Parties).
    /// Cumple los requisitos del GDD (Capítulo 21 y 52):
    /// - Los clientes llegan en grupos de 2 a 4 comensales.
    /// - Buscan y reservan mesas completas con suficientes sillas contiguas.
    /// - Comen y disfrutan juntos, pagando la cuenta consolidada con bonificación de propina grupal (+25%).
    /// </summary>
    public class CustomerPartyController : MonoBehaviour
    {
        public const int MinPartySize = 2;
        public const int MaxPartySize = 8;

        [Header("Party Settings")]
        public string partyName = "Mesa Familiar";
        public PartyType partyType = PartyType.Pareja;
        public List<CustomerController> members = new List<CustomerController>();

        [Header("Table Reservation")]
        public Table targetTable;
        public List<Chair> assignedChairs = new List<Chair>();

        [Header("Party State")]
        public bool isSeated = false;
        public RecipeSO partyCoordinatedDish;
        public int dishesServedCount = 0;
        public bool hasFinishedEating = false;
        private bool isDisbanding;
        private Coroutine partyLifecycleRoutine;
        private readonly HashSet<CustomerController> servedMembers = new HashSet<CustomerController>();
        private readonly HashSet<CustomerController> seatedMembers = new HashSet<CustomerController>();
        private readonly Dictionary<CustomerController, string> memberSessions = new Dictionary<CustomerController, string>();
        private readonly HashSet<string> completedSessions = new HashSet<string>();
        private readonly HashSet<string> eatenSessions = new HashSet<string>();

        internal bool IsOriginalMember(CustomerController member)
        {
            if (member == null || !members.Contains(member)) return false;
            // Los grupos ensamblados directamente pueden carecer de vínculo inverso.
            if (member.partyController != this && (PartySessionId != null || member.partyController != null))
                return false;
            return memberSessions.TryGetValue(member, out string session)
                ? member.CustomerSessionId == session
                : PartySessionId == null;
        }

        internal void ReturnMemberToPool(CustomerController member)
        {
            if (!IsOriginalMember(member)) return;
            NotifyMemberFinishedEating(member, member.HadEatenMeal);
            // Mantener el índice de silla sin exponer la nueva visita a pedidos ni afinidad.
            int index = members.IndexOf(member);
            if (index >= 0) members[index] = null;
        }

        /// <summary>Identidad efímera de esta partida; nunca un nombre de persona.</summary>
        public string PartySessionId { get; private set; }

        public int PartySize => members.Count;

        public bool IsMemberSeated(CustomerController member)
        {
            return IsOriginalMember(member) && seatedMembers.Contains(member);
        }

        /// <summary>
        /// Llamar desde CustomerController cuando el miembro llegó físicamente a
        /// su silla. isSeated sólo se vuelve true cuando están todos sentados.
        /// QC-06 (review fix 7): el bono de afinidad por sentarse se aplica una sola vez,
        /// en la transición a "grupo completamente sentado", a TODAS las parejas del grupo.
        /// </summary>
        public void NotifyMemberSeated(CustomerController member)
        {
            if (!IsOriginalMember(member)) return;
            seatedMembers.Add(member);
            bool wasSeated = isSeated;
            if (seatedMembers.Count >= members.Count) isSeated = true;

            // Solo en la transición a totalmente sentado (una vez). Sin duplicar bono.
            if (!wasSeated && isSeated)
                VillaDelChef.Save.CharacterAffinityService.Instance?.OnPartyFullySeated(this);
        }

        public void Setup(PartyType type, List<CustomerController> partyMembers)
        {
            partyType = type;
            members = new List<CustomerController>(partyMembers);
            partyName = $"{type} ({members.Count} comensales)";
            isSeated = false;
            dishesServedCount = 0;
            hasFinishedEating = false;
            isDisbanding = false;
            servedMembers.Clear();
            seatedMembers.Clear();
            memberSessions.Clear();
            completedSessions.Clear();
            eatenSessions.Clear();
            PartySessionId = Guid.NewGuid().ToString("N");

            foreach (var m in members)
            {
                if (m != null)
                {
                    m.transform.SetParent(transform, true);
                    m.isPartyMember = true;
                    m.partyController = this;
                    m.EnsureCustomerSessionId();
                    memberSessions[m] = m.CustomerSessionId;
                }
            }

            InitializePartyAffinity();

            V8PartyConversationBridge.Attach(this);
            if (partyLifecycleRoutine != null) StopCoroutine(partyLifecycleRoutine);
            partyLifecycleRoutine = StartCoroutine(PartyLifecycleRoutine());
        }

        private void InitializePartyAffinity()
        {
            var affinity = VillaDelChef.Save.CharacterAffinityService.Instance;
            if (affinity == null || members == null) return;

            for (int i = 0; i < members.Count; i++)
            {
                var mA = members[i];
                if (mA == null || mA.characterAppearance == null) continue;

                for (int j = i + 1; j < members.Count; j++)
                {
                    var mB = members[j];
                    if (mB == null || mB.characterAppearance == null) continue;

                    if (!affinity.HasAffinity(mA.characterAppearance.characterID, mB.characterAppearance.characterID))
                    {
                        affinity.ComputeBaseAffinity(
                            mA.characterAppearance, mA.customerData,
                            mB.characterAppearance, mB.customerData,
                            store: true);
                    }
                }
            }
        }

        private IEnumerator PartyLifecycleRoutine()
        {
            yield return new WaitForSeconds(0.2f);

            // 1. Buscar mesa completa para todo el grupo
            Table eligibleTable = FindTableForParty();
            if (eligibleTable == null)
            {
                Debug.Log($"[CustomerParty] No hay mesa con {PartySize} sillas disponibles para {partyName}. Esperando...");
                yield return new WaitForSeconds(4f);
                eligibleTable = FindTableForParty();
            }

            if (isDisbanding || hasFinishedEating) yield break;

            if (eligibleTable == null)
            {
                Debug.Log($"[CustomerParty] {partyName} no encontró mesa completa y se retira.");
                DisbandPartyAndLeave();
                yield break;
            }

            if (completedSessions.Count > 0 || members.Exists(m => !IsOriginalMember(m)))
            {
                DisbandPartyAndLeave();
                yield break;
            }

            // 2. Reservar la mesa y asignar sillas individuales
            targetTable = eligibleTable;
            assignedChairs = targetTable.ReserveForParty(this, PartySize);

            if (assignedChairs.Count < PartySize)
            {
                targetTable.CancelPartyReservation(this);
                DisbandPartyAndLeave();
                yield break;
            }

            // 3. Dirigir a cada miembro a su silla asignada
            for (int i = 0; i < members.Count; i++)
            {
                if (members[i] != null && i < assignedChairs.Count)
                {
                    members[i].AssignPartySeat(targetTable, assignedChairs[i]);
                }
            }
        }

        public Table FindTableForParty()
        {
            return FindBestTableForParty(PartySize);
        }

        /// <summary>
        /// Elige la mesa libre compatible más pequeña: la de menor Capacity que pueda
        /// acomodar a todo el grupo. Si ninguna mesa tiene capacidad suficiente (por
        /// ejemplo un grupo de 6 sin mesa larga disponible), devuelve null para que
        /// el grupo espere en lugar de sentarse en una mesa demasiado pequeña.
        /// </summary>
        public static Table FindBestTableForParty(int partySize)
        {
            if (partySize < 1 || BuildManager.Instance == null) return null;

            Table bestTable = null;
            int bestCapacity = int.MaxValue;

            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table candidate = obj as Table;
                if (candidate == null || !candidate.CanAccommodateParty(partySize)) continue;

                int capacity = candidate.Capacity;
                if (bestTable == null || capacity < bestCapacity)
                {
                    bestTable = candidate;
                    bestCapacity = capacity;
                }
            }

            return bestTable;
        }

        /// <summary>Alguien más del grupo ya recibió su plato y todavía está comiendo o pagando.</summary>
        internal bool AnyoneElseBeingServed(CustomerController member)
        {
            if (isDisbanding || hasFinishedEating) return false;
            foreach (var other in members)
                if (other != member && IsOriginalMember(other) &&
                    (other.currentState == CustomerState.Eating || other.currentState == CustomerState.Paying)) return true;
            return false;
        }

        /// <summary>Nadie del grupo sigue comiendo o esperando su plato: ya pueden pedir la cuenta juntos.</summary>
        internal bool EveryoneAskedForBill()
        {
            foreach (var other in members)
                if (IsOriginalMember(other) && other.currentState != CustomerState.Leaving &&
                    other.Bill == CustomerController.BillStage.None) return false;
            return true;
        }

        internal List<CustomerController> MembersWaitingForBill() =>
            members.FindAll(m => IsOriginalMember(m) && m.Bill == CustomerController.BillStage.Waiting);

        public void NotifyMemberServed(CustomerController member = null)
        {
            if (member != null)
            {
                if (!IsOriginalMember(member) || !servedMembers.Add(member)) return;
                dishesServedCount = servedMembers.Count;
            }
            else
            {
                dishesServedCount = Mathf.Min(PartySize, dishesServedCount + 1);
            }
            if (dishesServedCount >= PartySize)
            {
                // Todos los miembros del grupo recibieron su comida
                if (targetTable != null)
                {
                    targetTable.tableState = TableState.Eating;
                }
            }
        }

        public void NotifyMemberFinishedEating(CustomerController member = null, bool hadEaten = true)
        {
            if (hasFinishedEating || isDisbanding) return;
            if (member != null)
            {
                if (!IsOriginalMember(member)) return;
                member.EnsureCustomerSessionId();
                memberSessions[member] = member.CustomerSessionId;
                completedSessions.Add(member.CustomerSessionId);
                if (hadEaten && eatenSessions.Add(member.CustomerSessionId))
                    VillaDelChef.Save.CharacterAffinityService.Instance?.OnMemberFinishedEating(member);
            }

            foreach (var m in members)
            {
                if (IsOriginalMember(m) && !completedSessions.Contains(m.CustomerSessionId) &&
                    m.currentState != CustomerState.Leaving) return;
            }

            hasFinishedEating = true;
            if (partyLifecycleRoutine != null) { StopCoroutine(partyLifecycleRoutine); partyLifecycleRoutine = null; }
            ReleaseReservation();
            DetachDepartingMembers();
            if (Application.isPlaying) Destroy(gameObject, 3f);
        }

        private void ReleaseReservation()
        {
            if (targetTable == null || targetTable.currentParty != this) return;
            bool needsCleanup = dishesServedCount > 0 || eatenSessions.Count > 0 ||
                targetTable.servedDish != null || targetTable.placedDishes.Exists(d => d != null) ||
                targetTable.surfaceSlots.Exists(slot => slot != null && slot.IsOccupied);
            targetTable.CancelPartyReservation(this);
            if (needsCleanup && !targetTable.needsCleaning && targetTable.tableState != TableState.Cleaning)
                targetTable.MarkDirty();
        }

        private void DetachDepartingMembers()
        {
            // Al salir de PlayMode la jerarquía se destruye: reparentar aquí
            // dispara la aserción de Unity ('t.GetParent() == nullptr').
            if (RuntimeLifecycle.IsQuitting) return;

            // Cada cliente debe alcanzar la salida y publicar su propia despedida.
            foreach (var member in members)
                if (IsOriginalMember(member) && member.transform.parent == transform)
                    member.transform.SetParent(null, true);
        }

        public void DisbandPartyAndLeave()
        {
            if (isDisbanding) return;
            isDisbanding = true;
            if (partyLifecycleRoutine != null) { StopCoroutine(partyLifecycleRoutine); partyLifecycleRoutine = null; }
            DetachDepartingMembers();

            ReleaseReservation();
            targetTable = null;
            partyCoordinatedDish = null;
            assignedChairs.Clear();

            foreach (var m in members)
            {
                if (IsOriginalMember(m) && m.partyController == this && m.currentState != CustomerState.Leaving)
                {
                    m.LeaveRestaurant();
                }
            }

            if (Application.isPlaying) Destroy(gameObject, 5f);
        }
    }
}
