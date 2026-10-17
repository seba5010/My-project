using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.Save
{
    public class SaveManager : MonoBehaviour
    {
        private static SaveManager _instance;
        public static SaveManager Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<SaveManager>();
#else
                    _instance = FindObjectOfType<SaveManager>();
#endif
                    if (_instance == null)
                    {
                        var go = new GameObject("SaveManager");
                        _instance = go.AddComponent<SaveManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public const int CURRENT_SAVE_VERSION = 5;
        private const string SAVE_FILE_NAME = "villadelchef_save.json";
        private string saveFilePath;
        private SaveData currentSaveData;

        public SaveData CurrentSave => currentSaveData;
        public SaveData SaveData => currentSaveData;
        public long OfflineSecondsElapsed { get; private set; }
        public bool RestoredFromBackup { get; private set; } = false;

        [Header("Autosave Settings")]
        public float autosaveIntervalSeconds = 60f;
        public bool isSaveDirty = false;
        private Coroutine autosaveCoroutine;

        public void MarkDirty()
        {
            isSaveDirty = true;
        }

        public static bool HasSaveFile()
        {
            string path = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
            return File.Exists(path);
        }

        private void Awake()
        {
            if (_instance == null)
            {
                // F01: Si este componente está adjunto a un GameObject compartido con otros managers o con un transform.parent,
                // creamos un GameObject persistente dedicado exclusivo para SaveManager, evitando arrastrar sistemas de escena con DontDestroyOnLoad.
                bool isSharedObject = (transform.parent != null) || (GetComponents<MonoBehaviour>().Length > 1);
                if (isSharedObject)
                {
                    var persistentGO = new GameObject("SaveManager_Persistent");
                    _instance = persistentGO.AddComponent<SaveManager>();
                    DontDestroyOnLoad(persistentGO);
                    _instance.saveFilePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
                    _instance.LoadOrCreateData();
                    Destroy(this);
                    return;
                }

                _instance = this;
                DontDestroyOnLoad(gameObject);
                saveFilePath = Path.Combine(Application.persistentDataPath, SAVE_FILE_NAME);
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
            GameEvents.OnRecipeMasteryUpgraded += OnPersistentChangeMastery;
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
            GameEvents.OnRecipeMasteryUpgraded -= OnPersistentChangeMastery;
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
        private void OnPersistentChangeMastery(string _, int __) => MarkDirty();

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

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveGame();
            }
        }

        private void OnApplicationQuit()
        {
            SaveGame();
        }

        public void LoadOrCreateData()
        {
            string backupPath = saveFilePath + ".bak";

            if (File.Exists(saveFilePath))
            {
                try
                {
                    string json = File.ReadAllText(saveFilePath);
                    if (string.IsNullOrWhiteSpace(json) || json.Length < 10)
                    {
                        throw new IOException("Archivo de guardado principal vacío o truncado.");
                    }
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    if (currentSaveData == null)
                    {
                        throw new IOException("Fallo de deserialización de JSON principal.");
                    }
                    
                    // Calculate offline time
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    OfflineSecondsElapsed = Math.Max(0, now - currentSaveData.lastSaveTimestampSeconds);
                    RestoredFromBackup = false;

                    // Centralized migration for older saves (e.g. v1 -> v2 -> v3)
                    MigrateSaveIfNeeded(currentSaveData);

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
                    if (string.IsNullOrWhiteSpace(json) || json.Length < 10)
                    {
                        throw new IOException("Archivo backup vacío o corrupto.");
                    }
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    if (currentSaveData == null)
                    {
                        throw new IOException("Fallo de deserialización de JSON en backup.");
                    }

                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    OfflineSecondsElapsed = Math.Max(0, now - currentSaveData.lastSaveTimestampSeconds);
                    RestoredFromBackup = true;

                    // Autorreparar el archivo principal truncado desde el backup íntegro
                    try
                    {
                        File.Copy(backupPath, saveFilePath, true);
                        Debug.Log("[SaveManager] Archivo principal autorreparado exitosamente desde backup.");
                    }
                    catch (Exception repEx)
                    {
                        Debug.LogWarning($"[SaveManager] No se pudo sobrescribir archivo principal tras restaurar backup: {repEx.Message}");
                    }

                    // Centralized migration for older saves (e.g. v1 -> v2 -> v3)
                    MigrateSaveIfNeeded(currentSaveData);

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

        private void MigrateSaveIfNeeded(SaveData data)
        {
            if (data == null) return;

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

            if (data.saveVersion < 4)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v4 (Fase 4: Persistencia y Mobiliario)...");
                NormalizeCollections(data);
                data.saveVersion = 4;
            }

            if (data.saveVersion < CURRENT_SAVE_VERSION)
            {
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v{CURRENT_SAVE_VERSION} (Maestría Culinaria 5 Estrellas y Expansiones)...");
                NormalizeCollections(data);

                if (data.recipeMastery != null)
                {
                    foreach (var entry in data.recipeMastery)
                    {
                        if (entry != null)
                        {
                            if (entry.successfulServings <= 0 && entry.preparationCount > 0)
                            {
                                entry.successfulServings = entry.preparationCount;
                            }
                            entry.masteryStars = VillaDelChef.Managers.RecipeMasteryManager.CalculateStarsFromServings(entry.successfulServings);
                        }
                    }
                }

                data.saveVersion = CURRENT_SAVE_VERSION;
                SaveGame();
                Debug.Log($"[SaveManager] Migración a v{CURRENT_SAVE_VERSION} completada con éxito.");
            }
        }

        private void NormalizeCollections(SaveData data)
        {
            if (data == null) return;
            if (data.placedFurniture == null) data.placedFurniture = new List<PlacedFurnitureData>();
            if (data.pendingFurnitureToPlace == null) data.pendingFurnitureToPlace = new List<string>();
            if (data.activeCookingStations == null) data.activeCookingStations = new List<CookingStationSaveEntry>();
            if (data.deliveryCounterDishes == null) data.deliveryCounterDishes = new List<ReadyDishSaveEntry>();
            if (data.kitchenCarriedDishes == null) data.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            if (data.inventory == null) data.inventory = new List<InventoryItemEntry>();
            if (data.cropPlots == null) data.cropPlots = new List<CropPlotData>();
            if (data.quests == null) data.quests = new List<QuestSaveData>();
            if (data.vendors == null) data.vendors = new List<VendorSaveData>();
            if (data.craftingStations == null) data.craftingStations = new List<CraftingStationSaveEntry>();
            if (data.unlockedExpansions == null) data.unlockedExpansions = new List<string>();
            if (data.unlockedRecipes == null) data.unlockedRecipes = new List<string>();
            if (data.recipeMastery == null) data.recipeMastery = new List<RecipeMasteryEntry>();
            if (data.dailyMenuSpecialRecipeIDs == null) data.dailyMenuSpecialRecipeIDs = new List<string>();

            // Garantizar que si el reloj no fue inicializado o quedó en 0, inicie siempre de día (09:00 AM)
            if (data.gameTimeMinutes <= 0) data.gameTimeMinutes = 540;
            if (data.gameDay <= 0) data.gameDay = 1;
            if (data.currentDay <= 0) data.currentDay = 1;
            if (data.dayTimeSeconds <= 0f) data.dayTimeSeconds = 337.5f;
        }

        public bool SaveGame()
        {
            if (currentSaveData == null) return false;

            // F22: Sincronizar temporizadores de frescura y descomposición antes de serializar
            if (VillaDelChef.Managers.PreservationManager.Instance != null)
            {
                VillaDelChef.Managers.PreservationManager.Instance.SyncToSave();
            }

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

            // Sincronizar platos transportados activamente por KitchenActor
            if (currentSaveData.kitchenCarriedDishes == null) currentSaveData.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            currentSaveData.kitchenCarriedDishes.Clear();
            foreach (var a in VillaDelChef.Cooking.KitchenActor.ActiveActors)
            {
                if (a != null && a.CarriedDish != null && a.CarriedDish.recipeData != null)
                {
                    currentSaveData.kitchenCarriedDishes.Add(new ReadyDishSaveEntry
                    {
                        recipeID = a.CarriedDish.recipeData.recipeID,
                        appliedDressingID = a.CarriedDish.appliedDressing != null ? a.CarriedDish.appliedDressing.ingredientID : "",
                        dressingTipBonus = a.CarriedDish.dressingTipBonus,
                        heatLevel = a.CarriedDish.heatLevel,
                        kitchenMasteryCredited = a.CarriedDish.kitchenMasteryCredited,
                        slotIndex = currentSaveData.kitchenCarriedDishes.Count
                    });
                }
            }

            // Sincronizar subsistemas adicionales
            if (VillaDelChef.Managers.FarmingManager.Instance != null)
            {
                VillaDelChef.Managers.FarmingManager.Instance.PopulateSaveData(currentSaveData);
            }
            if (VillaDelChef.Managers.CraftingManager.Instance != null)
            {
                VillaDelChef.Managers.CraftingManager.Instance.PopulateSaveData(currentSaveData);
            }
            if (VillaDelChef.Managers.ExpansionManager.Instance != null)
            {
                VillaDelChef.Managers.ExpansionManager.Instance.PopulateSaveData(currentSaveData);
            }

            currentSaveData.lastSaveTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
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
                        File.Replace(tempPath, saveFilePath, backupPath, true);
                        replacedSuccessfully = true;
                    }
                    catch (Exception replaceEx)
                    {
                        Debug.LogWarning($"[SaveManager] File.Replace no disponible o con fallo: {replaceEx.Message}. Realizando swap seguro vía Move.");
                        try
                        {
                            if (!File.Exists(backupPath))
                            {
                                File.Copy(saveFilePath, backupPath, true);
                            }
                            File.Delete(saveFilePath);
                            File.Move(tempPath, saveFilePath);
                            replacedSuccessfully = true;
                        }
                        catch (Exception swapEx)
                        {
                            Debug.LogError($"[SaveManager] Falló swap seguro: {swapEx.Message}. Restaurando desde backup.");
                            if (File.Exists(backupPath))
                            {
                                File.Copy(backupPath, saveFilePath, true);
                            }
                            throw;
                        }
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
            return "02_Restaurant";
        }

        public void StartNewGame()
        {
            ResetSaveData();
            if (currentSaveData != null)
            {
                currentSaveData.hasStartedGame = true;
                currentSaveData.prologueCompleted = false;
                currentSaveData.restaurantOpen = false;
                currentSaveData.gameTimeMinutes = 540; // 09:00 AM (Pleno Día Soleado)
                currentSaveData.gameDay = 1;
                currentSaveData.currentDay = 1;
                currentSaveData.dayTimeSeconds = 337.5f;
                SaveGame();
            }
        }

        private void CreateDefaultSave()
        {
            currentSaveData = new SaveData
            {
                saveVersion = CURRENT_SAVE_VERSION,
                coins = 200,
                experience = 0,
                level = 1,
                reputation = 10,
                hasStartedGame = false,
                starterItemsGranted = false,
                prologueCompleted = false,
                restaurantOpen = false,
                gameTimeMinutes = 540, // 09:00 AM (Pleno Día Soleado)
                gameDay = 1,
                currentDay = 1,
                dayTimeSeconds = 337.5f,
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
