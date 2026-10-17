using System.Collections.Generic;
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
    // Compatible con valores serializados 0..2
    public enum StationState
    {
        Idle = 0,
        Cooking = 1,
        DishReady = 2,
        Preparing = 3,
        Burnt = 4,
        Cleaning = 5
    }

    public class CookingStation : GridObject, IInteractable
    {
        public string InteractionPrompt => currentState == StationState.DishReady ? "Retirar al mesón" :
            currentState == StationState.Burnt ? "Limpiar estación" : "Cocinar";
        public bool CanInteract => true;
        public void Interact() => OnInteract();

        [Header("Station Configuration")]
        public StationType stationType = StationType.Cocina;
        public StationSO stationData;

        [Header("Runtime State")]
        public StationState currentState = StationState.Idle;
        public RecipeSO currentRecipe;
        public float currentCookTimer;
        public float totalCookTime;
        public float readyElapsed;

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

        public KitchenActor TaskOwner { get; private set; }
        public int PreparationStep { get; private set; }
        public bool IsPreparingAtStation { get; private set; }
        public int PreparationStepCount => (currentRecipe != null && currentRecipe.requiredIngredients != null
            ? currentRecipe.requiredIngredients.Count : 0) + 1;
        public float GraceSeconds => savedGraceSeconds > 0 ? savedGraceSeconds : CookingRules.GracePeriod(totalCookTime, currentRecipe != null ? currentRecipe.collectionGraceSeconds : 0f);

        public static List<CookingStation> allActiveStations = new List<CookingStation>();
        public static List<CookingStation> activeStations => allActiveStations;

        private DishInstance finishedDish;
        private GameObject cookingFoodVisualGO;
        private float nextPrepTime;
        private float savedGraceSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => allActiveStations.Clear();

        private void Awake()
        {
            juice = GetComponent<WorldObjectJuice>();
            if (juice == null) juice = gameObject.AddComponent<WorldObjectJuice>();
            SetupStationAudio();
            SetupFireGlow();
        }

        private void SetupStationAudio()
        {
            if (stationAudioSource == null)
            {
                stationAudioSource = GetComponent<AudioSource>();
                if (stationAudioSource == null) stationAudioSource = gameObject.AddComponent<AudioSource>();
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

                    if (isOven) fireGlowGO.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                    else fireGlowGO.transform.localPosition = new Vector3(0f, 0.16f, 0f);

                    fireGlowRenderer = fireGlowGO.AddComponent<SpriteRenderer>();
                    var baseSr = GetComponentInChildren<SpriteRenderer>();
                    int baseOrder = (baseSr != null) ? baseSr.sortingOrder : 2;
                    fireGlowRenderer.sortingOrder = baseOrder + 2;

                    string spriteName = isFryer ? "fx_station_glow" : "fx_oven_fire";
                    Sprite glowSprite = Resources.Load<Sprite>($"Furniture/Kitchen/Stations/{spriteName}");
#if UNITY_EDITOR
                    if (glowSprite == null)
                    {
                        glowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Furniture/Kitchen/Stations/{spriteName}.png")
                                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/fx_station_glow.png");
                    }
#endif
                    if (glowSprite != null) fireGlowRenderer.sprite = glowSprite;

                    if (isOven) fireGlowRenderer.color = new Color(1f, 0.65f, 0.18f, baseFlameAlpha);
                    else if (isFryer) fireGlowRenderer.color = new Color(1f, 0.85f, 0.25f, baseFlameAlpha);
                    else fireGlowRenderer.color = new Color(1f, 0.52f, 0.12f, baseFlameAlpha);
                }
            }

            if (fireGlowGO != null) fireGlowGO.SetActive(false);
        }

        private void OnEnable()
        {
            if (!allActiveStations.Contains(this)) allActiveStations.Add(this);
            if (GetComponent<KitchenStationView>() == null) gameObject.AddComponent<KitchenStationView>();
        }

        private void OnDisable()
        {
            TaskOwner?.CancelTask();
            allActiveStations.Remove(this);
            if (fireGlowGO != null) fireGlowGO.SetActive(false);
            if (stationAudioSource != null && stationAudioSource.isPlaying) stationAudioSource.Stop();
        }

        private void Start()
        {
            if (Save.SaveManager.Instance != null) RestoreStationState(Save.SaveManager.Instance.CurrentSave);
        }

        private void Changed() => Save.SaveManager.Instance?.MarkDirty();

        private void ClearFoodVisual()
        {
            if (cookingFoodVisualGO != null) Destroy(cookingFoodVisualGO);
            cookingFoodVisualGO = null;
        }

        private void Update()
        {
            if (currentState == StationState.Cooking)
            {
                currentCookTimer += Time.deltaTime * FrenzyManager.CookingSpeedMultiplier;
                UpdateFireAndAudioEffects(true);

                if (currentCookTimer >= totalCookTime)
                {
                    readyElapsed = Mathf.Max(0f, currentCookTimer - totalCookTime);
                    OnCookingFinished();
                }
            }
            else
            {
                UpdateFireAndAudioEffects(false);
                if (currentState == StationState.DishReady)
                {
                    readyElapsed += Time.deltaTime;
                    if (currentRecipe != null && currentRecipe.canSpoilOnStation && readyElapsed >= GraceSeconds)
                    {
                        BurnDish();
                    }
                }
            }
        }

        private void UpdateFireAndAudioEffects(bool isActive)
        {
            if (fireGlowGO != null)
            {
                if (fireGlowGO.activeSelf != isActive) fireGlowGO.SetActive(isActive);
                if (isActive && fireGlowRenderer != null)
                {
                    float flicker = Mathf.PingPong(Time.time * 6.5f, 0.22f);
                    Color c = fireGlowRenderer.color;
                    c.a = Mathf.Clamp01(baseFlameAlpha - flicker);
                    fireGlowRenderer.color = c;
                }
            }

            if (stationAudioSource != null && stationCookingAudio != null)
            {
                if (isActive && !stationAudioSource.isPlaying)
                {
                    stationAudioSource.clip = stationCookingAudio;
                    stationAudioSource.Play();
                }
                else if (!isActive && stationAudioSource.isPlaying)
                {
                    stationAudioSource.Stop();
                }
            }
        }

        public void AdvanceSuspendedTime(float seconds)
        {
            if (seconds <= 0) return;
            if (currentState == StationState.Cooking)
            {
                currentCookTimer += seconds;
                if (currentCookTimer >= totalCookTime)
                {
                    readyElapsed = currentCookTimer - totalCookTime;
                    OnCookingFinished();
                }
            }
            else if (currentState == StationState.DishReady)
            {
                readyElapsed += seconds;
            }

            if (currentState == StationState.DishReady && currentRecipe != null && currentRecipe.canSpoilOnStation && readyElapsed >= GraceSeconds)
            {
                BurnDish();
            }
            Changed();
        }

        public void OnInteract()
        {
            if (currentState == StationState.Idle)
            {
                CookStationUI.Instance?.OpenForStation(this);
            }
            else if (currentState == StationState.DishReady)
            {
                CollectFinishedDish();
            }
            else if (currentState == StationState.Burnt)
            {
                KitchenActor.DefaultActor?.RequestClean(this);
            }
            else if (currentState == StationState.Cooking)
            {
                FloatingTextManager.Instance?.Show($"{currentRecipe?.recipeName}: {Mathf.CeilToInt(totalCookTime - currentCookTimer)} s", transform.position + Vector3.up, Color.yellow);
            }
        }

        public override void ApplyRotationVisuals(int rotation)
        {
            rotationDegrees = rotation;
            var sr = GetComponentInChildren<SpriteRenderer>();
            if (stationData != null)
            {
                Sprite sprite = stationData.GetDirectionalSprite(rotation, out bool flip);
                if (sprite != null && sr != null)
                {
                    sr.sprite = sprite;
                    sr.flipX = flip;
                    transform.rotation = Quaternion.identity;
                    return;
                }
            }
            base.ApplyRotationVisuals(rotation);
        }

        public bool CanCook(RecipeSO recipe, out string reason)
        {
            reason = "";
            if (recipe == null || currentState != StationState.Idle) reason = "Estación ocupada";
            else if (recipe.requiredStation != stationType) reason = "Esta receta necesita otra estación";
            else if (RecipeManager.Instance == null || !RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)) reason = "Receta bloqueada";
            else if (InventoryManager.Instance == null || !InventoryManager.Instance.HasIngredients(recipe.requiredIngredients)) reason = "Faltan ingredientes";
            return reason.Length == 0;
        }

        public bool StartCooking(RecipeSO recipe)
        {
            var actor = KitchenActor.DefaultActor;
            if (actor != null) return actor.RequestCook(this, recipe);
            FloatingTextManager.Instance?.ShowWarning("Selecciona un chef o ayudante disponible", transform.position + Vector3.up);
            return false;
        }

        public bool ReservePreparation(KitchenActor actor, RecipeSO recipe)
        {
            if (actor == null || !CanCook(recipe, out _)) return false;
            currentRecipe = recipe;
            TaskOwner = actor;
            PreparationStep = 0;
            IsPreparingAtStation = false;
            currentState = StationState.Preparing;
            Changed();
            return true;
        }

        public void ArriveForPreparation(KitchenActor actor)
        {
            if (TaskOwner == actor && currentState == StationState.Preparing) IsPreparingAtStation = true;
        }

        public void AdvancePreparation(int step)
        {
            if (!IsPreparingAtStation || currentState != StationState.Preparing || step != PreparationStep || Time.time < nextPrepTime) return;
            PreparationStep++;
            nextPrepTime = Time.time + 0.4f;
            juice?.PlayPunch(0.08f);
        }

        public bool CommitCooking(KitchenActor actor)
        {
            if (actor != TaskOwner || currentState != StationState.Preparing || PreparationStep < PreparationStepCount) return false;
            if (currentRecipe == null || currentRecipe.requiredStation != stationType || RecipeManager.Instance == null ||
                !RecipeManager.Instance.IsRecipeUnlocked(currentRecipe.recipeID) || InventoryManager.Instance == null ||
                !InventoryManager.Instance.ConsumeIngredients(currentRecipe.requiredIngredients)) return false;

            totalCookTime = CookingRules.EffectiveCookTime(currentRecipe.cookTimeSeconds, RecipeManager.Instance.GetMasteryStars(currentRecipe.recipeID));
            currentCookTimer = 0f;
            readyElapsed = 0f;
            savedGraceSeconds = CookingRules.GracePeriod(totalCookTime, currentRecipe.collectionGraceSeconds);
            currentState = StationState.Cooking;
            TaskOwner = null;
            IsPreparingAtStation = false;

            if (cookingFX != null) cookingFX.SetActive(true);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            SpawnCookingPhaseVisual(currentRecipe);
            Changed();
            GameEvents.TriggerCookingStarted(this, currentRecipe);
            return true;
        }

        public bool ReservePickup(KitchenActor actor)
        {
            if (actor == null || TaskOwner != null || currentState != StationState.DishReady || finishedDish == null) return false;
            TaskOwner = actor;
            return true;
        }

        public DishInstance TakeFinishedDish(KitchenActor actor)
        {
            if (TaskOwner != actor || currentState != StationState.DishReady || finishedDish == null) return null;
            var dish = finishedDish;
            finishedDish = null;
            dish.transform.SetParent(null, true);
            ResetStation();
            return dish;
        }

        public bool ReserveCleaning(KitchenActor actor)
        {
            if (actor == null || TaskOwner != null || currentState != StationState.Burnt) return false;
            TaskOwner = actor;
            currentState = StationState.Cleaning;
            Changed();
            return true;
        }

        public bool FinishCleaning(KitchenActor actor)
        {
            if (TaskOwner != actor || currentState != StationState.Cleaning) return false;
            if (finishedDish != null) Destroy(finishedDish.gameObject);
            finishedDish = null;
            ResetStation();
            return true;
        }

        public void ReleaseTask(KitchenActor actor)
        {
            if (TaskOwner != actor) return;
            TaskOwner = null;
            IsPreparingAtStation = false;
            if (currentState == StationState.Preparing) ResetStation();
            else if (currentState == StationState.Cleaning) { currentState = StationState.Burnt; Changed(); }
        }

        private void ResetStation()
        {
            currentState = StationState.Idle;
            currentRecipe = null;
            TaskOwner = null;
            IsPreparingAtStation = false;
            PreparationStep = 0;
            currentCookTimer = 0;
            readyElapsed = 0;
            savedGraceSeconds = 0;
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            if (cookingFX != null) cookingFX.SetActive(false);
            ClearFoodVisual();
            UpdateFireAndAudioEffects(false);
            Changed();
        }

        public void CollectFinishedDish()
        {
            if (KitchenActor.DefaultActor == null) return;
            if (!KitchenActor.DefaultActor.RequestCollect(this))
                FloatingTextManager.Instance?.ShowWarning("Chef ocupado, sin ruta o mesón lleno", transform.position + Vector3.up);
        }

        private void OnCookingFinished()
        {
            currentCookTimer = totalCookTime;
            RestoreReadyDish(currentRecipe);
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, currentRecipe.recipeID, 1);
            FloatingTextManager.Instance?.ShowSuccess($"¡{currentRecipe.recipeName} listo! Retíralo al mesón", transform.position + Vector3.up);
            Changed();
        }

        private void RestoreReadyDish(RecipeSO recipe)
        {
            currentState = StationState.DishReady;
            ClearFoodVisual();
            if (cookingFX != null) cookingFX.SetActive(false);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(true);
            UpdateFireAndAudioEffects(false);

            if (finishedDish == null)
            {
                var go = new GameObject($"Dish_{recipe.recipeName}");
                go.transform.SetParent(transform, true);
                go.transform.position = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0, 0.3f, 0);
                finishedDish = go.AddComponent<DishInstance>();
                finishedDish.Setup(recipe);
            }
        }

        private void BurnDish()
        {
            currentState = StationState.Burnt;
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            if (finishedDish != null)
            {
                finishedDish.isCooked = false;
                if (finishedDish.dishRenderer != null) finishedDish.dishRenderer.color = new Color(0.22f, 0.16f, 0.12f);
                finishedDish.motionAnimator?.SetupSteam(false);
            }
            Changed();
        }

        private void SpawnCookingPhaseVisual(RecipeSO recipe)
        {
            ClearFoodVisual();
            cookingFoodVisualGO = new GameObject($"Cooking_{recipe.recipeName}");
            cookingFoodVisualGO.transform.SetParent(transform, true);
            Vector3 pos = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0, 0.25f, 0);
            cookingFoodVisualGO.transform.position = pos;
            var sr = cookingFoodVisualGO.AddComponent<SpriteRenderer>();
            sr.sprite = recipe.cookingPhaseSprite != null ? recipe.cookingPhaseSprite : recipe.icon;
            sr.sortingOrder = 9;
            var motion = cookingFoodVisualGO.AddComponent<FoodMotionAnimator>();
            motion.SetBaseTransform(cookingFoodVisualGO.transform.localPosition, Vector3.one);
            motion.SetState(FoodMotionState.Cooking);
            motion.SetupSteam(true);
        }

        public static void PopulateAllStationsSaveData(Save.SaveData data)
        {
            if (data == null) return;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (allActiveStations.Count == 0 && scene != "02_Restaurant" && scene != "Restaurant") return;
            if (data.activeCookingStations == null) data.activeCookingStations = new List<Save.CookingStationSaveEntry>();
            data.activeCookingStations.Clear();
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var s in allActiveStations)
            {
                if (s == null || s.currentRecipe == null || s.currentState == StationState.Idle || s.currentState == StationState.Preparing) continue;
                data.activeCookingStations.Add(new Save.CookingStationSaveEntry
                {
                    stationID = $"cooking_station_{s.gridPosition.x}_{s.gridPosition.y}",
                    gridX = s.gridPosition.x,
                    gridY = s.gridPosition.y,
                    currentRecipeID = s.currentRecipe.recipeID,
                    currentTimer = s.currentCookTimer,
                    totalTimer = s.totalCookTime,
                    isCooking = s.currentState == StationState.Cooking,
                    isReadyToCollect = s.currentState == StationState.DishReady,
                    isBurnt = s.currentState == StationState.Burnt || s.currentState == StationState.Cleaning,
                    readyElapsed = s.readyElapsed,
                    collectionGraceSeconds = s.GraceSeconds,
                    startTimestampSeconds = now - (long)s.currentCookTimer,
                    finishTimestampSeconds = now + (long)Mathf.Ceil(Mathf.Max(0, s.totalCookTime - s.currentCookTimer))
                });
            }
        }

        public void RestoreStationState(Save.SaveData data)
        {
            if (data?.activeCookingStations == null || currentState != StationState.Idle) return;
            var e = data.activeCookingStations.Find(x => x != null && x.gridX == gridPosition.x && x.gridY == gridPosition.y);
            if (e == null || string.IsNullOrEmpty(e.currentRecipeID)) return;
            var recipe = Resources.Load<RecipeSO>($"Recipes/{e.currentRecipeID}");
            if (recipe == null) return;
            savedGraceSeconds = e.collectionGraceSeconds;
            currentRecipe = recipe;
            totalCookTime = e.totalTimer > 0 ? e.totalTimer : Mathf.Max(0.1f, recipe.cookTimeSeconds);
            float offline = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.OfflineSecondsElapsed : 0;
            readyElapsed = CookingRules.ReadyAgeAfterOffline(e.currentTimer, totalCookTime, e.readyElapsed, e.isCooking, offline);
            currentCookTimer = Mathf.Clamp(e.currentTimer + (e.isCooking ? offline : 0), 0, totalCookTime);
            if (e.isBurnt || e.isReadyToCollect || currentCookTimer >= totalCookTime)
            {
                RestoreReadyDish(recipe);
                if (e.isBurnt || (recipe.canSpoilOnStation && readyElapsed >= GraceSeconds)) BurnDish();
            }
            else
            {
                currentState = StationState.Cooking;
                if (cookingFX != null) cookingFX.SetActive(true);
                SpawnCookingPhaseVisual(recipe);
            }
        }
    }
}
