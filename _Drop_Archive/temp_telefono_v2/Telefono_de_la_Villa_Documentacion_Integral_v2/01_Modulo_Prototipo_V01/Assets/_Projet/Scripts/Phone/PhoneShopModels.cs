using System;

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
        // El mensaje permanece local. Nunca indica "enviado" a otro jugador.
        public bool localOnly = true;
    }

    public static class PhoneShopPricing
    {
        public const int DirectSurchargePercent = 25;
        public const int ParcelFlatFee = 5;
        public const int DeliverySeconds = 120;
        public const int MaxQuantity = 20;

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
