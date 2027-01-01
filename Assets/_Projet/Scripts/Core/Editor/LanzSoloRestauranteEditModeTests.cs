#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// LANZ_SOLO_RESTAURANTE (2026-12-17): lanzamiento con la ciudad 05_Vicuna bloqueada.
    /// Cubre el acceso configurable de la puerta (CityAccessConfig), la aceptación de arcos
    /// de mercader desde la app Misiones del teléfono y el sorteo de diarias de cosecha
    /// sin huerto (exp_crops).
    /// Usa el mock polimórfico R19 de SaveManager: nunca toca el guardado real.
    /// </summary>
    [Category("LANZ_SOLO_RESTAURANTE")]
    public class LanzSoloRestauranteEditModeTests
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

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private GameObject saveGO;
        private GameObject progressionGO;
        private GameObject questGO;
        private GameObject phoneGO;
        private GameObject tutorialGO;

        private MockSaveManager save;
        private ProgressionManager progression;
        private QuestManager questMgr;
        private PhoneUIController phone;
        private CityAccessConfig config;
        private ExpansionManager previousExpansionManager;
        private TutorialManager previousTutorialManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        [SetUp]
        public void SetUp()
        {
            ShopTransitionManager.ResetTransitionStateForTests();

            // Aislamiento: otras suites pueden dejar QuestHUDTrackerUI.Instance apuntando
            // a un objeto ya destruido (falso null de Unity). Se limpia solo en ese caso.
            ResetDestroyedTrackerSingleton();

            // Aislamiento de estáticos leídos por el huerto y la puerta: no heredar de otra suite.
            previousExpansionManager = ExpansionManager.Instance;
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", null);
            previousTutorialManager = TutorialManager.Instance;
            SetStaticField(typeof(TutorialManager), "_instance", null);

            saveGO = new GameObject("Lanz_Test_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 1, gameDay = 1, currentDay = 1 };
            save.CurrentSave.NormalizeCollections();
            SetStaticField(typeof(SaveManager), "_instance", save);

            progressionGO = new GameObject("Lanz_Test_Progression");
            progression = progressionGO.AddComponent<ProgressionManager>();
            SetPrivateField(progression, "currentLevel", 1);
            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", progression);

            questGO = new GameObject("Lanz_Test_QuestManager");
            questMgr = questGO.AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            questMgr.merchantRelationships = new Dictionary<string, int>();
            questMgr.merchantStoryChapters = new Dictionary<string, int>();
            SetStaticPropertyOrField(typeof(QuestManager), "Instance", questMgr);

            phoneGO = new GameObject("Lanz_Test_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();

            config = ScriptableObject.CreateInstance<CityAccessConfig>();
            config.mode = CityAccessMode.Bloqueada; // cada prueba abre lo que necesita
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            ShopTransitionManager.ResetTransitionStateForTests();
            // No exportar a otras suites un singleton fantasma creado por las pruebas.
            ResetDestroyedTrackerSingleton();

            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }

            if (phone != null)
            {
                InvokePrivate(phone, "OnDestroy");
                phone = null;
            }
            DestroyImmediateSafe(ref phoneGO);

            SetStaticPropertyOrField(typeof(QuestManager), "Instance", null);
            DestroyImmediateSafe(ref questGO);

            DestroyImmediateSafe(ref tutorialGO);
            SetStaticField(typeof(TutorialManager), "_instance", previousTutorialManager);
            previousTutorialManager = null;

            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", previousExpansionManager);
            previousExpansionManager = null;

            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", null);
            DestroyImmediateSafe(ref progressionGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            DestroyImmediateSafe(ref saveGO);

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null) Object.DestroyImmediate(createdQuests[i]);
            }
            createdQuests.Clear();

            save = null;
            progression = null;
        }

        // ------------------------------------------------------------------
        // 1. Puerta del restaurante con acceso a ciudad configurable
        // ------------------------------------------------------------------

        [Test]
        public void ExitDoor_BlockedByCityAccess_EvenWhenTutorialCompleted()
        {
            CreateCompletedTutorial();

            // Modo Bloqueada: el interruptor sigue disponible aunque el defecto sea PorNivel 5.
            CityAccessConfig.SetOverrideForTests(config);

            var doorGO = new GameObject("Lanz_Test_ExitDoor");
            RestaurantExitDoorTrigger door = doorGO.AddComponent<RestaurantExitDoorTrigger>();
            try
            {
                Assert.IsTrue(RestaurantExitDoorTrigger.IsExitAllowedByTutorial(),
                    "El tutorial completado debe seguir permitiendo la salida según la regla original.");

                Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string reason),
                    "Con la ciudad bloqueada la salida debe denegarse aunque el tutorial esté completo.");
                Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, reason);
                Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, door.InteractionPrompt);

                Assert.IsFalse(door.TryExitToVicuna(out string blockedReason),
                    "TryExitToVicuna debe retornar false con la ciudad bloqueada.");
                Assert.AreEqual(CityAccessConfig.DefaultBlockedMessage, blockedReason);
            }
            finally
            {
                Object.DestroyImmediate(doorGO);
            }
        }

        [Test]
        public void ExitDoor_ByLevel_OpensWhenPlayerReachesRequiredLevel()
        {
            CreateCompletedTutorial();
            config.mode = CityAccessMode.PorNivel;
            config.requiredLevel = 3;
            config.blockedMessage = "Vicuña abre en nivel 3";
            CityAccessConfig.SetOverrideForTests(config);

            SetPlayerLevel(2);
            Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string lockedReason),
                "En nivel 2 con requiredLevel 3 la ciudad debe seguir bloqueada.");
            Assert.AreEqual("Vicuña abre en nivel 3", lockedReason);

            SetPlayerLevel(3);
            Assert.IsTrue(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string allowedReason),
                "Al alcanzar el nivel mínimo la ciudad debe abrirse.");
            Assert.IsEmpty(allowedReason);
        }

        [Test]
        public void ExitDoor_OpenMode_KeepsOriginalTutorialGate()
        {
            CreateCompletedTutorial();
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);

            Assert.IsTrue(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string reason));
            Assert.IsEmpty(reason);

            // El bloqueo por tutorial se conserva por delante del modo de ciudad.
            TutorialManager tutorial = tutorialGO.GetComponent<TutorialManager>();
            tutorial.isTutorialActive = true;
            tutorial.currentStep = TutorialStep.CookFirstDish;

            Assert.IsFalse(RestaurantExitDoorTrigger.IsCityAccessAllowed(out string tutorialReason));
            Assert.AreEqual(RestaurantExitDoorTrigger.TutorialBlockedMessage, tutorialReason);
        }

        // ------------------------------------------------------------------
        // 2. Arcos de comerciantes aceptables desde el teléfono
        // ------------------------------------------------------------------

        [TestCase("bruno_03", "rec_churrasco_italiano", 4)]
        [TestCase("amelia_02", "rec_cazuela_pollo", 8)]
        [TestCase("marina_03", "rec_pescado_frito", 7)]
        public void ArcQuest_PhoneShowsRecipeLevelBeforeAcceptance(string id, string target, int level)
        {
            CityAccessConfig.SetOverrideForTests(config);
            var quest = CreateArcQuest("quest_" + id, id, id.Split('_')[0], 1);
            quest.questType = QuestType.CookDishes;
            quest.targetID = target;
            questMgr.allQuests = new List<QuestSO> { quest };
            SetPlayerLevel(level - 1);
            Assert.IsFalse(questMgr.AcceptArcQuest(quest));
            Assert.IsFalse(questMgr.CanAcceptArcQuest(quest, out string reason));
            string label = $"Disponible en nivel {level}";
            Assert.AreEqual(label, VendorUI.FormatArcLockReason(quest, reason, out _));

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            var content = GetPrivateField<RectTransform>(phone, "screenContent");
            var card = FindDescendant(content, "QuestOffer_" + quest.questID);
            Assert.IsNotNull(card);
            StringAssert.Contains(label, FindDescendant(card, "OfferLockReason").GetComponent<Text>().text);
            Assert.IsNull(FindDescendant(card, "PillBtn_Aceptar"));

            SetPlayerLevel(level);
            Assert.IsTrue(questMgr.CanAcceptArcQuest(quest, out _));
            quest.requiredLevel = level + 1;
            Assert.IsFalse(questMgr.CanAcceptArcQuest(quest, out _));
        }

        [Test]
        public void RestaurantHistory_ShowsLevelButCannotBeAcceptedEarly()
        {
            CityAccessConfig.SetOverrideForTests(config);
            var quest = Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_01");
            var recipe = Resources.Load<RecipeSO>("Recipes/rec_humitas");
            var preview = Resources.Load<QuestSO>("Quests/HistoriasRestaurante/quest_hist_20");
            questMgr.allQuests.AddRange(new[] { quest, preview });
            SetPlayerLevel(2);
            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            var screen = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(FindDescendant(screen, "QuestOffer_" + preview.questID));
            SetPlayerLevel(recipe.unlockLevel - 1);
            Assert.IsFalse(questMgr.AcceptArcQuest(quest));
            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            var content = GetPrivateField<RectTransform>(phone, "screenContent");
            var locked = FindDescendant(content, "QuestOffer_" + quest.questID);
            Assert.IsNotNull(locked);
            Assert.IsNull(FindDescendant(locked, "PillBtn_Aceptar"));
            StringAssert.Contains("nivel " + recipe.unlockLevel,
                FindDescendant(locked, "OfferLockReason").GetComponent<Text>().text);
            SetPlayerLevel(recipe.unlockLevel);
            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(FindDescendant(content, "QuestOffer_" + quest.questID));
            Assert.IsTrue(questMgr.AcceptArcQuest(quest));
        }

        [Test]
        public void ArcQuest_CanBeAcceptedFromPhoneMissions_WhenCityLocked()
        {
            CityAccessConfig.SetOverrideForTests(config); // Bloqueada

            QuestSO elena01 = CreateArcQuest("quest_elena_01", "La caja justa", "elena", requiredLevel: 1);
            QuestSO elena02 = CreateArcQuest("quest_elena_02", "Antes de que se eche a perder", "elena", requiredLevel: 2);
            questMgr.allQuests = new List<QuestSO> { elena01, elena02 };

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);

            Transform offerCard = FindDescendant(screenContent, "QuestOffer_quest_elena_01");
            Assert.IsNotNull(offerCard,
                "Con la ciudad bloqueada la pestaña Comerciantes debe ofrecer el primer encargo del arco.");
            Assert.IsNull(FindDescendant(screenContent, "QuestOffer_quest_elena_02"),
                "El segundo encargo no debe ofrecerse hasta cerrar el primero (CanAcceptArcQuest).");

            Transform acceptButton = FindDescendant(offerCard, "PillBtn_Aceptar");
            Assert.IsNotNull(acceptButton, "La oferta debe tener botón Aceptar.");
            Button button = acceptButton.GetComponent<Button>();
            Assert.IsNotNull(button);
            button.onClick.Invoke();

            Assert.IsTrue(questMgr.IsArcQuestAccepted("quest_elena_01"),
                "El encargo debe quedar aceptado desde el teléfono, sin entrar a la ciudad.");
            ActiveQuest active = questMgr.GetActiveArcQuest("elena");
            Assert.IsNotNull(active);
            Assert.IsTrue(active.isAccepted);
        }

        [Test]
        public void ArcQuest_AcceptAfterTrackerDestroyed_DoesNotThrow()
        {
            CityAccessConfig.SetOverrideForTests(config); // Bloqueada

            QuestSO elena01 = CreateArcQuest("quest_elena_01", "La caja justa", "elena", requiredLevel: 1);
            questMgr.allQuests = new List<QuestSO> { elena01 };

            // Reproduce el singleton "fantasma": Instance apunta a un tracker ya destruido
            // (falso null de Unity, que `?.` no detecta). El GO se crea inactivo para que
            // Awake no compita con un tracker vivo que hubiera quedado de otra suite.
            var staleTrackerGO = new GameObject("Lanz_Test_StaleTracker", typeof(RectTransform));
            staleTrackerGO.SetActive(false);
            QuestHUDTrackerUI staleTracker = staleTrackerGO.AddComponent<QuestHUDTrackerUI>();
            Object.DestroyImmediate(staleTrackerGO);
            SetStaticPropertyOrField(typeof(QuestHUDTrackerUI), "Instance", staleTracker);

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform offerCard = FindDescendant(screenContent, "QuestOffer_quest_elena_01");
            Assert.IsNotNull(offerCard);

            Transform acceptButton = FindDescendant(offerCard, "PillBtn_Aceptar");
            Assert.IsNotNull(acceptButton);
            Button button = acceptButton.GetComponent<Button>();
            Assert.IsNotNull(button);

            Assert.DoesNotThrow(() => button.onClick.Invoke(),
                "El teléfono no debe invocar RefreshDisplay sobre un QuestHUDTrackerUI destruido.");
            Assert.IsTrue(questMgr.IsArcQuestAccepted("quest_elena_01"));
        }

        [Test]
        public void ArcQuest_OfferHidden_WhenCityOpen()
        {
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);

            QuestSO elena01 = CreateArcQuest("quest_elena_01", "La caja justa", "elena", requiredLevel: 1);
            questMgr.allQuests = new List<QuestSO> { elena01 };

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");

            Assert.IsNull(FindDescendant(screenContent, "QuestOffer_quest_elena_01"),
                "Con la ciudad abierta se mantiene el flujo actual (aceptar en el puesto del mercader).");
        }

        // ------------------------------------------------------------------
        // 3. Diarias de cosecha sin huerto
        // ------------------------------------------------------------------

        [Test]
        public void HarvestDaily_NotDrawn_UntilCropsExpansionUnlocked()
        {
            List<QuestSO> pool = CreateDailyPool12();

            for (int day = 1; day <= 40; day++)
            {
                var draw = QuestManager.SelectDailyQuests(
                    pool, playerLevel: 5, seed: QuestManager.ComputeDailySeed(day),
                    count: 3, cropsExpansionUnlocked: false);
                Assert.AreEqual(3, draw.Count);
                foreach (QuestSO quest in draw)
                {
                    Assert.IsFalse(QuestManager.IsHarvestDailyQuest(quest),
                        "Sin huerto no debe sortearse una diaria de cosecha: " + quest.questID);
                }
            }

            bool sawHarvest = false;
            for (int day = 1; day <= 40 && !sawHarvest; day++)
            {
                var draw = QuestManager.SelectDailyQuests(
                    pool, playerLevel: 5, seed: QuestManager.ComputeDailySeed(day),
                    count: 3, cropsExpansionUnlocked: true);
                foreach (QuestSO quest in draw)
                {
                    if (quest.questType == QuestType.HarvestCrops) sawHarvest = true;
                }
            }
            Assert.IsTrue(sawHarvest,
                "Con el huerto desbloqueado el sorteo debe poder incluir diarias de cosecha.");
        }

        [Test]
        public void EnsureDailyQuestsForDay_SkipsHarvestDailies_WhileCropsLocked()
        {
            questMgr.allQuests = CreateDailyPool12();
            SaveData current = save.CurrentSave;
            current.unlockedExpansions.Clear();

            var rolled = questMgr.EnsureDailyQuestsForDay(1, seedOverride: 777);
            Assert.AreEqual(3, rolled.Count);
            foreach (QuestSO quest in rolled)
            {
                Assert.IsFalse(QuestManager.IsHarvestDailyQuest(quest),
                    "EnsureDailyQuestsForDay no debe sortear cosechas sin exp_crops: " + quest.questID);
            }
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private TutorialManager CreateCompletedTutorial()
        {
            if (tutorialGO == null)
            {
                tutorialGO = new GameObject("Lanz_Test_TutorialManager");
            }
            TutorialManager tutorial = tutorialGO.AddComponent<TutorialManager>();
            tutorial.isTutorialActive = false;
            tutorial.currentStep = TutorialStep.Completed;
            return tutorial;
        }

        private void SetPlayerLevel(int level)
        {
            save.CurrentSave.level = level;
            if (progression != null)
            {
                SetPrivateField(progression, "currentLevel", level);
            }
        }

        private QuestSO CreateArcQuest(string id, string title, string merchantID, int requiredLevel)
        {
            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = title;
            quest.description = "Encargo de " + merchantID + ": " + title;
            quest.category = QuestCategory.Comerciante;
            quest.questType = QuestType.CollectIngredients;
            quest.targetID = "ing_lettuce";
            quest.requiredAmount = 3;
            quest.requiredLevel = requiredLevel;
            quest.rewardCoins = 1000;
            quest.rewardXP = 30;
            quest.relationshipChange = 1;
            quest.merchantID = merchantID;
            quest.storySpeakerName = merchantID;
            quest.isPartOfArc = true;
            quest.parentArc = true;
            quest.parentArcID = merchantID;
            createdQuests.Add(quest);
            return quest;
        }

        private List<QuestSO> CreateDailyPool12()
        {
            var pool = new List<QuestSO>
            {
                CreateDailyQuest("daily_01_serve_3", QuestType.ServeCustomers, requiredLevel: 1),
                CreateDailyQuest("daily_02_earn_5000", QuestType.EarnCoins, requiredLevel: 1),
                CreateDailyQuest("daily_03_cook_completo", QuestType.CookDishes, requiredLevel: 1),
                CreateDailyQuest("daily_04_cook_pan", QuestType.CookDishes, requiredLevel: 1),
                CreateDailyQuest("daily_05_harvest_tomate", QuestType.HarvestCrops, requiredLevel: 1),
                CreateDailyQuest("daily_06_cook_ensalada", QuestType.CookDishes, requiredLevel: 1),
                CreateDailyQuest("daily_07_serve_6", QuestType.ServeCustomers, requiredLevel: 2),
                CreateDailyQuest("daily_08_cook_sopaipillas", QuestType.CookDishes, requiredLevel: 3),
                CreateDailyQuest("daily_09_harvest_any", QuestType.HarvestCrops, requiredLevel: 2),
                CreateDailyQuest("daily_10_cook_ave_palta", QuestType.CookDishes, requiredLevel: 3),
                CreateDailyQuest("daily_11_earn_15000", QuestType.EarnCoins, requiredLevel: 4),
                CreateDailyQuest("daily_12_serve_10", QuestType.ServeCustomers, requiredLevel: 5)
            };
            return pool;
        }

        private QuestSO CreateDailyQuest(string id, QuestType type, int requiredLevel)
        {
            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = id;
            quest.category = QuestCategory.Diaria;
            quest.questType = type;
            quest.requiredLevel = requiredLevel;
            quest.requiredAmount = 3;
            quest.rewardCoins = 100;
            quest.rewardXP = 20;
            createdQuests.Add(quest);
            return quest;
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendant(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) as T : null;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) field.SetValue(target, value);
        }

        /// <summary>
        /// Limpia un singleton de Unity que quedó apuntando a un objeto destruido.
        /// <c>Instance == null</c> ya usa el operador de Unity; solo se borra la referencia
        /// cuando el objeto ya no existe (falso null de C#), sin tocar un tracker vivo.
        /// </summary>
        private static void ResetDestroyedTrackerSingleton()
        {
            QuestHUDTrackerUI tracker = QuestHUDTrackerUI.Instance;
            if (ReferenceEquals(tracker, null) || tracker != null) return;
            SetStaticPropertyOrField(typeof(QuestHUDTrackerUI), "Instance", null);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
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
                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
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
