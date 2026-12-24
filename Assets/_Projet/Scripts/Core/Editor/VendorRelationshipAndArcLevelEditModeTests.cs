#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para VDC-L2-04 y VDC-L3-04 (comerciantes):
    /// - L2-04: VendorUI muestra "Disponible en nivel N" cuando CanAcceptArcQuest bloquea por nivel
    /// - L3-04: descuento 5% por nivel de relación con tope 20% aplicado en precios y compra
    /// - L3-04: línea visible "Relación: nivel X - descuento Y%" en VendorUI
    /// - L3-04: mensaje de esquina al cerrar el arco si define receta o ingrediente exclusivo
    /// </summary>
    [Category("VDC_L2_L3_VENDOR")]
    public class VendorRelationshipAndArcLevelEditModeTests
    {
        /// <summary>
        /// Mock de SaveManager en memoria siguiendo la regla R19 de AGENTS.md.
        /// Nunca escribe ni lee el archivo real villadelchef_save.json.
        /// </summary>
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public int MarkDirtyCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                MarkDirtyCallCount++;
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private QuestManager questManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            var saveGo = TrackObject(new GameObject("VDC_VendorTest_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave(level: 1, coins: 1000);
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            var progGo = TrackObject(new GameObject("VDC_VendorTest_ProgressionManager"));
            progressionManager = progGo.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);
            SetPlayerLevel(1);

            var econGo = TrackObject(new GameObject("VDC_VendorTest_EconomyManager"));
            economyManager = econGo.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", economyManager);
            SetPrivateField(economyManager, "coins", 1000);

            var invGo = TrackObject(new GameObject("VDC_VendorTest_InventoryManager"));
            inventoryManager = invGo.AddComponent<InventoryManager>();
            // L4-12: InventoryManager expone el singleton como auto-propiedad "Instance" (no tiene
            // campo "_instance"); con el nombre anterior la instancia nunca se registraba, Instance
            // quedaba null en EditMode (Awake no corre) y la compra se cancelaba.
            SetSingleton(typeof(InventoryManager), "Instance", inventoryManager);

            var questGo = TrackObject(new GameObject("VDC_VendorTest_QuestManager"));
            questManager = questGo.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();
            questManager.merchantRelationships = new Dictionary<string, int>();
        }

        [TearDown]
        public void TearDown()
        {
            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

            SetSingleton(typeof(VendorUI), "_instance", null);
            SetSingleton(typeof(HUDController), "Instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(InventoryManager), "Instance", null);
            SetSingleton(typeof(ProgressionManager), "Instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();

            mockSaveManager = null;
            progressionManager = null;
            economyManager = null;
            inventoryManager = null;
        }

        // ============================================================
        // L3-04: Descuento 5% por nivel de relación con tope 20%
        // ============================================================

        [Test]
        public void RelationshipDiscount_ScalesFivePercentPerLevel_AndCapsAtTwentyPercent()
        {
            Assert.AreEqual(0, VendorController.CalculateRelationshipDiscountPercent(-2));
            Assert.AreEqual(0, VendorController.CalculateRelationshipDiscountPercent(0));
            Assert.AreEqual(5, VendorController.CalculateRelationshipDiscountPercent(1));
            Assert.AreEqual(10, VendorController.CalculateRelationshipDiscountPercent(2));
            Assert.AreEqual(15, VendorController.CalculateRelationshipDiscountPercent(3));
            Assert.AreEqual(20, VendorController.CalculateRelationshipDiscountPercent(4));
            Assert.AreEqual(20, VendorController.CalculateRelationshipDiscountPercent(5));
            Assert.AreEqual(20, VendorController.CalculateRelationshipDiscountPercent(10));

            Assert.AreEqual(100, VendorController.ApplyRelationshipDiscount(100, 0));
            Assert.AreEqual(95, VendorController.ApplyRelationshipDiscount(100, 1));
            Assert.AreEqual(90, VendorController.ApplyRelationshipDiscount(100, 2));
            Assert.AreEqual(85, VendorController.ApplyRelationshipDiscount(100, 3));
            Assert.AreEqual(80, VendorController.ApplyRelationshipDiscount(100, 4));
            Assert.AreEqual(80, VendorController.ApplyRelationshipDiscount(100, 8));
        }

        [Test]
        public void VendorController_TryPurchaseItem_AppliesRelationshipDiscountAndCap()
        {
            var vendorSO = TrackAsset(ScriptableObject.CreateInstance<VendorSO>());
            vendorSO.vendorID = "vendor_elena";
            vendorSO.vendorTitle = "Verdulería de Elena";
            vendorSO.restockIntervalSeconds = 180;
            var item = new VendorItemEntry
            {
                itemID = "ing_tomate_test_l304",
                displayName = "Tomate Fresco",
                buyPrice = 100,
                maxStock = 10,
                isInventoryItem = true
            };
            vendorSO.catalog = new List<VendorItemEntry> { item };

            var vendorGo = TrackObject(new GameObject("TestVendor_Elena"));
            var vendor = vendorGo.AddComponent<VendorController>();
            vendor.vendorData = vendorSO;
            vendor.InitializeStockIfNeeded();

            // Nivel 0 -> 0% descuento -> paga 100 (1000 -> 900)
            Assert.AreEqual(100, vendor.GetEffectiveUnitPrice(item));
            Assert.IsTrue(vendor.TryPurchaseItem(item, 1));
            Assert.AreEqual(900, economyManager.Coins, "Con relación 0 debe cobrar precio completo (100)");

            // Nivel 2 -> 10% descuento -> paga 90 (900 -> 810)
            questManager.AddMerchantRelationship("elena", 2);
            Assert.AreEqual(10, vendor.GetRelationshipDiscountPercent());
            Assert.AreEqual(90, vendor.GetEffectiveUnitPrice(item));
            Assert.IsTrue(vendor.TryPurchaseItem(item, 1));
            Assert.AreEqual(810, economyManager.Coins, "Con relación 2 debe cobrar 90 (10% de descuento)");

            // Nivel 6 -> tope 20% descuento -> paga 80 (810 -> 730)
            questManager.AddMerchantRelationship("elena", 4);
            Assert.AreEqual(6, questManager.GetMerchantRelationship("elena"));
            Assert.AreEqual(20, vendor.GetRelationshipDiscountPercent());
            Assert.AreEqual(80, vendor.GetEffectiveUnitPrice(item));
            Assert.IsTrue(vendor.TryPurchaseItem(item, 1));
            Assert.AreEqual(730, economyManager.Coins, "Con relación 6 debe aplicar tope de 20% y cobrar 80");
        }

        // ============================================================
        // L3-04: Línea visible en VendorUI ("Relación: nivel X - descuento Y%")
        // ============================================================

        [Test]
        public void VendorUI_ShowsRelationshipLevelAndDiscountLine_AndDiscountedPrice()
        {
            var ui = CreateTestVendorUI();
            var npc = CreateTestNPC("npc_elena", "Elena", "vendor_elena", out VendorItemEntry item);

            // Relación 0 -> nivel 0 - descuento 0%
            ui.OpenForNPC(npc);
            Assert.IsNotNull(ui.merchantBondText, "merchantBondText debe existir tras OpenForNPC");
            Assert.IsTrue(ui.merchantBondText.gameObject.activeSelf, "La línea de relación debe estar visible");
            Assert.IsTrue(ui.merchantBondText.text.Contains("Relación: nivel 0 - descuento 0%"),
                $"Texto esperado con nivel 0 y descuento 0%, recibido: {ui.merchantBondText.text}");
            Assert.AreEqual(ChileanCurrency.Format(100), FindFirstCatalogPriceText(ui));

            // Relación 3 -> nivel 3 - descuento 15%
            questManager.AddMerchantRelationship("elena", 3);
            ui.OpenForNPC(npc);
            Assert.IsTrue(ui.merchantBondText.text.Contains("Relación: nivel 3 - descuento 15%"),
                $"Texto esperado con nivel 3 y descuento 15%, recibido: {ui.merchantBondText.text}");
            Assert.AreEqual(ChileanCurrency.Format(85), FindFirstCatalogPriceText(ui));

            // Relación 6 -> nivel 6 - descuento 20% (tope)
            questManager.AddMerchantRelationship("elena", 3);
            ui.OpenForNPC(npc);
            Assert.IsTrue(ui.merchantBondText.text.Contains("Relación: nivel 6 - descuento 20%"),
                $"Texto esperado con nivel 6 y descuento 20% (tope), recibido: {ui.merchantBondText.text}");
            Assert.AreEqual(ChileanCurrency.Format(80), FindFirstCatalogPriceText(ui));
        }

        // ============================================================
        // L2-04: VendorUI muestra "Disponible en nivel N" cuando bloquea por nivel
        // ============================================================

        [Test]
        public void VendorUI_ShowsDisponibleEnNivelN_WhenArcQuestLockedByLevel()
        {
            var ui = CreateTestVendorUI();

            // Caso bruno_03 (nivel 4)
            var brunoQuest = CreateArcQuest("quest_bruno_03", "El pedido difícil", "bruno", requiredLevel: 4);
            var ameliaQuest = CreateArcQuest("quest_amelia_02", "Se acabó el ingrediente", "amelia", requiredLevel: 7);
            var marinaQuest = CreateArcQuest("quest_marina_03", "La versión del barrio", "marina", requiredLevel: 7);
            questManager.allQuests = new List<QuestSO> { brunoQuest, ameliaQuest, marinaQuest };

            var brunoNpc = CreateTestNPC("npc_bruno", "Bruno", "vendor_bruno", out _);
            var ameliaNpc = CreateTestNPC("npc_amelia", "Amelia", "vendor_amelia", out _);
            var marinaNpc = CreateTestNPC("npc_marina", "Marina", "vendor_marina", out _);

            // Nivel 3: bruno_03 bloqueada -> muestra "Disponible en nivel 4" sin botón Aceptar
            SetPlayerLevel(3);
            ui.OpenForNPC(brunoNpc);
            Transform brunoCard = ui.itemsContainer.Find("VendorMissionCard");
            Assert.IsNotNull(brunoCard, "Debe mostrarse la tarjeta de misión del arco de Bruno");
            Text brunoDetail = brunoCard.Find("Detail")?.GetComponent<Text>();
            Assert.IsNotNull(brunoDetail);
            Assert.IsTrue(brunoDetail.text.Contains("Disponible en nivel 4"),
                $"Debe mostrar 'Disponible en nivel 4', recibido: {brunoDetail.text}");
            Assert.IsNull(brunoCard.Find("AcceptButton"), "No debe mostrarse botón Aceptar cuando está bloqueada por nivel");

            // Nivel 4: bruno_03 desbloqueada -> muestra botón Aceptar
            SetPlayerLevel(4);
            ui.OpenForNPC(brunoNpc);
            brunoCard = ui.itemsContainer.Find("VendorMissionCard");
            Assert.IsNotNull(brunoCard.Find("AcceptButton"), "En nivel 4 debe habilitarse el botón Aceptar");

            // Nivel 6: amelia_02 y marina_03 bloqueadas -> muestran "Disponible en nivel 7"
            SetPlayerLevel(6);
            ui.OpenForNPC(ameliaNpc);
            Text ameliaDetail = ui.itemsContainer.Find("VendorMissionCard/Detail")?.GetComponent<Text>();
            Assert.IsNotNull(ameliaDetail);
            Assert.IsTrue(ameliaDetail.text.Contains("Disponible en nivel 7"),
                $"Debe mostrar 'Disponible en nivel 7' para amelia_02, recibido: {ameliaDetail.text}");

            ui.OpenForNPC(marinaNpc);
            Text marinaDetail = ui.itemsContainer.Find("VendorMissionCard/Detail")?.GetComponent<Text>();
            Assert.IsNotNull(marinaDetail);
            Assert.IsTrue(marinaDetail.text.Contains("Disponible en nivel 7"),
                $"Debe mostrar 'Disponible en nivel 7' para marina_03, recibido: {marinaDetail.text}");
        }

        // ============================================================
        // L3-04: Mensaje de esquina al cerrar el arco con receta exclusiva
        // ============================================================

        [Test]
        public void ArcCompletion_ShowsCornerMessageWithExclusiveRecipe_WhenArcDefinesOne()
        {
            var hudGo = TrackObject(new GameObject("TestHUDController", typeof(RectTransform), typeof(Canvas)));
            var hud = hudGo.AddComponent<HUDController>();
            SetSingleton(typeof(HUDController), "Instance", hud);

            var recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_kuchen_manzana_test";
            recipe.recipeName = "Kuchen de Manzana";

            var closingQuest = CreateArcQuest("quest_elena_03", "La lista compartida", "elena", requiredLevel: 1);
            closingQuest.storySpeakerName = "Elena";
            closingQuest.unlockedRecipeReward = recipe;
            closingQuest.requiredAmount = 1;

            var newOffer = CreateArcQuest("quest_bruno_01", "Nuevo pedido", "bruno", requiredLevel: 1);
            questManager.allQuests = new List<QuestSO> { closingQuest, newOffer };
            SetPlayerLevel(5);

            Assert.IsTrue(questManager.CheckArcOffer(newOffer, out _, out _));
            Assert.IsTrue(questManager.AcceptArcQuest(closingQuest));
            var aq = questManager.GetActiveArcQuest("elena");
            Assert.IsNotNull(aq);
            aq.currentProgress = closingQuest.requiredAmount;

            // Simular una partida con el encargo ya aceptado y las ofertas bloqueadas.
            using var scope = new EditModeStaticScope(typeof(TutorialManager));
            var tutorial = TrackObject(new GameObject("TestTutorial")).AddComponent<TutorialManager>();
            SetSingleton(typeof(TutorialManager), "_instance", tutorial);
            tutorial.isTutorialActive = true;
            mockSaveManager.CurrentSave.tutorialCompleted = false;
            mockSaveManager.CurrentSave.tutorialStep = 0;
            Assert.IsFalse(questManager.CheckArcOffer(newOffer, out string reason, out _));
            StringAssert.Contains("tutorial", reason);

            questManager.CompleteQuest(closingQuest);
            Assert.IsTrue(aq.isCompleted);

            Assert.IsFalse(string.IsNullOrEmpty(hud.LastNotificationMessage),
                "Debe emitirse un mensaje de esquina en HUDController al cerrar el arco con receta exclusiva");
            Assert.IsTrue(hud.LastNotificationMessage.Contains("Elena"),
                $"El mensaje debe mencionar al comerciante, recibido: {hud.LastNotificationMessage}");
            Assert.IsTrue(hud.LastNotificationMessage.Contains("Kuchen de Manzana"),
                $"El mensaje debe mencionar la receta exclusiva, recibido: {hud.LastNotificationMessage}");

            // Si un arco no define receta ni ingrediente exclusivo, no se construye mensaje
            var plainQuest = CreateArcQuest("quest_plain_03", "Cierre sin exclusivo", "elena", requiredLevel: 1);
            plainQuest.targetID = "nonexistent_target_id";
            plainQuest.unlockedRecipeReward = null;
            Assert.IsNull(QuestManager.BuildArcCompletionCornerMessage(plainQuest, "elena"));
        }

        // ============================================================
        // Helpers
        // ============================================================

        private VendorUI CreateTestVendorUI()
        {
            var canvasGo = TrackObject(new GameObject("TestVendorCanvas", typeof(RectTransform), typeof(Canvas)));
            var panelGo = new GameObject("VendorPanel", typeof(RectTransform), typeof(Image));
            panelGo.transform.SetParent(canvasGo.transform, false);
            var ui = canvasGo.AddComponent<VendorUI>();
            ui.panelRoot = panelGo;
            SetSingleton(typeof(VendorUI), "_instance", ui);
            ui.EnsureLayoutIntegrity();
            return ui;
        }

        private NPCController CreateTestNPC(string npcID, string npcName, string vendorID, out VendorItemEntry item)
        {
            var vendorSO = TrackAsset(ScriptableObject.CreateInstance<VendorSO>());
            vendorSO.vendorID = vendorID;
            vendorSO.vendorTitle = npcName;
            vendorSO.restockIntervalSeconds = 180;
            item = new VendorItemEntry
            {
                itemID = $"ing_test_{vendorID}",
                displayName = "Producto Prueba",
                buyPrice = 100,
                maxStock = 10,
                isInventoryItem = true
            };
            vendorSO.catalog = new List<VendorItemEntry> { item };

            var npcSO = TrackAsset(ScriptableObject.CreateInstance<NPCSO>());
            npcSO.npcID = npcID;
            npcSO.npcName = npcName;
            npcSO.roleTitle = "Comerciante";
            npcSO.greetingDialogue = "Bienvenido.";
            npcSO.vendorData = vendorSO;

            var npcGo = TrackObject(new GameObject($"TestNPC_{npcName}"));
            var vendor = npcGo.AddComponent<VendorController>();
            vendor.vendorData = vendorSO;
            var npc = npcGo.AddComponent<NPCController>();
            npc.npcData = npcSO;
            npc.vendorController = vendor;
            return npc;
        }

        private QuestSO CreateArcQuest(string questID, string title, string merchantID, int requiredLevel)
        {
            var q = TrackAsset(ScriptableObject.CreateInstance<QuestSO>());
            q.questID = questID;
            q.title = title;
            q.description = "Misión de prueba de arco.";
            q.questType = QuestType.CookDishes;
            q.targetID = "";
            q.requiredAmount = 1;
            q.rewardCoins = 100;
            q.rewardXP = 25;
            q.merchantID = merchantID;
            q.parentArcID = merchantID;
            q.isPartOfArc = true;
            q.relationshipChange = 1;
            q.requiredLevel = requiredLevel;
            q.requiresSpecificAttitude = false;
            q.category = QuestCategory.Comerciante;
            q.prerequisiteQuestIDs = new string[0];
            return q;
        }

        private static string FindFirstCatalogPriceText(VendorUI ui)
        {
            foreach (Transform child in ui.itemsContainer)
            {
                if (child.name.StartsWith("VendorMissionCard")) continue;
                Text price = child.Find("Price")?.GetComponent<Text>();
                if (price != null) return price.text;
            }
            return null;
        }

        private void SetPlayerLevel(int level)
        {
            if (mockSaveManager != null && mockSaveManager.CurrentSave != null)
            {
                mockSaveManager.CurrentSave.level = level;
            }
            if (progressionManager != null)
            {
                SetPrivateField(progressionManager, "currentLevel", level);
            }
            if (questManager != null)
            {
                SetPrivateField(questManager, "cachedLevelFromEvent", level);
            }
        }

        private static SaveData CreateCleanSave(int level, int coins)
        {
            var data = new SaveData();
            // Los puestos de Vicuña son accesibles después del tutorial.
            data.tutorialCompleted = true;
            data.level = level;
            data.coins = coins;
            data.NormalizeCollections();
            return data;
        }

        private GameObject TrackObject(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private T TrackAsset<T>(T asset) where T : UnityEngine.Object
        {
            createdAssets.Add(asset);
            return asset;
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            var flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            var prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }
    }
}
#endif
