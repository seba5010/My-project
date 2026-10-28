using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    [System.Serializable]
    public class ActiveQuest
    {
        public QuestSO questData;
        public int currentProgress;
        public bool isCompleted;

        // Merchant tracking fields (Phase 2+)
        /// <summary>
        /// ID of the merchant associated with this quest
        /// </summary>
        public string merchantID = "";

        /// <summary>
        /// Relationship change applied when quest completes
        /// </summary>
        public int relationshipChange = 0;

        /// <summary>
        /// Current progress in the merchant's story arc (0 = no arc, 1-3 = chapter progress)
        /// </summary>
        public int merchantArcProgress = 0;

        /// <summary>
        /// Si el jugador aceptó esta misión de arco desde el puesto del comerciante
        /// (las misiones laterales se auto-activan y quedan marcadas como aceptadas).
        /// </summary>
        public bool isAccepted = false;

        /// <summary>
        /// Whether this quest is part of a merchant's story arc
        /// </summary>
        public bool isPartOfArc => questData != null && questData.isPartOfArc;

        /// <summary>
        /// ID of the parent arc quest, if this is a child quest in an arc
        /// </summary>
        public string parentArcID => questData != null ? questData.parentArcID : "";
    }

    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        [Header("Quest Database")]
        public List<QuestSO> allQuests = new List<QuestSO>();
        public List<ActiveQuest> activeQuests = new List<ActiveQuest>();

        // Merchant relationship tracking (Phase 2+)
        /// <summary>
        /// Current relationship level with each merchant (0-10 scale)
        /// </summary>
        [SerializeField]
        public Dictionary<string, int> merchantRelationships = new Dictionary<string, int>();

        /// <summary>
        /// Current story chapter for each merchant's active arc
        /// </summary>
        [SerializeField]
        public Dictionary<string, int> merchantStoryChapters = new Dictionary<string, int>();

        /// <summary>
        /// Player's current narrative attitude
        /// </summary>
        public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;

        /// <summary>Solo hay seguimiento cuando el usuario fija una misión expresamente.</summary>
        public string PinnedQuestID => SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
            ? SaveManager.Instance.CurrentSave.pinnedQuestID ?? "" : "";

        public ActiveQuest GetPinnedQuest()
        {
            string id = PinnedQuestID;
            if (string.IsNullOrEmpty(id) || activeQuests == null) return null;
            return activeQuests.Find(q => q != null && q.questData != null &&
                q.questData.questID == id && q.isAccepted && !q.isCompleted);
        }

        /// <summary>Una ID vacía elimina el seguimiento; nunca elige otra misión por su cuenta.</summary>
        public bool SetPinnedQuest(string questID)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) return false;
            string id = questID ?? "";
            if (!string.IsNullOrEmpty(id) &&
                (activeQuests == null || !activeQuests.Exists(q => q != null && q.questData != null &&
                    q.questData.questID == id && q.isAccepted && !q.isCompleted))) return false;
            if (save.pinnedQuestID == id) return true;
            save.pinnedQuestID = id;
            SaveManager.Instance.MarkDirty();
            return true;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (allQuests == null || allQuests.Count == 0)
            {
                allQuests = new List<QuestSO>(Resources.LoadAll<QuestSO>("Quests"));
            }
            LoadQuests();
            LoadMerchantRelationshipsFromSave();
            InitializeMerchantRelationships();
            GameEvents.OnQuestProgressMade += HandleQuestProgress;
        }

        private void OnDestroy()
        {
            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            if (Instance == this) Instance = null;
        }

        public void StartMerchantMission(string merchantID, string missionID)
        {
            GameEvents.TriggerMerchantMissionStarted(merchantID, missionID);
            GameEvents.TriggerQuestProgressMade(QuestType.StartMerchantMission, missionID, 1);
        }

        private void InitializeMerchantRelationships()
        {
            // Claves en minúscula para coincidir con CharacterSO.characterID ("elena", "bruno", ...),
            // QuestSO.merchantID y QuestSO.parentArcID; DialogueManager consulta con estos ids.
            string[] merchantNames = { "elena", "bruno", "tomas", "marina", "amelia", "lucas", "sofia" };
            foreach (var name in merchantNames)
            {
                if (!merchantRelationships.ContainsKey(name))
                {
                    merchantRelationships[name] = 0;
                }
                if (!merchantStoryChapters.ContainsKey(name))
                {
                    merchantStoryChapters[name] = 0;
                }
            }
        }

        private void LoadMerchantRelationshipsFromSave()
        {
            // Load from save if available
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                if (SaveManager.Instance.CurrentSave.merchantRelationships != null)
                {
                    merchantRelationships = NormalizeMerchantKeys(SaveManager.Instance.CurrentSave.merchantRelationships);
                }
                if (SaveManager.Instance.CurrentSave.merchantStoryChapters != null)
                {
                    merchantStoryChapters = NormalizeMerchantKeys(SaveManager.Instance.CurrentSave.merchantStoryChapters);
                }
                playerAttitude = SaveManager.Instance.CurrentSave.playerAttitude;
            }
        }

        /// <summary>
        /// Normaliza las claves de los diccionarios de comerciantes a minúsculas (ids canónicos:
        /// "elena", "bruno", ...). Migra partidas antiguas que guardaron nombres capitalizados
        /// ("Elena") y evita duplicados al fusionar claves equivalentes.
        /// </summary>
        private static Dictionary<string, int> NormalizeMerchantKeys(Dictionary<string, int> source)
        {
            var normalized = new Dictionary<string, int>();
            if (source == null) return normalized;

            foreach (var pair in source)
            {
                if (string.IsNullOrEmpty(pair.Key)) continue;

                string key = pair.Key.Trim().ToLowerInvariant();
                if (normalized.TryGetValue(key, out int existing))
                {
                    normalized[key] = Mathf.Max(existing, pair.Value);
                }
                else
                {
                    normalized[key] = pair.Value;
                }
            }

            return normalized;
        }

        public void SaveMerchantRelationships()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.merchantRelationships = new Dictionary<string, int>(merchantRelationships);
                SaveManager.Instance.CurrentSave.merchantStoryChapters = new Dictionary<string, int>(merchantStoryChapters);
                SaveManager.Instance.CurrentSave.playerAttitude = playerAttitude;
            }
        }

        // ------------------------------------------------------------------
        // Fase 3-4 (Narrativa): aceptación de misiones de arco, gated por
        // orden correlativo (_01→_02→_03) y actitud en el capítulo final.
        // ------------------------------------------------------------------

        /// <summary>
        /// Nivel de relación actual con un comerciante (0 si no existe la clave).
        /// </summary>
        public int GetMerchantRelationship(string merchantID)
        {
            if (string.IsNullOrEmpty(merchantID)) return 0;
            return merchantRelationships.TryGetValue(merchantID.ToLowerInvariant(), out int level) ? level : 0;
        }

        /// <summary>
        /// Capítulo de historia actual de un comerciante (0-3).
        /// </summary>
        public int GetMerchantStoryChapter(string merchantID)
        {
            if (string.IsNullOrEmpty(merchantID)) return 0;
            return merchantStoryChapters.TryGetValue(merchantID.ToLowerInvariant(), out int chapter) ? chapter : 0;
        }

        /// <summary>
        /// Aplica un cambio de relación con un comerciante, con saturación 0-10.
        /// Dispara GameEvents.OnMerchantRelationshipChanged cuando el nivel cambia.
        /// </summary>
        public int AddMerchantRelationship(string merchantID, int delta)
        {
            if (string.IsNullOrEmpty(merchantID) || delta == 0) return GetMerchantRelationship(merchantID);

            string key = merchantID.ToLowerInvariant();
            if (!merchantRelationships.ContainsKey(key))
            {
                merchantRelationships[key] = 0;
            }

            int previous = merchantRelationships[key];
            merchantRelationships[key] = Mathf.Clamp(previous + delta, 0, 10);

            if (merchantRelationships[key] != previous)
            {
                GameEvents.TriggerMerchantRelationshipChanged(key, merchantRelationships[key]);
                Debug.Log($"[QuestManager] Relación con {key}: {previous} → {merchantRelationships[key]}");
            }

            return merchantRelationships[key];
        }

        /// <summary>
        /// Nombre para mostrar de una actitud narrativa (español chileno).
        /// </summary>
        public static string GetAttitudeDisplayName(NarrativeAttitude attitude)
        {
            switch (attitude)
            {
                case NarrativeAttitude.Curioso: return "Curioso";
                case NarrativeAttitude.Acogedor: return "Acogedor";
                case NarrativeAttitude.Pragmatico:
                default: return "Pragmático";
            }
        }

        /// <summary>
        /// Misiones de arco de un comerciante, ordenadas canónicamente (_01, _02, _03).
        /// </summary>
        private List<QuestSO> GetArcQuestsOrdered(string merchantID)
        {
            var result = new List<QuestSO>();
            if (string.IsNullOrEmpty(merchantID) || allQuests == null) return result;

            string key = merchantID.ToLowerInvariant();
            foreach (var qSO in allQuests)
            {
                if (qSO == null || !qSO.isPartOfArc) continue;
                string parent = string.IsNullOrEmpty(qSO.parentArcID) ? qSO.merchantID : qSO.parentArcID;
                if (!string.IsNullOrEmpty(parent) && parent.ToLowerInvariant() == key)
                {
                    result.Add(qSO);
                }
            }

            result.Sort((a, b) => string.CompareOrdinal(a.questID, b.questID));
            return result;
        }

        /// <summary>
        /// ¿La misión indicada ya está en el diario activo (aceptada o completada)?
        /// </summary>
        public bool IsArcQuestAccepted(string questID)
        {
            if (string.IsNullOrEmpty(questID) || activeQuests == null) return false;
            foreach (var aq in activeQuests)
            {
                if (aq != null && aq.questData != null && aq.questData.questID == questID) return true;
            }
            return false;
        }

        /// <summary>
        /// ¿La misión indicada ya fue completada?
        /// </summary>
        public bool IsQuestCompleted(string questID)
        {
            if (string.IsNullOrEmpty(questID) || activeQuests == null) return false;
            foreach (var aq in activeQuests)
            {
                if (aq != null && aq.questData != null && aq.questData.questID == questID)
                {
                    return aq.isCompleted;
                }
            }
            return false;
        }

        /// <summary>
        /// Abre el diario de misiones en la interfaz de teléfono.
        /// Si ya está abierto, lo cierra. Si no, lo abre en la vista de misiones.
        /// </summary>
        public void OpenQuestJournal()
        {
            if (PhoneUIController.Instance != null)
            {
                PhoneUIController.Instance.OpenToView(PhoneUIController.View.Misiones);
            }
            else if (QuestUI.Instance != null)
            {
                QuestUI.Instance.Toggle();
            }
        }

        /// <summary>
        /// Misión de arco aceptada y aún no completada de un comerciante (null si no hay).
        /// </summary>
        public ActiveQuest GetActiveArcQuest(string merchantID)
        {
            if (activeQuests == null) return null;
            var ordered = GetArcQuestsOrdered(merchantID);
            foreach (var qSO in ordered)
            {
                foreach (var aq in activeQuests)
                {
                    if (aq != null && aq.questData == qSO && !aq.isCompleted) return aq;
                }
            }
            return null;
        }

        /// <summary>
        /// Siguiente misión del arco de un comerciante que aún no se ha completado
        /// (puede estar ya aceptada). Null si el arco está completo o no existe.
        /// </summary>
        public QuestSO GetNextArcQuest(string merchantID)
        {
            var ordered = GetArcQuestsOrdered(merchantID);
            foreach (var qSO in ordered)
            {
                if (!IsQuestCompleted(qSO.questID)) return qSO;
            }
            return null;
        }

        /// <summary>
        /// Verifica si una misión de arco puede aceptarse ahora: no aceptada aún,
        /// orden correlativo respetado y actitud del jugador si la misión la exige.
        /// </summary>
        public bool CanAcceptArcQuest(QuestSO quest, out string reason)
        {
            reason = "";
            if (quest == null)
            {
                reason = "No hay misión disponible.";
                return false;
            }

            if (IsArcQuestAccepted(quest.questID))
            {
                reason = IsQuestCompleted(quest.questID) ? "Misión ya completada." : "Misión ya aceptada.";
                return false;
            }

            // Orden: todas las misiones anteriores del mismo arco deben estar completadas.
            var ordered = GetArcQuestsOrdered(quest.merchantID);
            foreach (var qSO in ordered)
            {
                if (qSO == quest) break;
                if (!IsQuestCompleted(qSO.questID))
                {
                    reason = $"Primero completa \"{qSO.title}\".";
                    return false;
                }
            }

            // Actitud: solo el capítulo final de cada arco pide la actitud preferida.
            if (quest.requiresSpecificAttitude && playerAttitude != quest.requiredAttitude)
            {
                reason = $"Requiere actitud: {GetAttitudeDisplayName(quest.requiredAttitude)}.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Acepta una misión de arco: la agrega al diario activo y la persiste.
        /// </summary>
        public bool AcceptArcQuest(QuestSO quest)
        {
            if (!CanAcceptArcQuest(quest, out _)) return false;

            var aq = new ActiveQuest
            {
                questData = quest,
                currentProgress = 0,
                isCompleted = false,
                merchantID = quest.merchantID,
                relationshipChange = quest.relationshipChange,
                isAccepted = true
            };
            activeQuests.Add(aq);

            GameEvents.TriggerMerchantMissionStarted(quest.merchantID, quest.questID);
            SaveMerchantRelationships();
            SyncToSave();

            Debug.Log($"[QuestManager] Misión aceptada: \"{quest.title}\" ({quest.questID}) de {quest.merchantID}");
            return true;
        }

        /// <summary>
        /// Acepta la siguiente misión disponible del arco de un comerciante.
        /// </summary>
        public bool TryAcceptNextArcQuest(string merchantID, out QuestSO acceptedQuest)
        {
            acceptedQuest = null;
            var next = GetNextArcQuest(merchantID);
            if (next == null) return false;
            if (!AcceptArcQuest(next)) return false;
            acceptedQuest = next;
            return true;
        }

        private void LoadQuests()
        {
            activeQuests.Clear();

            // Check save
            Dictionary<string, QuestSaveData> savedDict = new Dictionary<string, QuestSaveData>();
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                foreach (var q in SaveManager.Instance.CurrentSave.quests)
                {
                    savedDict[q.questID] = q;
                }
            }

            foreach (var qSO in allQuests)
            {
                if (qSO == null) continue;

                bool hasSave = savedDict.TryGetValue(qSO.questID, out var sData);

                // Fase 3 (narrativa): las misiones de arco ya no se auto-activan.
                // Solo entran al diario si el jugador las aceptó en el puesto del comerciante.
                // Migración de partidas previas: una entrada guardada con progreso,
                // completada o marcada como aceptada implica que la misión estaba activa.
                bool wasAccepted = hasSave && (sData.isAccepted || sData.isCompleted || sData.currentProgress > 0);
                if (qSO.isPartOfArc && !wasAccepted) continue;

                ActiveQuest aq = new ActiveQuest
                {
                    questData = qSO,
                    currentProgress = 0,
                    isCompleted = false,
                    merchantID = qSO.merchantID,
                    relationshipChange = qSO.relationshipChange,
                    isAccepted = true
                };

                if (hasSave)
                {
                    aq.currentProgress = sData.currentProgress;
                    aq.isCompleted = sData.isCompleted;

                    // Restore merchant fields from save
                    if (sData.merchantID != null)
                        aq.merchantID = sData.merchantID;
                    if (sData.relationshipChange != 0)
                        aq.relationshipChange = sData.relationshipChange;
                    if (sData.merchantArcProgress != 0)
                        aq.merchantArcProgress = sData.merchantArcProgress;
                }

                activeQuests.Add(aq);
            }
        }

        /// <summary>
        /// Una misión está lista para reclamar cuando alcanzó su objetivo pero
        /// todavía no fue cerrada. La recompensa se acredita únicamente al reclamar.
        /// </summary>
        public bool IsReadyToClaim(ActiveQuest q)
        {
            if (q == null || q.questData == null || q.isCompleted) return false;
            int required = Mathf.Max(1, q.questData.requiredAmount);
            return q.currentProgress >= required;
        }

        private void HandleQuestProgress(QuestType type, string targetID, int amount)
        {
            foreach (var q in activeQuests)
            {
                if (q.isCompleted || q.questData == null) continue;

                if (q.questData.questType == type)
                {
                    if (string.IsNullOrEmpty(q.questData.targetID) || q.questData.targetID == targetID)
                    {
                        bool wasReady = IsReadyToClaim(q);
                        int required = Mathf.Max(1, q.questData.requiredAmount);

                        if (type == QuestType.ReachRecipeStars || type == QuestType.ReachTotalMasteryStars)
                        {
                            q.currentProgress = Mathf.Max(q.currentProgress, amount);
                        }
                        else
                        {
                            q.currentProgress = Mathf.Min(q.currentProgress + amount, required);
                        }

                        // El cierre y la recompensa son explícitos: el jugador debe
                        // reclamar desde el HUD o el teléfono. Así una misión nunca
                        // entrega su recompensa dos veces ni queda "completada" sin
                        // que el jugador vea el cobro.
                        if (!wasReady && IsReadyToClaim(q))
                        {
                            GameEvents.TriggerQuestReadyToClaim(q.questData);
                        }
                    }
                }
            }
            SaveMerchantRelationships();
            SyncToSave();
        }

        public void CompleteQuest(QuestSO questSO)
        {
            if (questSO == null) return;
            var aq = activeQuests.Find(q => q.questData == questSO);
            if (aq != null) CompleteQuest(aq);
        }

        public void CompleteQuest(ActiveQuest q)
        {
            if (q == null || q.questData == null || q.isCompleted) return;
            if (!IsReadyToClaim(q)) return;

            q.isCompleted = true;
            q.currentProgress = Mathf.Max(1, q.questData.requiredAmount);
            // Al cobrar la misión fijada, ocultar el HUD sin elegir una sustituta.
            if (PinnedQuestID == q.questData.questID) SetPinnedQuest("");

            // Apply merchant relationship changes (saturado 0-10, con evento para UI)
            if (!string.IsNullOrEmpty(q.merchantID) && q.relationshipChange != 0)
            {
                AddMerchantRelationship(q.merchantID, q.relationshipChange);
            }

            // Apply arc progress (Fase 4): recálculo idempotente del capítulo desde las
            // misiones de arco completadas. El capítulo equivale al número de misiones
            // cerradas (0-3) y no depende del orden histórico de guardado.
            if (q.isPartOfArc && !string.IsNullOrEmpty(q.parentArcID))
            {
                string arcKey = q.parentArcID.ToLowerInvariant();

                int totalInArc = 0;
                int completedInArc = 0;
                if (allQuests != null)
                {
                    foreach (var qSO in allQuests)
                    {
                        if (qSO == null || !qSO.isPartOfArc) continue;
                        string parent = string.IsNullOrEmpty(qSO.parentArcID) ? qSO.merchantID : qSO.parentArcID;
                        if (string.IsNullOrEmpty(parent) || parent.ToLowerInvariant() != arcKey) continue;

                        totalInArc++;
                        if (IsQuestCompleted(qSO.questID)) completedInArc++;
                    }
                }

                if (totalInArc == 0) totalInArc = 3; // respaldo si los assets están fuera de allQuests

                bool arcComplete = completedInArc >= totalInArc;
                merchantStoryChapters[arcKey] = arcComplete ? 3 : Mathf.Clamp(completedInArc, 0, 3);

                Debug.Log(arcComplete
                    ? $"[QuestManager] Arco de historia completado para {arcKey} (bono de relación +2 de cierre)"
                    : $"[QuestManager] Progreso en arco {arcKey}: {merchantStoryChapters[arcKey]}/3");

                if (arcComplete)
                {
                    // Bono de cierre de arco: con las 3 misiones (+1 c/u), el comerciante
                    // cierra en relación 5 y desbloquea el saludo de nivel 5.
                    AddMerchantRelationship(arcKey, 2);
                }

                GameEvents.TriggerCharacterStoryProgressed(arcKey, merchantStoryChapters[arcKey]);
            }

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(q.questData.rewardCoins);
                EconomyManager.Instance.AddExperience(q.questData.rewardXP);

                if (q.questData.rewardReputation > 0)
                {
                    EconomyManager.Instance.ModifyReputation(q.questData.rewardReputation);
                }
            }

            if (q.questData.unlockedRecipeReward != null && RecipeManager.Instance != null)
            {
                RecipeManager.Instance.UnlockRecipe(q.questData.unlockedRecipeReward.recipeID);
            }

            // Persistir el cobro antes de emitir eventos de presentación. Si un
            // listener de UI lanza una excepción, la misión ya quedó cerrada en el
            // guardado y no puede volver a cobrarse al recargar.
            SyncToSave();

            Debug.Log($"[QuestManager] ¡Misión completada: {q.questData.title}!");
            GameEvents.TriggerQuestCompleted(q.questData);

            if (!string.IsNullOrEmpty(q.merchantID))
            {
                GameEvents.TriggerMerchantMissionCompleted(q.merchantID, q.questData.questID);
            }
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.quests.Clear();
                foreach (var q in activeQuests)
                {
                    SaveManager.Instance.CurrentSave.quests.Add(new QuestSaveData
                    {
                        questID = q.questData.questID,
                        currentProgress = q.currentProgress,
                        isCompleted = q.isCompleted,
                        isAccepted = q.isAccepted,

                        // Save merchant fields
                        merchantID = q.merchantID,
                        relationshipChange = q.relationshipChange,
                        merchantArcProgress = q.merchantArcProgress
                    });
                }
                // Save merchant relationships and story chapters
                SaveManager.Instance.CurrentSave.merchantRelationships = new Dictionary<string, int>(merchantRelationships);
                SaveManager.Instance.CurrentSave.merchantStoryChapters = new Dictionary<string, int>(merchantStoryChapters);
                SaveManager.Instance.CurrentSave.playerAttitude = playerAttitude;
                SaveManager.Instance.MarkDirty();
            }
        }
    }
}
