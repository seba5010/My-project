using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class CraftingManager : MonoBehaviour
    {
        private static CraftingManager _instance;
        public static CraftingManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<CraftingManager>();
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("Recipes Database")]
        public List<CraftingRecipeSO> allCraftRecipes = new List<CraftingRecipeSO>();

        [Header("Active Stations")]
        public List<CraftingStation> activeStations = new List<CraftingStation>();

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            LoadRecipesDatabase();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            LoadFromSave();
        }

        private Coroutine ticker;

        private void OnEnable()
        {
            if (_instance == this) ticker = StartCoroutine(CentralizedCraftingTickRoutine());
        }

        private void OnDisable()
        {
            if (ticker != null) StopCoroutine(ticker);
            ticker = null;
        }

        internal static bool Drives(CraftingStation station) =>
            _instance != null && _instance.ticker != null && _instance.activeStations.Contains(station);

        private System.Collections.IEnumerator CentralizedCraftingTickRoutine()
        {
            var wait = new WaitForSeconds(0.5f);
            while (true)
            {
                yield return wait;
                // H-05: mientras el juego esté en pausa (Time.timeScale = 0) la elaboración
                // no avanza; se reanuda con el tiempo de juego.
                if (Time.timeScale <= 0f) continue;
                long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                for (int i = 0; i < activeStations.Count; i++)
                {
                    if (activeStations[i] != null && (activeStations[i].currentState == CraftingState.Crafting||activeStations[i].currentState == CraftingState.ReadyToCollect))
                    {
                        activeStations[i].TickCrafting(0.5f, now);
                    }
                }
            }
        }

        public void LoadRecipesDatabase()
        {
            var loaded = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            allCraftRecipes.Clear();
            if (loaded != null && loaded.Length > 0)
            {
                foreach (var r in loaded)
                {
                    if (VillaDelChef.Cooking.ProductionRecipeValidation.Valid(r))
                    {
                        allCraftRecipes.Add(r);
                    }
                    else if (r != null)
                    {
                        Debug.LogWarning($"[CraftingManager] Receta incompleta excluida del catálogo: '{r.name}' (craftID: '{r.craftID}')");
                    }
                }
            }
        }

        public void RegisterStation(CraftingStation station)
        {
            if (station != null && !activeStations.Contains(station))
            {
                activeStations.Add(station);
                RestoreStationFromSave(station);
            }
        }

        public void UnregisterStation(CraftingStation station)
        {
            if (station != null && activeStations.Contains(station))
            {
                activeStations.Remove(station);
            }
        }

        public List<CraftingRecipeSO> GetRecipesForStation(CraftingStationType stationType)
        {
            List<CraftingRecipeSO> matching = new List<CraftingRecipeSO>();
            foreach (var recipe in allCraftRecipes)
            {
                if (recipe != null && recipe.availableInRecipeBook && recipe.requiredStation == stationType)
                {
                    matching.Add(recipe);
                }
            }
            return matching;
        }

        public CraftingRecipeSO GetRecipeByID(string craftID)
        {
            if (string.IsNullOrEmpty(craftID)) return null;
            return allCraftRecipes.Find(r => r != null && r.craftID == craftID);
        }

        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            if (SaveManager.IsNonRestaurantGameplayScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                return;
            }
            if (data.craftingStations == null)
            {
                data.craftingStations = new List<CraftingStationSaveEntry>();
            }
            data.craftingStations.Clear();
            CookingRules.MarkLiveSnapshot(data.craftingStations);

            for (int i = 0; i < activeStations.Count; i++)
            {
                var s = activeStations[i];
                if (s == null) continue;

                var entry = new CraftingStationSaveEntry
                {
                    instanceID = s.instanceID, stationID = $"craft_station_{i}",
                    stationType = s.stationType.ToString(),
                    gridX = s.gridPosition.x,
                    gridY = s.gridPosition.y,
                    currentCraftID = s.currentRecipe != null ? s.currentRecipe.craftID : "",
                    remainingTime = s.GetRemainingSeconds(),
                    totalDuration = s.totalCraftTime,
                    isReadyToCollect = (s.currentState == CraftingState.ReadyToCollect),
                    isBurnt = s.currentState==CraftingState.Burnt,
                    readyElapsed = s.readyElapsed,
                    collectionGraceSeconds = s.GraceSeconds,
                    craftStartTimestampSeconds = s.craftStartTimestampUTC,
                    craftFinishTimestampSeconds = s.craftFinishTimestampUTC
                };
                data.craftingStations.Add(entry);
            }
        }

        public void SaveToCurrentSave()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            PopulateSaveData(SaveManager.Instance.CurrentSave);
        }

        public void LoadFromSave()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;

            var list = SaveManager.Instance.CurrentSave.craftingStations;
            if (list == null || list.Count == 0) return;

            foreach (var station in activeStations)
            {
                RestoreStationFromSave(station);
            }
        }

        private void RestoreStationFromSave(CraftingStation station)
        {
            if (station == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            var list = SaveManager.Instance.CurrentSave.craftingStations;
            if (list == null || list.Count == 0) return;

            var entry = list.Find(e => e != null && (!string.IsNullOrEmpty(e.instanceID)?e.instanceID==station.instanceID:e.gridX == station.gridPosition.x && e.gridY == station.gridPosition.y));
            if (entry == null || string.IsNullOrEmpty(entry.currentCraftID)) return;

            var recipe = GetRecipeByID(entry.currentCraftID);
            // Las preparaciones de la mesa se generan desde Recipes, fuera del catálogo de crafting.
            if (recipe == null && station.stationType == CraftingStationType.MesaAmasado)
            {
                var prep = Resources.Load<RecipeSO>("Recipes/" + entry.currentCraftID);
                if (ApplianceWorkstation.IsTablePreparation(prep) && prep.recipeID == entry.currentCraftID)
                    recipe = ApplianceWorkstation.Ensure(station).PreparationCraft(prep);
            }
            if (recipe == null || recipe.requiredStation != station.stationType) return;

            station.currentRecipe = recipe;
            station.totalCraftTime = entry.totalDuration>0?entry.totalDuration:recipe.craftTimeSeconds;

            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long offlineSecs = CookingRules.OfflineForSnapshot(list);
            // El vencimiento UTC original incluye las pausas anteriores al guardado.
            float remaining = entry.remainingTime - offlineSecs;

            station.savedGraceSeconds=entry.collectionGraceSeconds;
            station.readyElapsed=entry.isReadyToCollect||entry.isBurnt?entry.readyElapsed+offlineSecs:Mathf.Max(0,-remaining);
            if (entry.isBurnt||entry.isReadyToCollect || remaining <= 0f)
            {
                station.currentState = entry.isBurnt||station.CanSpoil&&station.readyElapsed>=station.GraceSeconds?CraftingState.Burnt:CraftingState.ReadyToCollect;
                station.currentCraftTimer = station.totalCraftTime;
                station.craftStartTimestampUTC = 0;
                station.craftFinishTimestampUTC = 0;
            }
            else
            {
                station.currentState = CraftingState.Crafting;
                station.currentCraftTimer = Mathf.Max(0f, station.totalCraftTime - remaining);
                station.craftFinishTimestampUTC = now + (long)Mathf.Ceil(remaining);
                station.craftStartTimestampUTC = now - (long)Mathf.Floor(station.currentCraftTimer);
            }
            station.UpdateVisuals();
        }
    }
}

