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

        private void Start()
        {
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

            StartCoroutine(CentralizedFarmingTickRoutine());
        }

        private void HandleCropPlanted(object plot, CropSO crop) => SavePlotStates();
        private readonly HarvestBridge harvestBridge = new HarvestBridge();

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

        public void RegisterPlot(CropPlot plot)
        {
            if (plot == null) return;

            if (!activePlots.Contains(plot))
            {
                // R04: Asignar el menor índice no ocupado para evitar colisiones tras venta/destrucción de parcelas
                int nextIndex = 0;
                HashSet<int> usedIndices = new HashSet<int>();
                for (int i = 0; i < activePlots.Count; i++)
                {
                    if (activePlots[i] != null) usedIndices.Add(activePlots[i].plotIndex);
                }
                while (usedIndices.Contains(nextIndex)) nextIndex++;

                plot.plotIndex = nextIndex;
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

            // Priorizar coincidencia espacial exacta por coordenadas de grilla (R04)
            var data = savedPlots.Find(p => p != null && p.gridX == plot.gridPosition.x && p.gridY == plot.gridPosition.y);
            if (data == null)
            {
                data = savedPlots.Find(p => p != null && p.plotIndex == plot.plotIndex);
            }

            if (data != null && data.isPlanted && !string.IsNullOrEmpty(data.cropID))
            {
                CropSO crop = allCrops.Find(c => c != null && c.cropID == data.cropID);
                if (crop != null)
                {
                    plot.RestoreState(crop, data.plantTimestampSeconds, data.isFertilized);
                }
            }
        }
    }
}
