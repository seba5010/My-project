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

        private void Start()
        {
            LoadColdStorageFromSave();
            ApplyOfflineSpoilage();
        }

        private void Update()
        {
            if (!enableSpoilage) return;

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
            coldStorage.Clear();
            storedDishes.Clear();
            activePerishableTimers.Clear();

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                if (save.coldStorageInventory != null)
                {
                    coldStorage.AddRange(save.coldStorageInventory);
                }

                if (save.storedPreparedDishes != null)
                {
                    storedDishes.AddRange(save.storedPreparedDishes);
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    foreach (StoredPreparedDishEntry entry in storedDishes)
                    {
                        EvaluatePreparedDishState(entry, now);
                    }
                }

                if (save.perishableTrackers != null)
                {
                    foreach (var entry in save.perishableTrackers)
                    {
                        activePerishableTimers[entry.itemID] = entry.freshnessTimerSeconds;
                    }
                }
            }
        }

        private void ApplyOfflineSpoilage()
        {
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
                            int spoilAmount = Mathf.Min(pair.Value, 2);
                            InventoryManager.Instance.RemoveItem(pair.Key, spoilAmount);
                            InventoryManager.Instance.AddItem(spoiledFoodID, spoilAmount);
                            spoiledCount += spoilAmount;
                            if (spoiledCount >= maxSpoilOffline) break;
                        }
                    }
                }
            }

            if (spoiledCount > 0)
            {
                Debug.Log($"[PreservationManager] Offline spoilage: {spoiledCount} perecederos caducaron mientras estabas fuera.");
                FloatingTextManager.Instance?.Show($"⚠️ {spoiledCount} alimentos caducaron por falta de frío.", Vector3.up * 1.5f, Color.yellow);
            }
        }

        private void TickAmbientSpoilage(float deltaSeconds)
        {
            if (InventoryManager.Instance == null) return;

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
                foreach (var spoilID in itemsToSpoil)
                {
                    activePerishableTimers[spoilID] = 0f;
                    int amountToSpoil = 1; // Spoil 1 unit per cycle
                    if (InventoryManager.Instance.RemoveItem(spoilID, amountToSpoil))
                    {
                        InventoryManager.Instance.AddItem(spoiledFoodID, amountToSpoil);
                        GameEvents.TriggerFoodSpoiled(spoilID, amountToSpoil);
                        FloatingTextManager.Instance?.Show($"⚠️ 1x {spoilID} caducó a temp. ambiente", Vector3.up * 1.2f, new Color(1f, 0.5f, 0.2f));
                        Debug.LogWarning($"[PreservationManager] {spoilID} caducó por estar a temperatura ambiente sin congelar/refrigerar.");
                    }
                }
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
                FloatingTextManager.Instance?.Show("No tienes suficientes ingredientes para lavar", Vector3.zero, Color.red);
                return false;
            }

            IngredientSO rawIng = FindIngredient(rawIngredientID);
            if (rawIng == null) return false;

            IngredientSO targetWashed = rawIng.washedVariant;
            if (targetWashed == null)
            {
                // Fallback convention: if target is already washed or no variant, cannot wash
                FloatingTextManager.Instance?.Show("Este ingrediente no requiere lavado", Vector3.zero, Color.white);
                return false;
            }

            if (InventoryManager.Instance.RemoveItem(rawIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetWashed.ingredientID, amount);

                // Reset freshness timer for washed variant (fresh start with +50% duration)
                activePerishableTimers[targetWashed.ingredientID] = 0f;

                // Hygiene & culinary reward
                ProgressionManager.Instance?.AddExperience(5 * amount);
                GameEvents.TriggerFoodWashed(rawIngredientID, targetWashed.ingredientID, amount);
                FloatingTextManager.Instance?.Show($"✨ ¡{targetWashed.ingredientName} Lavado! (+Higiene & Frescura)", Vector3.up * 1.2f, new Color(0.2f, 0.8f, 1f));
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
                FloatingTextManager.Instance?.Show("No tienes suficientes ingredientes", Vector3.zero, Color.red);
                return false;
            }

            IngredientSO ing = FindIngredient(ingredientID);
            if (ing == null) return false;

            IngredientSO targetFrozen = ing.frozenVariant;
            if (targetFrozen != null)
            {
                // Convert directly to frozen item variant
                if (InventoryManager.Instance.RemoveItem(ingredientID, amount))
                {
                    InventoryManager.Instance.AddItem(targetFrozen.ingredientID, amount);
                    activePerishableTimers.Remove(ingredientID);
                    activePerishableTimers[targetFrozen.ingredientID] = 0f; // Frozen stops decay

                    ProgressionManager.Instance?.AddExperience(4 * amount);
                    GameEvents.TriggerFoodFrozen(ingredientID, targetFrozen.ingredientID, amount);
                    FloatingTextManager.Instance?.Show($"❄️ ¡{targetFrozen.ingredientName} Congelado! (Preservación 100%)", Vector3.up * 1.2f, new Color(0.5f, 0.9f, 1f));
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

            IngredientSO targetThawed = frozenIng.thawedVariant ?? frozenIng.previousStage;
            if (targetThawed == null) return false;

            if (InventoryManager.Instance.RemoveItem(frozenIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetThawed.ingredientID, amount);
                activePerishableTimers[targetThawed.ingredientID] = 0f; // Freshly thawed

                GameEvents.TriggerFoodThawed(frozenIngredientID, targetThawed.ingredientID, amount);
                FloatingTextManager.Instance?.Show($"💧 {targetThawed.ingredientName} Descongelado listo para cocinar", Vector3.up * 1.2f, Color.white);
                SyncToSave();
                return true;
            }

            return false;
        }

        public bool StoreInColdStorage(string itemID, int amount = 1, bool asFrozen = true)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(itemID) < amount)
            {
                return false;
            }

            if (InventoryManager.Instance.RemoveItem(itemID, amount))
            {
                var existing = coldStorage.Find(e => e.itemID == itemID && e.isFrozen == asFrozen);
                if (existing != null)
                {
                    existing.amount += amount;
                }
                else
                {
                    coldStorage.Add(new ColdStorageItemEntry
                    {
                        itemID = itemID,
                        amount = amount,
                        isFrozen = asFrozen,
                        storedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                    });
                }

                activePerishableTimers.Remove(itemID);
                SyncToSave();
                GameEvents.TriggerColdStorageUpdated();
                FloatingTextManager.Instance?.Show($"❄️ Guardado en Refrigerador (+Frío)", Vector3.up * 1.2f, Color.cyan);
                return true;
            }

            return false;
        }

        public bool RetrieveFromColdStorage(string itemID, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemID) || amount <= 0) return false;

            var existing = coldStorage.Find(e => e.itemID == itemID);
            if (existing == null || existing.amount < amount) return false;

            existing.amount -= amount;
            if (existing.amount <= 0)
            {
                coldStorage.Remove(existing);
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.AddItem(itemID, amount);
                activePerishableTimers[itemID] = 0f; // Fresh when retrieved
            }

            SyncToSave();
            GameEvents.TriggerColdStorageUpdated();
            FloatingTextManager.Instance?.Show($"📦 Retirado del Refrigerador", Vector3.up * 1.2f, Color.white);
            return true;
        }

        public bool RecycleSpoiledFoodToFertilizer(int spoiledRequired = 3)
        {
            if (InventoryManager.Instance == null) return false;
            if (InventoryManager.Instance.GetItemCount(spoiledFoodID) < spoiledRequired)
            {
                FloatingTextManager.Instance?.Show($"Necesitas al menos {spoiledRequired}x comida descompuesta para compost", Vector3.zero, Color.yellow);
                return false;
            }

            if (InventoryManager.Instance.RemoveItem(spoiledFoodID, spoiledRequired))
            {
                InventoryManager.Instance.AddItem(organicFertilizerID, 1);
                ProgressionManager.Instance?.AddExperience(15);
                FloatingTextManager.Instance?.Show("🌱 ¡Compost Orgánico Creado! (+1 Fertilizante)", Vector3.up * 1.2f, new Color(0.4f, 0.9f, 0.3f));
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
            return entry != null && entry.reheatCount < MaxReheatCount &&
                   (state == PreparedDishState.Chilled || state == PreparedDishState.Frozen ||
                    state == PreparedDishState.Thawing);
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
            FloatingTextManager.Instance?.Show($"❄️ ¡{dish.recipeData.recipeName} guardado en {modeLabel}!", Vector3.up * 1.5f, Color.cyan);
            Debug.Log($"[PreservationManager] Platillo {dish.recipeData.recipeName} conservado en frío exitosamente.");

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
                FloatingTextManager.Instance?.Show("⚠️ ¡Mostrador de entrega lleno! Libera un espacio primero.", noticePos, Color.yellow);
                Debug.LogWarning("[PreservationManager] No se puede recalentar el platillo: el mostrador de entrega no tiene espacio disponible.");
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
            FloatingTextManager.Instance?.Show($"♨️ ¡{recipe.recipeName} Recalentado al Vapor!", spawnPos + Vector3.up * 1.0f, new Color(1f, 0.65f, 0.2f));

            return newDish;
        }

        public bool QuickDefrostInMicrowave(string frozenIngredientID, int amount = 1)
        {
            if (string.IsNullOrEmpty(frozenIngredientID) || amount <= 0) return false;
            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount(frozenIngredientID) < amount) return false;

            IngredientSO frozenIng = FindIngredient(frozenIngredientID);
            if (frozenIng == null) return false;

            IngredientSO targetThawed = frozenIng.thawedVariant ?? frozenIng.previousStage;
            if (targetThawed == null)
            {
                string baseId = frozenIngredientID.Replace("_congelado", "").Replace("_congelada", "");
                targetThawed = FindIngredient(baseId);
                if (targetThawed == null)
                {
                    if (baseId.Contains("vacuno")) targetThawed = FindIngredient("ing_carne_vacuno") ?? FindIngredient("ing_meat");
                    else if (baseId.Contains("cerdo")) targetThawed = FindIngredient("ing_carne_cerdo");
                    else if (baseId.Contains("pollo")) targetThawed = FindIngredient("ing_carne_pollo");
                    else if (baseId.Contains("papa")) targetThawed = FindIngredient("ing_potato") ?? FindIngredient("ing_papa");
                    else if (baseId.Contains("lettuce")) targetThawed = FindIngredient("ing_lettuce_cosechada") ?? FindIngredient("ing_lettuce");
                }
            }
            if (targetThawed == null) return false;

            if (InventoryManager.Instance.RemoveItem(frozenIngredientID, amount))
            {
                InventoryManager.Instance.AddItem(targetThawed.ingredientID, amount);
                activePerishableTimers[targetThawed.ingredientID] = 0f;

                GameEvents.TriggerFoodDefrostedInMicrowave(frozenIngredientID, targetThawed.ingredientID);
                FloatingTextManager.Instance?.Show($"⚡ ¡{targetThawed.ingredientName} Descongelado!", Vector3.up * 1.2f, new Color(0.2f, 0.9f, 1f));
                SyncToSave();
                return true;
            }

            return false;
        }

        public bool HasStoredDish(string id){foreach(var e in GetStoredDishes())if(e.storageID==id&&e.preservationState!=PreparedDishState.Expired)return true;return false;}
        public bool TryTakeStoredDishForProduction(string id,out StoredPreparedDishEntry entry)
        {
            long now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();GetStoredDishes();entry=storedDishes.Find(e=>e.storageID==id);if(!CanReheatPreparedDish(entry,now)){entry=null;return false;}
            if(entry.preservationState==PreparedDishState.Frozen){entry.preservationState=PreparedDishState.Thawing;entry.stateChangedTimestampSeconds=now;}
            storedDishes.Remove(entry);SyncToSave();SaveManager.Instance?.MarkDirty();GameEvents.TriggerColdStorageUpdated();return true;
        }
        public bool HasColdItem(string id,bool frozen,int amount)=>coldStorage.Exists(e=>e.itemID==id&&e.isFrozen==frozen&&e.amount>=amount);
        public bool RetrieveColdItemForProduction(string id,bool frozen,int amount)
        {
            if(InventoryManager.Instance==null||amount<=0)return false;
            var e=coldStorage.Find(x=>x.itemID==id&&x.isFrozen==frozen&&x.amount>=amount);if(e==null)return false;
            e.amount-=amount;if(e.amount==0)coldStorage.Remove(e);
            InventoryManager.Instance.AddItem(id,amount);activePerishableTimers[id]=0;SyncToSave();SaveManager.Instance?.MarkDirty();GameEvents.TriggerColdStorageUpdated();return true;
        }
        public void NotifyProductionOutput(Cooking.ApplianceOperationKind kind,string source,string target,int amount,bool awardExperience=true)
        {
            activePerishableTimers[target]=0;
            switch(kind){case Cooking.ApplianceOperationKind.Wash:if(awardExperience)ProgressionManager.Instance?.AddExperience(5*amount);GameEvents.TriggerFoodWashed(source,target,amount);break;
            case Cooking.ApplianceOperationKind.Freeze:if(awardExperience)ProgressionManager.Instance?.AddExperience(4*amount);GameEvents.TriggerFoodFrozen(source,target,amount);break;
            case Cooking.ApplianceOperationKind.Defrost:GameEvents.TriggerFoodThawed(source,target,amount);break;}
            SyncToSave();SaveManager.Instance?.MarkDirty();
        }

        private IngredientSO FindIngredient(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;
            return Resources.Load<IngredientSO>($"Ingredients/{itemID}");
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

