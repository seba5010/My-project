using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Farming;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class FarmingManager : MonoBehaviour
    {
        public static FarmingManager Instance { get; private set; }

        [Header("Crops Database")]
        public List<CropSO> allCrops = new List<CropSO>();
        public CropSO selectedCrop;

        [Header("Active Plots in World")]
        public List<CropPlot> activePlots = new List<CropPlot>();

        private readonly HarvestBridge harvestBridge = new HarvestBridge();
        private Coroutine tickCoroutine;
        private bool hasStarted;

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
            if (hasStarted)
            {
                StartTickRoutine();
            }
        }

        private void OnDisable()
        {
            if (tickCoroutine != null)
            {
                StopCoroutine(tickCoroutine);
                tickCoroutine = null;
            }
        }

        private void Start()
        {
            hasStarted = true;
            if (allCrops == null || allCrops.Count == 0)
            {
                allCrops = new List<CropSO>(Resources.LoadAll<CropSO>("Crops"));
            }

            if (allCrops.Count > 0 && selectedCrop == null)
            {
                selectedCrop = allCrops[0];
            }

            LoadPlotStates();
            GameEvents.OnCropPlanted += HandleCropPlanted;
            GameEvents.OnCropHarvested += HandleCropHarvested;
            GameEvents.OnCropFertilized += HandleCropFertilized;

            StartTickRoutine();
        }

        private void StartTickRoutine()
        {
            if (tickCoroutine == null)
            {
                tickCoroutine = StartCoroutine(CentralizedFarmingTickRoutine());
            }
        }

        private void HandleCropPlanted(object plot, CropSO crop) => SavePlotStates();

        private void HandleCropHarvested(object plot, CropSO crop, int amount)
        {
            SavePlotStates();
            var recipes = RecipeManager.Instance;
            var clock = WorldClockManager.Instance;
            if (recipes == null || clock == null) return;
            harvestBridge.TryNotify(crop, clock.DayOfPlaythrough, recipes.allRecipes,
                recipes.IsRecipeUnlocked, message => VillaDelChef.UI.HUDController.NotifyPlayer(message));
        }
        private void HandleCropFertilized(object plot) => SavePlotStates();

        private void OnDestroy()
        {
            GameEvents.OnCropPlanted -= HandleCropPlanted;
            GameEvents.OnCropHarvested -= HandleCropHarvested;
            GameEvents.OnCropFertilized -= HandleCropFertilized;
            if (Instance == this) Instance = null;
        }

        private System.Collections.IEnumerator CentralizedFarmingTickRoutine()
        {
            var wait = new WaitForSeconds(1f);
            while (true)
            {
                yield return wait;
                long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                for (int i = 0; i < activePlots.Count; i++)
                {
                    if (activePlots[i] != null && activePlots[i].currentState == PlotState.Growing)
                    {
                        activePlots[i].TickGrowth(now);
                    }
                }
            }
        }

        public CropSO GetSelectedOrAvailableCrop()
        {
            if (selectedCrop != null) return selectedCrop;
            return (allCrops.Count > 0) ? allCrops[0] : null;
        }

        public void SelectCrop(CropSO crop)
        {
            selectedCrop = crop;
        }

        private bool IsPlotIndexUsed(int index)
        {
            for (int i = 0; i < activePlots.Count; i++)
            {
                if (activePlots[i] != null && activePlots[i].plotIndex == index)
                {
                    return true;
                }
            }
            return false;
        }

        public void RegisterPlot(CropPlot plot)
        {
            if (plot == null) return;

            if (!activePlots.Contains(plot))
            {
                // FIX_HUERTO2: Conservar plotIndex válido (>= 0) y único configurado en escena;
                // solo asignar el menor índice libre si falta (< 0) o colisiona con otra parcela activa.
                if (plot.plotIndex < 0 || IsPlotIndexUsed(plot.plotIndex))
                {
                    int nextIndex = 0;
                    while (IsPlotIndexUsed(nextIndex)) nextIndex++;
                    plot.plotIndex = nextIndex;
                }

                activePlots.Add(plot);
                RestorePlotFromSave(plot);
            }
        }

        public void UnregisterPlot(CropPlot plot)
        {
            if (plot != null)
            {
                activePlots.Remove(plot);
            }
        }

        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            if (activePlots.Count == 0 && data.cropPlots != null && data.cropPlots.Count > 0)
            {
                // Preservar snapshot si no hay parcelas cargadas (ej. guardado desde menú principal)
                return;
            }

            if (data.cropPlots == null) data.cropPlots = new List<CropPlotData>();
            data.cropPlots.Clear();

            for (int i = 0; i < activePlots.Count; i++)
            {
                CropPlot plot = activePlots[i];
                if (plot != null)
                {
                    data.cropPlots.Add(new CropPlotData
                    {
                        plotIndex = plot.plotIndex,
                        gridX = plot.gridPosition.x,
                        gridY = plot.gridPosition.y,
                        cropID = plot.plantedCrop != null ? plot.plantedCrop.cropID : "",
                        plantTimestampSeconds = plot.plantTimestampSeconds,
                        isPlanted = plot.currentState != PlotState.Empty,
                        isFertilized = plot.isFertilized
                    });
                }
            }
        }

        private void SavePlotStates()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            PopulateSaveData(SaveManager.Instance.CurrentSave);
        }

        private void LoadPlotStates()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            var savedPlots = SaveManager.Instance.CurrentSave.cropPlots;
            if (savedPlots == null || savedPlots.Count == 0) return;

            for (int i = 0; i < activePlots.Count; i++)
            {
                RestorePlotFromSave(activePlots[i]);
            }
        }

        private void RestorePlotFromSave(CropPlot plot)
        {
            if (plot == null || SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;
            var savedPlots = SaveManager.Instance.CurrentSave.cropPlots;
            if (savedPlots == null || savedPlots.Count == 0) return;

            // FIX_HUERTO2: Buscar primero por plotIndex único para que parcelas con gridPosition (0,0)
            // en escena (ej. índices 3..5) recuperen cada una su cultivo; usar gridX/gridY solo como
            // respaldo para saves antiguos con coordenadas no nulas, evitando robar datos de otra parcela activa.
            var data = savedPlots.Find(p => p != null && p.plotIndex == plot.plotIndex);
            if (data == null && (plot.gridPosition.x != 0 || plot.gridPosition.y != 0))
            {
                data = savedPlots.Find(p => p != null &&
                    p.gridX == plot.gridPosition.x && p.gridY == plot.gridPosition.y &&
                    !activePlots.Exists(ap => ap != null && ap != plot && ap.plotIndex == p.plotIndex));
            }

            if (data != null && data.isPlanted && !string.IsNullOrEmpty(data.cropID))
            {
                CropSO crop = allCrops.Find(c => c != null && c.cropID == data.cropID);
                if (crop != null)
                {
                    plot.RestoreState(crop, data.plantTimestampSeconds, data.isFertilized);
                }
            }
            else if (data != null && !data.isPlanted)
            {
                plot.RestoreState(null, 0, false);
            }
        }
    }
}
