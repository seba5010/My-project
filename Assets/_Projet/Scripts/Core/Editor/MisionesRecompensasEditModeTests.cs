#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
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
    [Category("QA_MISIONES_RECOMPENSAS")]
    public sealed class MisionesRecompensasEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override bool SaveGame()
            {
                isSaveDirty = false;
                return true;
            }

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager saveManager;
        private EconomyManager economyManager;
        private ProgressionManager progressionManager;
        private InventoryManager inventoryManager;
        private QuestManager questManager;
        private PhoneShopService shopService;
        private QuestHUDTrackerUI trackerUI;
        private PhoneUIController phoneUI;
        private CityAccessConfig cityConfig;

        [SetUp]
        public void SetUp()
        {
            CleanupAllSingletons();

            var saveGO = Track(new GameObject("QA_MR_SaveManager"));
            saveGO.SetActive(false);
            saveManager = saveGO.AddComponent<MockSaveManager>();
            saveManager.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 5,
                gameDay = 1,
                currentDay = 1,
                coins = 1000,
                experience = 0,
                reputation = 10,
                tutorialCompleted = true,
                tutorialStep = (int)TutorialStep.Completed
            };
            saveManager.CurrentSave.NormalizeCollections();
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", saveManager);

            var econGO = Track(new GameObject("QA_MR_EconomyManager"));
            econGO.SetActive(false);
            economyManager = econGO.AddComponent<EconomyManager>();
            InvokeNonPublic(economyManager, "Awake");
            InvokeNonPublic(economyManager, "Start");
            SetField(economyManager, "coins", saveManager.CurrentSave.coins);
            SetField(economyManager, "reputation", saveManager.CurrentSave.reputation);

            var progGO = Track(new GameObject("QA_MR_ProgressionManager"));
            progGO.SetActive(false);
            progressionManager = progGO.AddComponent<ProgressionManager>();
            InvokeNonPublic(progressionManager, "Awake");
            InvokeNonPublic(progressionManager, "Start");
            SetField(progressionManager, "currentLevel", saveManager.CurrentSave.level);

            var invGO = Track(new GameObject("QA_MR_InventoryManager"));
            invGO.SetActive(false);
            inventoryManager = invGO.AddComponent<InventoryManager>();
            SetAutoProperty(typeof(InventoryManager), "Instance", inventoryManager);

            var shopGO = Track(new GameObject("QA_MR_PhoneShopService"));
            shopGO.SetActive(false);
            shopService = shopGO.AddComponent<PhoneShopService>();
            InvokeNonPublic(shopService, "Awake");

            var questGO = Track(new GameObject("QA_MR_QuestManager"));
            questGO.SetActive(false);
            questManager = questGO.AddComponent<QuestManager>();
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();
            InvokeNonPublic(questManager, "Awake");
            InvokeNonPublic(questManager, "Start");
            // QuestManager.Start carga Resources/Quests si allQuests está vacío; limpiar estado para aislar el pool de prueba.
            questManager.allQuests.Clear();
            questManager.activeQuests.Clear();
            saveManager.CurrentSave.quests.Clear();
            saveManager.CurrentSave.dailyQuestIDs.Clear();
            saveManager.CurrentSave.dailyCompletedQuestIDs.Clear();
            saveManager.CurrentSave.dailyQuestsDay = 0;

            var trackerGO = Track(new GameObject("QA_MR_QuestHUDTrackerUI", typeof(RectTransform)));
            trackerGO.SetActive(false);
            trackerUI = trackerGO.AddComponent<QuestHUDTrackerUI>();
            InvokeNonPublic(trackerUI, "Awake");
            InvokeNonPublic(trackerUI, "Start");
            trackerGO.SetActive(true);
            InvokeNonPublic(trackerUI, "OnEnable");

            var phoneGO = Track(new GameObject("QA_MR_PhoneUIController"));
            phoneGO.SetActive(false);
            phoneUI = phoneGO.AddComponent<PhoneUIController>();
            SetField(phoneUI, "shop", shopService);
            InvokeNonPublic(phoneUI, "Awake");
            InvokeNonPublic(phoneUI, "Start");

            cityConfig = Track(ScriptableObject.CreateInstance<CityAccessConfig>());
            cityConfig.mode = CityAccessMode.Bloqueada; // la partida de prueba está en nivel 5
            CityAccessConfig.SetOverrideForTests(cityConfig);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                CityAccessConfig.ClearOverrideForTests();

                if (questManager != null) InvokeNonPublic(questManager, "OnDestroy");
                if (economyManager != null) InvokeNonPublic(economyManager, "OnDestroy");
                if (progressionManager != null) InvokeNonPublic(progressionManager, "OnDestroy");
                if (shopService != null) InvokeNonPublic(shopService, "OnDestroy");
                if (trackerUI != null) InvokeNonPublic(trackerUI, "OnDestroy");
                if (phoneUI != null) InvokeNonPublic(phoneUI, "OnDestroy");
            }
            finally
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();

                CleanupAllSingletons();
                saveManager = null;
                economyManager = null;
                progressionManager = null;
                inventoryManager = null;
                questManager = null;
                shopService = null;
                trackerUI = null;
                phoneUI = null;
                cityConfig = null;
            }
        }

        [Test]
        public void Progress_AdvancesOnlyWithMatchingEvent_AndDeduplicatesSameOriginInSameFrame()
        {
            QuestSO cookQuest = CreateQuest("qa_cook_completo", "Completos", QuestType.CookDishes, "rec_completo_italiano", 3, 200, 20, 1);
            QuestSO serveQuest = CreateQuest("qa_serve_clients", "Atender", QuestType.ServeCustomers, "", 3, 300, 30, 2);
            QuestSO harvestQuest = CreateQuest("qa_harvest_tomato", "Cosechar", QuestType.HarvestCrops, "ing_tomate", 4, 150, 15, 1);

            questManager.allQuests = new List<QuestSO> { cookQuest, serveQuest, harvestQuest };
            questManager.ReloadQuestsFromSave();

            // Eventos incorrectos no deben avanzar la mision equivocada.
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, "rec_cazuela", 1, "dish:wrong_recipe");
            GameEvents.TriggerQuestProgressMade(QuestType.HarvestCrops, "ing_lechuga", 2, "crop:wrong_crop");

            ActiveQuest activeCook = FindActive("qa_cook_completo");
            ActiveQuest activeServe = FindActive("qa_serve_clients");
            ActiveQuest activeHarvest = FindActive("qa_harvest_tomato");

            Assert.AreEqual(0, activeCook.currentProgress);
            Assert.AreEqual(0, activeServe.currentProgress);
            Assert.AreEqual(0, activeHarvest.currentProgress);

            // Dos eventos en el mismo frame con el MISMO originID cuentan una sola vez.
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, "rec_completo_italiano", 1, "dish:101");
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, "rec_completo_italiano", 1, "dish:101");
            Assert.AreEqual(1, activeCook.currentProgress, "Mismo originID en el mismo frame no debe contar doble.");

            // Dos eventos en el mismo frame con DISTINTO originID cuentan ambos.
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, "customer:s1");
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, "customer:s2");
            Assert.AreEqual(2, activeServe.currentProgress, "Origenes distintos en el mismo frame deben sumar.");

            // Cosecha correcta avanza exacto y no afecta a las demas.
            GameEvents.TriggerQuestProgressMade(QuestType.HarvestCrops, "ing_tomate", 2, "crop:p1:1");
            GameEvents.TriggerQuestProgressMade(QuestType.HarvestCrops, "ing_tomate", 2, "crop:p1:1");
            Assert.AreEqual(2, activeHarvest.currentProgress);
            Assert.AreEqual(1, activeCook.currentProgress);
            Assert.AreEqual(2, activeServe.currentProgress);
        }

        [Test]
        public void DishDelivery_ExperimentDiscovery_AdvancesOncePerDishInstance()
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_auto_test";
            recipe.recipeName = "Receta Auto";
            recipe.discoveryMode = RecipeDiscoveryMode.Automatico;

            QuestSO discoveryQuest = CreateQuest("qa_discover_auto", "Descubrir", QuestType.DescubrirRecetaExperimentando, "rec_auto_test", 1, 400, 40, 2);
            questManager.allQuests = new List<QuestSO> { discoveryQuest };
            questManager.ReloadQuestsFromSave();

            var dishGO = Track(new GameObject("QA_Dish"));
            DishInstance dish = dishGO.AddComponent<DishInstance>();
            dish.Setup(recipe);
            dish.isCooked = true;

            InvokeNonPublic(questManager, "RecordCookedDish", dish);
            GameEvents.TriggerDishDelivered(dish, null);
            GameEvents.TriggerDishDelivered(dish, null);

            ActiveQuest active = FindActive("qa_discover_auto");
            Assert.AreEqual(1, active.currentProgress, "La entrega del plato debe contar una sola vez.");
            Assert.IsTrue(questManager.IsReadyToClaim(active));
        }

        [Test]
        public void ClaimInPhoneAndDoubleTapOrReopen_PaysExactGoldAndReputationOnceOnly()
        {
            QuestSO quest = CreateQuest("qa_claim_phone", "Cobro Unico", QuestType.ServeCustomers, "", 1, 1250, 45, 7);
            quest.category = QuestCategory.Historia;
            questManager.allQuests = new List<QuestSO> { quest };
            questManager.ReloadQuestsFromSave();

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, "customer:claim_1");
            ActiveQuest active = FindActive("qa_claim_phone");
            Assert.IsTrue(questManager.IsReadyToClaim(active));

            int coinsBefore = economyManager.Coins;
            int repBefore = economyManager.Reputation;
            int xpBefore = saveManager.CurrentSave.experience;

            phoneUI.SelectMissionTab(PhoneUIController.MissionTab.Historia);
            Button claimBtn = FindButtonByText("Cobrar");
            Assert.IsNotNull(claimBtn, "Debe existir boton Cobrar cuando la mision esta lista.");

            // Doble toque inmediato en el boton.
            claimBtn.onClick.Invoke();
            claimBtn.onClick.Invoke();

            Assert.IsTrue(active.isCompleted);
            Assert.AreEqual(coinsBefore + 1250, economyManager.Coins, "El oro debe sumarse exacto una sola vez.");
            Assert.AreEqual(repBefore + 7, economyManager.Reputation, "La reputacion debe sumarse exacta una sola vez.");
            Assert.AreEqual(xpBefore + 45, saveManager.CurrentSave.experience, "La XP debe sumarse exacta una sola vez.");
            Assert.IsTrue(trackerUI.IsRewardToastVisible, "QuestHUDTrackerUI debe mostrar el toast al cobrar.");
            Assert.IsTrue(trackerUI.rewardToastText != null && trackerUI.rewardToastText.text.Contains("Cobro Unico"),
                "El toast debe contener el titulo de la mision cobrada.");

            // Cerrar y volver a abrir el telefono en Misiones no debe volver a mostrar Cobrar ni pagar.
            phoneUI.TogglePhone();
            phoneUI.TogglePhone();
            phoneUI.SelectMissionTab(PhoneUIController.MissionTab.Historia);
            Assert.IsNull(FindButtonByText("Cobrar"), "Al reabrir el telefono no debe existir Cobrar para una mision ya cobrada.");
            phoneUI.SelectMissionTab(PhoneUIController.MissionTab.Hechas);
            Assert.IsNull(FindButtonByText("Cobrar"), "En la pestana Hechas tampoco debe haber Cobrar.");

            questManager.CompleteQuest(active);
            var anterior = new ActiveQuest { questData = active.questData, currentProgress = active.currentProgress };
            questManager.CompleteQuest(anterior);
            Assert.IsFalse(anterior.isCompleted, "Una referencia fuera de la lista no puede cobrar.");
            Assert.AreEqual(coinsBefore + 1250, economyManager.Coins);
            Assert.AreEqual(repBefore + 7, economyManager.Reputation);
        }

        [Test]
        public void SaveAndReload_PreservesClaimedAndInProgressQuests()
        {
            QuestSO claimedQuest = CreateQuest("qa_persist_claimed", "Cobrada", QuestType.ServeCustomers, "", 1, 500, 20, 3);
            claimedQuest.category = QuestCategory.Historia;
            QuestSO inProgressQuest = CreateQuest("qa_persist_progress", "En Curso", QuestType.CookDishes, "rec_completo_italiano", 5, 800, 30, 4);
            inProgressQuest.category = QuestCategory.Secundaria;

            questManager.allQuests = new List<QuestSO> { claimedQuest, inProgressQuest };
            questManager.ReloadQuestsFromSave();

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1, "customer:p1");
            GameEvents.TriggerQuestProgressMade(QuestType.CookDishes, "rec_completo_italiano", 3, "dish:p3");
            questManager.CompleteQuest(claimedQuest);

            int coinsAfterClaim = economyManager.Coins;
            int repAfterClaim = economyManager.Reputation;

            // Recargar en un QuestManager nuevo sobre el mismo SaveData.
            InvokeNonPublic(questManager, "OnDestroy");
            UnityEngine.Object.DestroyImmediate(questManager.gameObject);
            SetStaticAutoOrFieldNull(typeof(QuestManager), "Instance");

            var reloadedGO = Track(new GameObject("QA_MR_QuestManager_Reloaded"));
            reloadedGO.SetActive(false);
            questManager = reloadedGO.AddComponent<QuestManager>();
            questManager.allQuests = new List<QuestSO> { claimedQuest, inProgressQuest };
            questManager.activeQuests = new List<ActiveQuest>();
            InvokeNonPublic(questManager, "Awake");
            InvokeNonPublic(questManager, "Start");

            ActiveQuest reloadedClaimed = FindActive("qa_persist_claimed");
            ActiveQuest reloadedInProgress = FindActive("qa_persist_progress");

            Assert.IsNotNull(reloadedClaimed);
            Assert.IsTrue(reloadedClaimed.isCompleted, "La mision cobrada debe seguir cobrada tras recargar.");
            Assert.IsFalse(questManager.IsReadyToClaim(reloadedClaimed));

            Assert.IsNotNull(reloadedInProgress);
            Assert.IsFalse(reloadedInProgress.isCompleted);
            Assert.AreEqual(3, reloadedInProgress.currentProgress, "La mision en curso debe conservar su progreso exacto.");

            questManager.CompleteQuest(reloadedClaimed);
            Assert.AreEqual(coinsAfterClaim, economyManager.Coins);
            Assert.AreEqual(repAfterClaim, economyManager.Reputation);
        }

        [Test]
        public void HigherLevelQuests_DoNotAppearBeforeRequiredLevel_AndCityMissionsRemainLocked()
        {
            SetField(progressionManager, "currentLevel", 1);
            saveManager.CurrentSave.level = 1;

            QuestSO level1Quest = CreateQuest("qa_lvl1", "Nivel 1", QuestType.ServeCustomers, "", 2, 100, 10, 1);
            level1Quest.requiredLevel = 1;

            QuestSO level4Quest = CreateQuest("qa_lvl4", "Nivel 4", QuestType.CookDishes, "rec_pizza", 2, 400, 40, 2);
            level4Quest.requiredLevel = 4;

            QuestSO cityDaily = CreateQuest("daily_city_test", "Ciudad", QuestType.ImproveMerchantRelationship, "elena", 1, 300, 20, 1);
            cityDaily.category = QuestCategory.Diaria;
            cityDaily.requiredLevel = 1;

            QuestSO restaurantDaily = CreateQuest("daily_rest_test", "Restaurante", QuestType.ServeCustomers, "", 2, 300, 20, 1);
            restaurantDaily.category = QuestCategory.Diaria;
            restaurantDaily.requiredLevel = 1;

            CityAccessConfig.SetOverrideForTests(cityConfig); // Ciudad bloqueada por defecto
            Assert.IsTrue(PhoneUIController.IsCityAccessLockedForPhone(), "Las misiones de ciudad deben seguir bloqueadas.");

            questManager.allQuests = new List<QuestSO> { level1Quest, level4Quest, cityDaily, restaurantDaily };
            questManager.ReloadQuestsFromSave();

            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("qa_lvl4"), "Mision de nivel 4 debe estar bloqueada en nivel 1.");
            Assert.IsNull(FindActive("qa_lvl4"), "Mision de nivel 4 no debe activarse en nivel 1.");
            Assert.IsNull(FindActive("daily_city_test"), "Diaria ligada a la ciudad no debe sortearse con ciudad bloqueada.");
            Assert.IsNotNull(FindActive("daily_rest_test"), "Diaria del restaurante debe sortearse normal.");

            // Subir a nivel 4 desbloquea la mision de nivel 4.
            SetField(progressionManager, "currentLevel", 4);
            saveManager.CurrentSave.level = 4;
            GameEvents.TriggerLevelUp(4);

            Assert.IsNotNull(FindActive("qa_lvl4"), "Al alcanzar nivel 4 la mision debe activarse.");
        }

        [Test]
        public void ExpiredDailyQuestsAndDeliveredPhoneOrders_AreCleanedUp()
        {
            QuestSO day1Daily = CreateQuest("daily_day1", "Diaria Dia 1", QuestType.ServeCustomers, "", 2, 200, 10, 1);
            day1Daily.category = QuestCategory.Diaria;
            day1Daily.requiredLevel = 1;

            questManager.allQuests = new List<QuestSO> { day1Daily };
            questManager.EnsureDailyQuestsForDay(1, seedOverride: 10);
            Assert.IsNotNull(FindActive("daily_day1"));

            // Al cambiar al dia 2, las diarias expiradas del dia anterior se limpian antes del nuevo sorteo.
            questManager.allQuests = new List<QuestSO>();
            questManager.EnsureDailyQuestsForDay(2, seedOverride: 20);
            Assert.IsNull(FindActive("daily_day1"), "Las diarias expiradas del dia anterior deben limpiarse.");
            Assert.IsFalse(saveManager.CurrentSave.dailyBonusClaimedToday);

            // Pedidos entregados por telefono se limpian con ClearDeliveredOrders sin tocar los pendientes.
            saveManager.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_done",
                itemID = "ing_sal",
                quantity = 1,
                status = PhoneOrderStatus.Entregado
            });
            saveManager.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "ord_pending",
                itemID = "ing_tomate",
                quantity = 2,
                status = PhoneOrderStatus.EnCamino,
                availableAtUtc = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 60
            });

            int removed = shopService.ClearDeliveredOrders();
            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, saveManager.CurrentSave.phoneShopOrders.Count);
            Assert.AreEqual("ord_pending", saveManager.CurrentSave.phoneShopOrders[0].orderID);
        }

        private QuestSO CreateQuest(string id, string title, QuestType type, string targetID, int required, int coins, int xp, int rep)
        {
            QuestSO q = Track(ScriptableObject.CreateInstance<QuestSO>());
            q.questID = id;
            q.title = title;
            q.description = title;
            q.questType = type;
            q.targetID = targetID;
            q.requiredAmount = required;
            q.rewardCoins = coins;
            q.rewardXP = xp;
            q.rewardReputation = rep;
            q.requiredLevel = 1;
            q.category = QuestCategory.Secundaria;
            return q;
        }

        private ActiveQuest FindActive(string questID)
        {
            if (questManager == null || questManager.activeQuests == null) return null;
            return questManager.activeQuests.Find(q => q != null && q.questData != null && q.questData.questID == questID);
        }

        private Button FindButtonByText(string label)
        {
            Transform screenContent = GetField<Transform>(phoneUI, "screenContent");
            if (screenContent == null) return null;

            Button[] buttons = screenContent.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                Text txt = buttons[i].GetComponentInChildren<Text>(true);
                if (txt != null && string.Equals(txt.text, label, StringComparison.Ordinal))
                {
                    return buttons[i];
                }
            }
            return null;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void CleanupAllSingletons()
        {
            DestroyExisting<QuestHUDTrackerUI>();
            DestroyExisting<PhoneUIController>();
            DestroyExisting<PhoneShopService>();
            DestroyExisting<QuestManager>();
            DestroyExisting<InventoryManager>();
            DestroyExisting<ProgressionManager>();
            DestroyExisting<EconomyManager>();
            DestroyExisting<WorldClockManager>();
            DestroyExisting<SaveManager>();

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(EconomyManager), "_instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticAutoOrFieldNull(typeof(ProgressionManager), "Instance");
            SetStaticAutoOrFieldNull(typeof(InventoryManager), "Instance");
            SetStaticAutoOrFieldNull(typeof(QuestManager), "Instance");
            SetStaticAutoOrFieldNull(typeof(PhoneShopService), "Instance");
            SetStaticAutoOrFieldNull(typeof(QuestHUDTrackerUI), "Instance");
            SetStaticAutoOrFieldNull(typeof(WorldClockManager), "Instance");
        }

        private static void DestroyExisting<T>() where T : MonoBehaviour
        {
            foreach (T item in UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include))
            {
                if (item != null && item.gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(item.gameObject);
                }
            }
        }

        private static void InvokeNonPublic(object target, string methodName, params object[] args)
        {
            if (target == null) return;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, args != null && args.Length > 0 ? args : null);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo no encontrado: {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo no encontrado: {target.GetType().Name}.{fieldName}");
            return (T)field.GetValue(target);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetAutoProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
            else SetStaticField(type, $"<{propertyName}>k__BackingField", value);
        }

        private static void SetStaticAutoOrFieldNull(Type type, string propertyName)
        {
            SetAutoProperty(type, propertyName, null);
        }
    }
}
#endif
