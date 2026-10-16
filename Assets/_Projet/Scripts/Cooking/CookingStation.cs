using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Utilities;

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

        [Header("Efectos Audiovisuales y Juice")]
        public GameObject fireGlowGO;
        public SpriteRenderer fireGlowRenderer;
        public AudioSource stationAudioSource;
        public AudioClip stationCookingAudio;
        private WorldObjectJuice juice;
        private float baseFlameAlpha = 0.88f;

        private DishInstance finishedDish;
        private GameObject cookingFoodVisualGO;

        public static System.Collections.Generic.List<CookingStation> allActiveStations = new System.Collections.Generic.List<CookingStation>();
        public static System.Collections.Generic.List<CookingStation> activeStations => allActiveStations;

        private void Awake()
        {
            juice = GetComponent<WorldObjectJuice>() ?? gameObject.AddComponent<WorldObjectJuice>();
            SetupStationAudio();
            SetupFireGlow();
        }

        private void SetupStationAudio()
        {
            if (stationAudioSource == null)
            {
                stationAudioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
                stationAudioSource.playOnAwake = false;
                stationAudioSource.loop = true;
                stationAudioSource.spatialBlend = 0f;
                stationAudioSource.volume = 0.35f;
            }

            if (stationCookingAudio == null)
            {
                bool isOven = (stationType == StationType.Horno || stationType == StationType.HornoIndustrial);
                string clipPath = isOven ? "SFX/oven_flame" : "SFX/cooking_sizzle";
                stationCookingAudio = Resources.Load<AudioClip>(clipPath);
#if UNITY_EDITOR
                if (stationCookingAudio == null)
                {
                    string diskPath = isOven ? "Assets/_Projet/Audio/SFX/oven_flame.wav" : "Assets/_Projet/Audio/SFX/cooking_sizzle.wav";
                    stationCookingAudio = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>(diskPath);
                }
#endif
            }
        }

        private void SetupFireGlow()
        {
            if (fireGlowGO == null)
            {
                Transform existing = transform.Find("Station_FireGlow");
                if (existing != null)
                {
                    fireGlowGO = existing.gameObject;
                    fireGlowRenderer = fireGlowGO.GetComponent<SpriteRenderer>();
                }
                else
                {
                    fireGlowGO = new GameObject("Station_FireGlow");
                    fireGlowGO.transform.SetParent(transform, false);

                    bool isOven = (stationType == StationType.Horno || stationType == StationType.HornoIndustrial);
                    bool isFryer = (stationType == StationType.Freidora);

                    if (isOven)
                    {
                        fireGlowGO.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                    }
                    else
                    {
                        fireGlowGO.transform.localPosition = new Vector3(0f, 0.16f, 0f);
                    }

                    fireGlowRenderer = fireGlowGO.AddComponent<SpriteRenderer>();
                    var baseSr = GetComponentInChildren<SpriteRenderer>();
                    int baseOrder = (baseSr != null) ? baseSr.sortingOrder : 2;
                    fireGlowRenderer.sortingOrder = baseOrder + 2;

                    string spriteName = isFryer ? "fx_station_glow" : (isOven ? "fx_oven_fire" : "fx_oven_fire");
                    Sprite glowSprite = Resources.Load<Sprite>($"Furniture/Kitchen/Stations/{spriteName}");
#if UNITY_EDITOR
                    if (glowSprite == null)
                    {
                        glowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Furniture/Kitchen/Stations/{spriteName}.png")
                                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/fx_station_glow.png");
                    }
#endif
                    if (glowSprite != null)
                    {
                        fireGlowRenderer.sprite = glowSprite;
                    }

                    if (isOven)
                    {
                        fireGlowRenderer.color = new Color(1f, 0.65f, 0.18f, baseFlameAlpha);
                    }
                    else if (isFryer)
                    {
                        fireGlowRenderer.color = new Color(1f, 0.85f, 0.25f, baseFlameAlpha);
                    }
                    else
                    {
                        fireGlowRenderer.color = new Color(1f, 0.52f, 0.12f, baseFlameAlpha);
                    }
                }
            }

            if (fireGlowGO != null)
            {
                fireGlowGO.SetActive(false);
            }
        }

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
            if (stationAudioSource != null && stationAudioSource.isPlaying)
            {
                stationAudioSource.Stop();
            }
            if (juice != null)
            {
                juice.SetVibration(false);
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

            // Distinguir un subsistema ausente de un mundo cargado realmente vacío:
            // Si no hay estaciones activas en memoria, verificar si la escena del restaurante está cargada.
            // Si estamos en 00_Boot o 01_MainMenu, NO sobreescribir ni vaciar el snapshot guardado.
            UnityEngine.SceneManagement.Scene activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (allActiveStations.Count == 0 && (activeScene.name != "02_Restaurant" && activeScene.name != "Restaurant"))
            {
                return;
            }

            data.activeCookingStations.Clear();

            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            var candidateStations = new System.Collections.Generic.List<CookingStation>(allActiveStations);
            if (VillaDelChef.Building.BuildManager.Instance != null && VillaDelChef.Building.BuildManager.Instance.MovingObject is CookingStation movingStation)
            {
                if (!candidateStations.Contains(movingStation))
                {
                    candidateStations.Add(movingStation);
                }
            }

            for (int i = 0; i < candidateStations.Count; i++)
            {
                var s = candidateStations[i];
                if (s != null && s.currentState != StationState.Idle && s.currentRecipe != null)
                {
                    long elapsedSec = (long)Mathf.Floor(s.currentCookTimer);
                    long remainingSec = (long)Mathf.Ceil(Mathf.Max(0f, s.totalCookTime - s.currentCookTimer));

                    data.activeCookingStations.Add(new Save.CookingStationSaveEntry
                    {
                        stationID = $"cooking_station_{s.gridPosition.x}_{s.gridPosition.y}",
                        gridX = s.gridPosition.x,
                        gridY = s.gridPosition.y,
                        currentRecipeID = s.currentRecipe.recipeID,
                        currentTimer = s.currentCookTimer,
                        totalTimer = s.totalCookTime,
                        isCooking = (s.currentState == StationState.Cooking),
                        isReadyToCollect = (s.currentState == StationState.DishReady),
                        startTimestampSeconds = now - elapsedSec,
                        finishTimestampSeconds = now + remainingSec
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
                    totalCookTime = recipe.cookTimeSeconds > 0 ? recipe.cookTimeSeconds : entry.totalTimer;

                    long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    bool isFinished = entry.isReadyToCollect;
                    float effectiveTimer = entry.currentTimer;

                    // A12: Evaluación temporal por timestamp UTC absoluto para inmunidad a recargas desde menú
                    if (entry.finishTimestampSeconds > 0)
                    {
                        if (now >= entry.finishTimestampSeconds)
                        {
                            isFinished = true;
                            effectiveTimer = totalCookTime;
                        }
                        else
                        {
                            float remaining = entry.finishTimestampSeconds - now;
                            effectiveTimer = Mathf.Clamp(totalCookTime - remaining, 0f, totalCookTime);
                        }
                    }
                    else
                    {
                        long offlineSec = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.OfflineSecondsElapsed : 0;
                        effectiveTimer = entry.currentTimer + (entry.isCooking ? offlineSec : 0);
                        if (effectiveTimer >= totalCookTime) isFinished = true;
                    }

                    if (isFinished)
                    {
                        currentCookTimer = totalCookTime;
                        RestoreReadyDish(recipe);
                    }
                    else
                    {
                        currentCookTimer = Mathf.Clamp(effectiveTimer, 0f, totalCookTime);
                        currentState = StationState.Cooking;
                        if (cookingFX != null) cookingFX.SetActive(true);
                        if (fireGlowGO != null) fireGlowGO.SetActive(true);
                        if (stationAudioSource != null && stationCookingAudio != null)
                        {
                            stationAudioSource.clip = stationCookingAudio;
                            stationAudioSource.Play();
                        }
                        if (juice != null) juice.SetVibration(true, 0.012f, 16f);
                        SpawnCookingPhaseVisual(recipe);
                    }
                }
            }
        }

        private void RestoreReadyDish(RecipeSO recipe)
        {
            currentState = StationState.DishReady;
            if (cookingFX != null) cookingFX.SetActive(false);
            if (fireGlowGO != null) fireGlowGO.SetActive(false);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(true);

            if (stationAudioSource != null && stationAudioSource.isPlaying)
            {
                stationAudioSource.Stop();
            }
            if (juice != null)
            {
                juice.SetVibration(false);
            }

            if (cookingFoodVisualGO != null)
            {
                Destroy(cookingFoodVisualGO);
                cookingFoodVisualGO = null;
            }

            if (finishedDish == null)
            {
                GameObject dishGO = new GameObject($"Dish_{recipe.recipeName}");
                dishGO.transform.position = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0f, 0.3f, 0f);
                finishedDish = dishGO.AddComponent<DishInstance>();
                finishedDish.Setup(recipe);
            }
        }

        private void SpawnCookingPhaseVisual(RecipeSO recipe)
        {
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
        }

        private void Update()
        {
            if (currentState == StationState.Cooking)
            {
                // Parpadeo orgánico sutil de fuego o hervor de cocción
                if (fireGlowGO != null && fireGlowGO.activeSelf && fireGlowRenderer != null)
                {
                    float flicker = (Mathf.PerlinNoise(Time.time * 14f, 0f) - 0.5f) * 0.22f
                                  + Mathf.Sin(Time.time * 26f) * 0.05f;
                    Color c = fireGlowRenderer.color;
                    c.a = Mathf.Clamp01(baseFlameAlpha + flicker);
                    fireGlowRenderer.color = c;
                }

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
            if (juice != null)
            {
                juice.Punch(0.08f, 0.20f);
            }

            switch (currentState)
            {
                case StationState.Idle:
                    // Open recipe book filtered to this station
                    CookStationUI.Instance?.OpenForStation(this);
                    break;

                case StationState.Cooking:
                    int remaining = Mathf.CeilToInt(Mathf.Max(0f, totalCookTime - currentCookTimer));
                    string dishName = currentRecipe != null ? currentRecipe.recipeName : "Plato";
                    Debug.Log($"[CookingStation] Cooking in progress... ({remaining}s remaining)");
                    FloatingTextManager.Instance?.Show($"🍳 Cocinando {dishName} ({remaining}s)", transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.2f));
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
                FloatingTextManager.Instance?.ShowWarning("Faltan ingredientes", transform.position + Vector3.up * 1.0f);
                return false;
            }

            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.ConsumeIngredients(recipe.requiredIngredients);
            }

            currentRecipe = recipe;
            totalCookTime = recipe.cookTimeSeconds;

            // Bonificación de Maestría Culinaria ★★☆☆☆ (Conocedor): -5% tiempo de cocción
            if (RecipeMasteryManager.Instance != null && RecipeMasteryManager.Instance.GetStars(recipe.recipeID) >= 2)
            {
                totalCookTime = Mathf.Max(1f, totalCookTime * RecipeMasteryManager.Instance.GetCookTimeMultiplier(recipe.recipeID));
            }

            currentCookTimer = 0f;
            currentState = StationState.Cooking;

            if (cookingFX != null) cookingFX.SetActive(true);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            if (fireGlowGO != null) fireGlowGO.SetActive(true);

            if (stationAudioSource != null && stationCookingAudio != null)
            {
                stationAudioSource.clip = stationCookingAudio;
                stationAudioSource.pitch = Random.Range(0.96f, 1.04f);
                stationAudioSource.Play();
            }

            if (juice != null)
            {
                juice.Punch(0.10f, 0.25f);
                juice.SetVibration(true, 0.012f, 16f);
            }

            SpawnCookingPhaseVisual(recipe);

            GameEvents.TriggerCookingStarted(this, recipe);
            return true;
        }

        private void OnCookingFinished()
        {
            currentState = StationState.DishReady;
            if (cookingFX != null) cookingFX.SetActive(false);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(true);
            if (fireGlowGO != null) fireGlowGO.SetActive(false);

            if (stationAudioSource != null && stationAudioSource.isPlaying)
            {
                stationAudioSource.Stop();
            }

            if (juice != null)
            {
                juice.SetVibration(false);
                juice.Punch(0.14f, 0.35f);
            }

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

            AudioManager.Instance?.PlayDishReady();

            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, currentRecipe.recipeID, 1);
            FloatingTextManager.Instance?.ShowSuccess($"✨ ¡{currentRecipe.recipeName} Listo!", transform.position + Vector3.up * 1.2f);
            Debug.Log($"[CookingStation] {currentRecipe.recipeName} is ready!");
        }

        public void CollectFinishedDish()
        {
            if (currentState != StationState.DishReady || finishedDish == null) return;

            if (juice != null)
            {
                juice.Punch(0.08f, 0.22f);
            }

            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace())
            {
                string finishedName = currentRecipe != null ? currentRecipe.recipeName : "Plato";
                RecipeSO collectedRecipe = currentRecipe;

                // Entrega del plato principal al mostrador
                DeliveryCounter.Instance.AddDish(finishedDish);
                finishedDish = null;

                // Bonificación de Maestría Culinaria ★★★☆☆ (Experimentado): Porción adicional si hay capacidad en el mostrador
                if (collectedRecipe != null && RecipeMasteryManager.Instance != null && RecipeMasteryManager.Instance.HasBonusPortion(collectedRecipe.recipeID))
                {
                    if (DeliveryCounter.Instance.HasSpace())
                    {
                        GameObject bonusDishGO = new GameObject($"Dish_{collectedRecipe.recipeName}_Bonus");
                        bonusDishGO.transform.position = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0f, 0.3f, 0f);
                        DishInstance bonusDish = bonusDishGO.AddComponent<DishInstance>();
                        bonusDish.Setup(collectedRecipe);
                        DeliveryCounter.Instance.AddDish(bonusDish);
                        FloatingTextManager.Instance?.ShowSuccess("⭐ ¡Porción Extra de Maestría!", transform.position + Vector3.up * 1.5f);
                    }
                    else
                    {
                        FloatingTextManager.Instance?.ShowWarning("⚠️ Mostrador sin espacio para porción extra de maestría", transform.position + Vector3.up * 1.5f);
                    }
                }

                currentState = StationState.Idle;
                currentRecipe = null;
                if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
                FloatingTextManager.Instance?.ShowSuccess($"✨ {finishedName} al mostrador", transform.position + Vector3.up * 1.0f);
                Debug.Log("[CookingStation] Dish sent to Delivery Counter!");
            }
            else
            {
                FloatingTextManager.Instance?.ShowWarning("⚠️ Mostrador de entrega lleno", transform.position + Vector3.up * 1.0f);
                Debug.Log("[CookingStation] Delivery counter is full! Wait for helper to serve dishes.");
            }
        }
    }
}
