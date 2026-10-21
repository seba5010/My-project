#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public static class CustomerMomentCatalogGenerator
    {
        private const string SourcePath = "Assets/_Projet/Resources/Narrative/customer_dialogue_catalog.asset";
        private const string OutputPath = "Assets/_Projet/Resources/Narrative/customer_moments_catalog";

        private static readonly CustomerArchetype[] Archetypes =
        {
            CustomerArchetype.Normal,
            CustomerArchetype.Impaciente,
            CustomerArchetype.Gourmet,
            CustomerArchetype.Turista
        };

        private static readonly (string momentId, CustomerDialogueEvent dialogueEvent)[] Moments =
        {
            ("arrival", CustomerDialogueEvent.Arrival),
            ("order", CustomerDialogueEvent.Order),
            ("waiting_60", CustomerDialogueEvent.WaitingSoft),
            ("waiting_30", CustomerDialogueEvent.WaitingSoft30),
            ("waiting_10", CustomerDialogueEvent.WaitingUrgent),
            ("served", CustomerDialogueEvent.Served),
            ("failed", CustomerDialogueEvent.LeavingAngry)
        };

        [MenuItem("Tools/Villa del Chef/Generate Customer Moment Catalog")]
        public static void Generate()
        {
            CustomerDialogueSO source = AssetDatabase.LoadAssetAtPath<CustomerDialogueSO>(SourcePath);
            if (source == null) throw new InvalidOperationException($"Missing source catalog: {SourcePath}");

            Directory.CreateDirectory(OutputPath);

            foreach (CustomerArchetype archetype in Archetypes)
            {
                foreach ((string momentId, CustomerDialogueEvent dialogueEvent) in Moments)
                {
                    List<string> lines = source.entries
                        .Where(entry => entry != null && !entry.isGeneral &&
                                        entry.archetype == archetype &&
                                        MatchesEvent(entry.dialogueEvent, dialogueEvent) &&
                                        string.IsNullOrWhiteSpace(entry.storyId) &&
                                        !string.IsNullOrWhiteSpace(entry.text))
                        .Select(entry => entry.text.Trim())
                        .Distinct()
                        .Take(3)
                        .ToList();

                    if (lines.Count < 3)
                    {
                        throw new InvalidOperationException(
                            $"The approved dialogue catalog has only {lines.Count} lines for {archetype}/{momentId}.");
                    }

                    string assetPath = $"{OutputPath}/{momentId}_{archetype.ToString().ToLowerInvariant()}.asset";
                    CustomerMomentSO asset = AssetDatabase.LoadAssetAtPath<CustomerMomentSO>(assetPath);
                    if (asset == null)
                    {
                        asset = ScriptableObject.CreateInstance<CustomerMomentSO>();
                        AssetDatabase.CreateAsset(asset, assetPath);
                    }

                    asset.momentId = momentId;
                    asset.archetype = archetype;
                    asset.priority = 10;
                    asset.recipeTags = Array.Empty<string>();
                    asset.storyTags = Array.Empty<string>();
                    asset.timeOfDayTags = new[] { "breakfast", "lunch", "once", "dinner" };
                    asset.conditions = Array.Empty<string>();
                    asset.dialogueVariants = lines.Select((line, index) => new DialogueVariant
                    {
                        variantId = $"{momentId}_{archetype.ToString().ToLowerInvariant()}_{index + 1:00}",
                        text = line,
                        weight = 1f,
                        requiredFlags = Array.Empty<string>(),
                        recipeTags = Array.Empty<string>(),
                        timeOfDayTags = Array.Empty<string>(),
                        storyTags = Array.Empty<string>()
                    }).ToArray();

                    EditorUtility.SetDirty(asset);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CustomerMomentCatalogGenerator] Generated {Archetypes.Length * Moments.Length} assets from approved dialogue catalog.");
        }

        private static bool MatchesEvent(CustomerDialogueEvent entryEvent, CustomerDialogueEvent requestedEvent)
        {
            if (entryEvent == requestedEvent) return true;
            return requestedEvent == CustomerDialogueEvent.WaitingSoft30 &&
                   entryEvent == CustomerDialogueEvent.WaitingSoft;
        }
    }
}
#endif
