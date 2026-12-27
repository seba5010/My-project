#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// LANZ2 (2026-12-17): lanzamiento solo restaurante, segunda pasada.
    /// Cubre el paso ComprarIngredientes del tutorial con compra por teléfono
    /// y el reparto de los fragmentos pastel_abue_02/03 dentro de
    /// 02_Restaurant mientras CityAccessConfig mantenga cerrada la ciudad.
    /// Usa el mock polimórfico R19 de SaveManager: nunca toca el guardado real.
    /// </summary>
    [Category("LANZ2")]
    public class Lanz2EditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            // El campo privado base sigue en null: SaveGame() retorna sin escribir a disco.
            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private GameObject saveGO;
        private GameObject tutorialGO;
        private GameObject discoveryRoot;
        private GameObject inventoryGO;
        private GameObject economyGO;
        private GameObject shopGO;
        private MockSaveManager save;
        private TutorialManager tutorial;
        private InventoryManager inventory;
        private PhoneShopService shop;
        private CityAccessConfig config;
        private ExpansionManager previousExpansionManager;
        private TutorialManager previousTutorialManager;
        private bool previousInMemoryFirstSession;

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("Lanz2_Test_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 1, gameDay = 1, currentDay = 1 };
            save.CurrentSave.NormalizeCollections();
            SetStaticField(typeof(SaveManager), "_instance", save);

            // El huerto se evalúa contra el guardado del mock, no contra un manager de escena.
            previousExpansionManager = ExpansionManager.Instance;
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", null);

            previousTutorialManager = TutorialManager.Instance;
            SetStaticField(typeof(TutorialManager), "_instance", null);

            config = ScriptableObject.CreateInstance<CityAccessConfig>();

            // Inventario real en memoria: la compra Directa agrega el ingrediente ANTES
            // de emitir OnPhoneShopPurchased (PhoneShopService.ExecuteOrder).
            inventoryGO = new GameObject("Lanz2_Test_Inventory");
            inventoryGO.SetActive(false);
            inventory = inventoryGO.AddComponent<InventoryManager>();
            SetStaticPropertyOrField(typeof(InventoryManager), "Instance", inventory);

            // La tienda del teléfono exige EconomyManager para poder reclamar un paquete.
            economyGO = new GameObject("Lanz2_Test_Economy");
            economyGO.SetActive(false);
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", economyGO.AddComponent<EconomyManager>());

            shopGO = new GameObject("Lanz2_Test_PhoneShop");
            shopGO.SetActive(false);
            shop = shopGO.AddComponent<PhoneShopService>();
            SetStaticPropertyOrField(typeof(PhoneShopService), "Instance", shop);

            previousInMemoryFirstSession = UnityEditor.SessionState.GetBool("VDC.FirstSession.Memory", false);
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();

            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }

            if (tutorial != null)
            {
                InvokePrivate(tutorial, "OnDestroy");
                tutorial = null;
            }
            DestroyImmediateSafe(ref tutorialGO);
            SetStaticField(typeof(TutorialManager), "_instance", previousTutorialManager);
            previousTutorialManager = null;

            DestroyImmediateSafe(ref discoveryRoot);

            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", previousExpansionManager);
            previousExpansionManager = null;

            DestroyImmediateSafe(ref shopGO);
            DestroyImmediateSafe(ref economyGO);
            DestroyImmediateSafe(ref inventoryGO);
            SetStaticPropertyOrField(typeof(PhoneShopService), "Instance", null);
            SetStaticPropertyOrField(typeof(EconomyManager), "Instance", null);
            SetStaticPropertyOrField(typeof(InventoryManager), "Instance", null);
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", previousInMemoryFirstSession);

            SetStaticField(typeof(SaveManager), "_instance", null);
            DestroyImmediateSafe(ref saveGO);

            save = null;
        }

        // ------------------------------------------------------------------
        // 1. Paso ComprarIngredientes del tutorial: compra por teléfono
        // ------------------------------------------------------------------

        private TutorialManager StartShoppingTutorial()
        {
            save.CurrentSave.unlockedExpansions.Clear();
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", true);
            SetInstanceField(save, "currentSaveData", save.CurrentSave);
            return CreateTutorialAtComprarIngredientesStep();
        }

        [TestCase("ing_tomate", "ing_tomate", false)]
        [TestCase("ing_tomate", "ing_tomate", true)]
        [TestCase("ing_lettuce", "ing_lettuce", false)]
        public void TutorialComprarIngredientes_DirectOrderUsesDeliveredId(string requested, string delivered, bool cart)
        {
            var manager = StartShoppingTutorial();
            var item = Resources.Load<IngredientSO>("Ingredients/" + requested);
            Assert.IsNotNull(item);
            string purchased = null;
            void RecordPurchase(string id, int count) => purchased = id;
            GameEvents.OnPhoneShopPurchased += RecordPurchase;
            try
            {
                if (cart)
                {
                    Assert.IsTrue(PhoneCartService.Add(item, 1, out string added), added);
                    Assert.IsTrue(shop.TryCheckoutCart(PhoneDeliveryMode.Directo, out string result, out _), result);
                }
                else
                {
                    Assert.IsTrue(shop.TryOrder(item, 1, PhoneDeliveryMode.Directo, out string result), result);
                }
                Assert.AreEqual(requested, purchased, "El recibo sigue identificando el producto solicitado.");
                Assert.AreEqual(1, inventory.GetItemCount(delivered));
                if (requested != delivered) Assert.Zero(inventory.GetItemCount(requested));
                Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, manager.currentStep);
                Assert.AreEqual((int)TutorialStep.ExplainQuestsAndFinish, save.CurrentSave.tutorialStep);
            }
            finally { GameEvents.OnPhoneShopPurchased -= RecordPurchase; }
        }

        [Test]
        public void TutorialComprarIngredientes_RequiresStockOfDeliveredVariant()
        {
            var manager = CreateTutorialAtComprarIngredientesStep();
            inventory.AddItem("ing_tomate", 1);
            GameEvents.TriggerPhoneShopDelivered("ing_tomate_congelado", 1);
            Assert.AreEqual(TutorialStep.ComprarIngredientes, manager.currentStep);
        }

        [Test]
        public void TutorialComprarIngredientes_FailedSaveDoesNotAnnounceDelivery()
        {
            // El mock expone el catálogo y los datos, pero SaveGame no tiene datos base para guardar.
            var manager = CreateTutorialAtComprarIngredientesStep();
            var item = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            int deliveries = 0;
            void CountDelivery(string id, int amount) => deliveries++;
            GameEvents.OnPhoneShopDelivered += CountDelivery;
            try
            {
                Assert.IsFalse(shop.TryOrder(item, 1, PhoneDeliveryMode.Directo, out string message));
                StringAssert.Contains("guardado", message);
                Assert.Zero(deliveries);
                Assert.Zero(inventory.GetItemCount("ing_tomate_congelado"));
                Assert.AreEqual(TutorialStep.ComprarIngredientes, manager.currentStep);
            }
            finally { GameEvents.OnPhoneShopDelivered -= CountDelivery; }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TutorialComprarIngredientes_PackagePurchase_AdvancesOnlyWhenParcelClaimed(bool cart)
        {
            var manager = StartShoppingTutorial();
            var item = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            // Ni stock fresco ni congelado deben hacer pasar un pedido en camino por una entrega.
            inventory.AddItem("ing_tomate", 1);
            inventory.AddItem("ing_tomate_congelado", 1);
            if (cart)
            {
                Assert.IsTrue(PhoneCartService.Add(item, 1, out string added), added);
                Assert.IsTrue(shop.TryCheckoutCart(PhoneDeliveryMode.Paquete, out string result, out _), result);
            }
            else
            {
                Assert.IsTrue(shop.TryOrder(item, 1, PhoneDeliveryMode.Paquete, out string result), result);
            }

            var order = save.CurrentSave.phoneShopOrders[0];
            Assert.AreEqual(PhoneOrderStatus.EnCamino, order.status);
            Assert.AreEqual(TutorialStep.ComprarIngredientes, manager.currentStep);
            order.availableAtUtc = 0;
            Assert.IsTrue(shop.TryClaim(order.orderID, out string message), message);
            Assert.AreEqual(2, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, manager.currentStep);
        }

        [TestCase("ing_cebolla_congelada", "ing_cebolla")]
        [TestCase("ing_tomate_congelado", "ing_tomate")]
        [TestCase("ing_papa_congelada", "ing_potato")]
        public void Delivery_QuestUsesBaseIdWhileTutorialUsesInventoryId(string delivered, string expected)
        {
            var manager = StartShoppingTutorial();
            save.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "frozen", itemID = delivered, quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete, status = PhoneOrderStatus.ListoParaRetirar
            });
            string questId = null;
            void Record(QuestType type, string id, int count)
            {
                if (type == QuestType.CollectIngredients) questId = id;
            }
            GameEvents.OnQuestProgressMade += Record;
            try
            {
                Assert.IsTrue(shop.TryClaim("frozen", out string message), message);
                Assert.AreEqual(expected, questId);
                Assert.AreEqual(1, inventory.GetItemCount(delivered));
                Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, manager.currentStep);
            }
            finally { GameEvents.OnQuestProgressMade -= Record; }
        }

        [Test]
        public void TutorialComprarIngredientes_AdvancesByPhonePurchase_EvenWhenCropsUnlocked()
        {
            save.CurrentSave.unlockedExpansions.Clear();
            save.CurrentSave.unlockedExpansions.Add("exp_crops");
            TutorialManager tutorialManager = CreateTutorialAtComprarIngredientesStep();

            inventory.AddItem("ing_tomate", 1);
            GameEvents.TriggerPhoneShopDelivered("ing_tomate", 1);
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tutorialManager.currentStep,
                "El tutorial de 10 pasos completa ComprarIngredientes por teléfono sin depender del huerto.");
        }

        [Test]
        public void TutorialComprarIngredientes_PurePredicate_MatchesActiveAndStep()
        {
            Assert.IsTrue(TutorialManager.ShouldAdvanceAfterPhonePurchase(
                TutorialStep.ComprarIngredientes, active: true));
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPhonePurchase(
                TutorialStep.CookFirstDish, active: true));
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPhonePurchase(
                TutorialStep.ExplainQuestsAndFinish, active: true));
            Assert.IsFalse(TutorialManager.ShouldAdvanceAfterPhonePurchase(
                TutorialStep.ComprarIngredientes, active: false));
        }

        [Test]
        public void TutorialComprarIngredientes_Message_GuidesToPhoneAndDirecto()
        {
            TutorialManager manager = CreateTutorialAtComprarIngredientesStep();
            var prevPhone = VillaDelChef.UI.PhoneUIController.Instance;
            var phoneGO = new GameObject("Lanz2_Test_Phone");
            var phone = phoneGO.AddComponent<VillaDelChef.UI.PhoneUIController>();
            SetStaticField(typeof(VillaDelChef.UI.PhoneUIController), "active", phone);
            try
            {
                SetInstanceField(phone, "opened", false);
                string closedMsg = manager.GetMessageForStep(TutorialStep.ComprarIngredientes);
                StringAssert.Contains("teléfono", closedMsg.ToLowerInvariant());

                SetInstanceField(phone, "opened", true);
                SetInstanceField(phone, "currentView", VillaDelChef.UI.PhoneUIController.View.Tienda);
                string shopMsg = manager.GetMessageForStep(TutorialStep.ComprarIngredientes);
                StringAssert.Contains("Directo", shopMsg);
                StringAssert.Contains("al instante", shopMsg);
            }
            finally
            {
                SetStaticField(typeof(VillaDelChef.UI.PhoneUIController), "active", prevPhone);
                Object.DestroyImmediate(phoneGO);
            }
        }

        // ------------------------------------------------------------------
        // 2. Fragmentos del pastel de choclo dentro del restaurante
        // ------------------------------------------------------------------

        [Test]
        public void PastelFragments_AreInstalledInRestaurant_WhenCityLocked()
        {
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);
            Assert.IsFalse(CityAccessConfig.IsCityAccessAllowed(out _));

            List<RecipeDiscoveryWorldBootstrap.SpotSpec> specs =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: false);

            foreach (RecipeDiscoveryWorldBootstrap.SpotSpec spec in specs)
            {
                if (spec.fragmentID != "pastel_abue_02" && spec.fragmentID != "pastel_abue_03") continue;
                Assert.Greater(spec.position.y, -5f, "El fragmento no puede caer en la cocina 16x6 (R15).");
                Assert.Less(spec.position.y, 3f, "El fragmento debe quedar dentro del comedor.");
                Assert.That(spec.position.x, Is.InRange(-8f, 7f), "El fragmento debe quedar dentro del comedor.");
            }

            var existing = new HashSet<string> { "pastel_abue_01" };
            discoveryRoot = new GameObject("Lanz2_Test_DiscoveryRoot");
            int created = RecipeDiscoveryWorldBootstrap.InstallMissingSpots(discoveryRoot.transform, specs, existing);

            Assert.AreEqual(2, created, "Con la ciudad cerrada deben instalarse las hojas 2 y 3 en el restaurante.");
            List<string> fragments = CollectFragmentsUnder(discoveryRoot.transform);
            CollectionAssert.Contains(fragments, "pastel_abue_02");
            CollectionAssert.Contains(fragments, "pastel_abue_03");
        }

        [Test]
        public void PastelFragments_StayInCity_WhenCityOpen()
        {
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);
            Assert.IsTrue(CityAccessConfig.IsCityAccessAllowed(out _));

            List<RecipeDiscoveryWorldBootstrap.SpotSpec> restaurantSpecs =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: true);
            var existing = new HashSet<string> { "pastel_abue_01" };
            discoveryRoot = new GameObject("Lanz2_Test_DiscoveryRoot");
            int created = RecipeDiscoveryWorldBootstrap.InstallMissingSpots(discoveryRoot.transform, restaurantSpecs, existing);

            Assert.AreEqual(0, created, "Con la ciudad abierta no se agregan fragmentos nuevos al restaurante.");
            List<string> restaurantFragments = CollectFragmentsUnder(discoveryRoot.transform);
            CollectionAssert.DoesNotContain(restaurantFragments, "pastel_abue_02");
            CollectionAssert.DoesNotContain(restaurantFragments, "pastel_abue_03");

            var cityFragments = new List<string>();
            foreach (RecipeDiscoveryWorldBootstrap.SpotSpec spec in
                     RecipeDiscoveryWorldBootstrap.GetSpotSpecs("05_Vicuna", cityAccessible: true))
            {
                cityFragments.Add(spec.fragmentID);
            }
            CollectionAssert.Contains(cityFragments, "pastel_abue_02");
            CollectionAssert.Contains(cityFragments, "pastel_abue_03");
        }

        [Test]
        public void PastelFragments_AreNotDuplicated_OnSecondPass()
        {
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);

            List<RecipeDiscoveryWorldBootstrap.SpotSpec> specs =
                RecipeDiscoveryWorldBootstrap.GetSpotSpecs("02_Restaurant", cityAccessible: false);
            var existing = new HashSet<string> { "pastel_abue_01" };
            discoveryRoot = new GameObject("Lanz2_Test_DiscoveryRoot");

            Assert.AreEqual(2, RecipeDiscoveryWorldBootstrap.InstallMissingSpots(discoveryRoot.transform, specs, existing));
            Assert.AreEqual(0, RecipeDiscoveryWorldBootstrap.InstallMissingSpots(discoveryRoot.transform, specs, existing),
                "Una segunda pasada no debe duplicar escondites ya presentes.");
        }

        [Test]
        public void DiscoveryContainer_InactiveNestedContainer_IsReused()
        {
            discoveryRoot = new GameObject("Lanz2_Test_DiscoveryRoot");
            var nestedParent = new GameObject("Lanz2_Test_NestedParent");
            nestedParent.transform.SetParent(discoveryRoot.transform, false);
            var container = new GameObject("RecipeDiscovery_WorldCaches");
            container.transform.SetParent(nestedParent.transform, false);
            container.SetActive(false);

            Transform resolved = RecipeDiscoveryWorldBootstrap.FindOrCreateContainer();

            Assert.AreSame(container.transform, resolved,
                "El contenedor inactivo y anidado debe reutilizarse; GameObject.Find no lo encontraba y creaba un duplicado.");
            Assert.AreSame(resolved, RecipeDiscoveryWorldBootstrap.FindOrCreateContainer(),
                "La segunda búsqueda debe devolver el mismo contenedor (idempotente).");
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private TutorialManager CreateTutorialAtComprarIngredientesStep()
        {
            tutorialGO = new GameObject("Lanz2_Test_TutorialManager");
            tutorial = tutorialGO.AddComponent<TutorialManager>();
            SetStaticField(typeof(TutorialManager), "_instance", tutorial);
            tutorial.currentStep = TutorialStep.ComprarIngredientes;
            tutorial.isTutorialActive = true;
            InvokePrivate(tutorial, "RegisterEvents");
            return tutorial;
        }

        private static List<string> CollectFragmentsUnder(Transform root)
        {
            var fragments = new List<string>();
            SecretRecipeCache[] caches = root.GetComponentsInChildren<SecretRecipeCache>(includeInactive: true);
            foreach (SecretRecipeCache cache in caches)
            {
                if (cache != null && cache.clue != null && !string.IsNullOrEmpty(cache.clue.fragmentID))
                    fragments.Add(cache.clue.fragmentID);
            }
            return fragments;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            for (System.Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (backing != null) backing.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null)
            {
                Object.DestroyImmediate(go);
                go = null;
            }
        }
    }
}
#endif
