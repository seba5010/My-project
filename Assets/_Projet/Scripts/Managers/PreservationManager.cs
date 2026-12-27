using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    public class PreservationManager : MonoBehaviour
    {
        public static PreservationManager Instance { get; private set; }

        public const long FreshServingWindowSeconds = 15 * 60;
        public const long ChilledLifetimeSeconds = 48 * 60 * 60;
        public const long FrozenLifetimeSeconds = 7 * 24 * 60 * 60;
        public const long ThawingDurationSeconds = 60;
        public const long ReheatedServingWindowSeconds = 15 * 60;
        public const int MaxReheatCount = 1;

        [Header("Configuración de Caducidad & Descomposición")]
        public bool enableSpoilage = true;
        [Tooltip("Intervalo en segundos para evaluar el deterioro a temperatura ambiente")]
        public float checkIntervalSeconds = 5f;
        [Tooltip("Multiplicador del ritmo de descomposición ambiental")]
        public float ambientSpoilageMultiplier = 1.0f;
        [Tooltip("Multiplicador de descomposición en refrigerador (0.1 = 90% más lento)")]
        public float refrigeratorDecayMultiplier = 0.1f;
        [Tooltip("Multiplicador de descomposición en ultracongelador (0.0 = Detenido al 100%)")]
        public float frozenDecayMultiplier = 0.0f;

        [Header("IDs Especiales de Conservación")]
        public string spoiledFoodID = "ing_comida_descompuesta";
        public string organicFertilizerID = "ing_fertilizante_organico";

        private float checkTimer = 0f;
        private Dictionary<string, float> activePerishableTimers = new Dictionary<string, float>();
        private List<ColdStorageItemEntry> coldStorage = new List<ColdStorageItemEntry>();
        private List<StoredPreparedDishEntry> storedDishes = new List<StoredPreparedDishEntry>();
        private SaveManager boundSaveManager;
        private bool inventoryEventsBound;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(this);
            }
        }

        private void OnEnable()
        {
            if (Instance == this)
            {
                BindSaveManager();
                BindInventoryEvents();
            }
        }

        private void OnDisable()
        {
            UnbindInventoryEvents();
            UnbindSaveManager();
        }

        private void OnDestroy()
        {
            UnbindInventoryEvents();
            UnbindSaveManager();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BindSaveManager();
            BindInventoryEvents();
            LoadColdStorageFromSave();
            ApplyOfflineSpoilage();
        }

        private void BindSaveManager()
        {
            SaveManager manager = SaveManager.ExistingInstance ?? SaveManager.Instance;
            if (boundSaveManager == manager) return;
            UnbindSaveManager();
            boundSaveManager = manager;
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame += HandleSaveLoaded;
            }
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
        }

        private void BindInventoryEvents()
        {
            if (inventoryEventsBound) return;
            GameEvents.OnInventoryUpdated += HandleInventoryUpdated;
            inventoryEventsBound = true;
        }

        private void UnbindInventoryEvents()
        {
            if (!inventoryEventsBound) return;
            GameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            inventoryEventsBound = false;
        }

        private void HandleInventoryUpdated(string itemID, int newCount)
        {
            if (newCount > 0 || string.IsNullOrEmpty(itemID)) return;
            PruneDepletedTimerForItem(itemID);
        }

        private void PruneDepletedTimerForItem(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return;
            if (!activePerishableTimers.ContainsKey(itemID)) return;
            // Si aún hay stock rastreado (p.ej. queda lote frío), se conserva el contador:
            // la antigüedad del lote frío se guarda en su entrada de cold storage.
            if (IsPerishableStillTracked(itemID)) return;
            activePerishableTimers.Remove(itemID);
        }

        private void HandleSaveLoaded(SaveData save)
        {
            LoadColdStorageFromSaveData(save);
            GameEvents.TriggerColdStorageUpdated();
        }

        /// <summary>
        /// Limpia las colecciones en memoria al iniciar una partida nueva para evitar
        /// heredar inventario frío o temporizadores de la sesión anterior.
        /// </summary>
        public void ResetForNewGame()
        {
            checkTimer = 0f;
            coldStorage.Clear();
            storedDishes.Clear();
            activePerishableTimers.Clear();
            GameEvents.TriggerColdStorageUpdated();
        }

        private void Update()
        {
            if (!enableSpoilage || Time.timeScale <= 0f) return;

            checkTimer += Time.deltaTime;
            if (checkTimer >= checkIntervalSeconds)
            {
                float delta = checkTimer;
                checkTimer = 0f;
                TickAmbientSpoilage(delta);
            }
        }

        private void LoadColdStorageFromSave()
        {
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            LoadColdStorageFromSaveData(save);
        }

        private void LoadColdStorageFromSaveData(SaveData save)
        {
            checkTimer = 0f;
            coldStorage.Clear();
            storedDishes.Clear();
            activePerishableTimers.Clear();

            if (save != null)
            {
                if (save.coldStorageInventory != null)
                {
                    foreach (var entry in save.coldStorageInventory)
                    {
                        if (entry == null || string.IsNullOrWhiteSpace(entry.itemID) || entry.amount <= 0) continue;
                        string norm = InventoryManager.NormalizeItemID(entry.itemID);
                        if (string.IsNullOrEmpty(norm)) continue;
                        var existing = coldStorage.Find(e => InventoryManager.NormalizeItemID(e.itemID) == norm && e.isFrozen == entry.isFrozen);
                        if (existing != null)
                        {
                            long sum = (long)existing.amount + entry.amount;
                            existing.amount = sum > int.MaxValue ? int.MaxValue : (int)sum;
                            if (entry.freshnessTimerSeconds > existing.freshnessTimerSeconds)
                                existing.freshnessTimerSeconds = entry.freshnessTimerSeconds;
                        }
                        else
                        {
                            // La misma partida puede cargarse desde OnLoadGame y Start.
                            // Fusionar sobre una copia evita sumar dos veces los duplicados.
                            coldStorage.Add(new ColdStorageItemEntry
                            {
                                itemID = entry.itemID,
                                amount = entry.amount,
                                isFrozen = entry.isFrozen,
                                storedTimestampSeconds = entry.storedTimestampSeconds,
                                freshnessTimerSeconds = entry.freshnessTimerSeconds
                            });
                        }
                    }
                }

                if (save.storedPreparedDishes != null)
                {
                    foreach (StoredPreparedDishEntry entry in save.storedPreparedDishes)
                    {
                        if (entry == null) continue;
                        storedDishes.Add(entry);
                        EvaluatePreparedDishState(entry, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                    }
                }

                if (save.perishableTrackers != null)
                {
                    foreach (var entry in save.perishableTrackers)
                    {
                        if (entry != null && !string.IsNullOrEmpty(entry.itemID))
                        {
                            activePerishableTimers[entry.itemID] = entry.freshnessTimerSeconds;
                        }
                    }
                }
            }
        }

        private static bool WouldLoseLastDish(string id, int amount)
        {
            var economy = Economy.EconomyManager.Instance;
            return economy != null && !Economy.OperatingCashConfirmation.CanSupplyDish(economy.Coins, id, amount)
                && Economy.OperatingCashConfirmation.CanSupplyDish(economy.Coins);
        }

        private void ApplyOfflineSpoilage()
        {
            if (!enableSpoilage) return;
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            long offlineSeconds = SaveManager.Instance.OfflineSecondsElapsed;
            if (offlineSeconds <= 60) return; // Ignore very small offline gaps

            // Graceful offline cap: maximum 3 batches spoil during long absence
            int maxSpoilOffline = 3;
            int spoiledCount = 0;

            if (InventoryManager.Instance != null)
            {
                var allItems = new List<KeyValuePair<string, int>>(InventoryManager.Instance.GetAllItems());
                foreach (var pair in allItems)
                {
                    IngredientSO ing = FindIngredient(pair.Key);
                    if (ing != null && ing.isPerishable && ing.preservationState == PreservationState.Ambiente)
                    {
                        float effectiveDecay = offlineSeconds * ambientSpoilageMultiplier;
                        if (effectiveDecay >= ing.shelfLifeSeconds)
                        {
                            int spoilAmount = Mathf.Min(pair.Value, Mathf.Min(2, maxSpoilOffline - spoiledCount));
                            if (spoilAmount <= 0) break;
                            while (spoilAmount > 0 && WouldLoseLastDish(pair.Key, spoilAmount)) spoilAmount--;
                            if (spoilAmount == 0 || !InventoryManager.Instance.RemoveItem(pair.Key, spoilAmount)) continue;
                            InventoryManager.Instance.AddItem(spoiledFoodID, spoilAmount);
                            spoiledCount += spoilAmount;
                            if (spoiledCount >= maxSpoilOffline) break;
                        }
                    }
                }
            }

            if (spoiledCount > 0)
            {
#if UNITY_EDITOR
                Debug.Log($"[PreservationManager] Offline spoilage: {spoiledCount} perecederos caducaron mientras estabas fuera.");
#endif
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"⚠️ {spoiledCount} alimentos caducaron por falta de frío.", Vector3.up * 1.5f, Color.yellow);
            }
        }

        private void TickAmbientSpoilage(float deltaSeconds)
        {
            if (deltaSeconds <= 0f || InventoryManager.Instance == null) return;

            PruneDepletedPerishableTimers();

            var items = InventoryManager.Instance.GetAllItems();
            List<string> itemsToSpoil = null;

            foreach (var pair in items)
            {
                string itemID = pair.Key;
                if (pair.Value <= 0) continue;

                IngredientSO ing = FindIngredient(itemID);
                if (ing == null || !ing.isPerishable) continue;

                // Lavados resisten 1.5x más tiempo; refrigerados 10x; congelados infinitos
                float decayRate = ambientSpoilageMultiplier;
                if (ing.preservationState == PreservationState.Lavado)
                {
                    decayRate *= 0.65f; // +50% más de vida útil
                }
                else if (ing.preservationState == PreservationState.Refrigerado)
                {
                    decayRate *= refrigeratorDecayMultiplier;
                }
                else if (ing.preservationState == PreservationState.Congelado)
                {
                    decayRate *= frozenDecayMultiplier; // 0.0 (detenido)
                }

                if (decayRate <= 0.0001f) continue;

                if (!activePerishableTimers.ContainsKey(itemID))
                {
                    activePerishableTimers[itemID] = 0f;
                }

                activePerishableTimers[itemID] += deltaSeconds * decayRate;

                if (activePerishableTimers[itemID] >= ing.shelfLifeSeconds)
                {
                    if (itemsToSpoil == null) itemsToSpoil = new List<string>();
                    itemsToSpoil.Add(itemID);
                }
            }

            if (itemsToSpoil != null && itemsToSpoil.Count > 0)
            {
                string spoiledName = null;
                int spoiledKinds = 0;
                foreach (var spoilID in itemsToSpoil)
                {
                    activePerishableTimers[spoilID] = 0f;
                    int amountToSpoil = 1; // Spoil 1 unit per cycle
                    if (WouldLoseLastDish(spoilID, amountToSpoil)) continue;
                    if (InventoryManager.Instance.RemoveItem(spoilID, amountToSpoil))
                    {
                        InventoryManager.Instance.AddItem(spoiledFoodID, amountToSpoil);
                        GameEvents.TriggerFoodSpoiled(spoilID, amountToSpoil);
                        IngredientSO spoiledIng = FindIngredient(spoilID);
                        string displayName = spoiledIng != null && !string.IsNullOrWhiteSpace(spoiledIng.ingredientName)
                            ? spoiledIng.ingredientName
                            : spoilID;
                        if (spoiledKinds++ == 0) spoiledName = displayName;
#if UNITY_EDITOR
                        Debug.LogWarning($"[PreservationManager] {spoilID} caducó por estar a temperatura ambiente sin congelar/refrigerar.");
#endif
                    }
                    // Si el lote quedó agotado, se limpia su contador: la siguiente compra
                    // del mismo id no debe heredar la antigüedad de un lote ya consumido.
                    if (!IsPerishableStillTracked(spoilID)) activePerishableTimers.Remove(spoilID);
                }
                // Un solo aviso aunque se echen a perder varias cosas a la vez.
                var floating = FloatingTextManager.Instance;
                if (spoiledKinds > 0 && floating != null)
                    floating.Show("Se echó a perder: " + spoiledName + (spoiledKinds > 1 ? $" y {spoiledKinds - 1} más" : ""), Vector3.up * 1.2f, new Color(1f, 0.5f, 0.2f));
                SyncToSave();
            }
        }

        // ====================================================================
        // OPERACIONES DE LAVADO, CONGELACIÓN Y DESCONGELACIÓN
        // ====================================================================

        public bool WashIngredient(string rawIngredientID, int amount = 1)
        {
            if (string.IsNullOrEmpty(rawIngredientID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(rawIngredientID) < amount)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("No tienes suficientes ingredientes para lavar", Vector3.zero, Color.red);
                return false;
            }

            IngredientSO rawIng = FindIngredient(rawIngredientID);
            if (rawIng == null) return false;

            IngredientSO targetWashed = rawIng.washedVariant;
            if (targetWashed == null)
            {
                // Fallback convention: if target is already washed or no variant, cannot wash
                if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show("Este ingrediente no requiere lavado", Vector3.zero, Color.white);
                return false;
            }

            if (InventoryManager.Instance.GetItemCount(targetWashed.ingredientID) > int.MaxValue - amount) return false;
            if (InventoryManager.Instance.RemoveItem(rawIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetWashed.ingredientID, amount);

                // Reset freshness timer for washed variant (fresh start with +50% duration)
                activePerishableTimers[targetWashed.ingredientID] = 0f;

                // Hygiene & culinary reward
                if (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(5 * amount);
                GameEvents.TriggerFoodWashed(rawIngredientID, targetWashed.ingredientID, amount);
                if (FloatingTextManager.Instance is var floatingTextManagerRef3 && floatingTextManagerRef3 != null) floatingTextManagerRef3.Show($"✨ ¡{targetWashed.ingredientName} Lavado! (+Higiene & Frescura)", Vector3.up * 1.2f, new Color(0.2f, 0.8f, 1f));
                SyncToSave();
                return true;
            }

            return false;
        }

        public bool FreezeIngredient(string ingredientID, int amount = 1)
        {
            if (string.IsNullOrEmpty(ingredientID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(ingredientID) < amount)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("No tienes suficientes ingredientes", Vector3.zero, Color.red);
                return false;
            }

            IngredientSO ing = FindIngredient(ingredientID);
            if (ing == null) return false;

            IngredientSO targetFrozen = ing.frozenVariant;
            if (targetFrozen != null)
            {
                if (InventoryManager.Instance.GetItemCount(targetFrozen.ingredientID) > int.MaxValue - amount) return false;
                // Convert directly to frozen item variant
                if (InventoryManager.Instance.RemoveItem(ingredientID, amount))
                {
                    InventoryManager.Instance.AddItem(targetFrozen.ingredientID, amount);
                    activePerishableTimers.Remove(ingredientID);
                    activePerishableTimers[targetFrozen.ingredientID] = 0f; // Frozen stops decay

                    if (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(4 * amount);
                    GameEvents.TriggerFoodFrozen(ingredientID, targetFrozen.ingredientID, amount);
                    if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show($"❄️ ¡{targetFrozen.ingredientName} Congelado! (Preservación 100%)", Vector3.up * 1.2f, new Color(0.5f, 0.9f, 1f));
                    SyncToSave();
                    return true;
                }
            }
            else
            {
                // Put directly into Refrigerator/Freezer Cold Storage
                return StoreInColdStorage(ingredientID, amount, true);
            }

            return false;
        }

        public bool ThawIngredient(string frozenIngredientID, int amount = 1)
        {
            if (string.IsNullOrEmpty(frozenIngredientID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(frozenIngredientID) < amount)
            {
                return false;
            }

            IngredientSO frozenIng = FindIngredient(frozenIngredientID);
            if (frozenIng == null) return false;

            IngredientSO targetThawed = (frozenIng.thawedVariant != null ? frozenIng.thawedVariant : frozenIng.previousStage);
            if (targetThawed == null) return false;
            if (InventoryManager.Instance.GetItemCount(targetThawed.ingredientID) > int.MaxValue - amount) return false;

            if (InventoryManager.Instance.RemoveItem(frozenIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetThawed.ingredientID, amount);
                activePerishableTimers[targetThawed.ingredientID] = 0f; // Freshly thawed

                GameEvents.TriggerFoodThawed(frozenIngredientID, targetThawed.ingredientID, amount);
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"💧 {targetThawed.ingredientName} Descongelado listo para cocinar", Vector3.up * 1.2f, Color.white);
                SyncToSave();
                return true;
            }

            return false;
        }

        // Los contadores usan la clave real del inventario, no el alias solicitado.
        private static string InventoryKeyFor(InventoryManager inventory, string itemID)
        {
            string norm = InventoryManager.NormalizeItemID(itemID);
            foreach (string key in inventory.GetAllItems().Keys)
                if (InventoryManager.NormalizeItemID(key) == norm) return key;
            return itemID;
        }

        public bool StoreInColdStorage(string itemID, int amount = 1, bool asFrozen = true)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;
            string norm = InventoryManager.NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(norm)) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(itemID) < amount)
            {
                return false;
            }

            var existing = coldStorage.Find(e => InventoryManager.NormalizeItemID(e.itemID) == norm && e.isFrozen == asFrozen);
            if (existing != null && existing.amount > int.MaxValue - amount)
            {
                return false;
            }

            // Capturar antes de RemoveItem: al retirar del inventario puede dispararse
            // OnInventoryUpdated y podar el contador compartido si el stock ambiental llega a 0.
            itemID = InventoryKeyFor(InventoryManager.Instance, itemID);
            float timerAge = activePerishableTimers.TryGetValue(itemID, out float t) ? t : 0f;
            if (InventoryManager.Instance.RemoveItem(itemID, amount))
            {
                if (existing != null)
                {
                    existing.amount += amount;
                    if (timerAge > existing.freshnessTimerSeconds) existing.freshnessTimerSeconds = timerAge;
                }
                else
                {
                    coldStorage.Add(new ColdStorageItemEntry
                    {
                        itemID = itemID,
                        amount = amount,
                        isFrozen = asFrozen,
                        storedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        freshnessTimerSeconds = timerAge
                    });
                }

                // La refrigeración solo ralentiza la descomposición: se conserva la
                // antigüedad acumulada del lote para que guardarlo no reinicie su vida.
                // Además se guarda la antigüedad en la entrada fría para que, si una unidad
                // ambiental del mismo id caduca y resetea el contador compartido, el lote
                // frío no salga "fresco" al retirarlo.
                SyncToSave();
                GameEvents.TriggerColdStorageUpdated();
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"❄️ Guardado en Refrigerador (+Frío)", Vector3.up * 1.2f, Color.cyan);
                return true;
            }

            return false;
        }

        public bool RetrieveFromColdStorage(string itemID, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0 || InventoryManager.Instance == null) return false;
            string norm = InventoryManager.NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(norm)) return false;

            int totalAvailable = 0;
            var matching = new List<ColdStorageItemEntry>();
            foreach (var entry in coldStorage)
            {
                if (entry == null || entry.amount <= 0) continue;
                if (InventoryManager.NormalizeItemID(entry.itemID) != norm) continue;
                matching.Add(entry);
                totalAvailable = totalAvailable > int.MaxValue - entry.amount ? int.MaxValue : totalAvailable + entry.amount;
            }
            if (totalAvailable < amount) return false;

            var inventory = InventoryManager.Instance;
            if (inventory.GetItemCount(itemID) > int.MaxValue - amount) return false;

            int remaining = amount;
            foreach (var entry in matching)
            {
                if (remaining <= 0) break;
                int take = Mathf.Min(entry.amount, remaining);
                if (take <= 0) continue;
                if (!TryRetrieveFromColdEntry(entry, take)) return false;
                remaining -= take;
            }

            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"📦 Retirado del Refrigerador", Vector3.up * 1.2f, Color.white);
            return true;
        }

        private bool TryRetrieveFromColdEntry(ColdStorageItemEntry entry, int amount)
        {
            if (entry == null || amount <= 0 || entry.amount < amount || InventoryManager.Instance == null) return false;

            var inventory = InventoryManager.Instance;
            if (inventory.GetItemCount(entry.itemID) > int.MaxValue - amount) return false;

            // AddItem publica OnInventoryUpdated antes de retornar. Reservar antes
            // para que otro retiro desde un listener no use las mismas unidades.
            float coldAge = entry.freshnessTimerSeconds;
            entry.amount -= amount;
            if (!inventory.AddItem(entry.itemID, amount, out int added) || added != amount)
            {
                if (added > 0) inventory.RemoveItem(entry.itemID, added);
                entry.amount += amount;
                return false;
            }
            if (entry.amount == 0) coldStorage.Remove(entry);

            // El frío no reinicia el contador: al retirar se conserva la antigüedad
            // guardada del lote frío. Si el contador compartido actual es menor (p.ej.
            // fue reseteado por caducidad de otra unidad ambiental), se usa la mayor.
            string key = InventoryKeyFor(inventory, entry.itemID);
            if (!activePerishableTimers.TryGetValue(key, out float currentAge) || coldAge > currentAge)
                activePerishableTimers[key] = coldAge;

            SyncToSave();
            GameEvents.TriggerColdStorageUpdated();
            return true;
        }

        public bool RecycleSpoiledFoodToFertilizer(int spoiledRequired = 3)
        {
            if (InventoryManager.Instance == null) return false;
            if (InventoryManager.Instance.GetItemCount(spoiledFoodID) < spoiledRequired)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"Necesitas al menos {spoiledRequired}x comida descompuesta para compost", Vector3.zero, Color.yellow);
                return false;
            }

            if (InventoryManager.Instance.GetItemCount(organicFertilizerID) > int.MaxValue - 1) return false;
            if (InventoryManager.Instance.RemoveItem(spoiledFoodID, spoiledRequired))
            {
                InventoryManager.Instance.AddItem(organicFertilizerID, 1);
                if (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(15);
                if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show("🌱 ¡Compost Orgánico Creado! (+1 Fertilizante)", Vector3.up * 1.2f, new Color(0.4f, 0.9f, 0.3f));
                SyncToSave();
                return true;
            }

            return false;
        }

        public IReadOnlyList<ColdStorageItemEntry> GetColdStorageItems()
        {
            return coldStorage;
        }

        public IReadOnlyList<StoredPreparedDishEntry> GetStoredDishes()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (StoredPreparedDishEntry entry in storedDishes)
            {
                if (string.IsNullOrEmpty(entry.storageID)) entry.storageID = Guid.NewGuid().ToString("N");
                EvaluatePreparedDishState(entry, now);
            }
            return storedDishes;
        }

        public static PreparedDishState EvaluatePreparedDishState(StoredPreparedDishEntry entry, long nowUtcSeconds)
        {
            if (entry == null) return PreparedDishState.Expired;
            long now = Math.Max(1, nowUtcSeconds);
            long storedAt = entry.storedTimestampSeconds > 0 ? entry.storedTimestampSeconds : now;

            if (entry.preservationState == PreparedDishState.Legacy)
            {
                entry.preservationState = entry.isFrozen ? PreparedDishState.Frozen : PreparedDishState.Chilled;
                entry.stateChangedTimestampSeconds = storedAt;
            }
            if (entry.stateChangedTimestampSeconds <= 0) entry.stateChangedTimestampSeconds = storedAt;

            if (entry.preservationState == PreparedDishState.Thawing &&
                now - entry.stateChangedTimestampSeconds >= ThawingDurationSeconds)
            {
                entry.preservationState = PreparedDishState.Chilled;
                entry.isFrozen = false;
                entry.heatLevel = 0.2f;
                entry.stateChangedTimestampSeconds += ThawingDurationSeconds;
                entry.expiresAtTimestampSeconds = entry.stateChangedTimestampSeconds + ChilledLifetimeSeconds;
            }

            if (entry.expiresAtTimestampSeconds <= 0)
            {
                long lifetime = LifetimeFor(entry.preservationState);
                entry.expiresAtTimestampSeconds = lifetime > 0 ? entry.stateChangedTimestampSeconds + lifetime : now;
            }

            if (entry.preservationState != PreparedDishState.Expired && now >= entry.expiresAtTimestampSeconds)
            {
                entry.preservationState = PreparedDishState.Expired;
                entry.isFrozen = false;
                entry.heatLevel = 0f;
            }
            return entry.preservationState;
        }

        public static bool CanReheatPreparedDish(StoredPreparedDishEntry entry, long nowUtcSeconds)
        {
            PreparedDishState state = EvaluatePreparedDishState(entry, nowUtcSeconds);
            // El plato congelado debe descongelarse ANTES de recalentarlo.
            // La etapa Thawing tampoco cuenta como lista hasta que transcurran los 60 s.
            return entry != null && entry.reheatCount < MaxReheatCount && state == PreparedDishState.Chilled;
        }

        public bool BeginThawPreparedDish(StoredPreparedDishEntry entry, long nowUtcSeconds = 0)
        {
            long now = nowUtcSeconds > 0 ? nowUtcSeconds : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (entry == null || !storedDishes.Contains(entry) ||
                EvaluatePreparedDishState(entry, now) != PreparedDishState.Frozen) return false;
            entry.preservationState = PreparedDishState.Thawing;
            entry.isFrozen = false;
            entry.heatLevel = 0.05f;
            entry.stateChangedTimestampSeconds = now;
            entry.expiresAtTimestampSeconds = now + ThawingDurationSeconds + ChilledLifetimeSeconds;
            SyncToSave();
            return true;
        }

        public int DiscardExpiredPreparedDishes(long nowUtcSeconds = 0)
        {
            long now = nowUtcSeconds > 0 ? nowUtcSeconds : DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            int removed = storedDishes.RemoveAll(entry =>
                EvaluatePreparedDishState(entry, now) == PreparedDishState.Expired);
            if (removed > 0)
            {
                SyncToSave();
                GameEvents.TriggerColdStorageUpdated();
            }
            return removed;
        }

        private static long LifetimeFor(PreparedDishState state)
        {
            switch (state)
            {
                case PreparedDishState.Fresh: return FreshServingWindowSeconds;
                case PreparedDishState.Chilled: return ChilledLifetimeSeconds;
                case PreparedDishState.Frozen: return FrozenLifetimeSeconds;
                case PreparedDishState.Thawing: return ThawingDurationSeconds + ChilledLifetimeSeconds;
                case PreparedDishState.Reheated: return ReheatedServingWindowSeconds;
                default: return 0;
            }
        }

        // ====================================================================
        // CONSERVACIÓN & RECALENTAMIENTO DE PLATILLOS PREPARADOS
        // ====================================================================

        public bool StorePreparedDish(Cooking.DishInstance dish, bool asFrozen = false)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (dish == null || dish.recipeData == null || !dish.CanBeStored(now)) return false;

            // Retirar del mostrador de entrega si se encuentra en él
            if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null)
            {
                VillaDelChef.Restaurant.DeliveryCounter.Instance.TakeSpecificDish(dish);
            }

            var entry = new StoredPreparedDishEntry
            {
                storageID = Guid.NewGuid().ToString("N"),
                recipeID = dish.recipeData.recipeID,
                appliedDressingID = dish.appliedDressing != null ? dish.appliedDressing.ingredientID : "",
                dressingTipBonus = dish.dressingTipBonus,
                isFrozen = asFrozen,
                heatLevel = asFrozen ? 0.0f : 0.2f,
                storedTimestampSeconds = now,
                preservationState = asFrozen ? PreparedDishState.Frozen : PreparedDishState.Chilled,
                stateChangedTimestampSeconds = now,
                expiresAtTimestampSeconds = now + (asFrozen ? FrozenLifetimeSeconds : ChilledLifetimeSeconds),
                reheatCount = dish.reheatCount
            };

            storedDishes.Add(entry);
            SyncToSave();
            GameEvents.TriggerDishStoredInCold(entry);
            GameEvents.TriggerColdStorageUpdated();

            string modeLabel = asFrozen ? "🧊 Ultracongelador (Detenido al 100%)" : "❄️ Refrigerador (Frío listo para microondas)";
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"❄️ ¡{dish.recipeData.recipeName} guardado en {modeLabel}!", Vector3.up * 1.5f, Color.cyan);
#if UNITY_EDITOR
            Debug.Log($"[PreservationManager] Platillo {dish.recipeData.recipeName} conservado en frío exitosamente.");
