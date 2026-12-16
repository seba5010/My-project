using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    public enum QuestState
    {
        Bloqueada,
        Disponible,
        Activa,
        ListaParaCobrar,
        Completada
    }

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

        /// <summary>
        /// Evento estático disparado cuando el jugador cobra efectivamente la recompensa de una misión (VDC-L2-08).
        /// </summary>
        public static event System.Action<QuestSO> OnQuestRewardClaimed;

        /// <summary>
        /// Evento estático disparado cuando cambia la lista, estado o progreso de misiones gestionadas.
        /// </summary>
        public static event System.Action OnQuestsChanged;

        /// <summary>
        /// Evento estático disparado al completar las 3 misiones diarias del día y otorgar el bono de racha (VDC-L3-01).
        /// Parámetros: (nuevaRacha, bonoDeOro).
        /// </summary>
        public static event System.Action<int, int> OnDailyStreakBonusAwarded;

        public const int MaxActiveHistoriaQuests = 1;
        public const int MaxActiveNonHistoriaQuests = 3;
        public const int DailyQuestsPerDay = 3;
        public const int DailyStreakBonusPerDay = 50;
        public const int DailyStreakBonusCap = 500;

        public int DailyStreak => SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
            ? Mathf.Max(0, SaveManager.Instance.CurrentSave.dailyStreak) : 0;

        public int DailyQuestsDay => SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
            ? Mathf.Max(0, SaveManager.Instance.CurrentSave.dailyQuestsDay) : 0;

        public bool DailyBonusClaimedToday => SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
            && SaveManager.Instance.CurrentSave.dailyBonusClaimedToday;

        [Header("Quest Database")]
        public List<QuestSO> allQuests = new List<QuestSO>();
        public List<ActiveQuest> activeQuests = new List<ActiveQuest>();

        // Respaldo de nivel recibido por evento si ProgressionManager no está instanciado.
        private int cachedLevelFromEvent = 0;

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
            if (HasDailyQuestsInPool())
            {
                EnsureDailyQuestsForCurrentDay();
            }
            LoadMerchantRelationshipsFromSave();
            InitializeMerchantRelationships();
            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            GameEvents.OnQuestProgressMade += HandleQuestProgress;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnNewDay -= HandleNewDay;
            GameEvents.OnNewDay += HandleNewDay;
        }

        private void OnDestroy()
        {
            GameEvents.OnQuestProgressMade -= HandleQuestProgress;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnNewDay -= HandleNewDay;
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
        /// orden correlativo respetado, actitud del jugador si la misión la exige,
        /// y nivel del jugador desbloqueado para la receta objetivo.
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

            // Nivel: el jugador debe alcanzar el requiredLevel de la misión.
            int playerLevel = GetPlayerLevel();
            if (playerLevel < quest.requiredLevel)
            {
                reason = $"Disponible en nivel {quest.requiredLevel}.";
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
            GameEvents.TriggerQuestProgressMade(QuestType.StartMerchantMission, quest.questID, 1);
            SaveMerchantRelationships();
            SyncToSave();
            RaiseQuestsChanged();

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

        // ------------------------------------------------------------------
        // Columna de progresión (VDC-L2-02): estados, cupos 1+3, cola y
        // selección del próximo objetivo.
        // ------------------------------------------------------------------

        /// <summary>
        /// Resuelve la categoría efectiva de una misión: si pertenece a un arco o
        /// tiene merchantID asignado, se trata como Comerciante.
        /// </summary>
        public static QuestCategory GetEffectiveCategory(QuestSO quest)
        {
            if (quest == null) return QuestCategory.Secundaria;
            if (quest.isPartOfArc || !string.IsNullOrEmpty(quest.merchantID))
            {
                return QuestCategory.Comerciante;
            }
            return quest.category;
        }

        /// <summary>
        /// Recarga las misiones de forma idempotente respetando el guardado actual.
        /// </summary>
        public void ReloadQuests()
        {
            LoadQuests();
        }

        /// <summary>
        /// Calcula el estado actual de una misión en la columna de progresión.
        /// Una misión ya activa, lista para cobrar o completada conserva su estado
        /// aunque sus requisitos hayan cambiado tras una actualización.
        /// </summary>
        public QuestState GetQuestState(string questID)
        {
            if (string.IsNullOrEmpty(questID)) return QuestState.Bloqueada;

            ActiveQuest aq = FindActiveQuest(questID);
            if (aq != null)
            {
                if (aq.isCompleted) return QuestState.Completada;
                if (IsReadyToClaim(aq)) return QuestState.ListaParaCobrar;
                if (aq.isAccepted) return QuestState.Activa;
            }

            QuestSO qSO = FindQuestSO(questID);
            if (qSO == null) return QuestState.Bloqueada;

            return AreUnlockRequirementsMet(qSO, GetPlayerLevel())
                ? QuestState.Disponible
                : QuestState.Bloqueada;
        }

        /// <summary>
        /// Devuelve la misión que el jugador debe mirar ahora: primero la de Historia
        /// activa o lista para cobrar; luego la no-Historia activa con mayor progreso
        /// relativo; null si no hay misiones activas.
        /// </summary>
        public QuestSO GetNextObjective()
        {
            if (activeQuests == null || activeQuests.Count == 0) return null;

            ActiveQuest bestHistoria = null;
            ActiveQuest bestOther = null;

            for (int i = 0; i < activeQuests.Count; i++)
            {
                var aq = activeQuests[i];
                if (aq == null || aq.questData == null || !aq.isAccepted || aq.isCompleted) continue;

                if (GetEffectiveCategory(aq.questData) == QuestCategory.Historia)
                {
                    if (bestHistoria == null || IsBetterObjectiveCandidate(aq, bestHistoria))
                    {
                        bestHistoria = aq;
                    }
                }
                else
                {
                    if (bestOther == null || IsBetterObjectiveCandidate(aq, bestOther))
                    {
                        bestOther = aq;
                    }
                }
            }

            if (bestHistoria != null) return bestHistoria.questData;
            return bestOther != null ? bestOther.questData : null;
        }

        /// <summary>
        /// Devuelve las misiones desbloqueadas en espera de cupo, ordenadas por
        /// chapter y sortOrder. Excluye arcos de comerciante (aceptación manual).
        /// </summary>
        public IReadOnlyList<QuestSO> GetQueuedQuests()
        {
            return CollectEligibleQueuedQuests(GetPlayerLevel()).AsReadOnly();
        }

        private int GetPlayerLevel()
        {
            if (ProgressionManager.Instance != null)
            {
                // QuestManager y ProgressionManager cargan en Start() sin orden garantizado:
                // si ProgressionManager aún no leyó el save, su nivel sigue en 1. Se toma el mayor.
                int saveLevel = (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                    ? SaveManager.Instance.CurrentSave.level : 1;
                return Mathf.Max(1, Mathf.Max(ProgressionManager.Instance.CurrentLevel, saveLevel));
            }
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                return Mathf.Max(1, Mathf.Max(SaveManager.Instance.CurrentSave.level, cachedLevelFromEvent));
            }
            return Mathf.Max(1, cachedLevelFromEvent);
        }

        private bool AreUnlockRequirementsMet(QuestSO quest, int playerLevel)
        {
            if (quest == null) return false;

            int minLevel = Mathf.Max(1, quest.requiredLevel);
            if (playerLevel < minLevel) return false;

            if (quest.prerequisiteQuestIDs != null)
            {
                for (int i = 0; i < quest.prerequisiteQuestIDs.Length; i++)
                {
                    string prereqID = quest.prerequisiteQuestIDs[i];
                    if (string.IsNullOrWhiteSpace(prereqID)) continue;
                    if (!IsQuestCompleted(prereqID)) return false;
                }
            }

            return true;
        }

        private ActiveQuest FindActiveQuest(string questID)
        {
            if (string.IsNullOrEmpty(questID) || activeQuests == null) return null;
            for (int i = 0; i < activeQuests.Count; i++)
            {
                var aq = activeQuests[i];
                if (aq != null && aq.questData != null && aq.questData.questID == questID)
                {
                    return aq;
                }
            }
            return null;
        }

        private QuestSO FindQuestSO(string questID)
        {
            if (string.IsNullOrEmpty(questID) || allQuests == null) return null;
            for (int i = 0; i < allQuests.Count; i++)
            {
                var qSO = allQuests[i];
                if (qSO != null && qSO.questID == questID)
                {
                    return qSO;
                }
            }
            return null;
        }

        private static int CompareQuestOrder(QuestSO a, QuestSO b)
        {
            if (ReferenceEquals(a, b)) return 0;
            if (a == null) return 1;
            if (b == null) return -1;

            int cmp = a.chapter.CompareTo(b.chapter);
            if (cmp != 0) return cmp;

            cmp = a.sortOrder.CompareTo(b.sortOrder);
            if (cmp != 0) return cmp;

            return string.CompareOrdinal(a.questID ?? string.Empty, b.questID ?? string.Empty);
        }

        private void CountActiveManagedQuests(out int activeHistoria, out int activeNonHistoria)
        {
            activeHistoria = 0;
            activeNonHistoria = 0;
            if (activeQuests == null) return;

            for (int i = 0; i < activeQuests.Count; i++)
            {
                var aq = activeQuests[i];
                if (aq == null || aq.questData == null || !aq.isAccepted || aq.isCompleted) continue;
                // Los arcos de comerciante se aceptan manualmente y no consumen cupo 1+3.
                if (aq.questData.isPartOfArc) continue;
                // VDC-L3-01: las misiones diarias gestionadas por el sorteo diario se cuentan aparte del tope 1+3.
                if (IsManagedDailyQuest(aq.questData)) continue;

                if (GetEffectiveCategory(aq.questData) == QuestCategory.Historia)
                {
                    activeHistoria++;
                }
                else
                {
                    activeNonHistoria++;
                }
            }
        }

        private List<QuestSO> CollectEligibleQueuedQuests(int playerLevel)
        {
            var queued = new List<QuestSO>();
            if (allQuests == null) return queued;

            var seenIDs = new HashSet<string>();
            for (int i = 0; i < allQuests.Count; i++)
            {
                var qSO = allQuests[i];
                if (qSO == null || qSO.isPartOfArc) continue;
                // VDC-L3-01: las diarias gestionadas se activan únicamente por sorteo diario, no por la cola 1+3.
                if (IsManagedDailyQuest(qSO)) continue;

                string id = qSO.questID;
                if (!string.IsNullOrEmpty(id))
                {
                    if (!seenIDs.Add(id)) continue;
                    if (FindActiveQuest(id) != null) continue;
                }
                else if (activeQuests != null && activeQuests.Exists(aq => aq != null && aq.questData == qSO))
                {
                    continue;
                }

                if (!AreUnlockRequirementsMet(qSO, playerLevel)) continue;
                queued.Add(qSO);
            }

            queued.Sort(CompareQuestOrder);
            return queued;
        }

        private int FillAvailableQuestSlots(int playerLevel)
        {
            CountActiveManagedQuests(out int activeHistoria, out int activeNonHistoria);
            if (activeHistoria >= MaxActiveHistoriaQuests && activeNonHistoria >= MaxActiveNonHistoriaQuests)
            {
                return 0;
            }

            var candidates = CollectEligibleQueuedQuests(playerLevel);
            int activated = 0;

            for (int i = 0; i < candidates.Count; i++)
            {
                var qSO = candidates[i];
                bool isHistoria = GetEffectiveCategory(qSO) == QuestCategory.Historia;

                if (isHistoria)
                {
                    if (activeHistoria >= MaxActiveHistoriaQuests) continue;
                    activeQuests.Add(CreateActiveQuest(qSO, null));
                    activeHistoria++;
                    activated++;
                }
                else
                {
                    if (activeNonHistoria >= MaxActiveNonHistoriaQuests) continue;
                    activeQuests.Add(CreateActiveQuest(qSO, null));
                    activeNonHistoria++;
                    activated++;
                }

                if (activeHistoria >= MaxActiveHistoriaQuests && activeNonHistoria >= MaxActiveNonHistoriaQuests)
                {
                    break;
                }
            }

            return activated;
        }

        private static ActiveQuest CreateActiveQuest(QuestSO qSO, QuestSaveData sData)
        {
            var aq = new ActiveQuest
            {
                questData = qSO,
                currentProgress = 0,
                isCompleted = false,
                merchantID = qSO.merchantID,
                relationshipChange = qSO.relationshipChange,
                isAccepted = true
            };

            if (sData != null)
            {
                aq.currentProgress = sData.currentProgress;
                aq.isCompleted = sData.isCompleted;

                if (sData.merchantID != null)
                    aq.merchantID = sData.merchantID;
                if (sData.relationshipChange != 0)
                    aq.relationshipChange = sData.relationshipChange;
                if (sData.merchantArcProgress != 0)
                    aq.merchantArcProgress = sData.merchantArcProgress;
            }

            return aq;
        }

        private bool IsBetterObjectiveCandidate(ActiveQuest candidate, ActiveQuest currentBest)
        {
            bool candidateReady = IsReadyToClaim(candidate);
            bool bestReady = IsReadyToClaim(currentBest);
            if (candidateReady != bestReady) return candidateReady;

            float candidateRatio = GetRelativeProgress(candidate);
            float bestRatio = GetRelativeProgress(currentBest);
            if (!Mathf.Approximately(candidateRatio, bestRatio))
            {
                return candidateRatio > bestRatio;
            }

            return CompareQuestOrder(candidate.questData, currentBest.questData) < 0;
        }

        private static float GetRelativeProgress(ActiveQuest aq)
        {
            if (aq == null || aq.questData == null) return 0f;
            int required = Mathf.Max(1, aq.questData.requiredAmount);
            return Mathf.Clamp01((float)aq.currentProgress / required);
        }

        private void HandleLevelUp(int newLevel)
        {
            if (ProgressionManager.Instance == null && newLevel > cachedLevelFromEvent)
            {
                cachedLevelFromEvent = newLevel;
            }

            int effectiveLevel = Mathf.Max(GetPlayerLevel(), newLevel);
            int activated = FillAvailableQuestSlots(effectiveLevel);
            if (activated > 0)
            {
                SyncToSave();
                RaiseQuestsChanged();
            }
        }

        private void LoadQuests()
        {
            if (activeQuests == null) activeQuests = new List<ActiveQuest>();
            activeQuests.Clear();
            cachedLevelFromEvent = 0;

            // Indexar entradas del guardado por questID sin perder progreso si hubiera duplicados.
            var savedDict = new Dictionary<string, QuestSaveData>();
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null && SaveManager.Instance.CurrentSave.quests != null)
            {
                foreach (var q in SaveManager.Instance.CurrentSave.quests)
                {
                    if (q == null || string.IsNullOrEmpty(q.questID)) continue;
                    if (savedDict.TryGetValue(q.questID, out var existing))
                    {
                        savedDict[q.questID] = new QuestSaveData
                        {
                            questID = q.questID,
                            currentProgress = Mathf.Max(existing.currentProgress, q.currentProgress),
                            isCompleted = existing.isCompleted || q.isCompleted,
                            isAccepted = existing.isAccepted || q.isAccepted,
                            merchantID = !string.IsNullOrEmpty(q.merchantID) ? q.merchantID : existing.merchantID,
                            relationshipChange = q.relationshipChange != 0 ? q.relationshipChange : existing.relationshipChange,
                            merchantArcProgress = Mathf.Max(existing.merchantArcProgress, q.merchantArcProgress)
                        };
                    }
                    else
                    {
                        savedDict[q.questID] = q;
                    }
                }
            }

            if (allQuests == null) return;

            var seenIDs = new HashSet<string>();
            var uniqueQuests = new List<QuestSO>();
            for (int i = 0; i < allQuests.Count; i++)
            {
                var qSO = allQuests[i];
                if (qSO == null) continue;
                if (!string.IsNullOrEmpty(qSO.questID) && !seenIDs.Add(qSO.questID)) continue;
                uniqueQuests.Add(qSO);
            }

            // Pasada 1: restaurar arcos aceptados y toda misión guardada con progreso > 0,
            // lista para cobrar o completada (compatibilidad de guardado aunque supere el límite).
            var previouslyAcceptedZeroProgress = new List<QuestSO>();
            for (int i = 0; i < uniqueQuests.Count; i++)
            {
                var qSO = uniqueQuests[i];
                QuestSaveData sData = null;
                bool hasSave = !string.IsNullOrEmpty(qSO.questID) && savedDict.TryGetValue(qSO.questID, out sData);

                if (qSO.isPartOfArc)
                {
                    // Las misiones de arco solo entran al diario si el jugador las aceptó
                    // o si ya tienen progreso/cierre en una partida previa.
                    bool wasAccepted = hasSave && (sData.isAccepted || sData.isCompleted || sData.currentProgress > 0);
                    if (wasAccepted)
                    {
                        activeQuests.Add(CreateActiveQuest(qSO, sData));
                    }
                    continue;
                }

                if (IsManagedDailyQuest(qSO))
                {
                    var currentSave = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                    bool isTodayDaily = currentSave != null
                        && currentSave.dailyQuestIDs != null
                        && !string.IsNullOrEmpty(qSO.questID)
                        && currentSave.dailyQuestIDs.Contains(qSO.questID);

                    if (isTodayDaily)
                    {
                        var dailyAq = CreateActiveQuest(qSO, hasSave ? sData : null);
                        if (currentSave.dailyCompletedQuestIDs != null
                            && currentSave.dailyCompletedQuestIDs.Contains(qSO.questID))
                        {
                            dailyAq.isCompleted = true;
                            dailyAq.currentProgress = Mathf.Max(dailyAq.currentProgress, Mathf.Max(1, qSO.requiredAmount));
                        }
                        activeQuests.Add(dailyAq);
                    }
                    continue;
                }

                if (hasSave)
                {
                    bool readyFromSave = sData.currentProgress >= Mathf.Max(1, qSO.requiredAmount);
                    if (sData.isCompleted || sData.currentProgress > 0 || readyFromSave)
                    {
                        activeQuests.Add(CreateActiveQuest(qSO, sData));
                    }
                    else if (sData.isAccepted)
                    {
                        previouslyAcceptedZeroProgress.Add(qSO);
                    }
                }
            }

            int currentLevel = GetPlayerLevel();

            // Pasada 2: preservar misiones previamente aceptadas sin progreso si están
            // desbloqueadas y caben dentro del cupo 1+3 (evita reordenar una partida al recargar).
            if (previouslyAcceptedZeroProgress.Count > 0)
            {
                previouslyAcceptedZeroProgress.Sort(CompareQuestOrder);
                CountActiveManagedQuests(out int activeHistoria, out int activeNonHistoria);

                for (int i = 0; i < previouslyAcceptedZeroProgress.Count; i++)
                {
                    var qSO = previouslyAcceptedZeroProgress[i];
                    if (!AreUnlockRequirementsMet(qSO, currentLevel)) continue;

                    bool isHistoria = GetEffectiveCategory(qSO) == QuestCategory.Historia;
                    if (isHistoria)
                    {
                        if (activeHistoria >= MaxActiveHistoriaQuests) continue;
                        activeQuests.Add(CreateActiveQuest(qSO, savedDict[qSO.questID]));
                        activeHistoria++;
                    }
                    else
                    {
                        if (activeNonHistoria >= MaxActiveNonHistoriaQuests) continue;
                        activeQuests.Add(CreateActiveQuest(qSO, savedDict[qSO.questID]));
                        activeNonHistoria++;
                    }
                }
            }

            // Pasada 3: llenar los cupos libres (1 Historia + 3 no-Historia) desde la cola.
            FillAvailableQuestSlots(currentLevel);
            RaiseQuestsChanged();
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
            if (activeQuests == null) return;

            for (int i = 0; i < activeQuests.Count; i++)
            {
                var q = activeQuests[i];
                if (q == null || !q.isAccepted || q.isCompleted || q.questData == null) continue;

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
            RaiseQuestsChanged();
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
            bool arcJustCompleted = false;
            string completedArcMerchantKey = "";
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
                    arcJustCompleted = true;
                    completedArcMerchantKey = arcKey;
                }

                GameEvents.TriggerCharacterStoryProgressed(arcKey, merchantStoryChapters[arcKey]);
            }

            if (EconomyManager.Instance != null)
            {
                // L2-03b: las recompensas de misión no cuentan para EarnCoins
                EconomyManager.Instance.AddCoins(q.questData.rewardCoins, CoinSource.Recompensa);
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

            // VDC-L3-01: actualizar progreso de encargos diarios y otorgar bono de racha al completar las 3.
            TryAdvanceDailyStreak(q.questData);

            // Al cerrar la misión se puede liberar cupo o desbloquear dependientes en cola.
            FillAvailableQuestSlots(GetPlayerLevel());

            // Persistir el cobro antes de emitir eventos de presentación. Si un
            // listener de UI lanza una excepción, la misión ya quedó cerrada en el
            // guardado y no puede volver a cobrarse al recargar.
            SyncToSave();

            Debug.Log($"[QuestManager] ¡Misión completada: {q.questData.title}!");
            GameEvents.TriggerQuestCompleted(q.questData);
            RaiseQuestRewardClaimed(q.questData);
            RaiseQuestsChanged();

            if (!string.IsNullOrEmpty(q.merchantID))
            {
                GameEvents.TriggerMerchantMissionCompleted(q.merchantID, q.questData.questID);
            }

            if (arcJustCompleted)
            {
                try
                {
                    NotifyArcCompletionReward(q.questData, completedArcMerchantKey);
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        /// <summary>
        /// VDC-L3-04: construye el mensaje de esquina al cerrar el arco de un comerciante
        /// cuando la misión de cierre define una receta o ingrediente exclusivo.
        /// </summary>
        public static string BuildArcCompletionCornerMessage(QuestSO closingQuest, string merchantID)
        {
            if (closingQuest == null) return null;

            string merchantName = !string.IsNullOrWhiteSpace(closingQuest.storySpeakerName)
                ? closingQuest.storySpeakerName.Trim()
                : (!string.IsNullOrWhiteSpace(merchantID)
                    ? char.ToUpperInvariant(merchantID[0]) + merchantID.Substring(1)
                    : "Comerciante");

            if (closingQuest.unlockedRecipeReward != null)
            {
                string recipeName = !string.IsNullOrWhiteSpace(closingQuest.unlockedRecipeReward.recipeName)
                    ? closingQuest.unlockedRecipeReward.recipeName.Trim()
                    : closingQuest.unlockedRecipeReward.recipeID;
                if (!string.IsNullOrWhiteSpace(recipeName))
                {
                    return $"¡Arco de {merchantName} completado! Receta exclusiva desbloqueada: {recipeName}.";
                }
            }

            if (!string.IsNullOrWhiteSpace(closingQuest.targetID))
            {
                IngredientSO ing = Resources.Load<IngredientSO>($"Ingredients/{closingQuest.targetID}")
                                ?? Resources.Load<IngredientSO>(closingQuest.targetID);
                if (ing != null)
                {
                    string ingName = !string.IsNullOrWhiteSpace(ing.ingredientName) ? ing.ingredientName.Trim() : ing.ingredientID;
                    if (!string.IsNullOrWhiteSpace(ingName))
                    {
                        return $"¡Arco de {merchantName} completado! Ingrediente exclusivo disponible: {ingName}.";
                    }
                }
            }

            return null;
        }

        private static void NotifyArcCompletionReward(QuestSO closingQuest, string merchantID)
        {
            string message = BuildArcCompletionCornerMessage(closingQuest, merchantID);
            if (string.IsNullOrEmpty(message)) return;

            if (!HUDController.NotifyPlayer(message, 6f) && HUDController.Instance == null)
            {
                HUDController hud = FindAnyObjectByType<HUDController>(FindObjectsInactive.Include);
                if (hud != null)
                {
                    hud.ShowNotification(message, 6f);
                }
            }
        }

        private static void RaiseQuestRewardClaimed(QuestSO quest)
        {
            var handlers = OnQuestRewardClaimed;
            if (handlers == null) return;

            foreach (System.Delegate d in handlers.GetInvocationList())
            {
                if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                try
                {
                    ((System.Action<QuestSO>)d).Invoke(quest);
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private static void RaiseQuestsChanged()
        {
            var handlers = OnQuestsChanged;
            if (handlers == null) return;

            foreach (System.Delegate d in handlers.GetInvocationList())
            {
                if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                try
                {
                    ((System.Action)d).Invoke();
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        private static void RaiseDailyStreakBonusAwarded(int streak, int bonusCoins)
        {
            var handlers = OnDailyStreakBonusAwarded;
            if (handlers == null) return;

            foreach (System.Delegate d in handlers.GetInvocationList())
            {
                if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                try
                {
                    ((System.Action<int, int>)d).Invoke(streak, bonusCoins);
                }
                catch (System.Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        // ------------------------------------------------------------------
        // Encargos diarios (VDC-L3-01): sorteo determinístico por día y nivel,
        // conteo aparte del tope 1+3, racha consecutiva y bono de oro.
        // ------------------------------------------------------------------

        /// <summary>
        /// Calcula el bono de oro por completar las 3 misiones diarias del día:
        /// 50 * racha con tope máximo de 500.
        /// </summary>
        public static int CalculateDailyStreakBonus(int streak)
        {
            if (streak <= 0) return 0;
            return Mathf.Min(DailyStreakBonusCap, streak * DailyStreakBonusPerDay);
        }

        /// <summary>
        /// Calcula una semilla determinística a partir del día de juego (y un salt opcional).
        /// </summary>
        public static int ComputeDailySeed(int gameDay, int seedSalt = 0)
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 31 + Mathf.Max(1, gameDay) * 73856093;
                hash = hash * 31 + seedSalt * 19349663;
                hash ^= 0x517CC1B7;
                return hash;
            }
        }

        /// <summary>
        /// Sortea de forma determinística hasta <paramref name="count"/> misiones de categoría
        /// <see cref="QuestCategory.Diaria"/> elegibles para <paramref name="playerLevel"/> usando
        /// la semilla indicada (Fisher-Yates sobre el pool ordenado por questID).
        /// </summary>
        public static List<QuestSO> SelectDailyQuests(IReadOnlyList<QuestSO> pool, int playerLevel, int seed, int count = DailyQuestsPerDay)
        {
            var result = new List<QuestSO>();
            if (pool == null || count <= 0) return result;

            int effectiveLevel = Mathf.Max(1, playerLevel);
            var seenIDs = new HashSet<string>();
            var eligible = new List<QuestSO>();

            for (int i = 0; i < pool.Count; i++)
            {
                var qSO = pool[i];
                if (qSO == null || string.IsNullOrEmpty(qSO.questID)) continue;
                if (GetEffectiveCategory(qSO) != QuestCategory.Diaria) continue;
                if (Mathf.Max(1, qSO.requiredLevel) > effectiveLevel) continue;
                if (!seenIDs.Add(qSO.questID)) continue;
                eligible.Add(qSO);
            }

            if (eligible.Count == 0) return result;

            eligible.Sort((a, b) => string.CompareOrdinal(a.questID, b.questID));

            var rng = new System.Random(seed);
            for (int i = eligible.Count - 1; i > 0; i--)
            {
                int swapIdx = rng.Next(i + 1);
                var tmp = eligible[i];
                eligible[i] = eligible[swapIdx];
                eligible[swapIdx] = tmp;
            }

            int take = Mathf.Min(count, eligible.Count);
            for (int i = 0; i < take; i++)
            {
                result.Add(eligible[i]);
            }

            return result;
        }

        /// <summary>
        /// Devuelve los encargos diarios activos (o completados hoy) presentes en el diario.
        /// </summary>
        public List<ActiveQuest> GetActiveDailyQuests()
        {
            var result = new List<ActiveQuest>();
            if (activeQuests == null) return result;

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            for (int i = 0; i < activeQuests.Count; i++)
            {
                var aq = activeQuests[i];
                if (aq == null || aq.questData == null) continue;
                if (GetEffectiveCategory(aq.questData) != QuestCategory.Diaria) continue;
                if (save != null && save.dailyQuestIDs != null && save.dailyQuestIDs.Count > 0)
                {
                    if (!save.dailyQuestIDs.Contains(aq.questData.questID)) continue;
                }
                result.Add(aq);
            }
            return result;
        }

        /// <summary>
        /// Garantiza que existan 3 encargos diarios sorteados para el día de juego actual.
        /// </summary>
        public IReadOnlyList<QuestSO> EnsureDailyQuestsForCurrentDay(int? seedOverride = null)
        {
            return EnsureDailyQuestsForDay(GetCurrentGameDay(), seedOverride);
        }

        /// <summary>
        /// Garantiza los encargos diarios para <paramref name="gameDay"/>.
        /// Si ya fueron sorteados para ese día, restaura los mismos sin re-sortear.
        /// Si cambió el día, evalúa ruptura de racha, limpia las diarias previas y sortea 3 nuevas.
        /// </summary>
        public IReadOnlyList<QuestSO> EnsureDailyQuestsForDay(int gameDay, int? seedOverride = null)
        {
            int targetDay = Mathf.Max(1, gameDay);
            if (activeQuests == null) activeQuests = new List<ActiveQuest>();

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                if (save.dailyQuestIDs == null) save.dailyQuestIDs = new List<string>();
                if (save.dailyCompletedQuestIDs == null) save.dailyCompletedQuestIDs = new List<string>();

                // Mismo día ya sorteado: restaurar/asegurar presencia sin volver a sortear.
                if (save.dailyQuestsDay == targetDay && save.dailyQuestIDs.Count > 0)
                {
                    var restored = new List<QuestSO>();
                    bool addedAny = false;
                    for (int i = 0; i < save.dailyQuestIDs.Count; i++)
                    {
                        string id = save.dailyQuestIDs[i];
                        var qSO = FindQuestSO(id);
                        if (qSO == null) continue;
                        restored.Add(qSO);
                        if (FindActiveQuest(id) == null)
                        {
                            var aq = CreateActiveQuest(qSO, null);
                            if (save.dailyCompletedQuestIDs.Contains(id))
                            {
                                aq.isCompleted = true;
                                aq.currentProgress = Mathf.Max(1, qSO.requiredAmount);
                            }
                            activeQuests.Add(aq);
                            addedAny = true;
                        }
                    }

                    if (addedAny)
                    {
                        SyncToSave();
                        RaiseQuestsChanged();
                    }
                    return restored.AsReadOnly();
                }

                // Nuevo día: si se saltó un día sin completar las 3 diarias, la racha vuelve a 0.
                if (save.dailyStreak > 0 && save.lastDailyStreakDay > 0 && targetDay > save.lastDailyStreakDay + 1)
                {
                    save.dailyStreak = 0;
                }

                save.dailyQuestIDs.Clear();
                save.dailyCompletedQuestIDs.Clear();
                save.dailyBonusClaimedToday = false;
                save.dailyQuestsDay = targetDay;
            }

            // Remover las diarias del día anterior para que el nuevo día arranque limpio.
            activeQuests.RemoveAll(aq => aq != null && aq.questData != null && GetEffectiveCategory(aq.questData) == QuestCategory.Diaria);

            int seed = seedOverride ?? ComputeDailySeed(targetDay);
            var selected = SelectDailyQuests(allQuests, GetPlayerLevel(), seed, DailyQuestsPerDay);

            for (int i = 0; i < selected.Count; i++)
            {
                var qSO = selected[i];
                if (save != null)
                {
                    save.dailyQuestIDs.Add(qSO.questID);
                }
                activeQuests.Add(CreateActiveQuest(qSO, null));
            }

            SyncToSave();
            RaiseQuestsChanged();
            return selected.AsReadOnly();
        }

        private void HandleNewDay(int newDay)
        {
            if (!HasDailyQuestsInPool()) return;
            EnsureDailyQuestsForDay(newDay);
        }

        private bool HasDailyQuestsInPool()
        {
            if (allQuests == null) return false;
            for (int i = 0; i < allQuests.Count; i++)
            {
                if (allQuests[i] != null && GetEffectiveCategory(allQuests[i]) == QuestCategory.Diaria)
                {
                    return true;
                }
            }
            return false;
        }

        private bool IsManagedDailyQuest(QuestSO qSO)
        {
            if (qSO == null || GetEffectiveCategory(qSO) != QuestCategory.Diaria) return false;

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.dailyQuestsDay > 0) return true;

            return !string.IsNullOrEmpty(qSO.questID)
                && qSO.questID.StartsWith("daily_", System.StringComparison.OrdinalIgnoreCase);
        }

        private int GetCurrentGameDay()
        {
            if (WorldClockManager.Instance != null && WorldClockManager.Instance.DayOfPlaythrough > 0)
            {
                return WorldClockManager.Instance.DayOfPlaythrough;
            }

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                if (save.gameDay > 0) return save.gameDay;
                if (save.currentDay > 0) return save.currentDay;
            }

            return 1;
        }

        private void TryAdvanceDailyStreak(QuestSO completedQuest)
        {
            if (completedQuest == null || GetEffectiveCategory(completedQuest) != QuestCategory.Diaria) return;

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) return;

            if (save.dailyQuestIDs == null || !save.dailyQuestIDs.Contains(completedQuest.questID)) return;
            if (save.dailyCompletedQuestIDs == null) save.dailyCompletedQuestIDs = new List<string>();

            if (!save.dailyCompletedQuestIDs.Contains(completedQuest.questID))
            {
                save.dailyCompletedQuestIDs.Add(completedQuest.questID);
            }

            if (save.dailyBonusClaimedToday) return;
            if (save.dailyQuestIDs.Count < DailyQuestsPerDay) return;

            for (int i = 0; i < save.dailyQuestIDs.Count; i++)
            {
                if (!save.dailyCompletedQuestIDs.Contains(save.dailyQuestIDs[i]))
                {
                    return;
                }
            }

            // Se completaron las 3 diarias del día actual: actualizar racha y otorgar bono de oro.
            int currentDailyDay = Mathf.Max(1, save.dailyQuestsDay);
            if (save.lastDailyStreakDay == currentDailyDay - 1 && save.dailyStreak > 0)
            {
                save.dailyStreak += 1;
            }
            else
            {
                save.dailyStreak = 1;
            }

            save.lastDailyStreakDay = currentDailyDay;
            save.dailyBonusClaimedToday = true;

            int bonusCoins = CalculateDailyStreakBonus(save.dailyStreak);
            if (bonusCoins > 0 && EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(bonusCoins, CoinSource.Recompensa);
            }

            Debug.Log($"[QuestManager] ¡3/3 encargos diarios completados (Día {currentDailyDay})! Racha: {save.dailyStreak} (+{bonusCoins} oro).");
            RaiseDailyStreakBonusAwarded(save.dailyStreak, bonusCoins);
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                if (SaveManager.Instance.CurrentSave.quests == null)
                {
                    SaveManager.Instance.CurrentSave.quests = new List<QuestSaveData>();
                }
                SaveManager.Instance.CurrentSave.quests.Clear();
                if (activeQuests != null)
                {
                    foreach (var q in activeQuests)
                    {
                        if (q == null || q.questData == null) continue;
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
