// Villa del Chef V8 — puente de cliente solo.
// Traduce eventos REALES de CustomerController a líneas V8 y conserva el
// presentador anterior como fallback. No crea pedidos, XP, misiones ni mesas.
using System;
using UnityEngine;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative.V8
{
    public static class V8CustomerSoloBridge
    {
        public static bool TryRequest(CustomerController customer, CustomerDialogueEvent dialogueEvent,
            out V8SpokenTurn turn, bool isExplicitPlayerInteraction = false)
        {
            turn = null;
            if (customer == null || !customer.gameObject.activeInHierarchy) return false;
            if (customer.isParty) return false; // los grupos usan V8PartyConversationBridge
            if (customer.characterAppearance == null) return false;
            string characterId = V8IdentityResolver.NormalizeId(customer.characterAppearance.characterID);
            if (string.IsNullOrEmpty(characterId)) return false;

            if (!TryMap(dialogueEvent, out string scenario, out string eventKey, out int priority))
                return false;
            if (!IsRealEvent(customer, dialogueEvent, scenario)) return false;

            V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
            if (coordinator == null) return false;

            string sessionId = string.IsNullOrWhiteSpace(customer.CustomerSessionId)
                ? "customer_" + customer.GetEntityId()
                : customer.CustomerSessionId;
            V8DialogueContext context = BuildContext(customer, characterId, dialogueEvent, scenario, eventKey, sessionId);
            return coordinator.TryRequestSolo(characterId, scenario, context, customer, priority,
                out turn, null, isExplicitPlayerInteraction);
        }

        private static V8DialogueContext BuildContext(CustomerController customer, string characterId,
            CustomerDialogueEvent dialogueEvent, string scenario, string eventKey, string sessionId)
        {
            int familiarity = V8SocialMemory.GetFamiliarity(characterId);
            // Amistad: 1 de cada 3 charlas idle (estable por sesión) usa líneas de cercanía.
            if (dialogueEvent == CustomerDialogueEvent.Idle && familiarity >= 3 &&
                V8LegacyDialogueBank.PositiveHash(sessionId + "|" + characterId + "|idle_friendship") % 3 == 0)
            {
                eventKey = familiarity >= 5 ? "friendship_5" : "friendship_3";
            }
            return new V8DialogueContext
            {
                Topic = scenario,
                EventKey = eventKey,
                Location = "restaurant",
                PartySize = 1,
                RelationshipLevel = familiarity,
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = V8GameplayState.IsBlocked,
                EventSessionId = sessionId,
                PlayerCharacterId = V8IdentityResolver.PlayerCharacterId,
                HelperCharacterId = V8IdentityResolver.HelperCharacterId
            };
        }

        private static readonly V8LegacyDialogueBank BubbleBank = new V8LegacyDialogueBank();

        /// <summary>Reclamos y enojos: solo en el globito sobre el cliente, nunca en la ventana de conversación.</summary>
        public static bool IsSmallBubbleOnly(CustomerDialogueEvent dialogueEvent) =>
            dialogueEvent == CustomerDialogueEvent.WaitingSoft30 ||
            dialogueEvent == CustomerDialogueEvent.WaitingUrgent ||
            dialogueEvent == CustomerDialogueEvent.LeavingAngry;

        /// <summary>
        /// Frase propia del personaje para el globito. No abre la ventana ni usa la cola:
        /// quien llama ya decidió que el cliente habla ahora.
        /// </summary>
        public static bool TryResolveBubbleText(CustomerController customer, CustomerDialogueEvent dialogueEvent,
            out string text)
        {
            text = null;
            if (customer == null || customer.isParty || customer.characterAppearance == null) return false;
            string characterId = V8IdentityResolver.NormalizeId(customer.characterAppearance.characterID);
            if (string.IsNullOrEmpty(characterId)) return false;
            if (dialogueEvent == CustomerDialogueEvent.Order) return false; // el pedido debe nombrar el plato
            if (!TryMap(dialogueEvent, out string scenario, out string eventKey, out _)) return false;
            if (!IsRealEvent(customer, dialogueEvent, scenario)) return false;
            string sessionId = string.IsNullOrWhiteSpace(customer.CustomerSessionId)
                ? "customer_" + customer.GetEntityId()
                : customer.CustomerSessionId;
            V8DialogueContext context = BuildContext(customer, characterId, dialogueEvent, scenario, eventKey, sessionId);
            if (!BubbleBank.TryResolveSolo(characterId, scenario, context, out V8SpokenTurn turn) || turn == null)
                return false;
            text = turn.Text;
            return !string.IsNullOrWhiteSpace(text);
        }

        public static bool TryMap(CustomerDialogueEvent dialogueEvent, out string scenario,
            out string eventKey, out int priority)
        {
            switch (dialogueEvent)
            {
                case CustomerDialogueEvent.Arrival:
                    scenario = "solo_arrival"; eventKey = "arrival"; priority = 80; return true;
                case CustomerDialogueEvent.Order:
                    scenario = "solo_order"; eventKey = "order"; priority = 80; return true;
                case CustomerDialogueEvent.WaitingSoft:
                    scenario = "solo_wait"; eventKey = "waiting_60"; priority = 60; return true;
                case CustomerDialogueEvent.WaitingSoft30:
                    scenario = "solo_wait30"; eventKey = "waiting_30"; priority = 65; return true;
                case CustomerDialogueEvent.WaitingUrgent:
                    scenario = "solo_urgent"; eventKey = "waiting_10"; priority = 85; return true;
                case CustomerDialogueEvent.Served:
                    scenario = "solo_served"; eventKey = "served"; priority = 80; return true;
                case CustomerDialogueEvent.Farewell:
                    scenario = "solo_farewell"; eventKey = "farewell"; priority = 70; return true;
                case CustomerDialogueEvent.LeavingAngry:
                    scenario = "solo_failed"; eventKey = "failed"; priority = 90; return true;
                case CustomerDialogueEvent.Idle:
                    scenario = "solo_idle"; eventKey = "idle"; priority = 30; return true;
                default:
                    scenario = null; eventKey = null; priority = 0; return false;
            }
        }

        /// <summary>
        /// Sólo se habla después de que el sistema propietario confirma el
        /// estado. En particular solo_wait usa la RAZÓN de paciencia, nunca un
        /// contador de 60 segundos.
        /// </summary>
        public static bool IsRealEvent(CustomerController customer, CustomerDialogueEvent dialogueEvent,
            string scenario)
        {
            if (customer == null) return false;
            switch (dialogueEvent)
            {
                case CustomerDialogueEvent.Arrival:
                    return customer.currentState == CustomerState.DecidingOrder;
                case CustomerDialogueEvent.Order:
                    return customer.currentState == CustomerState.WaitingForFood &&
                           customer.orderedDish != null;
                case CustomerDialogueEvent.WaitingSoft:
                    if (customer.currentState != CustomerState.WaitingForFood) return false;
                    if (customer.maxPatience <= 0.0001f) return false;
                    return customer.currentPatience / customer.maxPatience <= 0.6f;
                case CustomerDialogueEvent.WaitingSoft30:
                    if (customer.currentState != CustomerState.WaitingForFood) return false;
                    if (customer.maxPatience <= 0.0001f) return false;
                    return customer.currentPatience / customer.maxPatience <= 0.3f;
                case CustomerDialogueEvent.WaitingUrgent:
                    if (customer.currentState != CustomerState.WaitingForFood) return false;
                    if (customer.maxPatience <= 0.0001f) return false;
                    return customer.currentPatience / customer.maxPatience <= 0.1f;
                case CustomerDialogueEvent.Served:
                    return customer.currentState == CustomerState.Eating &&
                           customer.personalDish != null;
                case CustomerDialogueEvent.Farewell:
                    return customer.currentState == CustomerState.Paying;
                case CustomerDialogueEvent.LeavingAngry:
                    // LeaveRestaurantRoutine llama BeginDeparture() antes de pedir el diálogo.
                    return (customer.currentState == CustomerState.Leaving ||
                            customer.currentState == CustomerState.WaitingForFood) &&
                           customer.orderedDish != null;
                case CustomerDialogueEvent.Idle:
                    return customer.currentState == CustomerState.WaitingForFood;
                default:
                    return false;
            }
        }
    }
}
