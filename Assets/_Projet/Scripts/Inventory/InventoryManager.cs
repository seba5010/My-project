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
        private SaveManager subscribedSaveManager;
        private bool hydratedFromSave;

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

        private void OnEnable()
        {
            SubscribeToSaveManager();
            // PreservationManager puede leer el inventario antes de nuestro Start.
            // Si la partida llega después, OnLoadGame sigue siendo la fuente.
            var save = subscribedSaveManager != null ? subscribedSaveManager.CurrentSave : null;
            if (!hydratedFromSave && save?.inventory != null &&
                (save.inventory.Count > 0 || save.starterItemsGranted))
                LoadFromSaveOrDefaults();
        }

        private void OnDisable()
        {
            UnsubscribeFromSaveManager();
        }

        private void OnDestroy()
        {
            UnsubscribeFromSaveManager();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            if (subscribedSaveManager == null) SubscribeToSaveManager();
            if (!hydratedFromSave) LoadFromSaveOrDefaults();
        }

        private void SubscribeToSaveManager()
        {
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager == null || saveManager == subscribedSaveManager) return;
            UnsubscribeFromSaveManager();
            subscribedSaveManager = saveManager;
            subscribedSaveManager.OnLoadGame += HandleSaveGameLoaded;
        }

        private void UnsubscribeFromSaveManager()
        {
            if (subscribedSaveManager != null)
            {
                subscribedSaveManager.OnLoadGame -= HandleSaveGameLoaded;
            }
            subscribedSaveManager = null;
        }

        private void HandleSaveGameLoaded(SaveData data)
        {
            LoadFromSaveOrDefaults();
        }

        private void LoadFromSaveOrDefaults()
        {
            hydratedFromSave = true;
            inventory.Clear();
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.inventory != null && (save.inventory.Count > 0 || save.starterItemsGranted))
            {
                foreach (var entry in save.inventory)
                {
                    if (entry == null) continue;
                    MergeIntoCanonicalInventory(inventory, entry.itemID, entry.amount);
                }

                SyncToSave();
                foreach (var pair in inventory)
                {
                    GameEvents.TriggerInventoryUpdated(pair.Key, pair.Value);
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
                if (pair.Value > 0 && NormalizeItemID(pair.Key) == requested)
                {
                    total = SaturatingAdd(total, pair.Value);
                }
            }
            return total;
        }

        public IReadOnlyDictionary<string, int> GetAllItems()
        {
            return inventory;
        }

        // Una compra debe entrar completa antes de publicar cambios de inventario.
        public bool TryAddPurchase(string itemID, int amount)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(itemID)) return false;
            if (GetItemCountNormalized(itemID) > int.MaxValue - amount) return false;
            return AddItem(itemID, amount, out int added) && added == amount;
        }

        public bool AddItem(string itemID, int amount)
        {
            if (string.IsNullOrWhiteSpace(itemID) || amount <= 0) return false;
            if (string.IsNullOrEmpty(NormalizeItemID(itemID))) return false;

            string key = FindExistingNormalizedKey(itemID) ?? itemID.Trim();
            int current = inventory.TryGetValue(key, out int existing) ? existing : 0;
            int total = SaturatingAdd(current, amount);
            int addedAmount = total - current;
            inventory[key] = total;

            // Solo notificar/persistir cuando hay un cambio real (evita eventos espurios en saturacion).
            if (addedAmount > 0)
            {
                SyncToSave();
                GameEvents.TriggerInventoryUpdated(key, total);
            }
            return true;
        }

        /// <summary>
        /// Añade unidades al inventario y reporta cuántas realmente entraron (out addedAmount).
        /// Usa SaturatingAdd: si el espacio se satura, addedAmount sera menor que amount.
        /// Rechaza (false) cuando el item es invalido, amount <= 0, o no entra ninguna unidad por saturacion.
        /// No cambia la firma ni el comportamiento de AddItem(string, int).
        /// </summary>
        public bool AddItem(string itemID, int amount, out int addedAmount)
        {
            addedAmount = 0;
            if (string.IsNullOrWhiteSpace(itemID) || amount <= 0) return false;
            if (string.IsNullOrEmpty(NormalizeItemID(itemID))) return false;
            string key = FindExistingNormalizedKey(itemID) ?? itemID.Trim();
            if (string.IsNullOrEmpty(key)) return false;

            int current = inventory.TryGetValue(key, out int existing) ? existing : 0;
            int total = SaturatingAdd(current, amount);
            addedAmount = total - current;
            if (addedAmount <= 0) return false;

            inventory[key] = total;
            SyncToSave();
            GameEvents.TriggerInventoryUpdated(key, total);
            return true;
        }

        public bool RemoveItem(string itemID, int amount)
        {
            if (amount <= 0) return true;
            if (string.IsNullOrWhiteSpace(itemID)) return false;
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

        private static int SaturatingAdd(int current, int amount)
        {
            if (amount <= 0) return current > 0 ? current : 0;
            if (current <= 0) return amount;
            return current > int.MaxValue - amount ? int.MaxValue : current + amount;
        }

        private static void MergeIntoCanonicalInventory(Dictionary<string, int> target, string itemID, int amount)
        {
            if (target == null || string.IsNullOrWhiteSpace(itemID) || amount <= 0) return;
            string normalized = NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(normalized)) return;

            string matchingKey = null;
            foreach (string key in target.Keys)
            {
                if (NormalizeItemID(key) == normalized)
                {
                    matchingKey = key;
                    break;
                }
            }

            if (matchingKey != null)
            {
                target[matchingKey] = SaturatingAdd(target[matchingKey], amount);
            }
            else
            {
                target[itemID.Trim()] = amount;
            }
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                var canonical = new Dictionary<string, int>();
                foreach (var pair in inventory)
                {
                    MergeIntoCanonicalInventory(canonical, pair.Key, pair.Value);
                }

                inventory.Clear();
                foreach (var pair in canonical)
                {
                    inventory[pair.Key] = pair.Value;
                }

                var save = SaveManager.Instance.CurrentSave;
                save.inventory ??= new List<InventoryItemEntry>();
                save.inventory.Clear();
                foreach (var pair in inventory)
                {
                    save.inventory.Add(new InventoryItemEntry
                    {
                        itemID = pair.Key,
                        amount = pair.Value
                    });
                }
            }
        }
    }
}

