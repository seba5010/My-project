using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Interaction;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    public enum TableState
    {
        Available,
        Reserved,
        Occupied,
        WaitingFood,
        Eating,
        Dirty,
        Cleaning
    }

    [System.Serializable]
    public class TableSurfaceSlot
    {
        public int slotIndex;
        public string slotId; // "South", "North", "West", "East", "Center"
        public Vector3 localOffset;
        public int sortingOffset;
        public Chair boundChair;
        public DishInstance placedDish;
        public GameObject placeSettingVisual;

        public bool IsOccupied => placedDish != null;
    }

    public class Table : GridObject, IInteractable
    {
        public Table()
        {
            overrideSizeX = 2;
            overrideSizeY = 2;
        }

        private float tablePlayerFocusUntilTime = 0f;
        public bool HasPlayerFocus => (Time.time < tablePlayerFocusUntilTime) || (currentCustomer != null && currentCustomer.HasPlayerFocus);

        public void SetPlayerFocus(float duration = 20f)
        {
            float targetTime = Time.time + duration;
            if (tablePlayerFocusUntilTime >= targetTime) return;
            tablePlayerFocusUntilTime = targetTime;
            if (currentCustomer != null)
            {
                currentCustomer.SetPlayerFocus(duration);
            }
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null) member.SetPlayerFocus(duration);
                }
            }
            VillaDelChef.Workers.WorkerController.NotifyPlayerAttending(currentCustomer, this);
        }

        public void ClearPlayerFocus()
        {
            if (tablePlayerFocusUntilTime <= 0f) return;
            tablePlayerFocusUntilTime = 0f;
            if (currentCustomer != null)
            {
                currentCustomer.ClearPlayerFocus();
            }
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null) member.ClearPlayerFocus();
                }
            }
        }

        public string InteractionPrompt => (tableState == TableState.Dirty || needsCleaning) ? "Mesa Sucia (toca para limpiar)" : (HasPendingOrderToTake ? "Tomar Orden (toca para anotar)" : "Mesa del Restaurante");
        public bool CanInteract => true;
        public void Interact()
        {
            // Directiva expresa del usuario: al presionar a la mesa o cliente, el usuario está atendiéndolo.
            SetPlayerFocus(20f);

            if (tableState == TableState.Dirty || needsCleaning)
            {
                FinishCleaning();
                VillaDelChef.UI.FloatingTextManager.Instance?.Show("✨ ¡Mesa limpia!", transform.position + Vector3.up * 0.5f, Color.green);
                VillaDelChef.Managers.AudioManager.Instance?.PlayCoin();
            }
            else if (HasPendingOrderToTake)
            {
                TakePendingOrderManual();
            }
            else if (HasUnservedOrders())
            {
                KitchenActor.DefaultActor?.RequestServeTable(this);
            }
        }

        [Header("Chairs & Capacity")]
        public List<Chair> chairs = new List<Chair>();

        /// <summary>
        /// Capacidad máxima de comensales que puede admitir esta mesa según su tamaño y configuración.
        /// El tamaño de la mesa en la grilla define la cantidad máxima de personas / sillas asociables:
        /// - 1x1 (Mesa Bistró pequeña): 1 a 2 comensales.
        /// - 2x2 (Mesa estándar de comedor / redonda / terraza): hasta 4 comensales.
        /// - 3x2 / 4x2 (Mesas largas de banquete): 6 a 8 comensales.
        /// </summary>
        public int Capacity
        {
            get
            {
                if (furnitureData != null && furnitureData.maxDinersCapacity > 0)
                {
                    return furnitureData.maxDinersCapacity;
                }
                // Fallback automático derivado de dimensiones físicas en la grilla
                int w = CurrentSizeX;
                int h = CurrentSizeY;
                if (w <= 1 && h <= 1) return 2;
                // 2x2 -> 4; 3x2 -> 6; 4x2 -> 8 (una silla por casilla útil de superficie).
                return Mathf.Max(2, w * h);
            }
        }

        [Header("Sims Surface Rig System")]
        public List<TableSurfaceSlot> surfaceSlots = new List<TableSurfaceSlot>();
        public List<DishInstance> placedDishes = new List<DishInstance>();
        private static Sprite cachedPlacematSprite;
        private static Sprite cachedDirtySprite;

        public void EnsureSurfaceSlots()
        {
            if (surfaceSlots != null && surfaceSlots.Count > 0) return;
            if (surfaceSlots == null) surfaceSlots = new List<TableSurfaceSlot>();

            int w = CurrentSizeX;
            int h = CurrentSizeY;

            if (w <= 1 && h <= 1)
            {
                // 1x1 Small Bistro Table (1 to 2 diners: West/East or South/North)
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 0, slotId = "West", localOffset = new Vector3(-0.18f, 0.14f, 0f), sortingOffset = 3 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 1, slotId = "East", localOffset = new Vector3(0.18f, 0.14f, 0f), sortingOffset = 3 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 2, slotId = "South", localOffset = new Vector3(0f, 0.04f, 0f), sortingOffset = 5 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 3, slotId = "North", localOffset = new Vector3(0f, 0.22f, 0f), sortingOffset = 2 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 4, slotId = "Center", localOffset = new Vector3(0f, 0.14f, 0f), sortingOffset = 3 });
            }
            else
            {
                // 2x2 Standard Dining Table (e.g. table_dining_white, table_wood, table_round)
                // Dispersed slot layout: West/East for 2-top pairs, North/South centered and contained (strictly symmetric)
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 0, slotId = "West", localOffset = new Vector3(-0.40f, 0.16f, 0f), sortingOffset = 3 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 1, slotId = "East", localOffset = new Vector3(0.40f, 0.16f, 0f), sortingOffset = 3 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 2, slotId = "South", localOffset = new Vector3(0f, 0.04f, 0f), sortingOffset = 5 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 3, slotId = "North", localOffset = new Vector3(0f, 0.28f, 0f), sortingOffset = 2 });
                surfaceSlots.Add(new TableSurfaceSlot { slotIndex = 4, slotId = "Center", localOffset = new Vector3(0f, 0.16f, 0f), sortingOffset = 3 });
            }
            RebindChairsToSlots();
        }

        public void RebindChairsToSlots()
        {
            if (surfaceSlots == null || surfaceSlots.Count == 0)
            {
                EnsureSurfaceSlots();
                return;
            }

            if (chairs.Count == 0)
            {
                var sceneChairs = GetComponentsInChildren<Chair>();
                foreach (var sc in sceneChairs)
                {
                    if (sc != null && !chairs.Contains(sc))
                    {
                        chairs.Add(sc);
                        sc.attachedTable = this;
                    }
                }
            }

            foreach (var slot in surfaceSlots)
            {
                slot.boundChair = null;
            }

            foreach (var chair in chairs)
            {
                if (chair == null) continue;
                Vector3 diff = chair.transform.position - transform.position;
                TableSurfaceSlot bestSlot = null;

                if (diff.y < -0.3f && Mathf.Abs(diff.x) < 0.8f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "South" && s.boundChair == null);
                }
                else if (diff.y > 0.3f && Mathf.Abs(diff.x) < 0.8f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "North" && s.boundChair == null);
                }
                else if (diff.x < -0.3f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "West" && s.boundChair == null);
                }
                else if (diff.x > 0.3f)
                {
                    bestSlot = surfaceSlots.Find(s => s.slotId == "East" && s.boundChair == null);
                }

                if (bestSlot == null)
                {
                    bestSlot = surfaceSlots.Find(s => s.boundChair == null && s.slotId != "Center");
                }

                if (bestSlot != null)
                {
                    bestSlot.boundChair = chair;
                }
            }
        }

        public TableSurfaceSlot FindSlotForCustomer(CustomerController customer)
        {
            EnsureSurfaceSlots();
            if (customer != null)
            {
                if (customer.assignedChair != null)
                {
                    var match = surfaceSlots.Find(s => s.boundChair == customer.assignedChair && !s.IsOccupied);
                    if (match != null) return match;
                }

                TableSurfaceSlot closest = null;
                float minDist = float.MaxValue;
                foreach (var s in surfaceSlots)
                {
                    if (s.IsOccupied) continue;
                    Vector3 worldSlotPos = transform.position + s.localOffset;
                    float d = Vector3.Distance(worldSlotPos, customer.transform.position);
                    if (d < minDist)
                    {
                        minDist = d;
                        closest = s;
                    }
                }
                if (closest != null) return closest;
            }

            var freeSlot = surfaceSlots.Find(s => !s.IsOccupied);
            if (freeSlot != null) return freeSlot;

            return surfaceSlots.Count > 0 ? surfaceSlots[0] : null;
        }

        private void Start()
        {
            if (!gameObject.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
            {
                gameObject.name = $"Table_{gridPosition.x}_{gridPosition.y}";
            }
            EnsureSurfaceSlots();
            AutoDetectAdjacentChairs();
            EnsureNumberDisplay();
        }

        public override void Setup(FurnitureSO data, Vector2Int pos, int rotation = 0)
        {
            base.Setup(data, pos, rotation);
            if (!gameObject.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
            {
                gameObject.name = $"Table_{pos.x}_{pos.y}";
            }
            EnsureSurfaceSlots();
            AutoDetectAdjacentChairs();
            EnsureNumberDisplay();
        }

        public bool RegisterChair(Chair chair)
        {
            if (chair == null) return false;
            if (chairs.Contains(chair)) return true;
            if (chairs.Count >= Capacity) return false;

            chairs.Add(chair);
            chair.attachedTable = this;
            chair.UpdateChairFacing(this);
            RebindChairsToSlots();
            return true;
        }

        public void UnregisterChair(Chair chair, bool reparent = true)
        {
            if (chair == null) return;
            if (chairs.Contains(chair))
            {
                chairs.Remove(chair);
                if (chair.attachedTable == this) chair.attachedTable = null;
                RebindChairsToSlots();

                // NUNCA intentar reparentar si la silla o la mesa están siendo destruidas, o si la escena se está descargando
                if (reparent && !chair.IsBeingDestroyed && !this.IsBeingDestroyed && chair.gameObject != null && chair.gameObject.scene.isLoaded)
                {
                    if (chair.transform != null && chair.transform.parent == transform)
                    {
                        chair.transform.SetParent(transform.parent, true);
                    }
                }
            }
        }

        public void UnlinkAllChairs(bool reparent = true)
        {
            foreach (var chair in chairs)
            {
                if (chair != null)
                {
                    if (chair.attachedTable == this)
                    {
                        chair.attachedTable = null;
                    }

                    // NUNCA intentar reparentar si la silla o la mesa están siendo destruidas, o si la escena se está descargando
                    if (reparent && !chair.IsBeingDestroyed && !this.IsBeingDestroyed && chair.gameObject != null && chair.gameObject.scene.isLoaded)
                    {
                        if (chair.transform != null && chair.transform.parent == transform)
                        {
                            chair.transform.SetParent(transform.parent, true);
                        }
                    }
                }
            }
            chairs.Clear();
            RebindChairsToSlots();
        }

        /// <summary>
        /// Escanea el perímetro contiguo a la mesa en el GridManager para vincular sillas adyacentes
        /// automáticamente hasta alcanzar la capacidad máxima (Capacity) de la mesa.
        /// </summary>
        public void AutoDetectAdjacentChairs()
        {
            if (GridManager.Instance == null) return;

            chairs.RemoveAll(c => c == null);

            int startX = gridPosition.x;
            int startY = gridPosition.y;
            int width = CurrentSizeX;
            int height = CurrentSizeY;

            // Revisar todo el perímetro exterior (1 casilla de distancia alrededor de la mesa)
            for (int x = startX - 1; x <= startX + width; x++)
            {
                for (int y = startY - 1; y <= startY + height; y++)
                {
                    // Saltar celdas interiores ocupadas por la propia mesa
                    if (x >= startX && x < startX + width && y >= startY && y < startY + height)
                        continue;

                    if (chairs.Count >= Capacity) return;

                    var cell = GridManager.Instance.GetCell(x, y);
                    if (cell != null && cell.occupyingObject is Chair chair)
                    {
                        if (chair.attachedTable == null || chair.attachedTable == this)
                        {
                            RegisterChair(chair);
                        }
                    }
                }
            }
        }

        [Header("Plates Spot")]
        public Transform dishSpot;

        [Header("Visual Feedback")]
        public GameObject dirtyIndicator;

        [Header("State")]
        public TableState tableState = TableState.Available;
        public CustomerController currentCustomer;
        public bool isReserved = false;
        public bool isCleaningReserved = false;
        public bool isOrderTakingReserved = false;
        public int tableNumber = 0;
        public RecipeSO currentOrder;
        public RecipeSO tableCoordinatedDish;
        public DishInstance servedDish;
        public bool needsCleaning = false;

        public bool HasPendingOrderToTake
        {
            get
            {
                if (currentParty != null && currentParty.members != null)
                {
                    foreach (var member in currentParty.members)
                    {
                        if (member != null && member.currentState == CustomerState.WaitingForOrderTaking)
                            return true;
                    }
                }
                return currentCustomer != null && currentCustomer.currentState == CustomerState.WaitingForOrderTaking;
            }
        }

        public CustomerController GetCustomerWaitingForOrderTaking()
        {
            if (currentParty != null && currentParty.members != null)
            {
                foreach (var member in currentParty.members)
                {
                    if (member != null && member.currentState == CustomerState.WaitingForOrderTaking)
                        return member;
                }
            }
            if (currentCustomer != null && currentCustomer.currentState == CustomerState.WaitingForOrderTaking)
            {
                return currentCustomer;
            }
            return null;
        }

        public bool TakePendingOrderManual()
        {
            SetPlayerFocus(20f);
            CustomerController cust = GetCustomerWaitingForOrderTaking();
            if (cust != null)
            {
                cust.SetPlayerFocus(20f);
                return cust.ConfirmOrderTaken(null);
            }
            return false;
        }

        public void SetTableNumber(int number)
        {
            tableNumber = number;
            EnsureNumberDisplay();
            var display = GetComponent<TableNumberDisplay>();
            if (display != null)
            {
                display.RefreshNumber(number);
            }
        }

        public void EnsureNumberDisplay()
        {
            if (GetComponent<TableNumberDisplay>() == null)
            {
                gameObject.AddComponent<TableNumberDisplay>();
            }
        }

        public bool HasAvailableChair()
        {
            if (isReserved || needsCleaning || isCleaningReserved || tableState != TableState.Available) return false;

            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied)
                {
                    return true;
                }
            }
            return false;
        }

        public Chair GetFirstAvailableChair()
        {
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied)
                {
                    return chair;
                }
            }
            return null;
        }

        [Header("Party Reservation")]
        public CustomerPartyController currentParty;

        public bool CanAccommodateParty(int partySize)
        {
            if (isReserved || needsCleaning || isCleaningReserved || tableState != TableState.Available) return false;
            if (partySize > Capacity) return false;

            int availableChairs = 0;
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied) availableChairs++;
            }
            return availableChairs >= partySize;
        }

        public List<Chair> ReserveForParty(CustomerPartyController party, int partySize)
        {
            List<Chair> reserved = new List<Chair>();
            if (party == null || !CanAccommodateParty(partySize)) return reserved;

            currentParty = party;
            isReserved = true;
            tableState = TableState.Reserved;
            foreach (var chair in chairs)
            {
                if (chair != null && !chair.isOccupied && reserved.Count < partySize)
                {
                    chair.SetOccupied(true);
                    reserved.Add(chair);
                }
            }
            return reserved;
        }

        public void CancelPartyReservation(CustomerPartyController party)
        {
            if (currentParty == party)
            {
                if (party != null && party.members != null)
                {
                    pendingDinerOrders.RemoveAll(order => order.customer != null && party.members.Contains(order.customer));
                }
                currentParty = null;
                isReserved = false;
                foreach (var chair in chairs)
                {
                    if (chair != null) chair.SetOccupied(false);
                }
                currentOrder = pendingDinerOrders.Find(order => !order.isServed)?.recipe;
                tableCoordinatedDish = null;
                if (tableState != TableState.Dirty && tableState != TableState.Cleaning && !needsCleaning)
                {
                    tableState = pendingDinerOrders.Exists(order => !order.isServed) ? TableState.WaitingFood : TableState.Available;
                }
            }
        }

        public void ReserveForCustomer(CustomerController customer)
        {
            currentCustomer = customer;
            isReserved = true;
            tableState = TableState.Reserved;
        }

        /// <summary>
        /// Cancela la reserva de mesa realizada por un comensal (por ejemplo por fallo de pathfinding o salida prematura).
        /// Garantiza liberación atómica de silla y estado Available sin afectar mesas sucias o en proceso de limpieza.
        /// </summary>
        public void CancelCustomerReservation(CustomerController customer)
        {
            RemoveDinerOrder(customer);
            // REGLA CRÍTICA FASE 7.0.2: Si la mesa está sucia o en limpieza, NUNCA convertirla a Available accidentalmente
            if (tableState == TableState.Dirty || tableState == TableState.Cleaning || needsCleaning)
            {
                if (currentCustomer == customer)
                {
                    currentCustomer = null;
                }
                return;
            }

            if (currentCustomer == null || currentCustomer == customer)
            {
                currentCustomer = null;
                isReserved = false;
                tableState = TableState.Available;
                currentOrder = null;
                tableCoordinatedDish = null;
                needsCleaning = false;
                isCleaningReserved = false;

                foreach (var chair in chairs)
                {
                    if (chair != null) chair.SetOccupied(false);
                }
            }
        }

        public void CustomerSeated(CustomerController customer)
        {
            currentCustomer = customer;
            isReserved = false;
            tableState = TableState.Occupied;
        }

        [System.Serializable]
        public class DinerOrderInfo
        {
            public CustomerController customer;
            public RecipeSO recipe;
            public bool isServed;
            public bool isDeliveryReserved;
            public DishInstance deliveredDish;
            public string episodeOrderId; // ID de comanda de episodio narrativo (StoryEpisodeService)
        }

        public List<DinerOrderInfo> pendingDinerOrders = new List<DinerOrderInfo>();

        public void RegisterDinerOrder(CustomerController customer, RecipeSO order)
        {
            if (customer == null || order == null) return;
            var existing = pendingDinerOrders.Find(o => o.customer == customer);
            if (existing != null)
            {
                existing.recipe = order;
                existing.isServed = false;
                existing.isDeliveryReserved = false;
                existing.deliveredDish = null;
                existing.episodeOrderId = customer.CurrentEpisodeOrderId;
            }
            else
            {
                pendingDinerOrders.Add(new DinerOrderInfo
                {
                    customer = customer,
                    recipe = order,
                    isServed = false,
                    isDeliveryReserved = false,
                    deliveredDish = null,
                    episodeOrderId = customer.CurrentEpisodeOrderId
                });
            }

            currentOrder = order;
            if (tableCoordinatedDish == null) tableCoordinatedDish = order;
            tableState = TableState.WaitingFood;
        }

        public DinerOrderInfo FindPendingOrderForRecipe(RecipeSO recipe)
        {
            if (recipe == null) return null;
            return pendingDinerOrders.Find(o => !o.isServed && o.customer != null && o.recipe != null && o.recipe.recipeID == recipe.recipeID);
        }

        public DinerOrderInfo FindUnreservedOrderForRecipe(RecipeSO recipe)
        {
            if (recipe == null) return null;
            return pendingDinerOrders.Find(o => !o.isServed && !o.isDeliveryReserved && o.customer != null && o.customer.currentState == CustomerState.WaitingForFood && o.recipe != null && o.recipe.recipeID == recipe.recipeID);
        }

        public bool FulfillDinerOrder(DinerOrderInfo order, DishInstance dish)
        {
            if (order == null || dish == null || dish.recipeData == null || order.recipe == null
                || order.isServed || !pendingDinerOrders.Contains(order)
                || dish.recipeData.recipeID != order.recipe.recipeID)
            {
                return false;
            }
            order.isServed = true;
            order.isDeliveryReserved = false;
            order.deliveredDish = dish;

            bool allServed = true;
            foreach (var o in pendingDinerOrders)
            {
                if (!o.isServed)
                {
                    allServed = false;
                    break;
                }
            }

            if (allServed)
            {
                tableState = TableState.Eating;
            }
            else
            {
                tableState = TableState.WaitingFood;
            }
            return true;
        }

        public void RemoveDinerOrder(CustomerController customer)
        {
            if (customer == null) return;
            pendingDinerOrders.RemoveAll(o => o.customer == customer);
            if (pendingDinerOrders.Count == 0 && tableState == TableState.WaitingFood)
            {
                currentOrder = null;
            }
        }

        public void SetWaitingOrder(RecipeSO order)
        {
            currentOrder = order;
            tableState = TableState.WaitingFood;
            if (currentCustomer != null)
            {
                RegisterDinerOrder(currentCustomer, order);
            }
        }

        public bool HasUnservedOrders()
        {
            if (pendingDinerOrders == null || pendingDinerOrders.Count == 0) return currentOrder != null;
            foreach (var o in pendingDinerOrders)
            {
                if (!o.isServed) return true;
            }
            return false;
        }

        public void PlaceDish(DishInstance dish, Customers.CustomerController targetCustomer = null)
        {
            DinerOrderInfo matchingOrder = null;
            if (dish != null && pendingDinerOrders != null && pendingDinerOrders.Count > 0)
            {
                if (targetCustomer != null)
                {
                    matchingOrder = pendingDinerOrders.Find(o => o.customer == targetCustomer && OrderMatchesDish(o, dish));
                }
                else if (dish.targetCustomer is Customers.CustomerController directCustomer)
                {
                    matchingOrder = pendingDinerOrders.Find(o => o.customer == directCustomer && OrderMatchesDish(o, dish));
                }
                else if (dish.targetDinerOrder is DinerOrderInfo orderInfo)
                {
                    if (pendingDinerOrders.Contains(orderInfo) && OrderMatchesDish(orderInfo, dish)) matchingOrder = orderInfo;
                }
                else
                {
                    matchingOrder = pendingDinerOrders.Find(o => OrderMatchesDish(o, dish));
                }
                if (matchingOrder == null)
                {
                    Debug.LogWarning("[Table] El plato no coincide con ningun pedido pendiente; la mesa lo rechazo.");
                    return;
                }
            }

            servedDish = dish;

            if (dish != null)
            {
                if (!placedDishes.Contains(dish))
                {
                    placedDishes.Add(dish);
                }

                CustomerController customerForPlacement = targetCustomer != null ? targetCustomer : matchingOrder?.customer;
                TableSurfaceSlot slot = FindSlotForCustomer(customerForPlacement);

                dish.transform.SetParent(transform);

                SpriteRenderer tableSR = GetComponent<SpriteRenderer>();
                int baseOrder = tableSR != null ? tableSR.sortingOrder : 10;

                if (slot != null)
                {
                    slot.placedDish = dish;
                    dish.transform.localPosition = slot.localOffset;

                    int dishOrder = baseOrder + slot.sortingOffset;
                    SpriteRenderer dishSR = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();
                    if (dishSR != null)
                    {
                        dishSR.sortingOrder = dishOrder;
                    }
                    var childRenderers = dish.GetComponentsInChildren<SpriteRenderer>();
                    foreach (var cr in childRenderers)
                    {
                        if (cr != dishSR) cr.sortingOrder = dishOrder + 1;
                    }

                    EnsurePlaceSettingVisual(slot, transform, baseOrder);
                }
                else
                {
                    Vector3 targetLocalPos = dishSpot != null ? dishSpot.localPosition : new Vector3(0f, 0.2f, 0f);
                    dish.transform.localPosition = targetLocalPos;
                }

                dish.RefreshPresentationScale();
                dish.motionAnimator?.RecalibrateOrigin(dish.transform.localPosition);
                dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);
                dish.TriggerServeBounce(0.12f, 0.32f);

                if (customerForPlacement != null)
                {
                    customerForPlacement.personalDish = dish;
                }

                if (matchingOrder != null)
                {
                    FulfillDinerOrder(matchingOrder, dish);
                }
            }

            if (pendingDinerOrders != null && pendingDinerOrders.Count > 0)
            {
                bool allServed = true;
                foreach (var o in pendingDinerOrders)
                {
                    if (!o.isServed)
                    {
                        allServed = false;
                        break;
                    }
                }
                tableState = allServed ? TableState.Eating : TableState.WaitingFood;
            }
            else
            {
                tableState = TableState.Eating;
            }
        }

        private void EnsurePlaceSettingVisual(TableSurfaceSlot slot, Transform parentT, int baseOrder)
        {
            if (slot == null) return;
            if (slot.placeSettingVisual == null)
            {
                GameObject placematGO = new GameObject($"Placemat_{slot.slotId}");
                placematGO.transform.SetParent(parentT);
                placematGO.transform.localPosition = slot.localOffset + new Vector3(0f, -0.02f, 0f);
                SpriteRenderer sr = placematGO.AddComponent<SpriteRenderer>();
                if (cachedPlacematSprite == null)
                {
                    cachedPlacematSprite = Resources.Load<Sprite>("Decorations/prop_placemat_linen");
                }
                sr.sprite = cachedPlacematSprite;
                sr.sortingOrder = baseOrder + slot.sortingOffset - 1;
                slot.placeSettingVisual = placematGO;
            }
            if (slot.placeSettingVisual != null)
            {
                slot.placeSettingVisual.SetActive(true);
            }
        }

        public DishInstance GetDishForCustomer(CustomerController customer)
        {
            if (customer == null) return servedDish;
            if (customer.personalDish != null) return customer.personalDish;

            if (surfaceSlots != null)
            {
                foreach (var slot in surfaceSlots)
                {
                    if (slot.boundChair != null && slot.boundChair == customer.assignedChair && slot.placedDish != null)
                    {
                        return slot.placedDish;
                    }
                }
            }

            if (pendingDinerOrders != null)
            {
                var order = pendingDinerOrders.Find(o => o.customer == customer);
                if (order != null && order.deliveredDish != null)
                {
                    return order.deliveredDish;
                }
            }

            return servedDish;
        }

        private static bool OrderMatchesDish(DinerOrderInfo order, DishInstance dish)
        {
            return order != null && !order.isServed && order.customer != null && order.recipe != null
                && dish != null && dish.recipeData != null && order.recipe.recipeID == dish.recipeData.recipeID;
        }

        public void MarkDirty()
        {
            tableState = TableState.Dirty;
            needsCleaning = true;
            isCleaningReserved = false;
            currentCustomer = null;

            if (dirtyIndicator != null)
            {
                dirtyIndicator.SetActive(true);
            }
            else
            {
                // Ensure dirty visual exists if no explicit prefab child
                CreateDefaultDirtyVisual();
            }

            foreach (var chair in chairs)
            {
                if (chair != null) chair.SetOccupied(false);
            }
        }

        public void StartCleaning()
        {
            tableState = TableState.Cleaning;
            isCleaningReserved = true;
        }

        public void FinishCleaning()
        {
            ClearAllPlacedDishes();

            if (dirtyIndicator != null)
            {
                dirtyIndicator.SetActive(false);
            }

            currentOrder = null;
            currentCustomer = null;
            tableCoordinatedDish = null;
            pendingDinerOrders.Clear();
            isReserved = false;
            isCleaningReserved = false;
            needsCleaning = false;
            tableState = TableState.Available;
        }

        public void ClearAllPlacedDishes()
        {
            if (placedDishes != null)
            {
                foreach (var d in placedDishes)
                {
                    if (d != null)
                    {
                        if (Application.isPlaying) Destroy(d.gameObject);
                        else DestroyImmediate(d.gameObject);
                    }
                }
                placedDishes.Clear();
            }

            if (servedDish != null)
            {
                if (Application.isPlaying) Destroy(servedDish.gameObject);
                else DestroyImmediate(servedDish.gameObject);
            }
            servedDish = null;

            if (surfaceSlots != null)
            {
                foreach (var slot in surfaceSlots)
                {
                    slot.placedDish = null;
                    if (slot.placeSettingVisual != null)
                    {
                        slot.placeSettingVisual.SetActive(false);
                    }
                }
            }
        }

        public void ClearTable()
        {
            // If the table is dirty or being cleaned, do NOT reset it to Available!
            if (tableState == TableState.Dirty || tableState == TableState.Cleaning || needsCleaning)
            {
                currentCustomer = null;
                return;
            }
            FinishCleaning();
        }

        private void CreateDefaultDirtyVisual()
        {
            if (dirtyIndicator == null)
            {
                dirtyIndicator = new GameObject("DirtyVisual");
                dirtyIndicator.transform.SetParent(transform);
                dirtyIndicator.transform.localPosition = new Vector3(0f, 0.22f, 0f);

                SpriteRenderer sr = dirtyIndicator.AddComponent<SpriteRenderer>();
                SpriteRenderer baseSR = GetComponent<SpriteRenderer>();
                sr.sortingOrder = (baseSR != null ? baseSR.sortingOrder : 10) + 7;

                if (cachedDirtySprite == null)
                {
                    cachedDirtySprite = Resources.Load<Sprite>("Decorations/prop_table_dirty_dishes");
                }

                if (cachedDirtySprite != null)
                {
                    sr.sprite = cachedDirtySprite;
                }
                else
                {
                    sr.color = new Color(0.85f, 0.80f, 0.75f, 0.9f);
                }
            }
            dirtyIndicator.SetActive(true);
        }

        protected override void OnDestroy()
        {
            IsBeingDestroyed = true;
            ClearAllPlacedDishes();
            UnlinkAllChairs(reparent: false);
            base.OnDestroy();
        }
    }
}

