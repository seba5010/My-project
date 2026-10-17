using System;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.Utilities;

namespace VillaDelChef.Farming
{
    public enum PlotState
    {
        Empty,
        Growing,
        ReadyToHarvest
    }

    public class CropPlot : GridObject, IInteractable
    {
        public string InteractionPrompt => currentState == PlotState.ReadyToHarvest ? "Cosechar" : (currentState == PlotState.Empty ? "Sembrar" : "Cultivando");
        public bool CanInteract => true;
        public void Interact() => OnInteract();

        [Header("Plot Identification")]
        public int plotIndex = 0;

        [Header("Crop State")]
        public PlotState currentState = PlotState.Empty;
        public CropSO plantedCrop;
        public long plantTimestampSeconds = 0;
        public bool isFertilized = false;
        public float fertilizerMultiplier = 1.5f; // +50% aceleración de crecimiento con compost

        [Header("Visual Components")]
        public SpriteRenderer plantRenderer;
        public SpriteRenderer plotBaseRenderer;
        public GameObject readyVFX;

        private void Start()
        {
            EnsureVisualComponents();
            UpdateVisuals();
            if (FarmingManager.Instance != null)
            {
                FarmingManager.Instance.RegisterPlot(this);
            }
        }

        public void EnsureVisualComponents()
        {
            if (plotBaseRenderer == null)
            {
                plotBaseRenderer = GetComponent<SpriteRenderer>();
            }

            if (plantRenderer == null)
            {
                Transform plantChild = transform.Find("PlantVisual");
                if (plantChild != null)
                {
                    plantRenderer = plantChild.GetComponent<SpriteRenderer>();
                }
                else
                {
                    GameObject plantGO = new GameObject("PlantVisual");
                    plantGO.transform.SetParent(transform, false);
                    plantGO.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                    plantRenderer = plantGO.AddComponent<SpriteRenderer>();
                    plantRenderer.sortingOrder = (plotBaseRenderer != null ? plotBaseRenderer.sortingOrder : 10) + 1;
                }
            }
        }

        private void Update()
        {
            if (plantRenderer != null && plantRenderer.gameObject.activeInHierarchy && currentState != PlotState.Empty)
            {
                float t = Time.time + plotIndex * 0.7f;
                // Suave balanceo con la brisa del campo
                float swayAngle = Mathf.Sin(t * 2.2f) * 2.5f;
                plantRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, swayAngle);

                // Si está listo para cosechar, pulso alegre de respiración para llamar la atención
                if (currentState == PlotState.ReadyToHarvest)
                {
                    float harvestBreath = 1f + Mathf.Sin(t * 3.5f) * 0.06f;
                    plantRenderer.transform.localScale = new Vector3(harvestBreath, harvestBreath, 1f);
                }
                else
                {
                    plantRenderer.transform.localScale = Vector3.one;
                }
            }
        }

        public void TickGrowth(long currentNow)
        {
            if (currentState == PlotState.Growing && plantedCrop != null)
            {
                long elapsed = currentNow - plantTimestampSeconds;
                float effectiveGrowth = isFertilized ? (elapsed * fertilizerMultiplier) : elapsed;
                if (effectiveGrowth >= plantedCrop.totalGrowthTimeSeconds)
                {
                    currentState = PlotState.ReadyToHarvest;
                    UpdateVisuals();
                }
                else
                {
                    UpdateVisuals();
                }
            }
        }

        public bool ApplyFertilizer()
        {
            if (isFertilized)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.Show("Esta parcela ya tiene fertilizante orgánico aplicado", transform.position, Color.yellow);
                return false;
            }

            if (InventoryManager.Instance == null || InventoryManager.Instance.GetItemCount("ing_fertilizante_organico") <= 0)
            {
                VillaDelChef.UI.FloatingTextManager.Instance?.Show("No tienes fertilizante orgánico en el inventario", transform.position, Color.red);
                return false;
            }

