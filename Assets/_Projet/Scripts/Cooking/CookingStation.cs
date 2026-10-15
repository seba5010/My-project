using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Cooking
{
    public enum StationState
    {
        Idle,
        Cooking,
        DishReady
    }

    public class CookingStation : GridObject, IInteractable
    {
        public string InteractionPrompt => currentState == StationState.DishReady ? "Recoger Plato" : "Cocinar";
        public bool CanInteract => true;
        public void Interact() => OnInteract();

        [Header("Station Configuration")]
        public StationType stationType = StationType.Cocina;
        public StationSO stationData;

        [Header("Runtime State")]
        public StationState currentState = StationState.Idle;
        public RecipeSO currentRecipe;
        public float currentCookTimer = 0f;
        public float totalCookTime = 0f;

        [Header("Visual Indicators")]
        public Transform dishSpawnPoint;
        public GameObject cookingFX;
        public SpriteRenderer readyIndicator;

        private DishInstance finishedDish;
        private GameObject cookingFoodVisualGO;

        public static System.Collections.Generic.List<CookingStation> allActiveStations = new System.Collections.Generic.List<CookingStation>();

        private void OnEnable()
        {
            if (!allActiveStations.Contains(this))
            {
                allActiveStations.Add(this);
            }
        }

        private void OnDisable()
        {
            allActiveStations.Remove(this);
            if (cookingFoodVisualGO != null)
            {
                Destroy(cookingFoodVisualGO);
                cookingFoodVisualGO = null;
            }
        }

        private void Start()
        {
            if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null)
            {
                RestoreStationState(Save.SaveManager.Instance.CurrentSave);
            }
        }

        public static void PopulateAllStationsSaveData(Save.SaveData data)
        {
            if (data == null) return;
            if (data.activeCookingStations == null)
            {
                data.activeCookingStations = new System.Collections.Generic.List<Save.CookingStationSaveEntry>();
            }
            data.activeCookingStations.Clear();

            for (int i = 0; i < allActiveStations.Count; i++)
            {
                var s = allActiveStations[i];
                if (s != null && s.currentState != StationState.Idle && s.currentRecipe != null)
                {
                    data.activeCookingStations.Add(new Save.CookingStationSaveEntry
                    {
                        stationID = $"cooking_station_{s.gridPosition.x}_{s.gridPosition.y}",
                        gridX = s.gridPosition.x,
                        gridY = s.gridPosition.y,
                        currentRecipeID = s.currentRecipe.recipeID,
                        currentTimer = s.currentCookTimer,
                        totalTimer = s.totalCookTime,
                        isCooking = (s.currentState == StationState.Cooking),
                        isReadyToCollect = (s.currentState == StationState.DishReady)
                    });
                }
            }
        }

        public void RestoreStationState(Save.SaveData data)
        {
            if (data == null || data.activeCookingStations == null) return;
            var entry = data.activeCookingStations.Find(e => e != null && e.gridX == gridPosition.x && e.gridY == gridPosition.y);
            if (entry != null && !string.IsNullOrEmpty(entry.currentRecipeID))
            {
                RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{entry.currentRecipeID}");
                if (recipe != null)
                {
                    currentRecipe = recipe;
                    totalCookTime = recipe.cookTimeSeconds;
                    if (entry.isReadyToCollect || entry.currentTimer >= totalCookTime)
                    {
                        currentCookTimer = totalCookTime;
                        OnCookingFinished();
                    }
                    else
                    {
                        currentCookTimer = Mathf.Clamp(entry.currentTimer, 0f, totalCookTime);
                        currentState = StationState.Cooking;
                        if (cookingFX != null) cookingFX.SetActive(true);
                    }
                }
            }
        }

        private void Update()
        {
            if (currentState == StationState.Cooking)
            {
                float speedMult = VillaDelChef.Managers.FrenzyManager.CookingSpeedMultiplier;
                currentCookTimer += Time.deltaTime * speedMult;
                if (currentCookTimer >= totalCookTime)
                {
                    OnCookingFinished();
                }
            }
        }

        public void OnInteract()
        {
            switch (currentState)
            {
                case StationState.Idle:
                    // Open recipe book filtered to this station
                    CookStationUI.Instance?.OpenForStation(this);
                    break;

                case StationState.Cooking:
                    Debug.Log($"[CookingStation] Cooking in progress... ({Mathf.RoundToInt(totalCookTime - currentCookTimer)}s remaining)");
                    break;

                case StationState.DishReady:
                    CollectFinishedDish();
                    break;
            }
        }

        public override void ApplyRotationVisuals(int rotation)
        {
            this.rotationDegrees = rotation;
            SpriteRenderer sr = GetComponentInChildren<SpriteRenderer>();

            if (stationData != null)
            {
                bool flipX;
                Sprite dirSprite = stationData.GetDirectionalSprite(rotation, out flipX);
                if (dirSprite != null && sr != null)
                {
                    sr.sprite = dirSprite;
                    sr.flipX = flipX;
                    transform.rotation = Quaternion.identity;
                    return;
                }
            }

            base.ApplyRotationVisuals(rotation);
        }

        public bool StartCooking(RecipeSO recipe)
        {
            if (currentState != StationState.Idle || recipe == null) return false;

            // Verify and consume ingredients
            if (InventoryManager.Instance != null && !InventoryManager.Instance.HasIngredients(recipe.requiredIngredients))
            {
                Debug.Log("[CookingStation] Missing ingredients in inventory!");
                return false;
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.ConsumeIngredients(recipe.requiredIngredients);
            }

            currentRecipe = recipe;
            totalCookTime = recipe.cookTimeSeconds;
            currentCookTimer = 0f;
            currentState = StationState.Cooking;

            if (cookingFX != null) cookingFX.SetActive(true);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);

            // Spawn active cooking phase food visual with sizzling motion
            if (cookingFoodVisualGO != null) Destroy(cookingFoodVisualGO);
            cookingFoodVisualGO = new GameObject($"Cooking_{recipe.recipeName}");
            Vector3 spawnPos = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0f, 0.25f, 0f);
            cookingFoodVisualGO.transform.position = spawnPos;
            var prepSr = cookingFoodVisualGO.AddComponent<SpriteRenderer>();
            prepSr.sprite = recipe.cookingPhaseSprite != null ? recipe.cookingPhaseSprite : (recipe.icon != null ? recipe.icon : recipe.finishedDishSprite);
            prepSr.sortingOrder = 9;
            var prepAnim = cookingFoodVisualGO.AddComponent<FoodMotionAnimator>();
            prepAnim.SetBaseTransform(spawnPos, Vector3.one);
            prepAnim.SetState(FoodMotionState.Cooking);
            prepAnim.SetupSteam(true);

            GameEvents.TriggerCookingStarted(this, recipe);
            return true;
        }

        private void OnCookingFinished()
        {
            currentState = StationState.DishReady;
            if (cookingFX != null) cookingFX.SetActive(false);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(true);

            // Clean up cooking phase visual
            if (cookingFoodVisualGO != null)
            {
                Destroy(cookingFoodVisualGO);
                cookingFoodVisualGO = null;
            }

            // Instantiate finished dish visual on station with juicy spawn bounce
            GameObject dishGO = new GameObject($"Dish_{currentRecipe.recipeName}");
            dishGO.transform.position = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0f, 0.3f, 0f);
            finishedDish = dishGO.AddComponent<DishInstance>();
            finishedDish.Setup(currentRecipe);

            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, currentRecipe.recipeID, 1);
            Debug.Log($"[CookingStation] {currentRecipe.recipeName} is ready!");
        }

        public void CollectFinishedDish()
        {
            if (currentState != StationState.DishReady || finishedDish == null) return;

            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace())
            {
                DeliveryCounter.Instance.AddDish(finishedDish);
                finishedDish = null;
                currentState = StationState.Idle;
                currentRecipe = null;
                if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
                Debug.Log("[CookingStation] Dish sent to Delivery Counter!");
            }
            else
            {
                Debug.Log("[CookingStation] Delivery counter is full! Wait for helper to serve dishes.");
            }
        }
    }
}
