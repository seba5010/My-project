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
        private readonly HashSet<CustomerController> servedMembers = new HashSet<CustomerController>();
        private readonly HashSet<CustomerController> seatedMembers = new HashSet<CustomerController>();

        /// <summary>Identidad efímera de esta partida; nunca un nombre de persona.</summary>
        public string PartySessionId { get; private set; }

        public int PartySize => members.Count;

        public bool IsMemberSeated(CustomerController member)
        {
            return member != null && seatedMembers.Contains(member);
        }

        /// <summary>
        /// Llamar desde CustomerController cuando el miembro llegó físicamente a
        /// su silla. isSeated sólo se vuelve true cuando están todos sentados.
        /// </summary>
        public void NotifyMemberSeated(CustomerController member)
        {
            if (member == null || !members.Contains(member)) return;
            seatedMembers.Add(member);
            if (seatedMembers.Count >= members.Count) isSeated = true;
        }

        public void Setup(PartyType type, List<CustomerController> partyMembers)
        {
            partyType = type;
            members = partyMembers;
            partyName = $"{type} ({members.Count} comensales)";
            isSeated = false;
            dishesServedCount = 0;
            hasFinishedEating = false;
            isDisbanding = false;
            servedMembers.Clear();
            seatedMembers.Clear();
            finishedMembers.Clear();
            PartySessionId = Guid.NewGuid().ToString("N");

            foreach (var m in members)
            {
                if (m != null)
                {
                    m.transform.SetParent(transform, true);
                    m.isPartyMember = true;
                    m.partyController = this;
                }
            }

            V8PartyConversationBridge.Attach(this);
            StartCoroutine(PartyLifecycleRoutine());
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

            if (eligibleTable == null)
            {
                Debug.Log($"[CustomerParty] {partyName} no encontró mesa completa y se retira.");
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

        public void NotifyMemberServed(CustomerController member = null)
        {
            if (member != null)
            {
                if (!members.Contains(member) || !servedMembers.Add(member)) return;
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

        private readonly HashSet<CustomerController> finishedMembers = new HashSet<CustomerController>();

        public void NotifyMemberFinishedEating(CustomerController member = null)
        {
            if (member != null)
            {
                finishedMembers.Add(member);
            }

            bool allDone = true;
            foreach (var m in members)
            {
                if (m != null && !finishedMembers.Contains(m) && m.currentState != CustomerState.Leaving)
                {
                    allDone = false;
                    break;
                }
            }

            if (allDone && !hasFinishedEating && targetTable != null)
            {
                hasFinishedEating = true;
                if (assignedChairs != null)
                {
                    foreach (var ch in assignedChairs)
                    {
                        if (ch != null) ch.SetOccupied(false);
                    }
                }
                targetTable.CancelPartyReservation(this);
                targetTable.MarkDirty();
                if (Application.isPlaying) Destroy(gameObject, 3f);
            }
        }

        public void DisbandPartyAndLeave()
        {
            if (isDisbanding) return;
            isDisbanding = true;

            if (targetTable != null)
            {
                targetTable.CancelPartyReservation(this);
                targetTable = null;
            }
            partyCoordinatedDish = null;
            assignedChairs.Clear();

            foreach (var m in members)
            {
                if (m != null && m.currentState != CustomerState.Leaving)
                {
                    m.LeaveRestaurant();
                }
            }

            if (Application.isPlaying) Destroy(gameObject, 5f);
        }
    }
}
