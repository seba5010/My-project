using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Inventory
{
    public class InventoryManager : MonoBehaviour
    {
        public static InventoryManager Instance { get; private set; }

        [Header("Starting Items")]
        public List<IngredientRequirement> defaultStartingItems = new List<IngredientRequirement>();

        private Dictionary<string, int> inventory = new Dictionary<string, int>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            LoadFromSaveOrDefaults();
        }

        private void LoadFromSaveOrDefaults()
        {
            inventory.Clear();
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null && SaveManager.Instance.CurrentSave.inventory.Count > 0)
            {
                foreach (var entry in SaveManager.Instance.CurrentSave.inventory)
                {
                    inventory[entry.itemID] = entry.amount;
                    GameEvents.TriggerInventoryUpdated(entry.itemID, entry.amount);
                }
            }
            else
            {
                // Give basic starting items
                foreach (var req in defaultStartingItems)
                {
                    if (req.ingredient != null)
                    {
                        AddItem(req.ingredient.ingredientID, req.amount);
                    }
                }
            }
        }

        public int GetItemCount(string itemID)
        {
            if (inventory.TryGetValue(itemID, out int count)) return count;
            return GetItemCountNormalized(itemID);
        }

        public static string NormalizeItemID(string itemID)
        {
            if (string.IsNullOrWhiteSpace(itemID)) return string.Empty;

            string decomposed = itemID.Trim().ToLowerInvariant()
                .Replace('-', '_').Replace(' ', '_')
                .Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                {
                    builder.Append(c);
                }
            }

            string normalized = builder.ToString().Normalize(NormalizationForm.FormC);
            if (normalized.StartsWith("ingrediente_")) normalized = normalized.Substring(12);
            else if (normalized.StartsWith("ingredient_")) normalized = normalized.Substring(11);
            else if (normalized.StartsWith("ing_")) normalized = normalized.Substring(4);

            // Alias legacy/cross-system. The returned value is a comparison key,
            // never a persisted identifier, so old save IDs remain intact.
            switch (normalized)
            {
                case "viena":
                    normalized = "vienesa";
                    break;
                case "pan":
                    normalized = "bread";
                    break;
                case "papa":
                    normalized = "potato";
                    break;
                case "carne_vacuno":
                case "vacuno":
                    normalized = "meat";
                    break;
            }
            return normalized;
        }

        public int GetItemCountNormalized(string itemID)
        {
            string requested = NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(requested)) return 0;

            int total = 0;
            foreach (var pair in inventory)
            {
                if (NormalizeItemID(pair.Key) == requested && pair.Value > 0)
                {
                    total += pair.Value;
                }
            }
            return total;
        }

        public IReadOnlyDictionary<string, int> GetAllItems()
        {
            return inventory;
        }

        public bool AddItem(string itemID, int amount)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;

            string key = FindExistingNormalizedKey(itemID) ?? itemID;
            inventory[key] = inventory.TryGetValue(key, out int current) ? current + amount : amount;

            SyncToSave();
            GameEvents.TriggerInventoryUpdated(key, inventory[key]);
            return true;
        }

        public bool RemoveItem(string itemID, int amount)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return true;
            if (GetItemCountNormalized(itemID) < amount) return false;

            var changed = new HashSet<string>();
            RemoveNormalized(itemID, amount, changed);
            SyncToSave();
            foreach (string key in changed)
                GameEvents.TriggerInventoryUpdated(key, inventory.TryGetValue(key, out int current) ? current : 0);
            return true;
        }

        public bool HasIngredients(List<IngredientRequirement> requirements)
        {
            if (requirements == null || requirements.Count == 0) return true;

            var totals = new Dictionary<string, int>();
            foreach (var req in requirements)
            {
                if (req == null || req.ingredient == null || string.IsNullOrEmpty(req.ingredient.ingredientID) || req.amount <= 0) return false;
                string id = NormalizeItemID(req.ingredient.ingredientID);
                if (string.IsNullOrEmpty(id)) return false;
                int total = totals.TryGetValue(id, out int previous) ? previous : 0;
                if (req.amount > int.MaxValue - total) return false;
                totals[id] = total + req.amount;
            }
            foreach (var pair in totals) if (GetItemCountNormalized(pair.Key) < pair.Value) return false;
            return true;
        }

        public bool ConsumeIngredients(List<IngredientRequirement> requirements)
        {
            if (!HasIngredients(requirements)) return false;

            if (requirements == null) return true;
            var totals = new Dictionary<string, int>();
            foreach (var req in requirements)
            {
                string id = NormalizeItemID(req.ingredient.ingredientID);
                totals[id] = (totals.TryGetValue(id, out int previous) ? previous : 0) + req.amount;
            }

            var changed = new HashSet<string>();
            foreach (var pair in totals) RemoveNormalized(pair.Key, pair.Value, changed);
            SyncToSave();
            // Publish only after the complete transaction, preventing reentrant partial spending.
            foreach (string key in changed)
                GameEvents.TriggerInventoryUpdated(key, inventory.TryGetValue(key, out int current) ? current : 0);
            return true;
        }

        private string FindExistingNormalizedKey(string itemID)
        {
            string requested = NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(requested)) return null;
            foreach (string key in inventory.Keys)
            {
                if (NormalizeItemID(key) == requested) return key;
            }
            return null;
        }

        private void RemoveNormalized(string itemID, int amount, HashSet<string> changed)
        {
            string requested = NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(requested) || amount <= 0) return;

            var keys = new List<string>();
            foreach (string key in inventory.Keys)
            {
                if (NormalizeItemID(key) == requested) keys.Add(key);
            }

            int remaining = amount;
            foreach (string key in keys)
            {
                if (remaining <= 0) break;
                int available = inventory[key];
                int take = Mathf.Min(available, remaining);
                if (take <= 0) continue;

                inventory[key] = available - take;
                remaining -= take;
                changed.Add(key);
                if (inventory[key] <= 0) inventory.Remove(key);
            }
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.inventory.Clear();
                foreach (var pair in inventory)
                {
                    SaveManager.Instance.CurrentSave.inventory.Add(new InventoryItemEntry
                    {
                        itemID = pair.Key,
                        amount = pair.Value
                    });
                }
            }
        }
    }
}

