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
        private readonly List<IngredientSO> visibleCatalog = new List<IngredientSO>();
        private bool catalogLoaded;
        private bool purchaseInProgress;
        private bool resourceIndexBuilt;
        private readonly HashSet<string> recipeIngredientIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<CraftingRecipeLink> craftingRecipeLinks = new List<CraftingRecipeLink>();

        private struct CraftingRecipeLink
        {
            public int requiredPlayerLevel;
            public bool availableInRecipeBook;
            public string[] ingredientIDs;
        }

        // Productos que deben llegar frescos porque las recetas/crafteos exigen su ID base exacto
        // (y su variante congelada descongelaría a otro ID distinto, como ing_carne_vacuno o *_lavado).
        private static readonly HashSet<string> FreshDeliveryIngredientIDs = new HashSet<string>
        {
            "ing_cebolla",
            "ing_choclo",
            "ing_lettuce",
            "ing_lettuce_cosechada",
            "ing_meat",
            "ing_palta",
            "ing_papa_lavada",
            "ing_tomate",
            "ing_zapallo"
        };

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
                error = "La partida aún no termina de cargar. Intenta nuevamente.";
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

        /// <summary>
        /// Catálogo visible en la tienda del teléfono: solo productos que el jugador puede usar ahora.
        /// No reemplaza a GetCatalog() (la validación de compra sigue usando el catálogo completo).
        /// El índice de recetas/crafteos se construye una sola vez; el filtrado por nivel/stock es en memoria.
        /// </summary>
        public IReadOnlyList<IngredientSO> GetVisibleCatalog()
        {
            EnsureResourceIndex();
            RebuildVisibleCatalog();
            return visibleCatalog;
        }

        /// <summary>
        /// Recalcula la lista visible sin recorrer Resources (el índice ya está cacheado).
        /// Llamar al abrir la tienda para reflejar nivel/stock actuales.
        /// </summary>
        public void RebuildVisibleCatalog()
        {
            EnsureResourceIndex();
            GetCatalog();

            int effectiveLevel = GetEffectivePlayerLevel();
            visibleCatalog.Clear();

            for (int i = 0; i < catalog.Count; i++)
            {
                IngredientSO item = catalog[i];
                if (item == null || string.IsNullOrWhiteSpace(item.ingredientID)) continue;

                bool hasStock = HasStockInPantry(item.ingredientID);
                if (hasStock)
                {
                    visibleCatalog.Add(item);
                    continue;
                }

                if (item.unlockLevel > effectiveLevel) continue;

                if (IsIngredientUsedByRecipeOrCrafting(item.ingredientID, effectiveLevel))
                    visibleCatalog.Add(item);
            }
        }

        private void EnsureResourceIndex()
        {
            if (resourceIndexBuilt) return;
            resourceIndexBuilt = true;

            recipeIngredientIds.Clear();
            RecipeSO[] recipes = Resources.LoadAll<RecipeSO>("Recipes");
            for (int r = 0; r < recipes.Length; r++)
            {
                RecipeSO recipe = recipes[r];
                if (recipe == null || recipe.requiredIngredients == null) continue;
                for (int i = 0; i < recipe.requiredIngredients.Count; i++)
                {
                    IngredientRequirement req = recipe.requiredIngredients[i];
                    if (req != null && req.ingredient != null && !string.IsNullOrWhiteSpace(req.ingredient.ingredientID))
                        recipeIngredientIds.Add(req.ingredient.ingredientID);
                }
            }

            craftingRecipeLinks.Clear();
            CraftingRecipeSO[] craftingRecipes = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            for (int c = 0; c < craftingRecipes.Length; c++)
            {
                CraftingRecipeSO craft = craftingRecipes[c];
                if (craft == null || craft.requiredIngredients == null) continue;

                var ids = new List<string>();
                for (int i = 0; i < craft.requiredIngredients.Count; i++)
                {
                    IngredientRequirement req = craft.requiredIngredients[i];
                    if (req != null && req.ingredient != null && !string.IsNullOrWhiteSpace(req.ingredient.ingredientID))
                        ids.Add(req.ingredient.ingredientID);
                }

                craftingRecipeLinks.Add(new CraftingRecipeLink
                {
                    requiredPlayerLevel = craft.requiredPlayerLevel,
                    availableInRecipeBook = craft.availableInRecipeBook,
                    ingredientIDs = ids.ToArray()
                });
            }
        }

        private bool IsIngredientUsedByRecipeOrCrafting(string ingredientID, int effectiveLevel)
        {
            if (recipeIngredientIds.Contains(ingredientID)) return true;

            for (int i = 0; i < craftingRecipeLinks.Count; i++)
            {
                CraftingRecipeLink craft = craftingRecipeLinks[i];
                if (craft.requiredPlayerLevel > effectiveLevel) continue;
                if (craft.ingredientIDs == null) continue;
                for (int j = 0; j < craft.ingredientIDs.Length; j++)
                {
                    if (string.Equals(craft.ingredientIDs[j], ingredientID, StringComparison.OrdinalIgnoreCase))
                        return true;
                }
            }

            return false;
        }

        private static bool HasStockInPantry(string ingredientID)
        {
            if (string.IsNullOrWhiteSpace(ingredientID)) return false;
            if (InventoryManager.Instance == null) return false;
            return InventoryManager.Instance.GetItemCount(ingredientID) > 0;
        }

        /// <summary>
        /// Mismo criterio efectivo que RecipeManager.GetEffectivePlayerLevel():
        /// máximo entre nivel guardado y ProgressionManager.CurrentLevel (orden de carga no garantizado).
        /// </summary>
        internal static int GetEffectivePlayerLevel()
        {
            int level = 1;
            SaveManager saveManager = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance : SaveManager.Instance;
            SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            if (save != null) level = Mathf.Max(level, save.level);
            if (VillaDelChef.Progression.ProgressionManager.Instance != null)
                level = Mathf.Max(level, VillaDelChef.Progression.ProgressionManager.Instance.CurrentLevel);
            return level;
        }

        public IngredientSO GetFrozenDeliveryVariant(IngredientSO item)
        {
            if (item == null) return null;

            // R2/R3 (QA_RECETAS): la cadena de frío no debe entregar una variante que las recetas
            // no aceptan. ing_lettuce e ing_zapallo se descongelaban como su variante "lavada"
            // (ing_lettuce_lavada / ing_zapallo_lavado), pero las recetas exigen el ingrediente
            // base fresco (rec_salmon_grill, rec_cazuela_pollo...). Se entregan frescos igual
            // que los productos sin variante congelada; el congelado sigue disponible desde el
            // congelador/cultivo. No cambia precios.
            if (FreshDeliveryIngredientIDs.Contains(item.ingredientID)) return item;
            if (item.frozenVariant != null) return item.frozenVariant;
            if (item.preservationState == PreservationState.Congelado || item.ingredientID.Contains("congelad")) return item;

            // Alimentos frescos, carnes y verduras perecibles viajan en cadena de frío
            bool isPerishableFood = item.isPerishable 
                                 || item.category == IngredientCategory.Carnico 
                                 || item.category == IngredientCategory.Cultivable;

            if (isPerishableFood)
            {
                IngredientSO candidate = (Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID + "_congelado") is var ingredientSORef && ingredientSORef != null ? ingredientSORef
                                      : Resources.Load<IngredientSO>("Ingredients/" + item.ingredientID + "_congelada"));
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
                message = "Ya se está procesando una compra.";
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
                message = "Producto no disponible en el catálogo.";
                return false;
            }
            if (GetEffectivePlayerLevel() < requested.unlockLevel)
            {
                message = "Este producto se desbloquea en el nivel " + requested.unlockLevel + ".";
                return false;
            }
            int effectivePrice = PhoneMerchantPricing.GetEffectiveUnitPrice(requested);
            if (!PhoneShopPricing.TryGetTotal(effectivePrice, quantity, mode, out int cost))
            {
                message = "Cantidad o precio no válido.";
                return false;
            }
            if (!EconomyManager.Instance.HasCoins(cost))
            {
                message = "No te alcanzan las lukas. Necesitas " + ChileanCurrency.Format(cost) + ".";
                return false;
            }
            int previousCoins = EconomyManager.Instance.Coins;
            if (!EconomyManager.Instance.SpendCoins(cost, CoinSpendSource.Compra))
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

            int added = 0;
            if (mode == PhoneDeliveryMode.Directo)
            {
                if (!InventoryManager.Instance.AddItem(order.itemID, order.quantity, out added) || added < order.quantity)
                {
                    if (added > 0) InventoryManager.Instance.RemoveItem(order.itemID, added);
                    Data.phoneShopOrders.Remove(order);
                    EconomyManager.Instance.AddCoins(cost, CoinSource.Reembolso);
                    save.MarkDirty();
                    message = "No se pudo entregar el producto. Compra revertida.";
                    return false;
                }
            }

            save.MarkDirty();
            if (!save.SaveGame())
            {
                // Reversion en memoria (sin duplicar productos ni perder dinero).
                if (mode == PhoneDeliveryMode.Directo && added > 0) InventoryManager.Instance.RemoveItem(order.itemID, added);
                Data.phoneShopOrders.Remove(order);
                EconomyManager.Instance.AddCoins(cost, CoinSource.Reembolso);
                save.MarkDirty();
                message = "Falló el guardado. Se revirtió la compra en memoria; comprueba el archivo de partida.";
                return false;
            }
            TrimDeliveredHistory();
            SaveManager.Instance?.RequestSaveSoon("compra_tienda_directa");
            NotifyDeliveredIngredients(order);
            GameEvents.TriggerPhoneShopPurchased(requested.ingredientID, quantity);

            message = mode == PhoneDeliveryMode.Directo
                ? (arrivesFrozen
                    ? $"Compra lista: {quantity}x {deliveredName} en el inventario. ❄️ ¡Llegó congelado! Descongélalo en el microondas para cocinar."
                    : $"Compra lista: {quantity}x {deliveredName} en el inventario.")
                : (arrivesFrozen
                    ? $"Pedido confirmado: {quantity}x {deliveredName}. ❄️ Llegará congelado; recógelo en la app Paquetes del teléfono en 2 minutos y descongélalo en el microondas."
                    : "Pedido confirmado. Recógelo en la app Paquetes del teléfono en 2 minutos.");
            return true;
        }

        public static string CartDeliveryComparison(PhoneDeliveryMode selected, int selectedTotal)
        {
            var other = selected == PhoneDeliveryMode.Directo ? PhoneDeliveryMode.Paquete : PhoneDeliveryMode.Directo;
            if (!PhoneCartService.TryGetTotals(other, out int otherTotal, out _)) return null;
            int direct = selected == PhoneDeliveryMode.Directo ? selectedTotal : otherTotal;
            int parcel = selected == PhoneDeliveryMode.Paquete ? selectedTotal : otherTotal;
            if (parcel <= direct) return null;
            return $"Directo {ChileanCurrency.Format(direct)} vs Paquete {ChileanCurrency.Format(parcel)} (+{PhoneShopPricing.DeliverySeconds / 60} min)";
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
            if (purchaseInProgress)
            {
                message = "Ya se está procesando el carrito.";
                return false;
            }

            purchaseInProgress = true;
            try
            {
                return ExecuteCheckoutCart(mode, out message, createdOrders);
            }
            finally
            {
                purchaseInProgress = false;
            }
        }

        /// <summary>
        /// Compra directa de una lista ya armada (lo que falta para los pedidos en sala), con el mismo
        /// cobro único y la misma reversión que el carrito, que queda intacto.
        /// </summary>
        public bool TryBuyNow(List<PhoneCartLine> lines, out string message)
        {
            if (purchaseInProgress)
            {
                message = "Ya se está procesando una compra.";
                return false;
            }
            purchaseInProgress = true;
            try
            {
                return ExecuteCheckoutCart(PhoneDeliveryMode.Directo, out message, new List<PhoneShopOrder>(), lines);
            }
            finally
            {
                purchaseInProgress = false;
            }
        }

        private bool ExecuteCheckoutCart(PhoneDeliveryMode mode, out string message, List<PhoneShopOrder> createdOrders,
            List<PhoneCartLine> ownLines = null)
        {
            if (!EnsureData(out message)) return false;

            List<PhoneCartLine> lines = ownLines ?? PhoneCartService.GetLines();
            if (lines.Count == 0)
            {
                message = "El carrito está vacío. Agrega productos desde la tienda.";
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
                    message = "Hay un producto del carrito que ya no está en el catálogo.";
                    return false;
                }
                if (GetEffectivePlayerLevel() < requested.unlockLevel)
                {
                    message = "«" + requested.ingredientName + "» se desbloquea en el nivel " + requested.unlockLevel + ". Quítalo del carrito para continuar.";
                    return false;
                }
                int effectivePrice = PhoneMerchantPricing.GetEffectiveUnitPrice(requested);
                if (!PhoneShopPricing.TryGetTotal(effectivePrice, line.quantity, mode, out int cost))
                {
                    message = "Cantidad o precio no válido en «" + requested.ingredientName + "».";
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
            int previousCoins = EconomyManager.Instance.Coins;
            if (!EconomyManager.Instance.SpendCoins((int)total, CoinSpendSource.Compra))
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

                if (mode == PhoneDeliveryMode.Directo)
                {
                    if (!InventoryManager.Instance.AddItem(order.itemID, order.quantity, out int addedNow) || addedNow < order.quantity)
                    {
                        if (addedNow > 0) InventoryManager.Instance.RemoveItem(order.itemID, addedNow);
                        RollbackCheckout(createdOrders, previousCoins);
                        createdOrders.Clear();
                        message = "No se pudo entregar «" + order.itemName + "» al inventario. Compra revertida por completo.";
                        return false;
                    }
                }

                Data.phoneShopOrders.Add(order);
                createdOrders.Add(order);
            }

            // Respaldo del carrito por si el guardado falla.
            var cartBackup = lines.Select(l => new PhoneCartLine(l.itemID, l.quantity)).ToList();
            if (ownLines == null) PhoneCartService.Clear();
            save.MarkDirty();
            if (!save.SaveGame())
            {
                RollbackCheckout(createdOrders, previousCoins);
                createdOrders.Clear();
                if (ownLines == null) foreach (PhoneCartLine line in cartBackup) lines.Add(line);
                save.MarkDirty();
                message = "Falló el guardado. Se revirtió la compra completa en memoria; comprueba el archivo de partida.";
                return false;
            }

            TrimDeliveredHistory();
            SaveManager.Instance?.RequestSaveSoon("compra_tienda_carrito");
            foreach (PhoneShopOrder deliveredOrder in createdOrders) NotifyDeliveredIngredients(deliveredOrder);
            foreach (PhoneCartLine line in cartBackup)
            {
                GameEvents.TriggerPhoneShopPurchased(line.itemID, line.quantity);
            }

            int units = specs.Sum(s => s.quantity);
            message = mode == PhoneDeliveryMode.Directo
                ? $"Compra confirmada: {specs.Count} productos, {units} unidades por {ChileanCurrency.Format((int)total)}. Ya están en tu inventario."
                : $"Pedido confirmado: {specs.Count} productos, {units} unidades por {ChileanCurrency.Format((int)total)}. Recógelos en la app Paquetes del teléfono en 2 minutos.";
            message += FrozenNotice(createdOrders.Select(o => o.itemName), createdOrders.Select(o => o.itemID));
            return true;
        }

        private void RollbackCheckout(List<PhoneShopOrder> createdOrders, int previousCoins)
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
            if (EconomyManager.Instance != null)
            {
                int refund = Mathf.Max(0, previousCoins - EconomyManager.Instance.Coins);
                if (refund > 0)
                    EconomyManager.Instance.AddCoins(refund, CoinSource.Reembolso);
                else
                    EconomyManager.Instance.RestoreCoinsSnapshot(previousCoins);
            }
            if (SaveManager.Instance != null) SaveManager.Instance.MarkDirty();
        }

        /// <summary>Entregas ya recibidas que se conservan en la partida (la pantalla muestra las últimas).</summary>
        public const int DeliveredHistoryLimit = 30;

        // Cada compra en un toque deja un registro: sin tope, el guardado crecía para siempre.
        private void TrimDeliveredHistory()
        {
            List<PhoneShopOrder> orders = Data != null ? Data.phoneShopOrders : null;
            if (orders == null) return;
            int extra = orders.Count(o => o != null && o.status == PhoneOrderStatus.Entregado) - DeliveredHistoryLimit;
            if (extra <= 0) return;
            orders.RemoveAll(o => o != null && o.status == PhoneOrderStatus.Entregado && extra-- > 0);
            SaveManager.Instance.MarkDirty();
        }

        /// <summary>Aviso de lo que llegó congelado, o texto vacío si todo se puede usar de inmediato.</summary>
        public static string FrozenNotice(IEnumerable<string> names, IEnumerable<string> ids)
        {
            var frozen = names.Zip(ids, (name, id) => (name, id))
                .Where(x => x.id != null && x.id.Contains("congelad")).Select(x => x.name).Distinct().ToList();
            if (frozen.Count == 0) return string.Empty;
            string list = frozen.Count <= 2 ? string.Join(" y ", frozen) : frozen.Count + " productos congelados";
            return $" Descongela en el microondas antes de cocinar: {list}.";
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

        // Solo después de guardar la entrega. Un paquete pagado aún no está en inventario.
        private static void NotifyDeliveredIngredients(PhoneShopOrder order)
        {
            if (order.status != PhoneOrderStatus.Entregado || order.quantity <= 0 ||
                string.IsNullOrWhiteSpace(order.itemID)) return;

            // El buzón persiste el producto transportado. thawedVariant puede ser una
            // preparación lavada, distinta del ingrediente base de la misión.
            string id = order.itemID switch
            {
                "ing_vacuno_congelado" or "ing_meat" => "ing_carne_vacuno",
                "ing_cerdo_congelado" => "ing_carne_cerdo",
                "ing_pollo_congelado" => "ing_carne_pollo",
                "ing_papa_congelada" => "ing_potato",
                "ing_lettuce_cosechada" => "ing_lettuce",
                var frozen when frozen.EndsWith("_congelado", StringComparison.Ordinal)
                    => frozen.Substring(0, frozen.Length - "_congelado".Length),
                var frozen when frozen.EndsWith("_congelada", StringComparison.Ordinal)
                    => frozen.Substring(0, frozen.Length - "_congelada".Length),
                _ => order.itemID
            };
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, id, order.quantity);
            GameEvents.TriggerPhoneShopDelivered(order.itemID, order.quantity);
        }

        public bool TryClaim(string orderID, out string message)
        {
            // AddItem y la reversión notifican al inventario de forma síncrona.
            if (purchaseInProgress)
            {
                message = "Ya se está procesando una operación de la tienda.";
                return false;
            }

            purchaseInProgress = true;
            try
            {
                return ExecuteClaim(orderID, out message);
            }
            finally
            {
                purchaseInProgress = false;
            }
        }

        private bool ExecuteClaim(string orderID, out string message)
        {
            if (!EnsureData(out message)) return false;
            RefreshParcelStates();
            PhoneShopOrder order = Data.phoneShopOrders.Find(o => o != null && o.orderID == orderID);
            if (order == null || order.deliveryMode != PhoneDeliveryMode.Paquete || order.status != PhoneOrderStatus.ListoParaRetirar)
            {
                message = "El paquete aún no está listo o ya fue recibido.";
                return false;
            }
            if (!InventoryManager.Instance.AddItem(order.itemID, order.quantity, out int addedClaim) || addedClaim < order.quantity)
            {
                if (addedClaim > 0) InventoryManager.Instance.RemoveItem(order.itemID, addedClaim);
                message = "No se pudo ingresar el paquete al inventario.";
                return false;
            }
            order.status = PhoneOrderStatus.Entregado;
            SaveManager.Instance.MarkDirty();
            if (!SaveManager.Instance.SaveGame())
            {
                order.status = PhoneOrderStatus.ListoParaRetirar;
                if (addedClaim > 0) InventoryManager.Instance.RemoveItem(order.itemID, addedClaim);
                SaveManager.Instance.MarkDirty();
                message = "No se pudo guardar la entrega. Se revirtió en memoria.";
                return false;
            }
            NotifyDeliveredIngredients(order);
            GameEvents.TriggerPhoneShopParcelClaimed(order.itemID, order.quantity);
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
            if (order == null) { message = "Aún no hay paquetes listos."; return false; }
            return TryClaim(order.orderID, out message);
        }

        /// <summary>Retira de una vez todos los paquetes que ya llegaron.</summary>
        public bool TryClaimAllReady(out string message)
        {
            if (!EnsureData(out message)) return false;
            RefreshParcelStates();
            var ready = Data.phoneShopOrders.Where(o => o != null && o.status == PhoneOrderStatus.ListoParaRetirar).ToList();
            if (ready.Count == 0) { message = "Aún no hay paquetes listos."; return false; }
            var claimed = new List<PhoneShopOrder>();
            foreach (PhoneShopOrder order in ready)
            {
                if (!TryClaim(order.orderID, out string problem))
                {
                    message = claimed.Count == 0 ? problem : $"Recibiste {claimed.Count} de {ready.Count} paquetes. {problem}";
                    return claimed.Count > 0;
                }
                claimed.Add(order);
            }
            message = $"Recibiste {claimed.Count} paquetes; ya están en tu inventario."
                + FrozenNotice(claimed.Select(o => o.itemName), claimed.Select(o => o.itemID));
            return true;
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

            if (purchaseInProgress)
            {
                message = "Hay una compra en curso.";
                return false;
            }

            purchaseInProgress = true;
            try
            {
                var economy = EconomyManager.Instance;
                var save = SaveManager.Instance;
                int previousCoins = economy.Coins;
                long previousTime = order.availableAtUtc;
                var previousStatus = order.status;
                if (!economy.SpendCoins(ExpressAccelerationCost, CoinSpendSource.Compra))
                {
                    message = "El cobro no se pudo completar.";
                    return false;
                }
                order.availableAtUtc = Math.Max(now, previousTime - ExpressSecondsSaved);
                order.status = PhoneShopPricing.GetStatusAfterTime(order, now);
                save.MarkDirty();
                if (!save.SaveGame())
                {
                    order.availableAtUtc = previousTime;
                    order.status = previousStatus;
                    economy.AddCoins(ExpressAccelerationCost, CoinSource.Reembolso);
                    save.MarkDirty();
                    message = "Falló el guardado. Se revirtió el envío express.";
                    return false;
                }
            }
            finally
            {
                purchaseInProgress = false;
            }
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
            var save1 = SaveManager.Instance; if (save1 != null) save1.MarkDirty();
            var save2 = SaveManager.Instance; if (save2 != null) save2.SaveGame();
            return true;
        }

        public int ClearDeliveredOrders()
        {
            if (!EnsureData(out _)) return 0;
            int count = Data.phoneShopOrders.RemoveAll(o => o != null && o.status == PhoneOrderStatus.Entregado);
            if (count > 0)
            {
                var save1 = SaveManager.Instance; if (save1 != null) save1.MarkDirty();
                var save2 = SaveManager.Instance; if (save2 != null) save2.SaveGame();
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
            NormalizePlayerMessageFlags(Data.phoneChatMessages);
            return Data.phoneChatMessages;
        }

        public List<PhoneChatMessage> GetMessagesForThread(string threadID)
        {
            if (!EnsureData(out _)) return new List<PhoneChatMessage>();
            List<PhoneChatMessage> messages = string.IsNullOrWhiteSpace(threadID)
                ? Data.phoneChatMessages
                : Data.phoneChatMessages.Where(m => m != null && m.threadID == threadID).ToList();
            NormalizePlayerMessageFlags(messages);
            return messages;
        }

        /// <summary>
        /// Chats guardados antes del arreglo no marcaban isPlayerMessage. Si el mensaje es local
        /// y su senderID es el personaje del jugador, se trata como enviado por el jugador.
        /// </summary>
        private void NormalizePlayerMessageFlags(List<PhoneChatMessage> messages)
        {
            if (messages == null || Data == null || string.IsNullOrWhiteSpace(Data.selectedPlayerCharacterID)) return;
            for (int i = 0; i < messages.Count; i++)
            {
                PhoneChatMessage entry = messages[i];
                if (entry == null || entry.isPlayerMessage || !entry.localOnly) continue;
                if (string.Equals(entry.senderID, Data.selectedPlayerCharacterID, StringComparison.OrdinalIgnoreCase))
                    entry.isPlayerMessage = true;
            }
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
                isPlayerMessage = true,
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
