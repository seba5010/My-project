using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Narrative;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Save
{
    public class SaveManager : MonoBehaviour
    {
        private static SaveManager _instance;
        private static bool _applicationQuitting;

        /// <summary>
        /// Acceso de solo lectura que no crea un SaveManager si todavía no existe.
        /// Útil desde rutinas de limpieza como OnDisable/OnDestroy.
        /// </summary>
        public static SaveManager ExistingInstance => _applicationQuitting ? null : _instance;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            _instance = null;
            _applicationQuitting = false;
        }

        public static SaveManager Instance
        {
            get
            {
                // Unity puede ejecutar OnDisable/OnDestroy después de OnApplicationQuit.
                // En ese punto no debemos recrear el manager que acaba de cerrarse.
                if (_applicationQuitting) return null;

                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<SaveManager>();
#else
                    _instance = FindObjectOfType<SaveManager>();
#endif
                    if (_instance == null)
                    {
                        // Editor QA/catalog previews must not create a save manager or touch a save.
                        if (!Application.isPlaying) return null;
                        var go = new GameObject("SaveManager");
                        _instance = go.AddComponent<SaveManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        /// <summary>
        /// Evento disparado antes de serializar y guardar la partida.
        /// Permite a otros sistemas (ej. StoryEpisodeService) escribir sus datos en SaveData.
        /// </summary>
        public event Action<SaveData> OnSaveGame;

        /// <summary>
        /// Evento disparado después de cargar y migrar la partida.
        /// Permite a otros sistemas hidratar su estado desde SaveData.
        /// </summary>
        public event Action<SaveData> OnLoadGame;

#if VDC_COMPILE_NARRATIVE_CHAPTER_PROTOTYPE_BRIDGE
        public const int CURRENT_SAVE_VERSION = 16;
#else
        public const int CURRENT_SAVE_VERSION = 16;
#endif
        private const string SAVE_FILE_NAME = "villadelchef_save.json";
        private static string saveFilePathOverride;
        private string saveFilePath;
        private SaveData currentSaveData;

        public virtual SaveData CurrentSave { get => currentSaveData; set => currentSaveData = value; }
        public virtual SaveData SaveData => currentSaveData;
        public long OfflineSecondsElapsed { get; private set; }
        public bool RestoredFromBackup { get; private set; } = false;

        [Header("Autosave Settings")]
        public float autosaveIntervalSeconds = 60f;
        public bool isSaveDirty = false;
        private Coroutine autosaveCoroutine;

        public virtual void MarkDirty()
        {
            isSaveDirty = true;
        }

        /// <summary>
        /// Redirige el archivo de guardado a una ruta aislada. Uso exclusivo de pruebas
        /// automatizadas; nunca se establece desde el juego normal.
        /// </summary>
        public static void SetSaveFilePathForTests(string path)
        {
            saveFilePathOverride = string.IsNullOrEmpty(path) ? null : path;
        }

        public static void ClearSaveFilePathForTests()
        {
            saveFilePathOverride = null;
        }

        private static string ResolveSaveFilePath()
        {
            if (!string.IsNullOrEmpty(saveFilePathOverride))
            {
                return saveFilePathOverride;
            }

            if (Application.isBatchMode)
            {
                string cacheDir = !string.IsNullOrEmpty(Application.temporaryCachePath) ? Application.temporaryCachePath : Path.GetTempPath();
                string batchDir = Path.Combine(cacheDir, "BatchmodeIsolation");
                if (!Directory.Exists(batchDir))
                {
                    try { Directory.CreateDirectory(batchDir); } catch { }
                }
                return Path.Combine(batchDir, SAVE_FILE_NAME);
            }

            string persistDir = !string.IsNullOrEmpty(Application.persistentDataPath) ? Application.persistentDataPath : Path.GetTempPath();
            return Path.Combine(persistDir, SAVE_FILE_NAME);
        }

        public static bool HasSaveFile()
        {
            string path = ResolveSaveFilePath();
            return File.Exists(path);
        }

        private void Awake()
        {
            Debug.Log("[SaveManager][Trace] Awake begin");
            if (_instance == null)
            {
                // F01: Si este componente está adjunto a un GameObject compartido con otros managers o con un transform.parent,
                // creamos un GameObject persistente dedicado exclusivo para SaveManager, evitando arrastrar sistemas de escena con DontDestroyOnLoad.
                bool isSharedObject = (transform.parent != null) || (GetComponents<MonoBehaviour>().Length > 1);
                if (isSharedObject)
                {
                    // Crear el GameObject inactivo evita que AddComponent ejecute Awake
                    // inmediatamente. Ese Awake anidado veía _instance == null y cargaba
                    // el save una primera vez; luego esta rama lo cargaba otra vez,
                    // disparando OnLoadGame dos veces sobre los mismos datos.
                    var persistentGO = new GameObject("SaveManager_Persistent");
                    persistentGO.SetActive(false);
                    var persistent = persistentGO.AddComponent<SaveManager>();
                    _instance = persistent;
                    persistent.saveFilePath = ResolveSaveFilePath();
                    DontDestroyOnLoad(persistentGO);
                    persistentGO.SetActive(true);
                    persistent.LoadOrCreateData();

                    // El componente original vive en un objeto compartido con otros
                    // managers: sólo se descarta este componente, nunca el GameObject.
                    enabled = false;
                    Destroy(this);
                    return;
                }

                _instance = this;
                DontDestroyOnLoad(gameObject);
                saveFilePath = ResolveSaveFilePath();
                    Debug.Log("[SaveManager][Trace] Awake loading save");
                LoadOrCreateData();
            }
            else if (_instance != this)
            {
                // F01: Destruir ÚNICAMENTE este componente duplicado, NUNCA Destroy(gameObject) en un objeto compartido
                Destroy(this);
            }
        }

        private void OnEnable()
        {
            RegisterEventHooks();
        }

        private void OnDisable()
        {
            UnregisterEventHooks();
        }

        private void OnDestroy()
        {
            // Evitar referencias residuales al cerrar escenas o detener PlayMode.
            // No guardar desde OnDestroy: la ruta de cierre ya llama SaveGame en
            // OnApplicationQuit y los tests usan rutas de guardado aisladas.
            UnregisterEventHooks();
            if (_instance != this) return;
            if (autosaveCoroutine != null)
            {
                StopCoroutine(autosaveCoroutine);
                autosaveCoroutine = null;
            }
            OnSaveGame = null;
            OnLoadGame = null;
            _instance = null;
        }

        private void RegisterEventHooks()
        {
            GameEvents.OnCoinsChanged += OnPersistentChange;
            GameEvents.OnExperienceChanged += OnPersistentChangeXP;
            GameEvents.OnLevelUp += OnPersistentChange;
            GameEvents.OnReputationChanged += OnPersistentChange;
            GameEvents.OnInventoryUpdated += OnPersistentChangeItem;
            GameEvents.OnCookingStarted += OnPersistentChange2;
            GameEvents.OnDishReady += OnPersistentChange1;
            GameEvents.OnDishDelivered += OnPersistentChange2;
            GameEvents.OnCropPlanted += OnPersistentChange2;
            GameEvents.OnCropHarvested += OnPersistentChange3;
            GameEvents.OnCraftStarted += OnPersistentChange2;
            GameEvents.OnCraftCompleted += OnPersistentChange2;
            GameEvents.OnCraftCollected += OnPersistentChange3;
            GameEvents.OnFurniturePlaced += OnPersistentChangePlaced;
            GameEvents.OnFurnitureSold += OnPersistentChangeSold;
            GameEvents.OnQuestCompleted += OnPersistentChange1;
            GameEvents.OnExpansionUnlocked += OnPersistentChange1;
            GameEvents.OnFoodWashed += OnPersistentChange3Str;
            GameEvents.OnFoodFrozen += OnPersistentChange3Str;
            GameEvents.OnFoodThawed += OnPersistentChange3Str;
        }

        private void UnregisterEventHooks()
        {
            GameEvents.OnCoinsChanged -= OnPersistentChange;
            GameEvents.OnExperienceChanged -= OnPersistentChangeXP;
            GameEvents.OnLevelUp -= OnPersistentChange;
            GameEvents.OnReputationChanged -= OnPersistentChange;
            GameEvents.OnInventoryUpdated -= OnPersistentChangeItem;
            GameEvents.OnCookingStarted -= OnPersistentChange2;
            GameEvents.OnDishReady -= OnPersistentChange1;
            GameEvents.OnDishDelivered -= OnPersistentChange2;
            GameEvents.OnCropPlanted -= OnPersistentChange2;
            GameEvents.OnCropHarvested -= OnPersistentChange3;
            GameEvents.OnCraftStarted -= OnPersistentChange2;
            GameEvents.OnCraftCompleted -= OnPersistentChange2;
            GameEvents.OnCraftCollected -= OnPersistentChange3;
            GameEvents.OnFurniturePlaced -= OnPersistentChangePlaced;
            GameEvents.OnFurnitureSold -= OnPersistentChangeSold;
            GameEvents.OnQuestCompleted -= OnPersistentChange1;
            GameEvents.OnExpansionUnlocked -= OnPersistentChange1;
            GameEvents.OnFoodWashed -= OnPersistentChange3Str;
            GameEvents.OnFoodFrozen -= OnPersistentChange3Str;
            GameEvents.OnFoodThawed -= OnPersistentChange3Str;
        }

        private void OnPersistentChange(int _) => MarkDirty();
        private void OnPersistentChangeXP(int _, int __) => MarkDirty();
        private void OnPersistentChangeItem(string _, int __) => MarkDirty();
        private void OnPersistentChange1(object _) => MarkDirty();
        private void OnPersistentChange2(object _, object __) => MarkDirty();
        private void OnPersistentChange3(object _, object __, int ___) => MarkDirty();
        private void OnPersistentChange3Str(string _, string __, int ___) => MarkDirty();
        private void OnPersistentChangePlaced(ScriptableObjects.FurnitureSO _, Vector2Int __) => MarkDirty();
        private void OnPersistentChangeSold(ScriptableObjects.FurnitureSO _) => MarkDirty();

        private void Start()
        {
            if (currentSaveData != null)
            {
                Application.targetFrameRate = currentSaveData.targetFrameRate;
            }
            if (autosaveCoroutine == null)
            {
                autosaveCoroutine = StartCoroutine(AutosaveLoop());
            }
        }

        private System.Collections.IEnumerator AutosaveLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(autosaveIntervalSeconds);
                if (isSaveDirty && currentSaveData != null && currentSaveData.hasStartedGame)
                {
                    bool ok = SaveGame();
                    if (ok)
                    {
                        isSaveDirty = false;
                    }
                }
            }
        }

        private long kitchenPauseTimestamp;
        private void OnApplicationPause(bool pauseStatus)
        {
            if (Application.isBatchMode) return;
            if (pauseStatus)
            {
                kitchenPauseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                SaveGame();
            }
            else if (kitchenPauseTimestamp > 0)
            {
                float elapsed = Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - kitchenPauseTimestamp);
                kitchenPauseTimestamp = 0;
                foreach (var station in VillaDelChef.Cooking.CookingStation.allActiveStations)
                    if (station != null) station.AdvanceSuspendedTime(elapsed);
            }
        }

        private void OnApplicationQuit()
        {
            _applicationQuitting = true;
            if (Application.isBatchMode) return;
            SaveGame();
        }

        public void LoadOrCreateData()
        {
            string backupPath = saveFilePath + ".bak";

            if (File.Exists(saveFilePath))
            {
                try
                {
                    Debug.Log("[SaveManager][Trace] before JSON read");
                    string json = File.ReadAllText(saveFilePath);
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    Debug.Log("[SaveManager][Trace] after JSON deserialize");
                    
                    // Calculate offline time
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    OfflineSecondsElapsed = Math.Max(0, now - currentSaveData.lastSaveTimestampSeconds);
                    RestoredFromBackup = false;

                    // Centralized migration for older saves (e.g. v1 -> v2 -> v3)
                    MigrateSaveIfNeeded(currentSaveData);
                    if (MigrateChileanEconomyIfNeeded(currentSaveData)) MarkDirty();
                    ApplySessionLoadPolicy(currentSaveData);
                    Debug.Log("[SaveManager][Trace] before load listeners: " + (OnLoadGame?.GetInvocationList().Length ?? 0));

                    // Disparar evento OnLoadGame para que otros sistemas hidraten su estado
                    NotifyLoadGame(currentSaveData);

                    Debug.Log($"[SaveManager] Loaded save game (v{currentSaveData.saveVersion}). Offline time: {OfflineSecondsElapsed} seconds.");
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Error loading primary save data: {ex.Message}. Attempting backup restore.");
                }
            }

            // Attempt backup restore
            if (File.Exists(backupPath))
            {
                try
                {
                    string json = File.ReadAllText(backupPath);
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    OfflineSecondsElapsed = Math.Max(0, now - currentSaveData.lastSaveTimestampSeconds);
                    RestoredFromBackup = true;

                    // Centralized migration for older saves (e.g. v1 -> v2 -> v3)
                    MigrateSaveIfNeeded(currentSaveData);
                    if (MigrateChileanEconomyIfNeeded(currentSaveData)) MarkDirty();
                    ApplySessionLoadPolicy(currentSaveData);

                    // Disparar evento OnLoadGame para que otros sistemas hidraten su estado
                    NotifyLoadGame(currentSaveData);

                    Debug.Log($"[SaveManager] Restored save game from backup. Offline time: {OfflineSecondsElapsed} seconds.");
                    return;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[SaveManager] Error loading backup save data: {ex.Message}.");
                }
            }

            RestoredFromBackup = false;
            CreateDefaultSave();
        }

        /// <summary>
        /// Migration one-time from the former coin-scale economy to CLP.
        /// Preserves prosperous accounts and never scales spending/quest progress.
        /// Both primary and backup loads pass here. New games already use version 1.
        /// </summary>
        public static bool MigrateChileanEconomyIfNeeded(SaveData data)
        {
            if (data == null || data.economyPriceVersion >= 1) return false;
            data.coins = Math.Max(Math.Max(0, data.coins), VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital);
            data.economyPriceVersion = 1;
            return true;
        }

        private static void ApplySessionLoadPolicy(SaveData data)
        {
            if (data == null) return;
            data.restaurantOpen = false;
        }

        /// <summary>
        /// Invoca cada suscriptor por separado. Un listener roto no debe hacer que
        /// LoadOrCreateData interprete la hidratación fallida como un save corrupto
        /// ni impedir que los demás sistemas reciban los datos.
        /// </summary>
        private void NotifyLoadGame(SaveData data)
        {
            if (OnLoadGame == null) return;
            foreach (Action<SaveData> listener in OnLoadGame.GetInvocationList())
            {
                try
                {
                    listener(data);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveManager] Un listener de OnLoadGame falló: {ex}");
                }
            }
        }

        /// <summary>
        /// Igual que NotifyLoadGame, pero para la serialización previa al guardado.
        /// Un suscriptor auxiliar roto no debe abortar el autosave completo.
        /// </summary>
        private void NotifySaveGame(SaveData data)
        {
            if (OnSaveGame == null) return;
            foreach (Action<SaveData> listener in OnSaveGame.GetInvocationList())
            {
                try
                {
                    listener(data);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[SaveManager] Un listener de OnSaveGame falló: {ex}");
                }
            }
        }

        private void MigrateSaveIfNeeded(SaveData data)
        {
            if (data == null) return;

            // Preserve the exact pre-migration JSON before touching any field. The rolling
            // .bak is updated again by the first autosave, so it cannot be the only backup
            // of a legacy layout/cooking state.
            int previousVersion = data.saveVersion;
            if (previousVersion < CURRENT_SAVE_VERSION && !RestoredFromBackup)
                BackupPreMigrationSave(previousVersion);

            // Normalizar listas nulas siempre, sin importar la versión indicada por el save
            NormalizeCollections(data);

            if (data.saveVersion < 2)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v2...");

                bool hasAnyProgress = 
                    data.level > 1 ||
                    data.experience > 0 ||
                    (data.inventory != null && data.inventory.Count > 0) ||
                    (data.placedFurniture != null && data.placedFurniture.Count > 0) ||
                    (data.cropPlots != null && data.cropPlots.Count > 0) ||
                    (data.quests != null && data.quests.Count > 0) ||
                    (data.vendors != null && data.vendors.Count > 0) ||
                    (data.craftingStations != null && data.craftingStations.Count > 0) ||
                    (data.unlockedExpansions != null && data.unlockedExpansions.Count > 0) ||
                    (data.unlockedRecipes != null && data.unlockedRecipes.Count > 0) ||
                    data.tutorialCompleted ||
                    data.tutorialStep > 0 ||
                    (data.coins != 200 && data.coins != 250) ||
                    data.reputation != 10;

                if (hasAnyProgress)
                {
                    data.hasStartedGame = true;
                    data.starterItemsGranted = true;
                }

                data.saveVersion = 2;
                Debug.Log($"[SaveManager] Migración a v2 completada. hasStartedGame={data.hasStartedGame}");
            }

            if (data.saveVersion < 3)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v3 (Fase 7: Prólogo e Identidad)...");

                if (data.hasStartedGame)
                {
                    data.prologueCompleted = true;
                    if (string.IsNullOrEmpty(data.playerName))
                    {
                        data.playerName = "Chef";
                    }
                    if (string.IsNullOrEmpty(data.selectedPlayerCharacterID))
                    {
                        data.selectedPlayerCharacterID = "alex";
                    }
                    data.playerCharacterLocked = true;
                    data.restaurantOpen = true;
                }
                else
                {
                    data.prologueCompleted = false;
                    data.restaurantOpen = false;
                }

                data.saveVersion = 3;
                SaveGame();
                Debug.Log($"[SaveManager] Migración a v3 completada. prologueCompleted={data.prologueCompleted}, playerName={data.playerName}");
            }

            if (data.saveVersion < CURRENT_SAVE_VERSION)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v{CURRENT_SAVE_VERSION} (Fase 7: Cuaderno + Reseñas + Memoria)...");
                NormalizeCollections(data);

                // Migración v7 → v8: Inicializar storyEpisodes y storyServiceSchemaVersion
                if (data.saveVersion < 8)
                {
                    if (data.storyEpisodes == null)
                    {
                        data.storyEpisodes = new Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState>();
                    }
                    // Migrar estados legacy si existieran
                    foreach (var kvp in data.storyEpisodes)
                    {
                        if (kvp.Value != null && kvp.Value.version < 1)
                        {
                            kvp.Value.version = 1;
                        }
                    }
                    data.storyServiceSchemaVersion = 1;
                    Debug.Log($"[SaveManager] Migración v7→v8 completada: storyEpisodes inicializado con {data.storyEpisodes.Count} entradas.");
                }

                // Migración v8 → v9: Inicializar ChefSpecialState y PrepPlan (Mecánicas Complementarias)
                if (data.saveVersion < 9)
                {
                    if (data.chefSpecialState == null)
                    {
                        data.chefSpecialState = new VillaDelChef.Restaurant.ChefSpecialState();
                    }
                    if (data.miseEnPlacePlan == null)
                    {
                        data.miseEnPlacePlan = new VillaDelChef.Cooking.PrepPlan();
                    }
                    // regularCustomers ya se inicializa en NormalizeCollections
                    Debug.Log("[SaveManager] Migración v8→v9 completada: chefSpecialState y miseEnPlacePlan inicializados.");
                }

                // Migración v9 → v10: Inicializar Cuaderno Narrativo, Reseñas e Identidad del Restaurante
                if (data.saveVersion < 10)
                {
                    if (data.notebookPages == null)
                    {
                        data.notebookPages = new Dictionary<string, NotebookPage>();
                    }
                    if (data.reviews == null)
                    {
                        data.reviews = new List<Review>();
                    }
                    if (data.restaurantIdentity == null)
                    {
                        data.restaurantIdentity = new IdentityProfile();
                    }
                    // Campos auxiliares para turno comunitario
                    if (data.communityShiftCountDay == 0) data.communityShiftCountDay = 0;
                    if (data.communityShiftServedToday == 0) data.communityShiftServedToday = 0;
                    if (data.communityShiftCompletedDay == 0) data.communityShiftCompletedDay = 0;
                    Debug.Log("[SaveManager] Migración v9→v10 completada: notebookPages, reviews, restaurantIdentity inicializados.");
                }

                // Migración v10 → v11: Inicializar Políticas de Ayudantes y Razones de Bloqueo (Fase 8)
                if (data.saveVersion < 11)
                {
                    try
                    {
                        if (data.workerPolicies == null)
                        {
                            data.workerPolicies = new Dictionary<string, string>();
                        }
                        if (data.workerBlockReasons == null)
                        {
                            data.workerBlockReasons = new Dictionary<string, int>();
                        }
                        Debug.Log("[SaveManager] Migración v10→v11 completada: workerPolicies, workerBlockReasons inicializados.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[SaveManager] Error en migración v10→v11: {ex.Message}");
                    }
                }

                // Migración v11 → v12: Inicializar Mensajes del Pueblo (VC-E20, MX-10, HU-018)
                if (data.saveVersion < 12)
                {
                    try
                    {
                        if (data.villageMessages == null)
                        {
                            data.villageMessages = new List<VillaDelChef.Narrative.VillageMessage>();
                        }
                        Debug.Log("[SaveManager] Migración v11→v12 completada: villageMessages inicializado.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[SaveManager] Error en migración v11→v12: {ex.Message}");
                    }
                }

                // Migración v12 → v13: Inicializar Radio Local (MX-12, VC-E21) y Álbum de Postales (VC-E24, MX-14)
                if (data.saveVersion < 13)
                {
                    try
                    {
                        if (data.radioHeadlines == null)
                        {
                            data.radioHeadlines = new List<VillaDelChef.Narrative.RadioHeadline>();
                        }
                        if (data.radioNotifiedFlags == null)
                        {
                            data.radioNotifiedFlags = new List<string>();
                        }
                        if (data.albumPostals == null)
                        {
                            data.albumPostals = new List<VillaDelChef.Narrative.AlbumPostal>();
                        }
                        if (data.albumNotifiedFlags == null)
                        {
                            data.albumNotifiedFlags = new List<string>();
                        }
                        Debug.Log("[SaveManager] Migración v12→v13 completada: radioHeadlines, radioNotifiedFlags, albumPostals, albumNotifiedFlags inicializados.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[SaveManager] Error en migración v12→v13: {ex.Message}");
                    }
                }

