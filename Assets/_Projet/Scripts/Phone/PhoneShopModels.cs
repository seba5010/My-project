using System;
using UnityEngine;

namespace VillaDelChef.Phone
{
    public enum PhoneDeliveryMode { Paquete = 0, Directo = 1 }
    public enum PhoneOrderStatus { EnCamino = 0, ListoParaRetirar = 1, Entregado = 2 }

    [Serializable]
    public sealed class PhoneShopOrder
    {
        public string orderID;
        public string itemID;
        public string itemName;
        public int quantity;
        public int totalPaid;
        public long orderedAtUtc;
        public long availableAtUtc;
        public PhoneDeliveryMode deliveryMode;
        public PhoneOrderStatus status;
    }

    [Serializable]
    public sealed class PhoneChatMessage
    {
        public string messageID;
        public string threadID;
        public string senderID;
        public string body;
        public long createdAtUtc;
        // Indica si el mensaje fue enviado por el jugador (true) o por el contacto (false).
        public bool isPlayerMessage = false;
        // El mensaje permanece local. Nunca indica "enviado" a otro jugador.
        public bool localOnly = true;
    }

    /// <summary>
    /// Linea del carrito de compras del telefono (M4 del Manual del Telefono).
    /// Solo guarda la intencion de compra; el cobro y la entrega los ejecuta
    /// PhoneShopService.TryCheckoutCart como una unica transaccion.
    /// </summary>
    [Serializable]
    public sealed class PhoneCartLine
    {
        public string itemID;
        public int quantity;

        public PhoneCartLine() { }

        public PhoneCartLine(string itemID, int quantity)
        {
            this.itemID = itemID;
            this.quantity = quantity;
        }
    }

    public static class PhoneShopPricing
    {
        public const int DirectSurchargePercent = 25;
        public const int ParcelFlatFee = 1500;
        public const int DeliverySeconds = 120;
        public const int MaxQuantity = 20;

        public static int GetEffectiveUnitPrice(int unitPrice)
        {
            if (unitPrice <= 0) return 0;
            if (Managers.MiracleManager.Instance != null)
            {
                float mult = Managers.MiracleManager.Instance.GetActiveMultiplier("ingredientcost");
                if (mult < 1f && mult > 0f)
                {
                    return Mathf.Max(1, Mathf.RoundToInt(unitPrice * mult));
                }
            }
            return unitPrice;
        }

        public static bool TryGetTotal(int unitPrice, int quantity, PhoneDeliveryMode mode, out int total)
        {
            total = 0;
            if (unitPrice <= 0 || quantity <= 0 || quantity > MaxQuantity) return false;
            if (mode != PhoneDeliveryMode.Paquete && mode != PhoneDeliveryMode.Directo) return false;
            long subtotal = (long)unitPrice * quantity;
            long surcharge = mode == PhoneDeliveryMode.Directo
                ? (subtotal * DirectSurchargePercent + 99L) / 100L
                : ParcelFlatFee;
            long result = subtotal + surcharge;
            if (result > int.MaxValue) return false;
            total = (int)result;
            return true;
        }

        public static PhoneOrderStatus GetStatusAfterTime(PhoneShopOrder order, long nowUtc)
        {
            if (order == null) return PhoneOrderStatus.Entregado;
            if (order.status == PhoneOrderStatus.Entregado) return PhoneOrderStatus.Entregado;
            if (order.deliveryMode == PhoneDeliveryMode.Directo) return order.status;
            return nowUtc >= order.availableAtUtc ? PhoneOrderStatus.ListoParaRetirar : PhoneOrderStatus.EnCamino;
        }
    }
}