#endif

            Destroy(dish.gameObject);
            return true;
        }

        public Cooking.DishInstance ReheatStoredDish(StoredPreparedDishEntry entry, Transform spawnPoint = null)
        {
            if (entry == null || !storedDishes.Contains(entry)) return null;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (!CanReheatPreparedDish(entry, now))
            {
                if (entry.preservationState == PreparedDishState.Expired)
                {
                    storedDishes.Remove(entry);
                    SyncToSave();
                    GameEvents.TriggerColdStorageUpdated();
                }
                return null;
            }

            // F21: Verificar que el mostrador de entrega tenga espacio ANTES de remover el plato del frío
            if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null && !VillaDelChef.Restaurant.DeliveryCounter.Instance.HasSpace())
            {
                Vector3 noticePos = spawnPoint != null ? spawnPoint.position :
                    (VillaDelChef.Restaurant.DeliveryCounter.Instance != null ? VillaDelChef.Restaurant.DeliveryCounter.Instance.transform.position + new Vector3(0f, 0.5f, 0f) : Vector3.zero);
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("⚠️ ¡Mostrador de entrega lleno! Libera un espacio primero.", noticePos, Color.yellow);
#if UNITY_EDITOR
                Debug.LogWarning("[PreservationManager] No se puede recalentar el platillo: el mostrador de entrega no tiene espacio disponible.");
#endif
                return null;
            }

            RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.recipeID}");
            if (recipe == null) return null;

            storedDishes.Remove(entry);
            SyncToSave();
            GameEvents.TriggerColdStorageUpdated();

            Vector3 spawnPos = spawnPoint != null ? spawnPoint.position :
                               (VillaDelChef.Restaurant.DeliveryCounter.Instance != null ? VillaDelChef.Restaurant.DeliveryCounter.Instance.transform.position + new Vector3(0f, 0.3f, 0f) : Vector3.zero);

            GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
            dishGO.transform.position = spawnPos;

            var newDish = dishGO.AddComponent<Cooking.DishInstance>();
            newDish.Setup(recipe);
            newDish.reheatCount = entry.reheatCount;

            if (!string.IsNullOrEmpty(entry.appliedDressingID))
            {
                IngredientSO dressing = Resources.Load<IngredientSO>($"Ingredients/{entry.appliedDressingID}");
                if (dressing != null)
                {
                    newDish.ApplyDressing(dressing);
                }
            }

            newDish.ReheatDish(); // Restaura volutas de vapor, color dorado/caliente y salto jugoso

            if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null && VillaDelChef.Restaurant.DeliveryCounter.Instance.HasSpace())
            {
                VillaDelChef.Restaurant.DeliveryCounter.Instance.AddDish(newDish);
            }

            GameEvents.TriggerDishReheated(recipe, entry.isFrozen);
            if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show($"♨️ ¡{recipe.recipeName} Recalentado al Vapor!", spawnPos + Vector3.up * 1.0f, new Color(1f, 0.65f, 0.2f));

            return newDish;
        }

        public bool QuickDefrostInMicrowave(string frozenIngredientID, int amount = 1)
        {
            if (string.IsNullOrEmpty(frozenIngredientID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(frozenIngredientID) < amount) return false;

            IngredientSO frozenIng = FindIngredient(frozenIngredientID);
            if (frozenIng == null) return false;

            IngredientSO targetThawed = (frozenIng.thawedVariant != null ? frozenIng.thawedVariant : frozenIng.previousStage);
            if (targetThawed == null)
            {
                string baseId = frozenIngredientID.Replace("_congelado", "").Replace("_congelada", "");
                targetThawed = FindIngredient(baseId);
                if (targetThawed == null)
                {
                    if (baseId.Contains("vacuno")) targetThawed = (FindIngredient("ing_carne_vacuno") is var ingredientSORef2 && ingredientSORef2 != null ? ingredientSORef2 : FindIngredient("ing_meat"));
                    else if (baseId.Contains("cerdo")) targetThawed = FindIngredient("ing_carne_cerdo");
                    else if (baseId.Contains("pollo")) targetThawed = FindIngredient("ing_carne_pollo");
                    else if (baseId.Contains("papa")) targetThawed = (FindIngredient("ing_potato") is var ingredientSORef3 && ingredientSORef3 != null ? ingredientSORef3 : FindIngredient("ing_papa"));
                    else if (baseId.Contains("lettuce")) targetThawed = (FindIngredient("ing_lettuce_cosechada") is var ingredientSORef4 && ingredientSORef4 != null ? ingredientSORef4 : FindIngredient("ing_lettuce"));
                }
            }
            if (targetThawed == null) return false;
            if (InventoryManager.Instance.GetItemCount(targetThawed.ingredientID) > int.MaxValue - amount) return false;

            if (InventoryManager.Instance.RemoveItem(frozenIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetThawed.ingredientID, amount);
                activePerishableTimers[targetThawed.ingredientID] = 0f;

                GameEvents.TriggerFoodDefrostedInMicrowave(frozenIngredientID, targetThawed.ingredientID);
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"⚡ ¡{targetThawed.ingredientName} Descongelado!", Vector3.up * 1.2f, new Color(0.2f, 0.9f, 1f));
                SyncToSave();
                return true;
            }

            return false;
        }

        public bool HasStoredDish(string id){foreach(var e in GetStoredDishes())if(e.storageID==id&&e.preservationState!=PreparedDishState.Expired)return true;return false;}
        public bool TryTakeStoredDishForProduction(string id,out StoredPreparedDishEntry entry)
        {
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();GetStoredDishes();entry=storedDishes.Find(e=>e.storageID==id);if(!CanReheatPreparedDish(entry,now)){entry=null;return false;}
            // CanReheatPreparedDish rechaza congelados y descongelación incompleta.
            storedDishes.Remove(entry);SyncToSave();if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();GameEvents.TriggerColdStorageUpdated();return true;
        }
        public bool HasColdItem(string id,bool frozen,int amount){string norm=InventoryManager.NormalizeItemID(id);return !string.IsNullOrEmpty(norm)&&coldStorage.Exists(e=>InventoryManager.NormalizeItemID(e.itemID)==norm&&e.isFrozen==frozen&&e.amount>=amount);}
        public bool RetrieveColdItemForProduction(string id,bool frozen,int amount)
        {
            if(InventoryManager.Instance==null||amount<=0)return false;
            string norm=InventoryManager.NormalizeItemID(id);
            if(string.IsNullOrEmpty(norm))return false;
            var e=coldStorage.Find(x=>InventoryManager.NormalizeItemID(x.itemID)==norm&&x.isFrozen==frozen&&x.amount>=amount);
            if(!TryRetrieveFromColdEntry(e,amount))return false;
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            return true;
        }
        public void NotifyProductionOutput(Cooking.ApplianceOperationKind kind,string source,string target,int amount,bool awardExperience=true)
        {
            activePerishableTimers[target]=0;
            switch(kind){case Cooking.ApplianceOperationKind.Wash:if(awardExperience){ if (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(5*amount); }GameEvents.TriggerFoodWashed(source,target,amount);break;
            case Cooking.ApplianceOperationKind.Freeze:if(awardExperience){ if (ProgressionManager.Instance is var progressionManagerRef2 && progressionManagerRef2 != null) progressionManagerRef2.AddExperience(4*amount); }GameEvents.TriggerFoodFrozen(source,target,amount);break;
            case Cooking.ApplianceOperationKind.Defrost:GameEvents.TriggerFoodThawed(source,target,amount);break;}
            SyncToSave();if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
        }

        internal static IngredientSO ResolveIngredientByIdOrAlias(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;
            IngredientSO direct = Resources.Load<IngredientSO>($"Ingredients/{itemID}");
            if (direct != null) return direct;

            string norm = InventoryManager.NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(norm)) return null;
            foreach (IngredientSO candidate in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if (candidate != null && InventoryManager.NormalizeItemID(candidate.ingredientID) == norm)
                    return candidate;
            }
            return null;
        }

        private IngredientSO FindIngredient(string itemID) => ResolveIngredientByIdOrAlias(itemID);

        /// <summary>
        /// ¿El identificador sigue existiendo, sea en inventario o conservado en frío?
        /// Los lotes refrigerados conservan su contador de antigüedad y no deben purgarse.
        /// </summary>
        private bool IsPerishableStillTracked(string itemID)
        {
            if (InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount(itemID) > 0) return true;
            string norm = InventoryManager.NormalizeItemID(itemID);
            if (string.IsNullOrEmpty(norm)) return false;
            return coldStorage.Exists(entry => InventoryManager.NormalizeItemID(entry.itemID) == norm && entry.amount > 0);
        }

        /// <summary>
        /// Limpia los contadores de perecederos cuyo stock llegó a cero (consumido o
        /// caducado) para que la siguiente compra del mismo id no se eche a perder antes
        /// de tiempo heredando la antigüedad de un lote agotado.
        /// </summary>
        private void PruneDepletedPerishableTimers()
        {
            if (activePerishableTimers.Count == 0) return;

            List<string> depletedIDs = null;
            foreach (var pair in activePerishableTimers)
            {
                if (IsPerishableStillTracked(pair.Key)) continue;
                if (depletedIDs == null) depletedIDs = new List<string>();
                depletedIDs.Add(pair.Key);
            }

            if (depletedIDs == null) return;
            foreach (string id in depletedIDs) activePerishableTimers.Remove(id);
        }

        public void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                if (save.coldStorageInventory == null)
                {
                    save.coldStorageInventory = new List<ColdStorageItemEntry>();
                }
                save.coldStorageInventory.Clear();
                save.coldStorageInventory.AddRange(coldStorage);

                if (save.storedPreparedDishes == null)
                {
                    save.storedPreparedDishes = new List<StoredPreparedDishEntry>();
                }
                save.storedPreparedDishes.Clear();
                save.storedPreparedDishes.AddRange(storedDishes);

                if (save.perishableTrackers == null)
                {
                    save.perishableTrackers = new List<PerishableTrackerEntry>();
                }
                save.perishableTrackers.Clear();
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                foreach (var pair in activePerishableTimers)
                {
                    save.perishableTrackers.Add(new PerishableTrackerEntry
                    {
                        itemID = pair.Key,
                        freshnessTimerSeconds = pair.Value,
                        lastUpdateTimestampSeconds = now
                    });
                }
            }
        }
    }
}

