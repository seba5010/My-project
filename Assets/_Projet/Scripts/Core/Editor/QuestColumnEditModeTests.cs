#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para la columna de misiones (VDC-L2-01 y VDC-L2-02):
    /// campos aditivos en QuestSO, estados calculados, límites 1+3 con cola,
    /// activación por cupo o subida de nivel, compatibilidad de guardado,
    /// selección de GetNextObjective e idempotencia al recargar.
    /// </summary>
    [Category("VDC_L2_QUEST_COLUMN")]
    public class QuestColumnEditModeTests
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

        private GameObject saveObject;
        private GameObject progressionObject;
        private GameObject questObject;
        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private QuestManager questManager;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        [SetUp]
        public void SetUp()
        {
            TearDown();

            // Mock de SaveManager en memoria (R19) sin tocar disco.
            saveObject = new GameObject("L2_MockSaveManager");
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave(level: 1);
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            progressionObject = new GameObject("L2_ProgressionManager");
            progressionManager = progressionObject.AddComponent<ProgressionManager>();
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);
            SetPlayerLevel(1);

            questObject = new GameObject("L2_QuestManager");
            questManager = questObject.AddComponent<QuestManager>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
        }

        [TearDown]
        public void TearDown()
        {
            // Desuscribir explícitamente eventos estáticos aunque EditMode no invoque OnDestroy.
            if (questManager != null)
            {
                InvokePrivate(questManager, "OnDestroy");
                questManager = null;
            }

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

            foreach (var sm in UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsSortMode.None))
            {
                if (sm != null) UnityEngine.Object.DestroyImmediate(sm.gameObject);
            }
            foreach (var pm in UnityEngine.Object.FindObjectsByType<ProgressionManager>(FindObjectsSortMode.None))
            {
                if (pm != null) UnityEngine.Object.DestroyImmediate(pm.gameObject);
            }
            foreach (var qm in UnityEngine.Object.FindObjectsByType<QuestManager>(FindObjectsSortMode.None))
            {
                if (qm != null) UnityEngine.Object.DestroyImmediate(qm.gameObject);
            }

            ClearSingleton(typeof(QuestManager), "Instance");
            ClearSingleton(typeof(ProgressionManager), "Instance");
            ClearSingleton(typeof(SaveManager), "_instance");
            SaveManager.ClearSaveFilePathForTests();
        }

        [Test]
        public void QuestSO_DefaultsAndEffectiveCategory_PreserveBackwardCompatibility()
        {
            // Crear directamente con CreateInstance para validar los inicializadores reales de QuestSO.
            QuestSO defaultQuest = ScriptableObject.CreateInstance<QuestSO>();
            createdQuests.Add(defaultQuest);

            Assert.AreEqual(1, defaultQuest.requiredLevel, "requiredLevel debe ser 1 por defecto.");
            Assert.IsNotNull(defaultQuest.prerequisiteQuestIDs, "prerequisiteQuestIDs no debe ser null.");
            Assert.AreEqual(0, defaultQuest.prerequisiteQuestIDs.Length, "prerequisiteQuestIDs debe iniciar vacío.");
            Assert.AreEqual(QuestCategory.Secundaria, defaultQuest.category, "category debe ser Secundaria por defecto.");
            Assert.AreEqual(0, defaultQuest.chapter, "chapter debe ser 0 por defecto.");
            Assert.AreEqual(0, defaultQuest.sortOrder, "sortOrder debe ser 0 por defecto.");
            Assert.AreEqual(string.Empty, defaultQuest.hintText, "hintText debe ser string.Empty por defecto.");

            QuestSO historia = CreateQuest("q_hist", QuestCategory.Historia);
            QuestSO diaria = CreateQuest("q_daily", QuestCategory.Diaria);
            QuestSO arc = CreateQuest("q_arc", QuestCategory.Secundaria, isPartOfArc: true, merchantID: "elena");
            QuestSO merchantSide = CreateQuest("q_merchant_side", QuestCategory.Secundaria, isPartOfArc: false, merchantID: "bruno");

            Assert.AreEqual(QuestCategory.Secundaria, QuestManager.GetEffectiveCategory(defaultQuest));
            Assert.AreEqual(QuestCategory.Historia, QuestManager.GetEffectiveCategory(historia));
            Assert.AreEqual(QuestCategory.Diaria, QuestManager.GetEffectiveCategory(diaria));
            Assert.AreEqual(QuestCategory.Comerciante, QuestManager.GetEffectiveCategory(arc),
                "Una misión con isPartOfArc=true debe tratarse como Comerciante.");
            Assert.AreEqual(QuestCategory.Comerciante, QuestManager.GetEffectiveCategory(merchantSide),
                "Una misión con merchantID no vacío debe tratarse como Comerciante.");
        }

        [Test]
        public void LevelLock_BlocksQuestBelowRequiredLevel_AndUnlocksAtRequiredLevel()
        {
            QuestSO lvl1Quest = CreateQuest("q_lvl1", QuestCategory.Secundaria, requiredLevel: 1);
            QuestSO lvl3Quest = CreateQuest("q_lvl3", QuestCategory.Secundaria, requiredLevel: 3);

            questManager.allQuests = new List<QuestSO> { lvl1Quest, lvl3Quest };
            SetPlayerLevel(1);
            questManager.ReloadQuests();

            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("q_lvl1"));
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("q_lvl3"),
                "Una misión con requiredLevel 3 debe estar Bloqueada en nivel 1.");
            Assert.AreEqual(0, questManager.GetQueuedQuests().Count,
                "Una misión bloqueada por nivel no debe entrar a la cola de disponibles.");

            SetPlayerLevel(2);
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("q_lvl3"),
                "En nivel 2 aún debe permanecer Bloqueada.");

            SetPlayerLevel(3);
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("q_lvl3"),
                "Al alcanzar nivel 3 sin recargar, su estado calculado pasa a Disponible.");

            questManager.ReloadQuests();
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("q_lvl3"),
                "Al recargar en nivel 3 con cupo libre, la misión debe activarse.");
        }

        [Test]
        public void PrerequisiteLock_BlocksUntilPrerequisitesCompleted_ThenUnlocksAndActivates()
        {
            QuestSO q1 = CreateQuest("story_01", QuestCategory.Historia, chapter: 1, sortOrder: 1, requiredAmount: 2);
            QuestSO q2 = CreateQuest("story_02", QuestCategory.Historia, chapter: 1, sortOrder: 2,
                prerequisiteQuestIDs: new[] { "story_01" });
            QuestSO qMulti = CreateQuest("sec_after_both", QuestCategory.Secundaria, chapter: 1, sortOrder: 3,
                prerequisiteQuestIDs: new[] { "story_01", "story_02" });

            questManager.allQuests = new List<QuestSO> { q1, q2, qMulti };
            questManager.ReloadQuests();

            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_01"));
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("story_02"),
                "story_02 debe estar Bloqueada hasta completar story_01.");
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("sec_after_both"));

            // Avanzar story_01 hasta ListaParaCobrar: aún no está completada.
            InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 2);
            Assert.AreEqual(QuestState.ListaParaCobrar, questManager.GetQuestState("story_01"));
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("story_02"),
                "Estar lista para cobrar no cumple el prerrequisito hasta que el jugador cobre.");

            // Cobrar story_01 -> story_02 se desbloquea y ocupa el cupo de Historia.
            questManager.CompleteQuest(q1);
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("story_01"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("story_02"),
                "Al cobrar story_01, story_02 debe desbloquearse y activarse automáticamente.");
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("sec_after_both"),
                "sec_after_both sigue bloqueada porque todavía falta story_02.");

            // Completar story_02 -> sec_after_both queda desbloqueada y activa.
            InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 5);
            questManager.CompleteQuest(q2);
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("story_02"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_after_both"),
                "Al cumplirse todos sus prerrequisitos, sec_after_both debe activarse.");
        }

        [Test]
        public void ActiveCap_EnforcesOneHistoriaAndThreeNonHistoria_QueuesOrderedByChapterAndSortOrder()
        {
            // Insertar desordenados para verificar que la activación y la cola ordenan por chapter y sortOrder.
            QuestSO h3 = CreateQuest("h3", QuestCategory.Historia, chapter: 2, sortOrder: 1);
            QuestSO h1 = CreateQuest("h1", QuestCategory.Historia, chapter: 1, sortOrder: 1);
            QuestSO h2 = CreateQuest("h2", QuestCategory.Historia, chapter: 1, sortOrder: 2);

            QuestSO s5 = CreateQuest("s5", QuestCategory.Secundaria, chapter: 3, sortOrder: 1);
            QuestSO s2 = CreateQuest("s2", QuestCategory.Secundaria, chapter: 1, sortOrder: 2);
            QuestSO s4 = CreateQuest("s4", QuestCategory.Diaria, chapter: 2, sortOrder: 1);
            QuestSO s1 = CreateQuest("s1", QuestCategory.Secundaria, chapter: 1, sortOrder: 1);
            QuestSO s3 = CreateQuest("s3", QuestCategory.Secundaria, chapter: 1, sortOrder: 3);

            // Arco de comerciante: excluido del límite 1+3 y de la cola automática.
            QuestSO arcElena = CreateQuest("quest_elena_01", QuestCategory.Comerciante,
                chapter: 0, sortOrder: 0, isPartOfArc: true, merchantID: "elena", parentArcID: "elena");

            questManager.allQuests = new List<QuestSO> { h3, h1, h2, s5, s2, s4, s1, s3, arcElena };
            questManager.ReloadQuests();

            // 1 Historia activa (h1) + 3 no-Historia activas (s1, s2, s3) = 4 activas.
            Assert.AreEqual(4, questManager.activeQuests.Count, "Deben activarse exactamente 1 Historia + 3 no-Historia.");
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("h1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s2"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s3"));

            // El resto queda Disponible en cola ordenada por (chapter, sortOrder).
            IReadOnlyList<QuestSO> queued = questManager.GetQueuedQuests();
            Assert.AreEqual(4, queued.Count, "Deben quedar 4 misiones en cola (h2, h3, s4, s5), sin incluir el arco.");
            Assert.AreEqual("h2", queued[0].questID, "Posición 0 en cola: chapter 1, sortOrder 2.");
            Assert.AreEqual("h3", queued[1].questID, "Posición 1 en cola: chapter 2, sortOrder 1 (h3 < s4 por ID).");
            Assert.AreEqual("s4", queued[2].questID, "Posición 2 en cola: chapter 2, sortOrder 1.");
            Assert.AreEqual("s5", queued[3].questID, "Posición 3 en cola: chapter 3, sortOrder 1.");

            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("h2"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("s4"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("quest_elena_01"));

            // Aceptar el arco manualmente funciona independientemente del cupo 1+3.
            Assert.IsTrue(questManager.CanAcceptArcQuest(arcElena, out _));
            Assert.IsTrue(questManager.AcceptArcQuest(arcElena));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("quest_elena_01"));
            Assert.AreEqual(5, questManager.activeQuests.Count, "El arco aceptado se suma fuera del límite 1+3.");
        }

        [Test]
        public void SlotRelease_ActivatesNextQueuedQuestInCategory_OnClaim()
        {
            QuestSO h1 = CreateQuest("h1", QuestCategory.Historia, chapter: 1, sortOrder: 1, requiredAmount: 1,
                questType: QuestType.CookDishes, targetID: "rec_completo");
            QuestSO h2 = CreateQuest("h2", QuestCategory.Historia, chapter: 1, sortOrder: 2, requiredAmount: 1);

            QuestSO s1 = CreateQuest("s1", QuestCategory.Secundaria, chapter: 1, sortOrder: 1, requiredAmount: 1,
                questType: QuestType.HarvestCrops, targetID: "crop_tomate");
            QuestSO s2 = CreateQuest("s2", QuestCategory.Secundaria, chapter: 1, sortOrder: 2, requiredAmount: 5);
            QuestSO s3 = CreateQuest("s3", QuestCategory.Secundaria, chapter: 1, sortOrder: 3, requiredAmount: 5);
            QuestSO s4 = CreateQuest("s4", QuestCategory.Secundaria, chapter: 2, sortOrder: 1, requiredAmount: 5);

            questManager.allQuests = new List<QuestSO> { h1, h2, s1, s2, s3, s4 };
            questManager.ReloadQuests();

            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("h2"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("s4"));

            // Completar objetivo de s1 sin cobrar todavía: no debe liberar cupo aún.
            InvokePrivate(questManager, "HandleQuestProgress", QuestType.HarvestCrops, "crop_tomate", 1);
            Assert.AreEqual(QuestState.ListaParaCobrar, questManager.GetQuestState("s1"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("s4"),
                "s4 no debe activarse antes de cobrar s1.");

            // Cobrar s1 -> se libera cupo no-Historia y se activa s4; h2 sigue esperando cupo Historia.
            questManager.CompleteQuest(s1);
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("s1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s4"),
                "Al cobrar s1 debe activarse s4 automáticamente desde la cola.");
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("h2"),
                "h2 no debe ocupar un cupo no-Historia.");

            // Avanzar y cobrar h1 -> se libera cupo Historia y se activa h2.
            InvokePrivate(questManager, "HandleQuestProgress", QuestType.CookDishes, "rec_completo", 1);
            questManager.CompleteQuest(h1);
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("h1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("h2"),
                "Al cobrar h1 debe activarse h2 automáticamente desde la cola.");
            Assert.AreEqual(0, questManager.GetQueuedQuests().Count);
        }

        [Test]
        public void LevelUpEvent_UnlocksAndActivatesNewlyEligibleQuests()
        {
            QuestSO h1 = CreateQuest("h_lvl1", QuestCategory.Historia, requiredLevel: 1, chapter: 1, sortOrder: 1);
            QuestSO s1 = CreateQuest("s_lvl1", QuestCategory.Secundaria, requiredLevel: 1, chapter: 1, sortOrder: 1);
            QuestSO sLvl2 = CreateQuest("s_lvl2", QuestCategory.Secundaria, requiredLevel: 2, chapter: 2, sortOrder: 1);
            QuestSO sLvl3 = CreateQuest("s_lvl3", QuestCategory.Secundaria, requiredLevel: 3, chapter: 3, sortOrder: 1);

            questManager.allQuests = new List<QuestSO> { h1, s1, sLvl2, sLvl3 };
            SetPlayerLevel(1);

            // Start() carga misiones y suscribe HandleLevelUp a GameEvents.OnLevelUp.
            InvokePrivate(questManager, "Start");

            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("h_lvl1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s_lvl1"));
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("s_lvl2"));
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("s_lvl3"));

            // Subir a nivel 2 mediante ProgressionManager (dispara GameEvents.OnLevelUp).
            int xpForLevel2 = progressionManager.GetExperienceRequiredForLevel(1);
            progressionManager.AddExperience(xpForLevel2);

            Assert.AreEqual(2, progressionManager.CurrentLevel);
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s_lvl2"),
                "s_lvl2 debe activarse automáticamente al subir a nivel 2.");
            Assert.AreEqual(QuestState.Bloqueada, questManager.GetQuestState("s_lvl3"),
                "s_lvl3 debe seguir Bloqueada en nivel 2.");

            // Subir a nivel 3 -> s_lvl3 también se activa automáticamente.
            int xpForLevel3 = progressionManager.GetExperienceRequiredForLevel(2);
            progressionManager.AddExperience(xpForLevel3);

            Assert.AreEqual(3, progressionManager.CurrentLevel);
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("s_lvl3"),
                "s_lvl3 debe activarse automáticamente al subir a nivel 3.");
        }

        [Test]
        public void SaveCompatibility_SixQuestsWithProgress_PreservesAllActiveAndReadyAndCompleted()
        {
            var quests = new List<QuestSO>();
            for (int i = 1; i <= 8; i++)
            {
                // q6 simula una misión que tras el pase de datos ahora exige nivel 9.
                int reqLevel = i == 6 ? 9 : 1;
                string[] prereqs = i == 5 ? new[] { "quest_missing_prereq" } : new string[0];
                quests.Add(CreateQuest($"sec_{i}", QuestCategory.Secundaria,
                    requiredLevel: reqLevel, prerequisiteQuestIDs: prereqs,
                    chapter: 1, sortOrder: i, requiredAmount: 5));
            }

            // Save v16 previo con 6 misiones con progreso > 0 (una de ellas lista para cobrar) + 1 completada.
            SaveData save = CreateCleanSave(level: 1);
            save.quests.Add(new QuestSaveData { questID = "sec_1", currentProgress = 1, isCompleted = false, isAccepted = true });
            save.quests.Add(new QuestSaveData { questID = "sec_2", currentProgress = 2, isCompleted = false, isAccepted = true });
            save.quests.Add(new QuestSaveData { questID = "sec_3", currentProgress = 3, isCompleted = false, isAccepted = true });
            save.quests.Add(new QuestSaveData { questID = "sec_4", currentProgress = 5, isCompleted = false, isAccepted = true }); // ListaParaCobrar
            save.quests.Add(new QuestSaveData { questID = "sec_5", currentProgress = 2, isCompleted = false, isAccepted = true }); // Prerrequisito no cumplido
            save.quests.Add(new QuestSaveData { questID = "sec_6", currentProgress = 1, isCompleted = false, isAccepted = true }); // requiredLevel = 9
            save.quests.Add(new QuestSaveData { questID = "sec_7", currentProgress = 5, isCompleted = true, isAccepted = true });  // Completada
            // sec_8 no existe en el save: debe quedarse en cola porque ya hay 6 activas (> 3).

            mockSaveManager.CurrentSave = save;
            SetPlayerLevel(1);
            questManager.allQuests = quests;
            questManager.ReloadQuests();

            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_1"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_2"));
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_3"));
            Assert.AreEqual(QuestState.ListaParaCobrar, questManager.GetQuestState("sec_4"),
                "Una misión lista para cobrar en el save nunca debe perder su cobro.");
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_5"),
                "Una misión con progreso guardado no se bloquea por prerrequisitos nuevos.");
            Assert.AreEqual(QuestState.Activa, questManager.GetQuestState("sec_6"),
                "Una misión con progreso guardado no se bloquea por requiredLevel mayor.");
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("sec_7"),
                "Una misión completada conserva su estado Completada.");
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("sec_8"),
                "Una misión nueva sin progreso espera en cola mientras haya más de 3 activas.");

            // Verificar conservación exacta de progreso en cada una de las 6 activas.
            int[] expectedProgress = { 1, 2, 3, 5, 2, 1 };
            for (int i = 0; i < 6; i++)
            {
                string id = $"sec_{i + 1}";
                ActiveQuest aq = questManager.activeQuests.Find(q => q.questData.questID == id);
                Assert.IsNotNull(aq, $"{id} debe permanecer en activeQuests.");
                Assert.AreEqual(expectedProgress[i], aq.currentProgress, $"Progreso intacto para {id}.");
                Assert.IsFalse(aq.isCompleted);
            }

            // Cobrar sec_4 funciona sin perder progreso de las demás.
            questManager.CompleteQuest(quests[3]);
            Assert.AreEqual(QuestState.Completada, questManager.GetQuestState("sec_4"));
            Assert.AreEqual(QuestState.Disponible, questManager.GetQuestState("sec_8"),
                "Aún quedan 5 activas (>= 3), por lo que sec_8 sigue en cola.");
        }

        [Test]
        public void GetNextObjective_PrioritizesHistoria_ThenHighestRelativeProgressSecondary_OrNull()
        {
            QuestSO historia = CreateQuest("story_main", QuestCategory.Historia, chapter: 1, sortOrder: 1, requiredAmount: 5);
            QuestSO secLowRatio = CreateQuest("sec_low", QuestCategory.Secundaria, chapter: 1, sortOrder: 1, requiredAmount: 10);
            QuestSO secHighRatio = CreateQuest("sec_high", QuestCategory.Secundaria, chapter: 1, sortOrder: 2, requiredAmount: 2);

            SaveData save = CreateCleanSave(level: 1);
            save.quests.Add(new QuestSaveData { questID = "story_main", currentProgress = 0, isCompleted = false, isAccepted = true }); // 0%
            save.quests.Add(new QuestSaveData { questID = "sec_low", currentProgress = 3, isCompleted = false, isAccepted = true });    // 30% (3/10)
            save.quests.Add(new QuestSaveData { questID = "sec_high", currentProgress = 1, isCompleted = false, isAccepted = true });   // 50% (1/2)

            mockSaveManager.CurrentSave = save;
            questManager.allQuests = new List<QuestSO> { historia, secLowRatio, secHighRatio };
            questManager.ReloadQuests();

            // 1) Historia activa (0%) tiene prioridad sobre secundarias con mayor progreso (50%).
            Assert.AreSame(historia, questManager.GetNextObjective(),
                "GetNextObjective debe priorizar la misión de Historia activa.");

            // 2) Historia lista para cobrar sigue teniendo máxima prioridad.
            ActiveQuest histAQ = questManager.activeQuests.Find(q => q.questData == historia);
            histAQ.currentProgress = 5;
            Assert.AreEqual(QuestState.ListaParaCobrar, questManager.GetQuestState("story_main"));
            Assert.AreSame(historia, questManager.GetNextObjective(),
                "GetNextObjective debe priorizar Historia lista para cobrar.");

            // 3) Al completar Historia, elige la secundaria con mayor progreso relativo (1/2 = 50% > 3/10 = 30%).
            questManager.CompleteQuest(historia);
            Assert.AreSame(secHighRatio, questManager.GetNextObjective(),
                "Sin Historia activa, debe elegir la secundaria con mayor progreso relativo.");

            // 4) Al completar todas las misiones activas, devuelve null.
            ActiveQuest highAQ = questManager.activeQuests.Find(q => q.questData == secHighRatio);
            highAQ.currentProgress = 2;
            questManager.CompleteQuest(highAQ);

            ActiveQuest lowAQ = questManager.activeQuests.Find(q => q.questData == secLowRatio);
            lowAQ.currentProgress = 10;
            questManager.CompleteQuest(lowAQ);

            Assert.IsNull(questManager.GetNextObjective(),
                "Cuando no quedan misiones activas, GetNextObjective debe devolver null.");
        }

        [Test]
        public void ReloadIdempotency_LoadingQuestsTwice_DoesNotDuplicateActiveQuests()
        {
            QuestSO h1 = CreateQuest("h1", QuestCategory.Historia, chapter: 1, sortOrder: 1, requiredAmount: 4);
            QuestSO h2 = CreateQuest("h2", QuestCategory.Historia, chapter: 1, sortOrder: 2, requiredAmount: 4);
            QuestSO s1 = CreateQuest("s1", QuestCategory.Secundaria, chapter: 1, sortOrder: 1, requiredAmount: 4);
            QuestSO s2 = CreateQuest("s2", QuestCategory.Secundaria, chapter: 1, sortOrder: 2, requiredAmount: 4);
            QuestSO s3 = CreateQuest("s3", QuestCategory.Secundaria, chapter: 1, sortOrder: 3, requiredAmount: 4);
            QuestSO s4 = CreateQuest("s4", QuestCategory.Secundaria, chapter: 1, sortOrder: 4, requiredAmount: 4);
            QuestSO arc = CreateQuest("arc_elena_01", QuestCategory.Comerciante, isPartOfArc: true, merchantID: "elena", parentArcID: "elena");

            SaveData save = CreateCleanSave(level: 1);
            save.quests.Add(new QuestSaveData { questID = "s1", currentProgress = 2, isCompleted = false, isAccepted = true });
            save.quests.Add(new QuestSaveData { questID = "arc_elena_01", currentProgress = 1, isCompleted = false, isAccepted = true });
            mockSaveManager.CurrentSave = save;

            // Incluir incluso una referencia duplicada en allQuests para validar robustez.
            questManager.allQuests = new List<QuestSO> { h1, h1, h2, s1, s2, s3, s4, arc };

            questManager.ReloadQuests();
            InvokePrivate(questManager, "SyncToSave");

            int firstCount = questManager.activeQuests.Count;
            var firstIDs = new List<string>();
            foreach (var aq in questManager.activeQuests) firstIDs.Add(aq.questData.questID);

            // Recargar por segunda y tercera vez.
            questManager.ReloadQuests();
            InvokePrivate(questManager, "SyncToSave");
            questManager.ReloadQuests();

            Assert.AreEqual(firstCount, questManager.activeQuests.Count,
                "Recargar misiones múltiples veces no debe aumentar ni duplicar activeQuests.");
            Assert.AreEqual(5, questManager.activeQuests.Count,
                "Deben mantenerse exactamente 1 Historia + 3 Secundarias + 1 arco aceptado.");

            var uniqueIDs = new HashSet<string>();
            foreach (var aq in questManager.activeQuests)
            {
                Assert.IsTrue(uniqueIDs.Add(aq.questData.questID),
                    $"No debe existir un questID duplicado en activeQuests: {aq.questData.questID}");
            }

            CollectionAssert.AreEquivalent(firstIDs, uniqueIDs);

            ActiveQuest s1After = questManager.activeQuests.Find(q => q.questData.questID == "s1");
            Assert.IsNotNull(s1After);
            Assert.AreEqual(2, s1After.currentProgress, "El progreso guardado debe permanecer intacto al recargar.");

            Assert.AreEqual(2, questManager.GetQueuedQuests().Count,
                "La cola (h2 y s4) debe mantenerse idéntica tras recargar.");
        }

        // ------------------------------------------------------------------
        // Helpers de construcción y aislamiento de pruebas
        // ------------------------------------------------------------------

        private QuestSO CreateQuest(
            string id,
            QuestCategory category = QuestCategory.Secundaria,
            int requiredLevel = 1,
            string[] prerequisiteQuestIDs = null,
            int chapter = 0,
            int sortOrder = 0,
            int requiredAmount = 5,
            QuestType questType = QuestType.ServeCustomers,
            string targetID = "",
            bool isPartOfArc = false,
            string merchantID = "",
            string parentArcID = "")
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.title = "Título " + id;
            quest.description = "Descripción " + id;
            quest.questType = questType;
            quest.targetID = targetID;
            quest.requiredAmount = requiredAmount;
            quest.rewardCoins = 100;
            quest.rewardXP = 0;
            quest.rewardReputation = 0;
            quest.category = category;
            quest.requiredLevel = requiredLevel;
            if (prerequisiteQuestIDs != null)
            {
                quest.prerequisiteQuestIDs = prerequisiteQuestIDs;
            }
            quest.chapter = chapter;
            quest.sortOrder = sortOrder;
            quest.isPartOfArc = isPartOfArc;
            quest.merchantID = merchantID;
            quest.parentArcID = parentArcID;
            createdQuests.Add(quest);
            return quest;
        }

        private static SaveData CreateCleanSave(int level)
        {
            return new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                starterItemsGranted = true,
                level = level,
                experience = 0
            };
        }

        private void SetPlayerLevel(int level)
        {
            SetPrivateField(progressionManager, "currentLevel", level);
            SetPrivateField(progressionManager, "currentExperience", 0);
            if (mockSaveManager != null && mockSaveManager.CurrentSave != null)
            {
                mockSaveManager.CurrentSave.level = level;
            }
        }

        private static void InvokePrivate(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, $"No se encontró el método privado {method} en {target.GetType().Name}.");
            info.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo privado {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void ClearSingleton(Type type, string fieldOrPropertyName)
        {
            SetSingleton(type, fieldOrPropertyName, null);
        }

        private static void SetSingleton(Type type, string propertyOrFieldName, object value)
        {
            var property = type.GetProperty(propertyOrFieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            var field = type.GetField(propertyOrFieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + propertyOrFieldName + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            field?.SetValue(null, value);
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
            go = null;
        }
    }
}
#endif
