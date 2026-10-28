// Villa del Chef V8 — puente de conversaciones de grupo.
// Observa SÓLO estado real de CustomerPartyController: members, targetTable,
// isSeated, dishesServedCount y Table.currentParty. No reserva mesas, no toca
// propinas, cobros, limpieza, tickets ni colas.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative.V8
{
    [RequireComponent(typeof(CustomerPartyController))]
    public sealed class V8PartyConversationBridge : MonoBehaviour
    {
        private CustomerPartyController _party;
        private Coroutine _routine;
        private bool _arrivalDone;
        private bool _seatDone;
        private bool _menuDone;
        private bool _waitDone;
        private bool _servedDone;
        private float _arrivalNextAt;
        private float _seatNextAt;
        private float _menuNextAt;
        private float _waitNextAt;
        private float _servedNextAt;

        public static V8PartyConversationBridge Attach(CustomerPartyController party)
        {
            if (party == null || !Application.isPlaying) return null;
            var bridge = party.GetComponent<V8PartyConversationBridge>();
            if (bridge == null) bridge = party.gameObject.AddComponent<V8PartyConversationBridge>();
            bridge.Initialize(party);
            return bridge;
        }

        public void Initialize(CustomerPartyController party)
        {
            _party = party;
            _arrivalDone = false;
            _seatDone = false;
            _menuDone = false;
            _waitDone = false;
            _servedDone = false;
            _arrivalNextAt = 0f;
            _seatNextAt = 0f;
            _menuNextAt = 0f;
            _waitNextAt = 0f;
            _servedNextAt = 0f;
            if (_routine != null) StopCoroutine(_routine);
            _routine = StartCoroutine(ObserveParty());
        }

        private void OnDestroy()
        {
            // No crear un coordinador nuevo durante el desmontaje de escena.
            var coordinator = V8ConversationCoordinator.GetExistingInstance();
            if (coordinator != null && _party != null) coordinator.CancelForOwner(_party);
        }

        private IEnumerator ObserveParty()
        {
            yield return new WaitForSecondsRealtime(0.6f);
            while (_party != null && _party.members != null && _party.members.Count >= 2)
            {
                if (V8GameplayState.IsBlocked)
                {
                    yield return new WaitForSecondsRealtime(1f);
                    continue;
                }

                if (_party.targetTable == null || _party.targetTable.currentParty != _party)
                {
                    yield return new WaitForSecondsRealtime(0.75f);
                    continue;
                }

                // 1. Llegada de grupo de 3-4: conversación de tres voces como
                //    máximo; el cuarto miembro escucha.
                if (!_arrivalDone && _party.PartySize >= 3)
                    TryEvent("group", "party_arrival", 50, ref _arrivalDone, ref _arrivalNextAt);

                // 2. Todos sentados físicamente.
                if (!_seatDone && AllMembersSeated())
                    TryEvent("seat", "party_seated", 70, ref _seatDone, ref _seatNextAt);

                // 3. Discusión de menú antes de registrar pedidos.
                if (!_menuDone && AllMembersDecidingOrOrdering() && !HasPendingOrders())
                    TryEvent("menu", "party_menu_discussion", 60, ref _menuDone, ref _menuNextAt);

                // 4. Espera con pedidos ya registrados.
                if (!_waitDone && AllMembersWaitingForFood() && HasPendingOrders())
                    TryEvent("wait", "party_waiting", 50, ref _waitDone, ref _waitNextAt);

                // 5. Sólo cuando TODOS los platos fueron servidos.
                if (!_servedDone && AllMembersServed())
                    TryEvent("served", "party_served", 75, ref _servedDone, ref _servedNextAt);

                yield return new WaitForSecondsRealtime(1f);
            }
        }

        private void TryEvent(string topic, string eventKey, int priority, ref bool done,
            ref float nextAt)
        {
            if (done || Time.unscaledTime < nextAt) return;
            List<CustomerController> speakers = GetSpeakers();
            if (speakers.Count < 2)
            {
                nextAt = Time.unscaledTime + 8f;
                return;
            }

            V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
            if (coordinator == null)
            {
                nextAt = Time.unscaledTime + 8f;
                return;
            }

            if (coordinator.TryRequestParty(_party, topic, eventKey, speakers, priority, out _))
                done = true;
            else
                nextAt = Time.unscaledTime + 8f;
        }

        private List<CustomerController> GetSpeakers()
        {
            var speakers = new List<CustomerController>();
            if (_party == null || _party.members == null) return speakers;
            foreach (var member in _party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) continue;
                if (member.currentState == CustomerState.Leaving) continue;
                if (member.characterAppearance == null) continue;
                string id = V8IdentityResolver.NormalizeId(member.characterAppearance.characterID);
                if (string.IsNullOrEmpty(id)) continue;
                if (V8IdentityResolver.IsPlayerOrHelper(id)) continue;
                speakers.Add(member);
                if (speakers.Count >= 3) break;
            }
            return speakers;
        }

        private bool AllMembersSeated()
        {
            if (_party == null || !_party.isSeated || _party.members == null) return false;
            foreach (var member in _party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) return false;
                if (member.currentState == CustomerState.Entering ||
                    member.currentState == CustomerState.FindingTable ||
                    member.currentState == CustomerState.WalkingToTable ||
                    member.currentState == CustomerState.Leaving) return false;
                if (member.assignedChair == null) return false;
            }
            return true;
        }

        private bool AllMembersDecidingOrOrdering()
        {
            if (_party == null || !_party.isSeated || _party.members == null) return false;
            foreach (var member in _party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) return false;
                if (member.currentState != CustomerState.DecidingOrder &&
                    member.currentState != CustomerState.WaitingForOrderTaking) return false;
            }
            return true;
        }

        private bool AllMembersWaitingForFood()
        {
            if (_party == null || _party.members == null) return false;
            foreach (var member in _party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) return false;
                if (member.currentState != CustomerState.WaitingForFood) return false;
            }
            return true;
        }

        private bool AllMembersServed()
        {
            if (_party == null || _party.members == null) return false;
            if (_party.dishesServedCount < _party.PartySize) return false;
            foreach (var member in _party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) return false;
                if (member.currentState != CustomerState.Eating &&
                    member.currentState != CustomerState.Paying &&
                    member.currentState != CustomerState.Leaving) return false;
            }
            return true;
        }

        private bool HasPendingOrders()
        {
            return _party != null && _party.targetTable != null &&
                   _party.targetTable.pendingDinerOrders != null &&
                   _party.targetTable.pendingDinerOrders.Count > 0;
        }
    }
}
