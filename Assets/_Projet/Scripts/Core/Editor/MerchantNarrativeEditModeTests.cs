#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA automatizado de las Fases 3-5 del sistema narrativo de comerciantes
    /// (Character_Narrative_Vitacora.md):
    ///  - integridad de los 7 CharacterSO + CharacterDialogueModifiers (líneas por actitud),
    ///  - canonicalidad de los 21 QuestSO de arco (orden _01→_02→_03, actitud en el final),
    ///  - gating de aceptación en QuestManager (orden + actitud),
    ///  - progresión de relación 0-10 y capítulos 0-3 con bono de cierre,
    ///  - contrato de persistencia (QuestSaveData.isAccepted en JSON).
    ///
    /// Se ejecutan en EditMode sin Play Mode (no tocan escenas ni partidas reales).
    /// </summary>
    public class MerchantNarrativeEditModeTests
    {
        private static readonly string[] MerchantIDs = { "elena", "bruno", "tomas", "marina", "amelia", "lucas", "sofia" };

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static QuestManager CreateQuestManager()
        {
            var go = new GameObject("QuestManager_NarrativeTest");
            var qm = go.AddComponent<QuestManager>();
            qm.allQuests = new List<QuestSO>(Resources.LoadAll<QuestSO>("Quests"));
            // L2-05 agregó requiredLevel a los arcos: estos tests validan orden y actitud,
            // no el nivel, así que el jugador simulado tiene nivel alto.
            var cachedLevelField = typeof(QuestManager)
                .GetField("cachedLevelFromEvent", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(cachedLevelField, "QuestManager.cachedLevelFromEvent not found");
            cachedLevelField.SetValue(qm, 50);
            return qm;
        }

        // Diarias del sorteo VDC-L3-01: categoría Diaria o id con prefijo "daily_" (mismo criterio
        // que QuestManager.IsManagedDailyQuest cuando no hay partida guardada).
        private static bool IsDailyQuest(QuestSO q)
        {
            if (q == null) return false;
            if (QuestManager.GetEffectiveCategory(q) == QuestCategory.Diaria) return true;
            return !string.IsNullOrEmpty(q.questID)
                && q.questID.StartsWith("daily_", System.StringComparison.OrdinalIgnoreCase);
        }

        private static void MarkElenaPrerequisiteCompleted(QuestManager qm)
        {
            qm.activeQuests.Add(new ActiveQuest
            {
                questData = FindQuest(qm, "story_02_completo"),
                isAccepted = true,
                isCompleted = true
            });
        }

        private static void DestroyQuestManager(QuestManager qm)
        {
            if (qm != null) Object.DestroyImmediate(qm.gameObject);
        }

        private static void InvokeLoadQuests(QuestManager qm)
        {
            typeof(QuestManager)
                .GetMethod("LoadQuests", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(qm, null);
        }

        private static void InvokeQuestProgress(QuestManager qm, QuestType type, string targetID, int amount)
        {
            typeof(QuestManager)
                .GetMethod("HandleQuestProgress", BindingFlags.NonPublic | BindingFlags.Instance)
                .Invoke(qm, new object[] { type, targetID, amount });
        }

        private static QuestSO FindQuest(QuestManager qm, string questID)
        {
            foreach (var q in qm.allQuests)
            {
                if (q != null && q.questID == questID) return q;
            }
            return null;
        }

        private static List<QuestSO> LoadArcQuests(string merchantID)
        {
            var result = new List<QuestSO>();
            foreach (var q in Resources.LoadAll<QuestSO>("Quests"))
            {
                if (q != null && q.isPartOfArc && q.merchantID == merchantID) result.Add(q);
            }
            result.Sort((a, b) => string.CompareOrdinal(a.questID, b.questID));
            return result;
        }

        // ------------------------------------------------------------------
        // 1. Integridad de assets de personajes (Fases 1-5)
        // ------------------------------------------------------------------

        [Test]
        public void MerchantCharacters_HaveIdentityAndAttitudeLines()
        {
            foreach (string id in MerchantIDs)
            {
                var so = Resources.Load<CharacterSO>($"Characters/{id}");
                Assert.NotNull(so, $"Falta Resources/Characters/{id}.asset");
                Assert.IsTrue(so.isMerchant, $"{id} debe tener isMerchant=true");
                Assert.IsTrue(so.hasStoryArc, $"{id} debe tener hasStoryArc=true");
                Assert.AreEqual(id, so.characterID.ToLowerInvariant(), $"{id} debe tener characterID canónico lower-case");
                Assert.NotNull(so.dialogueModifiers, $"{id} debe tener CharacterDialogueModifiers enlazado");
                Assert.AreEqual(3, so.relatedQuests != null ? so.relatedQuests.Count : 0,
                    $"{id} debe declarar exactly 3 quests de arco en relatedQuests");

                // Fase 5: las 3 líneas por actitud deben estar autoradas (español chileno).
                var mods = so.dialogueModifiers;
                Assert.IsFalse(string.IsNullOrWhiteSpace(mods.GetAttitudeLine(NarrativeAttitude.Pragmatico)),
                    $"{id} debe tener pragmaticoLine autorada");
                Assert.IsFalse(string.IsNullOrWhiteSpace(mods.GetAttitudeLine(NarrativeAttitude.Curioso)),
                    $"{id} debe tener curiosoLine autorada");
                Assert.IsFalse(string.IsNullOrWhiteSpace(mods.GetAttitudeLine(NarrativeAttitude.Acogedor)),
                    $"{id} debe tener acogedorLine autorada");
            }
        }

        [Test]
        public void GetAttitudeLine_MapsEachAttitude()
        {
            var mods = ScriptableObject.CreateInstance<CharacterDialogueModifiers>();
            mods.pragmaticoLine = "linea-p";
            mods.curiosoLine = "linea-c";
            mods.acogedorLine = "linea-a";

            Assert.AreEqual("linea-p", mods.GetAttitudeLine(NarrativeAttitude.Pragmatico));
            Assert.AreEqual("linea-c", mods.GetAttitudeLine(NarrativeAttitude.Curioso));
            Assert.AreEqual("linea-a", mods.GetAttitudeLine(NarrativeAttitude.Acogedor));

            Object.DestroyImmediate(mods);
        }

        [Test]
        public void GetAttitudeDisplayName_ReturnsSpanishLabels()
        {
            Assert.AreEqual("Pragmático", QuestManager.GetAttitudeDisplayName(NarrativeAttitude.Pragmatico));
            Assert.AreEqual("Curioso", QuestManager.GetAttitudeDisplayName(NarrativeAttitude.Curioso));
            Assert.AreEqual("Acogedor", QuestManager.GetAttitudeDisplayName(NarrativeAttitude.Acogedor));
        }

        // ------------------------------------------------------------------
        // 2. Canonicalidad de los 21 QuestSO de arco (Fase 3)
        // ------------------------------------------------------------------

        [Test]
        public void MerchantArcQuests_AreCanonical_WithAttitudeGateOnFinalChapter()
        {
            foreach (string id in MerchantIDs)
            {
                var arc = LoadArcQuests(id);
                Assert.AreEqual(3, arc.Count, $"{id} debe tener exactamente 3 quests de arco (_01, _02, _03)");

                for (int i = 0; i < arc.Count; i++)
                {
                    var q = arc[i];
                    Assert.AreEqual($"{id}", q.parentArcID, $"{q.questID} debe apuntar a parentArcID={id}");
                    Assert.AreEqual(1, q.relationshipChange, $"{q.questID} debe entregar +1 de relación");
                    Assert.IsFalse(string.IsNullOrEmpty(q.title), $"{q.questID} debe tener título");
                    Assert.IsFalse(string.IsNullOrEmpty(q.description), $"{q.questID} debe tener descripción");
                    Assert.AreEqual(id, q.merchantID, $"{q.questID} debe declarar merchantID={id}");

                    bool isFinal = (i == arc.Count - 1);
                    Assert.AreEqual(isFinal, q.requiresSpecificAttitude,
                        $"{q.questID}: solo el capítulo final debe exigir actitud específica");
                }
            }
        }

        // ------------------------------------------------------------------
        // 3. Gating de aceptación (Fase 3)
        // ------------------------------------------------------------------

        [Test]
        public void LoadQuests_ArcQuestsStartLocked_LateralQuestsStayActive()
        {
            var qm = CreateQuestManager();
            try
            {
                InvokeLoadQuests(qm);

                int expectedLateral = 0;
                foreach (var q in qm.allQuests)
                {
                    if (q != null && !q.isPartOfArc) expectedLateral++;
                }

                Assert.Greater(expectedLateral, 0, "Deben existir quests laterales en Resources/Quests");

                // Contrato VDC-L2-02: como máximo 1 de Historia + 3 no-Historia activas a la vez;
                // las laterales desbloqueadas que no caben esperan en cola, sin perderse.
                // L4-12: las diarias (VDC-L3-01) las activa solo el sorteo del día y van fuera del
                // tope 1+3 (QuestManager.CountActiveSlots / CollectEligibleQueuedQuests las excluyen).
                // Este test es anterior a L3-01, así que se descuentan de los conteos de cupo y de cola.
                int historiaActivas = 0;
                int diariasActivas = 0;
                foreach (var aq in qm.activeQuests)
                {
                    if (aq.questData == null) continue;
                    if (IsDailyQuest(aq.questData)) { diariasActivas++; continue; }
                    if (QuestManager.GetEffectiveCategory(aq.questData) == QuestCategory.Historia) historiaActivas++;
                }
                Assert.LessOrEqual(historiaActivas, 1, "Máximo 1 misión de Historia activa");
                Assert.LessOrEqual(qm.activeQuests.Count - historiaActivas - diariasActivas, 3, "Máximo 3 misiones no-Historia activas");
                Assert.Greater(qm.activeQuests.Count, 0, "Sin partida guardada debe haber al menos una lateral activa");

                int desbloqueadas = 0;
                foreach (var q in qm.allQuests)
                {
                    if (q != null && !q.isPartOfArc && !IsDailyQuest(q) && qm.GetQuestState(q.questID) != QuestState.Bloqueada) desbloqueadas++;
                }
                Assert.AreEqual(desbloqueadas, qm.activeQuests.Count - diariasActivas + qm.GetQueuedQuests().Count,
                    "Toda lateral desbloqueada debe estar activa o en cola (las de arco esperan aceptación)");

                foreach (var aq in qm.activeQuests)
                {
                    Assert.IsNotNull(aq.questData);
                    Assert.IsFalse(aq.questData.isPartOfArc, "Ninguna quest de arco debe auto-activarse");
                    Assert.IsTrue(aq.isAccepted, "Las quests laterales quedan marcadas como aceptadas");
                }
            }
            finally
            {
                DestroyQuestManager(qm);
            }
        }

        [Test]
        public void AcceptArcQuest_EnforcesOrderAndAttitude()
        {
            var qm = CreateQuestManager();
            try
            {
                var q01 = FindQuest(qm, "quest_elena_01");
                var q02 = FindQuest(qm, "quest_elena_02");
                var q03 = FindQuest(qm, "quest_elena_03");
                Assert.NotNull(q01);
                Assert.NotNull(q02);
                Assert.NotNull(q03);

                // Orden: no se puede aceptar _02 ni _03 antes de completar _01.
                string reason;
                Assert.IsFalse(qm.CanAcceptArcQuest(q02, out reason), "No debe aceptarse _02 sin completar _01");
                Assert.IsTrue(reason.Contains("Primero completa"), $"Razón esperada de orden, recibida: {reason}");
                Assert.IsFalse(qm.AcceptArcQuest(q03), "No debe aceptarse _03 fuera de orden");

                Assert.IsFalse(qm.CanAcceptArcQuest(q01, out _));
                MarkElenaPrerequisiteCompleted(qm);
                // Aceptar _01 y completarla.
                Assert.IsTrue(qm.AcceptArcQuest(q01), "Debe poder aceptarse _01");
                Assert.IsTrue(qm.IsArcQuestAccepted("quest_elena_01"));
                Assert.AreEqual(2, qm.activeQuests.Count, "El diario debe contener la misión aceptada");

                InvokeQuestProgress(qm, q01.questType, q01.targetID, q01.requiredAmount);
                Assert.IsFalse(qm.IsQuestCompleted("quest_elena_01"), "_01 queda lista para reclamar");
                qm.CompleteQuest(q01);
                Assert.IsTrue(qm.IsQuestCompleted("quest_elena_01"), "_01 debe quedar completada al reclamar");

                // Aceptar _02 y completarla para desbloquear el capítulo final.
                Assert.IsTrue(qm.AcceptArcQuest(q02), "Debe poder aceptarse _02 tras completar _01");
                InvokeQuestProgress(qm, q02.questType, q02.targetID, q02.requiredAmount);
                qm.CompleteQuest(q02);

                // Actitud: _03 (capítulo final de Elena) requiere Curioso.
                qm.playerAttitude = NarrativeAttitude.Pragmatico;
                Assert.IsFalse(qm.CanAcceptArcQuest(q03, out reason), "Con actitud Pragmático, _03 debe estar bloqueada");
                Assert.IsTrue(reason.Contains("Requiere actitud"), $"Razón esperada de actitud, recibida: {reason}");

                qm.playerAttitude = NarrativeAttitude.Curioso;
                Assert.IsTrue(qm.CanAcceptArcQuest(q03, out reason), $"Con actitud Curioso, _03 debe poder aceptarse: {reason}");

                // La misión lateral sigue activa y no interfiere.
                foreach (var aq in qm.activeQuests)
                {
                    Assert.IsFalse(aq.questData.isPartOfArc && aq.questData.merchantID != "elena",
                        "No deben existir quests de arco de otros comerciantes");
                }
            }
            finally
            {
                DestroyQuestManager(qm);
            }
        }

        // ------------------------------------------------------------------
        // 4. Progresión: relación 0-10 y capítulos 0-3 (Fase 4)
        // ------------------------------------------------------------------

        [Test]
        public void QuestProgress_AdvancesRelationshipAndChapter_WithArcCompletionBonus()
        {
            var qm = CreateQuestManager();
            MarkElenaPrerequisiteCompleted(qm);
            int relationshipEvents = 0;
            int storyEvents = 0;
            System.Action<string, int> onRelationship = (id, level) => { if (id == "elena") relationshipEvents++; };
            System.Action<string, int> onStory = (id, chapter) => { if (id == "elena") storyEvents++; };
            GameEvents.OnMerchantRelationshipChanged += onRelationship;
            GameEvents.OnCharacterStoryProgressed += onStory;

            try
            {
                var q01 = FindQuest(qm, "quest_elena_01");
                var q02 = FindQuest(qm, "quest_elena_02");
                var q03 = FindQuest(qm, "quest_elena_03");

                qm.playerAttitude = NarrativeAttitude.Curioso;

                Assert.AreEqual(0, qm.GetMerchantRelationship("elena"));
                Assert.AreEqual(0, qm.GetMerchantStoryChapter("elena"));

                Assert.IsTrue(qm.AcceptArcQuest(q01));
                InvokeQuestProgress(qm, q01.questType, q01.targetID, q01.requiredAmount);
                Assert.IsFalse(qm.IsQuestCompleted("quest_elena_01"), "La misión queda lista para reclamar");
                qm.CompleteQuest(q01);
                Assert.AreEqual(1, qm.GetMerchantRelationship("elena"), "Cada misión de arco suma +1 de relación");
                Assert.AreEqual(1, qm.GetMerchantStoryChapter("elena"), "Capítulo 1 tras la primera misión");

                Assert.IsTrue(qm.AcceptArcQuest(q02));
                InvokeQuestProgress(qm, q02.questType, q02.targetID, q02.requiredAmount);
                qm.CompleteQuest(q02);
                Assert.AreEqual(2, qm.GetMerchantRelationship("elena"));
                Assert.AreEqual(2, qm.GetMerchantStoryChapter("elena"), "Capítulo 2 tras la segunda misión");

                Assert.IsTrue(qm.AcceptArcQuest(q03), "El capítulo final debe aceptarse con la actitud correcta");
                InvokeQuestProgress(qm, q03.questType, q03.targetID, q03.requiredAmount);
                qm.CompleteQuest(q03);

                Assert.AreEqual(3, qm.GetMerchantStoryChapter("elena"), "Capítulo 3 al cerrar el arco");
                Assert.AreEqual(5, qm.GetMerchantRelationship("elena"),
                    "3 misiones (+1 c/u) + bono de cierre (+2) = relación 5");
                Assert.GreaterOrEqual(relationshipEvents, 4, "La UI debe recibir eventos de relación (3 misiones + cierre)");
                Assert.GreaterOrEqual(storyEvents, 3, "La UI debe recibir eventos de progreso de historia");

                // Idempotencia: recompletar una misión ya cerrada no altera nada.
                InvokeQuestProgress(qm, q01.questType, q01.targetID, q01.requiredAmount);
                Assert.AreEqual(5, qm.GetMerchantRelationship("elena"), "No debe duplicarse el bono del arco");
                Assert.AreEqual(3, qm.GetMerchantStoryChapter("elena"));
            }
            finally
            {
                GameEvents.OnMerchantRelationshipChanged -= onRelationship;
                GameEvents.OnCharacterStoryProgressed -= onStory;
                DestroyQuestManager(qm);
            }
        }

        [Test]
        public void AddMerchantRelationship_ClampsBetween0And10()
        {
            var qm = CreateQuestManager();
            try
            {
                Assert.AreEqual(7, qm.AddMerchantRelationship("bruno", 7));
                Assert.AreEqual(10, qm.AddMerchantRelationship("bruno", 9), "Debe saturar en 10");
                Assert.AreEqual(0, qm.AddMerchantRelationship("bruno", -15), "Debe saturar en 0");
                Assert.AreEqual(2, qm.AddMerchantRelationship("bruno", 2));
                Assert.AreEqual(2, qm.GetMerchantRelationship("bruno"));
                Assert.AreEqual(0, qm.GetMerchantRelationship("comerciante_inexistente"));
            }
            finally
            {
                DestroyQuestManager(qm);
            }
        }

        // ------------------------------------------------------------------
        // 5. Persistencia (Fase 3) y contrato de datos
        // ------------------------------------------------------------------

        [Test]
        public void QuestSaveData_RoundTripsIsAccepted_ThroughJson()
        {
            var original = new QuestSaveData
            {
                questID = "quest_elena_01",
                currentProgress = 2,
                isCompleted = false,
                isAccepted = true,
                merchantID = "elena",
                relationshipChange = 1
            };

            string json = JsonUtility.ToJson(original);
            Assert.IsTrue(json.Contains("isAccepted"), "El JSON debe incluir isAccepted");

            var restored = JsonUtility.FromJson<QuestSaveData>(json);
            Assert.IsTrue(restored.isAccepted, "isAccepted debe sobrevivir el roundtrip");
            Assert.AreEqual(original.questID, restored.questID);
            Assert.AreEqual(original.currentProgress, restored.currentProgress);
            Assert.AreEqual(original.merchantID, restored.merchantID);
        }

        [Test]
        public void QuestSO_RequiresAttitudeDefaultsToFalse()
        {
            var so = ScriptableObject.CreateInstance<QuestSO>();
            Assert.IsFalse(so.requiresSpecificAttitude, "El flag de actitud debe ser opt-in (default false)");
            Object.DestroyImmediate(so);
        }
    }
}
#endif
