using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Cooking;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Servicio de datos para la Pizarra de Comandas (OrderBoard).
    /// Suscribe a eventos del juego y expone GetActiveOrders() para la UI.
    /// No contiene lógica de UI ni referencias a MonoBehaviours visuales.
    /// </summary>
    public class OrderBoardService : MonoBehaviour
    {
        public static OrderBoardService Instance { get; private set; }

        // Estado interno de pedidos activos
        private readonly Dictionary<string, ActiveOrderInfo> _activeOrders = new Dictionary<string, ActiveOrderInfo>();
        private readonly HashSet<DishInstance> _readyDishes = new HashSet<DishInstance>();
        private readonly List<string> _keysToRemoveScratch = new List<string>();
        private readonly List<OrderOutcome> _outcomesScratch = new List<OrderOutcome>();
        private bool _isDispatchingOutcomes;
        private readonly object _lock = new object();
        private bool subscribed;
        private RestaurantOperatingManager boundOperatingManager;

        // Eventos para notificar a la UI
        public static event Action OnOrdersChanged;
        public static event Action<OrderOutcome> OnOrderFinalized;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying)
                    DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            Shutdown();
            if (Instance == this) Instance = null;
        }

        private void OnEnable() => Initialize();
        private void OnDisable() => Shutdown();

        public void Initialize()
        {
            if (Instance == null) Instance = this;
            if (Instance != this || subscribed) return;
            GameEvents.OnCustomerOrdered += OnCustomerOrderedHandler;
            GameEvents.OnCustomerServed += OnCustomerServedHandler;
            GameEvents.OnCustomerLeft += OnCustomerLeftHandler;
            GameEvents.OnDishReady += OnDishReadyHandler;
            GameEvents.OnDishBurnt += OnDishBurntHandler;
            GameEvents.OnDishDelivered += OnDishDeliveredHandler;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
            subscribed = true;
            AttachOperatingManager(RestaurantOperatingManager.Instance);

            // ResumeWaiting puede haber registrado la comanda antes de que existiera el servicio.
            bool restored = false;
            foreach (Table table in FindObjectsByType<Table>())
            {
                if (table.pendingDinerOrders == null) continue;
                foreach (var order in table.pendingDinerOrders)
                {
                    if (order == null || order.isServed || order.customer == null || order.recipe == null) continue;
                    RegisterOrUpdateOrder(order, table);
                    restored = true;
                }
            }
            if (restored) NotifyOrdersChanged();
        }

        public void Shutdown()
        {
            if (!subscribed) return;
            GameEvents.OnCustomerOrdered -= OnCustomerOrderedHandler;
            GameEvents.OnCustomerServed -= OnCustomerServedHandler;
            GameEvents.OnCustomerLeft -= OnCustomerLeftHandler;
            GameEvents.OnDishReady -= OnDishReadyHandler;
            GameEvents.OnDishBurnt -= OnDishBurntHandler;
            GameEvents.OnDishDelivered -= OnDishDeliveredHandler;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            DetachOperatingManager();
            lock (_lock) _readyDishes.Clear();
            subscribed = false;
        }

        public void AttachOperatingManager(RestaurantOperatingManager manager)
        {
            if (manager == null || manager == boundOperatingManager) return;
            DetachOperatingManager();
            boundOperatingManager = manager;
            boundOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
        }

        public void DetachOperatingManager()
        {
            if (boundOperatingManager != null)
            {
                boundOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                boundOperatingManager = null;
            }
        }

        private void HandleOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            if (phase == RestaurantOperatingState.Closed)
            {
                CancelAllOrdersForClosing();
            }
        }

        /// <summary>
        /// Cancela y limpia cualquier comanda pendiente al cerrarse por completo el restaurante.
        /// </summary>
        public void CancelAllOrdersForClosing()
        {
            List<OrderOutcome> outcomes = null;
            bool changed;
            lock (_lock)
            {
                changed = _activeOrders.Count > 0 || _readyDishes.Count > 0;
                foreach (ActiveOrderInfo orderInfo in _activeOrders.Values)
                {
                    if (orderInfo == null) continue;
                    if (orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
                    {
                        orderInfo.state = OrderState.Cancelled;
                        orderInfo.lastUpdateTime = Time.time;
                        (outcomes ??= new List<OrderOutcome>()).Add(CreateOutcome(orderInfo, false));
                    }
                    orderInfo.readyDish = null;
                }
                _activeOrders.Clear();
                _readyDishes.Clear();
            }

            if (outcomes != null)
            {
                for (int i = 0; i < outcomes.Count; i++)
                {
                    NotifyOrderFinalized(outcomes[i]);
                }
            }
            if (changed) NotifyOrdersChanged();
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (Save.SaveManager.IsNonRestaurantGameplayScene(scene.name) ||
                string.Equals(scene.name, "00_Boot", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene.name, "01_MainMenu", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene.name, "03_Prologue", StringComparison.OrdinalIgnoreCase))
            {
                ClearAllOrders();
            }
            else
            {
                AttachOperatingManager(RestaurantOperatingManager.Instance);
                PurgeStaleOrders();
            }
        }

        /// <summary>
        /// D20: Limpia todas las órdenes en memoria (usado al abandonar 02_Restaurant).
        /// </summary>
        public void ClearAllOrders()
        {
            bool changed;
            lock (_lock)
            {
                changed = _activeOrders.Count > 0;
                _activeOrders.Clear();
                _readyDishes.Clear();
            }
            if (changed) NotifyOrdersChanged();
        }

        /// <summary>
        /// D20: Elimina órdenes cuyas referencias de escena (Table o CustomerController) fueron destruidas.
        /// </summary>
        public int PurgeStaleOrders()
        {
            int removed = 0;
            bool changed = false;
            lock (_lock)
            {
                _keysToRemoveScratch.Clear();
                foreach (var kvp in _activeOrders)
                {
                    ActiveOrderInfo info = kvp.Value;
                    if (info == null || info.table == null || info.customer == null)
                    {
                        _keysToRemoveScratch.Add(kvp.Key);
                    }
                }
                for (int i = 0; i < _keysToRemoveScratch.Count; i++)
                {
                    string key = _keysToRemoveScratch[i];
                    if (_activeOrders.TryGetValue(key, out ActiveOrderInfo stale) && stale != null && stale.readyDish != null)
                    {
                        _readyDishes.Remove(stale.readyDish);
                        stale.readyDish = null;
                    }
                    if (_activeOrders.Remove(key)) removed++;
                }
                _keysToRemoveScratch.Clear();

                foreach (ActiveOrderInfo info in _activeOrders.Values)
                {
                    if (info == null) continue;
                    if (info.state == OrderState.Ready)
                    {
                        DishInstance ready = info.readyDish;
                        bool dishMissing = ready == null;
                        bool dishReserved = !dishMissing && ready.isReserved;
                        bool dishUnsafe = !dishMissing && (!ready.isCooked || !ready.IsSafeToServe());
                        if (dishMissing || dishReserved || dishUnsafe)
                        {
                            if (!ReferenceEquals(ready, null)) _readyDishes.Remove(ready);
                            info.readyDish = null;
                            info.state = OrderState.Pending;
                            info.lastUpdateTime = Time.time;
                            changed = true;
                        }
                    }
                    else if (!ReferenceEquals(info.readyDish, null) && (info.state == OrderState.Delivered || info.state == OrderState.Cancelled))
                    {
                        _readyDishes.Remove(info.readyDish);
                        info.readyDish = null;
                        changed = true;
                    }
                }

                int before = _readyDishes.Count;
                _readyDishes.RemoveWhere(d => d == null);
                if (_readyDishes.Count != before) changed = true;
            }
            if (removed > 0 || changed) NotifyOrdersChanged();
            return removed;
        }

        // ==================== EVENT HANDLERS ====================

        private void OnCustomerOrderedHandler(object customerObj)
        {
            if (customerObj is CustomerController customer)
            {
                // El cliente ya debería tener su pedido registrado en la mesa
                // Buscar la orden en la mesa asociada
                if (customer.assignedTable != null)
                {
                    foreach (var dinerOrder in customer.assignedTable.pendingDinerOrders)
                    {
                        if (dinerOrder.customer == customer && !dinerOrder.isServed)
                        {
                            RegisterOrUpdateOrder(dinerOrder, customer.assignedTable);
                            break;
                        }
                    }
                }
                NotifyOrdersChanged();
            }
        }

        private void OnCustomerServedHandler(object customerObj, bool satisfied)
        {
            if (customerObj is CustomerController customer)
            {
                List<OrderOutcome> outcomes = new List<OrderOutcome>();
                List<DishInstance> releasedDishes = null;
                lock (_lock)
                {
                    foreach (var orderInfo in _activeOrders.Values)
                    {
                        if (orderInfo.customer == customer &&
                            orderInfo.customerSessionId == customer.CustomerSessionId &&
                            orderInfo.state != OrderState.Delivered &&
                            orderInfo.state != OrderState.Cancelled)
                        {
                            DishInstance ready = orderInfo.readyDish;
                            if (!ReferenceEquals(ready, null))
                            {
                                _readyDishes.Remove(ready);
                                (releasedDishes ??= new List<DishInstance>()).Add(ready);
                            }
                            orderInfo.readyDish = null;
                            orderInfo.state = satisfied ? OrderState.Delivered : OrderState.Cancelled;
                            orderInfo.lastUpdateTime = Time.time;
                            outcomes.Add(CreateOutcome(orderInfo, satisfied));
                        }
                    }

                    ReassignReleasedCounterDishes(releasedDishes);
                }
                foreach (OrderOutcome outcome in outcomes) NotifyOrderFinalized(outcome);
                NotifyOrdersChanged();
            }
        }

        internal void CancelForClosing(CustomerController customer) => OnCustomerLeftHandler(customer);

        private void OnCustomerLeftHandler(object customerObj)
        {
            if (customerObj is CustomerController customer)
            {
                bool usingScratch = !_isDispatchingOutcomes;
                List<OrderOutcome> outcomes = usingScratch ? _outcomesScratch : new List<OrderOutcome>();
                if (usingScratch) outcomes.Clear();

                List<DishInstance> releasedDishes = null;
                lock (_lock)
                {
                    _keysToRemoveScratch.Clear();
                    foreach (var kvp in _activeOrders)
                    {
                        ActiveOrderInfo info = kvp.Value;
                        if (info != null && info.customer == customer && info.customerSessionId == customer.CustomerSessionId)
                        {
                            _keysToRemoveScratch.Add(kvp.Key);
                        }
                    }

                    for (int i = 0; i < _keysToRemoveScratch.Count; i++)
                    {
                        string key = _keysToRemoveScratch[i];
                        ActiveOrderInfo orderInfo = _activeOrders[key];
                        DishInstance ready = orderInfo.readyDish;
                        if (!ReferenceEquals(ready, null))
                        {
                            _readyDishes.Remove(ready);
                            (releasedDishes ??= new List<DishInstance>()).Add(ready);
                        }
                        orderInfo.readyDish = null;
                        if (orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
                        {
                            orderInfo.state = OrderState.Cancelled;
                            orderInfo.lastUpdateTime = Time.time;
                            outcomes.Add(CreateOutcome(orderInfo, false));
                        }
                        _activeOrders.Remove(key);
                    }
                    _keysToRemoveScratch.Clear();

                    ReassignReleasedCounterDishes(releasedDishes);
                }

                if (usingScratch) _isDispatchingOutcomes = true;
                try
                {
                    for (int i = 0; i < outcomes.Count; i++)
                    {
                        NotifyOrderFinalized(outcomes[i]);
                    }
                }
                finally
                {
                    if (usingScratch)
                    {
                        outcomes.Clear();
                        _isDispatchingOutcomes = false;
                    }
                }
                NotifyOrdersChanged();
            }
        }

        private void OnDishReadyHandler(object dishObj)
        {
            if (!(dishObj is DishInstance dish) || dish == null) return;

            bool changed = false;
            lock (_lock)
            {
                changed = TryAssignReadyDishToBestOrder(dish);
            }
            if (changed) NotifyOrdersChanged();
        }

        private void OnDishDeliveredHandler(object dishObj, object tableObj)
        {
            DishInstance deliveredDish = dishObj as DishInstance;
            List<DishInstance> releasedDishes = null;
            bool changed = false;

            lock (_lock)
            {
                if (deliveredDish != null)
                {
                    _readyDishes.Remove(deliveredDish);
                }

                foreach (ActiveOrderInfo orderInfo in _activeOrders.Values)
                {
                    if (orderInfo == null || orderInfo.state == OrderState.Delivered || orderInfo.state == OrderState.Cancelled)
                        continue;

                    Table.DinerOrderInfo ticket = FindTicket(orderInfo);
                    bool ticketServed = ticket == null || ticket.isServed;

                    if (deliveredDish != null && orderInfo.readyDish == deliveredDish)
                    {
                        orderInfo.readyDish = null;
                        if (!ticketServed)
                        {
                            orderInfo.state = ticket.isDeliveryReserved ? OrderState.Cooking : OrderState.Pending;
                            orderInfo.lastUpdateTime = Time.time;
                        }
                        changed = true;
                    }
                    else if (ticketServed && orderInfo.readyDish != null)
                    {
                        DishInstance orphanReady = orderInfo.readyDish;
                        _readyDishes.Remove(orphanReady);
                        orderInfo.readyDish = null;
                        (releasedDishes ??= new List<DishInstance>()).Add(orphanReady);
                        changed = true;
                    }
                    else if (ticketServed)
                    {
                        changed = true;
                    }
                }

                if (ReassignReleasedCounterDishes(releasedDishes))
                {
                    changed = true;
                }
            }

            if (changed) NotifyOrdersChanged();
        }

        private bool ReassignReleasedCounterDishes(List<DishInstance> releasedDishes)
        {
            if (releasedDishes == null || releasedDishes.Count == 0) return false;
            DeliveryCounter counter = DeliveryCounter.Instance;
            if (counter == null || counter.readyDishes == null) return false;

            bool reassigned = false;
            for (int i = 0; i < releasedDishes.Count; i++)
            {
                DishInstance candidate = releasedDishes[i];
                if (candidate != null && counter.readyDishes.Contains(candidate))
                {
                    if (TryAssignReadyDishToBestOrder(candidate))
                    {
                        reassigned = true;
                    }
                }
            }
            return reassigned;
        }

        private bool TryAssignReadyDishToBestOrder(DishInstance dish)
        {
            if (dish == null || dish.recipeData == null) return false;
            if (!dish.isCooked || dish.isReserved || !dish.IsSafeToServe()) return false;

            string recipeId = dish.recipeData.recipeID;
            if (string.IsNullOrEmpty(recipeId)) return false;
            if (_readyDishes.Contains(dish)) return false;

            ActiveOrderInfo bestOrder = null;
            foreach (ActiveOrderInfo orderInfo in _activeOrders.Values)
            {
                if (orderInfo == null || orderInfo.recipe == null) continue;
                if (orderInfo.recipe.recipeID != recipeId) continue;
                if (orderInfo.state == OrderState.Delivered || orderInfo.state == OrderState.Cancelled || orderInfo.state == OrderState.Ready) continue;

                Table.DinerOrderInfo ticket = FindTicket(orderInfo);
                if (ticket == null || ticket.isServed || ticket.isDeliveryReserved) continue;

                if (bestOrder == null || CompareByUrgency(orderInfo, bestOrder) < 0)
                {
                    bestOrder = orderInfo;
                }
            }

            if (bestOrder == null) return false;

            _readyDishes.Add(dish);
            bestOrder.readyDish = dish;
            bestOrder.state = OrderState.Ready;
            bestOrder.lastUpdateTime = Time.time;
            return true;
        }

        private void OnDishBurntHandler(object stationObj)
        {
            if (!(stationObj is CookingStation station) || station == null || station.currentRecipe == null) return;
            DishInstance burntDish = station.FinishedDish;

            string recipeId = station.currentRecipe.recipeID;
            if (string.IsNullOrEmpty(recipeId)) return;

            bool changed = false;
            lock (_lock)
            {
                bool wasTracked = burntDish != null && _readyDishes.Remove(burntDish);

                ActiveOrderInfo linked = null;
                if (burntDish != null)
                {
                    foreach (ActiveOrderInfo orderInfo in _activeOrders.Values)
                    {
                        if (orderInfo == null || orderInfo.state != OrderState.Ready) continue;
                        if (orderInfo.readyDish == burntDish)
                        {
                            linked = orderInfo;
                            break;
                        }
                    }
                }

                if (linked != null)
                {
                    DishInstance ready = linked.readyDish;
                    if (!ReferenceEquals(ready, null)) _readyDishes.Remove(ready);
                    linked.readyDish = null;
                    linked.state = OrderState.Pending;
                    linked.lastUpdateTime = Time.time;
                    changed = true;
                }
                else if (wasTracked || burntDish == null)
                {
                    // Fallback: plato rastreado sin vínculo explícito o FinishedDish nulo al quemarse.
                    foreach (ActiveOrderInfo orderInfo in _activeOrders.Values)
                    {
                        if (orderInfo == null || orderInfo.recipe == null) continue;
                        if (orderInfo.recipe.recipeID != recipeId) continue;
                        if (orderInfo.state != OrderState.Ready) continue;
                        if (burntDish == null && orderInfo.readyDish != null && orderInfo.readyDish.isCooked && orderInfo.readyDish.IsSafeToServe()) continue;

                        Table.DinerOrderInfo ticket = FindTicket(orderInfo);
                        if (ticket == null || ticket.isServed || ticket.isDeliveryReserved) continue;

                        DishInstance ready = orderInfo.readyDish;
                        if (!ReferenceEquals(ready, null)) _readyDishes.Remove(ready);
                        orderInfo.readyDish = null;
                        orderInfo.state = OrderState.Pending;
                        orderInfo.lastUpdateTime = Time.time;
                        changed = true;
                        break;
                    }
                }
            }
            if (changed) NotifyOrdersChanged();
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Obtiene la lista de órdenes activas ordenadas por urgencia (paciencia) > tiempo de espera.
        /// Implementado con bucles explícitos (sin LINQ) para evitar allocations de
        /// delegados/cierres por consulta (hallazgo 3). Devuelve una lista nueva,
        /// por lo que los llamadores pueden retenerla sin compartir estado interno.
        /// </summary>
        public List<ActiveOrderInfo> GetActiveOrders()
        {
            var active = new List<ActiveOrderInfo>();
            lock (_lock)
            {
                foreach (ActiveOrderInfo order in _activeOrders.Values)
                {
                    if (order == null) continue;
                    if (order.state == OrderState.Delivered || order.state == OrderState.Cancelled) continue;

                    // H3/H6: si un plato listo fue reservado por el ayudante o ya no es seguro, revertir la comanda.
                    if (order.state == OrderState.Ready)
                    {
                        DishInstance ready = order.readyDish;
                        bool dishMissing = ready == null;
                        bool dishReserved = !dishMissing && ready.isReserved;
                        bool dishUnsafe = !dishMissing && (!ready.isCooked || !ready.IsSafeToServe());
                        if (dishMissing || dishReserved || dishUnsafe)
                        {
                            if (!ReferenceEquals(ready, null)) _readyDishes.Remove(ready);
                            order.readyDish = null;
                            order.state = OrderState.Pending;
                            order.lastUpdateTime = Time.time;
                        }
                    }

                    // El plato ya servido sale de cocina, pero el pago aún debe emitir el resultado.
                    Table.DinerOrderInfo ticket = FindTicket(order);
                    if (ticket == null || ticket.isServed) continue;
                    active.Add(CreateProjection(order, ticket));
                }
            }
            // Urgencia: menos paciencia = más antiguo primero; desempate determinista por orderId.
            active.Sort(CompareByUrgency);
            return active;
        }

        private static int CompareByUrgency(ActiveOrderInfo a, ActiveOrderInfo b)
        {
            int byPatience = a.patienceRemaining.CompareTo(b.patienceRemaining);
            if (byPatience != 0) return byPatience;
            int byOrderTime = a.orderTime.CompareTo(b.orderTime);
            if (byOrderTime != 0) return byOrderTime;
            return string.CompareOrdinal(a.orderId, b.orderId);
        }

        /// <summary>
        /// Obtiene una orden específica por mesa, cliente y receta.
        /// </summary>
        public bool TryGetOrder(Table table, CustomerController customer, RecipeSO recipe, out ActiveOrderInfo orderInfo)
        {
            string key = GetOrderKey(table, customer, recipe);
            lock (_lock)
            {
                bool found = _activeOrders.TryGetValue(key, out orderInfo);
                if (found) orderInfo = CreateProjection(orderInfo, FindTicket(orderInfo));
                return found;
            }
        }

        /// <summary>
        /// Reconstruye la proyección del tablero para una comanda ya registrada en la mesa
        /// (por ejemplo, al continuar una partida) sin volver a publicar OnCustomerOrdered
        /// ni acreditar estadísticas o misiones. Devuelve true si la entrada quedó registrada.
        /// </summary>
        public bool RestoreOrderFromTable(Table table, CustomerController customer, RecipeSO recipe)
        {
            if (table == null || customer == null || recipe == null || table.pendingDinerOrders == null) return false;
            Table.DinerOrderInfo dinerOrder = table.pendingDinerOrders.Find(order =>
                order != null && order.customer == customer && order.recipe == recipe && !order.isServed);
            if (dinerOrder == null) return false;
            RegisterOrUpdateOrder(dinerOrder, table);
            NotifyOrdersChanged();
            return true;
        }

        /// <summary>
        /// Actualiza la preparación. Solo los eventos de pago y salida cierran la comanda.
        /// </summary>
        public void UpdateOrderState(Table table, CustomerController customer, RecipeSO recipe, OrderState newState)
        {
            if (newState == OrderState.Delivered || newState == OrderState.Cancelled) return;
            string key = GetOrderKey(table, customer, recipe);
            bool changed = false;
            lock (_lock)
            {
                if (_activeOrders.TryGetValue(key, out var orderInfo) &&
                    orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
                {
                    orderInfo.state = newState;
                    orderInfo.lastUpdateTime = Time.time;
                    changed = true;
                }
            }
            if (changed) NotifyOrdersChanged();
        }

        /// <summary>
        /// Actualiza el sprite del plato terminado para una orden.
        /// </summary>
        public void UpdateOrderDishSprite(Table table, CustomerController customer, RecipeSO recipe, Sprite dishSprite)
        {
            string key = GetOrderKey(table, customer, recipe);
            bool changed = false;
            lock (_lock)
            {
                if (_activeOrders.TryGetValue(key, out var orderInfo))
                {
                    orderInfo.finishedDishSprite = dishSprite;
                    changed = true;
                }
            }
            if (changed) NotifyOrdersChanged();
        }

        // ==================== INTERNAL METHODS ====================

        private void RegisterOrUpdateOrder(Table.DinerOrderInfo dinerOrder, Table table)
        {
            if (dinerOrder.isServed || dinerOrder.customer == null || dinerOrder.recipe == null) return;

            dinerOrder.customer.EnsureCustomerSessionId();
            string key = GetOrderKey(table, dinerOrder.customer, dinerOrder.recipe);
            lock (_lock)
            {
                if (_activeOrders.TryGetValue(key, out var existing))
                {
                    // Actualizar datos existentes
                    if (existing.state == OrderState.Delivered || existing.state == OrderState.Cancelled) return;
                    existing.state = dinerOrder.isDeliveryReserved ? OrderState.Cooking : OrderState.Pending;
                    existing.lastUpdateTime = Time.time;
                    existing.patienceRemaining = dinerOrder.customer.currentPatience;
                    existing.finishedDishSprite = (dinerOrder.recipe.finishedDishSprite is var spriteRef && spriteRef != null ? spriteRef : dinerOrder.recipe.icon);
                    existing.episodeOrderId = dinerOrder.episodeOrderId;
                }
                else
                {
                    // Nueva orden
                    _activeOrders[key] = new ActiveOrderInfo
                    {
                        orderId = key,
                        customerSessionId = dinerOrder.customer.CustomerSessionId,
                        table = table,
                        customer = dinerOrder.customer,
                        recipe = dinerOrder.recipe,
                        state = dinerOrder.isDeliveryReserved ? OrderState.Cooking : OrderState.Pending,
                        orderTime = Time.time,
                        lastUpdateTime = Time.time,
                        patienceRemaining = dinerOrder.customer.currentPatience,
                        maxPatience = dinerOrder.customer.maxPatience,
                        finishedDishSprite = (dinerOrder.recipe.finishedDishSprite is var spriteRef2 && spriteRef2 != null ? spriteRef2 : dinerOrder.recipe.icon),
                        episodeOrderId = dinerOrder.episodeOrderId
                    };
                }
            }
        }

        private static string GetOrderKey(Table table, CustomerController customer, RecipeSO recipe)
        {
            return $"{(customer != null ? customer.CustomerSessionId : null) ?? "sin_cliente"}_{(recipe != null ? recipe.recipeID : null) ?? "sin_receta"}";
        }

        private static Table.DinerOrderInfo FindTicket(ActiveOrderInfo info)
        {
            if (info.table == null || info.customer == null || info.customer.CustomerSessionId != info.customerSessionId)
                return null;
            var tickets = info.table.pendingDinerOrders;
            if (tickets == null) return null;
            foreach (var ticket in tickets)
                if (ticket != null && ticket.customer == info.customer && ticket.recipe == info.recipe)
                    return ticket;
            return null;
        }

        // La paciencia cambia sin evento. Una reserva o entrega directa en la mesa
        // también puede invalidar la copia de la UI antes del siguiente aviso.
        internal static bool TryRefreshPatience(List<ActiveOrderInfo> orders)
        {
            bool reorder = false;
            for (int i = 0; i < orders.Count; i++)
            {
                var order = orders[i];
                var ticket = FindTicket(order);
                if (ticket == null || ticket.isServed || ticket.isDeliveryReserved != (order.state == OrderState.Cooking))
                    return false;
                order.patienceRemaining = Mathf.Max(0f, order.customer.currentPatience);
                order.maxPatience = Mathf.Max(0f, order.customer.maxPatience);
                if (i > 0 && CompareByUrgency(orders[i - 1], order) > 0) reorder = true;
            }
            if (reorder) orders.Sort(CompareByUrgency);
            return true;
        }

        private static ActiveOrderInfo CreateProjection(ActiveOrderInfo source, Table.DinerOrderInfo dinerOrder)
        {
            var orderInfo = source.Copy();
            if (orderInfo.customer != null)
            {
                orderInfo.patienceRemaining = Mathf.Max(0f, orderInfo.customer.currentPatience);
                orderInfo.maxPatience = Mathf.Max(0f, orderInfo.customer.maxPatience);
            }

            if (dinerOrder != null && !dinerOrder.isServed &&
                orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
            {
                if (dinerOrder.isDeliveryReserved) orderInfo.state = OrderState.Cooking;
                else if (orderInfo.state != OrderState.Ready) orderInfo.state = OrderState.Pending;
            }
            return orderInfo;
        }

        private static OrderOutcome CreateOutcome(ActiveOrderInfo orderInfo, bool served)
        {
            return new OrderOutcome
            {
                outcomeId = orderInfo.orderId,
                recipeId = orderInfo.recipe != null ? orderInfo.recipe.recipeID : string.Empty,
                served = served,
                waitSeconds = Mathf.Max(0f, orderInfo.lastUpdateTime - orderInfo.orderTime),
                wasPartyOrder = orderInfo.customer != null && orderInfo.customer.isParty
            };
        }

        // Caché del GetInvocationList() de OnOrdersChanged (hallazgo 7): el
        // delegado multicast es inmutable, por lo que solo cambia de referencia
        // al suscribirse/desuscribirse. Se reconstruye el array únicamente en
        // ese caso. R34 exige seguir aislando try-catch por cada delegado.
        private static Action lastCachedHandlers;
        private static Delegate[] cachedHandlersList;

        private void NotifyOrdersChanged()
        {
            Action handlers = OnOrdersChanged;
            if (handlers == null)
            {
                lastCachedHandlers = null;
                cachedHandlersList = null;
                return;
            }
            if (!ReferenceEquals(lastCachedHandlers, handlers))
            {
                lastCachedHandlers = handlers;
                cachedHandlersList = handlers.GetInvocationList();
            }
            Delegate[] list = cachedHandlersList;
            for (int i = 0; i < list.Length; i++)
            {
                Delegate d = list[i];
                if (d == null) continue;
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action)d)();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[OrderBoardService] Excepcion aislada en OnOrdersChanged: {ex.Message}");
                }
            }
        }

        private static void NotifyOrderFinalized(OrderOutcome outcome)
        {
            Action<OrderOutcome> handlers = OnOrderFinalized;
            if (handlers == null) return;
            Delegate[] list = handlers.GetInvocationList();
            for (int i = 0; i < list.Length; i++)
            {
                Delegate d = list[i];
                if (d == null) continue;
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action<OrderOutcome>)d)(outcome);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[OrderBoardService] Excepcion aislada en OnOrderFinalized: {ex.Message}");
                }
            }
        }

        // ==================== DATA STRUCTURES ====================

        /// <summary>
        /// Estados posibles de una orden en la pizarra.
        /// </summary>
        public enum OrderState
        {
            Pending,    // Pendiente - cliente esperando, no se ha empezado a cocinar
            Cooking,    // Cocinando - plato en preparación en alguna estación
            Ready,      // Listo - plato en mostrador de entrega
            Delivered,  // Entregado - cliente recibió el plato
            Cancelled   // Cancelado - cliente se fue sin comer
        }

        [Serializable]
        public sealed class OrderOutcome
        {
            public string outcomeId;
            public string recipeId;
            public bool served;
            public float waitSeconds;
            public bool wasPartyOrder;
        }

        /// <summary>
        /// Información completa de una orden activa para mostrar en la pizarra.
        /// </summary>
        [Serializable]
        public class ActiveOrderInfo
        {
            internal ActiveOrderInfo Copy() => (ActiveOrderInfo)MemberwiseClone();

            public string orderId;
            public string customerSessionId;
            public Table table;
            public CustomerController customer;
            public RecipeSO recipe;
            public OrderState state;
            public float orderTime;           // Timestamp cuando se hizo el pedido
            public float lastUpdateTime;      // Última actualización de estado
            public float patienceRemaining;   // Segundos de paciencia restantes
            public float maxPatience;         // Paciencia máxima del cliente
            public Sprite finishedDishSprite; // Sprite del plato terminado
            public string episodeOrderId;     // ID de episodio narrativo si aplica
            [System.NonSerialized] public DishInstance readyDish; // Plato listo que habilita esta comanda

            // Propiedades computadas para UI
            public int TableNumber => table != null ? Mathf.Abs((table.gridPosition.x * 397) ^ table.gridPosition.y) : 0;
            public string CustomerName => customer != null ? 
                ((customer.characterAppearance != null ? customer.characterAppearance.displayName : null) ?? (customer.customerData != null ? customer.customerData.customerTitle : null) ?? "Comensal") : "Desconocido";
            public string RecipeName => recipe != null ? recipe.recipeName : "Plato desconocido";
            public string StateText => GetStateText(state);
            public string PatienceTimeText => FormatTime(patienceRemaining);
            public float PatienceRatio => maxPatience > 0 ? patienceRemaining / maxPatience : 0f;
            public float WaitTime => Time.time - orderTime;
            public int PriorityScore => CalculatePriority();

            private string GetStateText(OrderState state)
            {
                switch (state)
                {
                    case OrderState.Pending: return "Pendiente";
                    case OrderState.Cooking: return "Cocinando";
                    case OrderState.Ready: return "Listo";
                    case OrderState.Delivered: return "Entregado";
                    case OrderState.Cancelled: return "Cancelado";
                    default: return "Desconocido";
                }
            }

            private string FormatTime(float seconds)
            {
                if (seconds <= 0) return "00:00";
                int mins = Mathf.FloorToInt(seconds / 60f);
                int secs = Mathf.FloorToInt(seconds % 60f);
                return $"{mins:00}:{secs:00}";
            }

            private int CalculatePriority()
            {
                // Prioridad = (1 - ratio paciencia) * 1000 + tiempo espera
                // Menos paciencia = mayor prioridad (más urgente)
                int urgency = Mathf.RoundToInt((1f - PatienceRatio) * 1000f);
                int waitBonus = Mathf.RoundToInt(WaitTime);
                return urgency + waitBonus;
            }
        }
    }
}
