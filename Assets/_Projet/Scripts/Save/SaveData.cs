using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Restaurant;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Narrative;

namespace VillaDelChef.Save
{
    /// <summary>Movimiento del Banco Patito: positivo entra al banco, negativo se deposita en la caja.</summary>
    [System.Serializable]
    public class BankMovementSaveEntry
    {
        public int day;
        public string label = "";
        public int amount;
    }

    /// <summary>
    /// Cuentas de luz, agua y gas. Las listas llevan pesos por cada tipo de gasto, en el orden de <c>GastoDeCasa</c>.
    /// </summary>
    [Serializable]
    public class UtilityBillsSaveEntry
    {
        public List<int> uso = new List<int>();       // lo gastado desde la última boleta
        public List<int> porPagar = new List<int>();  // la boleta que está esperando pago
        public int diasContados = 0;  // días trabajados desde la última boleta
        public int ultimoDia = 0;     // último día trabajado que ya se contó
        public int diasAtraso = 0;    // días trabajados con la boleta sin pagar
        public int recargo = 0;       // pesos agregados por atraso
        public int emitidas = 0;      // cuántas boletas han llegado
    }

    /// <summary>Boleta de un cliente: a mano si pagó en efectivo, digital si pagó con tarjeta.</summary>
    [Serializable]
    public class ReceiptSaveEntry
    {
        public int number;
        public int day;
        public string customer = "";
        public string leader = "";
        public string groupId = "";
        public int people = 1;
        public List<ReceiptLineSaveEntry> lines = new List<ReceiptLineSaveEntry>();
        public int tip;
        public int fee;
        public int total;
        public bool card;
    }

    /// <summary>Renglón de la boleta: un plato, cuántos y cuánto suman.</summary>
    [Serializable]
    public class ReceiptLineSaveEntry
    {
        public string dish = "";
        public int quantity = 1;
        public int amount;
    }

