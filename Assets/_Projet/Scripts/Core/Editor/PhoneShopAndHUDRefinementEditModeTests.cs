#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class PhoneShopAndHUDRefinementEditModeTests
    {
        private GameObject testRoot;

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("PhoneShopAndHUDRefinement_TestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null)
            {
                Object.DestroyImmediate(testRoot);
            }
        }

        [Test]
        public void MarketButtonIsDeactivatedAndExcludedFromHUD()
        {
            // Setup mock HUD hierarchy
            var hudGo = new GameObject("TestHUD");
            hudGo.transform.SetParent(testRoot.transform);
            hudGo.AddComponent<Canvas>();
            var hud = hudGo.AddComponent<HUDController>();
            var presentation = hudGo.AddComponent<RestaurantHUDPresentation>();

            var dockGo = new GameObject("ActionDock");
            dockGo.transform.SetParent(hudGo.transform);
            var dockRt = dockGo.AddComponent<RectTransform>();

            var buildBtn = CreateTestButton("BuildBtn", dockGo.transform);
            var invBtn = CreateTestButton("InvBtn", dockGo.transform);
            var questBtn = CreateTestButton("QuestBtn", dockGo.transform);
            var marketBtn = CreateTestButton("MarketBtn", dockGo.transform);

            hud.buildModeButton = buildBtn;
            hud.inventoryButton = invBtn;
            hud.questButton = questBtn;
            hud.marketButton = marketBtn;

            // 1. Verify HUDController.Start deactivates market button
            var startMethod = typeof(HUDController).GetMethod("Start",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            startMethod?.Invoke(hud, null);
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in HUDController.Start().");

            // 2. Verify RestaurantHUDPresentation.Configure preserves deactivation
            presentation.Configure(hud, null);
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must remain deactivated in RestaurantHUDPresentation.");
            Assert.IsTrue(buildBtn.gameObject.activeSelf, "Build button must be active.");
            Assert.IsTrue(invBtn.gameObject.activeSelf, "Inventory button must be active.");
            Assert.IsTrue(questBtn.gameObject.activeSelf, "Quest button must be active.");

            // 3. Verify desktop and mobile layout reflection calls
            var desktopMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyDesktopLayout",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (desktopMethod != null)
            {
                desktopMethod.Invoke(presentation, new object[] { 1920f, 1080f, new Rect(0, 0, 1920, 1080) });
                Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in desktop layout.");
            }

            var mobileMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyStackedMobileLayout",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (mobileMethod != null)
            {
                mobileMethod.Invoke(presentation, new object[] { 1080f, 1920f, new Rect(0, 0, 1080, 1920) });
                Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in stacked mobile layout.");
            }
        }

        [Test]
        public void PhoneShopCategories_AllReturnProducts()
        {
            var phoneGo = new GameObject("PhoneUI_Test");
            phoneGo.transform.SetParent(testRoot.transform);
            var phone = phoneGo.AddComponent<PhoneUIController>();

            var catalog = Resources.LoadAll<IngredientSO>("Ingredients")
                .Where(i => i != null && i.IsPurchasable && !string.IsNullOrWhiteSpace(i.ingredientID))
                .ToList();

            Assert.IsTrue(catalog.Count > 0, "Ingredient catalog in Resources must not be empty.");

            // Use reflection to invoke private FilterProducts
            var filterMethod = typeof(PhoneUIController).GetMethod("FilterProducts",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(filterMethod, "FilterProducts method must exist on PhoneUIController.");

            PhoneUIController.ShopCategory[] categoriesToTest = new[]
            {
                PhoneUIController.ShopCategory.Todos,
                PhoneUIController.ShopCategory.Verduras,
                PhoneUIController.ShopCategory.Carnes,
                PhoneUIController.ShopCategory.Despensa,
                PhoneUIController.ShopCategory.Condimentos,
                PhoneUIController.ShopCategory.Procesados
            };

            foreach (var cat in categoriesToTest)
            {
                var result = filterMethod.Invoke(phone, new object[] { catalog, cat }) as List<IngredientSO>;
                Assert.IsNotNull(result, $"FilterProducts for {cat} returned null.");
                Assert.IsTrue(result.Count > 0, $"FilterProducts for {cat} returned 0 items! Every category must have products.");
            }
        }

        [Test]
        public void PhoneShopCategories_SemanticAccuracy()
        {
            var phoneGo = new GameObject("PhoneUI_Test");
            phoneGo.transform.SetParent(testRoot.transform);
            var phone = phoneGo.AddComponent<PhoneUIController>();

            var matchesMethod = typeof(PhoneUIController).GetMethod("MatchesCategory",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(matchesMethod, "MatchesCategory method must exist on PhoneUIController.");

            // Mock ingredients of various domains
            var tomato = ScriptableObject.CreateInstance<IngredientSO>();
            tomato.ingredientID = "ing_tomate";
            tomato.ingredientName = "Tomate Fresco";
            tomato.category = IngredientCategory.Cultivable;

            var beef = ScriptableObject.CreateInstance<IngredientSO>();
            beef.ingredientID = "ing_carne_vacuno";
            beef.ingredientName = "Posta de Vacuno";
            beef.category = IngredientCategory.Carnico;
            beef.meatType = MeatType.Vacuno;

            var flour = ScriptableObject.CreateInstance<IngredientSO>();
            flour.ingredientID = "ing_flour";
            flour.ingredientName = "Harina de Trigo";
            flour.category = IngredientCategory.Comprable;

            var mayo = ScriptableObject.CreateInstance<IngredientSO>();
            mayo.ingredientID = "ing_mayonesa";
            mayo.ingredientName = "Mayonesa Casera";
            mayo.category = IngredientCategory.Aderezo;

            var choppedOnion = ScriptableObject.CreateInstance<IngredientSO>();
            choppedOnion.ingredientID = "ing_cebolla_picada";
            choppedOnion.ingredientName = "Cebolla Picada en Cubos";
            choppedOnion.category = IngredientCategory.Procesado;
            choppedOnion.preparationStage = PreparationStage.PeladoCortado;

            // Tomato
            Assert.IsTrue((bool)matchesMethod.Invoke(phone, new object[] { tomato, PhoneUIController.ShopCategory.Verduras }));
            Assert.IsFalse((bool)matchesMethod.Invoke(phone, new object[] { tomato, PhoneUIController.ShopCategory.Carnes }));

            // Beef
            Assert.IsTrue((bool)matchesMethod.Invoke(phone, new object[] { beef, PhoneUIController.ShopCategory.Carnes }));
            Assert.IsFalse((bool)matchesMethod.Invoke(phone, new object[] { beef, PhoneUIController.ShopCategory.Verduras }));

            // Flour
            Assert.IsTrue((bool)matchesMethod.Invoke(phone, new object[] { flour, PhoneUIController.ShopCategory.Despensa }));

            // Mayo
            Assert.IsTrue((bool)matchesMethod.Invoke(phone, new object[] { mayo, PhoneUIController.ShopCategory.Condimentos }));

            // Chopped onion
            Assert.IsTrue((bool)matchesMethod.Invoke(phone, new object[] { choppedOnion, PhoneUIController.ShopCategory.Procesados }));

            Object.DestroyImmediate(tomato);
            Object.DestroyImmediate(beef);
            Object.DestroyImmediate(flour);
            Object.DestroyImmediate(mayo);
            Object.DestroyImmediate(choppedOnion);
        }

        [Test]
        public void PhoneShopPricing_CalculateTotalMath()
        {
            var phoneGo = new GameObject("PhoneUI_Test");
            phoneGo.transform.SetParent(testRoot.transform);
            var phone = phoneGo.AddComponent<PhoneUIController>();

            var calcMethod = typeof(PhoneUIController).GetMethod("CalculateTotal",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(calcMethod, "CalculateTotal method must exist.");

            // Direct: 10 * 2 = 20 + 25% = 25
            int totalDirect = (int)calcMethod.Invoke(phone, new object[] { 10, 2, PhoneDeliveryMode.Directo });
            Assert.AreEqual(25, totalDirect);

            // Parcel: 10 * 2 = 20 + 5 flat = 25
            int totalParcel = (int)calcMethod.Invoke(phone, new object[] { 10, 2, PhoneDeliveryMode.Paquete });
            Assert.AreEqual(25, totalParcel);
        }

        private Button CreateTestButton(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>();
            return go.AddComponent<Button>();
        }
    }
}
#endif
