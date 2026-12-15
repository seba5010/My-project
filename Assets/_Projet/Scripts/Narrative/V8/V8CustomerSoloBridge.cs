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
            var context = new V8DialogueContext
            {
                Topic = scenario,
                EventKey = eventKey,
                Location = "restaurant",
                PartySize = 1,
                RelationshipLevel = V8SocialMemory.GetFamiliarity(characterId),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = V8GameplayState.IsBlocked,
                EventSessionId = sessionId,
                PlayerCharacterId = V8IdentityResolver.PlayerCharacterId,
                HelperCharacterId = V8IdentityResolver.HelperCharacterId
            };
            return coordinator.TryRequestSolo(characterId, scenario, context, customer, priority,
                out turn, null, isExplicitPlayerInteraction);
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
                case CustomerDialogueEvent.Served:
                    scenario = "solo_served"; eventKey = "served"; priority = 80; return true;
                case CustomerDialogueEvent.Farewell:
                    scenario = "solo_farewell"; eventKey = "farewell"; priority = 70; return true;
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
        private static bool IsRealEvent(CustomerController customer, CustomerDialogueEvent dialogueEvent,
            string scenario)
        {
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
                case CustomerDialogueEvent.Served:
                    return customer.currentState == CustomerState.Eating &&
                           customer.personalDish != null;
                case CustomerDialogueEvent.Farewell:
                    return customer.currentState == CustomerState.Paying;
                case CustomerDialogueEvent.Idle:
                    return customer.currentState == CustomerState.WaitingForFood;
                default:
                    return false;
            }
        }
    }
}
