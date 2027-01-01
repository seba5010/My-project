using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor.Tests
{
    public class PhoneMessagesEditModeTests
    {
        private static SaveData CreateCleanSaveData()
        {
            var save = new SaveData
            {
                saveVersion = 11,
                coins = 500,
                level = 5,
                experience = 2500,
                reputation = 15,
                currentDay = 10,
                gameDay = 10,
                gameTimeMinutes = 1080,
                hasStartedGame = true,
                starterItemsGranted = true,
                villageMessages = new List<VillageMessage>()
            };
            save.NormalizeCollections();
            return save;
        }

        private static VillageMessage CreateTestMessage(string id, string sender, long day, bool isRead)
        {
            return new VillageMessage
            {
                messageId = id,
                senderFictionalName = sender,
                senderRole = SenderRole.Friend,
                text = "Mensaje de prueba para " + sender,
                triggerCondition = "test",
                dayGenerated = day,
                isRead = isRead,
                linkedQuestId = "",
                rewardClaimed = false
            };
        }

        private static void ResetSingleton(System.Type type, string propertyName)
        {
            var property = type.GetProperty(propertyName,
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(property, $"{type.Name}.{propertyName} not found");
            property.SetValue(null, null);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName} en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        [Test]
        public void VillageMessageService_GetMessagesForPhone_OrdenaNoLeidosYDiaDescendente()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            InvokeLifecycle(service, "Awake");
            service.OnLoadGame(CreateCleanSaveData());

            service.QueueMessage(CreateTestMessage("m1", "Leido viejo", 2, true));
            service.QueueMessage(CreateTestMessage("m2", "No leido viejo", 1, false));
            service.QueueMessage(CreateTestMessage("m3", "Leido nuevo", 5, true));
            service.QueueMessage(CreateTestMessage("m4", "No leido nuevo", 4, false));

            var messages = service.GetMessagesForPhone();

            Assert.AreEqual(4, messages.Count);
            Assert.AreEqual("m4", messages[0].messageId, "Primero el no leído más nuevo.");
            Assert.AreEqual("m2", messages[1].messageId, "Luego el no leído más viejo.");
            Assert.AreEqual("m3", messages[2].messageId, "Después los leídos por día descendente.");
            Assert.AreEqual("m1", messages[3].messageId, "Al final el leído más viejo.");

            Object.DestroyImmediate(service.gameObject);
        }

        [Test]
        public void PhoneMessageUI_BotonesAccion_TienenTamanoYFuncionan()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            ResetSingleton(typeof(PhoneMessageUI), "Instance");
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            InvokeLifecycle(service, "Awake");
            service.OnLoadGame(CreateCleanSaveData());
            service.QueueMessage(CreateTestMessage("m1", "Elena", 3, false));

            var root = new GameObject("PhoneMessageUI", typeof(RectTransform));
            try
            {
                var rect = root.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(320, 700);
                var phone = root.AddComponent<PhoneMessageUI>();
                phone.OnTabSelected();

                var markRead = root.transform.Find("MessageSplitView/MessageDetailPanel/ActionButtons/MarkReadButton");
                var delete = root.transform.Find("MessageSplitView/MessageDetailPanel/ActionButtons/DeleteButton");
                Assert.IsNotNull(markRead, "Debe existir botón Marcar leído.");
                Assert.IsNotNull(delete, "Debe existir botón Eliminar.");

                var markLe = markRead.GetComponent<LayoutElement>();
                var deleteLe = delete.GetComponent<LayoutElement>();
                Assert.IsNotNull(markLe, "Marcar leído debe tener LayoutElement para no colapsar.");
                Assert.IsNotNull(deleteLe, "Eliminar debe tener LayoutElement para no colapsar.");
                Assert.GreaterOrEqual(markLe.minHeight, 44f);
                Assert.GreaterOrEqual(deleteLe.minHeight, 44f);

                markRead.GetComponent<Button>().onClick.Invoke();
                Assert.IsTrue(service.GetMessagesForPhone()[0].isRead, "Marcar leído debe actualizar el mensaje.");

                delete.GetComponent<Button>().onClick.Invoke();
                Assert.AreEqual(0, service.GetMessagesForPhone().Count, "Eliminar debe quitar el mensaje.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(service.gameObject);
            }
        }

        [Test]
        public void PhoneMessageUI_Layout_ListaOcupaAltoDisponible()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            ResetSingleton(typeof(PhoneMessageUI), "Instance");
            var root = new GameObject("PhoneMessageUI", typeof(RectTransform));
            try
            {
                var rect = root.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(320, 700);
                var phone = root.AddComponent<PhoneMessageUI>();
                phone.EnsureInitialized();

                var split = root.transform.Find("MessageSplitView");
                Assert.IsNotNull(split, "Debe existir el contenedor principal.");
                var splitVlg = split.GetComponent<VerticalLayoutGroup>();
                Assert.IsNotNull(splitVlg);
                Assert.IsTrue(splitVlg.childForceExpandHeight, "La vista debe expandirse para usar el alto disponible.");

                var listPanel = split.Find("MessageListPanel");
                var detailPanel = split.Find("MessageDetailPanel");
                Assert.IsNotNull(listPanel);
                Assert.IsNotNull(detailPanel);
                var listLe = listPanel.GetComponent<LayoutElement>();
                var detailLe = detailPanel.GetComponent<LayoutElement>();
                Assert.IsNotNull(listLe);
                Assert.IsNotNull(detailLe);
                Assert.Greater(listLe.flexibleHeight, 0f, "La lista debe ser flexible en altura.");
                Assert.Greater(detailLe.flexibleHeight, 0f, "El detalle debe ser flexible en altura.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PhoneMessageUI_EliminarRefrescaListaYQuedaGuardado()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            ResetSingleton(typeof(PhoneMessageUI), "Instance");
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            InvokeLifecycle(service, "Awake");
            service.OnLoadGame(CreateCleanSaveData());
            service.QueueMessage(CreateTestMessage("m1", "Elena", 3, false));

            var root = new GameObject("PhoneMessageUI", typeof(RectTransform));
            try
            {
                var rect = root.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(320, 700);
                var phone = root.AddComponent<PhoneMessageUI>();
                phone.OnTabSelected();

                var delete = root.transform.Find("MessageSplitView/MessageDetailPanel/ActionButtons/DeleteButton");
                Assert.IsNotNull(delete, "Debe existir botón Eliminar.");
                delete.GetComponent<Button>().onClick.Invoke();

                Assert.AreEqual(0, service.GetMessagesForPhone().Count, "Eliminar debe quitar el mensaje guardado.");
                var container = root.transform.Find("MessageSplitView/MessageListPanel/MessageScrollView/Viewport/MessageContainer");
                Assert.IsNotNull(container);
                Assert.AreEqual(0, container.childCount, "La lista debe refrescarse al instante.");
                var empty = root.transform.Find("MessageSplitView/MessageListPanel/EmptyState");
                Assert.IsNotNull(empty);
                Assert.IsTrue(empty.gameObject.activeSelf, "Sin mensajes debe mostrarse el estado vacío.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(service.gameObject);
            }
        }
    }
}
