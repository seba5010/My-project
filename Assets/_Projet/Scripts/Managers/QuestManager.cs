using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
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
        public const int DailyStreakBonusPerDay = 2000;
        public const int DailyStreakBonusCap = 20000;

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
        private const string HuertaStoryID = "story_04_huerta";
        private readonly Dictionary<string, QuestSaveData> deferredQuests = new Dictionary<string, QuestSaveData>();
        private readonly HashSet<string> expansionsPurchasedSinceLoad = new HashSet<string>();

        // Los platos quemados o descartados no deben quedar retenidos por el diario.
        // LoadQuests reconstruye las ActiveQuest mientras el plato puede seguir en el mostrador.
        private readonly ConditionalWeakTable<DishInstance, string> pendingDeliveries =
            new ConditionalWeakTable<DishInstance, string>();

        // Deduplicación por origen (instancia/sesión de cliente, plato o parcela) para
        // evitar dobles emisiones sin descartar eventos legítimos en el mismo frame.
        private const int MaxTrackedProgressOrigins = 1024;
        private readonly HashSet<string> processedProgressOrigins = new HashSet<string>();
        private readonly Queue<string> processedProgressOriginOrder = new Queue<string>();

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
                allQuests.AddRange(Resources.LoadAll<QuestSO>("Quests/HistoriasRestaurante"));
            }
            boundSaveManager = SaveManager.Instance;
            if (boundSaveManager != null) boundSaveManager.OnLoadGame += HandleSaveLoaded;
            // Antes de cargar: las estaciones anotan en ese momento lo cocido con el juego cerrado.
            GameEvents.OnQuestProgressMadeWithOrigin -= HandleQuestProgressWithOrigin;
            GameEvents.OnQuestProgressMadeWithOrigin += HandleQuestProgressWithOrigin;
            ReloadQuestsFromSave();
            GameEvents.OnDishDelivered -= HandleDishDelivered;
            GameEvents.OnDishDelivered += HandleDishDelivered;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnLevelUp += HandleLevelUp;
            GameEvents.OnNewDay -= HandleNewDay;
            GameEvents.OnNewDay += HandleNewDay;
            RecipeExperimentService.OnExperimentResolved -= HandleExperimentResolved;
            RecipeExperimentService.OnExperimentResolved += HandleExperimentResolved;
        }

        private SaveManager boundSaveManager;
        internal bool QuestsLoaded { get; private set; }

        private void HandleSaveLoaded(SaveData _) => ReloadQuestsFromSave();

        public void ReloadQuestsFromSave()
        {
            // Al sincronizar arcos durante la carga, SyncToSave puede reemplazar las diarias sin IDs.
            var savedQuests = LoadQuests();
            if (HasDailyQuestsInPool())
            {
                // El reloj puede seguir en su valor inicial si su Start se ejecuta tarde.
                var save = SaveManager.Instance?.CurrentSave;
                int day = save == null ? GetCurrentGameDay()
                    : save.gameDay > 0 ? save.gameDay : save.currentDay;
                EnsureDailyQuests(day, null, savedQuests);
            }
            QuestsLoaded = true;
            var counter = Restaurant.DeliveryCounter.Instance;
            if (counter != null) counter.RestorePendingQuestLinks(this);
            foreach (var station in CookingStation.allActiveStations)
                if (station != null) station.RestorePendingQuestLinks(this);
        }

        private void OnDestroy()
        {
            if (boundSaveManager != null) boundSaveManager.OnLoadGame -= HandleSaveLoaded;
            GameEvents.OnQuestProgressMadeWithOrigin -= HandleQuestProgressWithOrigin;
            GameEvents.OnLevelUp -= HandleLevelUp;
            GameEvents.OnNewDay -= HandleNewDay;
            RecipeExperimentService.OnExperimentResolved -= HandleExperimentResolved;
            GameEvents.OnDishDelivered -= HandleDishDelivered;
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
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            merchantRelationships = NormalizeMerchantKeys(save?.merchantRelationships);
            merchantStoryChapters = NormalizeMerchantKeys(save?.merchantStoryChapters);
            playerAttitude = save?.playerAttitude ?? NarrativeAttitude.Pragmatico;
            InitializeMerchantRelationships();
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
/// Extrae el número final del questID para orden natural.
/// Ejemplo: "quest_elena_10" → 10, "quest_bruno_3" → 3.
/// Si no hay número, retorna -1 para que quede al final del orden.
/// </summary>
private static int GetQuestSortNumber(string questID)
{
            if (string.IsNullOrEmpty(questID)) return -1;
            // Buscar el último guion bajo y tomar lo después como número
            int lastUnderscore = questID.LastIndexOf('_');
            if (lastUnderscore < 0 || lastUnderscore >= questID.Length - 1) return -1;
            string suffix = questID.Substring(lastUnderscore + 1);
            if (int.TryParse(suffix, out int num))
            {
                return num;
            }
            return -1;
        }

        /// <summary>
        /// Compara dos questIDs usando orden natural (por número final) con desempate ordinal.
        /// </summary>
        private static int CompareQuestIDsNatural(string a, string b)
        {
            int na = GetQuestSortNumber(a);
            int nb = GetQuestSortNumber(b);
            if (na != nb) return na.CompareTo(nb);
            // Mismo número (o ninguno), desempate ordinal
            return string.CompareOrdinal(a, b);
        }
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

            result.Sort((a, b) => CompareQuestIDsNatural(a.questID, b.questID));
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
        /// Misión final del arco de un comerciante (null si no tiene arco).
        /// VDC-L3-04: de ella salen la receta y el ingrediente exclusivo del cierre.
        /// </summary>
        public QuestSO GetArcClosingQuest(string merchantID)
        {
            var ordered = GetArcQuestsOrdered(merchantID);
            return ordered.Count > 0 ? ordered[ordered.Count - 1] : null;
        }

        /// <summary>
        /// Verifica si una misión de arco puede aceptarse ahora: no aceptada aún,
        /// orden correlativo respetado, actitud del jugador si la misión la exige,
        /// y nivel del jugador desbloqueado para la receta objetivo.
        /// </summary>
        public bool CanAcceptArcQuest(QuestSO quest, out string reason)
        {
            return CheckArcOffer(quest, out reason, out _);
        }

        public static int GetArcRequiredLevel(QuestSO quest)
        {
            int level = Mathf.Max(1, quest.requiredLevel);
            var target = GetQuestRecipe(quest);
            return target != null ? Mathf.Max(level, target.unlockLevel) : level;
        }

        private static RecipeSO GetQuestRecipe(QuestSO quest)
        {
            if (quest == null || string.IsNullOrWhiteSpace(quest.targetID)) return null;
            switch (quest.questType)
            {
                case QuestType.CookDishes:
                case QuestType.DescubrirRecetaExperimentando:
                    break;
                default:
                    return null;
            }
            var recipes = RecipeManager.Instance;
            return recipes != null
                ? recipes.GetRecipeByID(quest.targetID)
                : Resources.Load<RecipeSO>("Recipes/" + quest.targetID);
        }

        // Start de misiones puede preceder al del tutorial en una partida guardada.
        internal static bool TutorialBlocksOffers()
        {
            var tutorial = TutorialManager.Instance;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            return tutorial != null && tutorial.isTutorialActive &&
                (save == null || (!save.tutorialCompleted && save.tutorialStep < (int)TutorialStep.Completed));
        }

        public static string GetObjectiveText(QuestSO quest, bool preferHint = false)
        {
            if (quest.questID == HuertaStoryID && !IsCropsExpansionUnlocked())
            {
                var crops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
                if (crops == null) return "Compra el huerto en el cartel HUERTO.";
                string action = preferHint ? "Cartel HUERTO" : "Compra la expansión en el cartel HUERTO";
                return $"{action}: nivel {crops.requiredRestaurantLevel}, {ChileanCurrency.Format(crops.costGold)} y {crops.requiredMasteryStars} ★ de maestría.";
            }
            if (quest.questID == "quest_sofia_prestige" && quest.questType == QuestType.EarnCoins)
                return $"Genera {ChileanCurrency.Format(quest.requiredAmount)} atendiendo a los clientes.";
            if (quest.questType == QuestType.CookDishes)
            {
                if (quest.targetID == "rec_completo_italiano" &&
                    (quest.questID == "quest_bruno_grill" || quest.questID == "quest_serve_burgers"))
                    return $"Prepara {quest.requiredAmount} completos italianos a la parrilla.";
                if (quest.questID == "quest_marina_salmon" && quest.targetID == "rec_salmon_grill")
                    return $"Prepara {quest.requiredAmount} platos de salmón grill con papa asada.";
                if (quest.questID == "quest_bake_pizzas" && quest.targetID == "rec_pizza")
                    return $"Hornea {quest.requiredAmount} pizzas margarita.";
            }
            if (quest.questType == QuestType.DescubrirRecetaExperimentando)
            {
                var recipe = GetQuestRecipe(quest);
                if (recipe != null && recipe.discoveryMode == RecipeDiscoveryMode.Automatico)
                    return $"Cocina y entrega {recipe.recipeName}.";
            }
            return preferHint && !string.IsNullOrEmpty(quest.hintText) ? quest.hintText : quest.description;
        }

        public bool CheckArcOffer(QuestSO quest, out string reason, out int lockedUntilLevel)
            => EvaluateArcOffer(quest, out reason, out lockedUntilLevel, out _);

        internal bool EvaluateArcOffer(QuestSO quest, out string reason, out int lockedUntilLevel,
            out bool needsAttitude)
        {
            lockedUntilLevel = 0;
            needsAttitude = false;
            reason = "";
            if (TutorialBlocksOffers())
            {
                reason = "Completa el tutorial para aceptar encargos.";
                return false;
            }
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

            if (!HasCompletedPrerequisites(quest))
            {
                reason = "Primero completa las misiones previas.";
                return false;
            }

            int required = GetArcRequiredLevel(quest);
            if (GetPlayerLevel() < required)
            {
                lockedUntilLevel = required;
                reason = $"Disponible en nivel {required}.";
                return false;
            }

            // Actitud: solo el capítulo final de cada arco pide la actitud preferida.
            if (quest.requiresSpecificAttitude && playerAttitude != quest.requiredAttitude)
            {
                needsAttitude = true;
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
            if (quest.questType == QuestType.UnlockExpansion || CountsPlacedFurniture(quest))
                SyncOneTimeQuestProgress();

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

            if ((quest.questID == "story_01_abrir" || quest.isPartOfArc) && TutorialBlocksOffers()) return false;

            // Con la ciudad bloqueada, las misiones que requieren interacción física en la ciudad
            // no deben colarse como disponibles en el restaurante.
            if (!CityAccessConfig.IsCityAccessAllowed(out _))
            {
                if (quest.questType == QuestType.UnlockMerchantRecipe ||
                    quest.questType == QuestType.ImproveMerchantRelationship) return false;
            }

            if (!MeetsLegacyRequirements(quest.questID, playerLevel)) return false;

            // Incluye también el unlockLevel de la receta objetivo: evita activar misiones de cocina
            // que pidan recetas o estaciones que el jugador aún no puede tener.
            int minLevel = GetArcRequiredLevel(quest);
            if (playerLevel < minLevel) return false;

            return HasCompletedPrerequisites(quest);
        }

        private bool MeetsLegacyRequirements(string id, int level)
        {
            switch (id)
            {
                case "quest_elena_garden":
                case "quest_harvest_strawberries":
                    return HasPurchasedExpansion("exp_crops");
                case "quest_lucas_terrace":
                    return HasPurchasedExpansion("exp_terrace");
                case "quest_earn_coins":
                case "quest_bake_pizzas":
                case "quest_bruno_grill":
                    return level >= 2;
                case "quest_sofia_prestige":
                case "quest_tomas_flour":
                    return level >= 3;
                default:
                    return true;
            }
        }

        private bool HasPurchasedExpansion(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (expansionsPurchasedSinceLoad.Contains(id)) return true;
            // Al cambiar de partida el ExpansionManager puede seguir en la partida anterior.
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null) return save.unlockedExpansions?.Contains(id) == true;
            return ExpansionManager.Instance != null && ExpansionManager.Instance.IsExpansionUnlocked(id);
        }

        private bool HasCompletedPrerequisites(QuestSO quest)
        {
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

            return CompareQuestIDsNatural(a.questID ?? string.Empty, b.questID ?? string.Empty);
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
                    activeHistoria++;
                    activated++;
                }
                else
                {
                    if (activeNonHistoria >= MaxActiveNonHistoriaQuests) continue;
                    activeNonHistoria++;
                    activated++;
                }

                deferredQuests.TryGetValue(qSO.questID ?? "", out var deferred);
                activeQuests.Add(CreateActiveQuest(qSO, deferred));
                if (deferred != null) deferredQuests.Remove(qSO.questID);

                if (activeHistoria >= MaxActiveHistoriaQuests && activeNonHistoria >= MaxActiveNonHistoriaQuests)
                {
                    break;
                }
            }

            if (activated > 0)
            {
                SyncOneTimeQuestProgress();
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

        private static Dictionary<string, QuestSaveData> IndexSavedQuests(List<QuestSaveData> quests)
        {
            // Indexar entradas del guardado por questID sin perder progreso si hubiera duplicados.
            var savedDict = new Dictionary<string, QuestSaveData>();
            if (quests != null)
            {
                foreach (var q in quests)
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
            return savedDict;
        }

        private Dictionary<string, QuestSaveData> LoadQuests()
        {
            if (activeQuests == null) activeQuests = new List<ActiveQuest>();
            // Arcos y diarias pueden escribir en el guardado durante la propia carga.
            LoadMerchantRelationshipsFromSave();
            activeQuests.Clear();
            cachedLevelFromEvent = 0;
            deferredQuests.Clear();
            expansionsPurchasedSinceLoad.Clear();
            var savedDict = IndexSavedQuests(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.quests : null);
            if (allQuests == null) return savedDict;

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
                    // Guardados anteriores podían adelantar Tomás o Reputación incluso con progreso.
                    bool pendingHuerta = System.Array.IndexOf(qSO.prerequisiteQuestIDs ?? System.Array.Empty<string>(), HuertaStoryID) >= 0
                        && (!savedDict.TryGetValue(HuertaStoryID, out var huerta) || !huerta.isCompleted);
                    bool pendingLegacy = sData.currentProgress < Mathf.Max(1, qSO.requiredAmount)
                        && !MeetsLegacyRequirements(qSO.questID, GetPlayerLevel());
                    if (!sData.isCompleted && (pendingHuerta || pendingLegacy))
                    {
                        // Preservar incluso el progreso parcial sin consumir cupo.
                        deferredQuests[qSO.questID] = sData;
                        continue;
                    }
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
            // Si no entraron misiones nuevas, quedan por revisar las restauradas.
            if (FillAvailableQuestSlots(currentLevel) == 0) SyncOneTimeQuestProgress();
            RaiseQuestsChanged();
            return savedDict;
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

        /// <summary>
        /// Reacciona a un experimento resuelto. Cuando el resultado es Descubierta,
        /// avanza las misiones de tipo DescubrirRecetaExperimentando cuyo targetID
        /// coincida con la receta descubierta.
        /// </summary>
        private void HandleExperimentResolved(ExperimentEvaluation evaluation)
        {
            if (evaluation == null || evaluation.outcome != ExperimentOutcome.Descubierta || evaluation.recipe == null) return;
            if (evaluation.recipe.discoveryMode == RecipeDiscoveryMode.Automatico) return;
            GameEvents.TriggerQuestProgressMade(QuestType.DescubrirRecetaExperimentando, evaluation.recipe.recipeID, 1);
        }

        internal void RecordCookedDish(DishInstance dish)
        {
            RegisterDish(dish, null);
        }

        internal List<string> GetLinkedQuestIDs(DishInstance dish)
        {
            if (activeQuests == null || dish == null || dish.recipeData == null ||
                dish.recipeData.discoveryMode != RecipeDiscoveryMode.Automatico ||
                !pendingDeliveries.TryGetValue(dish, out var questID)) return null;
            foreach (var q in activeQuests)
            {
                if (IsPendingDishQuest(q, dish.recipeData.recipeID) && q.questData.questID == questID)
                    return new List<string> { questID };
            }
            return null;
        }

        internal void RestoreDishLinks(DishInstance dish, List<string> ids)
        {
            if (ids != null && ids.Count > 0) RegisterDish(dish, ids);
        }

        private static bool IsPendingDishQuest(ActiveQuest q, string recipeID)
        {
            return q != null && q.isAccepted && !q.isCompleted && q.currentProgress == 0 &&
                q.questData != null && !string.IsNullOrEmpty(q.questData.questID) &&
                q.questData.questType == QuestType.DescubrirRecetaExperimentando &&
                q.questData.targetID == recipeID;
        }

        private void RegisterDish(DishInstance dish, List<string> savedIDs)
        {
            if (activeQuests == null || dish == null || dish.recipeData == null ||
                dish.recipeData.discoveryMode != RecipeDiscoveryMode.Automatico ||
                pendingDeliveries.TryGetValue(dish, out _)) return;

            // Incluso con varios IDs de un guardado anterior, solo se vincula la primera misión válida.
            foreach (var q in activeQuests)
            {
                if (!IsPendingDishQuest(q, dish.recipeData.recipeID)) continue;
                if (savedIDs != null && !savedIDs.Contains(q.questData.questID)) continue;
                pendingDeliveries.Add(dish, q.questData.questID);
                break;
            }
        }

        private void HandleDishDelivered(object instance, object table)
        {
            if (!(instance is DishInstance dish) || dish == null ||
                !pendingDeliveries.TryGetValue(dish, out var questID)) return;
            pendingDeliveries.Remove(dish);
            if (!dish.isCooked || dish.recipeData == null ||
                dish.recipeData.discoveryMode != RecipeDiscoveryMode.Automatico) return;

            ApplyQuestProgress(QuestType.DescubrirRecetaExperimentando, dish.recipeData.recipeID, 1, questID, $"dish_delivery:{dish.GetEntityId()}");
        }

        private void HandleQuestProgress(QuestType type, string targetID, int amount)
        {
            ApplyQuestProgress(type, targetID, amount, null, null);
        }

        private void HandleQuestProgressWithOrigin(QuestType type, string targetID, int amount, string originID)
        {
            ApplyQuestProgress(type, targetID, amount, null, originID);
        }

        private bool TryRegisterProgressOrigin(QuestType type, string originID)
        {
            if (string.IsNullOrEmpty(originID)) return true;

            string key = $"{(int)type}:{originID}";
            if (!processedProgressOrigins.Add(key))
            {
                return false;
            }

            processedProgressOriginOrder.Enqueue(key);
            while (processedProgressOriginOrder.Count > MaxTrackedProgressOrigins)
            {
                string oldest = processedProgressOriginOrder.Dequeue();
                processedProgressOrigins.Remove(oldest);
            }
            return true;
        }

        private void ApplyQuestProgress(QuestType type, string targetID, int amount, string linkedQuestID, string originID = null)
        {
            if (activeQuests == null) return;
            if (!TryRegisterProgressOrigin(type, originID))
            {
                return;
            }

            bool changed = false;
            if (type == QuestType.UnlockExpansion && !string.IsNullOrEmpty(targetID) && amount > 0)
            {
                // El evento de compra precede a la escritura de unlockedExpansions.
                if (expansionsPurchasedSinceLoad.Add(targetID)) changed = true;
                if (targetID == "exp_crops" || targetID == "exp_terrace")
                {
                    if (FillAvailableQuestSlots(GetPlayerLevel()) > 0) changed = true;
                }
            }

            for (int i = 0; i < activeQuests.Count; i++)
            {
                var q = activeQuests[i];
                if (q == null || !q.isAccepted || q.isCompleted || q.questData == null) continue;

                if (linkedQuestID != null && (!IsPendingDishQuest(q, targetID) || q.questData.questID != linkedQuestID)) continue;
                if (q.questData.questType == type)
                {
                    if (string.IsNullOrEmpty(q.questData.targetID) || q.questData.targetID == targetID)
                    {
                        bool wasReady = IsReadyToClaim(q);
                        int required = Mathf.Max(1, q.questData.requiredAmount);
                        int previous = q.currentProgress;

                        // Construir también emite BuyFurniture al mover el mismo mueble.
                        if (CountsPlacedFurniture(q.questData))
                        {
                            q.currentProgress = Mathf.Max(q.currentProgress, CountPlacedFurniture(q.questData));
                        }
                        else if (type == QuestType.ReachRecipeStars || type == QuestType.ReachTotalMasteryStars)
                        {
                            q.currentProgress = Mathf.Max(q.currentProgress, amount);
                        }
                        else
                        {
                            q.currentProgress = Mathf.Min(q.currentProgress + amount, required);
                        }

                        if (q.currentProgress != previous) changed = true;

                        // El cierre y la recompensa son explícitos: el jugador debe
                        // reclamar desde el HUD o el teléfono. Así una misión nunca
                        // entrega su recompensa dos veces ni queda "completada" sin
                        // que el jugador vea el cobro.
                        if (!wasReady && IsReadyToClaim(q))
                        {
                            changed = true;
                            GameEvents.TriggerQuestReadyToClaim(q.questData);
                        }
                        if (linkedQuestID != null) break;
                    }
                }
            }
            if (!changed) return;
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
            // Un botón de una vista anterior puede conservar una referencia previa a la recarga.
            if (activeQuests == null || !activeQuests.Contains(q) || !IsReadyToClaim(q)) return;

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

                    // story_14_arcos (CompleteMerchantMission): al cerrar un arco de comerciante
                    // se emite progreso. Solo arcos con merchantID (excluye historias_restaurante).
                    if (!string.IsNullOrEmpty(q.merchantID))
                    {
                        GameEvents.TriggerQuestProgressMade(QuestType.CompleteMerchantMission, completedArcMerchantKey, 1);
                    }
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

            RecipeSO visibleReward = ResolveVisibleRecipeReward(q.questData.unlockedRecipeReward);
            if (visibleReward != null && RecipeManager.Instance != null)
            {
                RecipeManager.Instance.UnlockRecipe(visibleReward.recipeID);
            }

            // VDC-L3-01: actualizar progreso de encargos diarios y otorgar bono de racha al completar las 3.
            TryAdvanceDailyStreak(q.questData);

            // Al cerrar la misión se puede liberar cupo o desbloquear dependientes en cola.
            FillAvailableQuestSlots(GetPlayerLevel());

            // Persistir el cobro antes de emitir eventos de presentación. Si un
            // listener de UI lanza una excepción, la misión ya quedó cerrada en el
            // guardado y no puede volver a cobrarse al recargar.
            SyncToSave();
            SaveManager.Instance?.RequestSaveSoon("cobro_recompensa_mision");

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

        private static readonly Dictionary<string, string> HiddenRecipeRewardRedirects =
            new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "rec_mote_con_huesillos", "rec_mote_huesillos" }
            };

        /// <summary>
        /// R5: una recompensa de misión nunca debe entregar una receta hiddenInV1, porque
        /// por contrato V1 no entra en la carta ni en pedidos. Se redirige a su gemela visible.
        /// </summary>
        public static RecipeSO ResolveVisibleRecipeReward(RecipeSO reward)
        {
            if (reward == null || !reward.hiddenInV1) return reward;

            if (!string.IsNullOrEmpty(reward.recipeID) &&
                HiddenRecipeRewardRedirects.TryGetValue(reward.recipeID, out string mappedID) &&
                !string.IsNullOrEmpty(mappedID))
            {
                RecipeSO mapped = Resources.Load<RecipeSO>($"Recipes/{mappedID}");
                if (mapped != null && !mapped.hiddenInV1) return mapped;
            }

            if (!string.IsNullOrWhiteSpace(reward.recipeName))
            {
                RecipeSO[] candidates = Resources.LoadAll<RecipeSO>("Recipes");
                for (int i = 0; i < candidates.Length; i++)
                {
                    RecipeSO candidate = candidates[i];
                    if (candidate == null || candidate.hiddenInV1) continue;
                    if (string.Equals(candidate.recipeName, reward.recipeName, System.StringComparison.OrdinalIgnoreCase))
                        return candidate;
                }
            }

            Debug.LogWarning($"[QuestManager] Recompensa de receta oculta sin equivalente visible: {reward.recipeID}");
            return null;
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
                RecipeSO visibleReward = ResolveVisibleRecipeReward(closingQuest.unlockedRecipeReward);
                string recipeName = !string.IsNullOrWhiteSpace(visibleReward.recipeName)
                    ? visibleReward.recipeName.Trim()
                    : visibleReward.recipeID;
                if (!string.IsNullOrWhiteSpace(recipeName))
                {
                    return $"¡Arco de {merchantName} completado! Receta exclusiva desbloqueada: {recipeName}.";
                }
            }

            if (!string.IsNullOrWhiteSpace(closingQuest.targetID))
            {
                IngredientSO ing = (Resources.Load<IngredientSO>($"Ingredients/{closingQuest.targetID}") is var ingredientSORef && ingredientSORef != null ? ingredientSORef
                                : Resources.Load<IngredientSO>(closingQuest.targetID));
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
        /// 2000 * racha con tope máximo de 20000.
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
            return SelectDailyQuests(pool, playerLevel, seed, count, cropsExpansionUnlocked: true, cityAccessAllowed: true);
        }

        /// <summary>
        /// Variante con estado del huerto: si <paramref name="cropsExpansionUnlocked"/> es false,
        /// las diarias de cosecha (<see cref="QuestType.HarvestCrops"/>) no entran al sorteo porque
        /// no pueden completarse sin la expansión exp_crops. La historia no cambia: story_04_huerta
        /// sigue exigiéndose por nivel como hasta ahora.
        /// </summary>
        public static List<QuestSO> SelectDailyQuests(IReadOnlyList<QuestSO> pool, int playerLevel, int seed, int count, bool cropsExpansionUnlocked)
        {
            return SelectDailyQuests(pool, playerLevel, seed, count, cropsExpansionUnlocked, cityAccessAllowed: true);
        }

        /// <summary>
        /// Variante completa del sorteo: además del huerto, respeta el acceso a la ciudad.
        /// Si <paramref name="cityAccessAllowed"/> es false (CityAccessConfig bloqueada),
        /// las diarias con interacción de mundo de comerciante (<see cref="IsCityBoundDailyQuest"/>)
        /// no entran al pool porque no pueden completarse sin entrar a 05_Vicuna.
        /// </summary>
        public static List<QuestSO> SelectDailyQuests(IReadOnlyList<QuestSO> pool, int playerLevel, int seed, int count, bool cropsExpansionUnlocked, bool cityAccessAllowed)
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
                if (GetArcRequiredLevel(qSO) > effectiveLevel) continue;
                if (!cropsExpansionUnlocked && IsHarvestDailyQuest(qSO)) continue;
                if (!cityAccessAllowed && IsCityBoundDailyQuest(qSO)) continue;
                if (!seenIDs.Add(qSO.questID)) continue;
                eligible.Add(qSO);
            }

            if (eligible.Count == 0) return result;

            eligible.Sort((a, b) => CompareQuestIDsNatural(a.questID, b.questID));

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
        /// Cuenta cuántos arcos de comerciantes están completamente cerrados.
        /// Excluye arcos sin merchantID (p. ej. historias_restaurante).
        /// </summary>
        private int CountCompletedMerchantArcs()
        {
            if (allQuests == null) return 0;

            var arcTotals = new Dictionary<string, int>();
            var arcCompleted = new Dictionary<string, int>();
            for (int i = 0; i < allQuests.Count; i++)
            {
                var qSO = allQuests[i];
                if (qSO == null || !qSO.isPartOfArc) continue;
                if (string.IsNullOrEmpty(qSO.merchantID)) continue;

                string arcKey = string.IsNullOrEmpty(qSO.parentArcID) ? qSO.merchantID : qSO.parentArcID;
                if (string.IsNullOrEmpty(arcKey)) continue;
                arcKey = arcKey.ToLowerInvariant();

                int total = 0;
                arcTotals.TryGetValue(arcKey, out total);
                arcTotals[arcKey] = total + 1;

                int done = 0;
                arcCompleted.TryGetValue(arcKey, out done);
                if (IsQuestCompleted(qSO.questID))
                {
                    done++;
                }
                arcCompleted[arcKey] = done;
            }

            int completedArcs = 0;
            foreach (var kv in arcTotals)
            {
                int done = 0;
                arcCompleted.TryGetValue(kv.Key, out done);
                if (kv.Value > 0 && done >= kv.Value)
                {
                    completedArcs++;
                }
            }

            return completedArcs;
        }

        private static bool CountsPlacedFurniture(QuestSO quest)
        {
            return quest.questType == QuestType.BuyFurniture &&
                ((quest.questID == "quest_lucas_01" && quest.targetID == "table_bistro_small") ||
                 (quest.questID == "quest_amelia_01" && quest.targetID == "table_round") ||
                 (quest.questID == "quest_lucas_02" && quest.targetID == "kitchen_worktop"));
        }

        private static int CountPlacedFurniture(QuestSO quest)
        {
            int count = 0;
            int required = Mathf.Max(1, quest.requiredAmount);
            foreach (var item in Object.FindObjectsByType<GridObject>(FindObjectsInactive.Exclude))
            {
                if (item.IsBeingDestroyed || item.furnitureData == null ||
                    item.furnitureData.furnitureID != quest.targetID) continue;
                if (++count >= required) break;
            }
            return count;
        }

        /// <summary>Recupera hitos anteriores al ingreso en el diario.</summary>
        private void SyncOneTimeQuestProgress()
        {
            if (activeQuests == null) return;

            int completedArcs = CountCompletedMerchantArcs();

            bool changed = false;
            for (int i = 0; i < activeQuests.Count; i++)
            {
                var q = activeQuests[i];
                if (q == null || q.questData == null || q.isCompleted || !q.isAccepted) continue;
                int targetProgress;
                if (q.questData.questType == QuestType.StartMerchantMission)
                {
                    // En partidas antiguas el encargo pudo aceptarse antes de entrar la historia.
                    var target = FindActiveQuest(q.questData.targetID);
                    if (target == null || (!target.isAccepted && !target.isCompleted)) continue;
                    targetProgress = 1;
                }
                else if (q.questData.questType == QuestType.UnlockExpansion)
                {
                    // La terraza de story_09 y el huerto de Lucas solo se compran una vez.
                    if (!HasPurchasedExpansion(q.questData.targetID)) continue;
                    targetProgress = 1;
                }
                else if (CountsPlacedFurniture(q.questData))
                {
                    targetProgress = CountPlacedFurniture(q.questData);
                }
                else if (q.questData.questType == QuestType.ReachTotalMasteryStars)
                {
                    var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                    targetProgress = Mathf.Min(RecipeMasteryManager.TotalStarsForSave(save), Mathf.Max(1, q.questData.requiredAmount));
                }
                else if (q.questData.questType == QuestType.ReachRecipeStars)
                {
                    if (string.IsNullOrEmpty(q.questData.targetID)) continue;
                    var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                    targetProgress = Mathf.Min(RecipeMasteryManager.StarsForSave(save, q.questData.targetID), Mathf.Max(1, q.questData.requiredAmount));
                }
                else if (q.questData.questType == QuestType.MasterRecipe)
                {
                    var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
                    if (!string.IsNullOrEmpty(q.questData.targetID))
                        targetProgress = RecipeMasteryManager.StarsForSave(save, q.questData.targetID) >= 5 ? 1 : 0;
                    else
                        targetProgress = Mathf.Min(RecipeMasteryManager.MasteredCountForSave(save), Mathf.Max(1, q.questData.requiredAmount));
                }
                else if (q.questData.questType == QuestType.CompleteMerchantMission)
                {
                    targetProgress = Mathf.Min(completedArcs, Mathf.Max(1, q.questData.requiredAmount));
                }
                else continue;

                if (q.currentProgress < targetProgress)
                {
                    bool wasReady = IsReadyToClaim(q);
                    q.currentProgress = targetProgress;
                    changed = true;
                    if (!wasReady && IsReadyToClaim(q))
                    {
                        GameEvents.TriggerQuestReadyToClaim(q.questData);
                    }
                }
            }

            if (changed)
            {
                SyncToSave();
            }
        }

        /// <summary>
        /// ¿Es una misión diaria cuyo objetivo es cosechar? (no puede completarse sin huerto).
        /// </summary>
        public static bool IsHarvestDailyQuest(QuestSO quest)
        {
            return quest != null
                && GetEffectiveCategory(quest) == QuestCategory.Diaria
                && quest.questType == QuestType.HarvestCrops;
        }

        /// <summary>
        /// ¿Es una diaria que exige interacción de mundo con un comerciante en la ciudad?
        /// Con <see cref="VillaDelChef.Core.CityAccessConfig"/> bloqueada no se sortea.
        /// Las misiones de arco normales no se ven afectadas: se aceptan por teléfono (R12);
        /// esta clasificación es solo para encargos diarios y es conservadora: el pool
        /// canónico actual (12 diarias de cocina/servicio/cosecha) no tiene ninguna.
        /// </summary>
        public static bool IsCityBoundDailyQuest(QuestSO quest)
        {
            if (quest == null || quest.category != QuestCategory.Diaria) return false;

            switch (quest.questType)
            {
                case QuestType.StartMerchantMission:
                case QuestType.CompleteMerchantMission:
                case QuestType.UnlockMerchantRecipe:
                case QuestType.ImproveMerchantRelationship:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// ¿Está desbloqueada la expansión del huerto (exp_crops)? Consulta ExpansionManager
        /// y, como respaldo, la lista persistida en el guardado.
        /// </summary>
        public static bool IsCropsExpansionUnlocked()
        {
            if (Instance != null && Instance.expansionsPurchasedSinceLoad.Contains("exp_crops")) return true;
            if (ExpansionManager.Instance != null && ExpansionManager.Instance.IsExpansionUnlocked("exp_crops"))
            {
                return true;
            }

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            return save != null
                && save.unlockedExpansions != null
                && save.unlockedExpansions.Contains("exp_crops");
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
            return EnsureDailyQuests(gameDay, seedOverride, null);
        }

        private IReadOnlyList<QuestSO> EnsureDailyQuests(int gameDay, int? seedOverride,
            Dictionary<string, QuestSaveData> loadedQuests)
        {
            int targetDay = Mathf.Max(1, gameDay);
            if (activeQuests == null) activeQuests = new List<ActiveQuest>();

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            Dictionary<string, QuestSaveData> sameDayProgress = null;
            if (save != null)
            {
                if (save.dailyQuestIDs == null) save.dailyQuestIDs = new List<string>();
                if (save.dailyCompletedQuestIDs == null) save.dailyCompletedQuestIDs = new List<string>();

                bool sameDay = save.dailyQuestsDay == targetDay;
                bool hasDailyIds = save.dailyQuestIDs.Count > 0;

                // Mismo día ya sorteado: restaurar/asegurar presencia sin volver a sortear.
                if (sameDay && hasDailyIds)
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

                // Mismo día pero IDs vacíos (estado inconsistente): regenerar sorteo sin
                // borrar progreso ni permitir volver a cobrar el bono del mismo día.
                if (sameDay)
                {
                    sameDayProgress = loadedQuests ?? IndexSavedQuests(save.quests);
                }
                else
                {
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
            }

            // Remover las diarias del día anterior para que el nuevo día arranque limpio.
            activeQuests.RemoveAll(aq => aq != null && aq.questData != null && GetEffectiveCategory(aq.questData) == QuestCategory.Diaria);

            int seed = seedOverride ?? ComputeDailySeed(targetDay);
            var selected = SelectDailyQuests(
                allQuests,
                GetPlayerLevel(),
                seed,
                DailyQuestsPerDay,
                IsCropsExpansionUnlocked(),
                CityAccessConfig.IsCityAccessAllowed(out _));

            for (int i = 0; i < selected.Count; i++)
            {
                var qSO = selected[i];
                if (save != null)
                {
                    save.dailyQuestIDs.Add(qSO.questID);
                }

                QuestSaveData savedQuest = null;
                sameDayProgress?.TryGetValue(qSO.questID, out savedQuest);
                ActiveQuest aq = CreateActiveQuest(qSO, savedQuest);
                if (save != null && save.dailyCompletedQuestIDs != null && save.dailyCompletedQuestIDs.Contains(qSO.questID))
                {
                    aq.isCompleted = true;
                    aq.currentProgress = Mathf.Max(1, qSO.requiredAmount);
                }
                activeQuests.Add(aq);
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
                SaveManager.Instance.CurrentSave.quests.AddRange(deferredQuests.Values);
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
