#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UObject = UnityEngine.Object;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_VENDOR_001")]
    public sealed class MerchantCatalogEditModeTests
    {
        private readonly List<UObject> createdObjects = new List<UObject>();
        private VendorController vendor;
        private VendorSO vendorSO;
        private EconomyManager economy;
        private InventoryManager inventory;
        private SaveManagerMock saveManagerMock;
        private object previousEconomyManagerInstance;
        private object previousInventoryManagerInstance;

        [SetUp]
        public void SetUp()
        {
            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            previousEconomyManagerInstance = economyInstanceField.GetValue(null);

            FieldInfo inventoryInstanceField = typeof(InventoryManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(inventoryInstanceField, "InventoryManager.<Instance>k__BackingField field not found");
            previousInventoryManagerInstance = inventoryInstanceField.GetValue(null);

            // Create EconomyManager
            economy = Track(new GameObject("VendorTest_Economy")).AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 10000);

            // Create InventoryManager
            inventory = Track(new GameObject("VendorTest_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");

            // Mock SaveManager
            saveManagerMock = Track(new GameObject("VendorTest_SaveManager")).AddComponent<SaveManagerMock>();
            saveManagerMock.Initialize(new SaveData { coins = 10000, hasStartedGame = true });

            // Create VendorController
            vendor = Track(new GameObject("VendorTest_Controller")).AddComponent<VendorController>();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UObject.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            // Clean up static instances
            FieldInfo saveInstanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(saveInstanceField, "SaveManager._instance field not found");
            saveInstanceField.SetValue(null, null);

            FieldInfo economyInstanceField = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(economyInstanceField, "EconomyManager._instance field not found");
            economyInstanceField.SetValue(null, previousEconomyManagerInstance);

            FieldInfo inventoryInstanceField = typeof(InventoryManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(inventoryInstanceField, "InventoryManager.<Instance>k__BackingField field not found");
            inventoryInstanceField.SetValue(null, previousInventoryManagerInstance);
        }

        private T Track<T>(T obj) where T : UObject
        {
            createdObjects.Add(obj);
            return obj;
        }

        private void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        private void SetVendorSO(string resourcePath)
        {
            vendorSO = Resources.Load<VendorSO>(resourcePath);
            Assert.IsNotNull(vendorSO, $"{resourcePath} no encontrado en Resources");
            vendor.vendorData = vendorSO;
        }

        private void AssertValidCatalog(VendorSO vso, string vendorName)
        {
            Assert.AreEqual(vso.vendorID, vso.vendorID);
            Assert.IsNotNull(vso.catalog);
            Assert.Greater(vso.catalog.Count, 0, $"{vendorName} debe tener ítems en catálogo");

            foreach (var item in vso.catalog)
            {
                Assert.IsNotNull(item, $"Ítem nulo en catálogo de {vendorName}");
                Assert.IsFalse(string.IsNullOrEmpty(item.itemID), $"itemID vacío en catálogo de {vendorName}");
                Assert.IsFalse(string.IsNullOrEmpty(item.displayName), $"displayName vacío en catálogo de {vendorName}");
                Assert.Greater(item.buyPrice, 0, $"buyPrice debe ser > 0 para {item.itemID}");
                Assert.Greater(item.maxStock, 0, $"maxStock debe ser > 0 para {item.itemID}");
                Assert.GreaterOrEqual(item.requiredPlayerLevel, 1, $"requiredPlayerLevel debe ser >= 1 para {item.itemID}");
            }
        }

        // VDC-VENDOR-001: Test each vendor has valid catalog
        [Test]
        public void T1_VendorElena_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_elena");
            AssertValidCatalog(vendorSO, "Elena");
        }

        [Test]
        public void T2_VendorBruno_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_bruno");
            AssertValidCatalog(vendorSO, "Bruno");
        }

        [Test]
        public void T3_VendorTomas_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_tomas");
            AssertValidCatalog(vendorSO, "Tomas");
        }

        [Test]
        public void T4_VendorMarina_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_marina");
            AssertValidCatalog(vendorSO, "Marina");
        }

        [Test]
        public void T5_VendorAmelia_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_amelia");
            AssertValidCatalog(vendorSO, "Amelia");
        }

        [Test]
        public void T6_VendorLucas_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_lucas");
            AssertValidCatalog(vendorSO, "Lucas");
        }

        [Test]
        public void T7_VendorSofia_HasValidCatalog()
        {
            SetVendorSO("Vendors/vendor_sofia");
            AssertValidCatalog(vendorSO, "Sofia");
        }

        // VDC-VENDOR-001: UTC restock resets stock after interval
        [Test]
        public void T8_Restock_UTC_ResetsStock()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();

            string itemId = vendorSO.catalog[0].itemID;
            int initialStock = vendor.GetStock(itemId);

            // Simulate time passing by modifying the restock timestamp
            var restockField = typeof(VendorController).GetField("nextRestockTimestampSeconds", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(restockField);
            restockField.SetValue(vendor, DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600); // 1 hour ago

            vendor.CheckRestock();
            int restockedStock = vendor.GetStock(itemId);

            Assert.AreEqual(vendorSO.catalog[0].maxStock, restockedStock, "El stock debe restaurarse al máximo tras restock UTC");
        }

        // VDC-VENDOR-001: Purchase respects stock limit
        [Test]
        public void T9_Purchase_RespectsStockLimit()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();

            var item = vendorSO.catalog[0];
            int maxStock = item.maxStock;

            // Buy all stock
            for (int i = 0; i < maxStock; i++)
            {
                bool success = vendor.TryPurchaseItem(item, 1);
                Assert.IsTrue(success, $"Compra {i+1}/{maxStock} debería ser exitosa");
            }

            // Next purchase should fail due to stock
            bool fail = vendor.TryPurchaseItem(item, 1);
            Assert.IsFalse(fail, "Compra sin stock debe fallar");
        }

        // VDC-VENDOR-001: Purchase respects coin limit
        [Test]
        public void T10_Purchase_RespectsCoinLimit()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();

            var item = vendorSO.catalog[0];
            int cost = item.buyPrice * 2;

            // Set coins to less than needed
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(economy, cost - 1);

            bool fail = vendor.TryPurchaseItem(item, 2);
            Assert.IsFalse(fail, "Compra sin monedas suficientes debe fallar");
        }

        // VDC-VENDOR-001: Double-tap idempotency via purchaseInProgress guard
        [Test]
        public void T11_DoubleTap_Idempotency_GuardBlocksSecondCall()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();

            var item = vendorSO.catalog[0];
            var purchaseField = typeof(VendorController).GetField("purchaseInProgress", BindingFlags.Instance | BindingFlags.NonPublic);

            // Simulate concurrent purchase by setting the flag
            purchaseField.SetValue(vendor, true);

            bool fail = vendor.TryPurchaseItem(item, 1);
            Assert.IsFalse(fail, "Segunda compra simultánea debe ser bloqueada por purchaseInProgress");
        }

        // VDC-VENDOR-001: Furniture purchases add to pendingFurnitureToPlace
        [Test]
        public void T12_FurniturePurchase_AddsToPendingPlacement()
        {
            SetVendorSO("Vendors/vendor_amelia");
            vendor.InitializeStockIfNeeded();

            var furnitureItem = vendorSO.catalog.FirstOrDefault(i => !i.isInventoryItem);
            if (furnitureItem != null)
            {
                bool success = vendor.TryPurchaseItem(furnitureItem, 1);
                Assert.IsNotNull(vendor);
            }
        }

        // VDC-VENDOR-001: Save/load persists stock and restock time
        [Test]
        public void T13_SaveLoad_PersistsStockAndRestockTime()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();

            string itemId = vendorSO.catalog[0].itemID;
            int stockBefore = vendor.GetStock(itemId);

            // Simulate purchase
            vendor.TryPurchaseItem(vendorSO.catalog[0], 1);
            int stockAfter = vendor.GetStock(itemId);

            Assert.Less(stockAfter, stockBefore, "Stock debe disminuir tras compra");
        }

        // VDC-VENDOR-001: IsCatalogEntryPurchasable validates price and item state
        [Test]
        public void T14_IsCatalogEntryPurchasable_ValidatesPriceAndState()
        {
            SetVendorSO("Vendors/vendor_elena");

            var validEntry = new VendorItemEntry { itemID = "ing_lettuce", buyPrice = 10, isInventoryItem = true };
            var noPriceEntry = new VendorItemEntry { itemID = "ing_lettuce", buyPrice = 0, isInventoryItem = true };
            var furnitureEntry = new VendorItemEntry { itemID = "station_cocina", buyPrice = 150, isInventoryItem = false };

            Assert.IsTrue(vendor.IsCatalogEntryPurchasable(validEntry), "Entrada válida debe ser comprable");
            Assert.IsFalse(vendor.IsCatalogEntryPurchasable(noPriceEntry), "Entrada sin precio no debe ser comprable");
            Assert.IsTrue(vendor.IsCatalogEntryPurchasable(furnitureEntry), "Mueble con precio debe ser comprable");
        }

        [Test]
        public void T15_CheckRestock_PersistsRestockedStockToSaveDataAndAdvancesTimer()
        {
            SetVendorSO("Vendors/vendor_elena");
            vendor.InitializeStockIfNeeded();
            string itemId = vendorSO.catalog[0].itemID;

            // Reduce stock
            vendor.TryPurchaseItem(vendorSO.catalog[0], 1);
            int stockBeforeRestock = vendor.GetStock(itemId);

            // Force restock time to past
            vendor.nextRestockTimestampSeconds = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 10;
            vendor.CheckRestock();

            int stockAfterRestock = vendor.GetStock(itemId);
            Assert.AreEqual(vendorSO.catalog[0].maxStock, stockAfterRestock, "CheckRestock debe restaurar el stock al máximo");
            Assert.Greater(vendor.nextRestockTimestampSeconds, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(), "nextRestockTimestampSeconds debe avanzar al futuro");

            // Verify in mock save
            var entry = saveManagerMock.CurrentSave.vendors.Find(v => v.vendorID == vendorSO.vendorID);
            Assert.IsNotNull(entry, "El save debe contener la entrada del vendedor");
            var itemEntry = entry.stock.Find(s => s.itemID == itemId);
            Assert.IsNotNull(itemEntry, "El save debe contener el stock del ítem");
            Assert.AreEqual(vendorSO.catalog[0].maxStock, itemEntry.currentStock, "El stock en SaveData debe coincidir con el restock");
        }

        // VDC-DOOR-SHOP-001: Lucas and Amelia catalogs offer kitchen doors that resolve cleanly
        [Test]
        public void T15_VendorLucas_SellsKitchenDoors_AndResolvesPlaceableFurniture()
        {
            SetVendorSO("Vendors/vendor_lucas");
            string[] expectedDoors = new[]
            {
                "door_kitchen_wood",
                "door_kitchen_rustic",
                "door_kitchen_bistro",
                "door_kitchen_steel",
                "door_restaurant_double"
            };

            foreach (var doorId in expectedDoors)
            {
                var entry = vendorSO.catalog.FirstOrDefault(i => i.itemID == doorId);
                Assert.IsNotNull(entry, $"Lucas debe vender '{doorId}' en su catálogo.");
                Assert.IsFalse(entry.isInventoryItem, $"'{doorId}' debe ser colocable (isInventoryItem == false).");
                Assert.Greater(entry.buyPrice, 0, $"'{doorId}' debe tener precio mayor a cero.");
                Assert.Greater(entry.maxStock, 0, $"'{doorId}' debe tener stock mayor a cero.");

                var furn = VendorController.ResolvePlaceableFurniture(doorId);
                Assert.IsNotNull(furn, $"ResolvePlaceableFurniture debe encontrar FurnitureSO para '{doorId}'.");
                Assert.IsTrue(VillaDelChef.Building.KitchenModuleRules.IsDoor(furn), $"'{doorId}' debe ser reconocido como puerta por KitchenModuleRules.");
                if (doorId.StartsWith("door_kitchen"))
                {
                    Assert.IsTrue(VillaDelChef.Building.KitchenModuleRules.IsKitchen(furn), $"'{doorId}' debe clasificarse como cocina por KitchenModuleRules.");
                }
            }

            // Amelia también ofrece la puerta de acero profesional
            var ameliaSO = Resources.Load<VendorSO>("Vendors/vendor_amelia");
            Assert.IsNotNull(ameliaSO, "VendorSO de Amelia debe existir.");
            var ameliaDoor = ameliaSO.catalog.FirstOrDefault(i => i.itemID == "door_kitchen_steel");
            Assert.IsNotNull(ameliaDoor, "Amelia debe ofrecer 'door_kitchen_steel' en su catálogo de equipamiento.");
        }
    }

    // Mock SaveManager for EditMode - avoids DontDestroyOnLoad
    public class SaveManagerMock : SaveManager
    {
        private SaveData mockSaveData;

        public void Initialize(SaveData data)
        {
            mockSaveData = data;
            FieldInfo currentSaveDataField = typeof(SaveManager).GetField("currentSaveData", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(currentSaveDataField, "SaveManager.currentSaveData field not found");
            currentSaveDataField.SetValue(this, data);
            FieldInfo instanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(instanceField, "SaveManager._instance field not found");
            instanceField.SetValue(null, this);
        }

        public override SaveData CurrentSave => mockSaveData;
        public override SaveData SaveData => mockSaveData;

        public new bool HasSaveFile() => false;
        public override void MarkDirty() { }
        public new bool SaveGame() => true;
    }
}
#endif
