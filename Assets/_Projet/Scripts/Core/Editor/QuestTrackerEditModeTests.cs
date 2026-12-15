#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para VDC-L2-07 y VDC-L2-08:
    /// prioridad Historia -> primera Activa -> primera ListaParaCobrar, oculto con CanvasGroup
    /// sin misiones, anclas (1,1), ancho <= 440, barra anclada en Vector2.zero (R28.3),
    /// fuentes >= 14 pt, fondos raycastTarget = false, sin Update() y toast de esquina al cobrar.
    /// </summary>
    [Category("VDC_L2_TRACKER")]
    public class QuestTrackerEditModeTests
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
        private GameObject questObject;
        private GameObject canvasObject;
        private MockSaveManager mockSaveManager;
        private QuestManager questManager;
        private QuestHUDTrackerUI tracker;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        [SetUp]
        public void SetUp()
        {
            CleanupSceneObjects();

            saveObject = new GameObject("L2_Tracker_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave();
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            questObject = new GameObject("L2_Tracker_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);

            canvasObject = new GameObject("L2_Tracker_Canvas", typeof(RectTransform), typeof(Canvas));
            var canvasRt = (RectTransform)canvasObject.transform;
            canvasRt.sizeDelta = new Vector2(1920f, 1080f);

            var trackerGO = new GameObject("QuestHUDTrackerUI", typeof(RectTransform));
            trackerGO.transform.SetParent(canvasObject.transform, false);
            tracker = trackerGO.AddComponent<QuestHUDTrackerUI>();
            SetSingleton(typeof(QuestHUDTrackerUI), "Instance", tracker);
            tracker.EnsureLayout();
        }

        [TearDown]
        public void TearDown()
        {
            CleanupSceneObjects();
        }

        [Test]
        public void Priority_ShowsHistoriaActiveFirst_ThenFirstActive_ThenReadyToClaim()
        {
            QuestSO secondaryActive = CreateQuest("sec_01", "Encargo Lateral", QuestCategory.Secundaria, required: 5);
            QuestSO historiaActive = CreateQuest("story_01", "Abrir el Restaurante", QuestCategory.Historia, required: 3);
            QuestSO readyQuest = CreateQuest("ready_01", "Cosecha Lista", QuestCategory.Secundaria, required: 2);

            var aqSecondary = new ActiveQuest { questData = secondaryActive, currentProgress = 1, isAccepted = true, isCompleted = false };
            var aqHistoria = new ActiveQuest { questData = historiaActive, currentProgress = 0, isAccepted = true, isCompleted = false };
            var aqReady = new ActiveQuest { questData = readyQuest, currentProgress = 2, isAccepted = true, isCompleted = false };

            questManager.allQuests = new List<QuestSO> { secondaryActive, historiaActive, readyQuest };
            questManager.activeQuests = new List<ActiveQuest> { aqSecondary, aqReady, aqHistoria };

            // 1. Historia Activa tiene prioridad absoluta aunque esté al final de la lista.
            tracker.RefreshDisplay();
            Assert.IsTrue(tracker.IsVisible, "El tracker debe ser visible con misiones activas.");
            Assert.AreEqual("Abrir el Restaurante", tracker.titleText.text, "Debe priorizar la misión de Historia Activa.");

            // 2. Sin Historia Activa, muestra la primera misión Activa.
            aqHistoria.isCompleted = true;
            tracker.RefreshDisplay();
            Assert.IsTrue(tracker.IsVisible);
            Assert.AreEqual("Encargo Lateral", tracker.titleText.text, "Sin Historia Activa, debe mostrar la primera Activa.");

            // 3. Sin ninguna Activa, muestra la primera ListaParaCobrar con texto 'Lista para cobrar'.
            aqSecondary.isCompleted = true;
            tracker.RefreshDisplay();
            Assert.IsTrue(tracker.IsVisible);
            Assert.AreEqual("Cosecha Lista", tracker.titleText.text, "Sin Activas, debe mostrar la primera ListaParaCobrar.");
            StringAssert.Contains("Lista para cobrar", tracker.progressText.text,
                "Una misión ListaParaCobrar debe indicar 'Lista para cobrar'.");
        }

        [Test]
        public void NoQuests_HidesTrackerWithCanvasGroup()
        {
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();

            tracker.RefreshDisplay();

            Assert.IsNotNull(tracker.trackerCanvasGroup, "TrackerCard debe tener CanvasGroup.");
            Assert.IsFalse(tracker.IsVisible, "El tracker debe estar oculto sin misiones.");
            Assert.AreEqual(0f, tracker.trackerCanvasGroup.alpha, 0.001f, "CanvasGroup.alpha debe ser 0 al ocultarse.");
            Assert.IsFalse(tracker.trackerCanvasGroup.interactable, "CanvasGroup.interactable debe ser false al ocultarse.");
            Assert.IsFalse(tracker.trackerCanvasGroup.blocksRaycasts, "CanvasGroup.blocksRaycasts debe ser false al ocultarse.");

            // También oculto si solo hay misiones ya completadas.
            QuestSO doneQuest = CreateQuest("done_01", "Ya Completada", QuestCategory.Historia, required: 1);
            questManager.activeQuests.Add(new ActiveQuest { questData = doneQuest, currentProgress = 1, isAccepted = true, isCompleted = true });
            tracker.RefreshDisplay();

            Assert.IsFalse(tracker.IsVisible, "El tracker debe permanecer oculto si todas las misiones están completadas.");
            Assert.AreEqual(0f, tracker.trackerCanvasGroup.alpha, 0.001f);
        }

        [Test]
        public void Layout_TopRightAnchors_MaxWidth440_ProgressBarAtZero_FontsMin14_NoUpdate()
        {
            tracker.ApplyResponsiveLayout(98f);

            // Anclas esquina superior derecha (R14)
            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMin, "anchorMin debe ser (1,1).");
            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMax, "anchorMax debe ser (1,1).");
            Assert.AreEqual(Vector2.one, tracker.trackerCard.pivot, "pivot debe ser (1,1).");
            Assert.LessOrEqual(tracker.trackerCard.sizeDelta.x, 440f, "El ancho máximo de la tarjeta es 440 px.");

            // Barra de progreso anclada en Vector2.zero (R28.3)
            var barRt = tracker.progressBar.GetComponent<RectTransform>();
            Assert.AreEqual(Vector2.zero, barRt.anchorMin, "ProgressBar.anchorMin debe ser Vector2.zero (R28.3).");
            Assert.AreEqual(Vector2.zero, barRt.anchorMax, "ProgressBar.anchorMax debe ser Vector2.zero (R28.3).");
            Assert.AreEqual(Vector2.zero, barRt.pivot, "ProgressBar.pivot debe ser Vector2.zero (R28.3).");

            // Botón 'Ver'
            Assert.IsNotNull(tracker.viewButton, "Debe existir el botón 'Ver'.");
            Assert.IsNotNull(tracker.viewButtonText);
            Assert.AreEqual("Ver", tracker.viewButtonText.text);

            // Fuentes >= 14 pt con UIFontHelper
            Assert.GreaterOrEqual(tracker.headerText.fontSize, 14, "headerText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(tracker.titleText.fontSize, 14, "titleText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(tracker.progressText.fontSize, 14, "progressText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(tracker.viewButtonText.fontSize, 14, "viewButtonText debe ser >= 14 pt.");
            Assert.GreaterOrEqual(tracker.rewardToastText.fontSize, 14, "rewardToastText debe ser >= 14 pt.");
            Assert.IsNotNull(tracker.titleText.font, "titleText debe tener fuente asignada por UIFontHelper.");

            // Fondos raycastTarget = false
            var cardBg = tracker.trackerCard.GetComponent<Image>();
            Assert.IsFalse(cardBg.raycastTarget, "El fondo de TrackerCard debe tener raycastTarget = false.");
            var cardBorder = tracker.trackerCard.Find("WoodBorder")?.GetComponent<Image>();
            Assert.IsNotNull(cardBorder);
            Assert.IsFalse(cardBorder.raycastTarget, "WoodBorder debe tener raycastTarget = false.");
            var toastBg = tracker.rewardToastPanel.GetComponent<Image>();
            Assert.IsFalse(toastBg.raycastTarget, "El fondo de RewardToast debe tener raycastTarget = false.");

            // Sin método Update() por frame
            var updateMethod = typeof(QuestHUDTrackerUI).GetMethod("Update",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNull(updateMethod, "QuestHUDTrackerUI no debe usar Update() cada frame; debe refrescarse por eventos.");
        }

        [Test]
        public void ClaimQuestReward_FiresStaticEvent_AndShowsTopRightCornerToast()
        {
            QuestSO storyQuest = CreateQuest("story_claim_01", "Primer Servicio", QuestCategory.Historia, required: 2, coins: 250, xp: 60);
            var aq = new ActiveQuest { questData = storyQuest, currentProgress = 2, isAccepted = true, isCompleted = false };
            questManager.allQuests = new List<QuestSO> { storyQuest };
            questManager.activeQuests = new List<ActiveQuest> { aq };

            QuestSO claimedFromEvent = null;
            Action<QuestSO> handler = q => claimedFromEvent = q;
            QuestManager.OnQuestRewardClaimed += handler;

            try
            {
                Assert.IsFalse(tracker.IsRewardToastVisible, "El toast debe iniciar oculto.");

                questManager.CompleteQuest(aq);

                Assert.AreSame(storyQuest, claimedFromEvent, "QuestManager.OnQuestRewardClaimed debe dispararse al cobrar.");
                Assert.IsTrue(tracker.IsRewardToastVisible, "El toast de esquina debe mostrarse al dispararse OnQuestRewardClaimed.");
                Assert.AreEqual(2.5f, QuestHUDTrackerUI.RewardToastDurationSeconds, 0.001f, "La duración del toast debe ser 2.5 s.");

                string toastMessage = tracker.rewardToastText.text;
                StringAssert.Contains("Primer Servicio", toastMessage);
                StringAssert.Contains("+250 oro", toastMessage);
                StringAssert.Contains("+60 XP", toastMessage);

                // Nunca modal central: anclado estrictamente en la esquina superior derecha (1,1)
                Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.anchorMin, "RewardToast debe anclarse en (1,1).");
                Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.anchorMax, "RewardToast debe anclarse en (1,1).");
                Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.pivot, "RewardToast debe tener pivot (1,1).");
                Assert.LessOrEqual(tracker.rewardToastPanel.sizeDelta.x, 440f, "RewardToast no debe exceder 440 px.");
                Assert.IsFalse(tracker.rewardToastCanvasGroup.blocksRaycasts, "RewardToast nunca debe bloquear raycasts.");
            }
            finally
            {
                QuestManager.OnQuestRewardClaimed -= handler;
            }
        }

        private QuestSO CreateQuest(string id, string title, QuestCategory category, int required, int coins = 100, int xp = 30)
        {
            var q = ScriptableObject.CreateInstance<QuestSO>();
            q.questID = id;
            q.title = title;
            q.description = "Descripción corta de prueba";
            q.category = category;
            q.questType = QuestType.CookDishes;
            q.requiredAmount = required;
            q.rewardCoins = coins;
            q.rewardXP = xp;
            q.requiredLevel = 1;
            createdQuests.Add(q);
            return q;
        }

        private static SaveData CreateCleanSave()
        {
            return new SaveData
            {
                level = 1,
                quests = new List<QuestSaveData>(),
                merchantRelationships = new Dictionary<string, int>(),
                merchantStoryChapters = new Dictionary<string, int>()
            };
        }

        private void CleanupSceneObjects()
        {
            if (canvasObject != null) UnityEngine.Object.DestroyImmediate(canvasObject);
            if (questObject != null) UnityEngine.Object.DestroyImmediate(questObject);
            if (saveObject != null) UnityEngine.Object.DestroyImmediate(saveObject);

            canvasObject = null;
            questObject = null;
            saveObject = null;
            tracker = null;
            questManager = null;
            mockSaveManager = null;

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null) UnityEngine.Object.DestroyImmediate(createdQuests[i]);
            }
            createdQuests.Clear();

            SetSingleton(typeof(QuestHUDTrackerUI), "Instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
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

            var backingField = type.GetField($"<{memberName}>k__BackingField", flags);
            if (backingField != null)
            {
                backingField.SetValue(null, value);
            }
        }
    }
}
#endif
