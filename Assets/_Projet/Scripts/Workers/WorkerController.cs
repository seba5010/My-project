using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.Workers
{
    public enum WorkerState
    {
        Idle,
        WalkingToCounter,
        PickingDish,
        DeliveringToTable,
        SearchingDirtyTable,
        WalkingToDirtyTable,
        Cleaning,
        ReturningDish,
        WaitingCounterSpace,
        ReturningToIdle,
        WalkingToTakeOrder,
        TakingOrder
    }

    public class WorkerController : MonoBehaviour
    {
        /// <summary>
        /// Cuando es false (por defecto, UAT-008 / VDC-L4-07), el ayudante no muestra
        /// globos ni textos flotantes sobre su cabeza; los avisos relevantes van al HUD del jugador.
        /// </summary>
        public static bool ShowHelperBubbles = false;

        [Header("Worker Profile")]
        public WorkerSO workerData;
        public WorkerState currentState = WorkerState.Idle;

        [Header("Policy & Behavior")]
        public WorkerPolicySO workerPolicy;
        private Dictionary<string, float> _policyWeights = new Dictionary<string, float>();

        [Header("Block Reason Tracking")]
        public BlockReason currentBlockReason = BlockReason.None;
        public string currentBlockContext = "";
        private WorkerBlockSnapshot _lastBlockSnapshot;

        [Header("Positions")]
        public Vector2Int idleGridPos = new Vector2Int(0, 0);
        public Transform carrySocket;

        [Header("Carrying State")]
        public DishInstance carryingDish;

        [Header("Cleaning Settings")]
        public float cleanDuration = 1.8f;

        [Header("Visuals")]
        public SpriteRenderer characterRenderer;
        private Animator animator;

        private float moveSpeed = 3.2f;
        private Coroutine activeTaskRoutine;
        private DishInstance currentlyReservedDish;
        private Table currentlyReservedTable;
        private CustomerController currentlyTargetedCustomer;
        private Table.DinerOrderInfo currentlyReservedDinerOrder;
        private bool kitchenControlled;
        private float nextAutonomousProductionTime;
        public bool IsAvailableForKitchenCommand => !kitchenControlled && currentState == WorkerState.Idle && activeTaskRoutine == null && carryingDish == null;
        public void SetKitchenControl(bool controlled) => kitchenControlled = controlled;

        /// <summary>
        /// L3-07i: el ayudante solo recibe el multiplicador de movimiento del milagro activo
        /// cuando dicho milagro es "Servicio Impecable" (miracleID contiene "servicio_impecable").
        /// </summary>
        public static float GetMiracleMoveSpeedMultiplier(MiracleManager miracleManager)
        {
            if (miracleManager == null) return 1f;
            MiracleSO active = miracleManager.GetActiveMiracle();
            if (active == null || string.IsNullOrEmpty(active.miracleID)) return 1f;
            if (active.miracleID.IndexOf("servicio_impecable", System.StringComparison.OrdinalIgnoreCase) < 0) return 1f;
            return miracleManager.GetActiveMultiplier("movespeed");
        }

        /// <summary>Velocidad de movimiento efectiva actual del ayudante (base × Frenesí × milagro permitido).</summary>
        public float GetEffectiveMoveSpeed()
        {
            float miracleMultiplier = MiracleManager.Instance != null
                ? GetMiracleMoveSpeedMultiplier(MiracleManager.Instance)
                : 1f;
            return moveSpeed * VillaDelChef.Managers.FrenzyManager.WorkerSpeedMultiplier * miracleMultiplier;
        }

        /// <summary>
        /// Aplica una política de comportamiento al ayudante.
        /// </summary>
        public void ApplyPolicy(WorkerPolicySO policy)
        {
            workerPolicy = policy;
            if (policy != null)
            {
                _policyWeights = policy.GetNormalizedWeights();
                Debug.Log($"[WorkerController] Política aplicada a {workerData?.workerID}: {policy.policyName}");
            }
            else
            {
                _policyWeights.Clear();
                Debug.Log($"[WorkerController] Política limpiada para {workerData?.workerID}");
            }
            currentBlockReason = BlockReason.None;
            currentBlockContext = "";
        }

        /// <summary>
        /// Reporta una razón de bloqueo para UI/debug.
        /// </summary>
        public void ReportBlockReason(BlockReason reason, string context = "")
        {
            bool hasChanged = _lastBlockSnapshot.reason != reason || _lastBlockSnapshot.context != context;
            currentBlockReason = reason;
            currentBlockContext = context;
            
            // Log solo si es crítico o cambió
            if (reason != BlockReason.None && (reason.IsCritical() || hasChanged))
            {
                Debug.Log($"[WorkerController] {workerData?.workerID} en estado {currentState} bloqueado: {reason.GetDetailedText(context)} | Destino: {context} | Acción: Espera / Recálculo de ruta");
            }
            _lastBlockSnapshot = new WorkerBlockSnapshot(reason, context);
        }

        /// <summary>
        /// Obtiene el texto legible de la razón de bloqueo actual.
        /// </summary>
        public string GetBlockReasonText()
        {
            return currentBlockReason.GetDetailedText(currentBlockContext);
        }

        /// <summary>
        /// Obtiene el color para UI según la razón de bloqueo actual.
        /// </summary>
        public Color GetBlockReasonColor()
        {
            return currentBlockReason.GetBlockReasonColor();
        }

        /// <summary>
        /// Verifica si el bloqueo actual es crítico.
        /// </summary>
        public bool IsBlockedCritically()
        {
            return currentBlockReason.IsCritical();
        }

        private void Awake()
        {
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
            VillaDelChef.Characters.CharacterContactShadow.Ensure(gameObject, characterRenderer);
            if (GetComponent<KitchenActor>() == null) gameObject.AddComponent<KitchenActor>();
            EnsureNavigationPhysics();
        }

        private void EnsureNavigationPhysics()
        {
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            CircleCollider2D feet = GetComponent<CircleCollider2D>();
            if (feet == null) feet = gameObject.AddComponent<CircleCollider2D>();
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            feet.radius = 0.24f / scale;
            feet.offset = new Vector2(0f, -0.16f / scale);
            feet.isTrigger = false;
        }

        private void OnDisable()
        {
            ReleaseReservations();
        }

        private void OnDestroy()
        {
            ReleaseReservations();
        }

        public void ReleaseReservations()
        {
            if (currentlyReservedDish != null)
            {
                currentlyReservedDish.isReserved = false;
                currentlyReservedDish = null;
            }
            if (currentlyReservedDinerOrder != null)
            {
                currentlyReservedDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
            }
            if (currentlyReservedTable != null)
            {
                currentlyReservedTable.isCleaningReserved = false;
                currentlyReservedTable.isOrderTakingReserved = false;
                currentlyReservedTable = null;
            }
            var kitchenActor = GetComponent<KitchenActor>();
            if (kitchenActor != null && kitchenActor.IsBusy)
            {
                kitchenActor.CancelTask();
            }
            if (carryingDish != null)
            {
                carryingDish.isReserved = false;
                if (DeliveryCounter.Instance != null)
                {
                    if (DeliveryCounter.Instance.HasSpace())
                    {
                        DeliveryCounter.Instance.AddDish(carryingDish);
                    }
                    else
                    {
                        DeliveryCounter.Instance.ForceAddOverflowDish(carryingDish);
                    }
                    carryingDish = null;
                }
                else if (carryingDish.recipeData != null && Inventory.InventoryManager.Instance != null)
                {
                    // Mostrador no disponible: reembolsar los ingredientes íntegros al inventario del jugador
                    foreach (var req in carryingDish.recipeData.requiredIngredients)
                    {
                        if (req.ingredient != null && req.amount > 0)
                        {
                            Inventory.InventoryManager.Instance.AddItem(req.ingredient.ingredientID, req.amount);
                        }
                    }
                    if (carryingDish.gameObject != null)
                    {
                        Destroy(carryingDish.gameObject);
                    }
                    carryingDish = null;
                    Debug.LogWarning("[WorkerController] Mostrador no disponible al desactivar trabajador. Ingredientes reembolsados al inventario de forma segura.");
                }
                else
                {
                    if (carryingDish.gameObject != null)
                    {
                        Destroy(carryingDish.gameObject);
                    }
                    carryingDish = null;
                }
            }
        }

        private void Start()
        {
            if (workerData != null)
            {
                moveSpeed = workerData.movementSpeed;
                if (characterRenderer != null && workerData.characterSprite != null)
                {
                    if (GetComponent<Characters.CharacterAppearanceController>() == null)
                    {
                        characterRenderer.sprite = workerData.characterSprite;
                    }
                }
            }

            if (animator == null) animator = GetComponent<Animator>();
            // Sólo sincronizar idleGridPos con la posición actual si no fue asignado
            // previamente por WorkerManager.SpawnWorker (valor válido en rango cocina 8..23, 1..6).
            bool idleIsUnset = idleGridPos.x < 8 || idleGridPos.x > 23 || idleGridPos.y < 1 || idleGridPos.y > 6;
            if (idleIsUnset)
            {
                idleGridPos = GridManager.Instance != null ? GridManager.Instance.WorldToGrid(transform.position) : new Vector2Int(16, 4);
            }
            StartCoroutine(WorkerThinkRoutine());
        }

        private IEnumerator WorkerThinkRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(0.4f);

                if (kitchenControlled) continue;

                if (carryingDish != null)
                {
                    if (activeTaskRoutine == null)
                    {
                        activeTaskRoutine = StartCoroutine(ReturnDishRoutine());
                    }
                }
                else if (currentState == WorkerState.Idle)
                {
                    CheckForWork();
                }
            }
        }

        private void CheckForWork()
        {
            // Reset block reason at start of each check
            ReportBlockReason(BlockReason.None);

            // PRIORITY 0: Mise en Place Plan - Ejecutar tareas del plan de preparación anticipada
            // El plan tiene prioridad máxima cuando está activo y hay etapas pendientes
            if (MiseEnPlacePlanner.Instance != null && MiseEnPlacePlanner.Instance.IsExecuting)
            {
                var plan = MiseEnPlacePlanner.Instance.CurrentPlan;
                if (plan != null && plan.IsValid && plan.preparableStages != null && plan.preparableStages.Count > 0)
                {
                    // Verificar si el ayudante asignado coincide con este trabajador
                    if (string.IsNullOrEmpty(plan.assignedWorkerId) || plan.assignedWorkerId == workerData?.workerID)
                    {
                        // Intentar ejecutar la siguiente etapa del plan
                        if (TryExecuteNextMiseEnPlaceStage())
                        {
                            return;
                        }
                        else
                        {
                            ReportBlockReason(BlockReason.MiseEnPlaceBlocked, "Sin etapas ejecutables");
                            return;
                        }
                    }
                }
            }

            // Obtener pesos de política (defaults si no hay política)
            float deliveryWeight = _policyWeights.TryGetValue("Delivery", out float dw) ? dw : 0.33f;
            float cookingWeight = _policyWeights.TryGetValue("Cooking", out float cw) ? cw : 0.33f;
            float cleaningWeight = _policyWeights.TryGetValue("Cleaning", out float clw) ? clw : 0.2f;
            float prepWeight = _policyWeights.TryGetValue("Prep", out float pw) ? pw : 0.14f;
            float orderTakingWeight = _policyWeights.TryGetValue("OrderTaking", out float otw) ? otw : 0.35f;

            bool preferReady = workerPolicy?.preferReadyDishes ?? true;
            bool preferUrgent = workerPolicy?.preferUrgentOrders ?? true;

            // PRIORITY 1: Entregar platos listos (peso deliveryWeight)
            if (deliveryWeight > 0f)
            {
                // Verificar que DeliveryCounter exista antes de intentar usarlo
                if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes.Count > 0)
                {
                    if (FindMatchingOrderAndDish(out Table waitingTable, out DishInstance matchingDish, out Table.DinerOrderInfo matchingDiner))
                    {
                        // Si preferUrgent, verificar si hay órdenes más urgentes
                        if (preferUrgent && HasMoreUrgentOrder(waitingTable, matchingDiner))
                        {
                            ReportBlockReason(BlockReason.WaitingForWorker, "Orden más urgente pendiente");
                        }
                        else
                        {
                            matchingDish.isReserved = true;
                            currentlyReservedDish = matchingDish;
                            if (matchingDiner != null)
                            {
                                matchingDiner.isDeliveryReserved = true;
                                currentlyReservedDinerOrder = matchingDiner;
                            }
                            if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
                            activeTaskRoutine = StartCoroutine(DeliveryTaskRoutine(waitingTable, matchingDish, matchingDiner));
                            return;
                        }
                    }
                    else if (preferReady)
                    {
                        // Hay platos listos pero no coinciden con órdenes - reportar
                        ReportBlockReason(BlockReason.NoWaitingOrders, "Platos listos sin orden coincidente");
                    }
                }
                else if (DeliveryCounter.Instance == null)
                {
                    // Caso límite: DeliveryCounter no instanciado - reembolsar ingredientes y publicar evento
                    Debug.LogWarning($"[WorkerController] {workerData?.workerID}: DeliveryCounter.Instance es nulo, reembolsando ingredientes...");
                    ReportBlockReason(BlockReason.NoStationAvailable, "DeliveryCounter no instanciado - reembolso automático");
                    if (VillaDelChef.Economy.EconomyManager.Instance != null)
                    {
                        GameEvents.TriggerCoinsChanged(VillaDelChef.Economy.EconomyManager.Instance.Coins);
                    }
                    // Liberar cualquier reserva activa
                    if (currentlyReservedDish != null)
                    {
                        currentlyReservedDish.isReserved = false;
                        currentlyReservedDish = null;
                    }
                }
                else
                {
                    // DeliveryCounter existe pero no tiene platos listos
                    if (preferReady)
                    {
                        ReportBlockReason(BlockReason.NoWaitingOrders, "Platos listos sin orden coincidente");
                    }
                }
            }

            // PRIORITY 2: Recoger resultados de estaciones (peso cookingWeight + prepWeight)
            if ((cookingWeight > 0f || prepWeight > 0f))
            {
                CookingStation readyStation = FindStationWithReadyDish();
                if (readyStation != null &&
                    (readyStation.currentRecipe?.outputIngredient != null ||
                     (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace())))
                {
                    var actor = GetComponent<KitchenActor>();
                    if (actor != null && actor.RequestCollect(readyStation))
                    {
                        return;
                    }
                    else
                    {
                        ReportBlockReason(BlockReason.NoStationAvailable, "Actor no disponible para recoger");
                    }
                }

                // PRIORITY 2b: Recoger resultados de electrodomésticos
                ApplianceWorkstation readyAppliance = FindApplianceWithReadyOutput();
                if (readyAppliance != null)
                {
                    var readyOperation = readyAppliance.CurrentOperation;
                    bool needsCounter = readyOperation != null && readyOperation.IsDish;
                    if (!needsCounter || (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace()))
                    {
                        var actor = GetComponent<KitchenActor>();
                        if (actor != null && actor.RequestApplianceCollect(readyAppliance))
                        {
                            return;
                        }
                        else
                        {
                            ReportBlockReason(BlockReason.ApplianceBusy, "Actor no disponible para electrodoméstico");
                        }
                    }
                    else
                    {
                        ReportBlockReason(BlockReason.CounterFull, "Mostrador lleno para recoger electrodoméstico");
                    }
                }
            }

            // PRIORITY 2.5: Tomar órdenes en mesas listas (peso orderTakingWeight)
            if (orderTakingWeight > 0f)
            {
                if (FindTableNeedingOrderTaking(out Table orderTable, out CustomerController orderCust))
                {
                    orderTable.isOrderTakingReserved = true;
                    currentlyReservedTable = orderTable;
                    if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
                    activeTaskRoutine = StartCoroutine(TakeOrderTaskRoutine(orderTable, orderCust));
                    return;
                }
            }

            // PRIORITY 3: Limpiar mesa sucia (peso cleaningWeight)
            if (cleaningWeight > 0f)
            {
                Table dirtyTable = FindDirtyTable();
                if (dirtyTable != null)
                {
                    dirtyTable.isCleaningReserved = true;
                    currentlyReservedTable = dirtyTable;
                    if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
                    activeTaskRoutine = StartCoroutine(CleaningTaskRoutine(dirtyTable));
                    return;
                }
                else
                {
                    ReportBlockReason(BlockReason.NoDirtyTables, "Ninguna mesa sucia encontrada");
                }
            }

            // PRIORITY 4: Cocinar para órdenes en espera (peso cookingWeight)
            if (cookingWeight > 0f)
            {
                if (FindCustomerOrderToCook(out CookingStation stationToCook, out RecipeSO recipeToCook))
                {
                    var actor = GetComponent<KitchenActor>();
                    if (actor != null && actor.RequestCook(stationToCook, recipeToCook))
                    {
                        return;
                    }
                    else
                    {
                        // Verificar por qué falló
                        if (stationToCook != null)
                        {
                            if (!InventoryManager.Instance.HasIngredients(recipeToCook.requiredIngredients))
                                ReportBlockReason(BlockReason.MissingIngredients, GetMissingIngredientsText(recipeToCook));
                            else if (stationToCook.currentState != StationState.Idle)
                                ReportBlockReason(BlockReason.NoStationAvailable, $"Estación {stationToCook.stationData?.stationName ?? stationToCook.name} ocupada");
                            else
                                ReportBlockReason(BlockReason.PathBlocked, $"Sin ruta a {stationToCook.stationData?.stationName ?? stationToCook.name}");
                        }
                        else
                        {
                            ReportBlockReason(BlockReason.NoStationAvailable, "Sin estación compatible libre");
                        }
                    }
                }
                else
                {
                    ReportBlockReason(BlockReason.NoWaitingOrders, "Sin pedidos cocinables");
                }
            }

            // PRIORITY 5: Producción autónoma (peso prepWeight) - Un paso por ciclo
            if (prepWeight > 0f && Time.time >= nextAutonomousProductionTime)
            {
                nextAutonomousProductionTime = Time.time + 1f;
                List<RecipeSO> waitingRecipes = CollectWaitingRecipes();
                var actor = GetComponent<KitchenActor>();
                if (waitingRecipes.Count > 0 && actor != null &&
                    WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waitingRecipes))
                {
                    return;
                }
                else if (waitingRecipes.Count > 0)
                {
                    ReportBlockReason(BlockReason.MissingIngredients, "Producción autónoma bloqueada");
                }
            }

            // Si llegamos aquí sin trabajo, reportar estado idle
            if (currentBlockReason == BlockReason.None)
            {
                ReportBlockReason(BlockReason.NoWaitingOrders, "Esperando trabajo");
            }
        }

        /// <summary>
        /// Verifica si existe una orden más urgente que la actual.
        /// </summary>
        private bool HasMoreUrgentOrder(Table currentTable, Table.DinerOrderInfo currentDiner)
        {
            if (BuildManager.Instance == null || DeliveryCounter.Instance == null) return false;

            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table table = obj as Table;
                if (table != null && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied || table.tableState == TableState.Eating))
                {
                    if (table.pendingDinerOrders != null)
                    {
                        foreach (var diner in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(diner))
                            {
                                if (WorkerOrderPriority.Compare(diner, currentDiner) < 0)
                                {
                                    // Verificar si hay plato listo para esta orden más urgente
                                    DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(diner.recipe);
                                    if (readyDish != null && !readyDish.isReserved)
                                        return true;
                                }
                            }
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Obtiene texto de ingredientes faltantes para una receta.
        /// </summary>
        private string GetMissingIngredientsText(RecipeSO recipe)
        {
            if (recipe?.requiredIngredients == null) return "desconocidos";
            var missing = new List<string>();
            foreach (var req in recipe.requiredIngredients)
            {
                if (req?.ingredient == null) continue;
                int have = InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID);
                if (have < req.amount)
                {
                    missing.Add($"{req.ingredient.ingredientName} ({have}/{req.amount})");
                }
            }
            return missing.Count > 0 ? string.Join(", ", missing) : "ninguno";
        }

    /// <summary>
    /// Intenta ejecutar la siguiente etapa del plan de mise en place.
    /// Retorna true si se inició una tarea, false si no hay etapas pendientes o no se pudo ejecutar.
    /// </summary>
    private bool TryExecuteNextMiseEnPlaceStage()
    {
        var planner = MiseEnPlacePlanner.Instance;
        if (planner == null || !planner.IsExecuting) return false;

        var plan = planner.CurrentPlan;
        if (plan == null || !plan.IsValid || plan.preparableStages == null || plan.preparableStages.Count == 0) return false;

        var actor = GetComponent<KitchenActor>();
        if (actor == null) return false;

        // Buscar la primera etapa que aún no se haya completado (targetAmount > 0)
        foreach (var stage in plan.preparableStages)
        {
            if (stage == null) continue;

            // Verificar si ya se completó el targetAmount para esta etapa
            int currentStock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(stage.outputIngredient?.ingredientID ?? "") : 0;
            if (currentStock >= stage.targetAmount) continue;

            // Verificar ingredientes disponibles
            if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients))
            {
                // Intentar obtener ingredientes faltantes
                if (!TryObtainMissingIngredientsForMiseEnPlace(stage.requiredIngredients))
                {
                    continue; // Saltar esta etapa si no se pueden obtener ingredientes
                }
            }

            // Ejecutar la etapa según su tipo
            if (stage.sourceRecipe != null)
            {
                // Es una RecipeSO - cocinar en estación
                if (ExecuteMiseEnPlaceCookingStage(actor, stage))
                {
                    return true;
                }
            }
            else
            {
                // Es crafting - usar electrodoméstico
                if (ExecuteMiseEnPlaceCraftingStage(actor, stage))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Intenta obtener ingredientes faltantes para mise en place usando WorkerProductionPlanner.
    /// </summary>
    private bool TryObtainMissingIngredientsForMiseEnPlace(List<IngredientRequirement> requirements)
    {
        if (requirements == null) return true;
        
        var actor = GetComponent<KitchenActor>();
        if (actor == null) return false;

        foreach (var req in requirements)
        {
            if (req?.ingredient == null) continue;
            int have = InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID);
            if (have >= req.amount) continue;

            // Intentar avanzar órdenes de espera para producir este ingrediente
            var waitingRecipes = CollectWaitingRecipes();
            if (waitingRecipes.Count > 0 && WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waitingRecipes))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Ejecuta una etapa de cocción para mise en place.
    /// </summary>
    private bool ExecuteMiseEnPlaceCookingStage(KitchenActor actor, PreparableStage stage)
    {
        var station = FindFreeStationForRecipe(stage.sourceRecipe);
        if (station == null) return false;

        // Verificar ingredientes una vez más
        if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients)) return false;

        // Consumir ingredientes
        InventoryManager.Instance.ConsumeIngredients(stage.requiredIngredients);

        // Solicitar cocción
        bool requested = actor.RequestCook(station, stage.sourceRecipe);
        if (!requested) return false;

        // La cocción continuará en background; el planificador verificará en el siguiente ciclo
        return true;
    }

    /// <summary>
    /// Ejecuta una etapa de crafting para mise en place.
    /// </summary>
    private bool ExecuteMiseEnPlaceCraftingStage(KitchenActor actor, PreparableStage stage)
    {
        var craftRecipe = MiseEnPlacePlanner.Instance.FindCraftRecipeForOutput(stage.outputIngredient);
        if (craftRecipe == null) return false;

        var appliance = FindFreeApplianceForCraft(craftRecipe);
        if (appliance == null) return false;

        var operation = ApplianceWorkstation.FromCraft(craftRecipe);
        if (operation == null) return false;

        // Verificar ingredientes
        if (!InventoryManager.Instance.HasIngredients(craftRecipe.requiredIngredients)) return false;

        // Consumir ingredientes
        InventoryManager.Instance.ConsumeIngredients(craftRecipe.requiredIngredients);

        // Solicitar crafting
        bool requested = actor.RequestAppliance(appliance, operation);
        if (!requested) return false;

        return true;
    }

    /// <summary>
    /// Busca una estación de cocción libre compatible con la receta.
    /// </summary>
    private CookingStation FindFreeStationForRecipe(RecipeSO recipe)
    {
        if (CookingStation.allActiveStations == null) return null;
        foreach (var station in CookingStation.allActiveStations)
        {
            if (station == null || !station.isActiveAndEnabled) continue;
            if (station.currentState == StationState.Idle && station.TaskOwner == null && !station.AwaitingSurface)
            {
                if (station.CanCook(recipe, out _))
                    return station;
            }
        }
        return null;
    }

    /// <summary>
    /// Busca un electrodoméstico libre compatible con la receta de crafting.
    /// </summary>
    private ApplianceWorkstation FindFreeApplianceForCraft(CraftingRecipeSO craft)
    {
        if (ApplianceWorkstation.Active == null) return null;
        foreach (var appliance in ApplianceWorkstation.Active)
        {
            if (appliance == null || !appliance.isActiveAndEnabled || appliance.Object == null) continue;
            if (appliance.State == StationState.Idle && appliance.AcceptsCraft(craft))
                return appliance;
        }
        return null;
    }

        private CookingStation FindStationWithReadyDish()
        {
            if (CookingStation.allActiveStations == null) return null;
            foreach (var st in CookingStation.allActiveStations)
            {
                if (st != null && st.isActiveAndEnabled && st.currentState == StationState.DishReady && st.TaskOwner == null && st.finishedDish != null)
                {
                    return st;
                }
            }
            return null;
        }

        private ApplianceWorkstation FindApplianceWithReadyOutput()
        {
            if (ApplianceWorkstation.Active == null) return null;
            foreach (var ap in ApplianceWorkstation.Active)
            {
                if (ap != null && ap.isActiveAndEnabled && ap.Object != null && ap.Object.isActiveAndEnabled &&
                    ap.State == StationState.DishReady && ap.TaskOwner == null && ap.CurrentOperation != null)
                {
                    return ap;
                }
            }
            return null;
        }

        /// <summary>
        /// Recetas pedidas por comensales que siguen esperando comida (mesas activas y respaldo de CustomerManager).
        /// </summary>
        private List<RecipeSO> CollectWaitingRecipes()
        {
            List<RecipeSO> waitingRecipes = new List<RecipeSO>();
            List<Table.DinerOrderInfo> waitingOrders = new List<Table.DinerOrderInfo>();

            // 1. A través de muebles / mesas activas
            if (BuildManager.Instance != null)
            {
                foreach (var obj in BuildManager.Instance.activeFurniture)
                {
                    Table table = obj as Table;
                    if (table == null || (table.tableState != TableState.WaitingFood && table.tableState != TableState.Occupied && table.tableState != TableState.Eating)) continue;

                    if (table.pendingDinerOrders != null && table.pendingDinerOrders.Count > 0)
                    {
                        foreach (var diner in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(diner)) waitingOrders.Add(diner);
                        }
                    }
                    else if (table.currentOrder != null && table.servedDish == null)
                    {
                        if (!waitingRecipes.Contains(table.currentOrder)) waitingRecipes.Add(table.currentOrder);
                    }
                }
            }

            // 2. A través de CustomerManager por respaldo
            WorkerOrderPriority.Sort(waitingOrders);
            foreach (var order in waitingOrders)
            {
                if (order != null && order.recipe != null)
                {
                    waitingRecipes.Add(order.recipe);
                }
            }

            if (CustomerManager.Instance != null && CustomerManager.Instance.activeCustomers != null)
            {
                var fallbackCustomers = new List<CustomerController>();
                foreach (var cust in CustomerManager.Instance.activeCustomers)
                {
                    if (cust != null && cust.currentState == CustomerState.WaitingForFood && cust.orderedDish != null)
                        fallbackCustomers.Add(cust);
                }

                fallbackCustomers.Sort((left, right) =>
                {
                    float leftRatio = left.maxPatience > 0f ? left.currentPatience / left.maxPatience : 0f;
                    float rightRatio = right.maxPatience > 0f ? right.currentPatience / right.maxPatience : 0f;
                    return leftRatio.CompareTo(rightRatio);
                });

                foreach (var customer in fallbackCustomers)
                {
                    if (!waitingRecipes.Contains(customer.orderedDish)) waitingRecipes.Add(customer.orderedDish);
                }
            }

            return waitingRecipes;
        }

        private bool FindCustomerOrderToCook(out CookingStation stationToCook, out RecipeSO recipeToCook)
        {
            stationToCook = null;
            recipeToCook = null;

            if (BuildManager.Instance == null || CookingStation.allActiveStations == null || CookingStation.allActiveStations.Count == 0) return false;

            List<RecipeSO> waitingRecipes = CollectWaitingRecipes();
            if (waitingRecipes.Count == 0) return false;

            foreach (var recipe in waitingRecipes)
            {
                if (recipe == null) continue;

                // Si ya está listo en el mostrador, no es necesario volver a cocinarlo
                if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.FindMatchingDish(recipe) != null) continue;

                // Si ya se está cocinando o preparando en alguna estación, esperar a que termine
                bool alreadyCooking = false;
                foreach (var st in CookingStation.allActiveStations)
                {
                    if (st != null && (st.currentState == StationState.Cooking || st.currentState == StationState.Preparing || st.currentState == StationState.DishReady))
                    {
                        if (st.currentRecipe != null && st.currentRecipe.recipeID == recipe.recipeID)
                        {
                            alreadyCooking = true;
                            break;
                        }
                    }
                }
                if (alreadyCooking) continue;

                // Buscar una estación libre que pueda cocinar esta receta
                foreach (var st in CookingStation.allActiveStations)
                {
                    if (st != null && st.isActiveAndEnabled && st.currentState == StationState.Idle && st.TaskOwner == null && !st.AwaitingSurface)
                    {
                        if (st.CanCook(recipe, out _))
                        {
                            stationToCook = st;
                            recipeToCook = recipe;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private bool FindMatchingOrderAndDish(out Table matchingTable, out DishInstance matchingDish, out Table.DinerOrderInfo matchingDiner)
        {
            matchingTable = null;
            matchingDish = null;
            matchingDiner = null;

            if (BuildManager.Instance == null || DeliveryCounter.Instance == null) return false;

            Table.DinerOrderInfo bestOrder = null;
            Table bestTable = null;
            DishInstance bestDish = null;
            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table table = obj as Table;
                if (table != null && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied || table.tableState == TableState.Eating))
                {
                    if (table.pendingDinerOrders != null && table.pendingDinerOrders.Count > 0)
                    {
                        foreach (var dinerOrder in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(dinerOrder))
                            {
                                DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(dinerOrder.recipe);
                                if (readyDish != null && !readyDish.isReserved &&
                                    (bestOrder == null || WorkerOrderPriority.Compare(dinerOrder, bestOrder) < 0))
                                {
                                    bestTable = table;
                                    bestDish = readyDish;
                                    bestOrder = dinerOrder;
                                }
                            }
                        }
                    }
                    else if (bestOrder == null && table.currentOrder != null && table.servedDish == null &&
                             (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied))
                    {
                        DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(table.currentOrder);
                        if (readyDish != null && !readyDish.isReserved)
                        {
                            bestTable = table;
                            bestDish = readyDish;
                        }
                    }
                }
            }

            matchingTable = bestTable;
            matchingDish = bestDish;
            matchingDiner = bestOrder;
            return bestDish != null;
        }

        private Table FindDirtyTable()
        {
            if (BuildManager.Instance == null) return null;

            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table table = obj as Table;
                if (table != null && (table.tableState == TableState.Dirty || table.needsCleaning) && !table.isCleaningReserved)
                {
                    return table;
                }
            }

            return null;
        }

        private IEnumerator DeliveryTaskRoutine(Table targetTable, DishInstance targetDish, Table.DinerOrderInfo targetDinerOrder = null)
        {
            // 1. Walk to Delivery Counter
            currentState = WorkerState.WalkingToCounter;
            bool reachedCounter = false;
            yield return StartCoroutine(WalkToRoutine(DeliveryCounter.Instance.gridPosition, success => reachedCounter = success));

            if (!reachedCounter)
            {
                if (targetDish != null) targetDish.isReserved = false;
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
                currentlyReservedDish = null;
                currentlyReservedDinerOrder = null;
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            // 2. Pick up specific matching dish
            currentState = WorkerState.PickingDish;
            carryingDish = DeliveryCounter.Instance.TakeSpecificDish(targetDish);
            if (carryingDish == null)
            {
                // If dish is no longer available, cleanly return to idle without picking wrong order
                if (targetDish != null) targetDish.isReserved = false;
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
                currentlyReservedDish = null;
                currentlyReservedDinerOrder = null;
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            if (animator != null && animator.enabled)
            {
                animator.SetTrigger("Pickup");
                animator.SetBool("IsCarrying", true);
            }

            carryingDish.isReserved = false;
            currentlyReservedDish = null; // Handled directly via carryingDish now
            carryingDish.transform.SetParent(carrySocket != null ? carrySocket : transform);
            carryingDish.transform.localPosition = carrySocket != null ? Vector3.zero : new Vector3(0f, 0.4f, 0f);
            carryingDish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.Carried);

            // El pedido puede caducar mientras el ayudante llega al mostrador. No
            // transportar un plato que ya no tiene una reserva/cliente valido.
            if (!IsDeliveryOrderStillValid(targetTable, targetDinerOrder))
            {
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
                if (!TryPreserveCarriedDish())
                    yield return StartCoroutine(ReturnDishRoutine());
                else
                    FinishTaskAtIdle();
                yield break;
            }

            // 3. Deliver to Table
            currentState = WorkerState.DeliveringToTable;
            bool reachedTable = false;
            yield return StartCoroutine(WalkToRoutine(targetTable.gridPosition, success => reachedTable = success));

            if (!reachedTable)
            {
                Debug.LogWarning($"[WorkerController] No pudo alcanzar la mesa en {targetTable.gridPosition}. Devolviendo plato al mostrador.");
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
                yield return StartCoroutine(ReturnDishRoutine());
                yield break;
            }

            // Encontrar el comensal específico al que le corresponde el plato
            CustomerController targetCustomer = null;
            Table.DinerOrderInfo matchingDinerOrder = targetDinerOrder;

            if (matchingDinerOrder != null && matchingDinerOrder.customer != null)
            {
                targetCustomer = matchingDinerOrder.customer;
            }
            else if (targetTable != null && carryingDish != null && carryingDish.recipeData != null)
            {
                matchingDinerOrder = targetTable.FindUnreservedOrderForRecipe(carryingDish.recipeData) 
                                     ?? targetTable.FindPendingOrderForRecipe(carryingDish.recipeData);
                if (matchingDinerOrder != null && matchingDinerOrder.customer != null)
                {
                    targetCustomer = matchingDinerOrder.customer;
                }
                else if (targetTable.currentCustomer != null)
                {
                    targetCustomer = targetTable.currentCustomer;
                }
            }

            bool canDeliver = false;
            if (targetCustomer != null && targetCustomer.currentState == CustomerState.WaitingForFood)
            {
                canDeliver = true;
            }

            if (canDeliver)
            {
                bool accepted = targetCustomer.ReceiveDish(carryingDish);
                if (accepted)
                {
                    if (matchingDinerOrder != null)
                    {
                        targetTable.FulfillDinerOrder(matchingDinerOrder, carryingDish);
                        if (currentlyReservedDinerOrder == matchingDinerOrder)
                            currentlyReservedDinerOrder = null;
                    }

                    if (animator != null && animator.enabled)
                    {
                        animator.SetTrigger("Serve");
                        animator.SetBool("IsCarrying", false);
                    }
                    GameEvents.TriggerDishDelivered(carryingDish, targetTable);
                    carryingDish = null;
                }
            }

            if (carryingDish != null)
            {
                // Customer despawned, table empty, wrong order, or rejected:
                // Safely return to counter / wait for counter space
                if (matchingDinerOrder != null) matchingDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
                Debug.LogWarning("[WorkerController] Cliente no disponible o pedido inválido. Liberando reserva y conservando el plato preparado.");
                if (!TryPreserveCarriedDish())
                    yield return StartCoroutine(ReturnDishRoutine());
                else
                    FinishTaskAtIdle();
                yield break;
            }

            // 4. Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
            currentState = WorkerState.Idle;
            activeTaskRoutine = null;
        }

        private IEnumerator ReturnDishRoutine()
        {
            currentState = WorkerState.ReturningDish;

            while (carryingDish != null)
            {
                if (DeliveryCounter.Instance != null)
                {
                    bool reachedCounter = false;
                    yield return StartCoroutine(WalkToRoutine(DeliveryCounter.Instance.gridPosition, success => reachedCounter = success));

                    if (reachedCounter && DeliveryCounter.Instance.HasSpace())
                    {
                        carryingDish.isReserved = false;
                        DeliveryCounter.Instance.AddDish(carryingDish);
                        carryingDish = null;
                        break;
                    }
                }

                // If counter is full or counter not reached, wait in WaitingCounterSpace and retry
                currentState = WorkerState.WaitingCounterSpace;
                yield return new WaitForSeconds(1.0f);
                currentState = WorkerState.ReturningDish;
            }

            // Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
            currentState = WorkerState.Idle;
            activeTaskRoutine = null;
        }

        private static bool IsDeliveryOrderStillValid(Table table, Table.DinerOrderInfo order)
        {
            if (table == null || order == null || order.customer == null || order.recipe == null) return false;
            return order.customer.currentState == CustomerState.WaitingForFood;
        }

        private bool TryPreserveCarriedDish()
        {
            if (carryingDish == null || PreservationManager.Instance == null) return false;
            carryingDish.isReserved = false;
            bool stored = PreservationManager.Instance.StorePreparedDish(carryingDish, false);
            if (!stored) return false;

            carryingDish = null;
            if (animator != null && animator.enabled) animator.SetBool("IsCarrying", false);
            return true;
        }

        private void FinishTaskAtIdle()
        {
            currentState = WorkerState.Idle;
            activeTaskRoutine = null;
        }

        private IEnumerator CleaningTaskRoutine(Table targetTable)
        {
            currentState = WorkerState.WalkingToDirtyTable;

            bool reached = false;
            yield return StartCoroutine(WalkToRoutine(targetTable.gridPosition, success => reached = success));

            if (!reached)
            {
                // Abort cleaning if table unreachable
                if (targetTable != null) targetTable.isCleaningReserved = false;
                currentlyReservedTable = null;
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            // Si la mesa fue limpiada manualmente por el jugador o destruida mientras caminaba:
            if (targetTable == null || (!targetTable.needsCleaning && targetTable.tableState != TableState.Dirty))
            {
                currentlyReservedTable = null;
                currentState = WorkerState.ReturningToIdle;
                yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            // Cleaning in progress once reached
            targetTable.StartCleaning();
            currentState = WorkerState.Cleaning;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", true);
            yield return new WaitForSeconds(cleanDuration);
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);

            targetTable.FinishCleaning();
            currentlyReservedTable = null;

            // Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
            currentState = WorkerState.Idle;
            activeTaskRoutine = null;
        }

        /// <summary>
        /// Notifica a todos los ayudantes activos que el jugador está interactuando con un cliente o mesa,
        /// cancelando de inmediato cualquier desplazamiento o comanda que intentaran tomar.
        /// </summary>
        public static void NotifyPlayerAttending(CustomerController customer, Table table)
        {
            var workers = UnityEngine.Object.FindObjectsByType<WorkerController>(FindObjectsSortMode.None);
            for (int i = 0; i < workers.Length; i++)
            {
                if (workers[i] != null)
                {
                    workers[i].CancelOrderTakingIfTargeting(table, customer);
                }
            }
        }

        public void CancelOrderTakingIfTargeting(Table table, CustomerController customer)
        {
            if (currentState == WorkerState.WalkingToTakeOrder || currentState == WorkerState.TakingOrder)
            {
                bool matchesTable = (table != null && currentlyReservedTable == table) ||
                                    (customer != null && customer.assignedTable != null && currentlyReservedTable == customer.assignedTable);
                bool matchesCustomer = (customer != null && (currentlyTargetedCustomer == customer ||
                    (currentlyReservedTable != null && (currentlyReservedTable.currentCustomer == customer ||
                    (currentlyReservedTable.currentParty != null && currentlyReservedTable.currentParty.members != null && currentlyReservedTable.currentParty.members.Contains(customer))))));

                if (matchesTable || matchesCustomer)
                {
                    if (activeTaskRoutine != null)
                    {
                        StopCoroutine(activeTaskRoutine);
                        activeTaskRoutine = null;
                    }
                    if (currentlyReservedTable != null)
                    {
                        currentlyReservedTable.isOrderTakingReserved = false;
                        currentlyReservedTable = null;
                    }
                    currentlyTargetedCustomer = null;
                    if (animator != null && animator.enabled)
                    {
                        animator.SetBool("IsThinking", false);
                        animator.SetBool("IsWalking", false);
                    }
                    currentState = WorkerState.Idle;
                    ReportBlockReason(BlockReason.None, "Cedido al usuario/jugador");
                }
            }
        }

        private bool FindTableNeedingOrderTaking(out Table targetTable, out CustomerController targetCustomer)
        {
            targetTable = null;
            targetCustomer = null;

            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var item in BuildManager.Instance.activeFurniture)
                {
                    if (item is Table table && table != null)
                    {
                        // Directiva expresa: si el jugador está viendo o atendiendo a la mesa o cliente, el ayudante no interviene
                        if (!table.isCleaningReserved && !table.isOrderTakingReserved && !table.HasPlayerFocus && table.HasPendingOrderToTake)
                        {
                            var cust = table.GetCustomerWaitingForOrderTaking();
                            if (cust != null && !cust.HasPlayerFocus)
                            {
                                targetTable = table;
                                targetCustomer = cust;
                                return true;
                            }
                        }
                    }
                }
            }

            Table[] sceneTables = Object.FindObjectsByType<Table>();
            foreach (var table in sceneTables)
            {
                if (table != null && !table.isCleaningReserved && !table.isOrderTakingReserved && !table.HasPlayerFocus && table.HasPendingOrderToTake)
                {
                    var cust = table.GetCustomerWaitingForOrderTaking();
                    if (cust != null && !cust.HasPlayerFocus)
                    {
                        targetTable = table;
                        targetCustomer = cust;
                        return true;
                    }
                }
            }

            return false;
        }

        private IEnumerator TakeOrderTaskRoutine(Table targetTable, CustomerController targetCustomer)
        {
            currentlyTargetedCustomer = targetCustomer;
            currentState = WorkerState.WalkingToTakeOrder;

            bool reached = false;
            yield return StartCoroutine(WalkToRoutine(targetTable.gridPosition, success => reached = success));

            if (!reached)
            {
                if (targetTable != null) targetTable.isOrderTakingReserved = false;
                currentlyReservedTable = null;
                currentlyTargetedCustomer = null;
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            // Comprobar si el jugador tomó el foco o el cliente/mesa está siendo visto/atendido por el usuario
            if (targetTable == null || targetCustomer == null || targetTable.HasPlayerFocus || targetCustomer.HasPlayerFocus || targetCustomer.currentState != CustomerState.WaitingForOrderTaking)
            {
                if (targetTable != null) targetTable.isOrderTakingReserved = false;
                currentlyReservedTable = null;
                currentlyTargetedCustomer = null;
                currentState = WorkerState.ReturningToIdle;
                yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            currentState = WorkerState.TakingOrder;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", true);
            yield return new WaitForSeconds(0.8f);
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);

            // Comprobación defensiva final antes de confirmar:
            if (targetCustomer.HasPlayerFocus || (targetTable != null && targetTable.HasPlayerFocus))
            {
                if (targetTable != null) targetTable.isOrderTakingReserved = false;
                currentlyReservedTable = null;
                currentlyTargetedCustomer = null;
                currentState = WorkerState.ReturningToIdle;
                yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
                currentState = WorkerState.Idle;
                activeTaskRoutine = null;
                yield break;
            }

            targetCustomer.ConfirmOrderTaken(this);
            if (targetTable != null) targetTable.isOrderTakingReserved = false;
            currentlyReservedTable = null;
            currentlyTargetedCustomer = null;

            currentState = WorkerState.ReturningToIdle;
            yield return StartCoroutine(WalkToRoutine(idleGridPos, null));
            currentState = WorkerState.Idle;
            activeTaskRoutine = null;
        }

        private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete)
        {
            if (GridManager.Instance == null)
            {
                onComplete?.Invoke(false);
                yield break;
            }

            EnsureNavigationPhysics();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = true;

            const int maxReplans = 3;
            for (int replan = 0; replan <= maxReplans; replan++)
            {
                if (GridManager.Instance == null)
                {
                    ReleaseReservations();
                    onComplete?.Invoke(false);
                    yield break;
                }

                Vector2Int startGrid = GridManager.Instance.WorldToGrid(transform.position);
                List<Vector2Int> path = GridPathfinding.FindPath(startGrid, targetGrid);
                if (path == null)
                {
                    Debug.LogWarning($"[WorkerController] No se encontró ruta transitable desde {startGrid} hasta {targetGrid}. Tarea cancelada sin teletransporte.");
                    ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
                    ReleaseReservations();
                    onComplete?.Invoke(false);
                    yield break;
                }
                if (path.Count == 0)
                {
                    onComplete?.Invoke(true);
                    yield break;
                }

                bool layoutChanged = false;
                for (int i = 0; i < path.Count; i++)
                {
                    Vector2Int step = path[i];
                    if (!GridManager.Instance.IsWalkable(step.x, step.y))
                    {
                        layoutChanged = true;
                        break;
                    }

                    Vector3 targetWorld = GridManager.Instance.GridToWorld(step);
                    float stalledFor = 0f;
                    Vector2 prevPos = rb != null ? rb.position : (Vector2)transform.position;

                    while ((rb != null ? Vector2.Distance(rb.position, targetWorld) : Vector3.Distance(transform.position, targetWorld)) > 0.08f)
                    {
                        if (!GridManager.Instance.IsWalkable(step.x, step.y))
                        {
                            layoutChanged = true;
                            break;
                        }

                        Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
                        Vector3 moveDir = ((Vector3)targetWorld - (Vector3)currentPos).normalized;
                        float actualSpeed = GetEffectiveMoveSpeed();

                        if (rb != null)
                        {
                            Vector2 next = Vector2.MoveTowards(rb.position, targetWorld, actualSpeed * Time.fixedDeltaTime);
                            rb.MovePosition(next);
                            yield return new WaitForFixedUpdate();

                            if (Vector2.Distance(prevPos, rb.position) < 0.003f)
                                stalledFor += Time.fixedDeltaTime;
                            else
                                stalledFor = 0f;
                            prevPos = rb.position;

                            if (stalledFor >= 0.8f)
                            {
                                ReportBlockReason(BlockReason.PathBlocked, $"Obstáculo en casilla {step}");
                                layoutChanged = true;
                                break;
                            }
                        }
                        else
                        {
                            transform.position = Vector3.MoveTowards(transform.position, targetWorld, actualSpeed * Time.deltaTime);
                            yield return null;
                        }

                        if (animator != null && animator.enabled)
                        {
                            if (characterRenderer != null && characterRenderer.flipX) characterRenderer.flipX = false;
                            if (moveDir.sqrMagnitude > 0.01f)
                            {
                                float ax = Mathf.Abs(moveDir.x);
                                float ay = Mathf.Abs(moveDir.y);
                                float dirX = (ax >= ay) ? (moveDir.x > 0 ? 1f : -1f) : 0f;
                                float dirY = (ax < ay) ? (moveDir.y > 0 ? 1f : -1f) : 0f;
                                animator.SetFloat("MoveX", dirX);
                                animator.SetFloat("MoveY", dirY);
                                animator.SetFloat("Speed", 1f);
                            }
                            animator.SetBool("IsCarrying", carryingDish != null);
                        }
                        else if (characterRenderer != null && (targetWorld.x - transform.position.x) != 0)
                        {
                            characterRenderer.flipX = (targetWorld.x - transform.position.x) < 0;
                        }
                    }

                    if (layoutChanged) break;
                }

                if (!layoutChanged)
                {
                    if (animator != null && animator.enabled)
                    {
                        animator.SetFloat("Speed", 0f);
                        animator.SetBool("IsCarrying", carryingDish != null);
                    }
                    onComplete?.Invoke(true);
                    yield break;
                }

                // Espera temporal para que obstáculos dinámicos (clientes/ayudantes) despejen el paso
                yield return new WaitForSeconds(0.3f);
            }

            Debug.LogWarning($"[WorkerController] Ruta bloqueada permanentemente hasta {targetGrid}; tarea cancelada de forma segura sin teletransporte.");
            ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
            ReleaseReservations();
            onComplete?.Invoke(false);
        }
    }
}

