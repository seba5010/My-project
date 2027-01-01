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
        public const string SAVE_FILE_NAME = "villadelchef_save.json";
        private static string saveFilePathOverride;
        public static Func<string> PersistentDataPathProviderForTests;
        public static Func<string, bool> EnsureDirectoryForTests;
        public static bool ForceIgnoreBatchModeForTests;
        private string saveFilePath;
        private bool pendingPrimaryCopy;
        private bool pendingBackupCopy;
        private SaveData currentSaveData;

        public virtual SaveData CurrentSave { get => currentSaveData; set => currentSaveData = value; }
        public virtual SaveData SaveData => currentSaveData;
        public long OfflineSecondsElapsed { get; private set; }
        public bool RestoredFromBackup { get; private set; } = false;

        [Header("Autosave Settings")]
        public float autosaveIntervalSeconds = 60f;
        public bool isSaveDirty = false;
        private Coroutine autosaveCoroutine;

        private const float SaveSoonDebounceSeconds = 1.5f;
        private bool saveSoonPending;
        private float saveSoonRemainingSeconds;
        private string lastSaveSoonReason;

        public virtual void MarkDirty()
        {
            isSaveDirty = true;
        }

        /// <summary>
        /// Solicita un guardado diferido con antirrebote (1.5 s en tiempo no escalado
        /// desde la última solicitud) tras eventos críticos como el cobro de un plato.
        /// Respeta las mismas condiciones que el autoguardado.
        /// </summary>
        public virtual void RequestSaveSoon(string motivo)
        {
            if (_applicationQuitting) return;
            var save = CurrentSave;
            if (save == null || !save.hasStartedGame) return;

            MarkDirty();
            lastSaveSoonReason = motivo;
            saveSoonPending = true;
            saveSoonRemainingSeconds = SaveSoonDebounceSeconds;
            // Durante carga/transición TickSaveSoon difiere la escritura, pero conserva
            // la solicitud para persistir al terminar la carga o en el siguiente tick.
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

            if (Application.isBatchMode && !ForceIgnoreBatchModeForTests)
            {
                string cacheDir = !string.IsNullOrEmpty(Application.temporaryCachePath) ? Application.temporaryCachePath : Path.GetTempPath();
                string batchDir = Path.Combine(cacheDir, "BatchmodeIsolation");
                if (!Directory.Exists(batchDir))
                {
                    try { Directory.CreateDirectory(batchDir); } catch { }
                }
                return Path.Combine(batchDir, SAVE_FILE_NAME);
            }

            string persistDir = PersistentDataPathProviderForTests != null
                ? PersistentDataPathProviderForTests()
                : Application.persistentDataPath;

            if (!TryEnsurePersistentDirectory(persistDir))
            {
                return null;
            }

            return Path.Combine(persistDir, SAVE_FILE_NAME);
        }

        private static bool TryEnsurePersistentDirectory(string persistDir)
        {
            if (string.IsNullOrWhiteSpace(persistDir))
            {
                Debug.LogError("[SaveManager] Application.persistentDataPath está vacío o no disponible; no se usará la ruta temporal para evitar pérdida de partida.");
                return false;
            }

            Exception lastException = null;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    if (EnsureDirectoryForTests != null)
                    {
                        if (EnsureDirectoryForTests(persistDir))
                        {
                            return true;
                        }
                    }
                    else
                    {
                        if (!Directory.Exists(persistDir))
                        {
                            Directory.CreateDirectory(persistDir);
                        }
                        if (Directory.Exists(persistDir))
                        {
                            return true;
                        }
                    }
                }
                catch (Exception ex)
                {
                    lastException = ex;
                }
            }

            string reason = lastException != null ? lastException.Message : "el directorio no existe tras el reintento";
            Debug.LogError($"[SaveManager] No se pudo crear ni acceder al directorio persistente '{persistDir}' tras reintentar ({reason}). No se usará la ruta temporal ni se sobrescribirá el guardado existente.");
            return false;
        }

        // SessionState sobrevive a la recarga de dominio anterior a Awake.
        public static bool InMemoryFirstSession
        {
            get
            {
#if UNITY_EDITOR
                return UnityEditor.SessionState.GetBool("VDC.FirstSession.Memory", false) ||
                       UnityEditor.SessionState.GetBool("VDC.Service.Memory", false);
#else
                return false;
#endif
            }
        }

        public static bool HasSaveFile()
        {
            if (InMemoryFirstSession) return false;
            string path = ResolveSaveFilePath();
            return !string.IsNullOrEmpty(path) && File.Exists(path);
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
            saveSoonPending = false;
            saveSoonRemainingSeconds = 0f;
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

        private void Update()
        {
            TickSaveSoon(Time.unscaledDeltaTime);
        }

        protected void TickSaveSoon(float unscaledDeltaTime)
        {
            if (!saveSoonPending) return;
            if (_applicationQuitting)
            {
                saveSoonPending = false;
                saveSoonRemainingSeconds = 0f;
                return;
            }

            // Diferir mientras carga/transición: no descartar la solicitud.
            if (IsLoadingSession) return;

            if (unscaledDeltaTime > 0f)
            {
                saveSoonRemainingSeconds -= unscaledDeltaTime;
            }

            if (saveSoonRemainingSeconds > 0f) return;

            saveSoonPending = false;
            saveSoonRemainingSeconds = 0f;

            var save = CurrentSave;
            if (save == null || !save.hasStartedGame) return;

            // Evitar guardado redundante si otro flujo ya persistió y limpió el dirty.
            if (!isSaveDirty) return;

            bool ok = SaveGame();
            if (ok)
            {
                isSaveDirty = false;
            }
        }

        private System.Collections.IEnumerator AutosaveLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(autosaveIntervalSeconds);
                if (isSaveDirty && !LoadingSession && currentSaveData != null && currentSaveData.hasStartedGame)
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
        private readonly AppInterruption interruption = new AppInterruption();
        private bool loadingData;
        protected virtual bool IsLoadingSession => LoadingSession;
        private bool LoadingSession =>
            loadingData || VillaDelChef.NPC.ShopTransitionManager.IsTransitioning ||
            (UI.PrologueController.Instance != null && UI.PrologueController.Instance.IsEnteringRestaurant) ||
            (Managers.CustomerManager.Instance != null && Managers.CustomerManager.Instance.IsRestoringWaitingDiners);

        private bool ShouldSkipBackgroundOrEditModeSave()
        {
            if (Application.isBatchMode && !ForceIgnoreBatchModeForTests) return true;
            return !Application.isPlaying && !HasIsolatedSaveForTests();
        }

        private bool HasIsolatedSaveForTests()
        {
            // SaveGame prioriza la ruta de instancia. Ignorar batch no aísla el archivo.
            try
            {
                string path = saveFilePath;
                if (string.IsNullOrEmpty(path))
                {
                    if (string.IsNullOrEmpty(saveFilePathOverride) && PersistentDataPathProviderForTests == null)
                        return false;
                    path = ResolveSaveFilePath();
                }
                if (string.IsNullOrEmpty(path)) return false;
                string realSavePath = Path.GetFullPath(Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME));
                string currentPath = Path.GetFullPath(path);
                if (string.Equals(currentPath, realSavePath, StringComparison.OrdinalIgnoreCase)) return false;
                // Fijar la ruta validada si el proveedor cambia entre llamadas.
                saveFilePath = currentPath;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            interruption.SetPause(pauseStatus);
            if (pauseStatus)
            {
                if (ShouldSkipBackgroundOrEditModeSave()) return;
                kitchenPauseTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (VillaDelChef.Building.BuildManager.Instance is var buildMgr && buildMgr != null && buildMgr.IsMovingExistingObject)
                {
                    buildMgr.CancelSelection();
                }
                SaveOnBackground();
            }
            else
            {
                // Contrato unificado: la pausa de app congela tanto paciencia como cocción/electrodomésticos.
                kitchenPauseTimestamp = 0;
            }
        }

        /// <summary>
        /// Android puede matar el proceso en segundo plano sin entregar OnApplicationQuit.
        /// La pérdida de foco (permisos, multi-ventana, notificaciones) no siempre viene
        /// acompañada de OnApplicationPause, por eso también se guarda aquí.
        /// </summary>
        private void OnApplicationFocus(bool hasFocus)
        {
            interruption.SetFocus(hasFocus);
            if (hasFocus) return;
            SaveOnBackground();
        }

        /// <summary>
        /// Guardado de segundo plano (pausa / pérdida de foco). Nunca escribe durante el
        /// cierre ni una partida que todavía no ha comenzado, para no reemplazar un save
        /// existente con datos por defecto a medio inicializar.
        /// </summary>
        private void SaveOnBackground()
        {
            if (_applicationQuitting) return;
            if (ShouldSkipBackgroundOrEditModeSave()) return;
            SaveLifecycleSnapshot();
        }

        internal void SaveBeforeQuit()
        {
            interruption.SetPause(true);
            SaveOnBackground();
        }

        // CurrentSave admite cambios directos sin MarkDirty. Solo serializar para
        // comparar cuando el evento parece duplicado y ya hay una escritura.
        private string lastSavedJson;
        private bool MatchesLastSave()
        {
            SaveData save = CurrentSave;
            return lastSavedJson != null && save != null && lastSavedJson == JsonUtility.ToJson(save, true);
        }

        private void SaveLifecycleSnapshot()
        {
            SaveData save = CurrentSave;
            if (save == null || !save.hasStartedGame) return;
            interruption.SaveOnce(Time.frameCount, LoadingSession, isSaveDirty, SaveGame, MatchesLastSave);
        }

        private void OnApplicationQuit()
        {
            // A partir de aquí Unity empieza a desactivar/destruir la jerarquía:
            // las rutinas de limpieza no deben reparentar transforms.
            RuntimeLifecycle.MarkQuitting();
            FinishSession(Application.isBatchMode);
        }

        private void FinishSession(bool batchMode)
        {
            try
            {
                if (!batchMode && !_applicationQuitting && (Application.isPlaying || HasIsolatedSaveForTests()))
                    SaveLifecycleSnapshot();
            }
            finally
            {
                _applicationQuitting = true;
            }
        }

        // Los valores iniciales de SaveData también aparecen al leer {}. Comprobar
        // por separado las estadísticas históricas permite aceptar incluso cero.
        [Serializable]
        private sealed class SaveStats
        {
            public int coins = int.MinValue;
            public int level = int.MinValue;
            public int experience = int.MinValue;
            public int reputation = int.MinValue;
            public int currentDay = int.MinValue;
            public int gameDay = int.MinValue;
            public int gameTimeMinutes = int.MinValue;
        }

        private static bool HasSavedStats(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) throw new FormatException("Save vacío");
            var stats = new SaveStats();
            JsonUtility.FromJsonOverwrite(json, stats);
            return stats.coins != int.MinValue || stats.level != int.MinValue ||
                   stats.experience != int.MinValue || stats.reputation != int.MinValue ||
                   stats.currentDay != int.MinValue || stats.gameDay != int.MinValue ||
                   stats.gameTimeMinutes != int.MinValue;
        }

        // Algunas partidas parciales antiguas solo contienen progreso, sin estadísticas.
        private static bool HasSavedProgress(SaveData data)
        {
            return data.campañaGlobalCompletada || data.campanaGlobalCompletada || data.campañaCompletada ||
                   data.ch01Completed || data.completedObjectives?.Count > 0 ||
                   data.tutorialCompleted || data.tutorialStep > 0 || data.prologueCompleted || data.prologueStep > 0 ||
                   !string.IsNullOrWhiteSpace(data.playerName) || !string.IsNullOrWhiteSpace(data.selectedPlayerCharacterID) ||
                   data.customersServedTotal > 0 || data.inventory?.Count > 0 || data.placedFurniture?.Count > 0 ||
                   data.quests?.Count > 0 || data.cropPlots?.Count > 0 || data.vendors?.Count > 0 ||
                   data.craftingStations?.Count > 0 || data.unlockedExpansions?.Count > 0 || data.unlockedRecipes?.Count > 0 ||
                   data.activeCookingStations?.Count > 0 || data.deliveryCounterDishes?.Count > 0 || data.kitchenCarriedDishes?.Count > 0;
        }

        private static SaveData ReadSave(string json)
        {
            bool hasStats = HasSavedStats(json);
            // Overwrite conserva el centinela cuando falta la clave, incluso si
            // el constructor de una partida nueva inicializa otra version.
            var data = new SaveData { saveVersion = -1 };
            JsonUtility.FromJsonOverwrite(json, data);
            if (!hasStats && !HasSavedProgress(data))
                throw new FormatException("Save sin datos de juego");

            if (data.saveVersion == -1)
            {
                data.saveVersion = 1;
                // Ante la duda, exigir confirmacion antes de reemplazar el archivo.
                data.hasStartedGame = true;
            }
            return data;
        }

        // El progreso sin conexión se limita a 8 horas por carga, también al restaurar un respaldo.
        private const long MaxOfflineSeconds = 8 * 60 * 60;

        private static long CalculateOfflineSeconds(long lastSaveTimestampSeconds)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (lastSaveTimestampSeconds <= 0 || lastSaveTimestampSeconds >= now) return 0;
            return Math.Min(now - lastSaveTimestampSeconds, MaxOfflineSeconds);
        }

        public void LoadOrCreateData()
        {
            if (loadingData) return;
            loadingData = true;
            try { LoadOrCreateDataCore(); }
            finally { loadingData = false; }
        }

        private void LoadOrCreateDataCore()
        {
            if (InMemoryFirstSession)
            {
#if UNITY_EDITOR
                string snapshot = UnityEditor.SessionState.GetBool("VDC.Service.Memory", false)
                    ? UnityEditor.SessionState.GetString("VDC.Service.Snapshot", "") : "";
                if (currentSaveData == null && snapshot.Length != 0)
                {
                    currentSaveData = ReadSave(snapshot);
                    MigrateSaveIfNeeded(currentSaveData);
                    if (MigrateChileanEconomyIfNeeded(currentSaveData)) MarkDirty();
                    ApplySessionLoadPolicy(currentSaveData);
                    NotifyLoadGame(currentSaveData);
                }
#endif
                if (currentSaveData == null) CreateDefaultSave();
                return;
            }
            if (string.IsNullOrEmpty(saveFilePath)) saveFilePath = ResolveSaveFilePath();
            if (string.IsNullOrEmpty(saveFilePath))
            {
                Debug.LogError("[SaveManager] No se pudo acceder al directorio persistente al cargar. Se mantendrán datos en memoria sin sobrescribir el guardado existente.");
                RestoredFromBackup = false;
                if (currentSaveData == null) CreateDefaultSave();
                return;
            }
            string backupPath = saveFilePath + ".bak";

            if (File.Exists(saveFilePath))
            {
                try
                {
                    Debug.Log("[SaveManager][Trace] before JSON read");
                    string json = File.ReadAllText(saveFilePath);
                    currentSaveData = ReadSave(json);
                    Debug.Log("[SaveManager][Trace] after JSON deserialize");
                    
                    // Calculate offline time
                    OfflineSecondsElapsed = CalculateOfflineSeconds(currentSaveData.lastSaveTimestampSeconds);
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
                    pendingPrimaryCopy = !TryPreserveCorruptSave(saveFilePath);
                }
            }

            // Attempt backup restore
            if (File.Exists(backupPath))
            {
                try
                {
                    string json = File.ReadAllText(backupPath);
                    currentSaveData = ReadSave(json);
                    OfflineSecondsElapsed = CalculateOfflineSeconds(currentSaveData.lastSaveTimestampSeconds);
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
                    pendingBackupCopy = !TryPreserveCorruptSave(backupPath);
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
            data.SyncCampaignCompletion();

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
                Debug.Log($"[SaveManager] Migración a v3 completada. prologueCompleted={data.prologueCompleted}, playerName={data.playerName}");
            }

            if (data.saveVersion < CURRENT_SAVE_VERSION)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v{CURRENT_SAVE_VERSION} (Fase 7: Cuaderno + Reseñas + Memoria)...");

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
                        if (data.capitulosDesbloqueados < 0) data.capitulosDesbloqueados = 0;
                        if (data.estrellasFinales < 0) data.estrellasFinales = 0;
                        if (data.puntuacionFinalTotal < 0) data.puntuacionFinalTotal = 0;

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

        private void TryUpdateBackup()
        {
            if (RestoredFromBackup || !File.Exists(saveFilePath)) return;
            if (pendingBackupCopy)
            {
                pendingBackupCopy = !TryPreserveCorruptSave(saveFilePath + ".bak");
                if (pendingBackupCopy) return;
            }

            string backupPath = saveFilePath + ".bak";
            try
            {
                // El principal pudo cambiar desde la carga. Validar antes de rotarlo
                // sin reconstruir todas las colecciones en cada autoguardado.
                using (var reader = new StreamReader(saveFilePath))
                {
                    string json = reader.ReadToEnd();
                    try
                    {
                        if (!HasSavedStats(json)) ReadSave(json);
                    }
                    catch (Exception validationEx)
                    {
                        Debug.LogWarning($"[SaveManager] No se pudo actualizar el backup: principal inválido ({validationEx.Message})");
                        QuarantineInvalidBackup(backupPath);
                        return;
                    }

                    // El respaldo se publica igual que el principal: una copia
                    // interrumpida nunca debe dejar el .bak truncado encima del
                    // respaldo anterior.
                    string backupTempPath = backupPath + ".tmp";
                    try
                    {
                        File.Copy(saveFilePath, backupTempPath, true);
                        CommitTempSave(backupTempPath, backupPath);
                    }
                    finally
                    {
                        try { if (File.Exists(backupTempPath)) File.Delete(backupTempPath); } catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] No se pudo actualizar el backup: {ex.Message}");
            }
        }

        private static bool TryPreserveCorruptSave(string sourcePath)
        {
            try
            {
                string timestamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
                string corruptPath = sourcePath + ".corrupt-" + timestamp;
                if (File.Exists(corruptPath))
                {
                    string suffix = Guid.NewGuid().ToString("N").Substring(0, 6);
                    corruptPath = sourcePath + ".corrupt-" + timestamp + "-" + suffix;
                }

                File.Copy(sourcePath, corruptPath, false);
                Debug.LogWarning($"[SaveManager] Copia forense del save rechazado: {corruptPath}");

                TryPruneCorruptCopies(sourcePath, corruptPath);
                return true;
            }
            catch (FileNotFoundException) { return true; }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] No se pudo preservar copia forense de '{sourcePath}': {ex.Message}");
                return false;
            }
        }

        // También protege la escritura automática de una partida nueva o migrada.
        private bool CanReplacePrimary()
        {
            if (pendingPrimaryCopy)
                pendingPrimaryCopy = !TryPreserveCorruptSave(saveFilePath);
            return !pendingPrimaryCopy;
        }

        private static void TryPruneCorruptCopies(string sourcePath, string freshPath)
        {
            try
            {
                string directory = Path.GetDirectoryName(sourcePath);
                string fileName = Path.GetFileName(sourcePath);
                if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(fileName)) return;

                string prefix = fileName + ".corrupt-";
                string[] files = Directory.GetFiles(directory, prefix + "*");
                if (files == null || files.Length <= 3) return;

                string freshName = Path.GetFileName(freshPath);
                List<string> matches = new List<string>();
                for (int i = 0; i < files.Length; i++)
                {
                    string candidate = files[i];
                    string candidateName = Path.GetFileName(candidate);
                    if (candidateName == freshName) continue;
                    if (!string.IsNullOrEmpty(candidateName) && candidateName.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        matches.Add(candidate);
                    }
                }

                // Reservar una de las tres plazas para la copia de este rechazo.
                if (matches.Count <= 2) return;
                matches.Sort(StringComparer.Ordinal);

                int toDelete = matches.Count - 2;
                for (int i = 0; i < toDelete; i++)
                {
                    string oldPath = matches[i];
                    string oldName = Path.GetFileName(oldPath);
                    if (!string.IsNullOrEmpty(oldName) && oldName.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        File.Delete(oldPath);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] No se pudo limitar copias forenses de '{sourcePath}': {ex.Message}");
            }
        }

        private static void QuarantineInvalidBackup(string backupPath)
        {
            if (string.IsNullOrEmpty(backupPath) || !File.Exists(backupPath)) return;

            string json;
            try
            {
                json = File.ReadAllText(backupPath);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveManager] No se pudo leer el respaldo para validarlo '{backupPath}': {ex.Message}");
                return;
            }

            try
            {
                ReadSave(json);
                return;
            }
            catch (Exception)
            {
                // Respaldo inválido/corrupto.
            }

            if (!HasCorruptCopy(backupPath) && !TryPreserveCorruptSave(backupPath)) return;

            try { if (File.Exists(backupPath)) File.Delete(backupPath); }
            catch (Exception ex) { Debug.LogWarning($"[SaveManager] No se pudo retirar respaldo inválido '{backupPath}': {ex.Message}"); }
        }

        private static bool HasCorruptCopy(string sourcePath)
        {
            try
            {
                string directory = Path.GetDirectoryName(sourcePath);
                string fileName = Path.GetFileName(sourcePath);
                if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(fileName)) return false;
                string[] files = Directory.GetFiles(directory, fileName + ".corrupt-*");
                return files != null && files.Length > 0;
            }
            catch
            {
                return false;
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
            if (!CanReplacePrimary()) return;
            string tempPath = saveFilePath + ".tmp";

            try
            {
                string directory = Path.GetDirectoryName(saveFilePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(tempPath, json);
                if (JsonUtility.FromJson<SaveData>(File.ReadAllText(tempPath)) == null)
                    throw new IOException("Fallo de validación de integridad en la migración persistida.");

                TryUpdateBackup();
                CommitTempSave(tempPath, saveFilePath);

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

#if UNITY_ANDROID && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("libc", EntryPoint = "rename", SetLastError = true)]
        private static extern int RenameSave(string source, string destination);
#endif

        // Ambos archivos están en el mismo directorio. Nunca retirar el destino
        // antes de publicar el temporal, ni siquiera si falla el reemplazo.
        private static void CommitTempSave(string tempPath, string targetPath)
        {
            if (!File.Exists(targetPath))
            {
                File.Move(tempPath, targetPath);
                return;
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                File.Replace(tempPath, targetPath, null, true);
            }
            catch (Exception ex) when (ex is NotSupportedException || ex is IOException)
            {
                if (RenameSave(tempPath, targetPath) != 0)
                    throw new IOException($"rename falló para '{targetPath}' (errno {System.Runtime.InteropServices.Marshal.GetLastWin32Error()}).", ex);
            }
#else
            File.Replace(tempPath, targetPath, null, true);
#endif
        }

        private void NormalizeCollections(SaveData data)
        {
            data?.NormalizeCollections();
        }

        /// <summary>
        /// D20: Indica si una escena jugable corresponde a fuera del restaurante (ciudad o interior de tienda),
        /// donde los subsistemas exclusivos de 02_Restaurant no están presentes y no deben sobrescribir SaveData.
        /// </summary>
        public static bool IsNonRestaurantGameplayScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return false;
            return VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(sceneName) ||
                   string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.CitySceneName, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, VillaDelChef.NPC.ShopTransitionManager.ShopInteriorSceneName, StringComparison.OrdinalIgnoreCase);
        }

        public virtual bool SaveGame()
        {
            if (currentSaveData == null) return false;
            if (VillaDelChef.Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive) return false;

            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            var build = VillaDelChef.Building.BuildManager.Instance;
            bool inRestaurant = string.Equals(activeSceneName,
                VillaDelChef.NPC.ShopTransitionManager.RestaurantSceneName, StringComparison.OrdinalIgnoreCase);

            // F22: Sincronizar temporizadores de frescura y descomposición antes de serializar
            if (VillaDelChef.Managers.PreservationManager.Instance != null)
            {
                VillaDelChef.Managers.PreservationManager.Instance.SyncToSave();
            }

            if (inRestaurant && build != null && build.FurnitureLayoutInitialized)
            {
                // F04: Sincronizar mobiliario colocado en grilla
                build.PopulateSaveData(currentSaveData);

                // F13: Sincronizar estaciones de cocina y mostrador de platos preparados
                VillaDelChef.Cooking.CookingStation.PopulateAllStationsSaveData(currentSaveData);
                if (VillaDelChef.Restaurant.DeliveryCounter.Instance != null)
                {
                    VillaDelChef.Restaurant.DeliveryCounter.Instance.PopulateSaveData(currentSaveData);
                }
                VillaDelChef.Restaurant.Table.PopulateAllTablesSaveData(currentSaveData);
                var diners = VillaDelChef.Managers.CustomerManager.Instance;
                if (diners != null) diners.PopulateWaitingDiners(currentSaveData);
                VillaDelChef.Restaurant.FurnitureSocketHost.PopulateAllSurfaceSlotsSaveData(currentSaveData);

                if (VillaDelChef.Managers.CraftingManager.Instance != null)
                {
                    VillaDelChef.Managers.CraftingManager.Instance.PopulateSaveData(currentSaveData);
                }

                VillaDelChef.Cooking.ApplianceWorkstation.PopulateSaveData(currentSaveData);
            }

            // El huerto, las expansiones y lo que lleva el chef son independientes del plano.
            if (inRestaurant)
            {
                if (VillaDelChef.Managers.FarmingManager.Instance != null)
                    VillaDelChef.Managers.FarmingManager.Instance.PopulateSaveData(currentSaveData);
                VillaDelChef.Cooking.KitchenActor.PopulateCarrySaveData(currentSaveData);
            }

            if (inRestaurant && VillaDelChef.Managers.ExpansionManager.Instance != null)
            {
                VillaDelChef.Managers.ExpansionManager.Instance.PopulateSaveData(currentSaveData);
            }

            // El reloj es la fuente canónica del tiempo de juego. Sincronizarlo justo
            // antes de serializar evita que un guardado manual capture una hora vieja.
            if (VillaDelChef.Managers.WorldClockManager.Instance is var worldClockManagerRef && worldClockManagerRef != null) worldClockManagerRef.SyncToSave();

            // Disparar evento OnSaveGame para que otros sistemas serialicen sus datos
            NotifySaveGame(currentSaveData);
            currentSaveData.SyncCampaignCompletion();

            currentSaveData.lastSaveTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (InMemoryFirstSession)
            {
                lastSavedJson = JsonUtility.ToJson(currentSaveData, true);
                isSaveDirty = false;
                interruption.RecordSave(Time.frameCount);
                return true;
            }
            if (string.IsNullOrEmpty(saveFilePath))
            {
                saveFilePath = ResolveSaveFilePath();
            }
            if (string.IsNullOrEmpty(saveFilePath))
            {
                Debug.LogError("[SaveManager] No se pudo resolver el directorio persistente al guardar; no se usará la ruta temporal ni se sobrescribirá el guardado existente.");
                return false;
            }
            if (string.IsNullOrEmpty(saveFilePathOverride) && (!Application.isBatchMode || ForceIgnoreBatchModeForTests))
            {
                string targetDir = Path.GetDirectoryName(saveFilePath);
                if (!TryEnsurePersistentDirectory(targetDir))
                {
                    return false;
                }
            }
            if (!CanReplacePrimary()) return false;
            string tempPath = saveFilePath + ".tmp";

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
                TryUpdateBackup();

                // 3. Reemplazo seguro de archivo principal
                CommitTempSave(tempPath, saveFilePath);

                if (File.Exists(tempPath))
                {
                    try { File.Delete(tempPath); } catch { }
                }

                RestoredFromBackup = false;
                lastSavedJson = json;
                isSaveDirty = false;
                interruption.RecordSave(Time.frameCount);
                Debug.Log($"[SaveManager] Partida guardada con éxito en {saveFilePath}");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {ex.Message}");
                try { if (File.Exists(tempPath)) File.Delete(tempPath); } catch { }
                return false;
            }
        }

        public bool CanContinueGame()
        {
            return currentSaveData != null && currentSaveData.hasStartedGame;
        }

        public string GetTargetGameplayScene()
        {
            // Un guardado urbano antiguo puede carecer de la marca de prólogo completado.
            bool started = currentSaveData != null && currentSaveData.hasStartedGame;
            string scene = currentSaveData?.currentSceneName;
            // R37: incluso con la ciudad abierta, los guardados urbanos vuelven por la puerta.
            bool redirect = started && IsNonRestaurantGameplayScene(scene);
            VillaDelChef.NPC.ShopTransitionManager.PendingInteriorEntry = redirect;
            if (redirect) return "02_Restaurant";

            if ((!started || !currentSaveData.prologueCompleted) && SceneAvailability.CanLoad("03_Prologue"))
                return "03_Prologue";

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
            PlayerPrefs.DeleteKey("VDC_MusicVolume");
            PlayerPrefs.DeleteKey("VDC_SfxVolume");
            PlayerPrefs.Save();
        }

        public void StartNewGame()
        {
            ClearNewGameTutorialPreferences();
            VillaDelChef.NPC.ShopTransitionManager.ResetTransitionStateForTests();
            ResetSaveData();
            // Casino y pool guardan en archivos propios: la partida nueva no hereda topes ni tacos.
            PartidaNuevaLimpieza.LimpiarDatosDeMinijuegos();
            // F12 (L4_12): ResetSaveData() devuelve musicVolume/sfxVolume al valor por defecto (1f).
            // Sincronizar las fuentes persistentes de AudioManager para que no hereden el
            // volumen de la partida anterior (los setters escriben el mismo valor ya reseteado).
            if (currentSaveData != null)
            {
                VillaDelChef.Managers.AudioManager.ExistingInstance?.SetMusicVolume(currentSaveData.musicVolume);
                VillaDelChef.Managers.AudioManager.ExistingInstance?.SetSFXVolume(currentSaveData.sfxVolume);
            }
            // Una nueva partida debe actualizar tambien el manager que sobrevivio a la escena anterior.
            if (currentSaveData != null && VillaDelChef.Economy.EconomyManager.Instance != null)
            {
                VillaDelChef.Economy.EconomyManager.Instance.RestoreCoinsSnapshot(currentSaveData.coins);
                VillaDelChef.Economy.EconomyManager.Instance.RestoreReputationSnapshot(currentSaveData.reputation);
            }
            if ((VillaDelChef.Narrative.CampaignContractManager.Instance is var campaignContractManagerRef && campaignContractManagerRef != null ? campaignContractManagerRef.activeContract : null) != null)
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
            NormalizeCollections(currentSaveData);
            RestoredFromBackup = false;
            OfflineSecondsElapsed = 0;
            if (VillaDelChef.Managers.PreservationManager.Instance != null)
            {
                VillaDelChef.Managers.PreservationManager.Instance.ResetForNewGame();
            }
            if (VillaDelChef.Managers.WorldClockManager.Instance is var worldClock && worldClock != null)
            {
                worldClock.ReloadFromSave();
            }
            SaveGame();
        }

        public void ResetSaveData()
        {
            if (InMemoryFirstSession)
            {
                CreateDefaultSave();
                return;
            }
            if (string.IsNullOrEmpty(saveFilePath))
            {
                saveFilePath = ResolveSaveFilePath();
            }
            if (string.IsNullOrEmpty(saveFilePath))
            {
                Debug.LogError("[SaveManager] No se pudo resolver el directorio persistente en ResetSaveData; no se borrará ni sobrescribirá ningún archivo existente.");
                RestoredFromBackup = false;
                CreateDefaultSave();
                return;
            }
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

