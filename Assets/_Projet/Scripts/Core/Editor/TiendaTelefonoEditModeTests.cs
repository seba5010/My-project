#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_TIENDA_TELEFONO")]
    public sealed class TiendaTelefonoEditModeTests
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

            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_TiendaTel_" + Guid.NewGuid().ToString("N"));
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

            GameObject saveObject = Track(new GameObject("SaveManager_TiendaTel"));
            saveObject.SetActive(false);
            saveManager = saveObject.AddComponent<SaveManager>();
            SetField(saveManager, "saveFilePath", savePath);
            SetField(saveManager, "currentSaveData", data);
            SetStaticField(typeof(SaveManager), "_instance", saveManager);

            GameObject economyObject = Track(new GameObject("EconomyManager_TiendaTel"));
            economyObject.SetActive(false);
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetField(economyManager, "coins", data.coins);
            SetStaticField(typeof(EconomyManager), "_instance", economyManager);

            GameObject inventoryObject = Track(new GameObject("InventoryManager_TiendaTel"));
            inventoryObject.SetActive(false);
            inventoryManager = inventoryObject.AddComponent<InventoryManager>();
            SetAutoPropertySingleton(typeof(InventoryManager), inventoryManager);
            InvokePrivate(inventoryManager, "SubscribeToSaveManager");

            GameObject shopObject = Track(new GameObject("PhoneShopService_TiendaTel"));
            shopObject.SetActive(false);
            shopService = shopObject.AddComponent<PhoneShopService>();
            SetAutoPropertySingleton(typeof(PhoneShopService), shopService);

            flour = CreateIngredient("tt_harina", "Harina TT", 1000, IngredientCategory.Comprable, false, 1);
            salt = CreateIngredient("tt_sal", "Sal TT", 400, IngredientCategory.Aderezo, false, 1);
            tomato = CreateIngredient("tt_tomate", "Tomate TT", 600, IngredientCategory.Cultivable, false, 1);

            List<IngredientSO> catalog = GetField<List<IngredientSO>>(shopService, "catalog");
            catalog.Add(flour);
            catalog.Add(salt);
            catalog.Add(tomato);
            SetField(shopService, "catalogLoaded", true);
            SetField(shopService, "resourceIndexBuilt", true);

            HashSet<string> recipeIds = GetField<HashSet<string>>(shopService, "recipeIngredientIds");
            recipeIds.Add(flour.ingredientID);
            recipeIds.Add(salt.ingredientID);
            recipeIds.Add(tomato.ingredientID);

            GameObject phoneObject = Track(new GameObject("PhoneUI_TiendaTel"));
            phoneObject.SetActive(false);
            phoneUI = phoneObject.AddComponent<PhoneUIController>();
            SetField(phoneUI, "shop", shopService);
            phoneUI.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            try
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
            }
            finally
            {
                ResetSingletons();
                AssertRealFilesUntouched();
            }
        }

        [Test]
        public void FiltrosYIconosR27_FiltranCategoriasYDeshabilitanImagenSinSprite()
        {
            phoneUI.ShowShop();
            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform categoryRow = content.Find("CategoryRow");
            Assert.IsNotNull(categoryRow);

            Button verdurasBtn = categoryRow.Find("Pill_Verduras").GetComponent<Button>();
            verdurasBtn.onClick.Invoke();

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform grid = content.Find("ProductGrid");
            Assert.IsNotNull(grid);
            Assert.IsNotNull(grid.Find("ProdCard_" + tomato.ingredientID));
            Assert.IsNull(grid.Find("ProdCard_" + flour.ingredientID));
            Assert.IsNull(grid.Find("ProdCard_" + salt.ingredientID));

            Image tomatoIcon = grid.Find("ProdCard_" + tomato.ingredientID + "/Icon").GetComponent<Image>();
            Assert.IsNull(tomatoIcon.sprite);
            Assert.IsFalse(tomatoIcon.enabled, "R27: icono sin sprite debe tener Image.enabled = false.");

            // ApplyShopIcon con item nulo no debe lanzar excepcion y debe deshabilitar la imagen.
            MethodInfo applyIcon = typeof(PhoneUIController).GetMethod("ApplyShopIcon",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(applyIcon);
            tomatoIcon.enabled = true;
            applyIcon.Invoke(null, new object[] { tomatoIcon, null });
            Assert.IsFalse(tomatoIcon.enabled);
        }

        [Test]
        public void CantidadCeroONegativaYExceso_RechazadosEnPricingCarritoYOrden()
        {
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(1000, 0, PhoneDeliveryMode.Directo, out _));
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(1000, -3, PhoneDeliveryMode.Paquete, out _));
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(1000, PhoneShopPricing.MaxQuantity + 1, PhoneDeliveryMode.Directo, out _));

            Assert.IsFalse(PhoneCartService.Add(flour, 0, out _));
            Assert.IsFalse(PhoneCartService.Add(flour, -2, out _));
            Assert.IsFalse(PhoneCartService.Add(flour, PhoneShopPricing.MaxQuantity + 1, out _));
            Assert.AreEqual(0, PhoneCartService.Count());

            Assert.IsFalse(shopService.TryOrder(flour, 0, PhoneDeliveryMode.Directo, out _));
            Assert.IsFalse(shopService.TryOrder(flour, -1, PhoneDeliveryMode.Paquete, out _));
            Assert.AreEqual(10000, economyManager.Coins);
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));

            Assert.IsTrue(PhoneCartService.Add(flour, 2, out _));
            Assert.IsTrue(PhoneCartService.SetQuantity(flour.ingredientID, 0, out _));
            Assert.AreEqual(0, PhoneCartService.Count());
        }

        [Test]
        public void TarjetaSeleccionada_RecargoCoincideConCobroYActualizaStockTrasComprar()
        {
            SetField(phoneUI, "selectedItem", flour);
            SetField(phoneUI, "quantity", 5);
            SetField(phoneUI, "currentDeliveryMode", PhoneDeliveryMode.Directo);
            phoneUI.ShowShop();

            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform selectedCard = content.Find("SelectedProductCard");
            Assert.IsNotNull(selectedCard);
            string cardText = string.Join(" | ", selectedCard.GetComponentsInChildren<Text>(true).Select(t => t.text));

            // 5 * 1000 = 5000 + 25% = 6250
            StringAssert.Contains(ChileanCurrency.Format(6250), cardText);
            StringAssert.Contains("Sin stock en despensa", cardText);

            SetField(phoneUI, "purchaseLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 5, PhoneDeliveryMode.Directo);

            Assert.AreEqual(10000 - 6250, economyManager.Coins);
            Assert.AreEqual(5, inventoryManager.GetItemCount(flour.ingredientID));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            selectedCard = content.Find("SelectedProductCard");
            string updatedText = string.Join(" | ", selectedCard.GetComponentsInChildren<Text>(true).Select(t => t.text));
            StringAssert.Contains("Despensa: 5 un.", updatedText);
        }

        [Test]
        public void Carrito_CobroUnicoVaciaCarritoYRechazaSaldoInsuficiente()
        {
            Assert.IsTrue(PhoneCartService.Add(flour, 1, out _)); // 1000
            Assert.IsTrue(PhoneCartService.Add(salt, 2, out _));  // 800

            // En Paquete: 1800 + 1500 = 3300
            Assert.IsTrue(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Paquete, out int parcelTotal, out _));
            Assert.AreEqual(3300, parcelTotal);

            // Saldo insuficiente no cobra ni vacia carrito
            SetCoins(3299);
            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Paquete, out _, out List<PhoneShopOrder> failOrders));
            Assert.AreEqual(0, failOrders.Count);
            Assert.AreEqual(3299, economyManager.Coins);
            Assert.AreEqual(2, PhoneCartService.Count());

            // Saldo suficiente cobra una vez y vacia el carrito
            SetCoins(3300);
            Assert.IsTrue(shopService.TryCheckoutCart(PhoneDeliveryMode.Paquete, out _, out List<PhoneShopOrder> okOrders));
            Assert.AreEqual(0, economyManager.Coins);
            Assert.AreEqual(2, okOrders.Count);
            Assert.AreEqual(0, PhoneCartService.Count());
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));
            Assert.AreEqual(0, inventoryManager.GetItemCount(salt.ingredientID));
        }

        [Test]
        public void Paquete_SobreviveRecargaYEntregaUnaSolaVez()
        {
            Assert.IsTrue(shopService.TryOrder(tomato, 3, PhoneDeliveryMode.Paquete, out _));
            Assert.IsTrue(saveManager.SaveGame());

            // Simular cambio de escena / recarga de partida
            SetField(inventoryManager, "hydratedFromSave", false);
            GetField<Dictionary<string, int>>(inventoryManager, "inventory").Clear();
            SetField(saveManager, "currentSaveData", new SaveData());
            saveManager.LoadOrCreateData();

            List<PhoneShopOrder> orders = shopService.GetOrders();
            Assert.AreEqual(1, orders.Count);
            Assert.AreEqual(PhoneOrderStatus.EnCamino, orders[0].status);
            Assert.AreEqual(0, inventoryManager.GetItemCount(tomato.ingredientID));

            orders[0].availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 1;
            Assert.AreEqual(1, shopService.ReadyParcelCount());

            Assert.IsTrue(shopService.TryClaim(orders[0].orderID, out _));
            Assert.AreEqual(3, inventoryManager.GetItemCount(tomato.ingredientID));
            Assert.AreEqual(PhoneOrderStatus.Entregado, orders[0].status);
            Assert.IsFalse(shopService.TryClaim(orders[0].orderID, out _));
            Assert.AreEqual(3, inventoryManager.GetItemCount(tomato.ingredientID));
        }

        [Test]
        public void NivelEfectivo_ConsistenteEntreCatalogoVisibleYCompra()
        {
            IngredientSO highLevelItem = CreateIngredient("tt_trufa", "Trufa TT", 2000, IngredientCategory.Comprable, false, 5);
            GetField<List<IngredientSO>>(shopService, "catalog").Add(highLevelItem);
            GetField<HashSet<string>>(shopService, "recipeIngredientIds").Add(highLevelItem.ingredientID);

            saveManager.CurrentSave.level = 1;

            GameObject progGo = Track(new GameObject("ProgressionManager_TiendaTel"));
            progGo.SetActive(false);
            ProgressionManager prog = progGo.AddComponent<ProgressionManager>();
            SetField(prog, "currentLevel", 5);
            SetAutoPropertySingleton(typeof(ProgressionManager), prog);

            IReadOnlyList<IngredientSO> visible = shopService.GetVisibleCatalog();
            Assert.IsTrue(visible.Contains(highLevelItem));

            // Compra directa y carrito deben respetar el mismo nivel efectivo que el catalogo visible
            Assert.IsTrue(PhoneCartService.Add(highLevelItem, 1, out _));
            Assert.IsTrue(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Directo, out _, out string cartReason), cartReason);
            Assert.IsTrue(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string checkoutMsg, out _), checkoutMsg);
            Assert.AreEqual(1, inventoryManager.GetItemCount(highLevelItem.ingredientID));

            Assert.IsTrue(shopService.TryOrder(highLevelItem, 1, PhoneDeliveryMode.Directo, out string orderMsg), orderMsg);
            Assert.AreEqual(2, inventoryManager.GetItemCount(highLevelItem.ingredientID));
        }

        [Test]
        public void NivelMayorBloqueado_RechazadoEnCompraDirectaYCarrito()
        {
            IngredientSO lockedItem = CreateIngredient("tt_caviar", "Caviar TT", 5000, IngredientCategory.Carnico, false, 10);
            GetField<List<IngredientSO>>(shopService, "catalog").Add(lockedItem);
            GetField<HashSet<string>>(shopService, "recipeIngredientIds").Add(lockedItem.ingredientID);
            saveManager.CurrentSave.level = 1;

            IReadOnlyList<IngredientSO> visible = shopService.GetVisibleCatalog();
            Assert.IsFalse(visible.Contains(lockedItem), "Producto bloqueado sin stock no debe mostrarse en catalogo visible.");

            Assert.IsFalse(shopService.TryOrder(lockedItem, 1, PhoneDeliveryMode.Directo, out string orderMsg));
            StringAssert.Contains("nivel 10", orderMsg);
            Assert.AreEqual(10000, economyManager.Coins);

            Assert.IsTrue(PhoneCartService.Add(lockedItem, 1, out _));
            Assert.IsFalse(PhoneCartService.TryGetTotals(PhoneDeliveryMode.Directo, out _, out string cartReason));
            StringAssert.Contains("nivel 10", cartReason);
            Assert.IsFalse(shopService.TryCheckoutCart(PhoneDeliveryMode.Directo, out string checkoutMsg, out _));
            StringAssert.Contains("nivel 10", checkoutMsg);
            Assert.AreEqual(10000, economyManager.Coins);
        }

        [Test]
        public void SelectorCantidadUI_NoBajaDeUnoYNoCobraSiFaltaOro()
        {
            SetCoins(500); // Menor que 1x harina (1000 + 25% = 1250)
            SetField(phoneUI, "selectedItem", flour);
            SetField(phoneUI, "quantity", 1);
            SetField(phoneUI, "currentDeliveryMode", PhoneDeliveryMode.Directo);
            phoneUI.ShowShop();

            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform qtyRow = content.Find("SelectedProductCard/QtyRow");
            Assert.IsNotNull(qtyRow);

            Button minusBtn = qtyRow.Find("PillBtn_-").GetComponent<Button>();
            minusBtn.onClick.Invoke();
            Assert.AreEqual(1, GetField<int>(phoneUI, "quantity"), "Boton '-' no debe bajar de 1.");

            content = GetField<RectTransform>(phoneUI, "screenContent");
            qtyRow = content.Find("SelectedProductCard/QtyRow");
            Assert.IsNotNull(qtyRow);
            Button fiveBtn = qtyRow.Find("PillBtn_5 un.").GetComponent<Button>();
            fiveBtn.onClick.Invoke();
            Assert.AreEqual(5, GetField<int>(phoneUI, "quantity"));

            content = GetField<RectTransform>(phoneUI, "screenContent");
            Button addCartBtn = content.Find("SelectedProductCard/BtnRow/PillBtn_+ Al Carrito").GetComponent<Button>();
            addCartBtn.onClick.Invoke();
            Assert.AreEqual(500, economyManager.Coins, "Agregar al carrito no debe cobrar monedas.");
            Assert.AreEqual(1, PhoneCartService.Count());

            SetField(phoneUI, "purchaseLockUntil", 0f);
            InvokePrivate(phoneUI, "ExecutePurchase", flour, 5, PhoneDeliveryMode.Directo);
            Assert.AreEqual(500, economyManager.Coins, "Compra sin oro suficiente no debe cobrar.");
            Assert.AreEqual(0, inventoryManager.GetItemCount(flour.ingredientID));
        }

        [Test]
        public void TodasCategoriasR11YContratosR27_PresentesYSinProductosHuerfanos()
        {
            phoneUI.ShowShop();
            RectTransform content = GetField<RectTransform>(phoneUI, "screenContent");
            Transform categoryRow = content.Find("CategoryRow");
            Assert.IsNotNull(categoryRow);

            string[] expectedPills = { "Pill_Todos", "Pill_Verduras", "Pill_Carnes", "Pill_Despensa", "Pill_Condimentos", "Pill_Procesados" };
            foreach (string pill in expectedPills)
            {
                Assert.IsNotNull(categoryRow.Find(pill), "Falta pildora de categoria: " + pill);
            }

            // R27: RectMask2D en viewport/screenArea y ancho minimo de nombre >= 250 px
            ScrollRect scroll = GetField<ScrollRect>(phoneUI, "contentScroll");
            Assert.IsNotNull(scroll, "R27: Falta ScrollRect en PhoneUIController.");
            Assert.IsNotNull(scroll.viewport, "R27: Falta viewport en ScrollRect.");
            Assert.IsNotNull(scroll.viewport.GetComponent<RectMask2D>(), "R27: Se requiere RectMask2D en contenedor con scroll.");

            GridLayoutGroup grid = content.Find("ProductGrid").GetComponent<GridLayoutGroup>();
            Assert.GreaterOrEqual(grid.cellSize.x * 0.92f, 250f, "R27: El nombre en ProductGrid debe disponer de >= 250 px.");

            // Todos los IngredientSO comprables reales deben caer en al menos una de las 5 categorias
            PhoneUIController.ShopCategory[] specificCats =
            {
                PhoneUIController.ShopCategory.Verduras,
                PhoneUIController.ShopCategory.Carnes,
                PhoneUIController.ShopCategory.Despensa,
                PhoneUIController.ShopCategory.Condimentos,
                PhoneUIController.ShopCategory.Procesados
            };
            foreach (IngredientSO realItem in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if (realItem == null || !realItem.IsPurchasable) continue;
                bool anyMatch = specificCats.Any(c => PhoneUIController.MatchesCategory(realItem, c));
                Assert.IsTrue(anyMatch, "Ingrediente comprable sin categoria en tienda: " + realItem.ingredientID);
            }
        }

        private IngredientSO CreateIngredient(string id, string displayName, int price, IngredientCategory category, bool perishable, int unlockLevel)
        {
            IngredientSO item = Track(ScriptableObject.CreateInstance<IngredientSO>());
            item.ingredientID = id;
            item.ingredientName = displayName;
            item.buyPrice = price;
            item.category = category;
            item.isPerishable = perishable;
            item.unlockLevel = unlockLevel;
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
            DestroyExistingSingleton(SaveManager.ExistingInstance);
            DestroyExistingSingleton(EconomyManager.Instance);
            DestroyExistingSingleton(InventoryManager.Instance);
            DestroyExistingSingleton(PhoneShopService.Instance);
            DestroyExistingSingleton(ProgressionManager.Instance);
            DestroyExistingSingleton(AudioManager.ExistingInstance);
            DestroyExistingSingleton(GetStaticField<PhoneUIController>(typeof(PhoneUIController), "active"));

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(EconomyManager), "_instance", null);
            SetAutoPropertySingleton(typeof(InventoryManager), null);
            SetAutoPropertySingleton(typeof(PhoneShopService), null);
            SetAutoPropertySingleton(typeof(ProgressionManager), null);
            SetStaticField(typeof(AudioManager), "_instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
        }

        private static void DestroyExistingSingleton(Component instance)
        {
            if (instance != null && instance.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(instance.gameObject);
            }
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

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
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
