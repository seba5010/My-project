using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Tienda del telefono: usa la MISMA economia, inventario y guardado de la partida.
    /// El envio directo entra ahora al inventario; el paquete se reclama despues de 120 s UTC.
    /// </summary>
    public sealed class PhoneShopService : MonoBehaviour
    {
        public static PhoneShopService Instance { get; private set; }
        private readonly List<IngredientSO> catalog = new List<IngredientSO>();
        private bool catalogLoaded;
        private bool checkoutInProgress;
        private bool purchaseInProgress;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private SaveData Data => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        private bool EnsureData(out string error)
        {
            error = null;
            if (Data == null || EconomyManager.Instance == null || InventoryManager.Instance == null)
            {
                error = "La partida aun no termina de cargar. Intenta nuevamente.";
                return false;
            }
            if (Data.phoneShopOrders == null) Data.phoneShopOrders = new List<PhoneShopOrder>();
            if (Data.phoneChatMessages == null) Data.phoneChatMessages = new List<PhoneChatMessage>();
            return true;
        }

        public IReadOnlyList<IngredientSO> GetCatalog()
        {
            if (!catalogLoaded)
            {
                catalogLoaded = true;
                var ids = new HashSet<string>();
                foreach (IngredientSO item in Resources.LoadAll<IngredientSO>("Ingredients"))
                {
                    if (item != null && item.IsPurchasable && !string.IsNullOrWhiteSpace(item.ingredientID)
                        && ids.Add(item.ingredientID)) catalog.Add(item);
                }
                catalog.Sort((a, b) => string.Compare(a.ingredientName, b.ingredientName, StringComparison.OrdinalIgnoreCase));
            }
            return catalog;
        }

        public IngredientSO GetFrozenDeliveryVariant(IngredientSO item)
        {
            if (item == null) return null;
            if (item.frozenVariant != null) return item.frozenVariant;
            if (item.preservationState == PreservationState.Congelado || item.ingredientID.Contains("congelad")) return item;

            // Alimentos frescos, carnes y verduras perecibles viajan en cadena de frío
            bool isPerishableFood = item.isPerishable 
                                 || item.category == IngredientCategory.Carnico 
                                 || item.category == IngredientCategory.Cultivable;

            if (isPerishableFood)
            {
                IngredientSO candidate = Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID + "_congelado")
                                      ?? Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID + "_congelada");
                if (candidate != null) return candidate;

                if (item.ingredientID == "ing_carne_vacuno" || item.ingredientID == "ing_meat")
                    return Resources.Load<IngredientSO>("Ingredients/ing_vacuno_congelado");
                if (item.ingredientID == "ing_carne_cerdo")
                    return Resources.Load<IngredientSO>("Ingredients/ing_cerdo_congelado");
                if (item.ingredientID == "ing_carne_pollo")
                    return Resources.Load<IngredientSO>("Ingredients/ing_pollo_congelado");
                if (item.ingredientID == "ing_potato")
                    return Resources.Load<IngredientSO>("Ingredients/ing_papa_congelada");
                if (item.ingredientID == "ing_lettuce" || item.ingredientID == "ing_lettuce_cosechada")
                    return Resources.Load<IngredientSO>("Ingredients/ing_lettuce_congelada");
            }

            return item;
        }

        public bool TryOrder(IngredientSO requested, int quantity, PhoneDeliveryMode mode, out string message)
        {
            // La compra directa también es una transacción: evita que un doble clic
            // ejecute dos cobros/entregas concurrentes (UAT-049).
            if (purchaseInProgress)
            {
                message = "Ya se esta procesando una compra.";
                return false;
            }

            purchaseInProgress = true;
            try
            {
                return ExecuteOrder(requested, quantity, mode, out message);
            }
            finally
            {
                purchaseInProgress = false;
            }
        }

        private bool ExecuteOrder(IngredientSO requested, int quantity, PhoneDeliveryMode mode, out string message)
        {
            if (!EnsureData(out message)) return false;
            if (requested == null || !GetCatalog().Contains(requested))
            {
                message = "Producto no disponible en el catalogo.";
                return false;
            }
            if (Data.level < requested.unlockLevel)
            {
                message = "Este producto se desbloquea en el nivel " + requested.unlockLevel + ".";
                return false;
            }
            int effectivePrice = PhoneShopPricing.GetEffectiveUnitPrice(requested.buyPrice);
            if (!PhoneShopPricing.TryGetTotal(effectivePrice, quantity, mode, out int cost))
            {
                message = "Cantidad o precio no valido.";
                return false;
            }
            if (!EconomyManager.Instance.HasCoins(cost))
            {
                message = "No te alcanzan las lukas. Necesitas " + ChileanCurrency.Format(cost) + ".";
                return false;
            }
            if (!EconomyManager.Instance.SpendCoins(cost))
            {
                message = "El cobro no se pudo completar.";
                return false;
            }

            var save = SaveManager.Instance;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            // Cadena de frío: los alimentos perecibles y carnes se entregan congelados para descongelar en microondas
            IngredientSO deliveredItem = GetFrozenDeliveryVariant(requested);
            string deliveredID = deliveredItem != null ? deliveredItem.ingredientID : requested.ingredientID;
            string deliveredName = deliveredItem != null ? deliveredItem.ingredientName : requested.ingredientName;
            bool arrivesFrozen = deliveredItem != null && deliveredItem != requested;

            var order = new PhoneShopOrder
            {
                orderID = Guid.NewGuid().ToString("N"), itemID = deliveredID,
                itemName = deliveredName, quantity = quantity, totalPaid = cost,
                orderedAtUtc = now, deliveryMode = mode,
                availableAtUtc = mode == PhoneDeliveryMode.Paquete ? now + PhoneShopPricing.DeliverySeconds : now,
                status = mode == PhoneDeliveryMode.Directo ? PhoneOrderStatus.Entregado : PhoneOrderStatus.EnCamino
            };
            Data.phoneShopOrders.Add(order);

            if (mode == PhoneDeliveryMode.Directo && !InventoryManager.Instance.AddItem(order.itemID, order.quantity))
            {
                Data.phoneShopOrders.Remove(order);
                EconomyManager.Instance.AddCoins(cost, CoinSource.Reembolso);
                save.MarkDirty();
                message = "No se pudo entregar el producto. Compra revertida.";
                return false;
            }

            save.MarkDirty();
            if (!save.SaveGame())
            {
                // Reversion en memoria (sin duplicar productos ni perder dinero).
                if (mode == PhoneDeliveryMode.Directo) InventoryManager.Instance.RemoveItem(order.itemID, order.quantity);
                Data.phoneShopOrders.Remove(order);
                EconomyManager.Instance.AddCoins(cost, CoinSource.Reembolso);
                save.MarkDirty();
                message = "Fallo el guardado. Se revirtio la compra en memoria; comprueba el archivo de partida.";
                return false;
            }
            // L2-03a: la compra quedó cobrada y guardada; recién ahora cuenta para misiones
            // CollectIngredients, con el ID base canónico (no la variante congelada).
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, requested.ingredientID, quantity);

            message = mode == PhoneDeliveryMode.Directo
                ? (arrivesFrozen
                    ? $"Compra lista: {quantity}x {deliveredName} en el inventario. ❄️ ¡Llegó congelado! Descongélalo en el microondas para cocinar."
                    : $"Compra lista: {quantity}x {deliveredName} en el inventario.")
                : (arrivesFrozen
                    ? $"Pedido confirmado: {quantity}x {deliveredName}. ❄️ Llegará congelado en tu encomienda listo para el microondas."
                    : "Pedido confirmado. Tu paquete llegará en 2 minutos reales.");
            return true;
        }

        /// <summary>
        /// Cobra y ejecuta el carrito completo (M4 del Manual del Telefono) como UNA sola transaccion:
        /// un unico cobro por el total, un pedido por linea (misma modalidad) y reversion completa de
        /// monedas, inventario y pedidos si cualquier paso falla.
        /// Directo: entrega al inventario con cadena de frio si corresponde.
        /// Paquete: crea los pedidos con el mismo temporizador UTC de 120 s.
        /// </summary>
        public bool TryCheckoutCart(PhoneDeliveryMode mode, out string message, out List<PhoneShopOrder> createdOrders)
        {
            createdOrders = new List<PhoneShopOrder>();
            if (checkoutInProgress)
            {
                message = "Ya se esta procesando el carrito.";
                return false;
            }

            checkoutInProgress = true;
            try
            {
                return ExecuteCheckoutCart(mode, out message, createdOrders);
            }
            finally
            {
                checkoutInProgress = false;
            }
        }

        private bool ExecuteCheckoutCart(PhoneDeliveryMode mode, out string message, List<PhoneShopOrder> createdOrders)
        {
            if (!EnsureData(out message)) return false;

            List<PhoneCartLine> lines = PhoneCartService.GetLines();
            if (lines.Count == 0)
            {
                message = "El carrito esta vacio. Agrega productos desde la tienda.";
                return false;
            }

            IReadOnlyList<IngredientSO> catalog = GetCatalog();
            var specs = new List<CheckoutSpec>();
            long total = 0;
            foreach (PhoneCartLine line in lines)
            {
                IngredientSO requested = catalog.FirstOrDefault(i => i != null && i.ingredientID == line.itemID);
                if (requested == null)
                {
                    message = "Hay un producto del carrito que ya no esta en el catalogo.";
                    return false;
                }
                if (Data.level < requested.unlockLevel)
                {
                    message = "«" + requested.ingredientName + "» se desbloquea en el nivel " + requested.unlockLevel + ". Quitalo del carrito para continuar.";
                    return false;
                }
                int effectivePrice = PhoneShopPricing.GetEffectiveUnitPrice(requested.buyPrice);
                if (!PhoneShopPricing.TryGetTotal(effectivePrice, line.quantity, mode, out int cost))
                {
                    message = "Cantidad o precio no valido en «" + requested.ingredientName + "».";
                    return false;
                }
                // El envío de paquete se cobra solo en la primera línea del pedido.
                if (mode == PhoneDeliveryMode.Paquete && specs.Count > 0)
                    cost -= PhoneShopPricing.ParcelFlatFee;
                total += cost;
                if (total > int.MaxValue)
                {
                    message = "El total del pedido es demasiado alto.";
                    return false;
                }
                IngredientSO delivered = GetFrozenDeliveryVariant(requested);
                specs.Add(new CheckoutSpec
                {
                    delivered = delivered != null ? delivered : requested,
                    quantity = line.quantity,
                    cost = cost
                });
            }

            if (!EconomyManager.Instance.HasCoins((int)total))
            {
                message = "No te alcanzan las lukas. Necesitas " + ChileanCurrency.Format((int)total) + ".";
                return false;
            }
            if (!EconomyManager.Instance.SpendCoins((int)total))
            {
                message = "El cobro no se pudo completar.";
                return false;
            }

            SaveManager save = SaveManager.Instance;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            foreach (CheckoutSpec spec in specs)
            {
                var order = new PhoneShopOrder
                {
                    orderID = Guid.NewGuid().ToString("N"),
                    itemID = spec.delivered.ingredientID,
                    itemName = spec.delivered.ingredientName,
                    quantity = spec.quantity,
                    totalPaid = spec.cost,
                    orderedAtUtc = now,
                    deliveryMode = mode,
                    availableAtUtc = mode == PhoneDeliveryMode.Paquete ? now + PhoneShopPricing.DeliverySeconds : now,
                    status = mode == PhoneDeliveryMode.Directo ? PhoneOrderStatus.Entregado : PhoneOrderStatus.EnCamino
                };

                if (mode == PhoneDeliveryMode.Directo && !InventoryManager.Instance.AddItem(order.itemID, order.quantity))
                {
                    RollbackCheckout(createdOrders, (int)total);
                    createdOrders.Clear();
                    message = "No se pudo entregar «" + order.itemName + "» al inventario. Compra revertida por completo.";
                    return false;
                }

                Data.phoneShopOrders.Add(order);
                createdOrders.Add(order);
            }

            // Respaldo del carrito por si el guardado falla.
            var cartBackup = lines.Select(l => new PhoneCartLine(l.itemID, l.quantity)).ToList();
            PhoneCartService.Clear();
            save.MarkDirty();
            if (!save.SaveGame())
            {
                RollbackCheckout(createdOrders, (int)total);
                createdOrders.Clear();
                foreach (PhoneCartLine line in cartBackup) lines.Add(line);
                save.MarkDirty();
                message = "Fallo el guardado. Se revirtio la compra completa en memoria; comprueba el archivo de partida.";
                return false;
            }

            int units = specs.Sum(s => s.quantity);
            message = mode == PhoneDeliveryMode.Directo
                ? $"Compra confirmada: {specs.Count} producto(s), {units} unidad(es) por {ChileanCurrency.Format((int)total)}. Ya estan en tu inventario."
                : $"Pedido confirmado: {specs.Count} producto(s), {units} unidad(es) por {ChileanCurrency.Format((int)total)}. Llegaran al buzon en 2 minutos reales.";
            return true;
        }

        private void RollbackCheckout(List<PhoneShopOrder> createdOrders, int total)
        {
            foreach (PhoneShopOrder order in createdOrders)
            {
                if (order == null) continue;
                if (order.deliveryMode == PhoneDeliveryMode.Directo
                    && order.status == PhoneOrderStatus.Entregado
                    && InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.RemoveItem(order.itemID, order.quantity);
                }
                Data.phoneShopOrders.Remove(order);
            }
            if (total > 0 && EconomyManager.Instance != null) EconomyManager.Instance.AddCoins(total);
            if (SaveManager.Instance != null) SaveManager.Instance.MarkDirty();
        }

        public List<PhoneShopOrder> GetOrders()
        {
            if (!EnsureData(out _)) return new List<PhoneShopOrder>();
            RefreshParcelStates();
            return Data.phoneShopOrders.OrderByDescending(x => x.orderedAtUtc).ToList();
        }

        public int ReadyParcelCount()
        {
            if (!EnsureData(out _)) return 0;
            RefreshParcelStates();
            return Data.phoneShopOrders.Count(o => o != null && o.status == PhoneOrderStatus.ListoParaRetirar);
        }

        public void RefreshParcelStates()
        {
            if (Data == null || Data.phoneShopOrders == null) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            bool changed = false;
            foreach (PhoneShopOrder order in Data.phoneShopOrders)
            {
                if (order == null || order.status != PhoneOrderStatus.EnCamino) continue;
                PhoneOrderStatus status = PhoneShopPricing.GetStatusAfterTime(order, now);
                if (status != order.status) { order.status = status; changed = true; }
            }
            if (changed) SaveManager.Instance.MarkDirty();
        }

        public bool TryClaim(string orderID, out string message)
        {
            if (!EnsureData(out message)) return false;
            RefreshParcelStates();
            PhoneShopOrder order = Data.phoneShopOrders.Find(o => o != null && o.orderID == orderID);
            if (order == null || order.deliveryMode != PhoneDeliveryMode.Paquete || order.status != PhoneOrderStatus.ListoParaRetirar)
            {
                message = "El paquete aun no esta listo o ya fue recibido.";
                return false;
            }
            if (!InventoryManager.Instance.AddItem(order.itemID, order.quantity))
            {
                message = "No se pudo ingresar el paquete al inventario.";
                return false;
            }
            order.status = PhoneOrderStatus.Entregado;
            SaveManager.Instance.MarkDirty();
            if (!SaveManager.Instance.SaveGame())
            {
                order.status = PhoneOrderStatus.ListoParaRetirar;
                InventoryManager.Instance.RemoveItem(order.itemID, order.quantity);
                SaveManager.Instance.MarkDirty();
                message = "No se pudo guardar la entrega. Se revirtio en memoria.";
                return false;
            }
            bool isFrozen = order.itemID.Contains("congelad");
            message = isFrozen
                ? $"¡Paquete recibido! {order.quantity}x {order.itemName}. ❄️ Recuerda descongelarlo en el microondas antes de cocinar."
                : $"¡Paquete recibido! {order.quantity}x {order.itemName} añadidos al inventario.";
            return true;
        }

        public bool TryClaimFirstReady(out string message)
        {
            if (!EnsureData(out message)) return false;
            RefreshParcelStates();
            PhoneShopOrder order = Data.phoneShopOrders.Find(o => o != null && o.status == PhoneOrderStatus.ListoParaRetirar);
            if (order == null) { message = "Aun no hay paquetes listos."; return false; }
            return TryClaim(order.orderID, out message);
        }

        public const int ExpressAccelerationCost = 1200;
        public const int ExpressSecondsSaved = 15;

        public bool TryAccelerateOrderWithFee(string orderID, out string message)
        {
            message = string.Empty;
            if (!EnsureData(out message)) return false;
            PhoneShopOrder order = Data.phoneShopOrders.Find(o => o != null && o.orderID == orderID);
            if (order == null || order.status != PhoneOrderStatus.EnCamino)
            {
                message = "El pedido no está en camino o ya ha llegado.";
                return false;
            }
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (order.availableAtUtc <= now)
            {
                RefreshParcelStates();
                message = "¡El paquete ya está disponible para retirar!";
                return true;
            }
            if (EconomyManager.Instance == null || !EconomyManager.Instance.HasCoins(ExpressAccelerationCost))
            {
                message = $"Necesitas {ChileanCurrency.Format(ExpressAccelerationCost)} para acelerar el envío.";
                return false;
            }

            EconomyManager.Instance.SpendCoins(ExpressAccelerationCost);
            order.availableAtUtc = Math.Max(now, order.availableAtUtc - ExpressSecondsSaved);
            RefreshParcelStates();
            SaveManager.Instance?.MarkDirty();
            SaveManager.Instance?.SaveGame();
            message = $"¡Envío acelerado -{ExpressSecondsSaved}s! Pagado: {ChileanCurrency.Format(ExpressAccelerationCost)}.";
            return true;
        }

        public bool AccelerateOrder(string orderID, long seconds)
        {
            if (!EnsureData(out _)) return false;
            PhoneShopOrder order = Data.phoneShopOrders.Find(o => o != null && o.orderID == orderID);
            if (order == null || order.status != PhoneOrderStatus.EnCamino) return false;
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            order.availableAtUtc = Math.Max(now, order.availableAtUtc - seconds);
            RefreshParcelStates();
            SaveManager.Instance?.MarkDirty();
            SaveManager.Instance?.SaveGame();
            return true;
        }

        public int ClearDeliveredOrders()
        {
            if (!EnsureData(out _)) return 0;
            int count = Data.phoneShopOrders.RemoveAll(o => o != null && o.status == PhoneOrderStatus.Entregado);
            if (count > 0)
            {
                SaveManager.Instance?.MarkDirty();
                SaveManager.Instance?.SaveGame();
            }
            return count;
        }

        public string ProfileName
        {
            get
            {
                if (Data == null || string.IsNullOrWhiteSpace(Data.playerName)) return "Chef";
                return Data.playerName;
            }
        }

        public List<PhoneChatMessage> GetLocalMessages()
        {
            if (!EnsureData(out _)) return new List<PhoneChatMessage>();
            return Data.phoneChatMessages;
        }

        public List<PhoneChatMessage> GetMessagesForThread(string threadID)
        {
            if (!EnsureData(out _)) return new List<PhoneChatMessage>();
            if (string.IsNullOrWhiteSpace(threadID)) return Data.phoneChatMessages;
            return Data.phoneChatMessages.Where(m => m != null && m.threadID == threadID).ToList();
        }

        public bool SaveLocalMessage(string body, out string message)
        {
            return SaveLocalMessage(body, "local-drafts", out message);
        }

        public bool SaveLocalMessage(string body, string threadID, out string message)
        {
            if (!EnsureData(out message)) return false;
            body = (body ?? string.Empty).Trim();
            if (body.Length == 0 || body.Length > 300)
            {
                message = "El mensaje debe tener entre 1 y 300 caracteres.";
                return false;
            }
            if (string.IsNullOrWhiteSpace(threadID)) threadID = "local-drafts";
            var entry = new PhoneChatMessage
            {
                messageID = Guid.NewGuid().ToString("N"),
                threadID = threadID,
                senderID = Data.selectedPlayerCharacterID,
                body = body,
                localOnly = true,
                createdAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            Data.phoneChatMessages.Add(entry);
            SaveManager.Instance.MarkDirty();
            if (!SaveManager.Instance.SaveGame())
            {
                Data.phoneChatMessages.Remove(entry);
                message = "No se pudo guardar el mensaje.";
                return false;
            }
            message = "Mensaje guardado en la conversación.";
            return true;
        }

        private sealed class CheckoutSpec
        {
            public IngredientSO delivered;
            public int quantity;
            public int cost;
        }
    }
}
