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
            Assert.AreEqual(1700, total);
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

        [Test]
        public void PerishableFoodsArriveFrozenForMicrowaveDefrosting()
        {
            var go = new UnityEngine.GameObject("PhoneShopService_Test");
            var service = go.AddComponent<PhoneShopService>();

            var meat = UnityEngine.ScriptableObject.CreateInstance<VillaDelChef.ScriptableObjects.IngredientSO>();
            meat.ingredientID = "ing_carne_vacuno";
            meat.ingredientName = "Carne de Vacuno";
            meat.category = VillaDelChef.ScriptableObjects.IngredientCategory.Carnico;
            meat.isPerishable = true;

            var deliveredMeat = service.GetFrozenDeliveryVariant(meat);
            Assert.IsNotNull(deliveredMeat);
            Assert.IsTrue(deliveredMeat.ingredientID.Contains("congelad") || deliveredMeat.preservationState == VillaDelChef.ScriptableObjects.PreservationState.Congelado);

            var sugar = UnityEngine.ScriptableObject.CreateInstance<VillaDelChef.ScriptableObjects.IngredientSO>();
            sugar.ingredientID = "ing_azucar";
            sugar.ingredientName = "Azúcar";
            sugar.category = VillaDelChef.ScriptableObjects.IngredientCategory.Comprable;
            sugar.isPerishable = false;

            var deliveredSugar = service.GetFrozenDeliveryVariant(sugar);
            Assert.AreEqual(sugar, deliveredSugar);

            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(meat);
            UnityEngine.Object.DestroyImmediate(sugar);
        }

        [Test]
        public void OrderAccelerationReducesTimeRemaining()
        {
            var go = new UnityEngine.GameObject("PhoneShopService_Test");
            var service = go.AddComponent<PhoneShopService>();

            var order = new PhoneShopOrder
            {
                orderID = "test_order_accel",
                itemID = "ing_choclo",
                itemName = "Choclo",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete,
                status = PhoneOrderStatus.EnCamino,
                availableAtUtc = 1000
            };

            // Setup a mock CurrentSave if SaveManager is available
            if (VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.CurrentSave != null)
            {
                var save = VillaDelChef.Save.SaveManager.Instance.CurrentSave;
                if (save.phoneShopOrders == null) save.phoneShopOrders = new System.Collections.Generic.List<PhoneShopOrder>();
                save.phoneShopOrders.Add(order);

                bool ok = service.AccelerateOrder("test_order_accel", 15);
                Assert.IsTrue(ok);
                Assert.AreEqual(985, order.availableAtUtc);

                save.phoneShopOrders.Remove(order);
            }

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void ChatMessagesAreIsolatedByThread()
        {
            var go = new UnityEngine.GameObject("PhoneShopService_ChatTest");
            var service = go.AddComponent<PhoneShopService>();

            if (VillaDelChef.Save.SaveManager.Instance != null && VillaDelChef.Save.SaveManager.Instance.CurrentSave != null)
            {
                var save = VillaDelChef.Save.SaveManager.Instance.CurrentSave;
                if (save.phoneChatMessages == null) save.phoneChatMessages = new System.Collections.Generic.List<PhoneChatMessage>();

                bool saved1 = service.SaveLocalMessage("Hola Mateo", "mateo", out string msg1);
                bool saved2 = service.SaveLocalMessage("Hola Sofia", "sofia", out string msg2);

                Assert.IsTrue(saved1);
                Assert.IsTrue(saved2);

                var mateoMsgs = service.GetMessagesForThread("mateo");
                var sofiaMsgs = service.GetMessagesForThread("sofia");

                Assert.IsTrue(mateoMsgs.Exists(m => m.body == "Hola Mateo"));
                Assert.IsFalse(mateoMsgs.Exists(m => m.body == "Hola Sofia"));

                Assert.IsTrue(sofiaMsgs.Exists(m => m.body == "Hola Sofia"));
                Assert.IsFalse(sofiaMsgs.Exists(m => m.body == "Hola Mateo"));

                // Clean up
                save.phoneChatMessages.RemoveAll(m => m.threadID == "mateo" || m.threadID == "sofia");
            }

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
#endif
