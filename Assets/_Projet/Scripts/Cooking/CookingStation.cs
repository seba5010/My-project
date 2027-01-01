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

namespace VillaDelChef.Cooking
{
    // Keep serialized values 0..2 compatible with existing scenes.
    public enum StationState { Idle = 0, Cooking = 1, DishReady = 2, Preparing = 3, Burnt = 4, Cleaning = 5 }

    public class CookingStation : GridObject, IInteractable, IProductionFeedback
    {
        public GridObject Object=>this;
        public StationState State=>currentState;
        public RecipeSO DisplayRecipe=>currentRecipe;
        public float Elapsed=>currentCookTimer;
        public float Duration=>totalCookTime;
        public float ReadyAge=>readyElapsed;
        public bool CanSpoil=>currentRecipe!=null&&currentRecipe.canSpoilOnStation;
        public ProductionAction Action=>ProductionProfiles.ForCooking(stationType);
        public string FinalAction=>ProductionProfiles.Verb(Action);
        public void CollectResult()=>CollectFinishedDish();
        public string InteractionPrompt => currentState == StationState.DishReady ? ((currentRecipe != null ? currentRecipe.outputIngredient : null)!=null?"Recoger insumo":"Retirar al mesón") :
            currentState == StationState.Burnt ? "Limpiar estación" : "Cocinar";
        public bool CanInteract => !Economy.CuentasDelMes.SinLuz;
        public void Interact() => OnInteract();

        [Header("Station Configuration")]
        public string stationId;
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
        private SpriteRenderer cookingFXRenderer;
        public SpriteRenderer readyIndicator;

        public KitchenActor TaskOwner { get; private set; }
        public int PreparationStep { get; private set; }
        public bool IsPreparingAtStation { get; private set; }
        // Each ingredient is an explicit bubble; a final utensil bubble completes preparation.
        public int PreparationStepCount => (currentRecipe != null && currentRecipe.requiredIngredients != null
            ? currentRecipe.requiredIngredients.Count : 0) + Mathf.Max(1,KitchenEquipment.ReadRequired(currentRecipe!=null?currentRecipe.requiredToolIDs:null,Action).Count);
        public float GraceSeconds => savedGraceSeconds > 0 ? savedGraceSeconds : CookingRules.GracePeriod(totalCookTime, currentRecipe != null ? currentRecipe.collectionGraceSeconds : 0f);
        public static List<CookingStation> allActiveStations = new List<CookingStation>();
        public static List<CookingStation> activeStations => allActiveStations;
        public DishInstance finishedDish;
        public DishInstance FinishedDish => finishedDish;
        private GameObject cookingFoodVisualGO;
        private string occupiedSocketId;
        private float nextPrepTime;
        private bool committing;
        private float savedGraceSeconds;
        private List<string> deferredQuestIDs;
        // Terminó con el juego cerrado: falta anotarlo en las misiones.
        private bool cocidoSinAnotar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => allActiveStations.Clear();
        private void OnEnable()
        {
            if (!allActiveStations.Contains(this)) allActiveStations.Add(this);
            RestorePendingQuestLinks(QuestManager.Instance);
            if (GetComponent<KitchenStationView>() == null) gameObject.AddComponent<KitchenStationView>();
        }
        private void OnDisable()
        {
            if (TaskOwner != null) TaskOwner.CancelTask();
            allActiveStations.Remove(this);
            // Visuals are children, so temporary deactivation hides them without destroying food.
        }
        private void Start()
        {
            EnsureCookingFX();
            EnsureVFXObserver();
            if (Save.SaveManager.Instance != null) RestoreStationState(Save.SaveManager.Instance.CurrentSave);
        }

        private void EnsureVFXObserver()
        {
            var observer = GetComponent<VillaDelChef.UIEnhancement.StationVFXObserver>();
            if (observer == null)
            {
                observer = gameObject.AddComponent<VillaDelChef.UIEnhancement.StationVFXObserver>();
            }
            if (observer.cookingVFX == null) observer.cookingVFX = cookingFX;
        }

