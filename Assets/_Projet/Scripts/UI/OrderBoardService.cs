using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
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
        private readonly List<string> _keysToRemoveScratch = new List<string>();
        private readonly List<OrderOutcome> _outcomesScratch = new List<OrderOutcome>();
        private bool _isDispatchingOutcomes;
        private readonly object _lock = new object();
        private bool subscribed;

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
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
            subscribed = true;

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
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            subscribed = false;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            if (Save.SaveManager.IsNonRestaurantGameplayScene(scene.name))
            {
                ClearAllOrders();
            }
            else
            {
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
            }
            if (changed) NotifyOrdersChanged();
        }

        /// <summary>
        /// D20: Elimina órdenes cuyas referencias de escena (Table o CustomerController) fueron destruidas.
        /// </summary>
        public int PurgeStaleOrders()
        {
            int removed = 0;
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
                    if (_activeOrders.Remove(_keysToRemoveScratch[i])) removed++;
                }
                _keysToRemoveScratch.Clear();
            }
            if (removed > 0) NotifyOrdersChanged();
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
                lock (_lock)
                {
                    foreach (var orderInfo in _activeOrders.Values)
                    {
                        if (orderInfo.customer == customer &&
                            orderInfo.customerSessionId == customer.CustomerSessionId &&
                            orderInfo.state != OrderState.Delivered &&
                            orderInfo.state != OrderState.Cancelled)
                        {
                            orderInfo.state = satisfied ? OrderState.Delivered : OrderState.Cancelled;
                            orderInfo.lastUpdateTime = Time.time;
                            outcomes.Add(CreateOutcome(orderInfo, satisfied));
                        }
                    }
                }
                foreach (OrderOutcome outcome in outcomes) NotifyOrderFinalized(outcome);
                NotifyOrdersChanged();
            }
        }

        private void OnCustomerLeftHandler(object customerObj)
        {
            if (customerObj is CustomerController customer)
            {
                bool usingScratch = !_isDispatchingOutcomes;
                List<OrderOutcome> outcomes = usingScratch ? _outcomesScratch : new List<OrderOutcome>();
                if (usingScratch) outcomes.Clear();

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
                        if (orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
                        {
                            orderInfo.state = OrderState.Cancelled;
                            orderInfo.lastUpdateTime = Time.time;
                            outcomes.Add(CreateOutcome(orderInfo, false));
                        }
                        _activeOrders.Remove(key);
                    }
                    _keysToRemoveScratch.Clear();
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