#if VDC_COMPILE_NARRATIVE_CHAPTER_PROTOTYPE_BRIDGE
                // Migración v13 → v14: Campaña y Capítulos Narrativos (CH01-CH24, CampaignContract)
                if (data.saveVersion < 14)
                {
                    try
                    {
                        // Contadores de capítulos (valores por defecto seguros)
                        if (data.ch01ServicesServed < 0) data.ch01ServicesServed = 0;
                        if (data.ch01CoinsEarned < 0) data.ch01CoinsEarned = 0;
                        data.ch01Completed = false;
                        data.ch02Unlocked = false;
                        if (data.ch02RecipesCooked < 0) data.ch02RecipesCooked = 0;
                        if (data.ch02ClientsServed < 0) data.ch02ClientsServed = 0;
                        if (data.ch03ProvidersContacted < 0) data.ch03ProvidersContacted = 0;
                        data.ch04HelperHired = false;
                        if (data.ch04HelperOrdersServed < 0) data.ch04HelperOrdersServed = 0;
                        if (data.ch05DishesServed < 0) data.ch05DishesServed = 0;
                        if (data.ch05FiveStarRecipes < 0) data.ch05FiveStarRecipes = 0;
                        if (data.ch06FrenzyActivations < 0) data.ch06FrenzyActivations = 0;
                        if (data.ch07EnvironmentBuilt < 0) data.ch07EnvironmentBuilt = 0;
                        if (data.ch08ValleyIngredients < 0) data.ch08ValleyIngredients = 0;
                        if (data.ch09PartiesHosted < 0) data.ch09PartiesHosted = 0;
                        if (data.ch10MasteredRecipes < 0) data.ch10MasteredRecipes = 0;
                        data.ch11ExpansionUnlocked = false;
                        data.campanaGlobalCompletada = false;
                        if (data.capitulosDesbloqueados < 0) data.capitulosDesbloqueados = 0;
                        if (data.estrellasFinales < 0) data.estrellasFinales = 0;
                        if (data.puntuacionFinalTotal < 0) data.puntuacionFinalTotal = 0;

                        if (data.finalesPosibles == null) data.finalesPosibles = new List<string>();
                        if (data.completedObjectives == null) data.completedObjectives = new List<string>();
                        if (data.activeMerchants == null) data.activeMerchants = new List<string>();

                        if (string.IsNullOrEmpty(data.campaignState)) data.campaignState = "NotStarted";
                        if (string.IsNullOrEmpty(data.savedChapter)) data.savedChapter = "CH01";
                        if (data.savedChapterProgress < 0) data.savedChapterProgress = 0;
                        if (string.IsNullOrEmpty(data.lastNotebookPage)) data.lastNotebookPage = "";
                        if (string.IsNullOrEmpty(data.previousStoryState)) data.previousStoryState = "Idle";
                        if (data.campaignOverallProgress < 0f) data.campaignOverallProgress = 0f;

                        Debug.Log("[SaveManager] Migración v13→v14 completada: estado de campaña y contadores de capítulos CH01-CH12 inicializados.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[SaveManager] Error en migración v13→v14: {ex.Message}");
                    }
                }
