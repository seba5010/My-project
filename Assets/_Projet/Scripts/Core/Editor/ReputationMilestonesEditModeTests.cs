#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-05: Tests EditMode de los hitos de reputación del restaurante
    /// (<see cref="ReputationMilestones"/>).
    /// Valida el cruce de umbrales, la idempotencia del cobro persistido en PlayerPrefs,
    /// que cada recompensa apunte a un recurso real de <c>Resources</c> y la conexión
    /// con el tracker de misiones (insignia de estrellas y toast de esquina).
    /// </summary>
    [Category("VDC_L3_05_REPUTATION_MILESTONES")]
    public class ReputationMilestonesEditModeTests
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
        private GameObject trackerCanvasObject;
        private GameObject trackerObject;
        private MockSaveManager mockSaveManager;

        [SetUp]
        public void SetUp()
        {
            ReputationMilestones.ResetForTests();
            SetSingleton(typeof(SaveManager), "_instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(QuestHUDTrackerUI), "Instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            ReputationMilestones.ResetForTests();
            DestroyTrackedObjects();
            SetSingleton(typeof(SaveManager), "_instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(QuestHUDTrackerUI), "Instance", null);
        }

        [Test]
        public void Crossing_From_1_8_To_3_1_Returns_Stars_Two_And_Three()
        {
            List<int> crossed = ReputationMilestones.EvaluateNewMilestones(1.8f, 3.1f);

            CollectionAssert.AreEqual(new List<int> { 2, 3 }, crossed,
                "Cruzar de 1.8★ a 3.1★ debe devolver exactamente los hitos 2 y 3.");
        }

        [Test]
        public void Claimed_Milestones_Are_Not_Awarded_Twice()
        {
            List<int> first = ReputationMilestones.EvaluateNewMilestones(0.9f, 3.2f);
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3 }, first,
                "El primer cruce debe cobrar los hitos 1, 2 y 3.");

            List<int> second = ReputationMilestones.EvaluateNewMilestones(3.2f, 5.0f);
            CollectionAssert.AreEqual(new List<int> { 4, 5 }, second,
                "El segundo cruce solo debe cobrar los hitos aún no cobrados (4 y 5).");

            List<int> replay = ReputationMilestones.EvaluateNewMilestones(0.5f, 5.0f);
            Assert.AreEqual(0, replay.Count,
                "Volver a cruzar los mismos hitos no debe volver a cobrarlos.");

            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5 }, ReputationMilestones.GetClaimedMilestones(),
                "PlayerPrefs VDC_RepMilestones debe conservar los cinco hitos cobrados.");
        }

        [Test]
        public void Reward_Ids_Exist_In_Resources()
        {
            Assert.AreEqual(ReputationMilestones.MaxStars, ReputationMilestones.All.Count,
                "La tabla debe tener un hito por cada estrella (1 a 5).");

            for (int i = 0; i < ReputationMilestones.All.Count; i++)
            {
                ReputationMilestone milestone = ReputationMilestones.All[i];
                Assert.IsNotNull(milestone, "La tabla de hitos no puede contener entradas nulas.");
                Assert.IsFalse(string.IsNullOrEmpty(milestone.rewardID),
                    $"El hito {milestone.stars}★ debe declarar un rewardID.");

                if (milestone.rewardKind == ReputationMilestoneRewardKind.Recipe)
                {
                    RecipeSO recipe = Resources.Load<RecipeSO>(milestone.ResourcesPath);
                    Assert.IsNotNull(recipe,
                        $"La receta de recompensa '{milestone.ResourcesPath}' del hito {milestone.stars}★ no existe en Resources.");
                }
                else
                {
                    FurnitureSO furniture = Resources.Load<FurnitureSO>(milestone.ResourcesPath);
                    Assert.IsNotNull(furniture,
                        $"El mueble de recompensa '{milestone.ResourcesPath}' del hito {milestone.stars}★ no existe en Resources.");
                }
            }
        }

        [Test]
        public void Milestone_Table_Covers_Stars_One_To_Five_Without_Duplicates()
        {
            List<int> stars = new List<int>();
            for (int i = 0; i < ReputationMilestones.All.Count; i++)
            {
                Assert.IsNotNull(ReputationMilestones.All[i]);
                stars.Add(ReputationMilestones.All[i].stars);
            }

            stars.Sort();
            CollectionAssert.AreEqual(new List<int> { 1, 2, 3, 4, 5 }, stars,
                "Las estrellas de la tabla deben ser exactamente 1, 2, 3, 4 y 5, sin duplicados.");
        }

        [Test]
        public void StarsFromReputation_ScalesAtTwentyPoints_AndClampsToFive()
        {
            Assert.AreEqual(0f, ReputationMilestones.StarsFromReputation(0), 0.0001f,
                "Sin reputación no hay estrellas.");
            Assert.AreEqual(0f, ReputationMilestones.StarsFromReputation(-10), 0.0001f,
                "La reputación negativa se recorta a cero estrellas.");
            Assert.AreEqual(0.5f, ReputationMilestones.StarsFromReputation(10), 0.0001f,
                "La reputación inicial (10) equivale a media estrella.");
            Assert.AreEqual(1f, ReputationMilestones.StarsFromReputation(20), 0.0001f,
                "20 puntos de reputación son una estrella.");
            Assert.AreEqual(2.5f, ReputationMilestones.StarsFromReputation(50), 0.0001f,
                "50 puntos son dos estrellas y media.");
            Assert.AreEqual(ReputationMilestones.MaxStars, ReputationMilestones.StarsFromReputation(100), 0.0001f,
                "100 puntos completan las cinco estrellas.");
            Assert.AreEqual(ReputationMilestones.MaxStars, ReputationMilestones.StarsFromReputation(99999), 0.0001f,
                "La conversión nunca supera el tope de cinco estrellas.");
        }

        [Test]
        public void Evaluate_RejectsInvalidOrDecreasingRanges_WithoutClaiming()
        {
            Assert.AreEqual(0, ReputationMilestones.EvaluateNewMilestones(3f, 2f).Count,
                "Bajar de estrellas no cobra hitos.");
            Assert.AreEqual(0, ReputationMilestones.EvaluateNewMilestones(float.NaN, 2f).Count,
                "Un valor NaN no cobra hitos.");
            Assert.AreEqual(0, ReputationMilestones.EvaluateNewMilestones(1f, float.PositiveInfinity).Count,
                "Un valor infinito no cobra hitos.");
            Assert.AreEqual(0, ReputationMilestones.GetClaimedMilestones().Count,
                "Ningún rango inválido debe persistir hitos cobrados.");
        }

        [Test]
        public void Notification_And_TrackerHint_DescribeTheNextMilestone()
        {
            ReputationMilestone first = ReputationMilestones.Find(1);
            Assert.IsNotNull(first, "Debe existir el hito de una estrella.");
            StringAssert.Contains("1 estrella", ReputationMilestones.BuildNotificationMessage(first),
                "El aviso del primer hito debe usar el singular.");
            StringAssert.Contains(first.rewardText, ReputationMilestones.BuildNotificationMessage(first),
                "El aviso debe nombrar la recompensa.");
            StringAssert.Contains("1★", ReputationMilestones.BuildTrackerHint(),
                "El tracker debe anunciar el próximo hito de una estrella.");

            ReputationMilestones.EvaluateNewMilestones(0.9f, 1.1f);
            StringAssert.Contains("2★", ReputationMilestones.BuildTrackerHint(),
                "Tras cobrar el hito 1, el tracker debe anunciar el hito 2.");

            ReputationMilestone last = ReputationMilestones.Find(ReputationMilestones.MaxStars);
            Assert.IsNotNull(last, "Debe existir el hito de cinco estrellas.");
            StringAssert.Contains("5 estrellas", ReputationMilestones.BuildNotificationMessage(last),
                "El aviso del último hito debe usar el plural.");

            ReputationMilestones.EvaluateNewMilestones(1.1f, 5f);
            Assert.AreEqual(0, ReputationMilestones.GetNextUnclaimedStars(),
                "Con los cinco hitos cobrados no queda siguiente hito.");
            StringAssert.Contains("máxima", ReputationMilestones.BuildTrackerHint(),
                "El tracker debe indicar que la reputación llegó al máximo.");
        }

        [Test]
        public void FurnitureMilestone_IsDeliveredToPendingFurnitureMailbox()
        {
            saveObject = new GameObject("L305_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData();
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            List<int> crossed = ReputationMilestones.EvaluateNewMilestones(1.8f, 2.1f);

            CollectionAssert.AreEqual(new List<int> { 2 }, crossed,
                "Cruzar dos estrellas debe cobrar solo el hito 2.");
            CollectionAssert.Contains(mockSaveManager.CurrentSave.pendingFurnitureToPlace, "chair_cushion",
                "El mueble del hito debe quedar en el buzón durable pendingFurnitureToPlace.");
            Assert.GreaterOrEqual(mockSaveManager.MarkDirtyCallCount, 1,
                "Entregar el mueble debe marcar la partida como sucia para guardarse.");
            Assert.IsTrue(ReputationMilestones.IsMilestoneClaimed(2),
                "El hito debe quedar cobrado aunque la escena no tenga HUD.");
        }

        [Test]
        public void Initialize_SubscribesToReputationEvent_AndClaimsCrossedStars()
        {
            ReputationMilestones.Initialize();
            // Base determinista: sin economía ni guardado, el último valor observado es 0★.
            SetStaticField(typeof(ReputationMilestones), "lastStars", 0f);

            GameEvents.TriggerReputationChanged(20);

            Assert.IsTrue(ReputationMilestones.IsMilestoneClaimed(1),
                "Subir a una estrella por el evento OnReputationChanged debe cobrar el hito 1.");
        }

        [Test]
        public void ReadCurrentStars_UsesEconomyManager_ThenSaveDataFallback()
        {
            var economyObject = new GameObject("L305_Economy");
            EconomyManager economy = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", economy);
            SetInstanceField(economy, "reputation", 40);

            Assert.AreEqual(2f, ReputationMilestones.ReadCurrentStars(), 0.0001f,
                "Con EconomyManager vivo, las estrellas salen de su reputación.");

            Object.DestroyImmediate(economyObject);
            SetSingleton(typeof(EconomyManager), "_instance", null);

            saveObject = new GameObject("L305_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { reputation = 60 };
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            Assert.AreEqual(3f, ReputationMilestones.ReadCurrentStars(), 0.0001f,
                "Sin EconomyManager, las estrellas salen de SaveData.reputation.");
        }

        [Test]
        public void Tracker_ShowsMilestoneToast_InTheTopRightCorner()
        {
            QuestHUDTrackerUI tracker = EnsureTracker();

            bool shown = tracker.ShowMilestoneToast(
                "Hito: 1 estrella. Desbloqueaste la receta Empanada de Pino al Horno.");

            Assert.IsTrue(shown, "El tracker debe aceptar el aviso del hito.");
            Assert.IsTrue(tracker.IsRewardToastVisible, "El toast de esquina debe quedar visible.");
            StringAssert.Contains("Empanada de Pino", tracker.rewardToastText.text,
                "El toast debe mostrar el mensaje del hito.");
            Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.anchorMax,
                "El toast debe anclarse en la esquina superior derecha (R14).");
            Assert.AreEqual(Vector2.one, tracker.rewardToastPanel.pivot,
                "El toast debe tener pivot (1,1) (R14).");
            Assert.IsFalse(tracker.rewardToastCanvasGroup.blocksRaycasts,
                "El toast nunca debe bloquear raycasts.");
        }

        [Test]
        public void Tracker_WithoutActiveQuest_ShowsNextReputationMilestone()
        {
            QuestHUDTrackerUI tracker = EnsureTracker();

            tracker.RefreshDisplay();

            StringAssert.Contains("Hito 1★", tracker.titleText.text,
                "Sin misión activa el tracker debe mostrar el próximo hito de reputación.");
            StringAssert.Contains("Misiones", tracker.progressText.text,
                "El tracker debe conservar el acceso a la app Misiones.");
            StringAssert.Contains("★", tracker.headerText.text,
                "La cabecera del tracker debe llevar la insignia de estrellas.");
            Assert.AreEqual(0f, tracker.progressBar.value,
                "La barra de progreso de misiones debe seguir anclada a cero sin misión.");
        }

        private QuestHUDTrackerUI EnsureTracker()
        {
            trackerCanvasObject = new GameObject("L305_Canvas", typeof(RectTransform), typeof(Canvas));
            ((RectTransform)trackerCanvasObject.transform).sizeDelta = new Vector2(1920f, 1080f);

            trackerObject = new GameObject("L305_QuestTracker", typeof(RectTransform));
            trackerObject.transform.SetParent(trackerCanvasObject.transform, false);

            QuestHUDTrackerUI tracker = trackerObject.AddComponent<QuestHUDTrackerUI>();
            SetSingleton(typeof(QuestHUDTrackerUI), "Instance", tracker);
            tracker.EnsureLayout();
            return tracker;
        }

        private void DestroyTrackedObjects()
        {
            if (trackerObject != null) Object.DestroyImmediate(trackerObject);
            if (trackerCanvasObject != null) Object.DestroyImmediate(trackerCanvasObject);
            if (saveObject != null) Object.DestroyImmediate(saveObject);

            trackerObject = null;
            trackerCanvasObject = null;
            saveObject = null;
            mockSaveManager = null;
        }

        private static void SetSingleton(System.Type type, string memberName, object value)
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

            FieldInfo backingField = type.GetField($"<{memberName}>k__BackingField", flags);
            if (backingField != null)
            {
                backingField.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {fieldName} en {type.Name}.");
            field.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
#endif
