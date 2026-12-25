using System.Collections.Generic;
using System.Linq;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Carrito de compras del telefono (M4 del Manual del Telefono): varias lineas,
    /// cantidades editables y un UNICO cobro al confirmar (PhoneShopService.TryCheckoutCart).
    /// Persiste en SaveData.phoneCartItems; no cobra, no entrega y no guarda por si mismo:
    /// solo marca la partida como sucia para que el guardado automatico la tome.
    /// </summary>
    public static class PhoneCartService
    {
        /// <summary>Maximo de productos distintos que admite el carrito (la UI y el cobro lo respetan).</summary>
        public const int MaxLines = 12;

        private static SaveData Data => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        /// <summary>Lineas actuales del carrito (lista viva del guardado). Vacia si aun no hay partida.</summary>
        public static List<PhoneCartLine> GetLines()
        {
            SaveData data = Data;
            if (data == null) return new List<PhoneCartLine>();
            if (data.phoneCartItems == null) data.phoneCartItems = new List<PhoneCartLine>();
            data.phoneCartItems.RemoveAll(l => l == null || string.IsNullOrWhiteSpace(l.itemID) || l.quantity <= 0);
            return data.phoneCartItems;
        }

        public static int Count()
        {
            return GetLines().Count;
        }

        public static bool Add(IngredientSO item, int quantity, out string message)
        {
            message = string.Empty;
            if (Data == null)
            {
                message = "La partida aún no termina de cargar. Intenta nuevamente.";
                return false;
            }
            if (item == null || string.IsNullOrWhiteSpace(item.ingredientID) || quantity <= 0)
            {
                message = "Cantidad no válida.";
                return false;
            }
            List<PhoneCartLine> lines = GetLines();
            PhoneCartLine existing = lines.Find(l => l != null && l.itemID == item.ingredientID);
            int newQuantity = (existing != null ? existing.quantity : 0) + quantity;
            if (newQuantity > PhoneShopPricing.MaxQuantity)
            {
                message = "Cada producto admite hasta " + PhoneShopPricing.MaxQuantity + " unidades.";
                return false;
            }
            if (existing == null)
            {
                if (lines.Count >= MaxLines)
                {
                    message = "El carrito admite hasta " + MaxLines + " productos distintos.";
                    return false;
                }
                lines.Add(new PhoneCartLine(item.ingredientID, quantity));
            }
            else
            {
                existing.quantity = newQuantity;
            }
            MarkDirty();
            message = item.ingredientName + " x" + newQuantity + " en el carrito.";
            return true;
        }

        public static bool SetQuantity(string itemID, int quantity, out string message)
        {
            message = string.Empty;
            if (Data == null)
            {
                message = "La partida aún no termina de cargar. Intenta nuevamente.";
                return false;
            }
            List<PhoneCartLine> lines = GetLines();
            PhoneCartLine line = lines.Find(l => l != null && l.itemID == itemID);
            if (line == null)
            {
                message = "El producto ya no está en el carrito.";
                return false;
            }
            if (quantity <= 0) return Remove(itemID, out message);
            if (quantity > PhoneShopPricing.MaxQuantity)
            {
                message = "Cada producto admite hasta " + PhoneShopPricing.MaxQuantity + " unidades.";
                return false;
            }
            line.quantity = quantity;
            MarkDirty();
            return true;
        }

        public static bool Remove(string itemID, out string message)
        {
            message = string.Empty;
            List<PhoneCartLine> lines = GetLines();
            int removed = lines.RemoveAll(l => l != null && l.itemID == itemID);
            if (removed <= 0)
            {
                message = "El producto no estaba en el carrito.";
                return false;
            }
            MarkDirty();
            message = "Producto quitado del carrito.";
            return true;
        }

        /// <summary>
        /// Quita las líneas de productos que ya no se venden: no se podían ver ni borrar y dejaban
        /// el carrito imposible de pagar. Devuelve cuántas quitó.
        /// </summary>
        public static int RemoveMissing(IReadOnlyList<IngredientSO> catalog)
        {
            if (catalog == null || catalog.Count == 0) return 0; // tienda aún cargando
            int removed = GetLines().RemoveAll(l => !catalog.Any(i => i != null && i.ingredientID == l.itemID));
            if (removed > 0) MarkDirty();
            return removed;
        }

        public static void Clear()
        {
            GetLines().Clear();
            MarkDirty();
        }

        /// <summary>
        /// Total estimado del carrito para una modalidad (precio + recargo), validando catalogo,
        /// nivel y cantidades. La UI lo usa para previsualizar antes de confirmar.
        /// </summary>
        public static bool TryGetTotals(PhoneDeliveryMode mode, out int total, out string reason)
        {
            total = 0;
            reason = string.Empty;
            List<PhoneCartLine> lines = GetLines();
            if (lines.Count == 0)
            {
                reason = "El carrito está vacío.";
                return false;
            }
            PhoneShopService shop = PhoneShopService.Instance;
            SaveData data = Data;
            if (shop == null || data == null)
            {
                reason = "La tienda aún no está disponible.";
                return false;
            }
            IReadOnlyList<IngredientSO> catalog = shop.GetCatalog();
            long sum = 0;
            foreach (PhoneCartLine line in lines)
            {
                IngredientSO item = catalog.FirstOrDefault(i => i != null && i.ingredientID == line.itemID);
                if (item == null)
                {
                    reason = "Hay un producto que ya no está en el catálogo.";
                    return false;
                }
                if (PhoneShopService.GetEffectivePlayerLevel() < item.unlockLevel)
                {
                    reason = "«" + item.ingredientName + "» se desbloquea en el nivel " + item.unlockLevel + ".";
                    return false;
                }
                int effectivePrice = PhoneMerchantPricing.GetEffectiveUnitPrice(item);
                if (!PhoneShopPricing.TryGetTotal(effectivePrice, line.quantity, mode, out int lineTotal))
                {
                    reason = "Cantidad no válida en «" + item.ingredientName + "».";
                    return false;
                }
                // Un solo costo fijo de envío por carrito, no uno por producto.
                if (mode == PhoneDeliveryMode.Paquete && sum > 0)
                    lineTotal -= PhoneShopPricing.ParcelFlatFee;
                sum += lineTotal;
                if (sum > int.MaxValue)
                {
                    reason = "El total del pedido es demasiado alto.";
                    return false;
                }
            }
            total = (int)sum;
            return true;
        }

        private static void MarkDirty()
        {
            if (SaveManager.Instance != null) SaveManager.Instance.MarkDirty();
        }
    }
}
