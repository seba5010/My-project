#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_PHONE_TXN_001_OC")]
    public sealed class PhoneCheckoutTransactionEditModeTests
    {
        private const string SaveFileName = "villadelchef_save.json";
        private static readonly string RealSavePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        private static readonly string RealBackupPath = RealSavePath + ".bak";

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private SaveManager saveManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;
        private PhoneShopService shopService;
        private IngredientSO flour;
        private IngredientSO salt;
        private string tempDirectory;
        private string savePath;
        private bool realSaveExisted;
        private byte[] realSaveBytes;
        private bool realBackupExisted;
        private byte[] realBackupBytes;

        [SetUp]
        public void SetUp()
        {
            SnapshotRealFiles();
            ResetSingletons();

            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_PhoneTxnTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, SaveFileName);

            SaveData data = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                coins = 1000,
                level = 50,
                hasStartedGame = true
            };

            GameObject saveObject = Track(new GameObject("SaveManager_PhoneTxnTest"));
            saveObject.SetActive(false);
            saveManager = saveObject.AddComponent<SaveManager>();
            SetField(saveManager, "saveFilePath", savePath);
            SetField(saveManager, "currentSaveData", data);
            SetStaticField(typeof(SaveManager), "_instance", saveManager);

            GameObject economyObject = Track(new GameObject("EconomyManager_PhoneTxnTest"));
            economyObject.SetActive(false);
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetField(economyManager, "coins", data.coins);
            SetAutoPropertySingleton(typeof(EconomyManager), economyManager);

            GameObject inventoryObject = Track(new GameObject("InventoryManager_PhoneTxnTest"));
            inventoryObject.SetActive(false);
            inventoryManager = inventoryObject.AddComponent<InventoryManager>();
            SetAutoPropertySingleton(typeof(InventoryManager), inventoryManager);

            GameObject shopObject = Track(new GameObject("PhoneShopService_TxnTest"));
            shopObject.SetActive(false);
            shopService = shopObject.AddComponent<PhoneShopService>();
            SetAutoPropertySingleton(typeof(PhoneShopService), shopService);

            flour = CreateIngredient("test_harina", "Harina de prueba", 100);
            salt = CreateIngredient("test_sal", "Sal de prueba", 40);
            List<IngredientSO> catalog = GetField<List<IngredientSO>>(shopService, "catalog");
            catalog.Add(flour);
            catalog.Add(salt);
            SetField(shopService, "catalogLoaded", true);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object createdObject in createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) UnityEngine.Object.DestroyImmediate(createdObject);
            }
            createdObjects.Clear();
            ResetSingletons();

            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);
            string failedTempPath = tempDirectory + ".tmp";
            if (File.Exists(failedTempPath)) File.Delete(failedTempPath);

            AssertRealFilesUntouched();
        }

        [Test]
        public void T1_DirectMultiItemCheckout_ChargesOnceAndDeliversExactQuantities()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));
            Assert.IsTrue(PhoneCartService.Add(salt, 3, out _));

            bool checkoutSucceeded = shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string checkoutMessage, out List<PhoneShopOrder> orders);
            Assert.IsTrue(checkoutSucceeded, checkoutMessage);

            Assert.AreEqual(2, orders.Count);
            Assert.AreEqual(600, economyManager.Coins);
            Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(3, inventoryManager.GetItemCount(salt.ingredientID));
            Assert.AreEqual(0, PhoneCartService.Count());
            Assert.AreEqual(2, saveManager.CurrentSave.phoneShopOrders.Count);
            Assert.AreEqual(2, orders.Select(order => order.orderID).Distinct().Count());
            Assert.AreEqual(orders[0].orderedAtUtc, orders[1].orderedAtUtc);

            SaveData persisted = ReadSave();
            Assert.AreEqual(600, persisted.coins);
            Assert.AreEqual(2, persisted.phoneShopOrders.Count);
            Assert.AreEqual(2, persisted.inventory.Find(entry => entry.itemID == flour.ingredientID).amount);
            Assert.AreEqual(3, persisted.inventory.Find(entry => entry.itemID == salt.ingredientID).amount);
        }

        [Test]
        public void T2_InsufficientBalance_PreservesCartOrdersAndInventory()
        {
            SetCoins(50);
            Assert.IsTrue(PhoneCartService.Add(flour, 1, out _));

            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out _, out List<PhoneShopOrder> orders));

            Assert.AreEqual(0, orders.Count);
            Assert.AreEqual(50, economyManager.Coins);
            Assert.AreEqual(1, PhoneCartService.Count());
            Assert.AreEqual(0, saveManager.CurrentSave.phoneShopOrders.Count);
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));
        }

        [Test]
        public void T3_UnavailableCatalogLine_PreservesEntireTransaction()
        {
            saveManager.CurrentSave.phoneCartItems.Add(new PhoneCartLine("test_sin_stock", 2));

            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out _, out List<PhoneShopOrder> orders));

            Assert.AreEqual(0, orders.Count);
            Assert.AreEqual(1000, economyManager.Coins);
            Assert.AreEqual(1, PhoneCartService.Count());
            Assert.AreEqual(0, saveManager.CurrentSave.phoneShopOrders.Count);
            Assert.AreEqual(0, inventoryManager.GetAllItems().Count);
        }

        [Test]
        public void T4_ReentrantDoubleConfirmation_ProducesOneChargeAndOneOrder()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));
            bool nestedResult = true;
            int coinEvents = 0;
            Action<int> reentrantConfirmation = ignoredCoins =>
            {
                coinEvents++;
                nestedResult = shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out _, out _);
            };
            GameEvents.OnCoinsChanged += reentrantConfirmation;
            try
            {
                bool checkoutSucceeded = shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string checkoutMessage, out List<PhoneShopOrder> orders);
                Assert.IsTrue(checkoutSucceeded, checkoutMessage);
                Assert.IsFalse(nestedResult);
                Assert.AreEqual(1, coinEvents);
                Assert.AreEqual(750, economyManager.Coins);
                Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));
                Assert.AreEqual(1, orders.Count);
                Assert.AreEqual(1, saveManager.CurrentSave.phoneShopOrders.Count);
            }
            finally
            {
                GameEvents.OnCoinsChanged -= reentrantConfirmation;
            }
        }

        [Test]
        public void T5_SaveFailure_RollsBackCoinsInventoryOrdersAndCart()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));
            Assert.IsTrue(PhoneCartService.Add(salt, 3, out _));
            SetField(saveManager, "saveFilePath", Path.Combine(tempDirectory, "missing", SaveFileName));
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("\\[SaveManager\\] Failed to save game:.*"));

            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out _, out List<PhoneShopOrder> orders));

            Assert.AreEqual(0, orders.Count);
            Assert.AreEqual(1000, economyManager.Coins);
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(0, inventoryManager.GetItemCount(salt.ingredientID));
            Assert.AreEqual(0, saveManager.CurrentSave.phoneShopOrders.Count);
            CollectionAssert.AreEquivalent(
                new[] { "test_harina:2", "test_sal:3" },
                PhoneCartService.GetLines().Select(line => line.itemID + ":" + line.quantity));
        }

        [Test]
        public void T6_ParcelCheckout_UsesOneUtcDeadlineAndNoImmediateInventory()
        {
            SetCoins(5000);
            Assert.IsTrue(PhoneCartService.Add(flour, 1, out _));
            Assert.IsTrue(PhoneCartService.Add(salt, 2, out _));
            Assert.IsTrue(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Paquete, out int previewTotal, out string previewReason), previewReason);
            Assert.AreEqual(1680, previewTotal, "El envio fijo se cobra una sola vez por carrito.");

            bool checkoutSucceeded = shopService.TryCheckoutCart(PhoneDeliveryMode.Paquete, out string checkoutMessage, out List<PhoneShopOrder> orders);
            Assert.IsTrue(checkoutSucceeded, checkoutMessage);

            Assert.AreEqual(2, orders.Count);
            Assert.AreEqual(1, orders.Select(order => order.orderedAtUtc).Distinct().Count());
            foreach (PhoneShopOrder order in orders)
            {
                Assert.AreEqual(PhoneOrderStatus.EnCamino, order.status);
                Assert.AreEqual(PhoneShopPricing.DeliverySeconds, order.availableAtUtc - order.orderedAtUtc);
                Assert.AreEqual(PhoneOrderStatus.EnCamino, PhoneShopPricing.GetStatusAfterTime(order, order.availableAtUtc - 1));
                Assert.AreEqual(PhoneOrderStatus.ListoParaRetirar, PhoneShopPricing.GetStatusAfterTime(order, order.availableAtUtc));
            }
            Assert.AreEqual(0, inventoryManager.GetAllItems().Count);
            Assert.AreEqual(3320, economyManager.Coins);
        }

        [Test]
        public void T7_PendingCart_SaveRoundTripPreservesLinesAndQuantities()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 4, out _));
            Assert.IsTrue(PhoneCartService.Add(salt, 2, out _));
            Assert.IsTrue(saveManager.SaveGame());

            SaveData persisted = ReadSave();

            CollectionAssert.AreEquivalent(
                new[] { "test_harina:4", "test_sal:2" },
                persisted.phoneCartItems.Select(line => line.itemID + ":" + line.quantity));
            Assert.AreEqual(1000, persisted.coins);
            Assert.AreEqual(0, persisted.phoneShopOrders.Count);
        }

        [Test]
        public void T8_PhoneNavigation_BackPreservesCartAndClosesFromHome()
        {
            GameObject uiObject = Track(new GameObject("PhoneUI_NavigationTest"));
            PhoneUIController controller = uiObject.AddComponent<PhoneUIController>();
            controller.EnsureUIBuilt();
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));

            controller.ShowShop();
            Assert.AreEqual(PhoneUIController.View.Tienda, GetField<PhoneUIController.View>(controller, "currentView"));

            controller.ShowCart();
            Assert.AreEqual(PhoneUIController.View.Carrito, GetField<PhoneUIController.View>(controller, "currentView"));
            InvokePrivate(controller, "NavigateBack");
            Assert.AreEqual(PhoneUIController.View.Tienda, GetField<PhoneUIController.View>(controller, "currentView"));
            Assert.AreEqual(1, PhoneCartService.Count());
            Assert.AreEqual(2, PhoneCartService.GetLines()[0].quantity);

            controller.ShowProfile();
            InvokePrivate(controller, "NavigateBack");
            Assert.AreEqual(PhoneUIController.View.Inicio, GetField<PhoneUIController.View>(controller, "currentView"));

            controller.TogglePhone();
            Assert.IsTrue(GetField<bool>(controller, "opened"));
            InvokePrivate(controller, "NavigateBack");
            Assert.IsFalse(GetField<bool>(controller, "opened"));
        }

        [Test]
        public void T20_HistorialDeEntregas_NoCreceSinFin_YConservaLosPaquetesPendientes()
        {
            List<PhoneShopOrder> orders = saveManager.CurrentSave.phoneShopOrders;
            orders.Add(new PhoneShopOrder { orderID = "pendiente", itemID = salt.ingredientID, quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete, status = PhoneOrderStatus.EnCamino, availableAtUtc = long.MaxValue });
            for (int i = 0; i < PhoneShopService.DeliveredHistoryLimit + 10; i++)
                orders.Add(new PhoneShopOrder { orderID = "vieja" + i, itemID = salt.ingredientID, quantity = 1, status = PhoneOrderStatus.Entregado });

            Assert.IsTrue(shopService.TryOrder(flour, 1, PhoneDeliveryMode.Directo, out string message), message);

            Assert.AreEqual(PhoneShopService.DeliveredHistoryLimit, orders.Count(o => o.status == PhoneOrderStatus.Entregado));
            Assert.IsTrue(orders.Any(o => o.orderID == "pendiente"), "un paquete pagado nunca se borra");
            Assert.IsTrue(orders.Any(o => o.itemID == flour.ingredientID), "la compra nueva queda en el historial");
            Assert.IsFalse(orders.Any(o => o.orderID == "vieja0"), "se borra lo más antiguo");
        }

        [Test]
        public void T21_ProductoQueYaNoSeVende_SaleDelCarrito_YElRestoSePuedePagar()
        {
            saveManager.CurrentSave.phoneCartItems.Add(new PhoneCartLine("test_descontinuado", 2));
            Assert.IsTrue(PhoneCartService.Add(flour, 1, out _));
            Assert.AreEqual(0, PhoneCartService.RemoveMissing(new List<IngredientSO>()), "con la tienda cargando no se borra nada");
            Assert.AreEqual(1, PhoneCartService.RemoveMissing(shopService.GetCatalog()));
            Assert.AreEqual(1, PhoneCartService.Count());
            Assert.IsTrue(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string message, out _), message);
        }

        [Test]
        public void T22_RecogerTodo_EntregaCadaPaqueteUnaSolaVez()
        {
            SetCoins(5000);
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));
            Assert.IsTrue(PhoneCartService.Add(salt, 3, out _));
            Assert.IsTrue(shopService.TryCheckoutCart(PhoneDeliveryMode.Paquete, out string message, out List<PhoneShopOrder> orders), message);
            Assert.IsFalse(shopService.TryClaimAllReady(out _), "aún van en camino");
            foreach (PhoneShopOrder order in orders) order.availableAtUtc = 0;

            Assert.IsTrue(shopService.TryClaimAllReady(out message), message);
            Assert.IsFalse(shopService.TryClaimAllReady(out _));
            Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(3, inventoryManager.GetItemCount(salt.ingredientID));
            Assert.AreEqual(0, shopService.ReadyParcelCount());
        }

        [Test]
        public void T23_AvisoDeCongelados_SoloCuandoAlgoLlegoCongelado()
        {
            Assert.IsEmpty(PhoneShopService.FrozenNotice(new[] { "Harina" }, new[] { "ing_flour" }));
            string notice = PhoneShopService.FrozenNotice(new[] { "Harina", "Papa congelada" }, new[] { "ing_flour", "ing_papa_congelada" });
            StringAssert.Contains("microondas", notice);
            StringAssert.Contains("Papa congelada", notice);
            StringAssert.DoesNotContain("Harina", notice);
        }

        private IngredientSO CreateIngredient(string id, string displayName, int price)
        {
            IngredientSO ingredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingredient.ingredientID = id;
            ingredient.ingredientName = displayName;
            ingredient.buyPrice = price;
            ingredient.unlockLevel = 1;
            ingredient.category = IngredientCategory.Comprable;
            ingredient.isPerishable = false;
            return ingredient;
        }

        private void SetCoins(int amount)
        {
            SetField(economyManager, "coins", amount);
            saveManager.CurrentSave.coins = amount;
        }

        private SaveData ReadSave()
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontro el campo interno " + name + ".");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontro el campo interno " + name + ".");
            return (T)field.GetValue(target);
        }

        private static void SetStaticField(Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, "No se encontro el campo estatico " + name + ".");
            field.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string name)
        {
            MethodInfo method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontro el metodo interno " + name + ".");
            method.Invoke(target, null);
        }

        private static void SetAutoPropertySingleton(Type type, object value)
        {
            FieldInfo field = type.GetField("<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field,
                "No se encontró un campo singleton compatible en " + type.Name + ".");
            field.SetValue(null, value);
        }

        private static void ResetSingletons()
        {
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetAutoPropertySingleton(typeof(EconomyManager), null);
            SetAutoPropertySingleton(typeof(InventoryManager), null);
            SetAutoPropertySingleton(typeof(PhoneShopService), null);
            SetStaticField(typeof(PhoneUIController), "active", null);
        }

        private void SnapshotRealFiles()
        {
            realSaveExisted = File.Exists(RealSavePath);
            realSaveBytes = realSaveExisted ? File.ReadAllBytes(RealSavePath) : null;
            realBackupExisted = File.Exists(RealBackupPath);
            realBackupBytes = realBackupExisted ? File.ReadAllBytes(RealBackupPath) : null;
        }

        private void AssertRealFilesUntouched()
        {
            Assert.AreEqual(realSaveExisted, File.Exists(RealSavePath));
            Assert.AreEqual(realBackupExisted, File.Exists(RealBackupPath));
            if (realSaveExisted) CollectionAssert.AreEqual(realSaveBytes, File.ReadAllBytes(RealSavePath));
            if (realBackupExisted) CollectionAssert.AreEqual(realBackupBytes, File.ReadAllBytes(RealBackupPath));
        }
    }
}
#endif