    [Serializable]
    public class ChapterObjectiveProgressSave
    {
        public string chapterID;
        public string objectiveID;
        public int current;
        public bool isCompleted;
    }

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
        // Opcional. Las partidas anteriores solo guardaban el temporizador de la estación.
        public ReadyDishSaveEntry readyDish;
        public long startTimestampSeconds;
        public long finishTimestampSeconds;
    }

    [Serializable]
    public class ReadyDishSaveEntry
    {
        public string recipeID;
        public List<string> linkedQuestIDs;
        public string appliedDressingID;
        public float dressingTipBonus;
        public float heatLevel = 1.0f;
        public int slotIndex;
        public bool kitchenMasteryCredited;
        // Campos térmicos opcionales: los saves viejos no los traen y quedan en
        // Legacy/0, que el mostrador migra sin incrementar reheatCount.
        public PreparedDishState preservationState = PreparedDishState.Legacy;
        public long stateChangedTimestampSeconds;
        public int reheatCount;
    }

    [Serializable]
    public class TableSlotSaveEntry
    {
        public string slotId = "";
        public string recipeID = "";
        public int servingState = 0; // 0 = Empty, 1 = Served, 2 = EmptyDirty
        public string appliedDressingID = "";
        public float heatLevel = 1.0f;
    }

    [Serializable]
    public class WaitingDinerSaveEntry
    {
        public int tableX, tableY, chairX, chairY;
        public string characterID, customerID, recipeID, episodeOrderID, episodeStoryID;
        public float patience, maxPatience, musicSeconds;
        public bool manualBonus, worker;
    }

    [System.Serializable]
    public class TableServingSaveEntry
    {
        public string tableInstanceID = "";
        public int gridX;
        public int gridY;
        public bool isDirty;
        public List<TableSlotSaveEntry> slots = new List<TableSlotSaveEntry>();
    }

    [Serializable]
    public class SurfaceSlotItemSaveEntry
    {
        public string slotId = "";
        public string itemKind = ""; // "Dish", "Ingredient", "Prop"
        public string itemID = "";
        public string appliedDressingID = "";
        public float heatLevel = 1.0f;
        public string spriteResourcePath = "";
    }

    [Serializable]
    public class SurfaceSlotHostSaveEntry
    {
        public string hostInstanceID = "";
        public string hostName = "";
        public int gridX;
        public int gridY;
        public List<SurfaceSlotItemSaveEntry> slots = new List<SurfaceSlotItemSaveEntry>();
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
        /// Si la misiÃ³n de arco fue aceptada por el jugador (las de arco ya no se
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
        // Antigüedad acumulada del perecedero al guardarlo en frío (segundos). Permite
        // restaurarla al retirar el lote aunque el contador ambiental compartido se haya
        // reseteado por caducidad de otra unidad del mismo id. Opcional: 0 en saves viejos.
        public float freshnessTimerSeconds;
    }

    public enum PreparedDishState
    {
        Legacy = 0,
        Fresh = 1,
        Chilled = 2,
        Frozen = 3,
        Thawing = 4,
        Reheated = 5,
        Expired = 6
    }

    [Serializable]
    public class StoredPreparedDishEntry
    {
        public string storageID;
        public string recipeID;
        public string appliedDressingID;
        public float dressingTipBonus;
        public bool isFrozen; // true = ultracongelado (freezer), false = refrigerado
        public float heatLevel; // 1.0 = reciÃ©n hecho caliente, 0.0 = frÃ­o
        public long storedTimestampSeconds;
        public PreparedDishState preservationState;
        public long stateChangedTimestampSeconds;
        public long expiresAtTimestampSeconds;
        public int reheatCount;
    }

    [Serializable]
    public class ApplianceJobSaveEntry
    {
        public string instanceID = "";
        public int gridX,gridY,kind,action,amount;
        public string family,operationID,name,inputID,outputID,recipeID;
        public float totalSeconds;
        public float remainingSeconds;
        public bool hasRemainingSeconds;
        public long finishUtc; // Compatibilidad con partidas anteriores.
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
    public partial class SaveData
    {
        public int saveVersion = 12;
        public List<string> kitchenToolsOwned = new List<string>();
        public List<InventoryItemEntry> kitchenToolUses = new List<InventoryItemEntry>();
        public int kitchenWasteCount;

        // Player stats
        public int coins = VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital;
        // 0: saldo de la antigua economia de monedas, 1: precios CLP 2026.
        public int economyPriceVersion = 0;
        public int experience = 0;
        public int level = 1;
        public int reputation = 10;

        // Day / Night Cycle (15 real minutes per full day)
        public int currentDay = 1;
        public float dayTimeSeconds = 337.5f; // 09:00 AM initial time (Pleno DÃ­a Soleado)

        // World Clock (Minutes 0..1439, Day 1..N)
        public int gameTimeMinutes = 540; // 09:00 AM inicial (Pleno DÃ­a Soleado)
        public int gameDay = 1;
        /// <summary>
        /// True cuando el reloj ya escribió su estado. Permite distinguir una
        /// partida nueva/antigua sin campo de reloj (0 por defecto) de una
        /// partida válida guardada exactamente a medianoche (0 minutos).
        /// </summary>
        public bool worldClockInitialized = false;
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
        // La cocina inicial se organiza exactamente una vez. Las partidas antiguas se
        // migran con este flag en true para que NUNCA se reorganicen automáticamente.
        public bool starterLayoutInitialized = false;
        public int starterLayoutVersion = 0;
        public List<PlacedFurnitureData> placedFurniture = new List<PlacedFurnitureData>();
        public List<string> pendingFurnitureToPlace = new List<string>();

        // Kitchen Live Stations & Delivery Counter
        public List<CookingStationSaveEntry> activeCookingStations = new List<CookingStationSaveEntry>();
        public List<ReadyDishSaveEntry> deliveryCounterDishes = new List<ReadyDishSaveEntry>();
        public List<ReadyDishSaveEntry> kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
        public List<WaitingDinerSaveEntry> waitingDiners = new List<WaitingDinerSaveEntry>();
        public List<TableServingSaveEntry> tableServings = new List<TableServingSaveEntry>();
        public List<SurfaceSlotHostSaveEntry> surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>();
        public List<RecipeMasteryEntry> recipeMastery = new List<RecipeMasteryEntry>();

        // Crop plots
        public List<CropPlotData> cropPlots = new List<CropPlotData>();

        // Quests
        public List<QuestSaveData> quests = new List<QuestSaveData>();
        // Seguimiento opt-in. Vacío por defecto: una partida antigua no fija misiones.
        public string pinnedQuestID = "";

        // Encargos diarios (VDC-L3-01) — campos con valores por defecto para migración segura de saves antiguos.
        public int dailyQuestsDay = 0;
        public List<string> dailyQuestIDs = new List<string>();
        public List<string> dailyCompletedQuestIDs = new List<string>();
        public int dailyStreak = 0;
        public int lastDailyStreakDay = 0;
        public bool dailyBonusClaimedToday = false;

        // Vendors (NPC shops stock and restock timestamps)
        public List<VendorSaveData> vendors = new List<VendorSaveData>();

        // Crafting stations
        public List<ApplianceJobSaveEntry> applianceJobs = new List<ApplianceJobSaveEntry>();
        public List<CraftingStationSaveEntry> craftingStations = new List<CraftingStationSaveEntry>();

        // Villa Expansions Unlocked
        public List<string> unlockedExpansions = new List<string>();

        // Caja y Banco Patito (ficticio): dinero ya ganado que todavía no pasa a las monedas.
        public int cashPending = 0;
        public int bankPending = 0;
        public int bankSavings = 0;      // cuenta de ahorro
        public int bankInterestBase = 0; // lo que lleva guardado desde el último pago de interés
        public int bankInterestDay = 0;  // último día que pagó interés
        public List<BankMovementSaveEntry> bankMovements = new List<BankMovementSaveEntry>();
        public UtilityBillsSaveEntry utilityBills = new UtilityBillsSaveEntry();
        public int lastReceiptNumber = 0;
        public List<ReceiptSaveEntry> receipts = new List<ReceiptSaveEntry>();

        // Seasons (VDC-SEASONS-001)
        public string currentSeason = "";
        public float seasonProgress = 0f;
        public int dayOfSeason = 0;
        public List<string> claimedSeasonalEventRewards = new List<string>();

        // Escena actual y posición exterior persistida (R1 / R37)
        // Vacío / false en saves antiguos para arrancar siempre en 02_Restaurant.
        public string currentSceneName = "";
        public bool hasExteriorPosition = false;
        public float exteriorPosX = 0f;
        public float exteriorPosY = 0f;
        public float exteriorPosZ = 0f;

        // Tutorial
        public bool tutorialCompleted = false;
        public int tutorialStep = 0;
        /// <summary>2 = tutorial del primer cliente (2026-12-26). Un avance de otra versión se reinicia.</summary>
        public int tutorialVersion = 0;
        /// <summary>Ya se le preguntó una vez si quiere practicar la pelea del VS.</summary>
        public bool escuelaPeleaPreguntada = false;

        // Meta & Timestamps
        public long lastSaveTimestampSeconds;
        public int targetFrameRate = 60;
        public float musicVolume = 1f;
        public float sfxVolume = 1f;

        // NUEVO: Servicio Narrativo (Fase 6)
        /// <summary>
        /// Estados persistentes de todos los episodios narrativos.
        /// Clave = story_id (ej. "vdc_story_001")
        /// </summary>
        [SerializeField]
        public Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState> storyEpisodes = new Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState>();

        /// <summary>
        /// VersiÃ³n del esquema del servicio narrativo (migraciÃ³n independiente de saveVersion general).
        /// </summary>
        public int storyServiceSchemaVersion = 1;

        /// <summary>
        /// Estado serializado de CampaignContract.CampaignState. Vacío en
        /// partidas antiguas para conservar el valor por defecto del contrato.
        /// </summary>
        public string campaignState = "";

        /// <summary>
        /// Progreso persistente de objetivos de cada capítulo del CampaignContract (G07 - P0).
        /// Evita que ObjectiveContract.current se pierda entre sesiones o mute el ScriptableObject.
        /// </summary>
        public List<ChapterObjectiveProgressSave> campaignObjectives = new List<ChapterObjectiveProgressSave>();

        // Milagros (VDC-MIRACLES-001)
        public List<string> unlockedMiracles = new List<string>();
        public int miraclePoints = 0;
        public string equippedMiracleID = "";

        // NUEVO: Clientes Habituales (Fase 7 - MecÃ¡nicas Complementarias)
        /// <summary>
        /// Perfiles de clientes habituales persistentes.
        /// Clave = fictionalCustomerId (ej. "vc_ficticio_alex")
        /// </summary>
        [SerializeField]
        public Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile> regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();

        // NUEVO: Especial del Chef (Fase 7 - MecÃ¡nicas Complementarias)
        /// <summary>
        /// Estado persistente del Especial del Chef.
        /// </summary>
        [SerializeField]
        public ChefSpecialState chefSpecialState = new ChefSpecialState();

        // NUEVO: Plan de Mise en Place (Fase 7 - MecÃ¡nicas Complementarias)
        /// <summary>
        /// Plan de mise en place persistente para el turno actual.
        /// </summary>
        [SerializeField]
        public PrepPlan miseEnPlacePlan = new PrepPlan();

        // NUEVO: Cuaderno Narrativo (Fase 7 - Cuaderno sin portada + ReseÃ±as + Memoria)
        /// <summary>
        /// PÃ¡ginas del cuaderno narrativo del jugador.
        /// Clave = pageId (ej. "vc_nota_01")
        /// </summary>
        [SerializeField]
        public Dictionary<string, NotebookPage> notebookPages = new Dictionary<string, NotebookPage>();

        /// <summary>
        /// ReseÃ±as de clientes ficticios generadas por ReviewService.
        /// MÃ¡ximo 10 almacenadas, 3 por turno.
        /// </summary>
        [SerializeField]
        public List<Review> reviews = new List<Review>();

        /// <summary>
        /// Mensajes ficticios offline del pueblo (VC-E20, MX-10, HU-018).
        /// Generados por VillageMessageService al cierre de turno.
        /// MÃ¡ximo 10 almacenados, 3 por dÃ­a, FIFO.
        /// </summary>
        [SerializeField]
        public List<VillaDelChef.Narrative.VillageMessage> villageMessages = new List<VillaDelChef.Narrative.VillageMessage>();

        /// <summary>
        /// Perfil de identidad del restaurante evaluado dinÃ¡micamente.
        /// </summary>
        [SerializeField]
        public IdentityProfile restaurantIdentity = new IdentityProfile();

        // NUEVO: PolÃ­ticas de Ayudantes (Fase 8 - Ayudantes Inteligentes)
        /// <summary>
        /// PolÃ­ticas asignadas a cada ayudante (workerID -> policyName).
        /// </summary>
        [SerializeField]
        public Dictionary<string, string> workerPolicies = new Dictionary<string, string>();

        /// <summary>
        /// Razones de bloqueo persistentes por ayudante para UI (workerID -> BlockReason int).
        /// </summary>
        [SerializeField]
        public Dictionary<string, int> workerBlockReasons = new Dictionary<string, int>();

        // Campos auxiliares para tracking de turno comunitario (vc_nota_04)
        /// <summary>
        /// DÃ­a en que se contaron clientes habituales para el turno comunitario.
        /// </summary>
        public long communityShiftCountDay = 0;

        /// <summary>
        /// NÃºmero de clientes habituales servidos en el dÃ­a actual.
        /// </summary>
        public int communityShiftServedToday = 0;

        /// <summary>
        /// DÃ­a en que se completÃ³ el turno comunitario (5+ habituales).
        /// </summary>
        public long communityShiftCompletedDay = 0;

        // NUEVO: Radio Local (MX-12, VC-E21)
        /// <summary>
        /// Titulares de radio generados al cierre de turno.
        /// </summary>
        [SerializeField]
        public List<VillaDelChef.Narrative.RadioHeadline> radioHeadlines = new List<VillaDelChef.Narrative.RadioHeadline>();

        /// <summary>
        /// Flags de eventos ya notificados en radio (evita duplicados).
        /// </summary>
        [SerializeField]
        public List<string> radioNotifiedFlags = new List<string>();

        // NUEVO: Álbum de Postales (VC-E24, MX-14)
        /// <summary>
        /// Postales capturadas por el jugador.
        /// </summary>
        [SerializeField]
        public List<VillaDelChef.Narrative.AlbumPostal> albumPostals = new List<VillaDelChef.Narrative.AlbumPostal>();

        /// <summary>
        /// Flags de hitos ya notificados para álbum (evita duplicados).
        /// </summary>
        [SerializeField]
        public List<string> albumNotifiedFlags = new List<string>();

        /// <summary>
        /// Inicializa las colecciones y los objetos nulos después de deserializar,
        /// sin reemplazar los datos de la partida.
        /// </summary>
        public void NormalizeCollections()
        {
            if (kitchenToolsOwned == null) kitchenToolsOwned = new List<string>();
            if (kitchenToolUses == null) kitchenToolUses = new List<InventoryItemEntry>();
            if (placedFurniture == null) placedFurniture = new List<PlacedFurnitureData>();
            if (pendingFurnitureToPlace == null) pendingFurnitureToPlace = new List<string>();
            if (kitchenCarriedDishes == null) kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            if (applianceJobs == null) applianceJobs = new List<ApplianceJobSaveEntry>();
            if (recipeMastery == null) recipeMastery = new List<RecipeMasteryEntry>();
            if (activeCookingStations == null) activeCookingStations = new List<CookingStationSaveEntry>();
            if (deliveryCounterDishes == null) deliveryCounterDishes = new List<ReadyDishSaveEntry>();
            // Servicio en curso (mesas, superficies y comensales en espera).
            if (waitingDiners == null) waitingDiners = new List<WaitingDinerSaveEntry>();
            if (tableServings == null) tableServings = new List<TableServingSaveEntry>();
            if (surfaceSlotHosts == null) surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>();
            if (inventory == null) inventory = new List<InventoryItemEntry>();
            if (cropPlots == null) cropPlots = new List<CropPlotData>();
            if (quests == null) quests = new List<QuestSaveData>();
            if (pinnedQuestID == null) pinnedQuestID = "";
            if (dailyQuestIDs == null) dailyQuestIDs = new List<string>();
            if (dailyCompletedQuestIDs == null) dailyCompletedQuestIDs = new List<string>();
            if (dailyQuestsDay < 0) dailyQuestsDay = 0;
            if (dailyStreak < 0) dailyStreak = 0;
            if (lastDailyStreakDay < 0) lastDailyStreakDay = 0;
            if (vendors == null) vendors = new List<VendorSaveData>();
            if (craftingStations == null) craftingStations = new List<CraftingStationSaveEntry>();
            if (unlockedExpansions == null) unlockedExpansions = new List<string>();
            if (cashPending < 0) cashPending = 0;
            if (bankPending < 0) bankPending = 0;
            if (bankSavings < 0) bankSavings = 0;
            if (bankInterestBase < 0 || bankInterestBase > bankSavings) bankInterestBase = bankSavings;
            if (bankInterestDay < 0) bankInterestDay = 0;
            if (bankMovements == null) bankMovements = new List<BankMovementSaveEntry>();
            if (creditLoans == null) creditLoans = new List<CreditLoanSaveEntry>();
            if (termDeposits == null) termDeposits = new List<TermDepositSaveEntry>();
            if (branchLoans == null) branchLoans = new List<CreditLoanSaveEntry>();
            if (recuerdosVistos == null) recuerdosVistos = new List<RecuerdoVistoEntry>();
            if (savingsGoalId == null) savingsGoalId = "";
            if (utilityBills == null) utilityBills = new UtilityBillsSaveEntry();
            if (utilityBills.uso == null) utilityBills.uso = new List<int>();
            if (utilityBills.porPagar == null) utilityBills.porPagar = new List<int>();
            if (lastReceiptNumber < 0) lastReceiptNumber = 0;
            if (receipts == null) receipts = new List<ReceiptSaveEntry>();
            if (unlockedRecipes == null) unlockedRecipes = new List<string>();
            if (unlockedMiracles == null) unlockedMiracles = new List<string>();
            if (recipeBookFavorites == null) recipeBookFavorites = new List<string>();
            experimentRecords ??= new();
            discoveredRecipeFragments ??= new();
            nicoCollectedMiracleFragmentIds ??= new();
            v8SocialMemory ??= new();
            if (phoneShopOrders == null) phoneShopOrders = new List<VillaDelChef.Phone.PhoneShopOrder>();
            if (phoneChatMessages == null) phoneChatMessages = new List<VillaDelChef.Phone.PhoneChatMessage>();
            if (phoneCartItems == null) phoneCartItems = new List<VillaDelChef.Phone.PhoneCartLine>();
            if (coldStorageInventory == null) coldStorageInventory = new List<ColdStorageItemEntry>();
            if (storedPreparedDishes == null) storedPreparedDishes = new List<StoredPreparedDishEntry>();
            if (perishableTrackers == null) perishableTrackers = new List<PerishableTrackerEntry>();
            if (dailyMenuSpecialRecipeIDs == null) dailyMenuSpecialRecipeIDs = new List<string>();
            if (campaignObjectives == null) campaignObjectives = new List<ChapterObjectiveProgressSave>();
            NormalizeChapterCollections();
            
            // Diccionarios
            if (merchantRelationships == null) merchantRelationships = new Dictionary<string, int>();
            if (merchantStoryChapters == null) merchantStoryChapters = new Dictionary<string, int>();
            if (storyEpisodes == null) storyEpisodes = new Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState>();
            if (regularCustomers == null) regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();
            if (notebookPages == null) notebookPages = new Dictionary<string, NotebookPage>();
            if (workerPolicies == null) workerPolicies = new Dictionary<string, string>();
            if (workerBlockReasons == null) workerBlockReasons = new Dictionary<string, int>();
            if (characterAffinityScores == null) characterAffinityScores = new Dictionary<string, int>();

            // Objetos
            if (chefSpecialState == null) chefSpecialState = new VillaDelChef.Restaurant.ChefSpecialState();
            if (miseEnPlacePlan == null) miseEnPlacePlan = new VillaDelChef.Cooking.PrepPlan();
            if (restaurantIdentity == null) restaurantIdentity = new IdentityProfile();
            if (reviews == null) reviews = new List<Review>();
            if (villageMessages == null) villageMessages = new List<VillaDelChef.Narrative.VillageMessage>();

            // NUEVO: Radio Local y Álbum (v13)
            if (radioHeadlines == null) radioHeadlines = new List<VillaDelChef.Narrative.RadioHeadline>();
            if (radioNotifiedFlags == null) radioNotifiedFlags = new List<string>();
            if (albumPostals == null) albumPostals = new List<VillaDelChef.Narrative.AlbumPostal>();
            if (albumNotifiedFlags == null) albumNotifiedFlags = new List<string>();

            // Seasons
            if (string.IsNullOrEmpty(currentSeason)) currentSeason = "";
            if (seasonProgress < 0f) seasonProgress = 0f;
            if (dayOfSeason < 0) dayOfSeason = 0;
            if (claimedSeasonalEventRewards == null) claimedSeasonalEventRewards = new List<string>();

            // Scene split (R1 / R37)
            if (currentSceneName == null) currentSceneName = "";
        }
    }
}

