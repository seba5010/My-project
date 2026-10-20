#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class CustomerDialogueCatalogGenerator
    {
        private const string SourcePath = "Assets/_Projet/Documentation/DesignProposals/VDC-ORD-006/matriz_momentos_comanda.md";
        private const string AssetPath = "Assets/_Projet/Resources/Narrative/customer_dialogue_catalog.asset";
        private static readonly Regex EntryPattern = new Regex(
            @"^- \*\*(?<archetype>[^:]+):\*\* (?<body>.+)$",
            RegexOptions.Compiled);

        [MenuItem("Tools/Villa del Chef/Generate Customer Dialogue Catalog")]
        public static void Generate()
        {
            if (!File.Exists(SourcePath)) throw new FileNotFoundException("No se encontró la matriz narrativa aprobada.", SourcePath);

            CustomerDialogueSO catalog = AssetDatabase.LoadAssetAtPath<CustomerDialogueSO>(AssetPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CustomerDialogueSO>();
                AssetDatabase.CreateAsset(catalog, AssetPath);
            }

            catalog.entries.Clear();
            Dictionary<CustomerDialogueEvent, List<CustomerDialogueEntry>> normalEntries =
                new Dictionary<CustomerDialogueEvent, List<CustomerDialogueEntry>>();
            CustomerDialogueEvent? currentEvent = null;

            foreach (string rawLine in File.ReadAllLines(SourcePath, Encoding.UTF8))
            {
                string line = rawLine.Trim();
                if (line.StartsWith("### 4.1", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.Arrival;
                else if (line.StartsWith("### 4.2", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.Order;
                else if (line.StartsWith("### 4.3", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.WaitingSoft;
                else if (line.StartsWith("### 4.4", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.WaitingUrgent;
                else if (line.StartsWith("### 4.5", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.Served;
                else if (line.StartsWith("### 4.6", StringComparison.Ordinal)) currentEvent = CustomerDialogueEvent.LeavingAngry;
                else if (line.StartsWith("### 4.7", StringComparison.Ordinal)) currentEvent = null;

                if (!currentEvent.HasValue) continue;
                Match match = EntryPattern.Match(line);
                if (!match.Success) continue;

                string archetypeName = match.Groups["archetype"].Value;
                if (archetypeName == "MisionEspecial") continue;
                if (!Enum.TryParse(archetypeName, out CustomerArchetype archetype)) continue;

                foreach (string rawVariant in Regex.Split(match.Groups["body"].Value, @"\s+/\s+"))
                {
                    string text = rawVariant.Trim().Trim('«', '»');
                    if (string.IsNullOrWhiteSpace(text)) continue;
                    CustomerDialogueEntry entry = NewEntry(currentEvent.Value, archetype, text, false);
                    catalog.entries.Add(entry);
                    if (archetype == CustomerArchetype.Normal)
                    {
                        if (!normalEntries.TryGetValue(currentEvent.Value, out List<CustomerDialogueEntry> list))
                        {
                            list = new List<CustomerDialogueEntry>();
                            normalEntries[currentEvent.Value] = list;
                        }
                        list.Add(entry);
                    }
                }
            }

            foreach (KeyValuePair<CustomerDialogueEvent, List<CustomerDialogueEntry>> pair in normalEntries)
            {
                foreach (CustomerDialogueEntry normal in pair.Value)
                {
                    catalog.entries.Add(NewEntry(pair.Key, CustomerArchetype.MisionEspecial, normal.text, false));
                }
                if (pair.Value.Count > 0)
                {
                    catalog.entries.Add(NewEntry(pair.Key, CustomerArchetype.Normal, pair.Value[0].text, true));
                }
            }

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[CustomerDialogueCatalogGenerator] Catálogo generado: {catalog.entries.Count} líneas en {AssetPath}.");
        }

        private static CustomerDialogueEntry NewEntry(
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            string text,
            bool isGeneral)
        {
            return new CustomerDialogueEntry
            {
                dialogueEvent = dialogueEvent,
                archetype = archetype,
                text = text,
                isGeneral = isGeneral
            };
        }
    }
}
#endif
