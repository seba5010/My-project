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
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode de VDC-L3-04 (beneficios de comerciantes):
    /// - el descuento por relación cambia el precio cobrado en la tienda del teléfono,
    /// - la ficha del comerciante en la app Misiones muestra relación, beneficio actual y siguiente,
    /// - la receta del cierre de arco se entrega exactamente una vez.
    /// Usa una partida temporal (nunca el save real) y catálogos sintéticos.
    /// </summary>
    [Category("VDC_L3_04_MERCHANT_BENEFITS")]
    public sealed class MerchantBenefitsEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private SaveManager saveManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;
        private QuestManager questManager;
        private RecipeManager recipeManager;
        private PhoneShopService shopService;
        private IngredientSO tomato;
        private VendorSO elenaVendor;
        private string tempDirectory;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            MerchantBenefitsService.ResetCache();
            SetSingleton(typeof(MiracleManager), "Instance", null);

            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_MerchantBenefits_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, "villadelchef_save.json");

            var data = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                coins = 5000,
                level = 50,
                hasStartedGame = true
            };
            data.NormalizeCollections();

            var saveGo = Track(new GameObject("SaveManager_MerchantBenefitsTest"));
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<SaveManager>();
            SetPrivateField(saveManager, "saveFilePath", savePath);
            SetPrivateField(saveManager, "currentSaveData", data);
            SetSingleton(typeof(SaveManager), "_instance", saveManager);

            var econGo = Track(new GameObject("EconomyManager_MerchantBenefitsTest"));
            econGo.SetActive(false);
            economyManager = econGo.AddComponent<EconomyManager>();
            SetPrivateField(economyManager, "coins", data.coins);
            SetSingleton(typeof(EconomyManager), "_instance", economyManager);

            var invGo = Track(new GameObject("InventoryManager_MerchantBenefitsTest"));
            invGo.SetActive(false);
            inventoryManager = invGo.AddComponent<InventoryManager>();
            SetSingleton(typeof(InventoryManager), "Instance", inventoryManager);

            var questGo = Track(new GameObject("QuestManager_MerchantBenefitsTest"));
            questManager = questGo.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();
            questManager.merchantRelationships = new Dictionary<string, int>();
            questManager.merchantStoryChapters = new Dictionary<string, int>();

            var recipeGo = Track(new GameObject("RecipeManager_MerchantBenefitsTest"));
            recipeManager = recipeGo.AddComponent<RecipeManager>();
            recipeManager.allRecipes = new List<RecipeSO>();

            var shopGo = Track(new GameObject("PhoneShopService_MerchantBenefitsTest"));
            shopGo.SetActive(false);
            shopService = shopGo.AddComponent<PhoneShopService>();
            SetSingleton(typeof(PhoneShopService), "Instance", shopService);

            tomato = CreateIngredient("test_tomate_l304", "Tomate de prueba", 100);
            List<IngredientSO> catalog = GetPrivateField<List<IngredientSO>>(shopService, "catalog");
            catalog.Add(tomato);
            SetPrivateField(shopService, "catalogLoaded", true);

            elenaVendor = Track(ScriptableObject.CreateInstance<VendorSO>());
            elenaVendor.vendorID = "vendor_elena";
            elenaVendor.catalog = new List<VendorItemEntry>
            {
                new VendorItemEntry
                {
                    itemID = tomato.ingredientID,
                    displayName = tomato.ingredientName,
                    buyPrice = tomato.buyPrice,
                    maxStock = 10,
                    isInventoryItem = true
                }
            };
            MerchantBenefitsService.ConfigureVendorCatalogs(new[] { elenaVendor });
        }

        [TearDown]
        public void TearDown()
        {
            SetSingleton(typeof(PhoneShopService), "Instance", null);
            SetSingleton(typeof(PhoneUIController), "active", null);
            SetSingleton(typeof(RecipeManager), "_instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(InventoryManager), "Instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(MiracleManager), "Instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            MerchantBenefitsService.ResetCache();
            saveManager = null;
            economyManager = null;
            inventoryManager = null;
            questManager = null;
            recipeManager = null;
            shopService = null;
            tomato = null;
            elenaVendor = null;

            if (!string.IsNullOrEmpty(tempDirectory) && Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }

        // ============================================================
        // 1. El descuento cambia el precio cobrado en la tienda del teléfono
        // ============================================================

        [Test]
        public void PhoneShop_RelationshipDiscount_ChangesChargedPrice()
        {
            Assert.AreEqual("elena", MerchantBenefitsService.ResolveMerchantForItem(tomato.ingredientID),
                "El producto sintético debe resolverse a Elena desde el catálogo VendorSO.");
            Assert.AreEqual(0, MerchantBenefitsService.GetRelationshipLevel("elena"));

            Assert.IsTrue(shopService.TryOrder(tomato, 1, PhoneDeliveryMode.Directo, out string baseMessage), baseMessage);
            Assert.AreEqual(5000 - 125, economyManager.Coins,
                "Sin relación se cobra el precio base 100 + 25% de entrega directa.");
            Assert.AreEqual(125, saveManager.CurrentSave.phoneShopOrders[0].totalPaid);

            questManager.AddMerchantRelationship("elena", 2);
            Assert.AreEqual(10, MerchantBenefitsService.GetDiscountPercent("elena"));
            Assert.AreEqual(90, PhoneMerchantPricing.GetEffectiveUnitPrice(tomato),
                "Con relación 2 el precio unitario baja 10% (100 -> 90).");
            StringAssert.Contains("Elena", PhoneMerchantPricing.GetDiscountBadge(tomato),
                "La tarjeta del producto debe mostrar el descuento y su comerciante.");

            Assert.IsTrue(shopService.TryOrder(tomato, 1, PhoneDeliveryMode.Directo, out string discountMessage), discountMessage);
            Assert.AreEqual(4875 - 113, economyManager.Coins,
                "Con relación 2 se cobra 90 + 25% de entrega directa = 113.");
            Assert.AreEqual(113, saveManager.CurrentSave.phoneShopOrders[1].totalPaid);
        }

        // ============================================================
        // 2. La ficha del comerciante en Misiones muestra el beneficio
        // ============================================================

        [Test]
        public void MissionsMerchantCard_ShowsRelationshipCurrentAndNextBenefit()
        {
            questManager.AddMerchantRelationship("elena", 3);

            var uiGo = Track(new GameObject("PhoneUI_MerchantBenefitsTest"));
            PhoneUIController ui = uiGo.AddComponent<PhoneUIController>();
            ui.EnsureUIBuilt();
            SetPrivateField(ui, "currentMissionTab", PhoneUIController.MissionTab.Comerciantes);
            ui.ShowMissions();

            Text[] texts = GameObject.Find("PhoneCanvas_Root").GetComponentsInChildren<Text>(true);
            Assert.IsTrue(texts.Any(t => t.text.Contains("Elena") && t.text.Contains("Relación 3/10")),
                "La ficha debe mostrar el nivel de relación del comerciante.");
            Assert.IsTrue(texts.Any(t => t.text.Contains("Descuento actual: 15%")),
                "La ficha debe mostrar el descuento actual (nivel 3 = 15%).");
            Assert.IsTrue(texts.Any(t => t.text.Contains("Siguiente (nivel 4): 20%")),
                "La ficha debe mostrar el siguiente beneficio (nivel 4 = 20%, tope).");
        }

        // ============================================================
        // 3. La receta del cierre de arco se entrega una sola vez
        // ============================================================

        [Test]
        public void ArcClosingQuest_DeliversRecipeExactlyOnce_AndShowsExclusiveBenefit()
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_kuchen_l304_test";
            recipe.recipeName = "Kuchen de Prueba";

            var closingQuest = Track(ScriptableObject.CreateInstance<QuestSO>());
            closingQuest.questID = "quest_elena_03_l304";
            closingQuest.title = "Cierre de arco de prueba";
            closingQuest.description = "Misión final del arco de prueba.";
            closingQuest.questType = QuestType.CookDishes;
            closingQuest.targetID = "ing_strawberry"; // ingrediente real para el beneficio visible
            closingQuest.requiredAmount = 1;
            closingQuest.requiredLevel = 1;
            closingQuest.rewardCoins = 100;
            closingQuest.rewardXP = 25;
            closingQuest.merchantID = "elena";
            closingQuest.parentArcID = "elena";
            closingQuest.isPartOfArc = true;
            closingQuest.relationshipChange = 1;
            closingQuest.category = QuestCategory.Comerciante;
            closingQuest.unlockedRecipeReward = recipe;
            closingQuest.prerequisiteQuestIDs = new string[0];
            questManager.allQuests = new List<QuestSO> { closingQuest };

            int completedEvents = 0;
            int rewardEvents = 0;
            Action<QuestSO> onCompleted = q => completedEvents++;
            Action<QuestSO> onReward = q => rewardEvents++;
            GameEvents.OnQuestCompleted += onCompleted;
            QuestManager.OnQuestRewardClaimed += onReward;

            try
            {
                Assert.IsTrue(questManager.AcceptArcQuest(closingQuest), "La misión de cierre debe poder aceptarse.");
                ActiveQuest active = questManager.GetActiveArcQuest("elena");
                Assert.IsNotNull(active);
                active.currentProgress = closingQuest.requiredAmount;

                questManager.CompleteQuest(closingQuest);

                Assert.IsTrue(recipeManager.IsRecipeUnlocked(recipe.recipeID), "La receta debe quedar desbloqueada.");
                Assert.AreEqual(1, completedEvents, "El evento de misión completada se emite una sola vez.");
                Assert.AreEqual(1, rewardEvents, "El evento de cobro se emite una sola vez.");
                Assert.AreEqual(1, CountRecipeInSave(recipe.recipeID), "La receta no debe duplicarse en el guardado.");

                MerchantBenefitInfo info = MerchantBenefitsService.GetBenefitInfo("elena");
                Assert.IsTrue(info.arcComplete, "El arco debe quedar marcado como completo.");
                Assert.AreEqual(recipe.recipeID, info.arcRecipeID);
                Assert.IsFalse(string.IsNullOrEmpty(info.exclusiveIngredientName),
                    "El ingrediente exclusivo del cierre debe resolverse para mostrarse.");
                StringAssert.Contains("¡Arco completo!", MerchantBenefitsService.FormatArcBenefit(info));

                // Segundo intento de cobro: la misión ya está cerrada y no entrega nada de nuevo.
                questManager.CompleteQuest(closingQuest);
                Assert.AreEqual(1, completedEvents, "Recompletar no debe volver a emitir el evento.");
                Assert.AreEqual(1, rewardEvents, "Recompletar no debe volver a cobrar.");
                Assert.AreEqual(1, CountRecipeInSave(recipe.recipeID), "La receta sigue una sola vez en el guardado.");
            }
            finally
            {
                GameEvents.OnQuestCompleted -= onCompleted;
                QuestManager.OnQuestRewardClaimed -= onReward;
            }
        }

        // ============================================================
        // Helpers
        // ============================================================

        private IngredientSO CreateIngredient(string id, string displayName, int price)
        {
            var ingredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingredient.ingredientID = id;
            ingredient.ingredientName = displayName;
            ingredient.buyPrice = price;
            ingredient.unlockLevel = 1;
            ingredient.category = IngredientCategory.Comprable;
            ingredient.isPerishable = false;
            return ingredient;
        }

        private int CountRecipeInSave(string recipeID)
        {
            SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            if (save == null || save.unlockedRecipes == null) return 0;
            return save.unlockedRecipes.FindAll(id => id == recipeID).Count;
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            PropertyInfo property = type.GetProperty(memberName, flags);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "No se encontró el campo interno " + fieldName + ".");
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "No se encontró el campo interno " + fieldName + ".");
            return (T)field.GetValue(target);
        }
    }
}
#endif
