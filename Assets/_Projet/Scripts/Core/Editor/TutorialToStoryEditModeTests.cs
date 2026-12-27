#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.Core;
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
    /// y story_01_abrir queda Activa, que los textos del tutorial usan el mentor configurado y que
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

        private bool previousMemoryMode;
        private CityAccessConfig city;

        [SetUp]
        public void SetUp()
        {
            previousMemoryMode = SaveManager.InMemoryFirstSession;
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", true);
            city = ScriptableObject.CreateInstance<CityAccessConfig>();
            city.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(city);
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

            CityAccessConfig.ClearOverrideForTests();
            if (city != null) UnityEngine.Object.DestroyImmediate(city);
            UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", previousMemoryMode);
        }

        [Test]
        public void CompletingLastStep_ReloadsQuestsAndActivatesStory01Abrir()
        {
            QuestSO story01 = CreateStory01Quest();
            questManager.allQuests = new List<QuestSO> { story01 };
            questManager.activeQuests = new List<ActiveQuest>();

            tutorialManager.currentStep = TutorialStep.ExplainQuestsAndFinish;
            tutorialManager.isTutorialActive = true;

            questManager.ReloadQuests();
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState(story01.questID));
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

            tutorialManager.currentStep = TutorialStep.Bienvenida;
            tutorialManager.isTutorialActive = true;

            tutorialManager.SkipTutorial();

            Assert.AreEqual(TutorialStep.Completed, tutorialManager.currentStep);
            Assert.IsFalse(tutorialManager.isTutorialActive);
            Assert.IsTrue(mockSaveManager.CurrentSave.tutorialCompleted);
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01_abrir"),
                "Al saltar el tutorial, story_01_abrir también debe quedar Activa.");
        }

        [Test]
        public void TutorialTexts_StayInRestaurantWhenCityLocked()
        {
            var messagesByStep = new Dictionary<TutorialStep, string>();
            tutorialManager.OnTutorialStepChanged += (step, msg) => messagesByStep[step] = msg ?? string.Empty;
            tutorialManager.isTutorialActive = true;

            TutorialStep[] steps =
            {
                TutorialStep.Bienvenida,
                TutorialStep.Moverse,
                TutorialStep.AbrirRestaurante,
                TutorialStep.TomarPedido,
                TutorialStep.CookFirstDish,
                TutorialStep.RetirarPlato,
                TutorialStep.ServeCustomer,
                TutorialStep.CobrarCuenta,
                TutorialStep.ComprarIngredientes,
                TutorialStep.ExplainQuestsAndFinish
            };

            foreach (TutorialStep step in steps)
            {
                tutorialManager.currentStep = step;
                tutorialManager.TriggerCurrentStepMessage();

                Assert.IsTrue(messagesByStep.TryGetValue(step, out string msg), $"Falta mensaje para {step}.");
                StringAssert.DoesNotContain("plaza", msg.ToLowerInvariant());
                StringAssert.DoesNotContain("vicuña", msg.ToLowerInvariant());
            }

            StringAssert.Contains("Misiones", messagesByStep[TutorialStep.ExplainQuestsAndFinish]);
            StringAssert.Contains("Abrir las puertas", messagesByStep[TutorialStep.ExplainQuestsAndFinish]);
        }

        [TestCase(CityAccessMode.Bloqueada)]
        [TestCase(CityAccessMode.Abierta)]
        public void Instructions_RespectServiceAndQuestTiming(CityAccessMode mode)
        {
            city.mode = mode;
            StringAssert.DoesNotContain("propina", tutorialManager.GetMessageForStep(TutorialStep.ComprarIngredientes));
            string final = tutorialManager.GetMessageForStep(TutorialStep.ExplainQuestsAndFinish);
            StringAssert.Contains("Misiones", final);
            StringAssert.Contains("Abrir las puertas", final);
        }

        [TestCase(RestaurantOperatingState.Closed, true)]
        [TestCase(RestaurantOperatingState.Open, false)]
        public void Service_MentionsOpeningOnlyWhenClosed(RestaurantOperatingState phase, bool expected)
        {
            var step = TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = phase == RestaurantOperatingState.Open,
                clienteEsperaPlato = true,
                llevaPlato = true
            });
            string text = tutorialManager.GetMessageForStep(step);
            Assert.AreEqual(expected, text.Contains("CERRADO"));
        }

        private TutorialUI CreatePanel(float width)
        {
            uiCanvasObject = new GameObject("TutorialCanvas", typeof(RectTransform), typeof(Canvas));
            var viewport = new GameObject("Viewport", typeof(RectTransform)).GetComponent<RectTransform>();
            viewport.SetParent(uiCanvasObject.transform, false);
            viewport.sizeDelta = new Vector2(width, 800f);
            var panel = new GameObject("TutorialPanel", typeof(RectTransform));
            panel.transform.SetParent(viewport, false);
            var ui = panel.AddComponent<TutorialUI>();
            SetSingleton(typeof(TutorialUI), "<Instance>k__BackingField", ui);
            ui.EnsureVisualHierarchy();
            ui.RefreshTutorialPresentation();
            return ui;
        }

        [TestCase(352f)]
        [TestCase(960f)]
        public void LargeInstructions_FitWithoutCoveringButtons(float width)
        {
            var ui = CreatePanel(width);
            ui.instructionText.fontSize = Mathf.RoundToInt(24 * UIFontHelper.LargeTextScale);
            for (var step = TutorialStep.Bienvenida; step < TutorialStep.Completed; step++)
            {
                ui.ShowStep(step, tutorialManager.GetMessageForStep(step));
                RectTransform body = ui.instructionText.rectTransform;
                Assert.GreaterOrEqual(body.rect.height, ui.instructionText.preferredHeight);
                var skip = (RectTransform)ui.skipButton.transform;
                var action = (RectTransform)(ui.nextButton.gameObject.activeSelf ? ui.nextButton.transform : ui.whereButton.transform);
                Assert.GreaterOrEqual(skip.rect.height, 44f);
                Bounds textBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.transform, body);
                Bounds skipBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.transform, skip);
                Bounds actionBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.transform, action);
                Assert.IsFalse(skipBounds.Intersects(actionBounds));
                Assert.IsFalse(textBounds.Intersects(skipBounds));
                Assert.IsFalse(textBounds.Intersects(actionBounds));
            }
            StringAssert.Contains("¡A COCINAR!", ui.nextButton.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void Shortcuts_RespectTextFocusAndKeepSkipConfirmation()
        {
            var ui = CreatePanel(960f);
            var events = new GameObject("TutorialEvents", typeof(EventSystem)).GetComponent<EventSystem>();
            var previous = EventSystem.current;
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Public;
            var registryField = typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | flags);
            Assert.IsNotNull(registryField, "EventSystem.m_EventSystems not found");
            var registry = (List<EventSystem>)registryField.GetValue(null);
            var frame = typeof(TutorialUI).GetField("stepShownFrame", BindingFlags.Instance | flags);
            void Press(bool next = false, bool skip = false, bool submit = false)
            {
                frame.SetValue(ui, Time.frameCount - 1);
                InvokePrivate(ui, "HandleShortcut", next, skip, submit);
            }
            try
            {
                if (registry != null && !registry.Contains(events)) registry.Add(events);
                EventSystem.current = events;
                var input = new GameObject("Search", typeof(RectTransform), typeof(Image), typeof(InputField));
                input.transform.SetParent(uiCanvasObject.transform, false);
                var label = new GameObject("Text", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
                label.transform.SetParent(input.transform, false);
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                input.GetComponent<InputField>().textComponent = label;
                input.GetComponent<InputField>().targetGraphic = input.GetComponent<Image>();
                events.SetSelectedGameObject(input);
                Assert.IsTrue(UIInputFocusGuard.IsTextInputFocused);
                Press(next: true);
                Press(skip: true);
                StringAssert.DoesNotContain("Seguro", ui.skipButtonText.text);
                Assert.AreSame(input, events.currentSelectedGameObject);
                events.SetSelectedGameObject(null);
                // En Bienvenida, Submit confirma ¡VAMOS! y pasa a Moverse
                Press(submit: true);
                Assert.AreEqual(TutorialStep.Moverse, tutorialManager.currentStep);
                // En pasos de acción (Moverse), Submit no roba Enter/A al mundo ni avanza
                Press(submit: true);
                Assert.AreEqual(TutorialStep.Moverse, tutorialManager.currentStep);
                questManager.allQuests = new List<QuestSO> { CreateStory01Quest() };
                questManager.activeQuests = new List<ActiveQuest>();
                tutorialManager.AdvanceStep(TutorialStep.ExplainQuestsAndFinish);
                Press(submit: true);
                Assert.AreEqual(TutorialStep.Completed, tutorialManager.currentStep);
                tutorialManager.isTutorialActive = true;
                tutorialManager.currentStep = TutorialStep.Moverse;
                ui.ShowStep(TutorialStep.Moverse, tutorialManager.GetMessageForStep(TutorialStep.Moverse));
                Press(skip: true);
                StringAssert.Contains("Seguro", ui.skipButtonText.text);
                Assert.IsTrue(tutorialManager.isTutorialActive);
                Press(skip: true);
                Assert.IsFalse(tutorialManager.isTutorialActive);
            }
            finally
            {
                SetSingleton(typeof(TutorialUI), "submitConsumedFrame", -1);
                registry?.Remove(events);
                if (previous != null) EventSystem.current = previous;
                UnityEngine.Object.DestroyImmediate(events.gameObject);
            }
        }

        [Test]
        public void TutorialUI_UsesConfiguredMentor_RespectsR14AndPoint20RaycastHygiene()
        {
            uiCanvasObject = new GameObject("L2_06_TutorialCanvas", typeof(RectTransform), typeof(Canvas));
            var panelObj = new GameObject("TutorialPanel", typeof(RectTransform));
            panelObj.transform.SetParent(uiCanvasObject.transform, false);

            var tutorialUI = panelObj.AddComponent<TutorialUI>();
            tutorialUI.EnsureVisualHierarchy();

            Assert.IsNotNull(tutorialUI.speakerNameText);
            StringAssert.Contains(TutorialManager.MentorName, tutorialUI.speakerNameText.text);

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

        // FIX_TUTORIAL_VISIBLE: en partida nueva el panel debe quedar activo, opaco y por
        // encima del HUD, mostrando el primer paso con texto y botón Siguiente (no solo Saltar).
        [Test]
        public void TutorialUI_OnNewGame_IsActiveVisibleAndSortedAboveHud()
        {
            uiCanvasObject = new GameObject("L2_06_HudCanvas", typeof(RectTransform), typeof(Canvas));
            Canvas hudCanvas = uiCanvasObject.GetComponent<Canvas>();
            hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            hudCanvas.sortingOrder = 100;

            var panelObj = new GameObject("TutorialPanel", typeof(RectTransform));
            panelObj.transform.SetParent(uiCanvasObject.transform, false);

            tutorialManager.currentStep = TutorialStep.Bienvenida;
            tutorialManager.isTutorialActive = true;

            var tutorialUI = panelObj.AddComponent<TutorialUI>();
            tutorialUI.EnsureVisualHierarchy();
            tutorialUI.RefreshTutorialPresentation();

            Assert.IsTrue(tutorialUI.panelRoot.activeSelf, "En partida nueva el panel del tutorial debe quedar activo.");
            Assert.IsTrue(tutorialUI.panelRoot.activeInHierarchy, "El panel debe estar en la jerarquía activa.");
            Assert.IsNotNull(tutorialUI.canvasGroup, "El panel debe tener CanvasGroup de visibilidad.");
            Assert.Greater(tutorialUI.canvasGroup.alpha, 0f, "El CanvasGroup no puede quedar transparente.");
            Assert.IsTrue(tutorialUI.canvasGroup.blocksRaycasts, "El tutorial visible debe recibir toques.");
            Assert.IsNotNull(tutorialUI.tutorialCanvas, "El tutorial debe tener Canvas propio.");
            Assert.IsTrue(tutorialUI.tutorialCanvas.overrideSorting, "El Canvas del tutorial debe sobrescribir el orden.");
            Assert.Greater(tutorialUI.tutorialCanvas.sortingOrder, hudCanvas.sortingOrder,
                "El tutorial debe dibujarse por encima del HUD.");

            StringAssert.Contains(TutorialManager.MentorName, tutorialUI.speakerNameText.text);
            Assert.IsFalse(string.IsNullOrWhiteSpace(tutorialUI.instructionText.text),
                "El primer paso no puede mostrar texto vacío.");
            Assert.IsTrue(tutorialUI.nextButton != null && tutorialUI.nextButton.gameObject.activeSelf,
                "El primer paso debe ofrecer el botón Siguiente, no solo Saltar.");
            Assert.IsTrue(tutorialUI.skipButton != null && tutorialUI.skipButton.gameObject.activeSelf);

            tutorialUI.skipButton.onClick.Invoke();
            Assert.IsTrue(tutorialManager.isTutorialActive,
                "Un solo toque en Saltar no debe completar el tutorial.");
            StringAssert.Contains("Seguro", tutorialUI.skipButtonText.text,
                "Saltar debe pedir una segunda confirmación antes de omitir.");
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
            EscapeRouter.ResetForTests();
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
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void ClearSingleton(Type type, string memberName)
        {
            SetSingleton(type, memberName, null);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, args);
        }
    }
}
#endif
