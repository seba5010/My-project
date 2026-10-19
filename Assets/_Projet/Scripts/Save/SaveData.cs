using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Save
{
    [Serializable]
    public class InventoryItemEntry
    {
        public string itemID;
        public int amount;
    }

    [Serializable]
    public class PlacedFurnitureData
    {
        public string furnitureID;
        public int gridX;
        public int gridY;
        public int rotationDegrees;
        public bool isDirty = false;
        public string instanceID = "";
        public string surfaceHostID = "";
        public int surfaceSlot = -1;
    }

    [Serializable]
    public class CookingStationSaveEntry
    {
        public string instanceID = "";
        public string stationID;
        public int gridX;
        public int gridY;
        public string currentRecipeID;
        public float currentTimer;
        public float totalTimer;
        public bool isCooking;
        public bool isReadyToCollect;
        public bool isBurnt;
        public float readyElapsed;
        public float collectionGraceSeconds;
        public long startTimestampSeconds;
        public long finishTimestampSeconds;
    }

    [Serializable]
    public class ReadyDishSaveEntry
    {
        public string recipeID;
        public string appliedDressingID;
        public float dressingTipBonus;
        public float heatLevel = 1.0f;
        public int slotIndex;
        public bool kitchenMasteryCredited;
    }

    [Serializable]
    public class RecipeMasteryEntry
    {
        public string recipeID;
        public int completedBatches;
        public int successfulServings;
        public int preparationCount;
        public int masteryStars;
    }

    [Serializable]
    public class CropPlotData
    {
        public int plotIndex;
        public int gridX;
        public int gridY;
        public string cropID;
        public long plantTimestampSeconds;
        public bool isPlanted;
        public bool isFertilized;
    }

    [Serializable]
    public class QuestSaveData
    {
        public string questID;
        public int currentProgress;
        public bool isCompleted;

        // Merchant fields (Phase 2+)
        public string merchantID = "";
        public int relationshipChange = 0;
        public int merchantArcProgress = 0;

        /// <summary>
        /// Si la misión de arco fue aceptada por el jugador (las de arco ya no se
        /// auto-activan al arrancar; se aceptan desde el puesto del comerciante).
        /// Las misiones laterales no usan este campo (siempre activas).
        /// </summary>
        public bool isAccepted = false;
    }

    [Serializable]
    public class VendorStockSaveEntry
    {
        public string itemID;
        public int currentStock;
    }

    [Serializable]
    public class VendorSaveData
    {
        public string vendorID;
        public long nextRestockTimestampSeconds;
        public List<VendorStockSaveEntry> stock = new List<VendorStockSaveEntry>();
    }

    [Serializable]
    public class CraftingStationSaveEntry
    {
        public string instanceID = "";
        public string stationID;
        public string stationType;
        public float totalDuration;
        public int gridX;
        public int gridY;
        public string currentCraftID;
        public float remainingTime;
        public bool isReadyToCollect;
        public bool isBurnt;
        public float readyElapsed;
        public float collectionGraceSeconds;
        public long craftFinishTimestampSeconds;
        public long craftStartTimestampSeconds;
    }

    [Serializable]
    public class ColdStorageItemEntry
    {
        public string itemID;
        public int amount;
        public bool isFrozen; // true = ultracongelado (freezer), false = refrigerado
        public long storedTimestampSeconds;
    }

    [Serializable]
    public class StoredPreparedDishEntry
    {
        public string storageID;
        public string recipeID;
        public string appliedDressingID;
        public float dressingTipBonus;
        public bool isFrozen; // true = ultracongelado (freezer), false = refrigerado
        public float heatLevel; // 1.0 = recién hecho caliente, 0.0 = frío
        public long storedTimestampSeconds;
    }

    [Serializable]
    public class ApplianceJobSaveEntry
    {
        public string instanceID = "";
        public int gridX,gridY,kind,action,amount;
        public string family,operationID,name,inputID,outputID,recipeID;
        public float totalSeconds;
        public long finishUtc;
        public bool isReady;
        public StoredPreparedDishEntry preparedDish;
    }
    [Serializable]
    public class PerishableTrackerEntry
    {
        public string itemID;
        public float freshnessTimerSeconds;
        public long lastUpdateTimestampSeconds;
    }

    [Serializable]
    public class SaveData
    {
        public int saveVersion = 7;
        public List<string> kitchenToolsOwned = new List<string>();
        public List<InventoryItemEntry> kitchenToolUses = new List<InventoryItemEntry>();
        public int kitchenWasteCount;

        // Player stats
        public int coins = 250;
        public int experience = 0;
        public int level = 1;
        public int reputation = 10;

        // Day / Night Cycle (15 real minutes per full day)
        public int currentDay = 1;
        public float dayTimeSeconds = 337.5f; // 09:00 AM initial time (Pleno Día Soleado)

        // World Clock (Minutes 0..1439, Day 1..N)
        public int gameTimeMinutes = 540; // 09:00 AM inicial (Pleno Día Soleado)
        public int gameDay = 1;
        public List<string> dailyMenuSpecialRecipeIDs = new List<string>();

        // Session & Progression State
        public bool hasStartedGame = false;
        public bool starterItemsGranted = false;

        // Phase 7: Prologue, Character Identity & Restaurant Operation
        public string playerName = "";
        public string selectedPlayerCharacterID = "";
        public VillaDelChef.ScriptableObjects.CharacterOutfit selectedChefOutfit = VillaDelChef.ScriptableObjects.CharacterOutfit.ChefBlack;
        public bool playerCharacterLocked = false;
        public bool prologueCompleted = false;
        public int prologueStep = 0;
        public string selectedHelperCharacterID = "";
        public VillaDelChef.ScriptableObjects.CharacterOutfit helperChefOutfit = VillaDelChef.ScriptableObjects.CharacterOutfit.ChefWhite;
        public bool helperIntroTriggered = false;
        public bool helperSelectionSkipped = false;
        public int customersServedTotal = 0;
        public bool restaurantOpen = false;

        // Phase 2+: Merchant relationship tracking
        [SerializeField] public Dictionary<string, int> merchantRelationships = new Dictionary<string, int>();
        [SerializeField] public Dictionary<string, int> merchantStoryChapters = new Dictionary<string, int>();
        public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;

        // Inventory
        public List<InventoryItemEntry> inventory = new List<InventoryItemEntry>();

        // Phone / VillaPhone
        public List<VillaDelChef.Phone.PhoneShopOrder> phoneShopOrders = new List<VillaDelChef.Phone.PhoneShopOrder>();
        public List<VillaDelChef.Phone.PhoneChatMessage> phoneChatMessages = new List<VillaDelChef.Phone.PhoneChatMessage>();
        // M4 Manual del Telefono: carrito de compras multi-producto (se cobra una sola vez al confirmar).
        public List<VillaDelChef.Phone.PhoneCartLine> phoneCartItems = new List<VillaDelChef.Phone.PhoneCartLine>();

        // Food Preservation & Cold Storage
        public List<ColdStorageItemEntry> coldStorageInventory = new List<ColdStorageItemEntry>();
        public List<StoredPreparedDishEntry> storedPreparedDishes = new List<StoredPreparedDishEntry>();
        public List<PerishableTrackerEntry> perishableTrackers = new List<PerishableTrackerEntry>();

        // Recipes unlocked
        public List<string> unlockedRecipes = new List<string>();

        // Placed Furniture & Layout
        public bool hasSavedFurnitureLayout = false;
        public List<PlacedFurnitureData> placedFurniture = new List<PlacedFurnitureData>();
        public List<string> pendingFurnitureToPlace = new List<string>();

        // Kitchen Live Stations & Delivery Counter
        public List<CookingStationSaveEntry> activeCookingStations = new List<CookingStationSaveEntry>();
        public List<ReadyDishSaveEntry> deliveryCounterDishes = new List<ReadyDishSaveEntry>();
        public List<ReadyDishSaveEntry> kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
        public List<RecipeMasteryEntry> recipeMastery = new List<RecipeMasteryEntry>();

        // Crop plots
        public List<CropPlotData> cropPlots = new List<CropPlotData>();

        // Quests
        public List<QuestSaveData> quests = new List<QuestSaveData>();

        // Vendors (NPC shops stock and restock timestamps)
        public List<VendorSaveData> vendors = new List<VendorSaveData>();

        // Crafting stations
        public List<ApplianceJobSaveEntry> applianceJobs = new List<ApplianceJobSaveEntry>();
        public List<CraftingStationSaveEntry> craftingStations = new List<CraftingStationSaveEntry>();

        // Villa Expansions Unlocked
        public List<string> unlockedExpansions = new List<string>();

        // Tutorial
        public bool tutorialCompleted = false;
        public int tutorialStep = 0;

        // Meta & Timestamps
        public long lastSaveTimestampSeconds;
        public int targetFrameRate = 60;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;
    }
}

