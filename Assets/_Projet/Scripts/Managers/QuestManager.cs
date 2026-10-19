using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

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

                ActiveQuest aq = new ActiveQuest
                {
                    questData = qSO,
                    currentProgress = 0,
                    isCompleted = false,
                    merchantID = qSO.merchantID,
                    relationshipChange = qSO.relationshipChange
                };

                if (savedDict.TryGetValue(qSO.questID, out var sData))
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

        private void HandleQuestProgress(QuestType type, string targetID, int amount)
        {
            foreach (var q in activeQuests)
            {
                if (q.isCompleted || q.questData == null) continue;

                if (q.questData.questType == type)
                {
                    if (string.IsNullOrEmpty(q.questData.targetID) || q.questData.targetID == targetID)
                    {
                        if (type == QuestType.ReachRecipeStars || type == QuestType.ReachTotalMasteryStars)
                        {
                            q.currentProgress = Mathf.Max(q.currentProgress, amount);
                        }
                        else
                        {
                            q.currentProgress += amount;
                        }

                        if (q.currentProgress >= q.questData.requiredAmount)
                        {
                            CompleteQuest(q);
                        }
                    }
                }
            }
            SaveMerchantRelationships();
            SyncToSave();
        }

        private void CompleteQuest(ActiveQuest q)
        {
            q.isCompleted = true;
            q.currentProgress = q.questData.requiredAmount;

            // Apply merchant relationship changes
            if (!string.IsNullOrEmpty(q.merchantID) && q.relationshipChange != 0)
            {
                if (!merchantRelationships.ContainsKey(q.merchantID))
                {
                    merchantRelationships[q.merchantID] = 0;
                }

                merchantRelationships[q.merchantID] = Mathf.Clamp(
                    merchantRelationships[q.merchantID] + q.relationshipChange,
                    0, 10);

                Debug.Log($"[QuestManager] Relación con {q.merchantID} actualizada a {merchantRelationships[q.merchantID]}");
            }

            // Apply arc progress
            if (q.isPartOfArc && !string.IsNullOrEmpty(q.parentArcID))
            {
                // This quest belongs to a merchant's arc (parentArcID = merchant id, ej. "elena")
                if (!merchantStoryChapters.ContainsKey(q.parentArcID))
                {
                    merchantStoryChapters[q.parentArcID] = 0;
                }

                merchantStoryChapters[q.parentArcID]++;

                // Check if arc is complete (all 3 chapters)
                bool arcComplete = true;
                foreach (var quest in activeQuests)
                {
                    if (quest.questData != null && quest.questData.isPartOfArc &&
                        quest.questData.parentArcID == q.parentArcID &&
                        !quest.isCompleted)
                    {
                        arcComplete = false;
                        break;
                    }
                }

                if (arcComplete)
                {
                    merchantStoryChapters[q.parentArcID] = 3;
                    Debug.Log($"[QuestManager] Arco de historia completado para el arco padre {q.parentArcID}");
                }
                else
                {
                    Debug.Log($"[QuestManager] Progreso en arco: {merchantStoryChapters[q.parentArcID]}/3");
                }

                GameEvents.TriggerCharacterStoryProgressed(q.parentArcID, merchantStoryChapters[q.parentArcID]);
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
            }
        }
    }
}
