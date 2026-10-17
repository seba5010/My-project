#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Phone;

namespace VillaDelChef.EditorTests
{
    public class PhoneShopTests
    {
        [Test]
        public void DirectDeliveryHasPercentSurcharge()
        {
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(100, 2, PhoneDeliveryMode.Directo, out int total));
            Assert.AreEqual(250, total);
        }

        [Test]
        public void ParcelHasFlatFee()
        {
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(100, 2, PhoneDeliveryMode.Paquete, out int total));
            Assert.AreEqual(205, total);
        }

        [Test]
        public void OverflowAndInvalidQuantitiesAreRejected()
        {
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(int.MaxValue, 20, PhoneDeliveryMode.Paquete, out _));
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(100, 0, PhoneDeliveryMode.Directo, out _));
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(100, 21, PhoneDeliveryMode.Paquete, out _));
        }

        [Test]
        public void ParcelsOnlyBecomeReadyAtUtcDeadline()
        {
            var order = new PhoneShopOrder
            {
                deliveryMode = PhoneDeliveryMode.Paquete, status = PhoneOrderStatus.EnCamino,
                availableAtUtc = 1000
            };
            Assert.AreEqual(PhoneOrderStatus.EnCamino, PhoneShopPricing.GetStatusAfterTime(order, 999));
            Assert.AreEqual(PhoneOrderStatus.ListoParaRetirar, PhoneShopPricing.GetStatusAfterTime(order, 1000));
        }

        [Test]
        public void DeliveredOrdersStayDelivered()
        {
            var order = new PhoneShopOrder
            {
                deliveryMode = PhoneDeliveryMode.Paquete, status = PhoneOrderStatus.Entregado,
                availableAtUtc = 1000
            };
            Assert.AreEqual(PhoneOrderStatus.Entregado, PhoneShopPricing.GetStatusAfterTime(order, 2000));
        }
    }
}
#endif
