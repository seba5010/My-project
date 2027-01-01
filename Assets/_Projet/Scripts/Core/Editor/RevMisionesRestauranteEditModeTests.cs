#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("REV_MISIONES_RESTAURANTE")]
    public class RevMisionesRestauranteEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public bool saveSucceeds = true;
            public int saveCalls;
            public override bool SaveGame()
            {
                saveCalls++;
                return saveSucceeds;
            }
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<Object> created = new List<Object>();
        private MockSaveManager save;
        private EconomyManager economy;
        private InventoryManager inventory;
        private PhoneShopService shop;
        private QuestManager questMgr;
        private CityAccessConfig cityConfig;
        private object prevSaveInstance;
        private object prevSaveQuitting;
        private object prevEconomyInstance;
        private object prevInventoryInstance;
        private object prevShopInstance;
        private object prevQuestInstance;
        private bool prevInMemoryFirstSession;

        [SetUp]
        public void SetUp()
        {
            prevSaveInstance = GetStatic(typeof(SaveManager), "_instance");
            prevSaveQuitting = GetStatic(typeof(SaveManager), "_applicationQuitting");
            prevEconomyInstance = GetStatic(typeof(EconomyManager), "Instance");
            prevInventoryInstance = GetStatic(typeof(InventoryManager), "Instance");
            prevShopInstance = GetStatic(typeof(PhoneShopService), "Instance");
            prevQuestInstance = GetStatic(typeof(QuestManager), "Instance");
            prevInMemoryFirstSession = UnityEditor.SessionState.GetBool("VDC.FirstSession.Memory", false);

            var saveObject = Track(new GameObject("REV_Save"));
            saveObject.SetActive(false); // Impide que Awake cargue la partida del jugador.
            save = saveObject.AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 5, gameDay = 1, currentDay = 1, coins = 50000 };
            save.CurrentSave.NormalizeCollections();
            // SaveManager de prueba en memoria (SaveGame no toca disco) para evitar falsos fallos en EditMode/batch.
            SetStatic(typeof(SaveManager), "_applicationQuitting", false);
            SetStatic(typeof(SaveManager), "_instance", save);

            inventory = Track(new GameObject("REV_Inventory")).AddComponent<InventoryManager>();
            inventoryGOInactive(inventory);
            SetStatic(typeof(InventoryManager), "Instance", inventory);

            economy = Track(new GameObject("REV_Economy")).AddComponent<EconomyManager>();
            economy.gameObject.SetActive(false);
            SetStatic(typeof(EconomyManager), "Instance", economy);

            shop = Track(new GameObject("REV_Shop")).AddComponent<PhoneShopService>();
            shop.gameObject.SetActive(false);
            SetStatic(typeof(PhoneShopService), "Instance", shop);

            questMgr = Track(new GameObject("REV_QuestMgr")).AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            SetStatic(typeof(QuestManager), "Instance", questMgr);

            cityConfig = Track(ScriptableObject.CreateInstance<CityAccessConfig>());
            cityConfig.mode = CityAccessMode.Bloqueada; // la partida de prueba está en nivel 5
            CityAccessConfig.SetOverrideForTests(cityConfig);
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            if (shop != null) InvokePrivate(shop, "OnDestroy");
            SetStatic(typeof(PhoneShopService), "Instance", prevShopInstance);
            SetStatic(typeof(QuestManager), "Instance", prevQuestInstance);
            SetStatic(typeof(InventoryManager), "Instance", prevInventoryInstance);
            SetStatic(typeof(EconomyManager), "Instance", prevEconomyInstance);
            SetStatic(typeof(SaveManager), "_instance", prevSaveInstance);
            SetStatic(typeof(SaveManager), "_applicationQuitting", prevSaveQuitting);
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", prevInMemoryFirstSession);

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] == null) continue;
                if (created[i] is GameObject go) Object.DestroyImmediate(go);
                else Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void CityMerchantArcQuest_CanBeAcceptedFromPhone_WhenCityClosed_RestaurantStoryArc_StillEvaluated()
        {
            CityAccessConfig.SetOverrideForTests(cityConfig); // Ciudad bloqueada por defecto (lanzamiento)

            QuestSO cityArc = Track(ScriptableObject.CreateInstance<QuestSO>());
            cityArc.questID = "quest_elena_01";
            cityArc.title = "Encargo ciudad";
            cityArc.isPartOfArc = true;
            cityArc.merchantID = "elena";
            cityArc.parentArcID = "elena";
            cityArc.requiredLevel = 1;
            cityArc.requiredAmount = 1;
            cityArc.rewardCoins = 100;

            QuestSO restaurantArc = Track(ScriptableObject.CreateInstance<QuestSO>());
            restaurantArc.questID = "quest_hist_01";
            restaurantArc.title = "Historia restaurante";
            restaurantArc.isPartOfArc = true;
            restaurantArc.merchantID = "";
            restaurantArc.parentArcID = "historias_restaurante";
            restaurantArc.category = QuestCategory.Historia;
            restaurantArc.requiredLevel = 1;
            restaurantArc.requiredAmount = 1;
            restaurantArc.rewardCoins = 100;

            questMgr.allQuests = new List<QuestSO> { cityArc, restaurantArc };

            // Diseño de lanzamiento: encargos de comerciantes en arco se aceptan desde la app
            // Misiones del teléfono aunque la ciudad esté bloqueada (sin entrar a 05_Vicuna).
            Assert.IsTrue(questMgr.CanAcceptArcQuest(cityArc, out string cityReason),
                "Los encargos de arco de comerciantes deben poder aceptarse desde el teléfono con la ciudad bloqueada. Motivo: " + cityReason);
            Assert.IsTrue(questMgr.AcceptArcQuest(cityArc),
                "La aceptación por teléfono debe funcionar con la ciudad bloqueada.");
            Assert.IsTrue(questMgr.IsArcQuestAccepted("quest_elena_01"));

            Assert.IsTrue(questMgr.CanAcceptArcQuest(restaurantArc, out string restaurantReason),
                "Las historias nuevas del restaurante no deben bloquearse por el cierre de ciudad. Motivo: " + restaurantReason);
        }

        [Test]
        public void RestaurantSideQuest_AutoActivates_WhenCityClosed_WithoutCityPhysicalRequirement()
        {
            CityAccessConfig.SetOverrideForTests(cityConfig); // Bloqueada

            // Misión de restaurante (sin merchantID, no arco) debe activarse normalmente.
            QuestSO restaurantStory = Track(ScriptableObject.CreateInstance<QuestSO>());
            restaurantStory.questID = "story_02_completo";
            restaurantStory.title = "Historia restaurante";
            restaurantStory.category = QuestCategory.Historia;
            restaurantStory.isPartOfArc = false;
            restaurantStory.requiredLevel = 1;
            restaurantStory.requiredAmount = 1;

            // Misión lateral de comerciante SIN requisito físico de ciudad: su tipo/objetivo
            // (CollectIngredients/CookDishes/etc.) se puede completar en restaurante. El bloqueo
            // por ciudad cerrada no debe aplicarse de forma amplia a aceptación/activación;
            // solo se bloquearía un caso específico si exigiera entrar físicamente a 05_Vicuna/04_ShopInterior.
            QuestSO merchantSide = Track(ScriptableObject.CreateInstance<QuestSO>());
            merchantSide.questID = "quest_merchant_side_restaurant";
            merchantSide.title = "Encargo comerciante resoluble en restaurante";
            merchantSide.category = QuestCategory.Comerciante;
            merchantSide.merchantID = "elena";
            merchantSide.isPartOfArc = false;
            merchantSide.requiredLevel = 1;
            merchantSide.requiredAmount = 1;
            merchantSide.questType = QuestType.CollectIngredients;
            merchantSide.targetID = "ing_tomato";

            questMgr.allQuests = new List<QuestSO> { merchantSide, restaurantStory };
            questMgr.ReloadQuests();

            Assert.IsNotNull(questMgr.activeQuests.Find(q => q != null && q.questData != null && q.questData.questID == "story_02_completo"),
                "Las misiones de restaurante deben seguir activándose normalmente.");
            Assert.IsNotNull(questMgr.activeQuests.Find(q => q != null && q.questData != null && q.questData.questID == "quest_merchant_side_restaurant"),
                "Una misión de comerciante resoluble en restaurante no debe bloquearse solo por ciudad cerrada.");
        }

        [Test]
        public void PhoneParcel_ClaimIsIdempotent_AndPartialAddDoesNotDuplicate()
        {
            save.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "parcel_1",
                itemID = "ing_tomate",
                itemName = "Tomate",
                quantity = 1,
                deliveryMode = PhoneDeliveryMode.Paquete,
                status = PhoneOrderStatus.ListoParaRetirar,
                orderedAtUtc = 0,
                availableAtUtc = 0
            });

            var parcel = save.CurrentSave.phoneShopOrders[0];
            parcel.quantity = 2;
            inventory.AddItem(parcel.itemID, int.MaxValue - 1);
            Assert.IsFalse(shop.TryClaim(parcel.orderID, out _));
            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount(parcel.itemID));
            Assert.AreEqual(PhoneOrderStatus.ListoParaRetirar, parcel.status);
            inventory.RemoveItem(parcel.itemID, int.MaxValue - 1);
            parcel.quantity = 1;
            Assert.IsTrue(shop.TryClaim("parcel_1", out string first), first);
            Assert.AreEqual(1, inventory.GetItemCount("ing_tomate"));
            Assert.AreEqual(PhoneOrderStatus.Entregado, save.CurrentSave.phoneShopOrders[0].status);

            Assert.IsFalse(shop.TryClaim("parcel_1", out string second), second);
            Assert.AreEqual(1, inventory.GetItemCount("ing_tomate"),
                "Retirar el mismo paquete dos veces no debe duplicar items.");
        }

        [TestCase(true)]
        [TestCase(false)]
        [Category("FIX_TEL_REENTRADA")]
        public void Parcel_RejectsReentryDuringAddAndRollback_AllowsRetryAfterFailure(bool saveSucceeds)
        {
            var parcel = new PhoneShopOrder
            {
                orderID = "parcel_reentry", itemID = "ing_tomate", quantity = 2,
                deliveryMode = PhoneDeliveryMode.Paquete, status = PhoneOrderStatus.ListoParaRetirar
            };
            save.CurrentSave.phoneShopOrders.Add(parcel);
            save.saveSucceeds = saveSucceeds;
            int attempts = 0, deliveries = 0, claims = 0;
            bool nestedSuccess = false, insideCallback = false;
            void Retry(string id, int count)
            {
                if (insideCallback || id != parcel.itemID) return;
                insideCallback = true;
                attempts++;
                nestedSuccess |= shop.TryClaim(parcel.orderID, out _);
                nestedSuccess |= shop.TryClaimFirstReady(out _);
                insideCallback = false;
            }
            void Delivered(string id, int quantity) => deliveries++;
            void Claimed(string id, int quantity) => claims++;
            GameEvents.OnInventoryUpdated += Retry;
            GameEvents.OnPhoneShopDelivered += Delivered;
            GameEvents.OnPhoneShopParcelClaimed += Claimed;
            try
            {
                Assert.AreEqual(saveSucceeds, shop.TryClaimFirstReady(out _));
                Assert.AreEqual(saveSucceeds ? 1 : 2, attempts);
                Assert.IsFalse(nestedSuccess);
                Assert.AreEqual(1, save.saveCalls);
                if (!saveSucceeds)
                {
                    Assert.AreEqual(0, inventory.GetItemCount(parcel.itemID));
                    Assert.AreEqual(PhoneOrderStatus.ListoParaRetirar, parcel.status);
                    Assert.AreEqual(0, deliveries + claims);
                    save.saveSucceeds = true;
                    Assert.IsTrue(shop.TryClaim(parcel.orderID, out string message), message);
                }
                Assert.IsFalse(nestedSuccess);
                Assert.AreEqual(PhoneOrderStatus.Entregado, parcel.status);
                Assert.AreEqual(2, inventory.GetItemCount(parcel.itemID));
                Assert.AreEqual(1, deliveries);
                Assert.AreEqual(1, claims);
            }
            finally
            {
                GameEvents.OnInventoryUpdated -= Retry;
                GameEvents.OnPhoneShopDelivered -= Delivered;
                GameEvents.OnPhoneShopParcelClaimed -= Claimed;
            }
        }

        [TestCase(0, 0, 0, 0, 0)]
        [TestCase(1, 1, 0, 0, 0)]
        [TestCase(17, 10, 5, 2, 0)]
        [TestCase(20, 10, 5, 3, 2)]
        [Category("FIX_TEL_REENTRADA")]
        public void ServiceIncome_ReportsOnlyCreditedAmounts(int room, int sale, int regular, int music, int bonus)
        {
            economy.RestoreCoinsSnapshot(int.MaxValue - room);
            var earned = new List<(int, CoinSource)>();
            void Record(int amount, CoinSource source) => earned.Add((amount, source));
            EconomyManager.OnCoinsEarned += Record;
            try
            {
                economy.RecordServiceIncome(10, 5, 3, 4);
            }
            finally
            {
                EconomyManager.OnCoinsEarned -= Record;
            }
            Assert.AreEqual(int.MaxValue, economy.Coins);
            Assert.AreEqual(economy.Coins, save.CurrentSave.coins);
            Assert.AreEqual(sale, economy.TotalDishSales);
            Assert.AreEqual(regular, economy.TotalRegularTips);
            Assert.AreEqual(music, economy.TotalMusicTips);
            Assert.AreEqual(bonus, economy.TotalOtherBonuses);
            var expected = new List<(int, CoinSource)>();
            if (sale > 0) expected.Add((sale, CoinSource.Venta));
            if (regular + music > 0) expected.Add((regular + music, CoinSource.Propina));
            if (bonus > 0) expected.Add((bonus, CoinSource.Otro));
            CollectionAssert.AreEqual(expected, earned);
        }

        [Test]
        [Category("FIX_TEL_REENTRADA")]
        public void ServiceIncome_LargeTipsEmitOneBoundedAmount()
        {
            economy.RestoreCoinsSnapshot(0);
            var earned = new List<(int, CoinSource)>();
            void Record(int amount, CoinSource source) => earned.Add((amount, source));
            EconomyManager.OnCoinsEarned += Record;
            try
            {
                economy.RecordServiceIncome(0, int.MaxValue - 1, int.MaxValue, 0);
            }
            finally
            {
                EconomyManager.OnCoinsEarned -= Record;
            }
            Assert.AreEqual(int.MaxValue, economy.Coins);
            Assert.AreEqual(1, economy.TotalMusicTips);
            CollectionAssert.AreEqual(new[] { (int.MaxValue, CoinSource.Propina) }, earned);
        }

        [Test]
        public void PhoneCheckoutCart_ChargesOnceAndRollsBackOnInventoryFailure()
        {
            IngredientSO item = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            if (item == null)
            {
                Assert.Ignore("Fixture Resources/Ingredients/ing_tomate no disponible en este entorno.");
                return;
            }

            PhoneCartService.Clear();
            Assert.IsTrue(PhoneCartService.Add(item, 2, out _));
            int cartCountBefore = PhoneCartService.GetLines().Count;

            // Asegurar saldo para que el fallo sea por inventario, no por cobro.
            if (economy.Coins < 100000) economy.AddCoins(100000 - economy.Coins, CoinSource.Otro);
            int coinsBefore = economy.Coins;

            // Saturación previa: AddItem no puede sumar completo y debe disparar rollback.
            string deliveredId = (shop.GetFrozenDeliveryVariant(item) ?? item).ingredientID;
            inventory.AddItem(deliveredId, int.MaxValue - 1);

            bool ok = shop.TryCheckoutCart(PhoneDeliveryMode.Directo, out string message, out List<PhoneShopOrder> created);

            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount(deliveredId));
            Assert.IsFalse(ok, "Si el inventario no puede recibir la línea, el checkout debe fallar.");
            Assert.AreEqual(0, created.Count, "No deben quedar pedidos creados tras rollback.");
            Assert.AreEqual(coinsBefore, economy.Coins, "El cobro único debe revertirse completo.");
            Assert.AreEqual(0, save.CurrentSave.phoneShopOrders.Count, "No deben persistir pedidos a medias.");
            Assert.AreEqual(cartCountBefore, PhoneCartService.GetLines().Count,
                "El carrito no debe perderse si el checkout falla antes de confirmarse.");
            StringAssert.Contains("revertida", message.ToLowerInvariant());
        }

        private static void inventoryGOInactive(InventoryManager inv)
        {
            inv.gameObject.SetActive(false);
        }

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        private static void SetStatic(System.Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) { field.SetValue(null, value); return; }
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) { prop.SetValue(null, value); return; }
            FieldInfo backing = type.GetField("<" + name + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null) backing.SetValue(null, value);
        }

        private static object GetStatic(System.Type type, string name)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) return field.GetValue(null);
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanRead) return prop.GetValue(null);
            FieldInfo backing = type.GetField("<" + name + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            return backing != null ? backing.GetValue(null) : null;
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }
    }
}
#endif
