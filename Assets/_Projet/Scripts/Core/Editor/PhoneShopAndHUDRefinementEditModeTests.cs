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
            // Setup mock HUD hierarchy. El HUD real es un RectTransform dentro
            // de un Canvas; sin RectTransform la presentación responsive no
            // puede configurarse y las comprobaciones de layout se omitían.
            var hudGo = new GameObject("TestHUD", typeof(RectTransform));
            hudGo.transform.SetParent(testRoot.transform, false);
            hudGo.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
            var testCanvas = hudGo.AddComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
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

            // 1. Verify HUDController.Start deactivates market and quest buttons
            var startMethod = typeof(HUDController).GetMethod("Start",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(startMethod, "HUDController.Start not found");
            startMethod.Invoke(hud, null);
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in HUDController.Start().");
            Assert.IsFalse(questBtn.gameObject.activeSelf, "Quest button must be deactivated in HUDController.Start().");

            // 2. Verify RestaurantHUDPresentation.Configure preserves deactivation
            presentation.Configure(hud, null);
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must remain deactivated in RestaurantHUDPresentation.");
            Assert.IsTrue(buildBtn.gameObject.activeSelf, "Build button must be active.");
            Assert.IsTrue(invBtn.gameObject.activeSelf, "Inventory button must be active.");
            Assert.IsFalse(questBtn.gameObject.activeSelf, "Quest button must be deactivated in RestaurantHUDPresentation.");

            // 3. Exercise the real responsive layout path. Antes este bloque
            // buscaba métodos inexistentes y se saltaba en silencio.
            Assert.IsTrue(presentation.IsConfigured, "La presentación HUD debe configurarse con un RectTransform y Canvas válidos.");
            var layoutMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyLayoutForSize",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(layoutMethod, "ApplyLayoutForSize debe existir para validar el layout responsive.");

            var actionDock = hudGo.transform.Find("RestaurantActionDock") as RectTransform;
            Assert.IsNotNull(actionDock, "La presentación debe crear el dock de acciones.");

            // Móvil vertical: una sola fila compacta CONSTRUIR -> INVENTARIO (sin TIENDA ni MISIONES).
            layoutMethod.Invoke(presentation, new object[] { 1080f, 1920f });
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in stacked mobile layout.");
            Assert.IsTrue(buildBtn.gameObject.activeSelf, "Build button must remain active in mobile layout.");
            Assert.IsTrue(invBtn.gameObject.activeSelf, "Inventory button must remain active in mobile layout.");
            Assert.IsFalse(questBtn.gameObject.activeSelf, "Quest button must remain deactivated in mobile layout.");
            Assert.AreSame(actionDock, buildBtn.transform.parent, "Build button must live in the action dock.");
            Assert.AreSame(actionDock, invBtn.transform.parent, "Inventory button must live in the action dock.");
            Assert.AreNotSame(actionDock, questBtn.transform.parent, "Quest button must not live in the action dock.");

            float buildX = ((RectTransform)buildBtn.transform).anchoredPosition.x;
            float inventoryX = ((RectTransform)invBtn.transform).anchoredPosition.x;
            Assert.Less(buildX, inventoryX, "CONSTRUIR debe quedar antes de INVENTARIO.");

            Canvas canvas = hudGo.GetComponent<Canvas>();
            float dockRight = actionDock.anchoredPosition.x + actionDock.rect.width * canvas.scaleFactor;
            Assert.LessOrEqual(dockRight, 1080f - 240f,
                "La fila de acciones debe terminar antes de la pestaña del teléfono.");

            var tracker = hudGo.GetComponentInChildren<QuestHUDTrackerUI>(true);
            Assert.IsNotNull(tracker, "El HUD debe instalar el widget de misión.");
            Assert.AreEqual(Vector2.zero, ((RectTransform)tracker.transform).anchorMin,
                "El widget de misión debe cubrir el HUD, no quedar centrado.");
            Assert.AreEqual(148f, -tracker.trackerCard.anchoredPosition.y, 0.01f,
                "El widget de misión debe quedar debajo de la barra superior móvil.");

            var notes = hudGo.GetComponentInChildren<TableOrderNotesUI>(true);
            Assert.IsNotNull(notes, "El HUD debe instalar el widget de comandas.");
            Assert.AreEqual(148f + QuestHUDTrackerUI.CardHeight + 8f, -notes.rootRect.anchoredPosition.y, 0.01f,
                "El widget de comandas debe apilarse debajo de la tarjeta de misión, no encima de ella.");

            // Pantalla angosta: el dock debe encogerse y seguir libre de la pestaña.
            layoutMethod.Invoke(presentation, new object[] { 480f, 800f });
            dockRight = actionDock.anchoredPosition.x + actionDock.rect.width * canvas.scaleFactor;
            Assert.LessOrEqual(dockRight, 480f - 240f,
                "En pantallas angostas el dock no debe invadir la pestaña del teléfono.");
            Assert.Greater(actionDock.rect.width, 0f, "El dock debe conservar un ancho útil.");

            // Escritorio: acciones verticales a la derecha, sin botón TIENDA ni MISIONES.
            layoutMethod.Invoke(presentation, new object[] { 1920f, 1080f });
            Assert.IsFalse(marketBtn.gameObject.activeSelf, "Market button must be deactivated in desktop layout.");
            Assert.IsFalse(questBtn.gameObject.activeSelf, "Quest button must remain deactivated in desktop layout.");
            float buildY = ((RectTransform)buildBtn.transform).anchoredPosition.y;
            float inventoryY = ((RectTransform)invBtn.transform).anchoredPosition.y;
            Assert.Greater(buildY, inventoryY, "En escritorio CONSTRUIR debe quedar arriba de INVENTARIO.");
            Assert.LessOrEqual(actionDock.anchoredPosition.x + actionDock.rect.width * canvas.scaleFactor, 1920f - 12f,
                "El dock de escritorio debe quedar dentro del margen derecho.");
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

        [TestCase(0, 3, 3)]
        [TestCase(2, 3, 5)]
        public void PhoneShopStock_CountsBaseAndFrozenDeliveryOnce(int fresh, int frozen, int expected)
        {
            testRoot.AddComponent<PhoneShopService>();
            var phone = testRoot.AddComponent<PhoneUIController>();
            var potato = Resources.Load<IngredientSO>("Ingredients/ing_potato");
            var salt = Resources.Load<IngredientSO>("Ingredients/ing_sal_mar");
            Assert.IsNotNull(potato);
            Assert.IsNotNull(salt);
            var counts = new Dictionary<string, int>
            {
                ["ing_potato"] = fresh,
                ["ing_papa_congelada"] = frozen,
                ["ing_sal_mar"] = 7
            };

            Assert.AreEqual(expected, phone.GetProductStock(potato, id => counts[id], out bool cold));
            Assert.IsTrue(cold);
            Assert.AreEqual(7, phone.GetProductStock(salt, id => counts[id], out cold));
            Assert.IsFalse(cold);
        }

        [TestCase("ing_cebolla", IngredientCategory.Comprable, PhoneUIController.ShopCategory.Verduras, true)]
        [TestCase("ing_cebolla_picada", IngredientCategory.Procesado, PhoneUIController.ShopCategory.Verduras, false)]
        [TestCase("ing_salmon", IngredientCategory.Carnico, PhoneUIController.ShopCategory.Condimentos, false)]
        [TestCase("ing_salmon", IngredientCategory.Carnico, PhoneUIController.ShopCategory.Carnes, true)]
        [TestCase("ing_sal", IngredientCategory.Comprable, PhoneUIController.ShopCategory.Condimentos, true)]
        [TestCase("ing_sal_mar", IngredientCategory.Comprable, PhoneUIController.ShopCategory.Condimentos, true)]
        [TestCase("ing_salsa_tomate", IngredientCategory.Comprable, PhoneUIController.ShopCategory.Condimentos, true)]
        [TestCase("ing_pimienta", IngredientCategory.Comprable, PhoneUIController.ShopCategory.Condimentos, true)]
        public void PhoneShopCategories_MatchesIngredientId(string id, IngredientCategory category,
            PhoneUIController.ShopCategory filter, bool expected)
        {
            var item = ScriptableObject.CreateInstance<IngredientSO>();
            try
            {
                item.ingredientID = id;
                item.category = category;
                Assert.AreEqual(expected, PhoneUIController.MatchesCategory(item, filter));
            }
            finally
            {
                Object.DestroyImmediate(item);
            }
        }

        [Test]
        public void PhoneShopCategories_SemanticAccuracy()
        {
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
            Assert.IsTrue(PhoneUIController.MatchesCategory(tomato, PhoneUIController.ShopCategory.Verduras));
            Assert.IsFalse(PhoneUIController.MatchesCategory(tomato, PhoneUIController.ShopCategory.Carnes));

            // Beef
            Assert.IsTrue(PhoneUIController.MatchesCategory(beef, PhoneUIController.ShopCategory.Carnes));
            Assert.IsFalse(PhoneUIController.MatchesCategory(beef, PhoneUIController.ShopCategory.Verduras));

            // Flour
            Assert.IsTrue(PhoneUIController.MatchesCategory(flour, PhoneUIController.ShopCategory.Despensa));

            // Mayo
            Assert.IsTrue(PhoneUIController.MatchesCategory(mayo, PhoneUIController.ShopCategory.Condimentos));

            // Chopped onion
            Assert.IsTrue(PhoneUIController.MatchesCategory(choppedOnion, PhoneUIController.ShopCategory.Procesados));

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
            var item = ScriptableObject.CreateInstance<IngredientSO>();
            item.buyPrice = 10;
            int totalDirect = (int)calcMethod.Invoke(phone, new object[] { item, 2, PhoneDeliveryMode.Directo });
            Assert.AreEqual(25, totalDirect);

            // Parcel: 10 * 2 = 20 + 1500 CLP = 1520
            int totalParcel = (int)calcMethod.Invoke(phone, new object[] { item, 2, PhoneDeliveryMode.Paquete });
            Assert.AreEqual(1520, totalParcel);

            Object.DestroyImmediate(item);
        }

        [Test]
        public void V8IdentityResolver_ResolvesAccentsAndPortraitsForRealNPCs()
        {
            // Verify accent and space normalization
            Assert.AreEqual("sofia", VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId("Sofía"));
            Assert.AreEqual("diego_serena", VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId("Diego Serena"));
            Assert.AreEqual("tomas", VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId("Tomás"));
            Assert.AreEqual("elena", VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId("Elena"));
            Assert.AreEqual("lucas", VillaDelChef.Narrative.V8.V8IdentityResolver.NormalizeId("Lucas"));

            // Verify all real NPCs resolve to non-null portraits
            string[] realNpcs = { "Sofía", "Diego Serena", "Elena", "Lucas", "Bruno", "Amelia", "Marina", "Tomás" };
            foreach (string npcName in realNpcs)
            {
                Sprite portrait = VillaDelChef.Narrative.V8.V8IdentityResolver.GetPortrait(npcName);
                Assert.IsNotNull(portrait, $"Portrait for real NPC '{npcName}' must not be null.");
            }
        }

        [Test]
        public void PhoneChatAvatars_ResolveCorrectlyAndNoPlaceholderSmileys()
        {
            var phoneGo = new GameObject("PhoneUI_Test");
            phoneGo.transform.SetParent(testRoot.transform);
            var phone = phoneGo.AddComponent<PhoneUIController>();

            var getAvatarMethod = typeof(PhoneUIController).GetMethod("GetContactAvatar",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(getAvatarMethod, "GetContactAvatar method must exist.");

            string[] contacts = { "Sofía", "Diego Serena", "Elena", "Lucas", "Bruno", "Amelia", "Marina", "Tomás" };
            foreach (string contact in contacts)
            {
                Sprite avatar = (Sprite)getAvatarMethod.Invoke(phone, new object[] { contact });
                Assert.IsNotNull(avatar, $"Avatar for '{contact}' must not be null.");
                Assert.IsTrue(avatar.rect.width >= 64, $"Avatar for '{contact}' should be high quality, not 16x16 placeholder.");
            }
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
