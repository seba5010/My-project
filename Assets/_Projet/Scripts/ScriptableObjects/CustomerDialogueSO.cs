using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Customers;

namespace VillaDelChef.ScriptableObjects
{
    [Serializable]
    public sealed class CustomerDialogueEntry
    {
        public CustomerDialogueEvent dialogueEvent;
        public CustomerArchetype archetype;
        public string storyId;
        public bool isGeneral;
        [TextArea(1, 3)] public string text;
    }

    [CreateAssetMenu(fileName = "customer_dialogue_catalog", menuName = "VillaDelChef/Customer Dialogue Catalog")]
    public sealed class CustomerDialogueSO : ScriptableObject
    {
        public List<CustomerDialogueEntry> entries = new List<CustomerDialogueEntry>();

        public void CollectCandidates(
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            string storyId,
            List<string> storyCandidates,
            List<string> archetypeCandidates,
            List<string> generalCandidates)
        {
            if (storyCandidates == null || archetypeCandidates == null || generalCandidates == null) return;

            CustomerArchetype resolvedArchetype = archetype == CustomerArchetype.MisionEspecial
                ? CustomerArchetype.Normal
                : archetype;

            foreach (CustomerDialogueEntry entry in entries)
            {
                if (entry == null || !MatchesEvent(entry.dialogueEvent, dialogueEvent) || string.IsNullOrWhiteSpace(entry.text)) continue;

                if (!string.IsNullOrWhiteSpace(storyId) &&
                    !string.IsNullOrWhiteSpace(entry.storyId) &&
                    string.Equals(entry.storyId, storyId, StringComparison.Ordinal))
                {
                    storyCandidates.Add(entry.text);
                }
                else if (entry.isGeneral)
                {
                    generalCandidates.Add(entry.text);
                }
                else if (string.IsNullOrWhiteSpace(entry.storyId) && entry.archetype == resolvedArchetype)
                {
                    archetypeCandidates.Add(entry.text);
                }
            }
        }

        private static bool MatchesEvent(CustomerDialogueEvent entryEvent, CustomerDialogueEvent requestedEvent)
        {
            if (entryEvent == requestedEvent) return true;
            return entryEvent == CustomerDialogueEvent.WaitingSoft && requestedEvent == CustomerDialogueEvent.WaitingSoft30;
        }
    }
}
