using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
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
        public static readonly List<KitchenActor> ActiveActors = new List<KitchenActor>();
        public static KitchenActor Selected { get; private set; }
        public static KitchenActor DefaultActor => Selected != null && Selected.isActiveAndEnabled ? Selected :
            PlayerController.Instance != null ? PlayerController.Instance.GetComponent<KitchenActor>() : null;
        public DishInstance CarriedDish { get; private set; }
        public bool IsBusy { get; private set; }
        public string Role => GetComponent<WorkerController>() != null ? "Ayudante" : "Chef";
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
        private GameObject ingredientCarryVisual;
        private GameObject toolVisual;
        private SpriteRenderer cachedToolRenderer;
        private RuntimeAnimatorController cachedAnimCtrl;
        private readonly Dictionary<(int, AnimatorControllerParameterType), bool> paramCache = new Dictionary<(int, AnimatorControllerParameterType), bool>();
        private DeliveryCounter reservedCounter;
        private Table servingTable;
        private Table.DinerOrderInfo servingOrder;
        private CustomerController servingCustomer;
        private DishInstance servingReservedDish;
        private string servingRecipeID;
        private bool playerWasEnabled;
        private bool walkSucceeded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { ActiveActors.Clear(); Selected = null; }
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
        private void OnEnable() { if (!ActiveActors.Contains(this)) ActiveActors.Add(this); }
        private void OnDisable()
        {
            CancelTask();
            // Lifecycle recovery only. Normal deliveries always walk.
            if (CarriedDish != null && DeliveryCounter.Instance != null)
            {
                DeliveryCounter.Instance.ForceAddOverflowDish(CarriedDish); CarriedDish = null;
            }
            if (CarriedDish != null) CarriedDish.transform.SetParent(null, true);
            if (worker != null) worker.SetKitchenControl(false);
            ActiveActors.Remove(this); if (Selected == this) Selected = null;
        }
        public void Select()
        {
            Selected = this;
            if (worker != null)
            {
                if (WorkerController.ShowHelperBubbles)
                {
                    FloatingTextManager.Instance?.ShowSuccess($"{Role} seleccionado. Toca una estación o el mesón", transform.position + Vector3.up);
                }
                else
                {
                    HUDController.NotifyPlayer("Seleccionaste a tu ayudante. Toca una estación o el mesón para asignarle una tarea.");
                }
                return;
            }
            FloatingTextManager.Instance?.ShowSuccess($"{Role} seleccionado. Toca una estación o el mesón", transform.position + Vector3.up);
        }
        private bool Available => isActiveAndEnabled && !IsBusy && CarriedDish == null &&
            (worker == null || worker.IsAvailableForKitchenCommand);
        private bool Begin(CookingStation target)
        {
            if (!Available) { Warn("Personaje ocupado"); return false; }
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
                        yield return new WaitForSeconds(0.45f);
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
        public bool RequestCollect(CookingStation target)
        {
            var counter = DeliveryCounter.Instance;
            if (target == null || !CanReach(target) || !Begin(target)) return false;
            if(target.currentRecipe?.outputIngredient==null)
            {
                if (counter==null||!counter.TryReserveKitchenSlot(this)) { Warn("Mesón lleno"); FinishTask(); return false; }
                reservedCounter = counter;
            }
            if (!target.ReservePickup(this)) { FinishTask(); return false; }
            routine = StartCoroutine(CollectRoutine()); return true;
        }
        private IEnumerator CollectRoutine()
        {
            try
            {
                Status = "Retirando comida"; yield return WalkTo(station);
                if (!walkSucceeded || station == null) yield break;
                var recipe=station.currentRecipe;
                if(recipe?.outputIngredient!=null)
                {
                    if(station.CollectPreparedIngredient(this))
                    {
                        ShowIngredientCarry(recipe.outputIngredient.icon);
                        Trigger("Pickup");if(worker==null)FloatingTextManager.Instance?.ShowSuccess($"+{recipe.outputAmount} {recipe.outputIngredient.ingredientName} · Inventario",transform.position+Vector3.up);
                        yield return new WaitForSeconds(0.35f);
                    }
                    yield break;
                }
                if(reservedCounter==null)yield break;
                CarriedDish = station.TakeFinishedDish(this);
                if (CarriedDish == null) { Warn("El plato ya no está disponible o se quemó"); yield break; }
                station = null; AttachDish(); Trigger("Pickup");
                Status = "Llevando al mesón"; yield return WalkTo(reservedCounter);
                if (walkSucceeded && reservedCounter != null && reservedCounter.DepositKitchenDish(this, CarriedDish))
                { CarriedDish = null; Trigger("Serve"); }
                else Warn("Ruta al mesón bloqueada. Despeja el paso y toca el mesón para reintentar");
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

            Table.DinerOrderInfo order = null;
            DishInstance dish = null;
            if (table.pendingDinerOrders != null)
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
            if (order == null) { Warn("No hay un plato listo para un pedido libre de esta mesa"); return false; }
            if (!Begin(null)) return false;

            // Shared with waiter AI: acquire both reservations synchronously before walking.
            servingTable = table; servingOrder = order; servingCustomer = order.customer;
            servingRecipeID = order.recipe.recipeID; servingReservedDish = dish;
            order.isDeliveryReserved = true; dish.isReserved = true;
            routine = StartCoroutine(ServeTableRoutine(counter));
            return true;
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

                CarriedDish = counter.TakeSpecificDish(servingReservedDish);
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
                if (!servingCustomer.ReceiveDish(deliveredDish))
                { Warn("El cliente ya no espera este plato. Toca el mesón para devolverlo"); yield break; }

                servingTable.FulfillDinerOrder(servingOrder, deliveredDish);
                CarriedDish = null; SetBool("IsCarrying", false); Trigger("Serve");
                VillaDelChef.Core.GameEvents.TriggerDishDelivered(deliveredDish, servingTable);
            }
            finally { FinishTask(); }
        }

        private void ReleaseServingReservations()
        {
            if (servingReservedDish != null) servingReservedDish.isReserved = false;
            if (servingOrder != null) servingOrder.isDeliveryReserved = false;
            if (CarriedDish != null && servingOrder != null && CarriedDish.targetDinerOrder == servingOrder)
            {
                CarriedDish.targetCustomer = null; CarriedDish.targetTable = null; CarriedDish.targetDinerOrder = null;
            }
            servingReservedDish = null; servingOrder = null; servingTable = null;
            servingCustomer = null; servingRecipeID = null;
        }

        public bool RequestAppliance(ApplianceWorkstation target,ApplianceOperation op)
        {
            if(target==null||!target.Check(op,out string reason)||!CanReach(target.Object)){Warn("Estación incompatible, faltan recursos o ruta bloqueada");return false;}
            if(!Begin(null))return false;appliance=target;
            if(!target.Reserve(this,op)){FinishTask();return false;}
            if(op.kind==ApplianceOperationKind.StoreDish){applianceReservedDish=op.sourceDish;applianceReservedDish.isReserved=true;}
            routine=StartCoroutine(AppliancePrepareRoutine(op));return true;
        }
        private IEnumerator AppliancePrepareRoutine(ApplianceOperation op)
        {
            try
            {
                if(op.kind==ApplianceOperationKind.StoreDish)
                {
                    if(DeliveryCounter.Instance==null)yield break;
                    Status="Retirando plato del mesón";yield return WalkTo(DeliveryCounter.Instance);
                    if(!walkSucceeded||applianceReservedDish==null||DeliveryCounter.Instance==null)yield break;
                    CarriedDish=DeliveryCounter.Instance.TakeSpecificDish(applianceReservedDish);applianceReservedDish=null;
                    if(CarriedDish==null)yield break;AttachDish();Trigger("Pickup");
                }
                Status="Caminando a "+ProductionProfiles.Verb(op.action);yield return WalkTo(appliance.Object);
                if(!walkSucceeded||appliance==null)yield break;
                ShowTool(appliance.DisplayRecipe,op.action,appliance.Object.rotationDegrees);
                appliance.Arrive(this);SetBool("IsCooking",true);float idle=0;
                while(appliance!=null&&appliance.State==StationState.Preparing&&appliance.PreparationStep<appliance.PreparationStepCount)
                {
                    idle+=Time.deltaTime;
                    if(idle>90||!AtInteractionPoint(appliance.Object)||(BuildManager.Instance!=null&&BuildManager.Instance.isBuildMode))yield break;
                    if(worker!=null)
                    {
                        yield return new WaitForSeconds(0.45f);
                        if(appliance!=null&&appliance.State==StationState.Preparing)
                            appliance.AdvancePreparation(appliance.PreparationStep);
                        continue;
                    }
                    Status="Toca los pasos de "+ProductionProfiles.Verb(op.action);yield return null;
                }
                if(appliance!=null&&!appliance.Commit(this))Warn("La operación ya no tiene los recursos necesarios");
            }
            finally{FinishTask();}
        }
        internal bool CommitStoreDish(bool frozen)
        {
            if(CarriedDish==null||PreservationManager.Instance==null)return false;
            if(!PreservationManager.Instance.StorePreparedDish(CarriedDish,frozen))return false;
            CarriedDish=null;SetBool("IsCarrying",false);return true;
        }
        public bool RequestApplianceCollect(ApplianceWorkstation target)
        {
            var op=target!=null?target.CurrentOperation:null;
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
                    else Warn("Conservas el plato. Despeja el paso y toca el mesón para reintentar");
                }
                else if(appliance.CollectIngredient(this))
                {
                    ShowIngredientCarry(op.Icon);
                    if(worker==null)FloatingTextManager.Instance?.ShowSuccess($"+{op.amount} {op.name} · Inventario",transform.position+Vector3.up);
                    yield return new WaitForSeconds(0.35f);
                }
            }
            finally{FinishTask();}
        }
        private void ShowIngredientCarry(Sprite icon)
        {
            ingredientCarryVisual=new GameObject("CollectedIngredient");ingredientCarryVisual.transform.SetParent(transform,false);
            float scale=Mathf.Max(0.001f,Mathf.Abs(transform.lossyScale.x));ingredientCarryVisual.transform.localPosition=new Vector3(0,0.4f/scale,0);ingredientCarryVisual.transform.localScale=DishInstance.ServingLocalScale(icon,transform,0.34f);
            var sr=ingredientCarryVisual.AddComponent<SpriteRenderer>();sr.sprite=icon;sr.sortingOrder=30;
        }
        private void ShowTool(RecipeSO recipe,ProductionAction action,int direction,int index=0)
        {
            var sprite=KitchenEquipment.ToolSprite(recipe,action,direction,index);if(sprite==null)return;
            if(toolVisual!=null&&cachedToolRenderer!=null&&cachedToolRenderer.sprite==sprite)return;
            if(toolVisual!=null){Destroy(toolVisual);cachedToolRenderer=null;}
            var required=KitchenEquipment.Required(recipe!=null?recipe.requiredToolIDs:null,action);
            var definition=required.Count>0?KitchenEquipment.Find(required[Mathf.Clamp(index,0,required.Count-1)]):null;
            var target=station!=null?(GridObject)station:appliance!=null?appliance.Object:null;
            Transform anchor=definition!=null&&definition.displayOnWorkSurface&&target!=null?target.transform:transform;
            toolVisual=new GameObject("KitchenTool",typeof(SpriteRenderer));toolVisual.transform.SetParent(anchor,false);
            float parentScale=Mathf.Max(0.001f,Mathf.Abs(anchor.lossyScale.x));
            toolVisual.transform.localPosition=new Vector3(0.22f/parentScale,0.32f/parentScale,0);
            float size=Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y);
            toolVisual.transform.localScale=Vector3.one*(0.34f/Mathf.Max(0.001f,size)/parentScale);
            cachedToolRenderer=toolVisual.GetComponent<SpriteRenderer>();cachedToolRenderer.sprite=sprite;cachedToolRenderer.sortingOrder=40;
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
        public bool RequestDeposit(DeliveryCounter counter)
        {
            if (IsBusy || CarriedDish == null || counter == null || !CanReach(counter) || !counter.TryReserveKitchenSlot(this)) return false;
            IsBusy = true; reservedCounter = counter;
            if (worker != null) worker.SetKitchenControl(true);
            if (player != null) { playerWasEnabled = player.enabled; player.enabled = false; }
            routine = StartCoroutine(DepositRoutine()); return true;
        }
        private IEnumerator DepositRoutine()
        {
            try
            {
                Status = "Llevando al mesón"; yield return WalkTo(reservedCounter);
                if (walkSucceeded && reservedCounter != null && reservedCounter.DepositKitchenDish(this, CarriedDish))
                { CarriedDish = null; Trigger("Serve"); }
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
            if (routine != null) StopCoroutine(routine);
            routine = null; FinishTask();
        }
        private void FinishTask()
        {
            ReleaseServingReservations();
            if(toolVisual!=null)Destroy(toolVisual);toolVisual=null;
            station?.ReleaseTask(this); station = null;
            appliance?.ReleaseTask(this);appliance=null;
            if(applianceReservedDish!=null){applianceReservedDish.isReserved=false;applianceReservedDish=null;}
            if(ingredientCarryVisual!=null)Destroy(ingredientCarryVisual);ingredientCarryVisual=null;
            reservedCounter?.ReleaseKitchenSlot(this); reservedCounter = null;
            if (player != null && IsBusy) player.enabled = playerWasEnabled;
            if (worker != null) worker.SetKitchenControl(CarriedDish != null);
            IsBusy = false; routine = null;
            SetBool("IsCooking", false); SetBool("IsThinking", false); SetBool("IsCarrying", CarriedDish != null); SetFloat("Speed", 0f);
            Status = CarriedDish != null ? "Con plato: toca el mesón para entregarlo" : "Disponible";
            SaveManager.ExistingInstance?.MarkDirty();
        }
        private void AttachDish()
        {
            CarriedDish.transform.SetParent(worker != null && worker.carrySocket != null ? worker.carrySocket : transform, true);
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            CarriedDish.transform.localPosition = worker != null && worker.carrySocket != null ? Vector3.zero : new Vector3(0, 0.45f / scale, 0);
            CarriedDish.RefreshPresentationScale();
            CarriedDish.motionAnimator?.RecalibrateOrigin(CarriedDish.transform.localPosition);
            CarriedDish.SetMotionState(FoodMotionState.Carried); SetBool("IsCarrying", true); SaveManager.ExistingInstance?.MarkDirty();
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
            var path = GridPathfinding.FindPath(grid.WorldToGrid(transform.position), target);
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
            var path = GridPathfinding.FindPath(grid.WorldToGrid(transform.position), target);
            if (path == null) yield break;
            foreach (var cell in path)
            {
                Vector3 dest = grid.GridToWorld(cell);
                float timeout = 0;
                while (Vector2.Distance(transform.position, dest) > 0.06f)
                {
                    if (target == null || target.gridPosition != originalCell || !grid.IsWalkable(cell.x, cell.y) ||
                        BuildManager.Instance != null && BuildManager.Instance.isBuildMode || timeout > 8f) yield break;
                    Vector2 direction = ((Vector2)dest - (Vector2)transform.position).normalized;
                    Face(direction); SetFloat("Speed", 1f);
                    float speed = player != null ? player.moveSpeed : worker != null && worker.workerData != null ? worker.workerData.movementSpeed : 3.2f;
                    if (worker != null) speed *= FrenzyManager.WorkerSpeedMultiplier;
                    yield return new WaitForFixedUpdate();
                    Vector2 next = Vector2.MoveTowards(transform.position, dest, Mathf.Max(0.1f, speed) * Time.fixedDeltaTime);
                    if (body != null && body.simulated) body.MovePosition(next); else transform.position = new Vector3(next.x, next.y, transform.position.z);
                    timeout += Time.fixedDeltaTime;
                }
            }
            SetFloat("Speed", 0f); walkSucceeded = AtInteractionPoint(target);
            if (target != null) Face(target.transform.position - transform.position);
        }
        private void Update()
        {
            bool cancel = false;
#if ENABLE_INPUT_SYSTEM
            cancel = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame;
#endif
            try { cancel |= Input.GetKeyDown(KeyCode.Escape); } catch (System.InvalidOperationException) { }
            if (cancel && IsBusy && (Selected == this || Selected == null && player != null)) CancelTask();
        }
        private void LateUpdate()
        {
            if(station!=null&&station.IsPreparingAtStation)ShowTool(station.DisplayRecipe,station.Action,station.rotationDegrees,station.PreparationStep-(station.currentRecipe?.requiredIngredients?.Count??0));
            else if(appliance!=null&&appliance.IsPreparingAtStation)ShowTool(appliance.DisplayRecipe,appliance.Action,appliance.Object.rotationDegrees,appliance.PreparationStep-(appliance.CurrentOperation?.requirements?.Count??0));
            if (IsBusy && player != null)
            {
                if (playerSpriteRenderer == null) playerSpriteRenderer = player.GetComponent<SpriteRenderer>();
                if (playerSpriteRenderer != null) playerSpriteRenderer.sortingOrder = Mathf.Max(6, Mathf.RoundToInt(-transform.position.y * 10f) + 10);
            }
            if (CarriedDish?.dishRenderer != null)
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
            if (worker == null) FloatingTextManager.Instance?.ShowWarning(message, transform.position + Vector3.up);
            else Debug.LogWarning("[KitchenActor/Worker] " + message, this);
        }

        public static void PopulateCarrySaveData(SaveData data)
        {
            if (data == null || ActiveActors.Count == 0) return;
            if (data.kitchenCarriedDishes == null) data.kitchenCarriedDishes = new List<ReadyDishSaveEntry>();
            data.kitchenCarriedDishes.Clear();
            foreach (var actor in ActiveActors)
            {
                var d = actor != null ? actor.CarriedDish : null;
                if (d == null || d.recipeData == null) continue;
                data.kitchenCarriedDishes.Add(new ReadyDishSaveEntry { recipeID = d.recipeData.recipeID,
                    appliedDressingID = d.appliedDressing != null ? d.appliedDressing.ingredientID : "",
                    dressingTipBonus = d.dressingTipBonus, heatLevel = d.heatLevel, kitchenMasteryCredited = d.kitchenMasteryCredited });
            }
        }
    }
}
