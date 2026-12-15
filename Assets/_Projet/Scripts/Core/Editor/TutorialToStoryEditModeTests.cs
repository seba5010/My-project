#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para VDC-L2-06:
    /// verifica que al completar el tutorial (paso final o salto) se recargan las misiones
    /// y story_01_abrir queda Activa, que los textos del tutorial usan Don Mateo y que
    /// TutorialUI respeta R14 y la higiene de raycasts del punto 20 de AGENTS.md.
    /// </summary>
    [Category("VDC_L2_TUTORIAL_TO_STORY")]
    public class TutorialToStoryEditModeTests
    {
        /// <summary>
        /// Mock polimórfico de SaveManager en memoria según R19 de AGENTS.md.
        /// No escribe ni corrompe el archivo real villadelchef_save.json.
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

        private const string TutorialCompletedPrefKey = "VillaDelChef_TutorialCompleted";

        private GameObject saveObject;
        private GameObject progressionObject;
        private GameObject questObject;
        private GameObject tutorialObject;
        private GameObject uiCanvasObject;
        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private QuestManager questManager;
        private TutorialManager tutorialManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        private bool hadOriginalTutorialPref;
        private int originalTutorialPrefValue;

        [SetUp]
        public void SetUp()
        {
            hadOriginalTutorialPref = PlayerPrefs.HasKey(TutorialCompletedPrefKey);
            originalTutorialPrefValue = PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0);
            PlayerPrefs.SetInt(TutorialCompletedPrefKey, 0);

            CleanupSceneObjects();

            saveObject = new GameObject("L2_06_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave();
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            progressionObject = new GameObject("L2_06_ProgressionManager");
            progressionManager = progressionObject.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);

            questObject = new GameObject("L2_06_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);

            tutorialObject = new GameObject("L2_06_TutorialManager");
            tutorialManager = tutorialObject.AddComponent<TutorialManager>();
            SetSingleton(typeof(TutorialManager), "_instance", tutorialManager);
        }

        [TearDown]
        public void TearDown()
        {
            CleanupSceneObjects();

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
        public void CompletingLastStep_ReloadsQuestsAndActivatesStory01Abrir()
        {
            QuestSO story01 = CreateStory01Quest();
            questManager.allQuests = new List<QuestSO> { story01 };
            questManager.activeQuests = new List<ActiveQuest>();

            tutorialManager.currentStep = TutorialStep.ExplainQuestsAndFinish;
            tutorialManager.isTutorialActive = true;

            bool finishedEventFired = false;
            QuestState stateDuringFinishedEvent = QuestState.Bloqueada;
            tutorialManager.OnTutorialFinished += () =>
            {
                finishedEventFired = true;
                stateDuringFinishedEvent = questManager.GetQuestState("story_01_abrir");
            };

            tutorialManager.NextStepFromButton();

            Assert.IsTrue(finishedEventFired, "Debe dispararse OnTutorialFinished al completar el último paso.");
            Assert.AreEqual(TutorialStep.Completed, tutorialManager.currentStep);
            Assert.IsFalse(tutorialManager.isTutorialActive);
            Assert.IsTrue(mockSaveManager.CurrentSave.tutorialCompleted,
                "El mock R19 debe registrar tutorialCompleted = true.");
            Assert.AreEqual((int)TutorialStep.Completed, mockSaveManager.CurrentSave.tutorialStep);
            Assert.AreEqual(QuestState.Activa, stateDuringFinishedEvent,
                "story_01_abrir ya debe estar Activa cuando se dispara OnTutorialFinished.");
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01_abrir"),
                "Al completar el tutorial, story_01_abrir debe quedar Activa.");
            Assert.AreSame(story01, questManager.GetNextObjective(),
                "story_01_abrir debe quedar como el próximo objetivo de Historia.");
        }

        [Test]
        public void SkipTutorial_ReloadsQuestsAndActivatesStory01Abrir()
        {
            QuestSO story01 = CreateStory01Quest();
            questManager.allQuests = new List<QuestSO> { story01 };
            questManager.activeQuests = new List<ActiveQuest>();

            tutorialManager.currentStep = TutorialStep.HarvestFirstCrop;
            tutorialManager.isTutorialActive = true;

            tutorialManager.SkipTutorial();

            Assert.AreEqual(TutorialStep.Completed, tutorialManager.currentStep);
            Assert.IsFalse(tutorialManager.isTutorialActive);
            Assert.IsTrue(mockSaveManager.CurrentSave.tutorialCompleted);
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01_abrir"),
                "Al saltar el tutorial, story_01_abrir también debe quedar Activa.");
        }

        [Test]
        public void TutorialTexts_UseDonMateoAndNeverChefMatias()
        {
            var messagesByStep = new Dictionary<TutorialStep, string>();
            tutorialManager.OnTutorialStepChanged += (step, msg) => messagesByStep[step] = msg ?? string.Empty;
            tutorialManager.isTutorialActive = true;

            TutorialStep[] steps =
            {
                TutorialStep.HarvestFirstCrop,
                TutorialStep.CookFirstDish,
                TutorialStep.ServeCustomer,
                TutorialStep.ExplainMarketAndFarming,
                TutorialStep.ExplainQuestsAndFinish
            };

            foreach (TutorialStep step in steps)
            {
                tutorialManager.currentStep = step;
                tutorialManager.TriggerCurrentStepMessage();

                Assert.IsTrue(messagesByStep.TryGetValue(step, out string msg), $"Falta mensaje para {step}.");
                Assert.IsFalse(msg.IndexOf("Matías", StringComparison.OrdinalIgnoreCase) >= 0,
                    $"El paso {step} no debe mencionar a Matías.");
                Assert.IsFalse(msg.IndexOf("Matias", StringComparison.OrdinalIgnoreCase) >= 0,
                    $"El paso {step} no debe mencionar a Matias.");
            }

            Assert.IsTrue(
                messagesByStep[TutorialStep.ExplainQuestsAndFinish].Contains("Don Mateo"),
                "El paso final del tutorial debe nombrar al mentor como Don Mateo.");
        }

        [Test]
        public void TutorialUI_UsesDonMateo_RespectsR14AndPoint20RaycastHygiene()
        {
            uiCanvasObject = new GameObject("L2_06_TutorialCanvas", typeof(RectTransform), typeof(Canvas));
            var panelObj = new GameObject("TutorialPanel", typeof(RectTransform));
            panelObj.transform.SetParent(uiCanvasObject.transform, false);

            var tutorialUI = panelObj.AddComponent<TutorialUI>();
            tutorialUI.EnsureVisualHierarchy();

            Assert.IsNotNull(tutorialUI.speakerNameText);
            Assert.IsTrue(tutorialUI.speakerNameText.text.Contains("Don Mateo"),
                "TutorialUI debe mostrar a Don Mateo como mentor.");
            Assert.IsFalse(tutorialUI.speakerNameText.text.IndexOf("Matías", StringComparison.OrdinalIgnoreCase) >= 0,
                "TutorialUI no debe mencionar a Matías.");

            // R14: sin modal central (anclado en franja superior, no en 0.5, 0.5).
            RectTransform rootRT = tutorialUI.panelRoot.GetComponent<RectTransform>();
            Assert.IsNotNull(rootRT);
            Assert.AreEqual(1f, rootRT.anchorMin.y, 0.001f, "R14: TutorialUI debe permanecer anclado arriba.");
            Assert.AreEqual(1f, rootRT.anchorMax.y, 0.001f, "R14: TutorialUI debe permanecer anclado arriba.");

            // Punto 20 de AGENTS.md: raycastTarget = false en fondos, retrato y textos.
            Assert.IsFalse(tutorialUI.panelBackground.raycastTarget, "panelBackground debe tener raycastTarget = false.");
            Assert.IsFalse(tutorialUI.innerParchment.raycastTarget, "innerParchment debe tener raycastTarget = false.");
            Assert.IsFalse(tutorialUI.avatarImage.raycastTarget, "avatarImage debe tener raycastTarget = false.");
            Assert.IsFalse(tutorialUI.speakerNameText.raycastTarget, "speakerNameText debe tener raycastTarget = false.");
            Assert.IsFalse(tutorialUI.stepBadgeText.raycastTarget, "stepBadgeText debe tener raycastTarget = false.");
            Assert.IsFalse(tutorialUI.instructionText.raycastTarget, "instructionText debe tener raycastTarget = false.");

            // Los botones interactivos sí deben recibir raycasts.
            Assert.IsTrue(tutorialUI.nextButton.GetComponent<Image>().raycastTarget,
                "NextBtn debe mantener raycastTarget = true.");
            Assert.IsTrue(tutorialUI.skipButton.GetComponent<Image>().raycastTarget,
                "SkipBtn debe mantener raycastTarget = true.");
        }

        private QuestSO CreateStory01Quest()
        {
            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = "story_01_abrir";
            quest.title = "Abrir las puertas";
            quest.description = "Abre el restaurante y atiende a tus primeros 3 clientes.";
            quest.hintText = quest.description;
            quest.category = QuestCategory.Historia;
            quest.chapter = 1;
            quest.sortOrder = 1;
            quest.requiredLevel = 1;
            quest.prerequisiteQuestIDs = Array.Empty<string>();
            quest.questType = QuestType.ServeCustomers;
            quest.targetID = string.Empty;
            quest.requiredAmount = 3;
            quest.rewardCoins = 12000;
            quest.rewardXP = 60;
            createdQuests.Add(quest);
            return quest;
        }

        private static SaveData CreateCleanSave()
        {
            return new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                experience = 0,
                coins = 250000,
                tutorialStep = 0,
                tutorialCompleted = false,
                quests = new List<QuestSaveData>()
            };
        }

        private void CleanupSceneObjects()
        {
            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

            if (tutorialManager != null)
            {
                InvokePrivate(tutorialManager, "OnDestroy");
                tutorialManager = null;
            }

            DestroyImmediateSafe(ref uiCanvasObject);
            DestroyImmediateSafe(ref tutorialObject);
            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref progressionObject);
            DestroyImmediateSafe(ref saveObject);

            mockSaveManager = null;
            progressionManager = null;

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdQuests[i]);
                }
            }
            createdQuests.Clear();

            ClearSingleton(typeof(TutorialUI), "Instance");
            ClearSingleton(typeof(TutorialManager), "_instance");
            ClearSingleton(typeof(QuestManager), "Instance");
            ClearSingleton(typeof(ProgressionManager), "Instance");
            ClearSingleton(typeof(SaveManager), "_instance");
            SaveManager.ClearSaveFilePathForTests();
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null)
            {
                UnityEngine.Object.DestroyImmediate(go);
                go = null;
            }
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

            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
            }
        }

        private static void ClearSingleton(Type type, string memberName)
        {
            SetSingleton(type, memberName, null);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(target, args);
        }
    }
}
#endif
