using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Customers
{
    public sealed class CustomerOrderDialoguePresenter
    {
        private sealed class OrderDialogueState
        {
            public readonly HashSet<CustomerDialogueEvent> emittedEvents = new HashSet<CustomerDialogueEvent>();
            public readonly Queue<string> recentLines = new Queue<string>();
        }

        private const float GlobalCooldownSeconds = 60f;
        private static CustomerOrderDialoguePresenter shared;

        private readonly CustomerDialogueSO catalog;
        private readonly Dictionary<string, OrderDialogueState> orderStates = new Dictionary<string, OrderDialogueState>();
        private readonly Dictionary<string, int> poolCursors = new Dictionary<string, int>();
        private readonly Dictionary<string, float> globalLineTimes = new Dictionary<string, float>();
        private readonly List<string> storyCandidates = new List<string>();
        private readonly List<string> archetypeCandidates = new List<string>();
        private readonly List<string> generalCandidates = new List<string>();

        public static CustomerOrderDialoguePresenter Shared
        {
            get
            {
                if (shared == null)
                {
                    shared = new CustomerOrderDialoguePresenter(
                        Resources.Load<CustomerDialogueSO>("Narrative/customer_dialogue_catalog"));
                }
                return shared;
            }
        }

        public CustomerOrderDialoguePresenter(CustomerDialogueSO dialogueCatalog)
        {
            catalog = dialogueCatalog;
        }

        public bool HasEmitted(string orderId, CustomerDialogueEvent dialogueEvent)
        {
            return !string.IsNullOrWhiteSpace(orderId) &&
                   orderStates.TryGetValue(orderId, out OrderDialogueState state) &&
                   state.emittedEvents.Contains(dialogueEvent);
        }

        public bool TryReservePatienceEvent(
            string orderId,
            float previousRatio,
            float currentRatio,
            out CustomerDialogueEvent dialogueEvent)
        {
            dialogueEvent = CustomerDialogueEvent.WaitingSoft;
            if (string.IsNullOrWhiteSpace(orderId)) return false;

            OrderDialogueState state = GetOrCreateState(orderId);
            if (state.emittedEvents.Contains(CustomerDialogueEvent.Served) ||
                state.emittedEvents.Contains(CustomerDialogueEvent.LeavingAngry))
            {
                return false;
            }

            bool crossed60 = Crossed(previousRatio, currentRatio, 0.60f) &&
                             !state.emittedEvents.Contains(CustomerDialogueEvent.WaitingSoft);
            bool crossed30 = Crossed(previousRatio, currentRatio, 0.30f) &&
                             !state.emittedEvents.Contains(CustomerDialogueEvent.WaitingSoft30);
            bool crossed10 = Crossed(previousRatio, currentRatio, 0.10f) &&
                             !state.emittedEvents.Contains(CustomerDialogueEvent.WaitingUrgent);

            if (!crossed60 && !crossed30 && !crossed10) return false;

            if (crossed10)
            {
                state.emittedEvents.Add(CustomerDialogueEvent.WaitingSoft);
                state.emittedEvents.Add(CustomerDialogueEvent.WaitingSoft30);
                dialogueEvent = CustomerDialogueEvent.WaitingUrgent;
                return true;
            }

            if (crossed30)
            {
                if (crossed60) state.emittedEvents.Add(CustomerDialogueEvent.WaitingSoft);
                dialogueEvent = CustomerDialogueEvent.WaitingSoft30;
                return true;
            }

            dialogueEvent = CustomerDialogueEvent.WaitingSoft;
            return true;
        }

        public bool TryPresent(
            string orderId,
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            string recipeName,
            string recipeId,
            string storyId,
            string authoredStoryText,
            float gameTime,
            int stableSeed,
            out string dialogue)
        {
            return TryPresent(
                orderId,
                dialogueEvent,
                archetype,
                recipeName,
                recipeId,
                storyId,
                authoredStoryText,
                gameTime,
                stableSeed,
                string.Empty,
                out dialogue);
        }

        public bool TryPresent(
            string orderId,
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            string recipeName,
            string recipeId,
            string storyId,
            string authoredStoryText,
            float gameTime,
            int stableSeed,
            string characterId,
            out string dialogue)
        {
            dialogue = string.Empty;
            if (string.IsNullOrWhiteSpace(orderId)) return false;

            OrderDialogueState state = GetOrCreateState(orderId);
            if (state.emittedEvents.Contains(dialogueEvent)) return false;

            if (dialogueEvent == CustomerDialogueEvent.Served || dialogueEvent == CustomerDialogueEvent.LeavingAngry)
            {
                state.emittedEvents.Add(CustomerDialogueEvent.WaitingSoft);
                state.emittedEvents.Add(CustomerDialogueEvent.WaitingSoft30);
                state.emittedEvents.Add(CustomerDialogueEvent.WaitingUrgent);
            }

            storyCandidates.Clear();
            archetypeCandidates.Clear();
            generalCandidates.Clear();
            if (!string.IsNullOrWhiteSpace(authoredStoryText)) storyCandidates.Add(authoredStoryText);
            if (catalog != null) catalog.CollectCandidates(
                dialogueEvent,
                archetype,
                storyId,
                storyCandidates,
                archetypeCandidates,
                generalCandidates);

            List<string> selectedPool = storyCandidates.Count > 0
                ? storyCandidates
                : archetypeCandidates.Count > 0
                    ? archetypeCandidates
                    : generalCandidates;

            state.emittedEvents.Add(dialogueEvent);
            string selected = string.Empty;
            if (selectedPool.Count > 0)
            {
                string poolKey = BuildPoolKey(dialogueEvent, archetype, storyCandidates.Count > 0, archetypeCandidates.Count == 0);
                int cursor = poolCursors.TryGetValue(poolKey, out int storedCursor)
                    ? storedCursor
                    : PositiveModulo(stableSeed, selectedPool.Count);

                selected = SelectCandidate(selectedPool, cursor, state, recipeName, recipeId, gameTime);
                poolCursors[poolKey] = PositiveModulo(cursor + 1, selectedPool.Count);
            }

            // Story conserva prioridad absoluta. PersonalityDatabase sólo reemplaza
            // el fallback genérico y recibe ese mismo texto para no romper su ausencia.
            if (storyCandidates.Count == 0)
            {
                string personalityContext = GetPersonalityContext(dialogueEvent);
                if (!string.IsNullOrEmpty(personalityContext))
                {
                    selected = PersonalityDatabase.GetLine(characterId, personalityContext, selected);
                    selected = Format(selected, recipeName, recipeId);
                }
            }

            if (string.IsNullOrWhiteSpace(selected)) return false;

            dialogue = selected;
            state.recentLines.Enqueue(dialogue);
            while (state.recentLines.Count > 2) state.recentLines.Dequeue();
            globalLineTimes[dialogue] = gameTime;
            return true;
        }

        private static string GetPersonalityContext(CustomerDialogueEvent dialogueEvent)
        {
            switch (dialogueEvent)
            {
                case CustomerDialogueEvent.Arrival: return PersonalityDatabase.Saludo;
                case CustomerDialogueEvent.Order: return PersonalityDatabase.Pedido;
                case CustomerDialogueEvent.WaitingSoft:
                case CustomerDialogueEvent.WaitingSoft30:
                case CustomerDialogueEvent.WaitingUrgent:
                    return PersonalityDatabase.EsperaLarga;
                case CustomerDialogueEvent.Served: return PersonalityDatabase.ComidaRica;
                case CustomerDialogueEvent.LeavingAngry: return PersonalityDatabase.Enojo;
                case CustomerDialogueEvent.Farewell: return PersonalityDatabase.Despedida;
                case CustomerDialogueEvent.Tip: return PersonalityDatabase.Propina;
                default: return string.Empty;
            }
        }

        public void EndOrder(string orderId)
        {
            if (string.IsNullOrWhiteSpace(orderId)) return;
            orderStates.Remove(orderId);
        }

        private string SelectCandidate(
            List<string> candidates,
            int cursor,
            OrderDialogueState state,
            string recipeName,
            string recipeId,
            float gameTime)
        {
            string cooldownFallback = string.Empty;
            for (int offset = 0; offset < candidates.Count; offset++)
            {
                string formatted = Format(candidates[PositiveModulo(cursor + offset, candidates.Count)], recipeName, recipeId);
                if (string.IsNullOrWhiteSpace(formatted) || state.recentLines.Contains(formatted)) continue;

                bool coolingDown = globalLineTimes.TryGetValue(formatted, out float lastTime) &&
                                   gameTime - lastTime < GlobalCooldownSeconds;
                if (!coolingDown) return formatted;
                if (string.IsNullOrEmpty(cooldownFallback)) cooldownFallback = formatted;
            }

            if (!string.IsNullOrEmpty(cooldownFallback)) return cooldownFallback;
            return Format(candidates[PositiveModulo(cursor, candidates.Count)], recipeName, recipeId);
        }

        private static string Format(string template, string recipeName, string recipeId)
        {
            if (string.IsNullOrWhiteSpace(template)) return string.Empty;
            string safeRecipeId = Sanitize(recipeId);
            string safeRecipeName = Sanitize(recipeName);
            if (string.IsNullOrWhiteSpace(safeRecipeName)) safeRecipeName = safeRecipeId;
            return template
                .Replace("{recipeName}", safeRecipeName)
                .Replace("{recipeID}", safeRecipeId)
                .Trim();
        }

        private static string Sanitize(string value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? string.Empty
                : value.Replace('\r', ' ').Replace('\n', ' ').Replace("{", string.Empty).Replace("}", string.Empty).Trim();
        }

        private static bool Crossed(float previousRatio, float currentRatio, float threshold)
        {
            return previousRatio > threshold && currentRatio <= threshold;
        }

        private OrderDialogueState GetOrCreateState(string orderId)
        {
            if (!orderStates.TryGetValue(orderId, out OrderDialogueState state))
            {
                state = new OrderDialogueState();
                orderStates[orderId] = state;
            }
            return state;
        }

        private static string BuildPoolKey(
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            bool isStory,
            bool isGeneral)
        {
            if (isStory) return $"story:{dialogueEvent}";
            if (isGeneral) return $"general:{dialogueEvent}";
            CustomerArchetype resolved = archetype == CustomerArchetype.MisionEspecial
                ? CustomerArchetype.Normal
                : archetype;
            return $"archetype:{resolved}:{dialogueEvent}";
        }

        private static int PositiveModulo(int value, int divisor)
        {
            if (divisor <= 0) return 0;
            int result = value % divisor;
            return result < 0 ? result + divisor : result;
        }
    }
}
