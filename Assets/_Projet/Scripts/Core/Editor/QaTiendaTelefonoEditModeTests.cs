#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_TIENDA_TELEFONO")]
    public sealed class QaTiendaTelefonoEditModeTests
    {
        private const string SaveFileName = "villadelchef_save.json";
        private static readonly string RealSavePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        private static readonly string RealBackupPath = RealSavePath + ".bak";

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private SaveManager saveManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;
        private PhoneShopService shopService;
        private PhoneUIController phoneUI;
        private IngredientSO flour;
        private IngredientSO salt;
        private IngredientSO tomato;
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

            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_QaTiendaTel_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, SaveFileName);

            SaveData data = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                coins = 10000,
                level = 50,
                hasStartedGame = true,
                starterItemsGranted = true
            };

            GameObject saveObject = Track(new GameObject("SaveManager_QaTienda"));
            saveObject.SetActive(false);
            saveManager = saveObject.AddComponent<SaveManager>();
            SetField(saveManager, "saveFilePath", savePath);
            SetField(saveManager, "currentSaveData", data);
            SetStaticField(typeof(SaveManager), "_instance", saveManager);

            GameObject economyObject = Track(new GameObject("EconomyManager_QaTienda"));
            economyObject.SetActive(false);
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetField(economyManager, "coins", data.coins);
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);

            GameObject inventoryObject = Track(new GameObject("InventoryManager_QaTienda"));
            inventoryObject.SetActive(false);
            inventoryManager = inventoryObject.AddComponent<InventoryManager>();
            SetAutoPropertySingleton(typeof(InventoryManager), inventoryManager);
            InvokePrivate(inventoryManager, "SubscribeToSaveManager");

            GameObject shopObject = Track(new GameObject("PhoneShopService_QaTienda"));
            shopObject.SetActive(false);
            shopService = shopObject.AddComponent<PhoneShopService>();
            SetAutoPropertySingleton(typeof(PhoneShopService), shopService);

            flour = CreateIngredient("qa_harina", "Harina QA", 1000, IngredientCategory.Comprable, false);
            salt = CreateIngredient("qa_sal", "Sal QA", 400, IngredientCategory.Aderezo, false);
            tomato = CreateIngredient("qa_tomate", "Tomate QA", 600, IngredientCategory.Cultivable, false);

            List<IngredientSO> catalog = GetField<List<IngredientSO>>(shopService, "catalog");
            catalog.Add(flour);
            catalog.Add(salt);
            catalog.Add(tomato);
            SetField(shopService, "catalogLoaded", true);
            SetField(shopService, "resourceIndexBuilt", true);

            GameObject phoneObject = Track(new GameObject("PhoneUI_QaTienda"));
            phoneObject.SetActive(false);
            phoneUI = phoneObject.AddComponent<PhoneUIController>();
            SetField(phoneUI, "shop", shopService);
            phoneUI.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();
            ResetSingletons();

            if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);
            string failedTempPath = tempDirectory + ".tmp";
            if (File.Exists(failedTempPath)) File.Delete(failedTempPath);

            AssertRealFilesUntouched();
        }

        [Test]
        public void FiltrosPorCategoria_MuestranLas6PildorasYFiltranCorrectamente()
        {
            phoneUI.ShowShop();

            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Assert.IsNotNull(content);
            Transform categoryRow = content.Find("CategoryRow");
            Assert.IsNotNull(categoryRow, "Debe existir CategoryRow en la tienda.");

            string[] expectedPills = { "Todos", "Verduras", "Carnes", "Despensa", "Condimentos", "Procesados" };
            foreach (string pillName in expectedPills)
            {
                Transform pill = categoryRow.Find("Pill_" + pillName);
                Assert.IsNotNull(pill, "Falta la pildora de categoria: " + pillName);
            }

            IngredientSO meat = CreateIngredient("ing_carne_vacuno", "Carne", 2000, IngredientCategory.Carnico, true);
            IngredientSO processed = CreateIngredient("ing_palta_molida", "Palta Molida", 900, IngredientCategory.Procesado, true);

            Assert.IsTrue(PhoneUIController.MatchesCategory(tomato, PhoneUIController.ShopCategory.Verduras));
            Assert.IsTrue(PhoneUIController.MatchesCategory(meat, PhoneUIController.ShopCategory.Carnes));
            Assert.IsTrue(PhoneUIController.MatchesCategory(flour, PhoneUIController.ShopCategory.Despensa));
            Assert.IsTrue(PhoneUIController.MatchesCategory(salt, PhoneUIController.ShopCategory.Condimentos));
            Assert.IsTrue(PhoneUIController.MatchesCategory(processed, PhoneUIController.ShopCategory.Procesados));
            Assert.IsTrue(PhoneUIController.MatchesCategory(processed, PhoneUIController.ShopCategory.Todos));
            Assert.IsFalse(PhoneUIController.MatchesCategory(processed, PhoneUIController.ShopCategory.Verduras));

            // Verificar que ProductGrid filtra en UI al pulsar la pildora Verduras y sin cuadros blancos (R27)
            HashSet<string> recipeIds = GetField<HashSet<string>>(shopService, "recipeIngredientIds");
            recipeIds.Add(flour.ingredientID);
            recipeIds.Add(salt.ingredientID);
            recipeIds.Add(tomato.ingredientID);

            Button verdurasBtn = categoryRow.Find("Pill_Verduras").GetComponent<Button>();
            verdurasBtn.onClick.Invoke();

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform productGrid = content.Find("ProductGrid");
            Assert.IsNotNull(productGrid, "Debe existir ProductGrid en la tienda.");
            Assert.IsNotNull(productGrid.Find("ProdCard_" + tomato.ingredientID), "Verduras debe mostrar tomate.");
            Assert.IsNull(productGrid.Find("ProdCard_" + flour.ingredientID), "Verduras no debe mostrar harina.");
            Assert.IsNull(productGrid.Find("ProdCard_" + salt.ingredientID), "Verduras no debe mostrar sal.");

            Image tomatoIcon = productGrid.Find("ProdCard_" + tomato.ingredientID + "/Icon").GetComponent<Image>();
            Assert.IsNull(tomatoIcon.sprite);
            Assert.IsFalse(tomatoIcon.enabled, "R27: tarjeta sin sprite no debe mostrar cuadro blanco.");
        }

        [Test]
        public void TarjetaSeleccionada_MuestraStockEnDespensaYSelectorCantidad()
        {
            Assert.IsTrue(inventoryManager.AddItem(flour.ingredientID, 7));

            SetField(phoneUI, "selectedItem", flour);
            SetField(phoneUI, "quantity", 1);
            phoneUI.ShowShop();

            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform selectedCard = content.Find("SelectedProductCard");
            Assert.IsNotNull(selectedCard, "Debe mostrarse SelectedProductCard cuando hay un producto seleccionado.");

            string allCardText = string.Join(" | ", selectedCard.GetComponentsInChildren<Text>(true).Select(t => t.text));
            StringAssert.Contains("Despensa: 7 un.", allCardText);
            StringAssert.Contains("Directo (+25%)", allCardText);
            StringAssert.Contains("Paquete App (+" + ChileanCurrency.Format(PhoneShopPricing.ParcelFlatFee) + ")", allCardText);

            Transform qtyRow = selectedCard.Find("QtyRow");
            Assert.IsNotNull(qtyRow, "Debe existir QtyRow.");
            Assert.IsNotNull(qtyRow.Find("PillBtn_-"));
            Assert.IsNotNull(qtyRow.Find("PillBtn_1 un."));
            Assert.IsNotNull(qtyRow.Find("PillBtn_5 un."));
            Assert.IsNotNull(qtyRow.Find("PillBtn_10 un."));
            Assert.IsNotNull(qtyRow.Find("PillBtn_+"));
            Assert.IsNotNull(qtyRow.Find("PillBtn_Quitar"));

            Button btn5 = qtyRow.Find("PillBtn_5 un.").GetComponent<Button>();
            btn5.onClick.Invoke();
            Assert.AreEqual(5, GetField<int>(phoneUI, "quantity"));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button btnPlus = content.Find("SelectedProductCard/QtyRow/PillBtn_+").GetComponent<Button>();
            btnPlus.onClick.Invoke();
            Assert.AreEqual(6, GetField<int>(phoneUI, "quantity"));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button btnMinus = content.Find("SelectedProductCard/QtyRow/PillBtn_-").GetComponent<Button>();
            btnMinus.onClick.Invoke();
            Assert.AreEqual(5, GetField<int>(phoneUI, "quantity"));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button btn10 = content.Find("SelectedProductCard/QtyRow/PillBtn_10 un.").GetComponent<Button>();
            btn10.onClick.Invoke();
            Assert.AreEqual(10, GetField<int>(phoneUI, "quantity"));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button btn1 = content.Find("SelectedProductCard/QtyRow/PillBtn_1 un.").GetComponent<Button>();
            btn1.onClick.Invoke();
            Assert.AreEqual(1, GetField<int>(phoneUI, "quantity"));

            // El boton - en cantidad 1 nunca permite 0 ni negativos
            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button btnMinusAtOne = content.Find("SelectedProductCard/QtyRow/PillBtn_-").GetComponent<Button>();
            btnMinusAtOne.onClick.Invoke();
            Assert.AreEqual(1, GetField<int>(phoneUI, "quantity"));

            // No permite comprar sin dinero suficiente
            SetCoins(500);
            Assert.IsFalse(shopService.TryOrder(flour, 1, PhoneDeliveryMode.Directo, out _));
            Assert.AreEqual(500, economyManager.Coins);
            Assert.AreEqual(7, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(0, saveManager.CurrentSave.phoneShopOrders.Count);
        }

        [Test]
        public void EntregaDirectoVsPaquete_CompraInmediataYCobroExacto()
        {
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(1000, 2, PhoneDeliveryMode.Directo, out int directTotal));
            Assert.AreEqual(2500, directTotal);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(1000, 2, PhoneDeliveryMode.Paquete, out int parcelTotal));
            Assert.AreEqual(3500, parcelTotal);

            // Compra inmediata Directo: cobra $2.500 y entrega al instante
            Assert.IsTrue(shopService.TryOrder(flour, 2, PhoneDeliveryMode.Directo, out string msgDirect), msgDirect);
            Assert.AreEqual(7500, economyManager.Coins);
            Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));

            // Compra inmediata Paquete: cobra $1.900 ($400 + $1.500), no entra al inventario hasta retirar
            Assert.IsTrue(shopService.TryOrder(salt, 1, PhoneDeliveryMode.Paquete, out string msgParcel), msgParcel);
            Assert.AreEqual(5600, economyManager.Coins);
            Assert.AreEqual(0, inventoryManager.GetItemCount(salt.ingredientID));
            Assert.AreEqual(1, saveManager.CurrentSave.phoneShopOrders.Count(o => o.status == PhoneOrderStatus.EnCamino));

            // Al cumplirse el tiempo UTC se vuelve retirable y TryClaim entrega al inventario
            PhoneShopOrder parcelOrder = saveManager.CurrentSave.phoneShopOrders.Find(o => o.itemID == salt.ingredientID);
            Assert.IsNotNull(parcelOrder);
            parcelOrder.availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            Assert.IsTrue(shopService.TryClaim(parcelOrder.orderID, out string claimMsg), claimMsg);
            Assert.AreEqual(1, inventoryManager.GetItemCount(salt.ingredientID));
            Assert.AreEqual(PhoneOrderStatus.Entregado, parcelOrder.status);

            // El stock llega a la despensa una sola vez: un segundo TryClaim debe rechazarse
            Assert.IsFalse(shopService.TryClaim(parcelOrder.orderID, out _));
            Assert.AreEqual(1, inventoryManager.GetItemCount(salt.ingredientID));
        }

        [Test]
        public void CarritoVariasLineas_CobroUnicoYRechazoSinDinero()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _)); // 2000
            Assert.IsTrue(PhoneCartService.Add(salt, 3, out _));  // 1200

            // En Paquete se cobra un unico envio fijo de $1.500 para todo el carrito (3200 + 1500 = 4700)
            Assert.IsTrue(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Paquete, out int parcelCartTotal, out _));
            Assert.AreEqual(4700, parcelCartTotal);

            // En Directo se cobra +25% (3200 * 1.25 = 4000)
            Assert.IsTrue(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Directo, out int directCartTotal, out _));
            Assert.AreEqual(4000, directCartTotal);

            // Rechazo sin dinero suficiente: deja monedas, carrito, ordenes e inventario intactos
            SetCoins(3999);
            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out _, out List<PhoneShopOrder> failedOrders));
            Assert.AreEqual(0, failedOrders.Count);
            Assert.AreEqual(3999, economyManager.Coins);
            Assert.AreEqual(2, PhoneCartService.Count());
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));

            // Con dinero exacto, cobra una sola vez y entrega todas las lineas
            SetCoins(4000);
            Assert.IsTrue(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string okMsg, out List<PhoneShopOrder> okOrders), okMsg);
            Assert.AreEqual(0, economyManager.Coins);
            Assert.AreEqual(2, okOrders.Count);
            Assert.AreEqual(0, PhoneCartService.Count());
            Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(3, inventoryManager.GetItemCount(salt.ingredientID));
        }

        [Test]
        public void DobleToqueUI_NoDuplicaCobroNiEntrega()
        {
            SetField(phoneUI, "purchaseLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 1, PhoneDeliveryMode.Directo);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 1, PhoneDeliveryMode.Directo);

            // Solo debe haber cobrado 1x Directo ($1.250)
            Assert.AreEqual(8750, economyManager.Coins);
            Assert.AreEqual(1, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(1, saveManager.CurrentSave.phoneShopOrders.Count);
        }

        [Test]
        public void RecargaPartida_ConservaInventarioDirectoYPaquetePendiente()
        {
            Assert.IsTrue(shopService.TryOrder(flour, 2, PhoneDeliveryMode.Directo, out _));
            Assert.IsTrue(shopService.TryOrder(tomato, 3, PhoneDeliveryMode.Paquete, out _));
            Assert.IsTrue(saveManager.SaveGame());

            // Simular recarga completa desde disco
            SetField(inventoryManager, "hydratedFromSave", false);
            GetField<Dictionary<string, int>>(inventoryManager, "inventory").Clear();
            SetField(saveManager, "currentSaveData", new SaveData());

            saveManager.LoadOrCreateData();
            Assert.AreEqual(2, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(0, inventoryManager.GetItemCount(tomato.ingredientID));

            PhoneShopOrder reloadedParcel = saveManager.CurrentSave.phoneShopOrders.Find(o => o.itemID == tomato.ingredientID);
            Assert.IsNotNull(reloadedParcel);
            reloadedParcel.availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            Assert.IsTrue(shopService.TryClaim(reloadedParcel.orderID, out _));
            Assert.AreEqual(3, inventoryManager.GetItemCount(tomato.ingredientID));
        }

        [Test]
        public void PreciosChilenos_IconosSinCuadrosBlancosR27_YTextosLegibles()
        {
            Assert.AreEqual("$1.500", ChileanCurrency.Format(1500));
            Assert.AreEqual("$250.000", ChileanCurrency.Format(250000));

            SetField(phoneUI, "selectedItem", flour);
            phoneUI.ShowShop();

            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform selectedIcon = content.Find("SelectedProductCard/HeaderRow/Icon");
            Assert.IsNotNull(selectedIcon);
            Image iconImage = selectedIcon.GetComponent<Image>();
            Assert.IsNotNull(iconImage);
            // flour no tiene sprite asignado: R27 exige Image.enabled == false para evitar cuadros blancos
            Assert.IsNull(iconImage.sprite);
            Assert.IsFalse(iconImage.enabled, "R27: un icono sin sprite debe tener Image.enabled = false.");

            Text[] allTexts = content.GetComponentsInChildren<Text>(true);
            Assert.IsTrue(allTexts.Length > 0);
            foreach (Text txt in allTexts)
            {
                Assert.GreaterOrEqual(txt.fontSize, 14, "Texto con tamano menor a 14pt: " + txt.name + " (" + txt.text + ")");
            }
        }

        [Test]
        public void AudioPlayCoin_SuenaAlComprarYNoSiFalla()
        {
            GameObject audioGo = Track(new GameObject("AudioManager_QaTienda"));
            audioGo.SetActive(false);
            AudioManager audio = audioGo.AddComponent<AudioManager>();
            SetStaticField(typeof(AudioManager), "_instance", audio);

            // Compra fallida por saldo insuficiente: no debe sonar PlayCoin
            SetCoins(100);
            SetField(phoneUI, "purchaseLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 1, PhoneDeliveryMode.Directo);
            Assert.AreEqual(-1, GetField<int>(audio, "lastCoinFrame"), "No debe sonar PlayCoin si la compra falla.");

            // Compra directa exitosa: debe sonar PlayCoin
            SetCoins(5000);
            SetField(phoneUI, "purchaseLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 1, PhoneDeliveryMode.Directo);
            Assert.AreEqual(Time.frameCount, GetField<int>(audio, "lastCoinFrame"), "Debe sonar PlayCoin al comprar en tienda.");

            // Reiniciar marca de frame y probar checkout de carrito exitoso
            SetField(audio, "lastCoinFrame", -1);
            Assert.IsTrue(PhoneCartService.Add(salt, 1, out _));
            SetField(phoneUI, "checkoutLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecuteCartCheckout");
            Assert.AreEqual(Time.frameCount, GetField<int>(audio, "lastCoinFrame"), "Debe sonar PlayCoin al comprar el carrito.");
        }

        private IngredientSO CreateIngredient(string id, string displayName, int price, IngredientCategory category, bool perishable)
        {
            IngredientSO item = Track(ScriptableObject.CreateInstance<IngredientSO>());
            item.ingredientID = id;
            item.ingredientName = displayName;
            item.buyPrice = price;
            item.category = category;
            item.isPerishable = perishable;
            item.unlockLevel = 1;
            return item;
        }

        private void SetCoins(int amount)
        {
            SetField(economyManager, "coins", amount);
            if (saveManager.CurrentSave != null) saveManager.CurrentSave.coins = amount;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void ResetSingletons()
        {
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(EconomyManager), "_instance", null);
            SetAutoPropertySingleton(typeof(InventoryManager), null);
            SetAutoPropertySingleton(typeof(PhoneShopService), null);
            SetStaticField(typeof(AudioManager), "_instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "Missing field " + fieldName);
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "Missing field " + fieldName);
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetAutoPropertySingleton(Type type, object value)
        {
            FieldInfo field = type.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, "Missing method " + methodName);
            return method.Invoke(target, args);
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
            Assert.AreEqual(realSaveExisted, File.Exists(RealSavePath), "Save real alterado.");
            if (realSaveExisted) Assert.AreEqual(realSaveBytes, File.ReadAllBytes(RealSavePath));
            Assert.AreEqual(realBackupExisted, File.Exists(RealBackupPath), "Backup real alterado.");
            if (realBackupExisted) Assert.AreEqual(realBackupBytes, File.ReadAllBytes(RealBackupPath));
        }
    }
}
#endif