            if (InventoryManager.Instance.RemoveItem("ing_fertilizante_organico", 1))
            {
                isFertilized = true;
                GameEvents.TriggerCropFertilized(this);
                if (SaveManager.Instance != null) SaveManager.Instance.MarkDirty();
                WorldObjectJuice.PlayTouchFeedback(transform, playSound: false, punchAmount: 0.10f);
                VillaDelChef.UI.FloatingTextManager.Instance?.Show("🌱 ¡Parcela Fertilizada con Compost! (+50% velocidad)", transform.position + Vector3.up * 0.5f, new Color(0.3f, 1f, 0.4f));
                UpdateVisuals();
                return true;
            }
            return false;
        }

        public void OnInteract()
        {
            switch (currentState)
            {
                case PlotState.Empty:
                    // Abrir menú modal para que el jugador elija qué cultivo sembrar
                    if (VillaDelChef.UI.CropSelectionUI.Instance != null)
                    {
                        VillaDelChef.UI.CropSelectionUI.Instance.OpenForPlot(this);
                    }
                    else if (FarmingManager.Instance != null)
                    {
                        CropSO cropToPlant = FarmingManager.Instance.GetSelectedOrAvailableCrop();
                        if (cropToPlant != null)
                        {
                            Plant(cropToPlant);
                        }
                    }
                    break;

                case PlotState.Growing:
                    if (!isFertilized && InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount("ing_fertilizante_organico") > 0)
                    {
                        ApplyFertilizer();
                    }
                    else
                    {
                        long elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - plantTimestampSeconds;
                        float effectiveElapsed = isFertilized ? (elapsed * fertilizerMultiplier) : elapsed;
                        long remaining = (long)Mathf.Max(0, (plantedCrop.totalGrowthTimeSeconds - effectiveElapsed) / (isFertilized ? fertilizerMultiplier : 1f));
                        string fertLabel = isFertilized ? " (🌱 Fertilizado)" : "";
                        Debug.Log($"[CropPlot] {plantedCrop.cropName} growing... ({remaining}s remaining){fertLabel}");
                        VillaDelChef.UI.FloatingTextManager.Instance?.Show($"{plantedCrop.cropName}: {remaining}s restantes{fertLabel}", transform.position + Vector3.up * 0.5f, Color.white);
                    }
                    break;

                case PlotState.ReadyToHarvest:
                    Harvest();
                    break;
            }
        }

        public bool Plant(CropSO crop)
        {
            if (currentState != PlotState.Empty || crop == null) return false;

            plantedCrop = crop;
            plantTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            currentState = PlotState.Growing;

            WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, punchAmount: 0.12f);
            UpdateVisuals();
            GameEvents.TriggerCropPlanted(this, crop);
            return true;
        }

        public void RestoreState(CropSO crop, long timestamp, bool fertilized = false)
        {
            plantedCrop = crop;
            plantTimestampSeconds = timestamp;
            isFertilized = fertilized;
            if (crop != null)
            {
                long elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp;
                float effectiveGrowth = isFertilized ? (elapsed * fertilizerMultiplier) : elapsed;
                currentState = (effectiveGrowth >= crop.totalGrowthTimeSeconds) ? PlotState.ReadyToHarvest : PlotState.Growing;
            }
            else
            {
                currentState = PlotState.Empty;
            }
            UpdateVisuals();
        }

        public void Harvest()
        {
            if (currentState != PlotState.ReadyToHarvest || plantedCrop == null) return;

            // F10: Guardar datos en variables locales y vaciar la parcela PRIMERO,
            // antes de que cualquier evento síncrono pueda capturar o persistir el estado.
            CropSO crop = plantedCrop;
            int amount = crop.harvestAmount;
            IngredientSO ingredient = crop.harvestIngredient;
            string cropId = crop.cropID;
            string cropName = crop.cropName;

            plantedCrop = null;
            plantTimestampSeconds = 0;
            isFertilized = false;
            currentState = PlotState.Empty;
            UpdateVisuals();
            WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, punchAmount: 0.18f);

            // Agregar ingredientes recolectados al inventario
            if (InventoryManager.Instance != null && ingredient != null)
            {
                InventoryManager.Instance.AddItem(ingredient.ingredientID, amount);
            }

            GameEvents.TriggerCropHarvested(this, crop, amount);
            GameEvents.TriggerQuestProgressMade(QuestType.HarvestCrops, cropId, amount);

            VillaDelChef.UI.FloatingTextManager.Instance?.ShowSuccess($"+{amount} {cropName}", transform.position + Vector3.up * 0.5f);
        }

        private void UpdateVisuals()
        {
            if (plantRenderer == null)
            {
                EnsureVisualComponents();
            }
            if (plantRenderer == null) return;

            if (currentState == PlotState.Empty || plantedCrop == null)
            {
                plantRenderer.sprite = null;
                if (readyVFX != null) readyVFX.SetActive(false);
                return;
            }

            long elapsed = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - plantTimestampSeconds;
            float effectiveElapsed = isFertilized ? (elapsed * fertilizerMultiplier) : elapsed;
            float progress = Mathf.Clamp01(effectiveElapsed / plantedCrop.totalGrowthTimeSeconds);

            if (progress >= 1f)
            {
                plantRenderer.sprite = plantedCrop.readyStageSprite;
                if (readyVFX != null) readyVFX.SetActive(true);
            }
            else if (progress >= 0.75f)
            {
                plantRenderer.sprite = plantedCrop.stage03Sprite != null ? plantedCrop.stage03Sprite : plantedCrop.readyStageSprite;
                if (readyVFX != null) readyVFX.SetActive(false);
            }
            else if (progress >= 0.5f)
            {
                plantRenderer.sprite = plantedCrop.stage02Sprite != null ? plantedCrop.stage02Sprite : plantedCrop.stage03Sprite;
                if (readyVFX != null) readyVFX.SetActive(false);
            }
            else if (progress >= 0.25f)
            {
                plantRenderer.sprite = plantedCrop.stage01Sprite != null ? plantedCrop.stage01Sprite : plantedCrop.seedStageSprite;
                if (readyVFX != null) readyVFX.SetActive(false);
            }
            else
            {
                plantRenderer.sprite = plantedCrop.seedStageSprite;
                if (readyVFX != null) readyVFX.SetActive(false);
            }
        }

        protected override void OnDestroy()
        {
            if (FarmingManager.Instance != null)
            {
                FarmingManager.Instance.UnregisterPlot(this);
            }
            base.OnDestroy();
        }
    }
}
