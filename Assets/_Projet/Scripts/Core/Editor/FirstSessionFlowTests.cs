#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Prueba EditMode de primera sesión (VDC-L1-02):
    /// Save nuevo aislado en memoria (MockSaveManager R19, nunca toca villadelchef_save.json)
    /// -> TutorialManager completa los pasos del tutorial guiado (0..9 -> Completed)
    /// -> se activa story_01_abrir
    /// -> se simula su progreso hasta ListaParaCobrar
    /// -> se cobra la recompensa
    /// -> el jugador alcanza Nivel 2 y se habilita story_02_completo.
    /// </summary>
    [Category("VDC_L1_02_FIRST_SESSION")]
    public class FirstSessionFlowTests
    {
        /// <summary>
        /// Mock polimórfico de SaveManager en memoria según R19 de AGENTS.md.
        /// Mantiene base.currentSaveData en null para garantizar cero escritura a disco.
        /// </summary>
        internal class MockSaveManager : SaveManager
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

        private const string TutorialCompletedPrefKey = "VillaDelChef_TutorialCompleted";

        private GameObject saveObject;
        private GameObject progressionObject;
        private GameObject economyObject;
        private GameObject questObject;
        private GameObject tutorialObject;
        private GameObject inventoryObject;

        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private EconomyManager economyManager;
        private QuestManager questManager;
        private TutorialManager tutorialManager;
        private InventoryManager inventoryManager;

        private SaveManager previousSaveManager;
        private ProgressionManager previousProgressionManager;
        private EconomyManager previousEconomyManager;
        private QuestManager previousQuestManager;
        private TutorialManager previousTutorialManager;
        private InventoryManager previousInventoryManager;

        private bool hadOriginalTutorialPref;
        private int originalTutorialPrefValue;

        private readonly List<ScriptableObject> createdAssets = new List<ScriptableObject>();

        [SetUp]
        public void SetUp()
        {
            hadOriginalTutorialPref = PlayerPrefs.HasKey(TutorialCompletedPrefKey);
            originalTutorialPrefValue = PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0);
            PlayerPrefs.SetInt(TutorialCompletedPrefKey, 0);

            previousSaveManager = GetSingleton<SaveManager>(typeof(SaveManager), "_instance");
            previousProgressionManager = GetSingleton<ProgressionManager>(typeof(ProgressionManager), "Instance");
            previousEconomyManager = GetSingleton<EconomyManager>(typeof(EconomyManager), "Instance");
            previousQuestManager = GetSingleton<QuestManager>(typeof(QuestManager), "Instance");
            previousTutorialManager = GetSingleton<TutorialManager>(typeof(TutorialManager), "_instance");
            previousInventoryManager = GetSingleton<InventoryManager>(typeof(InventoryManager), "Instance");

            saveObject = new GameObject("L1_02_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateFreshNewGameSave();
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            progressionObject = new GameObject("L1_02_ProgressionManager");
            progressionManager = progressionObject.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);

            economyObject = new GameObject("L1_02_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "Instance", economyManager);

            inventoryObject = new GameObject("L1_02_InventoryManager");
            inventoryManager = inventoryObject.AddComponent<InventoryManager>();
            SetSingleton(typeof(InventoryManager), "Instance", inventoryManager);

            questObject = new GameObject("L1_02_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);

            tutorialObject = new GameObject("L1_02_TutorialManager");
            tutorialManager = tutorialObject.AddComponent<TutorialManager>();
            SetSingleton(typeof(TutorialManager), "_instance", tutorialManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (tutorialManager != null)
            {
                InvokePrivate(tutorialManager, "OnDestroy");
                tutorialManager = null;
            }

            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

            if (economyManager != null)
            {
                InvokePrivate(economyManager, "OnDestroy");
                economyManager = null;
            }

            DestroyImmediateSafe(ref tutorialObject);
            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref inventoryObject);
            DestroyImmediateSafe(ref economyObject);
            DestroyImmediateSafe(ref progressionObject);
            DestroyImmediateSafe(ref saveObject);

            mockSaveManager = null;
            progressionManager = null;
            inventoryManager = null;

            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();

            SetSingleton(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetSingleton(typeof(QuestManager), "Instance", previousQuestManager);
            SetSingleton(typeof(InventoryManager), "Instance", previousInventoryManager);
            SetSingleton(typeof(EconomyManager), "Instance", previousEconomyManager);
            SetSingleton(typeof(ProgressionManager), "Instance", previousProgressionManager);
            SetSingleton(typeof(SaveManager), "_instance", previousSaveManager);
            SaveManager.ClearSaveFilePathForTests();

            if (hadOriginalTutorialPref)
            {
                PlayerPrefs.SetInt(TutorialCompletedPrefKey, originalTutorialPrefValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);
            }
            PlayerPrefs.Save();
        }

        [Test]
        public void FirstSession_NewSave_TutorialEvents_Story01Claim_ReachesLevel2()
        {
            // Inicializar managers con la misma secuencia que una partida nueva en 02_Restaurant.
            InvokePrivate(progressionManager, "Start");
            InvokePrivate(economyManager, "Start");
            InvokePrivate(questManager, "Start");
            InvokePrivate(tutorialManager, "Start");

            Assert.AreSame(mockSaveManager, SaveManager.Instance,
                "SaveManager.Instance debe apuntar al mock aislado en memoria (R19).");
            Assert.AreEqual(1, progressionManager.CurrentLevel, "Una partida nueva debe iniciar en nivel 1.");
            Assert.AreEqual(0, progressionManager.CurrentExperience, "Una partida nueva debe iniciar con 0 XP.");
            Assert.AreEqual(TutorialStep.Bienvenida, tutorialManager.currentStep,
                "El tutorial debe iniciar en Bienvenida.");
            Assert.IsTrue(tutorialManager.isTutorialActive, "El tutorial debe iniciar activo en una partida nueva.");

            // Cargar receta real de nivel 1 para usar XP real del juego (rec_completo_italiano = 28 XP).
            RecipeSO starterRecipe = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            int dishXP = starterRecipe != null && starterRecipe.experienceReward > 0
                ? starterRecipe.experienceReward
                : 28;

            bool tutorialFinishedFired = false;
            tutorialManager.OnTutorialFinished += () => tutorialFinishedFired = true;

            // --- FASE 1: Completar los pasos del tutorial guiado (0..9 -> Completed) ---
            // Paso 0 -> 1: confirmar Bienvenida.
            tutorialManager.NextStepFromButton();
            Assert.AreEqual(TutorialStep.Moverse, tutorialManager.currentStep,
                "NextStepFromButton en Bienvenida debe avanzar a Moverse.");
            Assert.AreEqual((int)TutorialStep.Moverse, mockSaveManager.CurrentSave.tutorialStep);

            // Paso 1 -> 2: caminar 2 unidades.
            tutorialManager.ResetWalkTracking();
            Assert.IsFalse(tutorialManager.AccumulateWalkDistance(Vector3.zero));
            Assert.IsFalse(tutorialManager.AccumulateWalkDistance(new Vector3(0.9f, 0f, 0f)));
            Assert.IsFalse(tutorialManager.AccumulateWalkDistance(new Vector3(1.8f, 0f, 0f)));
            Assert.IsTrue(tutorialManager.AccumulateWalkDistance(new Vector3(2.2f, 0f, 0f)));
            tutorialManager.AdvanceStep(TutorialStep.AbrirRestaurante);
            Assert.AreEqual(TutorialStep.AbrirRestaurante, tutorialManager.currentStep);

            // Pasos 2..7: ciclo del primer cliente (abrir, tomar pedido, cocinar, retirar, servir, cobrar).
            Assert.AreEqual(TutorialStep.TomarPedido, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true, clienteEsperaPedido = true }));
            Assert.AreEqual(TutorialStep.CookFirstDish, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true, clienteEsperaPlato = true }));
            Assert.AreEqual(TutorialStep.RetirarPlato, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true, clienteEsperaPlato = true, platoCocinando = true }));
            Assert.AreEqual(TutorialStep.ServeCustomer, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true, clienteEsperaPlato = true, llevaPlato = true }));
            Assert.AreEqual(TutorialStep.CobrarCuenta, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true, comiendoOPidiendoCuenta = true }));

            tutorialManager.AdvanceStep(TutorialStep.CookFirstDish);
            GameEvents.TriggerCookingStarted(null, starterRecipe);
            progressionManager.AddExperience(dishXP);

            tutorialManager.AdvanceStep(TutorialStep.CobrarCuenta);

            // Un cliente insatisfecho NO debe avanzar el tutorial.
            GameEvents.TriggerCustomerServed(null, false);
            Assert.AreEqual(TutorialStep.CobrarCuenta, tutorialManager.currentStep,
                "Un servicio no satisfecho no debe avanzar el paso CobrarCuenta.");

            // Paso 7 -> 8: cliente satisfecho y pagado (+XP real de servicio).
            GameEvents.TriggerCustomerServed(null, true);
            progressionManager.AddExperience(dishXP);
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tutorialManager.currentStep,
                "OnCustomerServed(satisfied=true) debe avanzar a ComprarIngredientes.");

            // Paso 8 -> 9: compra por teléfono entregada con stock real.
            inventoryManager.AddItem("ing_tomate", 1);
            GameEvents.TriggerPhoneShopDelivered("ing_tomate", 1);
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tutorialManager.currentStep,
                "OnPhoneShopDelivered con stock debe avanzar a ExplainQuestsAndFinish.");

            // Paso 9 -> 10 (Completed): confirmar cierre del tutorial con Don Mateo.
            int coinsBeforeTutorialFinish = economyManager.Coins;
            tutorialManager.NextStepFromButton();
            Assert.IsTrue(tutorialFinishedFired, "Debe dispararse OnTutorialFinished al terminar el paso final.");
            Assert.AreEqual(TutorialStep.Completed, tutorialManager.currentStep);
            Assert.IsFalse(tutorialManager.isTutorialActive);
            Assert.IsTrue(mockSaveManager.CurrentSave.tutorialCompleted,
                "El guardado aislado debe persistir tutorialCompleted = true.");
            Assert.AreEqual(coinsBeforeTutorialFinish + 15000, economyManager.Coins,
                "Completar el tutorial debe otorgar +15.000 monedas.");

            // --- FASE 2: Verificar activación de story_01_abrir ---
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01_abrir"),
                "Tras completar el tutorial, story_01_abrir debe quedar Activa.");
            QuestSO nextObjective = questManager.GetNextObjective();
            Assert.IsNotNull(nextObjective, "GetNextObjective() no debe ser null tras el tutorial.");
            Assert.AreEqual("story_01_abrir", nextObjective.questID,
                "story_01_abrir debe ser el próximo objetivo de Historia.");
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("story_02_completo"),
                "story_02_completo debe permanecer Bloqueada hasta cobrar story_01_abrir.");

            ActiveQuest story01Active = questManager.activeQuests.Find(
                q => q != null && q.questData != null && q.questData.questID == "story_01_abrir");
            Assert.IsNotNull(story01Active, "story_01_abrir debe estar presente en activeQuests.");
            QuestSO story01 = story01Active.questData;
            int requiredServices = Mathf.Max(1, story01.requiredAmount);

            // --- FASE 3: Simular progreso de story_01_abrir hasta ListaParaCobrar ---
            bool readyToClaimFired = false;
            bool questCompletedFired = false;
            bool rewardClaimedFired = false;
            int levelUpReceived = 0;
            int saveLevelDuringLevelUp = 0;

            Action<QuestSO> onReady = q => { if (q != null && q.questID == "story_01_abrir") readyToClaimFired = true; };
            Action<QuestSO> onCompleted = q => { if (q != null && q.questID == "story_01_abrir") questCompletedFired = true; };
            Action<QuestSO> onClaimed = q => { if (q != null && q.questID == "story_01_abrir") rewardClaimedFired = true; };
            Action<int> onLevelUp = lvl =>
            {
                levelUpReceived = lvl;
                saveLevelDuringLevelUp = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
                    ? SaveManager.Instance.CurrentSave.level
                    : 0;
            };

            GameEvents.OnQuestReadyToClaim += onReady;
            GameEvents.OnQuestCompleted += onCompleted;
            QuestManager.OnQuestRewardClaimed += onClaimed;
            GameEvents.OnLevelUp += onLevelUp;

            try
            {
                for (int i = 0; i < requiredServices; i++)
                {
                    GameEvents.TriggerCustomerServed(null, true);
                    GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, string.Empty, 1, $"first_session_customer_{i}");
                    economyManager.AddExperience(dishXP);
                }

                Assert.IsTrue(readyToClaimFired, "story_01_abrir debe emitir OnQuestReadyToClaim al alcanzar 3/3.");
                Assert.AreEqual(QuestState.ListaParaCobrar, questManager.GetQuestState("story_01_abrir"),
                    "story_01_abrir debe quedar en estado ListaParaCobrar antes del cobro explícito.");
                Assert.IsFalse(story01Active.isCompleted,
                    "story_01_abrir no debe auto-completarse sin cobro explícito.");
                Assert.AreEqual(1, progressionManager.CurrentLevel,
                    "Antes de cobrar story_01_abrir el jugador debe seguir en nivel 1 (165/180 XP).");

                // --- FASE 4: Cobrar story_01_abrir y alcanzar Nivel 2 ---
                int coinsBeforeClaim = economyManager.Coins;
                int repBeforeClaim = economyManager.Reputation;

                questManager.CompleteQuest(story01Active);

                Assert.IsTrue(questCompletedFired, "Debe emitirse OnQuestCompleted al cobrar story_01_abrir.");
                Assert.IsTrue(rewardClaimedFired, "Debe emitirse QuestManager.OnQuestRewardClaimed al cobrar story_01_abrir.");
                Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("story_01_abrir"),
                    "story_01_abrir debe quedar Completada tras el cobro.");
                Assert.AreEqual(coinsBeforeClaim + story01.rewardCoins, economyManager.Coins,
                    "El cobro debe acreditar las monedas de recompensa de story_01_abrir.");
                Assert.AreEqual(repBeforeClaim + story01.rewardReputation, economyManager.Reputation,
                    "El cobro debe acreditar la reputación de recompensa de story_01_abrir.");

                // Verificar llegada a Nivel 2 y consistencia del save durante OnLevelUp.
                Assert.AreEqual(2, progressionManager.CurrentLevel,
                    "Tras el tutorial, los 3 servicios y el cobro de story_01_abrir el jugador debe alcanzar Nivel 2.");
                Assert.AreEqual(2, levelUpReceived, "Debe dispararse GameEvents.OnLevelUp(2).");
                Assert.AreEqual(2, saveLevelDuringLevelUp,
                    "SaveData.level ya debe reflejar nivel 2 cuando se invocan los suscriptores de OnLevelUp.");
                Assert.AreEqual(2, mockSaveManager.CurrentSave.level,
                    "El guardado aislado en memoria debe persistir level = 2.");
                Assert.GreaterOrEqual(mockSaveManager.CurrentSave.experience, 0);

                // Verificar continuidad de campaña: story_02_completo se activa como siguiente objetivo.
                Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_02_completo"),
                    "Al cobrar story_01_abrir debe activarse automáticamente story_02_completo.");
                QuestSO nextAfterClaim = questManager.GetNextObjective();
                Assert.IsNotNull(nextAfterClaim);
                Assert.AreEqual("story_02_completo", nextAfterClaim.questID,
                    "story_02_completo debe pasar a ser el nuevo próximo objetivo.");

                // Verificar persistencia aislada en el mock R19.
                Assert.Greater(mockSaveManager.MarkDirtyCallCount, 0,
                    "El flujo debe marcar el guardado aislado como dirty.");
                QuestSaveData savedStory01 = mockSaveManager.CurrentSave.quests.Find(q => q.questID == "story_01_abrir");
                Assert.IsNotNull(savedStory01, "story_01_abrir debe persistirse en SaveData.quests.");
                Assert.IsTrue(savedStory01.isCompleted, "story_01_abrir debe quedar guardada como completada.");
            }
            finally
            {
                GameEvents.OnQuestReadyToClaim -= onReady;
                GameEvents.OnQuestCompleted -= onCompleted;
                QuestManager.OnQuestRewardClaimed -= onClaimed;
                GameEvents.OnLevelUp -= onLevelUp;
            }
        }

        [Test]
        public void TutorialReward_UsesCoinSourceRecompensa_AndDoesNotAdvanceEarnCoinsQuests()
        {
            QuestSO earnQuest = ScriptableObject.CreateInstance<QuestSO>();
            earnQuest.questID = "test_earn_coins_l1_02";
            earnQuest.title = "Gana monedas";
            earnQuest.questType = QuestType.EarnCoins;
            earnQuest.requiredAmount = 1000;
            earnQuest.category = QuestCategory.Secundaria;
            earnQuest.requiredLevel = 1;
            createdAssets.Add(earnQuest);

            questManager.allQuests = new List<QuestSO> { earnQuest };
            InvokePrivate(progressionManager, "Start");
            InvokePrivate(economyManager, "Start");
            InvokePrivate(questManager, "Start");
            InvokePrivate(tutorialManager, "Start");

            int coinsBefore = economyManager.Coins;
            tutorialManager.SkipTutorial();

            Assert.AreEqual(coinsBefore + 15000, economyManager.Coins,
                "La recompensa del tutorial (+15.000) debe acreditarse.");
            ActiveQuest activeEarn = questManager.activeQuests.Find(
                q => q != null && q.questData != null && q.questData.questID == earnQuest.questID);
            Assert.IsNotNull(activeEarn);
            Assert.AreEqual(0, activeEarn.currentProgress,
                "La recompensa del tutorial usa CoinSource.Recompensa y no debe avanzar misiones EarnCoins.");
        }

        [Test]
        public void LevelUpEvent_ExposesUpdatedSaveLevel_ToSubscribers()
        {
            InvokePrivate(progressionManager, "Start");

            int observedSaveLevel = 0;
            int observedSaveXP = -1;
            Action<int> onLevelUp = _ =>
            {
                observedSaveLevel = SaveManager.Instance.CurrentSave.level;
                observedSaveXP = SaveManager.Instance.CurrentSave.experience;
            };

            GameEvents.OnLevelUp += onLevelUp;
            try
            {
                int xpNeeded = progressionManager.GetExperienceRequiredForLevel(1);
                progressionManager.AddExperience(xpNeeded + 15);

                Assert.AreEqual(2, progressionManager.CurrentLevel);
                Assert.AreEqual(2, observedSaveLevel,
                    "SaveData.level debe estar sincronizado antes de disparar OnLevelUp.");
                Assert.AreEqual(15, observedSaveXP,
                    "SaveData.experience debe reflejar el excedente antes de disparar OnLevelUp.");
            }
            finally
            {
                GameEvents.OnLevelUp -= onLevelUp;
            }
        }

        internal static SaveData CreateFreshNewGameSave()
        {
            return new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                experience = 0,
                coins = ChileEconomyPrices.InitialWorkingCapital,
                reputation = 10,
                tutorialStep = 0,
                tutorialCompleted = false,
                quests = new List<QuestSaveData>(),
                dailyQuestIDs = new List<string>(),
                dailyCompletedQuestIDs = new List<string>()
            };
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
                go = null;
            }
        }

        internal static T GetSingleton<T>(Type type, string memberName) where T : class
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null) return field.GetValue(null) as T;

            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanRead) return prop.GetValue(null) as T;

            return null;
        }

        internal static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(target, args);
        }
    }
}
#endif
