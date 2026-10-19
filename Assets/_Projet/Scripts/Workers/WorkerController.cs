using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;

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
        ReturningToIdle
    }

    public class WorkerController : MonoBehaviour
    {
        [Header("Worker Profile")]
        public WorkerSO workerData;
        public WorkerState currentState = WorkerState.Idle;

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
        private bool kitchenControlled;
        private float nextAutonomousProductionTime;
        public bool IsAvailableForKitchenCommand => !kitchenControlled && currentState == WorkerState.Idle && activeTaskRoutine == null && carryingDish == null;
        public void SetKitchenControl(bool controlled) => kitchenControlled = controlled;

        private void Awake()
        {
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
            if (GetComponent<KitchenActor>() == null) gameObject.AddComponent<KitchenActor>();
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
            if (currentlyReservedTable != null)
            {
                currentlyReservedTable.isCleaningReserved = false;
                currentlyReservedTable = null;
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
            idleGridPos = GridManager.Instance != null ? GridManager.Instance.WorldToGrid(transform.position) : Vector2Int.zero;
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
            // PRIORITY 1: Find a ready dish that matches a customer's waiting order
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes.Count > 0)
            {
                if (FindMatchingOrderAndDish(out Table waitingTable, out DishInstance matchingDish, out Table.DinerOrderInfo matchingDiner))
                {
                    matchingDish.isReserved = true;
                    currentlyReservedDish = matchingDish;
                    if (matchingDiner != null)
                    {
                        matchingDiner.isDeliveryReserved = true;
                    }
                    if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
                    activeTaskRoutine = StartCoroutine(DeliveryTaskRoutine(waitingTable, matchingDish, matchingDiner));
                    return;
                }
            }

            // PRIORITY 2: Recoger platillo o elaboración recién terminada (platos al mostrador, elaboraciones al inventario)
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
            }

            // PRIORITY 2b: Recoger resultados listos de electrodomésticos (elaboraciones y platos)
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
                }
            }

            // PRIORITY 3: Limpiar mesa sucia
            Table dirtyTable = FindDirtyTable();
            if (dirtyTable != null)
            {
                dirtyTable.isCleaningReserved = true;
                currentlyReservedTable = dirtyTable;
                if (activeTaskRoutine != null) StopCoroutine(activeTaskRoutine);
                activeTaskRoutine = StartCoroutine(CleaningTaskRoutine(dirtyTable));
                return;
            }

            // PRIORITY 4: Cocinar platillo para cliente que espera si no está ya preparado
            if (FindCustomerOrderToCook(out CookingStation stationToCook, out RecipeSO recipeToCook))
            {
                var actor = GetComponent<KitchenActor>();
                if (actor != null && actor.RequestCook(stationToCook, recipeToCook))
                {
                    return;
                }
            }

            // PRIORITY 5: Abastecerse físicamente del almacenamiento para desbloquear pedidos en espera
            // (retirar del refrigerador/congelador, convertir variantes, elaborar en electrodomésticos
            // o cocinar preparaciones intermedias). Un solo paso por ciclo para no saturar la cola.
            if (Time.time >= nextAutonomousProductionTime)
            {
                nextAutonomousProductionTime = Time.time + 1f;
                List<RecipeSO> waitingRecipes = CollectWaitingRecipes();
                var actor = GetComponent<KitchenActor>();
                if (waitingRecipes.Count > 0 && actor != null &&
                    WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waitingRecipes))
                {
                    return;
                }
            }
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
                            if (diner != null && !diner.isServed && !diner.isDeliveryReserved && diner.recipe != null &&
                                diner.customer != null && diner.customer.currentState == CustomerState.WaitingForFood)
                            {
                                if (!waitingRecipes.Contains(diner.recipe)) waitingRecipes.Add(diner.recipe);
                            }
                        }
                    }
                    else if (table.currentOrder != null && table.servedDish == null)
                    {
                        if (!waitingRecipes.Contains(table.currentOrder)) waitingRecipes.Add(table.currentOrder);
                    }
                }
            }

            // 2. A través de CustomerManager por respaldo
            if (CustomerManager.Instance != null && CustomerManager.Instance.activeCustomers != null)
            {
                foreach (var cust in CustomerManager.Instance.activeCustomers)
                {
                    if (cust != null && cust.currentState == CustomerState.WaitingForFood && cust.orderedDish != null)
                    {
                        if (!waitingRecipes.Contains(cust.orderedDish)) waitingRecipes.Add(cust.orderedDish);
                    }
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

            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table table = obj as Table;
                if (table != null && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied || table.tableState == TableState.Eating))
                {
                    if (table.pendingDinerOrders != null && table.pendingDinerOrders.Count > 0)
                    {
                        foreach (var dinerOrder in table.pendingDinerOrders)
                        {
                            if (dinerOrder != null && !dinerOrder.isServed && !dinerOrder.isDeliveryReserved && dinerOrder.recipe != null &&
                                dinerOrder.customer != null && dinerOrder.customer.currentState == CustomerState.WaitingForFood)
                            {
                                DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(dinerOrder.recipe);
                                if (readyDish != null && !readyDish.isReserved)
                                {
                                    matchingTable = table;
                                    matchingDish = readyDish;
                                    matchingDiner = dinerOrder;
                                    return true;
                                }
                            }
                        }
                    }
                    else if (table.currentOrder != null && table.servedDish == null && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied))
                    {
                        DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(table.currentOrder);
                        if (readyDish != null && !readyDish.isReserved)
                        {
                            matchingTable = table;
                            matchingDish = readyDish;
                            return true;
                        }
                    }
                }
            }

            return false;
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

            // 3. Deliver to Table
            currentState = WorkerState.DeliveringToTable;
            bool reachedTable = false;
            yield return StartCoroutine(WalkToRoutine(targetTable.gridPosition, success => reachedTable = success));

            if (!reachedTable)
            {
                Debug.LogWarning($"[WorkerController] No pudo alcanzar la mesa en {targetTable.gridPosition}. Devolviendo plato al mostrador.");
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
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
                Debug.LogWarning("[WorkerController] Cliente no disponible o pedido inválido al llegar a la mesa. Devolviendo plato al mostrador.");
                yield return StartCoroutine(ReturnDishRoutine());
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

        private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete)
        {
            Vector2Int startGrid = GridManager.Instance != null ? GridManager.Instance.WorldToGrid(transform.position) : Vector2Int.zero;
            List<Vector2Int> path = GridPathfinding.FindPath(startGrid, targetGrid);

            if (path == null)
            {
                Debug.LogWarning($"[WorkerController] No se encontró ruta transitable desde {startGrid} hasta {targetGrid}. Tarea cancelada sin teletransporte.");
                onComplete?.Invoke(false);
                yield break;
            }

            if (path.Count == 0)
            {
                // F16: Ya se encuentra en el destino o en la casilla de interacción
                onComplete?.Invoke(true);
                yield break;
            }

            for (int i = 0; i < path.Count; i++)
            {
                Vector3 targetWorld = GridManager.Instance.GridToWorld(path[i]);
                while (Vector3.Distance(transform.position, targetWorld) > 0.05f)
                {
                    Vector3 moveDir = (targetWorld - transform.position).normalized;
                    float actualSpeed = moveSpeed * VillaDelChef.Managers.FrenzyManager.WorkerSpeedMultiplier;
                    transform.position = Vector3.MoveTowards(transform.position, targetWorld, actualSpeed * Time.deltaTime);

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
                    yield return null;
                }
            }

            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsCarrying", carryingDish != null);
            }

            onComplete?.Invoke(true);
        }
    }
}

