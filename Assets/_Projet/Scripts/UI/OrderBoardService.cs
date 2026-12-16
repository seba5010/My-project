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
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }

        private void OnEnable()
        {
            if (Instance == null) Instance = this;
            if (Instance == this) SubscribeToEvents();
        }

        private void OnDisable()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            if (subscribed) return;
            GameEvents.OnCustomerOrdered += OnCustomerOrderedHandler;
            GameEvents.OnCustomerServed += OnCustomerServedHandler;
            GameEvents.OnCustomerLeft += OnCustomerLeftHandler;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
            subscribed = true;
        }

        private void UnsubscribeFromEvents()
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
                var staleKeys = new List<string>();
                foreach (var kvp in _activeOrders)
                {
                    ActiveOrderInfo info = kvp.Value;
                    if (info == null || info.table == null || info.customer == null)
                    {
                        staleKeys.Add(kvp.Key);
                    }
                }
                for (int i = 0; i < staleKeys.Count; i++)
                {
                    if (_activeOrders.Remove(staleKeys[i])) removed++;
                }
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
                List<OrderOutcome> outcomes = new List<OrderOutcome>();
                lock (_lock)
                {
                    var keysToRemove = _activeOrders
                        .Where(kvp => kvp.Value.customer == customer && kvp.Value.customerSessionId == customer.CustomerSessionId)
                        .Select(kvp => kvp.Key)
                        .ToList();

                    foreach (var key in keysToRemove)
                    {
                        ActiveOrderInfo orderInfo = _activeOrders[key];
                        if (orderInfo.state != OrderState.Delivered && orderInfo.state != OrderState.Cancelled)
                        {
                            orderInfo.state = OrderState.Cancelled;
                            orderInfo.lastUpdateTime = Time.time;
                            outcomes.Add(CreateOutcome(orderInfo, false));
                        }
                        _activeOrders.Remove(key);
                    }
                }
                foreach (OrderOutcome outcome in outcomes) NotifyOrderFinalized(outcome);
                NotifyOrdersChanged();
            }
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Obtiene la lista de órdenes activas ordenadas por urgencia (paciencia) > tiempo de espera.
        /// </summary>
        public List<ActiveOrderInfo> GetActiveOrders()
        {
            lock (_lock)
            {
                foreach (var order in _activeOrders.Values)
                {
                    RefreshProjection(order);
                }

                var orders = _activeOrders.Values
                    .Where(o => o.state == OrderState.Pending || o.state == OrderState.Cooking || o.state == OrderState.Ready)
                    .OrderBy(o => o.patienceRemaining) // Urgencia: menos paciencia = más urgente
                    .ThenBy(o => o.orderTime)          // Luego por tiempo de espera (más antiguo primero)
                    .ToList();

                return orders;
            }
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
                if (found) RefreshProjection(orderInfo);
                return found;
            }
        }

        /// <summary>
        /// Fuerza actualización del estado de una orden (ej. cuando empieza a cocinarse).
        /// </summary>
        public void UpdateOrderState(Table table, CustomerController customer, RecipeSO recipe, OrderState newState)
        {
            string key = GetOrderKey(table, customer, recipe);
            bool changed = false;
            lock (_lock)
            {
                if (_activeOrders.TryGetValue(key, out var orderInfo))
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
            if (dinerOrder.customer == null || dinerOrder.recipe == null) return;

            string key = GetOrderKey(table, dinerOrder.customer, dinerOrder.recipe);
            lock (_lock)
            {
                if (_activeOrders.TryGetValue(key, out var existing))
                {
                    // Actualizar datos existentes
                    existing.state = dinerOrder.isServed ? OrderState.Delivered : 
                                     (dinerOrder.isDeliveryReserved ? OrderState.Cooking : OrderState.Pending);
                    existing.lastUpdateTime = Time.time;
                    existing.patienceRemaining = dinerOrder.customer.currentPatience;
                    existing.finishedDishSprite = dinerOrder.recipe.finishedDishSprite ?? dinerOrder.recipe.icon;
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
                        state = dinerOrder.isServed ? OrderState.Delivered : 
                                (dinerOrder.isDeliveryReserved ? OrderState.Cooking : OrderState.Pending),
                        orderTime = Time.time,
                        lastUpdateTime = Time.time,
                        patienceRemaining = dinerOrder.customer.currentPatience,
                        maxPatience = dinerOrder.customer.maxPatience,
                        finishedDishSprite = dinerOrder.recipe.finishedDishSprite ?? dinerOrder.recipe.icon,
                        episodeOrderId = dinerOrder.episodeOrderId
                    };
                }
            }
        }

        private static string GetOrderKey(Table table, CustomerController customer, RecipeSO recipe)
        {
            return $"{customer?.CustomerSessionId ?? "sin_cliente"}_{recipe?.recipeID ?? "sin_receta"}";
        }

        private static void RefreshProjection(ActiveOrderInfo orderInfo)
        {
            if (orderInfo == null) return;
            if (orderInfo.customer != null)
            {
                orderInfo.patienceRemaining = Mathf.Max(0f, orderInfo.customer.currentPatience);
                orderInfo.maxPatience = Mathf.Max(0f, orderInfo.customer.maxPatience);
            }

            if (orderInfo.state == OrderState.Delivered || orderInfo.state == OrderState.Cancelled) return;

            Table.DinerOrderInfo dinerOrder = orderInfo.table?.pendingDinerOrders?.Find(order =>
                order.customer == orderInfo.customer && order.recipe == orderInfo.recipe);
            if (dinerOrder == null)
            {
                if (orderInfo.state == OrderState.Pending || orderInfo.state == OrderState.Cooking || orderInfo.state == OrderState.Ready)
                    orderInfo.state = OrderState.Cancelled;
                return;
            }

            if (dinerOrder.isServed) orderInfo.state = OrderState.Delivered;
            else if (dinerOrder.isDeliveryReserved) orderInfo.state = OrderState.Cooking;
            else if (orderInfo.state != OrderState.Ready) orderInfo.state = OrderState.Pending;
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

        private void NotifyOrdersChanged()
        {
            Action handlers = OnOrdersChanged;
            if (handlers == null) return;
            Delegate[] list = handlers.GetInvocationList();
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
                (customer.characterAppearance?.displayName ?? customer.customerData?.customerTitle ?? "Comensal") : "Desconocido";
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
