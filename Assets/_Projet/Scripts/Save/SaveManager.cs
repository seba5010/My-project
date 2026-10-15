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

        public const int CURRENT_SAVE_VERSION = 4;
        private const string SAVE_FILE_NAME = "villadelchef_save.json";
        private string saveFilePath;
        private SaveData currentSaveData;

        public SaveData CurrentSave => currentSaveData;
        public SaveData SaveData => currentSaveData;
        public long OfflineSecondsElapsed { get; private set; }
        public bool RestoredFromBackup { get; private set; } = false;

        [Header("Autosave Settings")]
        public float autosaveIntervalSeconds = 60f;
        private bool isSaveDirty = false;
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
                    SaveGame();
                    isSaveDirty = false;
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
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    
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
                    currentSaveData = JsonUtility.FromJson<SaveData>(json);
                    long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    OfflineSecondsElapsed = Math.Max(0, now - currentSaveData.lastSaveTimestampSeconds);
                    RestoredFromBackup = true;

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
                Debug.Log($"[SaveManager] Migrando partida guardada de v{data.saveVersion} a v{CURRENT_SAVE_VERSION} (Fase 4: Persistencia y Mobiliario)...");
                if (data.placedFurniture == null) data.placedFurniture = new List<PlacedFurnitureData>();
                if (data.pendingFurnitureToPlace == null) data.pendingFurnitureToPlace = new List<string>();
                if (data.activeCookingStations == null) data.activeCookingStations = new List<CookingStationSaveEntry>();
                if (data.deliveryCounterDishes == null) data.deliveryCounterDishes = new List<ReadyDishSaveEntry>();

                data.saveVersion = CURRENT_SAVE_VERSION;
                SaveGame();
                Debug.Log($"[SaveManager] Migración a v{CURRENT_SAVE_VERSION} completada con éxito.");
            }
        }

        public void SaveGame()
        {
            if (currentSaveData == null) return;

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

            // Sincronizar subsistemas adicionales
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

                // 1. F14: Escribir a archivo temporal y validar integridad
                File.WriteAllText(tempPath, json);

                var validationCheck = JsonUtility.FromJson<SaveData>(File.ReadAllText(tempPath));
                if (validationCheck == null)
                {
                    throw new IOException("Fallo de validación de integridad en archivo temporal guardado.");
                }

                // 2. F14: Actualizar backup previo si existe save principal válido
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

                // 3. F14: Reemplazo atómico de archivo principal
                if (File.Exists(saveFilePath))
                {
                    try
                    {
                        File.Replace(tempPath, saveFilePath, null, true);
                    }
                    catch
                    {
                        File.Delete(saveFilePath);
                        File.Move(tempPath, saveFilePath);
                    }
                }
                else
                {
                    File.Move(tempPath, saveFilePath);
                }

                if (File.Exists(tempPath))
                {
                    File.Delete(tempPath);
                }

                RestoredFromBackup = false;
                isSaveDirty = false;
                Debug.Log($"[SaveManager] Partida guardada atómicamente con éxito en {saveFilePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Failed to save game: {ex.Message}");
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