#endif

                // Migración v13 → v14: Campaña y Capítulos Narrativos (CH01-CH24, CampaignContract)
                if (data.saveVersion < 14)
                {
                    try
                    {
                        // Colecciones narrativas: null en partidas viejas -> vacías
                        data.NormalizeChapterCollections();
                        Debug.Log("[SaveManager] Migración v13→v14 completada: estado de campaña y contadores de capítulos inicializados.");
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"[SaveManager] Error en migración v13→v14: {ex.Message}");
                    }
                }

                // Migración v14 → v15: política de cocina inicial.
                // Cualquier partida que ya existía se marca como inicializada para que el
                // organizador de arranque NUNCA reacomode un layout personalizado.
                if (data.saveVersion < 15)
                {
                    data.starterLayoutInitialized = true;
                    data.starterLayoutVersion = VillaDelChef.Building.KitchenLayoutPlan.Version;
                    Debug.Log("[SaveManager] Migración v14→v15: partida existente adoptada sin reorganizar la cocina.");
                }

                // Migración v15 → v16: JsonUtility no conserva Nullable<T>. Los campos
                // de capítulos ahora usan centinelas serializables. La compresión era
                // true por defecto antes de este cambio y debe preservarse al migrar.
                if (data.saveVersion < 16)
                {
                    data.usarCompresion = true;
                    data.NormalizeChapterCollections();
                    Debug.Log("[SaveManager] Migración v15→v16: campos narrativos convertidos a centinelas serializables.");
                }

                data.saveVersion = CURRENT_SAVE_VERSION;
                // Raw persistence only. Calling the full SaveGame() here would let scene
                // managers overwrite loaded runtime lists (active cooking jobs, furniture)
                // with their current empty/idle state before the game scene is restored.
                PersistMigratedData(data);
                Debug.Log($"[SaveManager] Migración a v{CURRENT_SAVE_VERSION} completada con éxito.");
            }
        }

        private void BackupPreMigrationSave(int previousVersion)
        {
            if (string.IsNullOrEmpty(saveFilePath) || !File.Exists(saveFilePath)) return;

            try
            {
                string backupPath = saveFilePath + ".premigration-v" + previousVersion + "-" +
                                    DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".bak";
                File.Copy(saveFilePath, backupPath, false);
                Debug.Log("[SaveManager] Backup pre-migración creado: " + backupPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveManager] No se pudo crear el backup pre-migración: " + ex.Message);
            }
        }

        private void PersistMigratedData(SaveData data)
        {
            if (data == null || string.IsNullOrEmpty(saveFilePath)) return;

            data.lastSaveTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string tempPath = saveFilePath + ".tmp";
            string backupPath = saveFilePath + ".bak";

            try
            {
                string directory = Path.GetDirectoryName(saveFilePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tempPath, json);
                if (JsonUtility.FromJson<SaveData>(File.ReadAllText(tempPath)) == null)
                    throw new IOException("Fallo de validación de integridad en la migración persistida.");

                if (!RestoredFromBackup && File.Exists(saveFilePath))
                {
                    try { File.Copy(saveFilePath, backupPath, true); }
                    catch (Exception backupEx)
                    {
                        Debug.LogWarning($"[SaveManager] No se pudo actualizar el backup durante la migración: {backupEx.Message}");
                    }
                }

                if (File.Exists(saveFilePath))
                {
                    try
                    {
                        File.Replace(tempPath, saveFilePath, null, true);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(tempPath, saveFilePath, true);
                        File.Delete(tempPath);
                    }
                    catch (Exception replaceEx)
                    {
                        Debug.LogWarning($"[SaveManager] File.Replace no soportado durante la migración: {replaceEx.Message}");
                        File.Copy(tempPath, saveFilePath, true);
                        File.Delete(tempPath);
                    }
                }
                else
                {
                    File.Move(tempPath, saveFilePath);
                }

                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }

                RestoredFromBackup = false;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] No se pudo persistir la migración: {ex.Message}");
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
            }
        }

        private void NormalizeCollections(SaveData data)
        {
            if (data == null) return;
            if(data.kitchenToolsOwned==null)data.kitchenToolsOwned=new List<string>();
            if(data.kitchenToolUses==null)data.kitchenToolUses=new List<InventoryItemEntry>();
            if (data.placedFurniture == null) data.placedFurniture = new List<PlacedFurnitureData>();
            if (data.pendingFurnitureToPlace == null) data.pendingFurnitureToPlace = new List<string>();
            if (data.kitchenCarriedDishes == null) data.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            if (data.applianceJobs == null) data.applianceJobs = new List<ApplianceJobSaveEntry>();
            if (data.recipeMastery == null) data.recipeMastery = new List<RecipeMasteryEntry>();
            if (data.activeCookingStations == null) data.activeCookingStations = new List<CookingStationSaveEntry>();
            if (data.deliveryCounterDishes == null) data.deliveryCounterDishes = new List<ReadyDishSaveEntry>();
            if (data.tableServings == null) data.tableServings = new List<TableServingSaveEntry>();
            if (data.surfaceSlotHosts == null) data.surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>();
            if (data.inventory == null) data.inventory = new List<InventoryItemEntry>();
            if (data.cropPlots == null) data.cropPlots = new List<CropPlotData>();
            if (data.quests == null) data.quests = new List<QuestSaveData>();
            if (data.dailyQuestIDs == null) data.dailyQuestIDs = new List<string>();
            if (data.dailyCompletedQuestIDs == null) data.dailyCompletedQuestIDs = new List<string>();
            if (data.dailyQuestsDay < 0) data.dailyQuestsDay = 0;
            if (data.dailyStreak < 0) data.dailyStreak = 0;
            if (data.lastDailyStreakDay < 0) data.lastDailyStreakDay = 0;
            if (data.vendors == null) data.vendors = new List<VendorSaveData>();
            if (data.craftingStations == null) data.craftingStations = new List<CraftingStationSaveEntry>();
            if (data.unlockedExpansions == null) data.unlockedExpansions = new List<string>();
            if (data.unlockedRecipes == null) data.unlockedRecipes = new List<string>();
            if (data.phoneShopOrders == null) data.phoneShopOrders = new List<VillaDelChef.Phone.PhoneShopOrder>();
            if (data.phoneChatMessages == null) data.phoneChatMessages = new List<VillaDelChef.Phone.PhoneChatMessage>();
            if (data.phoneCartItems == null) data.phoneCartItems = new List<VillaDelChef.Phone.PhoneCartLine>();
            if (data.coldStorageInventory == null) data.coldStorageInventory = new List<ColdStorageItemEntry>();
            if (data.storedPreparedDishes == null) data.storedPreparedDishes = new List<StoredPreparedDishEntry>();
            if (data.perishableTrackers == null) data.perishableTrackers = new List<PerishableTrackerEntry>();
            if (data.dailyMenuSpecialRecipeIDs == null) data.dailyMenuSpecialRecipeIDs = new List<string>();
            // NUEVO: Servicio Narrativo (Fase 6)
            if (data.storyEpisodes == null) data.storyEpisodes = new Dictionary<string, VillaDelChef.StoryEpisodes.StoryEpisodeState>();
            // NUEVO: Clientes Habituales (Fase 7)
            if (data.regularCustomers == null) data.regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();
            // NUEVO: Especial del Chef y Mise en Place (Fase 7 - Mecánicas Complementarias)
            if (data.chefSpecialState == null) data.chefSpecialState = new VillaDelChef.Restaurant.ChefSpecialState();
            if (data.miseEnPlacePlan == null) data.miseEnPlacePlan = new VillaDelChef.Cooking.PrepPlan();
            // NUEVO: Cuaderno Narrativo, Reseñas, Identidad (Fase 7 - Cuaderno + Reseñas + Memoria)
            if (data.notebookPages == null) data.notebookPages = new Dictionary<string, NotebookPage>();
            if (data.reviews == null) data.reviews = new List<Review>();
            if (data.restaurantIdentity == null) data.restaurantIdentity = new IdentityProfile();
            // NUEVO: Políticas de Ayudantes y Razones de Bloqueo (Fase 8)
            if (data.workerPolicies == null) data.workerPolicies = new Dictionary<string, string>();
            if (data.workerBlockReasons == null) data.workerBlockReasons = new Dictionary<string, int>();

            // NUEVO: Radio Local y Álbum (v13)
            if (data.radioHeadlines == null) data.radioHeadlines = new List<VillaDelChef.Narrative.RadioHeadline>();
            if (data.radioNotifiedFlags == null) data.radioNotifiedFlags = new List<string>();
            if (data.albumPostals == null) data.albumPostals = new List<VillaDelChef.Narrative.AlbumPostal>();
            if (data.albumNotifiedFlags == null) data.albumNotifiedFlags = new List<string>();

            // Diccionarios legacy
            if (data.merchantRelationships == null) data.merchantRelationships = new Dictionary<string, int>();
            if (data.merchantStoryChapters == null) data.merchantStoryChapters = new Dictionary<string, int>();
        }

        /// <summary>
        /// D20: Indica si una escena jugable corresponde a fuera del restaurante (ciudad o interior de tienda),
        /// donde los subsistemas exclusivos de 02_Restaurant no están presentes y no deben sobrescribir SaveData.
        /// </summary>
        public static bool IsNonRestaurantGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.CitySceneName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase);
        }

        public bool SaveGame()
        {
            if (currentSaveData == null) return false;
            if (VillaDelChef.Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive) return false;

            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            bool allowRestaurantSceneCapture = !IsNonRestaurantGameplayScene(activeSceneName);

            // F22: Sincronizar temporizadores de frescura y descomposición antes de serializar
            if (VillaDelChef.Managers.PreservationManager.Instance != null)
            {
                VillaDelChef.Managers.PreservationManager.Instance.SyncToSave();
            }

            if (allowRestaurantSceneCapture)
            {
                // F04: Sincronizar mobiliario colocado en grilla
                if (VillaDelChef.Building.BuildManager.Instance != null)
                {
                    VillaDelChef.Building.BuildManager.Instance.PopulateSaveData(currentSaveData);
                }

                // F13: Sincronizar estaciones de cocina y mostrador de platos preparados
                VillaDelChef.Cooking.CookingStation.PopulateAllStationsSaveData(currentSaveData);
                if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null)
                {
                    VillaDelChef.Restaurant.DeliveryCounter.Instance.PopulateSaveData(currentSaveData);
                }
                VillaDelChef.Restaurant.Table.PopulateAllTablesSaveData(currentSaveData);
                VillaDelChef.Restaurant.FurnitureSocketHost.PopulateAllSurfaceSlotsSaveData(currentSaveData);

                // Sincronizar subsistemas exclusivos del restaurante
                if (VillaDelChef.Managers.FarmingManager.Instance != null)
                {
                    VillaDelChef.Managers.FarmingManager.Instance.PopulateSaveData(currentSaveData);
                }
                if (VillaDelChef.Managers.CraftingManager.Instance != null)
                {
                    VillaDelChef.Managers.CraftingManager.Instance.PopulateSaveData(currentSaveData);
                }

                VillaDelChef.Cooking.ApplianceWorkstation.PopulateSaveData(currentSaveData);
                VillaDelChef.Cooking.KitchenActor.PopulateCarrySaveData(currentSaveData);
            }

            if (VillaDelChef.Managers.ExpansionManager.Instance != null)
            {
                VillaDelChef.Managers.ExpansionManager.Instance.PopulateSaveData(currentSaveData);
            }

            // El reloj es la fuente canónica del tiempo de juego. Sincronizarlo justo
            // antes de serializar evita que un guardado manual capture una hora vieja.
            VillaDelChef.Managers.WorldClockManager.Instance?.SyncToSave();

            // Disparar evento OnSaveGame para que otros sistemas serialicen sus datos
            NotifySaveGame(currentSaveData);

            currentSaveData.lastSaveTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (string.IsNullOrEmpty(saveFilePath))
            {
                saveFilePath = ResolveSaveFilePath();
            }
            if (string.IsNullOrEmpty(saveFilePath))
            {
                saveFilePath = Path.Combine(Path.GetTempPath(), SAVE_FILE_NAME);
            }
            string tempPath = saveFilePath + ".tmp";
            string backupPath = saveFilePath + ".bak";

            try
            {
                string json = JsonUtility.ToJson(currentSaveData, true);

                // 1. Escribir a archivo temporal y validar integridad
                File.WriteAllText(tempPath, json);

                var validationCheck = JsonUtility.FromJson<SaveData>(File.ReadAllText(tempPath));
                if (validationCheck == null)
                {
                    throw new IOException("Fallo de validación de integridad en archivo temporal guardado.");
                }

                // 2. Actualizar backup previo si existe save principal válido
                if (!RestoredFromBackup && File.Exists(saveFilePath))
                {
                    try
                    {
                        File.Copy(saveFilePath, backupPath, true);
                    }
                    catch (Exception bEx)
                    {
                        Debug.LogWarning($"[SaveManager] No se pudo actualizar el backup: {bEx.Message}");
                    }
                }

                // 3. Reemplazo seguro de archivo principal
                bool replacedSuccessfully = false;
                if (File.Exists(saveFilePath))
                {
                    try
                    {
                        File.Replace(tempPath, saveFilePath, null, true);
                        replacedSuccessfully = true;
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(tempPath, saveFilePath, true);
                        File.Delete(tempPath);
                        replacedSuccessfully = true;
                    }
                    catch (Exception replaceEx)
                    {
                        Debug.LogWarning($"[SaveManager] File.Replace no soportado o con error: {replaceEx.Message}. Preservando backup y sobrescribiendo vía copia.");
                        File.Copy(tempPath, saveFilePath, true);
                        File.Delete(tempPath);
                        replacedSuccessfully = true;
                    }
                }
                else
                {
                    File.Move(tempPath, saveFilePath);
                    replacedSuccessfully = true;
                }

                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }

                if (!replacedSuccessfully)
                {
                    throw new IOException("No se pudo completar el reemplazo del archivo de guardado.");
                }

                RestoredFromBackup = false;
                isSaveDirty = false;
                Debug.Log($"[SaveManager] Partida guardada con éxito en {saveFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {ex.Message}");
                return false;
            }
        }

        public bool CanContinueGame()
        {
            return currentSaveData != null && currentSaveData.hasStartedGame;
        }

        public string GetTargetGameplayScene()
        {
            if (currentSaveData == null || !currentSaveData.hasStartedGame || !currentSaveData.prologueCompleted)
            {
                return "03_Prologue";
            }

            // R1 / R37: Saves antiguos sin currentSceneName arrancan siempre en el restaurante.
            if (!string.IsNullOrEmpty(currentSaveData.currentSceneName) &&
                string.Equals(currentSaveData.currentSceneName, "05_Vicuna", StringComparison.OrdinalIgnoreCase))
            {
                return "05_Vicuna";
            }

            return "02_Restaurant";
        }

        // Las ayudas de primera partida usan claves globales en PlayerPrefs.
        // Reiniciarlas al crear una partida evita heredarlas de una sesión anterior.
        public static void ClearNewGameTutorialPreferences()
        {
            string[] tutorialKeys =
            {
                "VillaDelChef_TutorialCompleted",
                "VillaDelChef_Tip_Experiment",
                "VillaDelChef_Tip_Discovery",
                "VillaDelChef_Tip_Mastery",
                "VillaDelChef_Tip_Level",
                "VillaDelChef_Tip_ChefMatias"
            };
            foreach (string key in tutorialKeys) PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        public void StartNewGame()
        {
            ClearNewGameTutorialPreferences();
            ResetSaveData();
            // Una nueva partida debe actualizar tambien el manager que sobrevivio a la escena anterior.
            if (currentSaveData != null && VillaDelChef.Economy.EconomyManager.Instance != null)
                VillaDelChef.Economy.EconomyManager.Instance.RestoreCoinsSnapshot(currentSaveData.coins);
            if (VillaDelChef.Narrative.CampaignContractManager.Instance?.activeContract != null)
            {
                VillaDelChef.Narrative.CampaignContractManager.Instance.activeContract.ResetProgress();
            }
            if (currentSaveData != null)
            {
                currentSaveData.hasStartedGame = true;
                currentSaveData.prologueCompleted = false;
                currentSaveData.restaurantOpen = false;
                SaveGame();
            }
        }

        private void CreateDefaultSave()
        {
            currentSaveData = new SaveData
            {
                saveVersion = CURRENT_SAVE_VERSION,
                coins = VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital,
                economyPriceVersion = 1,
                experience = 0,
                level = 1,
                reputation = 10,
                hasStartedGame = false,
                starterItemsGranted = false,
                prologueCompleted = false,
                restaurantOpen = false,
                starterLayoutInitialized = false,
                starterLayoutVersion = 0,
                campaignState = "",
                campaignObjectives = new List<ChapterObjectiveProgressSave>(),
                lastSaveTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            RestoredFromBackup = false;
            OfflineSecondsElapsed = 0;
            SaveGame();
        }

        public void ResetSaveData()
        {
            if (File.Exists(saveFilePath))
            {
                File.Delete(saveFilePath);
            }
            string backupPath = saveFilePath + ".bak";
            if (File.Exists(backupPath))
            {
                File.Delete(backupPath);
            }
            RestoredFromBackup = false;
            CreateDefaultSave();
        }
    }
}

