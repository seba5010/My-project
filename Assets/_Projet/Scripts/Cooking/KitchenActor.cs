using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.Cooking
{
    // Exclusive command channel shared by chef and helpers. Existing waiter AI stays in place.
    public class KitchenActor : MonoBehaviour
    {
        private static readonly WaitForSeconds Wait450ms = new WaitForSeconds(0.45f);
        private static readonly WaitForSeconds Wait350ms = new WaitForSeconds(0.35f);

        public static readonly List<KitchenActor> ActiveActors = new List<KitchenActor>();
        private static readonly HashSet<KitchenActor> suspendedCarriers = new HashSet<KitchenActor>();
        // Instrucción de espera reutilizable: `new WaitForFixedUpdate()` por paso físico generaba
        // basura en cada frame de cada actor caminando (QA_RENDIMIENTO_FRAME).
        private static readonly WaitForFixedUpdate _waitForFixedUpdate = new WaitForFixedUpdate();
        public static KitchenActor Selected { get; private set; }
        private static KitchenActor playerActor;
        public static KitchenActor DefaultActor
        {
            get
            {
                if (Selected != null && Selected.isActiveAndEnabled) return Selected;
                var chef = PlayerController.Instance;
                if (chef == null) return null;
                if (playerActor == null || playerActor.gameObject != chef.gameObject)
                    chef.TryGetComponent(out playerActor);
                return playerActor;
            }
        }
        public DishInstance CarriedDish { get; private set; }
        public bool IsBusy { get; private set; }
        internal bool IsHelper => worker != null || (player == null && GetComponent<WorkerController>() != null);
        public string Role => IsHelper ? "Ayudante" : "Chef";
        public string Status { get; private set; } = "Disponible";
        private PlayerController player;
        private WorkerController worker;
        private SpriteRenderer playerSpriteRenderer;
        private Animator animator;
        private Rigidbody2D body;
        private Coroutine routine;
        private CookingStation station;
        private ApplianceWorkstation appliance;
        private DishInstance applianceReservedDish;
        private DishInstance dishBeingStored;
        private GameObject ingredientCarryVisual;
        private SpriteRenderer ingredientCarryRenderer;
        private GameObject toolVisual;
        private SpriteRenderer cachedToolRenderer;
        private KitchenToolSO displayedTool;
        private RuntimeAnimatorController cachedAnimCtrl;
        private readonly Dictionary<(int, AnimatorControllerParameterType), bool> paramCache = new Dictionary<(int, AnimatorControllerParameterType), bool>();
        private DeliveryCounter reservedCounter;
        private Table servingTable;
        private Table.DinerOrderInfo servingOrder;
        private CustomerController servingCustomer;
        private DishInstance servingReservedDish;
        internal bool OwnsDishReservation(DishInstance dish) =>
            dish != null && (servingReservedDish == dish || applianceReservedDish == dish);
        private string servingRecipeID;
        private bool playerWasEnabled;
        private bool walkSucceeded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { ActiveActors.Clear(); suspendedCarriers.Clear(); Selected = playerActor = null; }
        private void Awake()
        {
            player = GetComponent<PlayerController>(); worker = GetComponent<WorkerController>();
            playerSpriteRenderer = GetComponent<SpriteRenderer>();
            animator = GetComponent<Animator>(); body = GetComponent<Rigidbody2D>();
            if (worker != null && GetComponentInChildren<Collider2D>() == null)
            {
                var hit = gameObject.AddComponent<CircleCollider2D>(); hit.isTrigger = true;
                hit.radius = 0.35f / Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            }
        }
        private void OnEnable()
        {
            if (!ActiveActors.Contains(this)) ActiveActors.Add(this);
            if (suspendedCarriers.Remove(this) && worker != null) worker.SetKitchenControl(CarriedDish != null);
        }
        private void OnDestroy()
        {
            suspendedCarriers.Remove(this);
            // El utensilio puede quedar parentado a una estación; al destruir el actor
            // se elimina para no dejar un GO huérfano oculto en la estación.
            if (toolVisual != null)
            {
                if (Application.isPlaying) Destroy(toolVisual);
                else DestroyImmediate(toolVisual);
                toolVisual = null;
                cachedToolRenderer = null;
            }
        }
        private void OnDisable()
        {
            CancelTask();
            // Incluso ForceAddOverflowDish cambia el padre al alinear el mostrador.
            // Conservar el plato en el guardado hasta que termine la desactivación.
            if (CarriedDish != null)
            {
                suspendedCarriers.Add(this);
                var counter = DeliveryCounter.Instance;
                if (Application.isPlaying && !RuntimeLifecycle.IsQuitting && counter != null && counter.isActiveAndEnabled)
                    counter.StartCoroutine(ReturnAfterDisable(counter));
            }
            if (worker != null) worker.SetKitchenControl(false);
            ActiveActors.Remove(this); if (Selected == this) Selected = null;
        }
        private IEnumerator ReturnAfterDisable(DeliveryCounter counter)
        {
            yield return null;
            if (this == null || isActiveAndEnabled || !suspendedCarriers.Contains(this)) yield break;
            ReturnCarriedDish(counter);
        }

        internal void ReturnCarriedDish(DeliveryCounter counter)
        {
            if (CarriedDish == null || DiscardExpiredDish() || counter == null || !counter.isActiveAndEnabled) return;
            suspendedCarriers.Remove(this);
            var dish = CarriedDish;
            CarriedDish = null;
            if (!counter.AddDish(dish)) counter.ForceAddOverflowDish(dish);
            Status = "Disponible";
            SetBool("IsCarrying", false);
            if (SaveManager.ExistingInstance != null) SaveManager.ExistingInstance.MarkDirty();
        }
        public void Select()
        {
            Selected = this;
            if (worker != null)
            {
                if (WorkerController.ShowHelperBubbles)
                {
                    if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowSuccess($"{Role} seleccionado. Toca una estación o el mesón", transform.position + Vector3.up);
                }
                else
                {
                    HUDController.NotifyPlayer("Seleccionaste a tu ayudante. Toca una estación o el mesón para asignarle una tarea.");
                }
                return;
            }
            if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.ShowSuccess($"{Role} seleccionado. Toca una estación o el mesón", transform.position + Vector3.up);
        }
        private bool Available => isActiveAndEnabled && !IsBusy && CarriedDish == null &&
            (worker == null || worker.IsAvailableForKitchenCommand);
        private bool Begin(CookingStation target, DishInstance heldDish = null)
        {
            bool storingHeldDish = heldDish != null && heldDish == CarriedDish && isActiveAndEnabled &&
                !IsBusy && heldDish.CanBeStored();
            if (!storingHeldDish && !Available) { Warn("Personaje ocupado"); return false; }
            station = target; IsBusy = true;
            if (worker != null) worker.SetKitchenControl(true);
            if (player != null) { playerWasEnabled = player.enabled; player.enabled = false; }
            return true;
        }
        public bool RequestCook(CookingStation target, RecipeSO recipe)
        {
            if (target == null || !target.CanCook(recipe, out string reason)) { Warn("Estación ocupada, receta bloqueada o faltan ingredientes"); return false; }
            if (!CanReach(target) || !Begin(target)) { Warn("Sin acceso a la estación o personaje ocupado"); return false; }
            if (!target.ReservePreparation(this, recipe)) { FinishTask(); return false; }
            routine = StartCoroutine(PrepareRoutine()); return true;
        }
        private IEnumerator PrepareRoutine()
        {
            try
            {
                Status = "Caminando a la cocina"; yield return WalkTo(station);
                if (!walkSucceeded || station == null) { Warn("No hay ruta a la estación"); yield break; }
                station.ArriveForPreparation(this); Face(station.transform.position - transform.position);
                ShowTool(station.DisplayRecipe,station.Action,station.rotationDegrees);
                Status = "Toca los ingredientes sobre la estación"; SetBool("IsCooking", true);
                float idleTimeout = 0f;
                while (station != null && station.currentState == StationState.Preparing && station.PreparationStep < station.PreparationStepCount)
                {
                    idleTimeout += Time.deltaTime;
                    if (idleTimeout >= 90f || (BuildManager.Instance != null && BuildManager.Instance.isBuildMode)) yield break;
                    if (!AtInteractionPoint(station)) { Warn("La estación se movió. Vuelve a iniciar"); yield break; }
                    
                    // Si el actor es el ayudante (IA), avanza los pasos automáticamente de forma natural
                    if (worker != null && station.IsPreparingAtStation)
                    {
                        yield return Wait450ms;
                        if (station != null && station.currentState == StationState.Preparing)
                        {
                            station.AdvancePreparation(station.PreparationStep);
                        }
                        continue;
                    }

                    yield return null;
                }
                if (station != null && !station.CommitCooking(this)) Warn("Los ingredientes cambiaron; vuelve a elegir la receta");
            }
            finally { FinishTask(); }
        }
        // Tareas que el jugador pidió mientras el chef estaba ocupado. Se hacen en orden al terminar.
        private const int MaxQueuedTasks = 3;
        private readonly List<GridObject> queuedTasks = new List<GridObject>();
        internal int QueuedTaskCount => queuedTasks.Count;

        private bool Enqueue(GridObject target)
        {
            if (worker != null || target == null) return false;
            if (queuedTasks.Contains(target)) return true;
            if (queuedTasks.Count >= MaxQueuedTasks) return false;
            queuedTasks.Add(target);
            return true;
        }

        private bool EnqueueWithNotice(GridObject target)
        {
            if (!Enqueue(target)) return false;
            if (FloatingTextManager.Instance is var notice && notice != null)
                notice.Show("Anotado: sigue esto", target.transform.position + Vector3.up, Color.white);
            return true;
        }

        private void RunQueuedTasks()
        {
            while (!IsBusy && queuedTasks.Count > 0)
            {
                if (CarriedDish != null) return; // con las manos ocupadas espera; lo anotado no se pierde
                if (!isActiveAndEnabled || (BuildManager.Instance != null && BuildManager.Instance.isBuildMode))
                {
                    queuedTasks.Clear();
                    return;
                }
                GridObject next = queuedTasks[0];
                queuedTasks.RemoveAt(0);
                if (next == null || !next.isActiveAndEnabled) continue;
                if (next is Table table)
                {
                    if (TryFindReadyOrder(table, DeliveryCounter.Instance, out _, out _)) RequestServeTable(table);
                }
                else if (next is CookingStation cooked)
                {
                    if (cooked.currentState == StationState.DishReady) TryRequestCollect(cooked, out _);
                }
                else if (next.TryGetComponent(out ApplianceWorkstation prepared) && prepared.State == StationState.DishReady)
                    RequestApplianceCollect(prepared);
            }
        }

        private static bool TableWaitsFor(Table table, RecipeSO recipe)
        {
            if (table == null || recipe == null || table.pendingDinerOrders == null) return false;
            foreach (var order in table.pendingDinerOrders)
                if (order != null && !order.isServed && !order.isDeliveryReserved && order.recipe != null &&
                    order.recipe.recipeID == recipe.recipeID && order.customer != null &&
                    order.customer.currentState == CustomerState.WaitingForFood) return true;
            return false;
        }

        /// <summary>Con el chef ocupado, anota servir esta mesa si su plato ya viene o está en el mesón.</summary>
        public bool TryQueueServe(Table table)
        {
            if (!IsBusy || worker != null || table == null || !table.isActiveAndEnabled) return false;
            bool onTheWay = TableWaitsFor(table, CarriedDish != null ? CarriedDish.recipeData : null) ||
                station != null && station.currentState == StationState.DishReady && TableWaitsFor(table, station.currentRecipe);
            if (!onTheWay && !TryFindReadyOrder(table, DeliveryCounter.Instance, out _, out _)) return false;
            return EnqueueWithNotice(table);
        }

        /// <summary>Un toque en el cliente: retira su plato terminado de la cocina y luego se lo sirve.</summary>
        public bool RequestCollectAndServe(Table table, RecipeSO recipe)
        {
            if (worker != null || table == null || recipe == null || !TableWaitsFor(table, recipe)) return false;
            foreach (var cooked in CookingStation.activeStations)
            {
                if (cooked == null || !cooked.isActiveAndEnabled || cooked.currentState != StationState.DishReady ||
                    cooked.TaskOwner != null || cooked.currentRecipe == null || cooked.currentRecipe.outputIngredient != null ||
                    cooked.currentRecipe.recipeID != recipe.recipeID) continue;
                if (IsBusy) return Enqueue(cooked) && EnqueueWithNotice(table);
                if (!TryRequestCollect(cooked, out _)) continue;
                Enqueue(table);
                return true;
            }
            return false;
        }

        public bool RequestCollect(CookingStation target) => TryRequestCollect(target, out _);

        public bool TryRequestCollect(CookingStation target, out string reason)
        {
            reason = null;
            if (IsBusy && target != null && target != station && target.currentState == StationState.DishReady &&
                target.TaskOwner == null && EnqueueWithNotice(target)) return true;
            var counter = DeliveryCounter.Instance;
            if (target == null || !CanReach(target)) { reason = "Sin acceso a la estación"; return false; }
            if (!Available || !Begin(target)) { reason = "Personaje ocupado"; return false; }
            if((target.currentRecipe != null ? target.currentRecipe.outputIngredient : null)==null)
            {
                if (counter == null || !counter.TryReserveKitchenSlot(this))
                {
                    string remaining = target.CanSpoil ? $" ({Mathf.CeilToInt(Mathf.Max(0, target.GraceSeconds - target.ReadyAge))} s)" : "";
                    FinishTask();
                    reason = counter == null ? "Falta el mostrador" : "Mostrador lleno. Sirve o guarda un plato y vuelve a retirar" + remaining;
                    return false;
                }
                reservedCounter = counter;
            }
            if (!target.ReservePickup(this)) { FinishTask(); reason = "Plato reservado o no disponible"; return false; }
            routine = StartCoroutine(CollectRoutine()); return true;
        }
        private IEnumerator CollectRoutine()
        {
            try
            {
                Status = "Retirando comida"; yield return WalkTo(station);
                if (!walkSucceeded || station == null) yield break;
                var recipe=station.currentRecipe;
                if((recipe != null ? recipe.outputIngredient : null)!=null)
                {
                    if(station.CollectPreparedIngredient(this))
                    {
                        ShowIngredientCarry(recipe.outputIngredient.icon);
                        Trigger("Pickup");if(worker==null){ if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowSuccess($"+{recipe.outputAmount} {recipe.outputIngredient.ingredientName} · Inventario",transform.position+Vector3.up); }
                        yield return Wait350ms;
                    }
                    else if(station!=null&&station.currentState==StationState.DishReady)
                        Warn("Inventario lleno. Libera espacio y vuelve a recoger");
                    yield break;
                }
                if(reservedCounter==null)yield break;
                CarriedDish = station.TakeFinishedDish(this);
                if (CarriedDish == null) { Warn("El plato ya no está disponible o se quemó"); yield break; }
                station = null; AttachDish(); Trigger("Pickup");
                Status = "Llevando al mesón"; yield return WalkTo(reservedCounter);
                if (walkSucceeded && reservedCounter != null && reservedCounter.DepositKitchenDish(this, CarriedDish))
                { CarriedDish = null; Trigger("Serve"); }
                else WarnDepositFailed();
            }
            finally { FinishTask(); }
        }

        public bool RequestServeTable(Table table)
        {
            var counter = DeliveryCounter.Instance;
            if (!Available) { Warn("Personaje ocupado o con un plato: toca el mesón para devolverlo"); return false; }
            if (table == null || !table.isActiveAndEnabled || counter == null ||
                !CanReach(counter) || !CanReach(table))
            { Warn("Sin acceso al mesón o a la mesa"); return false; }

            TryFindReadyOrder(table, counter, out var order, out var dish);
            if (order == null) { Warn("No hay un plato listo para un pedido libre de esta mesa"); return false; }
            if (!Begin(null)) return false;

            // Shared with waiter AI: acquire both reservations synchronously before walking.
            servingTable = table; servingOrder = order; servingCustomer = order.customer;
            servingRecipeID = order.recipe.recipeID; servingReservedDish = dish;
            order.isDeliveryReserved = true; dish.isReserved = true;
            routine = StartCoroutine(ServeTableRoutine(counter));
            return true;
        }

        public static bool TryFindReadyOrder(Table table, DeliveryCounter counter, out Table.DinerOrderInfo order, out DishInstance dish)
        {
            order = null;
            dish = null;
            if (table != null && table.isActiveAndEnabled && counter != null && table.pendingDinerOrders != null)
            {
                foreach (var candidate in table.pendingDinerOrders)
                {
                    if (candidate == null || candidate.isServed || candidate.isDeliveryReserved || candidate.recipe == null ||
                        candidate.customer == null || !candidate.customer.isActiveAndEnabled ||
                        candidate.customer.assignedTable != table || candidate.customer.currentState != CustomerState.WaitingForFood ||
                        candidate.customer.orderedDish == null || candidate.customer.orderedDish.recipeID != candidate.recipe.recipeID) continue;
                    var matchingDish = counter.FindMatchingDish(candidate.recipe);
                    if (matchingDish == null || !matchingDish.isCooked || matchingDish.isReserved) continue;
                    order = candidate; dish = matchingDish; break;
                }
            }
            return order != null;
        }

        private bool ServingOrderIsValid()
        {
            return servingTable != null && servingTable.isActiveAndEnabled && servingOrder != null &&
                servingTable.pendingDinerOrders != null && servingTable.pendingDinerOrders.Contains(servingOrder) &&
                !servingOrder.isServed && servingOrder.isDeliveryReserved && servingOrder.customer == servingCustomer &&
                servingOrder.recipe != null && servingOrder.recipe.recipeID == servingRecipeID &&
                servingCustomer != null && servingCustomer.isActiveAndEnabled && servingCustomer.assignedTable == servingTable &&
                servingCustomer.currentState == CustomerState.WaitingForFood && servingCustomer.orderedDish != null &&
                servingCustomer.orderedDish.recipeID == servingRecipeID;
        }

        private IEnumerator ServeTableRoutine(DeliveryCounter counter)
        {
            try
            {
                Status = "Retirando pedido del mesón"; yield return WalkTo(counter);
                if (!walkSucceeded || counter == null || !ServingOrderIsValid() || servingReservedDish == null ||
                    !servingReservedDish.isReserved || !servingReservedDish.isCooked ||
                    servingReservedDish.recipeData == null || servingReservedDish.recipeData.recipeID != servingRecipeID ||
                    !counter.readyDishes.Contains(servingReservedDish)) yield break;

                CarriedDish = counter.TakeReservedDish(servingReservedDish, this);
                if (CarriedDish == null) yield break;
                servingReservedDish = null;
                CarriedDish.targetCustomer = servingCustomer; CarriedDish.targetTable = servingTable;
                CarriedDish.targetDinerOrder = servingOrder;
                AttachDish(); Trigger("Pickup");

                Status = "Llevando pedido a la mesa"; yield return WalkTo(servingTable);
                if (!walkSucceeded || !ServingOrderIsValid() || CarriedDish == null || !CarriedDish.isCooked ||
                    CarriedDish.recipeData == null || CarriedDish.recipeData.recipeID != servingRecipeID)
                { Warn("No se pudo entregar. Conservas el plato: toca el mesón para devolverlo"); yield break; }

                var deliveredDish = CarriedDish;
                if (!servingCustomer.ReceiveDishFrom(deliveredDish, worker))
                { Warn("El cliente ya no espera este plato. Toca el mesón para devolverlo"); yield break; }

                servingTable.FulfillDinerOrder(servingOrder, deliveredDish);
                CarriedDish = null; SetBool("IsCarrying", false); Trigger("Serve");
                VillaDelChef.Core.GameEvents.TriggerDishDelivered(deliveredDish, servingTable);
            }
            finally { FinishTask(); }
        }

        private void ReleaseServingReservations()
        {
            // Debe evaluarse ANTES de limpiar las banderas de reserva: si el
            // pedido ya no existe (el comensal se fue), el plato queda huérfano.
            bool orderAbandoned = servingOrder != null && !servingOrder.isServed && !ServingOrderIsValid();

            if (servingReservedDish != null) servingReservedDish.isReserved = false;
            if (servingOrder != null) servingOrder.isDeliveryReserved = false;

            DishInstance orphanDish = null;
            if (orderAbandoned)
            {
                if (servingReservedDish != null) orphanDish = servingReservedDish;
                else if (CarriedDish != null && CarriedDish.targetDinerOrder == servingOrder) orphanDish = CarriedDish;
            }

            if (CarriedDish != null && servingOrder != null && CarriedDish.targetDinerOrder == servingOrder)
            {
                CarriedDish.targetCustomer = null; CarriedDish.targetTable = null; CarriedDish.targetDinerOrder = null;
            }

            // Al salir de PlayMode no se recupera el plato: la recuperación devuelve
            // platos al mostrador y muestra textos flotantes que reparentan objetos
            // dentro de la jerarquía que Unity está destruyendo.
            if (orphanDish != null && !RuntimeLifecycle.IsQuitting && (orphanDish != CarriedDish || isActiveAndEnabled))
                RecoverOrphanServingDish(orphanDish);

            servingReservedDish = null; servingOrder = null; servingTable = null;
            servingCustomer = null; servingRecipeID = null;
        }

        /// <summary>
        /// El pedido que reservó este plato desapareció antes de la entrega.
        /// Se intenta conservar en frío; si no se puede, el plato se deja
        /// disponible en el mostrador para otra orden. Siempre avisa al jugador.
        /// </summary>
        private void RecoverOrphanServingDish(DishInstance dish)
        {
            if (dish == null) return;

            bool stored = false;
            bool canStore = PreservationManager.Instance != null && dish.CanBeStored();
            // Si otro pedido activo espera la misma receta, priorizar disponibilidad.
            bool neededByOtherOrder = DeliveryCounter.Instance != null &&
                DeliveryCounter.Instance.IsRecipeStillNeeded(dish.recipeData);
            if (canStore && !neededByOtherOrder)
            {
                if (CarriedDish == dish)
                {
                    CarriedDish = null;
                    SetBool("IsCarrying", false);
                }
                stored = PreservationManager.Instance.StorePreparedDish(dish, false);
            }

            bool available = stored;
            if (!stored)
            {
                if (CarriedDish == dish)
                {
                    if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.AddDish(dish))
                    {
                        CarriedDish = null;
                        SetBool("IsCarrying", false);
                        available = true;
                    }
                }
                else
                {
                    available = dish.IsSafeToServe();
                }
            }

            if (!stored && FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null)
            {
                floatingTextManagerRef.ShowWarning(
                    available ? "Pedido cancelado: el plato quedó disponible en el mostrador"
                              : "Pedido cancelado: el plato no pudo conservarse",
                    transform.position + Vector3.up);
            }
        }

        public bool RequestAppliance(ApplianceWorkstation target,ApplianceOperation op)
        {
            if(target==null||!target.Check(op,out string reason)||!CanReach(target.Object)){Warn("Estación incompatible, faltan recursos o ruta bloqueada");return false;}
            if (!BeginAppliance(target, op)) return false;
            routine = StartCoroutine(AppliancePrepareRoutine(op));
            return true;
        }

        private bool BeginAppliance(ApplianceWorkstation target, ApplianceOperation op)
        {
            bool store = op.kind == ApplianceOperationKind.StoreDish;
            if (!Begin(null, store && op.fromHands ? op.sourceDish : null)) return false;
            appliance = target;
            if(!target.Reserve(this,op)){FinishTask();return false;}
            if (store)
            {
                dishBeingStored = op.sourceDish;
                if (!op.fromHands)
                {
                    applianceReservedDish = op.sourceDish;
                    applianceReservedDish.isReserved = true;
                }
            }
            return true;
        }
        private IEnumerator AppliancePrepareRoutine(ApplianceOperation op)
        {
            try
            {
                if (op.kind == ApplianceOperationKind.StoreDish && !op.fromHands)
                {
                    if(DeliveryCounter.Instance==null)yield break;
                    Status="Retirando plato del mesón";yield return WalkTo(DeliveryCounter.Instance);
                    if(!walkSucceeded||applianceReservedDish==null||DeliveryCounter.Instance==null)yield break;
                    CarriedDish = DeliveryCounter.Instance.TakeReservedDish(applianceReservedDish, this);
                    if (CarriedDish != null) applianceReservedDish = null;
                    if (CarriedDish == null || !CarriedDish.CanBeStored()) yield break;
                    AttachDish();
                    Trigger("Pickup");
                }
                Status="Caminando a "+ProductionProfiles.Verb(op.action);yield return WalkTo(appliance.Object);
                if(!walkSucceeded||appliance==null)yield break;
                ShowTool(appliance.DisplayRecipe,op.action,appliance.Object.rotationDegrees);
                appliance.Arrive(this);SetBool("IsCooking",true);float idle=0;
                string stepPrompt = null;
                while(appliance!=null&&appliance.State==StationState.Preparing&&appliance.PreparationStep<appliance.PreparationStepCount)
                {
                    idle+=Time.deltaTime;
                    if(idle>90||!AtInteractionPoint(appliance.Object)||(BuildManager.Instance!=null&&BuildManager.Instance.isBuildMode))yield break;
                    if(worker!=null)
                    {
                        yield return Wait450ms;
                        if(appliance!=null&&appliance.State==StationState.Preparing)
                            appliance.AdvancePreparation(appliance.PreparationStep);
                        continue;
                    }
                    Status = stepPrompt ??= "Toca los pasos de " + ProductionProfiles.Verb(op.action);
                    yield return null;
                }
                if(appliance!=null&&!appliance.Commit(this))Warn("La operación ya no tiene los recursos necesarios");
            }
            finally{FinishTask();}
        }
        internal bool CommitStoreDish(bool frozen)
        {
            if(CarriedDish==null||!CarriedDish.CanBeStored()||PreservationManager.Instance==null)return false;
            if(!PreservationManager.Instance.StorePreparedDish(CarriedDish,frozen))return false;
            CarriedDish=null;SetBool("IsCarrying",false);return true;
        }
        public bool RequestApplianceCollect(ApplianceWorkstation target)
        {
            var op=target!=null?target.CurrentOperation:null;
            if(IsBusy&&op!=null&&target!=appliance&&target.State==StationState.DishReady&&target.TaskOwner==null&&EnqueueWithNotice(target.Object))return true;
            if(target==null||op==null||!CanReach(target.Object)||!Begin(null))return false;appliance=target;
            if(op.IsDish)
            {
                var counter=DeliveryCounter.Instance;
                if(counter==null||!counter.TryReserveKitchenSlot(this)){FinishTask();return false;}
                reservedCounter=counter;
            }
            if(!target.ReserveCollection(this)){FinishTask();return false;}
            routine=StartCoroutine(ApplianceCollectRoutine(op));return true;
        }
        private IEnumerator ApplianceCollectRoutine(ApplianceOperation op)
        {
            try
            {
                Status="Recogiendo "+op.name;yield return WalkTo(appliance.Object);
                if(!walkSucceeded||appliance==null)yield break;
                Trigger("Pickup");
                if(op.IsDish)
                {
                    CarriedDish=appliance.TakeDish(this);if(CarriedDish==null)yield break;AttachDish();
                    Status="Llevando al mesón";yield return WalkTo(reservedCounter);
                    if(walkSucceeded&&reservedCounter!=null&&reservedCounter.DepositKitchenDish(this,CarriedDish)){CarriedDish=null;Trigger("Serve");}
                    else WarnDepositFailed();
                }
                else if(appliance.CollectIngredient(this))
                {
                    ShowIngredientCarry(op.Icon);
                    if(worker==null){ if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowSuccess($"+{op.amount} {op.name} · Inventario",transform.position+Vector3.up); }
                    yield return Wait350ms;
                }
                else if(appliance!=null&&appliance.State==StationState.DishReady)
                    Warn("Inventario lleno. Libera espacio y vuelve a recoger");
            }
            finally{FinishTask();}
        }
        private void ShowIngredientCarry(Sprite icon)
        {
            // Visual reutilizable: una nueva recogida no debe crear y destruir un GameObject.
            if (ingredientCarryVisual == null)
            {
                ingredientCarryVisual = new GameObject("CollectedIngredient");
                ingredientCarryRenderer = ingredientCarryVisual.AddComponent<SpriteRenderer>();
            }
            else if (ingredientCarryRenderer == null)
            {
                ingredientCarryRenderer = ingredientCarryVisual.GetComponent<SpriteRenderer>();
                if (ingredientCarryRenderer == null) ingredientCarryRenderer = ingredientCarryVisual.AddComponent<SpriteRenderer>();
            }
            ingredientCarryVisual.SetActive(true);
            ingredientCarryVisual.transform.SetParent(transform, false);
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            ingredientCarryVisual.transform.localPosition = new Vector3(0, 0.4f / scale, 0);
            ingredientCarryVisual.transform.localScale = DishInstance.ServingLocalScale(icon, transform, 0.34f);
            ingredientCarryRenderer.sprite = icon;
            ingredientCarryRenderer.sortingOrder = 30;
        }
        private void ShowTool(RecipeSO recipe,ProductionAction action,int direction,int index=0)
        {
            var required = KitchenEquipment.ReadRequired(recipe != null ? recipe.requiredToolIDs : null, action);
            if (required.Count == 0) return;
            string id = required[Mathf.Clamp(index, 0, required.Count - 1)];
            if (displayedTool == null || displayedTool.toolID != id)
                displayedTool = KitchenEquipment.Find(id);
            var definition = displayedTool;
            var sprite = definition != null ? definition.View(direction) : null;
            if (sprite == null) return;
            if(toolVisual!=null&&cachedToolRenderer!=null&&cachedToolRenderer.sprite==sprite&&toolVisual.activeSelf)return;
            var target=station!=null?(GridObject)station:appliance!=null?appliance.Object:null;
            Transform anchor=definition!=null&&definition.displayOnWorkSurface&&target!=null?target.transform:transform;
            // Se reutiliza el mismo GameObject del utensilio en lugar de destruirlo y recrearlo.
            if (toolVisual == null)
            {
                toolVisual = new GameObject("KitchenTool", typeof(SpriteRenderer));
                cachedToolRenderer = toolVisual.GetComponent<SpriteRenderer>();
            }
            else if (cachedToolRenderer == null)
            {
                cachedToolRenderer = toolVisual.GetComponent<SpriteRenderer>();
                if (cachedToolRenderer == null) cachedToolRenderer = toolVisual.AddComponent<SpriteRenderer>();
            }
            toolVisual.SetActive(true);
            toolVisual.transform.SetParent(anchor,false);
            float parentScale=Mathf.Max(0.001f,Mathf.Abs(anchor.lossyScale.x));
            toolVisual.transform.localPosition=new Vector3(0.22f/parentScale,0.32f/parentScale,0);
            float size=Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
            toolVisual.transform.localScale=Vector3.one*(0.34f/Mathf.Max(0.001f,size)/parentScale);
            cachedToolRenderer.sprite=sprite;cachedToolRenderer.sortingOrder=40;
        }
        public bool RequestUtility(GridObject target,System.Action action)
        {
            if(target==null||!CanReach(target)||!Begin(null))return false;
            routine=StartCoroutine(UtilityRoutine(target,action));return true;
        }
        private IEnumerator UtilityRoutine(GridObject target,System.Action action)
        {
            try{Status="Usando mueble de apoyo";yield return WalkTo(target);if(walkSucceeded&&target!=null)action?.Invoke();}
            finally{FinishTask();}
        }
        private bool DiscardExpiredDish()
        {
            var dish = CarriedDish;
            if (dish == null || !dish.IsExpiredForDelivery()) return false;
            suspendedCarriers.Remove(this);
            ConsumeCarriedDish(dish);
            dish.MarkExpired();
            if (Application.isPlaying) Destroy(dish.gameObject);
            else DestroyImmediate(dish.gameObject);
            return true;
        }

        public bool RequestDeposit(DeliveryCounter counter)
        {
            if (IsBusy || CarriedDish == null || counter == null) return false;
            if (CarriedDish.targetCustomer != null || CarriedDish.GetComponentInParent<Table>() != null) return false;
            if (DiscardExpiredDish()) { Warn("Plato caducado descartado"); return true; }
            if (!CanReach(counter) || !counter.TryReserveKitchenSlot(this)) return false;
            IsBusy = true; reservedCounter = counter;
            if (worker != null) worker.SetKitchenControl(true);
            if (player != null) { playerWasEnabled = player.enabled; player.enabled = false; }
            routine = StartCoroutine(DepositRoutine()); return true;
        }
        private void WarnDepositFailed() =>
            Warn("Conservas el plato. Despeja el paso y toca el mesón para reintentar");

        private IEnumerator DepositRoutine()
        {
            try
            {
                Status = "Llevando al mesón"; yield return WalkTo(reservedCounter);
                if (walkSucceeded && reservedCounter != null && reservedCounter.DepositKitchenDish(this, CarriedDish))
                { CarriedDish = null; Trigger("Serve"); }
                else WarnDepositFailed();
            }
            finally { FinishTask(); }
        }
        public bool RequestApplianceClean(ApplianceWorkstation target)
        {
            if(target==null||!CanReach(target.Object)||!Begin(null))return false;appliance=target;
            if(!target.ReserveCleaning(this)){FinishTask();return false;}
            routine=StartCoroutine(ApplianceCleanRoutine());return true;
        }
        private IEnumerator ApplianceCleanRoutine()
        {
            try
            {
                Status="Limpiando aparato";yield return WalkTo(appliance.Object);
                if(!walkSucceeded||appliance==null)yield break;
                float elapsed=0;SetBool("IsThinking",true);
                while(elapsed<2){if(appliance==null||!AtInteractionPoint(appliance.Object))yield break;elapsed+=Time.deltaTime;yield return null;}
                appliance.FinishCleaning(this);
            }
            finally{FinishTask();}
        }
        public bool RequestClean(CookingStation target)
        {
            if (target == null || !CanReach(target) || !Begin(target)) return false;
            if (!target.ReserveCleaning(this)) { FinishTask(); return false; }
            routine = StartCoroutine(CleanRoutine()); return true;
        }
        private IEnumerator CleanRoutine()
        {
            try
            {
                Status = "Limpiando estación"; yield return WalkTo(station);
                if (!walkSucceeded || station == null) yield break;
                SetBool("IsThinking", true);
                float elapsed = 0f;
                while (elapsed < 2f)
                {
                    if (station == null || !AtInteractionPoint(station)) yield break;
                    elapsed += Time.deltaTime; yield return null;
                }
                station.FinishCleaning(this);
            }
            finally { FinishTask(); }
        }
        public void CancelTask()
        {
            // En la salida de PlayMode no hay partida que conservar: liberar la
            // tarea podría devolver platos a contenedores que Unity ya destruye.
            if (RuntimeLifecycle.IsQuitting)
            {
                if (routine != null) StopCoroutine(routine);
                routine = null;
                return;
            }
            if (routine != null) StopCoroutine(routine);
            queuedTasks.Clear();
            routine = null; FinishTask();
        }
        private void FinishTask()
        {
            ReleaseServingReservations();
            // Solo se ocultan: se reutilizan en la siguiente tarea (sin Destroy por paso).
            if(toolVisual!=null)toolVisual.SetActive(false);
            if (station != null) station.ReleaseTask(this); station = null;
            if (appliance != null) appliance.ReleaseTask(this);appliance=null;
            if(applianceReservedDish!=null){applianceReservedDish.isReserved=false;applianceReservedDish=null;}
            // También se ejecuta al cancelar, perder la ruta o fallar el commit.
            if (dishBeingStored != null && CarriedDish == dishBeingStored && isActiveAndEnabled &&
                !RuntimeLifecycle.IsQuitting)
                ReturnCarriedDish(DeliveryCounter.Instance);
            dishBeingStored = null;
            if(ingredientCarryVisual!=null)ingredientCarryVisual.SetActive(false);
            if (reservedCounter != null) reservedCounter.ReleaseKitchenSlot(this); reservedCounter = null;
            if (player != null && IsBusy) player.enabled = playerWasEnabled;
            if (worker != null)
            {
                if (CarriedDish != null && !RuntimeLifecycle.IsQuitting && worker.carryingDish == null)
                {
                    worker.carryingDish = CarriedDish;
                    CarriedDish = null;
                    worker.SetKitchenControl(false);
                }
                else
                {
                    worker.SetKitchenControl(CarriedDish != null);
                }
            }
            IsBusy = false; routine = null;
            SetBool("IsCooking", false); SetBool("IsThinking", false); SetBool("IsCarrying", CarriedDish != null); SetFloat("Speed", 0f);
            Status = CarriedDish != null ? "Con plato: toca el mesón para entregarlo" : "Disponible";
            if (SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
        }
        public bool ConsumeCarriedDish(DishInstance dish)
        {
            if (dish == null || CarriedDish != dish) return false;
            CarriedDish = null;
            if (!IsBusy)
            {
                if (worker != null) worker.SetKitchenControl(false);
                Status = "Disponible";
            }
            SetBool("IsCarrying", false);
            if (SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            return true;
        }
        private void AttachDish()
        {
            CarriedDish.transform.SetParent(worker != null && worker.carrySocket != null ? worker.carrySocket : transform, true);
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            CarriedDish.transform.localPosition = worker != null && worker.carrySocket != null ? Vector3.zero : new Vector3(0, 0.45f / scale, 0);
            CarriedDish.RefreshPresentationScale();
            if (CarriedDish.motionAnimator != null) CarriedDish.motionAnimator.RecalibrateOrigin(CarriedDish.transform.localPosition);
            CarriedDish.SetMotionState(FoodMotionState.Carried); SetBool("IsCarrying", true); if (SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
        }
        private bool CanReach(GridObject target)
        {
            var grid = GridManager.Instance;
            return grid != null && target != null && GridPathfinding.FindPath(grid.WorldToGrid(transform.position), target) != null;
        }
        private bool AtInteractionPoint(GridObject target)
        {
            var grid = GridManager.Instance;
            if (grid == null || target == null) return false;
            var start = grid.WorldToGrid(transform.position);
            var end = target.gridPosition;
            // Caso habitual de FindPath: perímetro ortogonal de una estación colocada.
            if (grid.IsInsideGrid(end.x, end.y) && grid.GetCell(end.x, end.y)?.occupyingObject == target)
            {
                if (!grid.IsInsideGrid(start.x, start.y) || !grid.IsWalkable(start.x, start.y)) return false;
                int w = target.CurrentSizeX, h = target.CurrentSizeY;
                if (w == 1 && h == 1 && grid.IsWalkable(end.x, end.y)) return start == end;
                int x = start.x - end.x, y = start.y - end.y;
                return (x >= 0 && x < w && (y == -1 || y == h)) ||
                       (y >= 0 && y < h && (x == -1 || x == w));
            }
            var path = GridPathfinding.FindPath(start, target);
            return path != null && path.Count == 0;
        }
        private IEnumerator WalkTo(GridObject target)
        {
            walkSucceeded = false;
            var grid = GridManager.Instance;
            if (body == null) body = GetComponent<Rigidbody2D>();
            if (animator == null) animator = GetComponent<Animator>();
            if (target == null || grid == null) yield break;
            var originalCell = target.gridPosition;
            const int maxReplans = 3;
            for (int replan = 0; replan <= maxReplans; replan++)
            {
                if (target == null || grid == null || target.gridPosition != originalCell)
                {
                    SetFloat("Speed", 0f);
                    yield break;
                }

                var path = GridPathfinding.FindPath(grid.WorldToGrid(transform.position), target);
                if (path == null)
                {
                    SetFloat("Speed", 0f);
                    yield break;
                }

                bool needsReplan = false;
                foreach (var cell in path)
                {
                    Vector3 dest = grid.GridToWorld(cell);
                    float timeout = 0;
                    while (Vector2.Distance(transform.position, dest) > 0.06f)
                    {
                        if (target == null || target.gridPosition != originalCell ||
                            (BuildManager.Instance != null && BuildManager.Instance.isBuildMode) || timeout > 8f)
                        {
                            SetFloat("Speed", 0f);
                            yield break;
                        }
                        if (!grid.IsWalkable(cell.x, cell.y))
                        {
                            needsReplan = true;
                            break;
                        }
                        Vector2 direction = ((Vector2)dest - (Vector2)transform.position).normalized;
                        Face(direction); SetFloat("Speed", 1f);
                        float speed = player != null ? player.moveSpeed : worker != null && worker.workerData != null ? worker.workerData.movementSpeed : 3.2f;
                        if (worker != null) speed *= FrenzyManager.WorkerSpeedMultiplier;
                        yield return _waitForFixedUpdate;
                        Vector2 next = Vector2.MoveTowards(transform.position, dest, Mathf.Max(0.1f, speed) * Time.fixedDeltaTime);
                        if (body != null && body.simulated) body.MovePosition(next); else transform.position = new Vector3(next.x, next.y, transform.position.z);
                        timeout += Time.fixedDeltaTime;
                    }
                    if (needsReplan) break;
                }

                if (!needsReplan)
                {
                    SetFloat("Speed", 0f);
                    walkSucceeded = AtInteractionPoint(target);
                    if (target != null) Face(target.transform.position - transform.position);
                    yield break;
                }
            }
            SetFloat("Speed", 0f);
        }
        private void Update()
        {
            if (IsBusy && (Selected == this || Selected == null && player != null) &&
                UI.EscapeRouter.TryConsume(UI.EscapePriority.World))
            {
                CancelTask();
            }
            if (queuedTasks.Count > 0) RunQueuedTasks();
        }
        private void LateUpdate()
        {
            if(station!=null&&station.IsPreparingAtStation)ShowTool(station.DisplayRecipe,station.Action,station.rotationDegrees,station.PreparationStep-((station.currentRecipe != null ? station.currentRecipe.requiredIngredients?.Count : (int?)null)??0));
            else if(appliance!=null&&appliance.IsPreparingAtStation)ShowTool(appliance.DisplayRecipe,appliance.Action,appliance.Object.rotationDegrees,appliance.PreparationStep-(appliance.CurrentOperation?.requirements?.Count??0));
            if (IsBusy && player != null)
            {
                if (playerSpriteRenderer == null) playerSpriteRenderer = player.GetComponent<SpriteRenderer>();
                if (playerSpriteRenderer != null) playerSpriteRenderer.sortingOrder = PlayerController.GetDepthSortingOrder(transform.position.y);
            }
            if ((CarriedDish != null ? CarriedDish.dishRenderer : null) != null)
            {
                if (player != null && playerSpriteRenderer == null) playerSpriteRenderer = player.GetComponent<SpriteRenderer>();
                var sr = player != null ? playerSpriteRenderer : worker != null ? worker.characterRenderer : null;
                if (sr != null) CarriedDish.dishRenderer.sortingOrder = sr.sortingOrder + 1;
            }
        }
        private void Face(Vector2 d)
        {
            if (d.sqrMagnitude < 0.01f) return;
            bool horizontal = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            SetFloat("MoveX", horizontal ? Mathf.Sign(d.x) : 0); SetFloat("MoveY", horizontal ? 0 : Mathf.Sign(d.y));
        }
        private bool HasParameter(string name, AnimatorControllerParameterType type)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return false;
            RuntimeAnimatorController ctrl = animator.runtimeAnimatorController;
            if (ctrl != cachedAnimCtrl)
            {
                cachedAnimCtrl = ctrl;
                paramCache.Clear();
                int count = animator.parameterCount;
                for (int i = 0; i < count; i++)
                {
                    AnimatorControllerParameter p = animator.GetParameter(i);
                    paramCache[(p.nameHash, p.type)] = true;
                }
            }
            return paramCache.ContainsKey((Animator.StringToHash(name), type));
        }
        private void SetBool(string name, bool value) { if (HasParameter(name, AnimatorControllerParameterType.Bool)) animator.SetBool(name, value); }
        private void SetFloat(string name, float value) { if (HasParameter(name, AnimatorControllerParameterType.Float)) animator.SetFloat(name, value); }
        private void Trigger(string name) { if (HasParameter(name, AnimatorControllerParameterType.Trigger)) animator.SetTrigger(name); }
        // AI failures are machine-readable Status, never player-facing prompts.
        private void Warn(string message)
        {
            Status = message;
            if (worker == null) { if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning(message, transform.position + Vector3.up); }
            else Debug.LogWarning("[KitchenActor/Worker] " + message, this);
        }

        public static void PopulateCarrySaveData(SaveData data)
        {
            // Tras devolver el último plato puede no quedar ningún actor activo.
            if (data == null || (ActiveActors.Count == 0 && suspendedCarriers.Count == 0 && DeliveryCounter.Instance == null)) return;
            if (data.kitchenCarriedDishes == null) data.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            data.kitchenCarriedDishes.Clear();
            var captured = new HashSet<DishInstance>();
            foreach (var actor in ActiveActors) Capture(actor);
            foreach (var actor in suspendedCarriers) Capture(actor);
            CaptureWorkerCarriedDishes();

            void Capture(KitchenActor actor)
            {
                if (actor == null) return;
                CaptureDish(actor.CarriedDish);
                var worker = actor.GetComponent<WorkerController>();
                if (worker != null) CaptureDish(worker.carryingDish);
            }

            void CaptureWorkerCarriedDishes()
            {
                var wm = WorkerManager.Instance;
                if (wm == null || wm.activeWorkers == null) return;
                for (int i = 0; i < wm.activeWorkers.Count; i++)
                {
                    var w = wm.activeWorkers[i];
                    if (w != null) CaptureDish(w.carryingDish);
                }
            }

            void CaptureDish(DishInstance d)
            {
                if (d == null || d.recipeData == null || !captured.Add(d)) return;
                data.kitchenCarriedDishes.Add(new ReadyDishSaveEntry { recipeID = d.recipeData.recipeID,
                    linkedQuestIDs = QuestManager.Instance != null ? QuestManager.Instance.GetLinkedQuestIDs(d) : null,
                    appliedDressingID = d.appliedDressing != null ? d.appliedDressing.ingredientID : "",
                    dressingTipBonus = d.dressingTipBonus, heatLevel = d.heatLevel, kitchenMasteryCredited = d.kitchenMasteryCredited,
                    preservationState = d.preservationState, stateChangedTimestampSeconds = d.stateChangedTimestampSeconds,
                    reheatCount = d.reheatCount });
            }
        }
    }
}