        private SpriteRenderer ResolveStationRenderer()
        {
            Transform kitchenVisual = transform.Find("KitchenVisual");
            if (kitchenVisual != null)
            {
                var visualSR = kitchenVisual.GetComponent<SpriteRenderer>();
                if (visualSR != null && visualSR.enabled) return visualSR;
            }
            var rootSR = GetComponent<SpriteRenderer>();
            if (rootSR != null && rootSR.enabled) return rootSR;
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null) continue;
                string n = sr.gameObject.name;
                if (n == "Station_CookingFX" || n == "LightHalo" || n == "Station_NightEmber" ||
                    n == "ReadyIndicator" || n.StartsWith("Cooking_") || n.StartsWith("Dish_"))
                    continue;
                return sr;
            }
            return rootSR;
        }

        public void EnsureCookingFX()
        {
            if (cookingFX == null)
            {
                Transform existing = transform.Find("Station_CookingFX");
                if (existing != null)
                {
                    cookingFX = existing.gameObject;
                }
                else
                {
                    GameObject fxObj = new GameObject("Station_CookingFX");
                    fxObj.transform.SetParent(transform, false);
                    fxObj.transform.localPosition = new Vector3(0f, 0.35f, 0f);

                    SpriteRenderer sr = fxObj.AddComponent<SpriteRenderer>();
                    Sprite fxSprite = (Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial") is var spriteRef && spriteRef != null ? spriteRef
                                   : (Resources.Load<Sprite>("Furniture/Kitchen/Stations/fx_station_glow") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                   : Resources.Load<Sprite>("Decorations/light_halo_warm")));

                    sr.sprite = fxSprite;
                    // DIRECTIVA EXPRESA DE ARTE (Protección de Interfaz y Legibilidad Visual):
                    // Los objetos de cocina NUNCA deben ser opacados por halos de luz frontales cuando están encendidos.
                    // El resplandor ambiental de cocción se renderiza estrictamente DETRÁS del mueble (sortingOrder - 1),
                    // proyectando una suave calidez sobre la pared/suelo sin tapar el pixel art del mueble ni la comida.
                    SpriteRenderer stationRenderer = ResolveStationRenderer();
                    if (stationRenderer != null) sr.sortingLayerID = stationRenderer.sortingLayerID;
                    sr.sortingOrder = stationRenderer != null ? stationRenderer.sortingOrder - 1 : -1;
                    sr.color = new Color(1f, 0.78f, 0.38f, 0.35f);
                    var unlit = VillaDelChef.Environment.DayNightVisualController.SharedUnlitSpriteMaterial;
                    if (unlit != null) sr.sharedMaterial = unlit;

                    cookingFX = fxObj;
                }
            }
            if (cookingFX != null)
            {
                // Auto-corrección para instancias pre-existentes: asegurar que el halo siempre esté detrás y no sea opaco
                var fxSR = cookingFXRenderer = cookingFX.GetComponent<SpriteRenderer>();
                SpriteRenderer stationRenderer = ResolveStationRenderer();
                if (fxSR != null)
                {
                    if (stationRenderer != null)
                    {
                        fxSR.sortingLayerID = stationRenderer.sortingLayerID;
                        fxSR.sortingOrder = stationRenderer.sortingOrder - 1;
                    }
                    else if (fxSR.sortingOrder >= 0)
                    {
                        fxSR.sortingOrder = -1;
                    }
                    var unlit = VillaDelChef.Environment.DayNightVisualController.SharedUnlitSpriteMaterial;
                    if (unlit != null && fxSR.sharedMaterial != unlit)
                    {
                        fxSR.sharedMaterial = unlit;
                    }
                    if (fxSR.color.a > 0.45f)
                    {
                        fxSR.color = new Color(1f, 0.78f, 0.38f, 0.35f);
                    }
                }
                cookingFX.SetActive(currentState == StationState.Cooking);
            }
        }
        private void Changed() { if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty(); }
        private void ClearFoodVisual()
        {
            DestroyRuntimeObject(cookingFoodVisualGO);
            cookingFoodVisualGO = null;
            if (finishedDish == null) ReleaseOccupiedSocket();
        }
        private bool TryAcquireCookingSocket(GameObject item, out Transform socketTransform, out int hostSortingLayerID)
        {
            socketTransform = null;
            hostSortingLayerID = 0;
            FurnitureSocketHost host = GetComponent<FurnitureSocketHost>();
            if (host == null || item == null) return false;
            host.EnsureSockets(allowPresentationRefresh: true);
            host.TryGetHostVisualSorting(out _, out hostSortingLayerID);
            Transform freeSocket = (host.GetFreeSocket(SocketKind.Hornilla) is var transformRef && transformRef != null ? transformRef : host.GetFreeSocket(SocketKind.Cubierta));
            // Reservar visualmente la hornilla izquierda para la olla animada.
            if (furnitureData != null && furnitureData.furnitureID == "stove_01" && rotationDegrees == 0 &&
                host.GetSocket("hornilla_der") is Transform right)
                freeSocket = host.GetClosestFreeSocket(SocketKind.Hornilla, right.position) ?? freeSocket;
            if (freeSocket != null && host.TryGetSocketId(freeSocket, out string socketId) && host.Occupy(socketId, item))
            {
                occupiedSocketId = socketId;
                socketTransform = freeSocket;
                return true;
            }
            return false;
        }
        private void ReleaseOccupiedSocket()
        {
            if (string.IsNullOrEmpty(occupiedSocketId)) return;
            if (GetComponent<FurnitureSocketHost>() is var furnitureSocketHostRef && furnitureSocketHostRef != null) furnitureSocketHostRef.Release(occupiedSocketId);
            occupiedSocketId = null;
        }
        private static void DestroyRuntimeObject(GameObject target)
        {
            if (target == null) return;
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
        private float _cachedCombinedCookSpeed = 1f;
        private float _nextCookSpeedRefreshTime;
        private float _nextFxPulseTime;
        private Color _workingFxColor = new Color(1f, 0.78f, 0.38f, 0.28f);

        private void Update()
        {
            if (Time.timeScale <= 0f) return;
            if (currentState == StationState.Cooking)
            {
                if (Time.unscaledTime >= _nextCookSpeedRefreshTime)
                {
                    float miracleCookSpeed = MiracleManager.Instance != null ? MiracleManager.Instance.GetActiveMultiplier("cookspeed") : 1f;
                    _cachedCombinedCookSpeed = MiracleManager.ClampCombinedCookSpeed(FrenzyManager.CookingSpeedMultiplier * miracleCookSpeed);
                    _nextCookSpeedRefreshTime = Time.unscaledTime + 0.25f;
                }
                currentCookTimer += Time.deltaTime * _cachedCombinedCookSpeed;

                // Micro-animación de fuego y calor vivo en la estación de cocina (estricto orden detrás)
                if (cookingFX != null && cookingFX.activeSelf && Time.unscaledTime >= _nextFxPulseTime)
                {
                    _nextFxPulseTime = Time.unscaledTime + 0.066f;
                    if (cookingFXRenderer == null || cookingFXRenderer.gameObject != cookingFX)
                        cookingFX.TryGetComponent(out cookingFXRenderer);
                    var fxSR = cookingFXRenderer;
                    if (fxSR != null)
                    {
                        float wave = Mathf.Sin(Time.time * 4.5f) * 0.6f + Mathf.Sin(Time.time * 7.8f) * 0.4f;
                        float pulseAlpha = Mathf.Clamp(0.28f + wave * 0.07f, 0.20f, 0.35f);
                        if (Mathf.Abs(_workingFxColor.a - pulseAlpha) > 0.002f)
                        {
                            _workingFxColor.a = pulseAlpha;
                            fxSR.color = _workingFxColor;
                        }
                        cookingFX.transform.localScale = Vector3.one * (1.0f + wave * 0.05f);
                    }
                }

                if (currentCookTimer >= totalCookTime)
                {
                    readyElapsed = Mathf.Max(0f, currentCookTimer - totalCookTime);
                    OnCookingFinished();
                }
            }
            else if (currentState == StationState.DishReady)
            {
                readyElapsed += Time.deltaTime;
            }
            if (currentState == StationState.DishReady && currentRecipe != null && currentRecipe.canSpoilOnStation && readyElapsed >= GraceSeconds)
            {
                if (VillaDelChef.Managers.TutorialManager.IsTutorialInProgress)
                    readyElapsed = GraceSeconds;
                else
                    BurnDish();
            }
        }
        public void AdvanceSuspendedTime(float seconds)
        {
            if (seconds <= 0) return;
            if (currentState == StationState.Cooking)
            {
                currentCookTimer += seconds;
                if (currentCookTimer >= totalCookTime)
                { readyElapsed = currentCookTimer - totalCookTime; OnCookingFinished(); }
            }
            else if (currentState == StationState.DishReady) readyElapsed += seconds;
            if (currentState == StationState.DishReady && currentRecipe != null && currentRecipe.canSpoilOnStation && readyElapsed >= GraceSeconds)
            {
                if (VillaDelChef.Managers.TutorialManager.IsTutorialInProgress)
                    readyElapsed = GraceSeconds;
                else
                    BurnDish();
            }
            Changed();
        }
        public void OnInteract()
        {
            if (!CanInteract) return;
            if (currentState == StationState.Idle) { if (CookStationUI.Instance is var cookStationUIRef && cookStationUIRef != null) cookStationUIRef.OpenForStation(this); }
            else if (currentState == StationState.DishReady)
                CollectFinishedDish();
            else if (currentState == StationState.Burnt) { if (KitchenActor.DefaultActor is var kitchenActorRef && kitchenActorRef != null) kitchenActorRef.RequestClean(this); }
            else if (currentState == StationState.Cooking)
                { if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"{(currentRecipe != null ? currentRecipe.recipeName : null)}: {Mathf.CeilToInt(totalCookTime - currentCookTimer)} s", transform.position + Vector3.up, Color.yellow); }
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
                    sr.sprite = sprite; sr.flipX = flip; transform.rotation = Quaternion.identity; if (GetComponent<FurnitureSocketHost>() is var furnitureSocketHostRef && furnitureSocketHostRef != null) furnitureSocketHostRef.ApplyRotation(rotation); return;
                }
            }
            base.ApplyRotationVisuals(rotation);
        }
        public bool CanCook(RecipeSO recipe, out string reason)
        {
            reason = "";
            if (Economy.CuentasDelMes.SinLuz) reason = "Sin luz. Revisa Banco.";
            else if (recipe == null || currentState != StationState.Idle) reason = "Estación ocupada";
            else if(!KitchenEquipment.Check(recipe.requiredToolIDs,Action,out reason)){}
            else if (!ProductionRecipeValidation.Valid(recipe)) reason="Receta incompleta";
            else if (!ProductionProfiles.CanCook(stationType, recipe.requiredStation)) reason = $"Esta receta requiere estación {recipe.requiredStation} (estación actual: {stationType})";
            else if (RecipeManager.Instance == null || !RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)) reason = "Receta bloqueada";
            else if (InventoryManager.Instance == null || !InventoryManager.Instance.HasIngredients(recipe.requiredIngredients)) reason = "Faltan ingredientes";
            return reason.Length == 0;
        }
        // Public entry point used by existing UI: dispatch a physical actor, never cook remotely.
        public bool StartCooking(RecipeSO recipe)
        {
            var actor = KitchenActor.DefaultActor;
            if (actor != null) return actor.RequestCook(this, recipe);
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("Selecciona un chef o ayudante disponible", transform.position + Vector3.up);
            return false;
        }
        public bool ReservePreparation(KitchenActor actor, RecipeSO recipe)
        {
            if (actor == null || TaskOwner != null || !CanCook(recipe, out _)) return false;
            currentRecipe = recipe; TaskOwner = actor; PreparationStep = 0;
            IsPreparingAtStation = false; currentState = StationState.Preparing;
            Changed(); return true;
        }
        public void ArriveForPreparation(KitchenActor actor)
        {
            if (TaskOwner == actor && currentState == StationState.Preparing) IsPreparingAtStation = true;
        }
        public bool CanAdvancePreparation => IsPreparingAtStation && currentState == StationState.Preparing && Time.time >= nextPrepTime;
        public void AdvancePreparation(int step)
        {
            if (!CanAdvancePreparation || step != PreparationStep) return;
            PreparationStep++; nextPrepTime = Time.time + 0.4f;
        }
        public bool CommitCooking(KitchenActor actor)
        {
            if (committing || actor == null || actor != TaskOwner || currentState != StationState.Preparing || PreparationStep < PreparationStepCount) return false;
            // Revalidate after travel/prep; other stations may have consumed the stock.
            if (!ProductionRecipeValidation.Valid(currentRecipe) || !KitchenEquipment.Check(currentRecipe.requiredToolIDs,Action,out _) || !ProductionProfiles.CanCook(stationType,currentRecipe.requiredStation) || RecipeManager.Instance == null ||
                !RecipeManager.Instance.IsRecipeUnlocked(currentRecipe.recipeID) || InventoryManager.Instance == null) return false;
            // El inventario notifica a sus observadores antes de retornar.
            committing = true;
            try { if (!InventoryManager.Instance.ConsumeIngredients(currentRecipe.requiredIngredients)) return false; }
            finally { committing = false; }
            KitchenEquipment.RecordUse(currentRecipe.requiredToolIDs,Action);
            totalCookTime = CookingRules.EffectiveCookTime(currentRecipe.cookTimeSeconds, RecipeManager.Instance.GetMasteryStars(currentRecipe.recipeID));
            currentCookTimer = 0f; readyElapsed = 0f; savedGraceSeconds = CookingRules.GracePeriod(totalCookTime, currentRecipe.collectionGraceSeconds);
            currentState = StationState.Cooking; TaskOwner = null; IsPreparingAtStation = false;
            EnsureCookingFX();
            if (cookingFX != null) cookingFX.SetActive(true);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            SpawnCookingPhaseVisual(currentRecipe);
            Changed(); GameEvents.TriggerCookingStarted(this, currentRecipe); return true;
        }
        public bool ReservePickup(KitchenActor actor)
        {
            if (actor == null || TaskOwner != null || currentState != StationState.DishReady || finishedDish == null) return false;
            TaskOwner = actor; return true;
        }
        public bool CollectPreparedIngredient(KitchenActor actor)
        {
            var r=currentRecipe;
            if(actor==null||TaskOwner!=actor||currentState!=StationState.DishReady||(r != null ? r.outputIngredient : null)==null||r.outputAmount<=0||finishedDish==null||InventoryManager.Instance==null)return false;
            if(InventoryManager.Instance.GetItemCount(r.outputIngredient.ingredientID)>int.MaxValue-r.outputAmount)return false;
            var visual=finishedDish;
            finishedDish=null; // Bloquear una segunda recogida desde OnInventoryUpdated.
            if(!InventoryManager.Instance.AddItem(r.outputIngredient.ingredientID,r.outputAmount,out int addedAmount)||addedAmount<r.outputAmount)
            {
                if(addedAmount>0)InventoryManager.Instance.RemoveItem(r.outputIngredient.ingredientID,addedAmount);
                finishedDish=visual;
                return false;
            }
            ResetStation();DestroyRuntimeObject(visual.gameObject);
            if (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null) recipeManagerRef.RecordProductionBatch(r.recipeID);
            if(r.experienceReward>0){ if (Progression.ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null) progressionManagerRef.AddExperience(r.experienceReward); }
            return true;
        }
        public DishInstance TakeFinishedDish(KitchenActor actor)
        {
            if ((currentRecipe != null ? currentRecipe.outputIngredient : null)!=null||TaskOwner != actor || currentState != StationState.DishReady || finishedDish == null) return null;
            var dish = finishedDish; finishedDish = null;
            dish.transform.SetParent(null, true);
            ResetStation(); return dish;
        }
        public bool ReserveCleaning(KitchenActor actor)
        {
            if (actor == null || TaskOwner != null || currentState != StationState.Burnt) return false;
            TaskOwner = actor; currentState = StationState.Cleaning; Changed(); return true;
        }
        public bool FinishCleaning(KitchenActor actor)
        {
            if (TaskOwner != actor || currentState != StationState.Cleaning) return false;
            if (finishedDish != null) DestroyRuntimeObject(finishedDish.gameObject);
            if((Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null)!=null)Save.SaveManager.Instance.CurrentSave.kitchenWasteCount++;
            finishedDish = null; ResetStation(); return true;
        }
        public void ReleaseTask(KitchenActor actor)
        {
            // El descuento ya se publicó. Una cancelación desde OnInventoryUpdated
            // no debe borrar la receta antes de que CommitCooking pase a Cooking.
            if (committing || TaskOwner != actor) return;
            TaskOwner = null; IsPreparingAtStation = false;
            if (currentState == StationState.Preparing) ResetStation();
            else if (currentState == StationState.Cleaning) { currentState = StationState.Burnt; Changed(); }
        }
        private void ResetStation()
        {
            deferredQuestIDs = null;
            cocidoSinAnotar = false;
            currentState = StationState.Idle; currentRecipe = null; TaskOwner = null;
            IsPreparingAtStation = false; PreparationStep = 0; currentCookTimer = 0; readyElapsed = 0; savedGraceSeconds = 0;
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            if (cookingFX != null) cookingFX.SetActive(false);
            ClearFoodVisual(); ReleaseOccupiedSocket(); Changed();
        }
        public void CollectFinishedDish()
        {
            var actor = KitchenActor.DefaultActor;
            if (actor != null && !actor.TryRequestCollect(this, out string reason) && FloatingTextManager.Instance != null)
                FloatingTextManager.Instance.ShowWarning(reason, transform.position + Vector3.up);
        }
        private void OnCookingFinished()
        {
            currentCookTimer = totalCookTime;
            RestoreReadyDish(currentRecipe);
            if (QuestManager.Instance != null) QuestManager.Instance.RecordCookedDish(finishedDish);
            string dishOrigin = finishedDish != null ? $"dish:{finishedDish.GetEntityId()}" : null;
            GameEvents.TriggerDishReady(finishedDish);
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, currentRecipe.recipeID, 1, dishOrigin);
            // El aviso «¡Listo!» lo muestra KitchenStationView sobre la estación; repetirlo aquí lo tapaba.
            Changed();
        }
        private void RestoreReadyDish(RecipeSO recipe)
        {
            currentState = StationState.DishReady; ClearFoodVisual();
            if (cookingFX != null) cookingFX.SetActive(false);
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(true);
            if (finishedDish == null)
            {
                var go = new GameObject($"Dish_{recipe.recipeName}");
                if (TryAcquireCookingSocket(go, out Transform socketTransform, out int hostSortingLayerID))
                {
                    go.transform.SetParent(socketTransform, false);
                    go.transform.localPosition = Vector3.zero;
                    finishedDish = go.AddComponent<DishInstance>(); finishedDish.Setup(recipe);
                    if (finishedDish.dishRenderer != null)
                    {
                        finishedDish.dishRenderer.sortingLayerID = hostSortingLayerID;
                        finishedDish.dishRenderer.sortingOrder = 10;
                    }
                    if (finishedDish.motionAnimator != null) finishedDish.motionAnimator.SetBaseTransform(Vector3.zero, go.transform.localScale);
                }
                else
                {
                    go.transform.SetParent(transform, true);
                    go.transform.position = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0, 0.3f, 0);
                    finishedDish = go.AddComponent<DishInstance>(); finishedDish.Setup(recipe);
                }
            }
        }
        private void BurnDish()
        {
            if (MiracleManager.Instance != null && MiracleManager.Instance.CanReviveBurnedDish())
            {
                readyElapsed = 0f;
                return;
            }
            currentState = StationState.Burnt;
            if (readyIndicator != null) readyIndicator.gameObject.SetActive(false);
            if (finishedDish != null)
            {
                finishedDish.isCooked = false;
                if (finishedDish.dishRenderer != null) finishedDish.dishRenderer.color = new Color(0.22f, 0.16f, 0.12f);
                if (finishedDish.motionAnimator != null) finishedDish.motionAnimator.SetupSteam(false);
            }
            Changed();
            GameEvents.TriggerDishBurnt(this);
        }
        private void SpawnCookingPhaseVisual(RecipeSO recipe)
        {
            ClearFoodVisual(); cookingFoodVisualGO = new GameObject($"Cooking_{recipe.recipeName}");
            bool usedSocket = TryAcquireCookingSocket(cookingFoodVisualGO, out Transform socketTransform, out int hostSortingLayerID);
            if (usedSocket)
            {
                cookingFoodVisualGO.transform.SetParent(socketTransform, false);
                cookingFoodVisualGO.transform.localPosition = Vector3.zero;
            }
            else
            {
                cookingFoodVisualGO.transform.SetParent(transform, true);
                Vector3 pos = dishSpawnPoint != null ? dishSpawnPoint.position : transform.position + new Vector3(0, 0.25f, 0);
                cookingFoodVisualGO.transform.position = pos;
            }
            var sr = cookingFoodVisualGO.AddComponent<SpriteRenderer>();
            sr.sprite = recipe.cookingPhaseSprite != null ? recipe.cookingPhaseSprite : recipe.icon;
            var unlitFood = VillaDelChef.Environment.DayNightVisualController.SharedUnlitSpriteMaterial;
            if (unlitFood != null) sr.sharedMaterial = unlitFood;
            // La comida debe renderizarse por encima del cuerpo de la estación (cocción = 9 cuando usa host, R10 halo siempre detrás)
            if (usedSocket)
            {
                sr.sortingLayerID = hostSortingLayerID;
                sr.sortingOrder = 9;
            }
            else
            {
                var bodyRenderer = GetComponent<SpriteRenderer>();
                if (bodyRenderer != null) sr.sortingLayerID = bodyRenderer.sortingLayerID;
                sr.sortingOrder = Mathf.Max(9, (bodyRenderer != null ? bodyRenderer.sortingOrder : 8) + 1);
            }
            var motion = cookingFoodVisualGO.AddComponent<FoodMotionAnimator>();
            Vector3 servingScale = DishInstance.ServingLocalScale(sr.sprite, cookingFoodVisualGO.transform.parent);
            cookingFoodVisualGO.transform.localScale = servingScale;
            motion.SetBaseTransform(cookingFoodVisualGO.transform.localPosition, servingScale);
            motion.SetState(FoodMotionState.Cooking); motion.SetupSteam(ProductionProfiles.IsHot(Action));
        }
        private Save.ReadyDishSaveEntry CaptureReadyDish()
        {
            if (currentState != StationState.DishReady || finishedDish == null) return null;
            var manager = QuestManager.Instance;
            return new Save.ReadyDishSaveEntry
            {
                recipeID = currentRecipe.recipeID,
                linkedQuestIDs = deferredQuestIDs ?? (manager != null ? manager.GetLinkedQuestIDs(finishedDish) : null),
                preservationState = finishedDish.preservationState,
                stateChangedTimestampSeconds = finishedDish.stateChangedTimestampSeconds,
                heatLevel = finishedDish.heatLevel,
                reheatCount = finishedDish.reheatCount,
                kitchenMasteryCredited = finishedDish.kitchenMasteryCredited
            };
        }

        internal void RestorePendingQuestLinks(QuestManager manager)
        {
            if (manager == null || !manager.QuestsLoaded) return;
            var links = deferredQuestIDs;
            bool anotar = cocidoSinAnotar;
            deferredQuestIDs = null;
            cocidoSinAnotar = false; // antes de avisar: cada plato se anota una sola vez
            if (currentState != StationState.DishReady) return;
            if (links != null) manager.RestoreDishLinks(finishedDish, links);
            if (anotar) AnotarCocidoConJuegoCerrado(manager);
        }

        private void AnotarCocidoConJuegoCerrado(QuestManager manager)
        {
            if (finishedDish == null || currentRecipe == null) return;
            var recipe = currentRecipe;
            string origin = $"dish:{finishedDish.GetEntityId()}";
            manager.RecordCookedDish(finishedDish);
            // El plato entra al registro al dejarlo en el mesón (DeliveryCounter.PlaceDish).
            // El insumo nunca pasa por el mesón, así que se avisa aquí.
            if (recipe.outputIngredient != null) GameEvents.TriggerDishReady(finishedDish);
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, recipe.recipeID, 1, origin);
        }

        public static void PopulateAllStationsSaveData(Save.SaveData data)
        {
            if (data == null) return;
            string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (allActiveStations.Count == 0 && scene != "02_Restaurant" && scene != "Restaurant") return;
            if (data.activeCookingStations == null) data.activeCookingStations = new List<Save.CookingStationSaveEntry>();
            data.activeCookingStations.Clear();
            CookingRules.MarkLiveSnapshot(data.activeCookingStations);
            long now = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (var s in allActiveStations)
            {
                // Preparation has not consumed ingredients. It safely cancels on reload.
                if (s == null || s.currentRecipe == null || s.currentState == StationState.Idle || s.currentState == StationState.Preparing) continue;
                data.activeCookingStations.Add(new Save.CookingStationSaveEntry {
                    instanceID = s.instanceID, stationID = $"cooking_station_{s.gridPosition.x}_{s.gridPosition.y}", gridX = s.gridPosition.x, gridY = s.gridPosition.y,
                    currentRecipeID = s.currentRecipe.recipeID, currentTimer = s.currentCookTimer, totalTimer = s.totalCookTime,
                    isCooking = s.currentState == StationState.Cooking, isReadyToCollect = s.currentState == StationState.DishReady,
                    isBurnt = s.currentState == StationState.Burnt || s.currentState == StationState.Cleaning,
                    readyElapsed = s.readyElapsed, collectionGraceSeconds = s.GraceSeconds,
                    readyDish = s.CaptureReadyDish(),
                    startTimestampSeconds = now - (long)s.currentCookTimer,
                    finishTimestampSeconds = now + (long)Mathf.Ceil(Mathf.Max(0, s.totalCookTime - s.currentCookTimer))
                });
            }
        }
        public void RestoreStationState(Save.SaveData data)
        {
            if (data?.activeCookingStations == null || currentState != StationState.Idle) return;
            var e = data.activeCookingStations.Find(x => x != null && (!string.IsNullOrEmpty(x.instanceID)?x.instanceID==instanceID:x.gridX == gridPosition.x && x.gridY == gridPosition.y));
            if (e == null || string.IsNullOrEmpty(e.currentRecipeID)) return;
            var recipe = Resources.Load<RecipeSO>($"Recipes/{e.currentRecipeID}");
            if (recipe == null || !ProductionProfiles.CanCook(stationType,recipe.requiredStation)) return;
            savedGraceSeconds = e.collectionGraceSeconds;
            currentRecipe = recipe; totalCookTime = e.totalTimer > 0 ? e.totalTimer : Mathf.Max(0.1f, recipe.cookTimeSeconds);
            float offline = CookingRules.OfflineForSnapshot(data.activeCookingStations);
            readyElapsed = CookingRules.ReadyAgeAfterOffline(e.currentTimer, totalCookTime, e.readyElapsed, e.isCooking, offline);
            currentCookTimer = Mathf.Clamp(e.currentTimer + (e.isCooking ? offline : 0), 0, totalCookTime);
            if (e.isBurnt || e.isReadyToCollect || currentCookTimer >= totalCookTime)
            {
                RestoreReadyDish(recipe);
                var dish = e.readyDish;
                if (e.isReadyToCollect && !e.isBurnt && dish != null && dish.recipeID == recipe.recipeID)
                {
                    finishedDish.kitchenMasteryCredited = dish.kitchenMasteryCredited;
                    finishedDish.contadoEnEstadisticas = true; // ya se contó antes de guardar
                    if (dish.preservationState != Save.PreparedDishState.Legacy || dish.stateChangedTimestampSeconds > 0)
                        finishedDish.RestoreThermalState(dish.preservationState, dish.heatLevel,
                            dish.reheatCount, dish.stateChangedTimestampSeconds);
                    if (dish.linkedQuestIDs != null && dish.linkedQuestIDs.Count > 0)
                        deferredQuestIDs = dish.linkedQuestIDs;
                }
                if (e.isBurnt || (recipe.canSpoilOnStation && readyElapsed >= GraceSeconds))
                {
                    if (VillaDelChef.Managers.TutorialManager.IsTutorialInProgress)
                        readyElapsed = GraceSeconds;
                    else
                        BurnDish();
                }
                // Guardado cocinando y ya listo: la estación nunca pasó por OnCookingFinished.
                cocidoSinAnotar = e.isCooking && currentState == StationState.DishReady;
                RestorePendingQuestLinks(QuestManager.Instance);
            }
            else { currentState = StationState.Cooking; EnsureCookingFX(); if (cookingFX != null) cookingFX.SetActive(true); SpawnCookingPhaseVisual(recipe); }
        }
    }
}
