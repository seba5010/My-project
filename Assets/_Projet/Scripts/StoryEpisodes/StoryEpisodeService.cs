using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.StoryEpisodes
{
    /// <summary>
    /// Servicio principal de episodios narrativos (Capa de Datos - Sin lógica de gameplay).
    /// MonoBehaviour Singleton con DontDestroyOnLoad. Gestiona definiciones, estados, activación,
    /// completación y persistencia de los 40 episodios narrativos.
    /// </summary>
    public class StoryEpisodeService : MonoBehaviour
    {
        public static StoryEpisodeService Instance { get; private set; }

        [Header("Configuration")]
        [Tooltip("Referencia al JSON de 40 episodios en Resources/Narrative/historias_40_datos")]
        public TextAsset episodesJson;

        private Dictionary<string, StoryEpisodeDefinition> _definitions = new Dictionary<string, StoryEpisodeDefinition>();
        private Dictionary<string, StoryEpisodeState> _states = new Dictionary<string, StoryEpisodeState>();
        private Dictionary<string, string> _activeOrderToStory = new Dictionary<string, string>(); // order_id -> story_id

        // Eventos de notificación (se disparan para UI/u otros sistemas)
        public static event Action<string, string> OnStoryEpisodeActivated;      // (storyId, orderId)
        public static event Action<string, bool> OnStoryEpisodeCompleted;        // (storyId, success)
        public static event Action<string, DialogueMoment, string> OnStoryDialogueReady; // (storyId, moment, text)

        private const int CURRENT_SCHEMA_VERSION = 1;
        private const string STORY_EPISODES_JSON_PATH = "Narrative/historias_40_datos";

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
        }

        // La carga no debe reproducir di?logos ni eventos de una visita anterior.
        private static void FailUnrestoredEpisode(StoryEpisodeState state)
        {
            state.status = EpisodeStatus.Failed;
            state.current_order_id = null;
            state.completedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        }

        internal void DiscardUnrestoredOrder(string orderId, string storyId)
        {
            if (string.IsNullOrEmpty(orderId) || !_activeOrderToStory.TryGetValue(orderId, out var mapped) ||
                mapped != storyId || !_states.TryGetValue(mapped, out var state) || state == null ||
                state.status != EpisodeStatus.Active || state.current_order_id != orderId) return;

            _activeOrderToStory.Remove(orderId);
            FailUnrestoredEpisode(state);
            PersistState(mapped);
        }

        private void Start()
        {
            LoadDefinitions();
            HydrateFromSave(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null);
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnCustomerOrdered += OnCustomerOrderedHandler;
            GameEvents.OnCustomerServed += OnCustomerServedHandler;
            GameEvents.OnCustomerLeft += OnCustomerLeftHandler;
            GameEvents.OnRecipeMasteryUpgraded += OnRecipeMasteryUpgradedHandler;
            GameEvents.OnQuestCompleted += OnQuestCompletedHandler;
            GameEvents.OnMealIntervalChanged += OnMealIntervalChangedHandler;

            // Registrar callbacks de guardado/carga en SaveManager
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnCustomerOrdered -= OnCustomerOrderedHandler;
            GameEvents.OnCustomerServed -= OnCustomerServedHandler;
            GameEvents.OnCustomerLeft -= OnCustomerLeftHandler;
            GameEvents.OnRecipeMasteryUpgraded -= OnRecipeMasteryUpgradedHandler;
            GameEvents.OnQuestCompleted -= OnQuestCompletedHandler;
            GameEvents.OnMealIntervalChanged -= OnMealIntervalChangedHandler;

            var save = SaveManager.ExistingInstance;
            if (save != null)
            {
                save.OnSaveGame -= OnSaveGame;
                save.OnLoadGame -= OnLoadGame;
            }
        }

        /// <summary>
        /// Carga las definiciones de episodios desde el JSON en Resources.
        /// </summary>
        private void LoadDefinitions()
        {
            _definitions.Clear();

            TextAsset jsonAsset = episodesJson;
            if (jsonAsset == null)
            {
                jsonAsset = Resources.Load<TextAsset>(STORY_EPISODES_JSON_PATH);
            }

            if (jsonAsset == null)
            {
                Debug.LogError($"[StoryEpisodeService] No se encontró el JSON de episodios en Resources/{STORY_EPISODES_JSON_PATH} ni en episodesJson asignado.");
                return;
            }

            try
            {
                var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
                if (container?.stories != null)
                {
                    foreach (var episode in container.stories)
                    {
                        if (!string.IsNullOrEmpty(episode.story_id))
                        {
                            if (_definitions.ContainsKey(episode.story_id))
                            {
                                Debug.LogWarning($"[StoryEpisodeService] story_id duplicado en JSON: {episode.story_id}");
                            }
                            else
                            {
                                _definitions[episode.story_id] = episode;
                            }
                        }
                    }
                    Debug.Log($"[StoryEpisodeService] Cargadas {_definitions.Count} definiciones de episodios desde JSON.");
                }
                else
                {
                    Debug.LogError("[StoryEpisodeService] JSON de episodios no contiene array 'stories' válido.");
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[StoryEpisodeService] Error parseando JSON de episodios: {ex.Message}");
            }
        }

        /// <summary>
        /// Hidrata los estados desde SaveData al cargar partida.
        /// </summary>
        private void HydrateFromSave(SaveData save)
        {
            _states.Clear();
            _activeOrderToStory.Clear();

            if (save != null && save.storyEpisodes != null)
            {
                foreach (var kvp in save.storyEpisodes)
                {
                    if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    {
                        _states[kvp.Key] = kvp.Value;

                        if (kvp.Value.status != EpisodeStatus.Active) continue;
                        string orderId = kvp.Value.current_order_id;
                        if (!string.IsNullOrEmpty(orderId) && save.waitingDiners != null &&
                            save.waitingDiners.Exists(d => d != null && d.episodeOrderID == orderId &&
                                d.episodeStoryID == kvp.Key && d.patience > 0))
                            _activeOrderToStory[orderId] = kvp.Key;
                        else
                            FailUnrestoredEpisode(kvp.Value);
                    }
                }
            }

            // Asegurar que todos los episodios tengan entrada en estado (NotStarted por defecto)
            foreach (var def in _definitions.Values)
            {
                if (!_states.ContainsKey(def.story_id))
                {
                    _states[def.story_id] = new StoryEpisodeState
                    {
                        story_id = def.story_id,
                        version = CURRENT_SCHEMA_VERSION,
                        status = EpisodeStatus.NotStarted
                    };
                }
                else if (_states[def.story_id].version < CURRENT_SCHEMA_VERSION)
                {
                    // Migración de versión de esquema del episodio
                    _states[def.story_id].version = CURRENT_SCHEMA_VERSION;
                }
            }

            Debug.Log($"[StoryEpisodeService] Hidratados {_states.Count} estados de episodios desde SaveData.");
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Obtiene la definición estática de un episodio por story_id.
        /// </summary>
        public bool TryGetEpisode(string storyId, out StoryEpisodeDefinition def)
        {
            return _definitions.TryGetValue(storyId, out def);
        }

        /// <summary>
        /// Verifica si un episodio puede activarse ahora (condiciones de desbloqueo).
        /// Lee: nivel, maestría, misiones previas, flags narrativas, RecipeManager.IsRecipeOrderable.
        /// NO modifica estado.
        /// </summary>
        public bool CanActivate(string storyId, out string reason)
        {
            reason = string.Empty;

            if (!_definitions.TryGetValue(storyId, out var def))
            {
                reason = $"Episodio no encontrado: {storyId}";
                return false;
            }

            // Verificar estado actual del episodio
            if (_states.TryGetValue(storyId, out var state))
            {
                if (state.status == EpisodeStatus.Active)
                {
                    reason = "Episodio ya está activo";
                    return false;
                }
                if (state.status == EpisodeStatus.Completed && state.rewardClaimed)
                {
                    reason = "Episodio ya completado y recompensa reclamada";
                    return false;
                }
                if (state.version != CURRENT_SCHEMA_VERSION)
                {
                    reason = $"Versión de esquema incompatible: {state.version} vs {CURRENT_SCHEMA_VERSION}";
                    return false;
                }
            }

            // 1. Receta desbloqueada y ordenable
            if (def.recipe == null || string.IsNullOrEmpty(def.recipe.recipe_id))
            {
                reason = "Episodio sin receta vinculada";
                return false;
            }

            var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(def.recipe.recipe_id) : null);
            if (recipeSO == null)
            {
                reason = $"RecipeSO no encontrado: {def.recipe.recipe_id}";
                return false;
            }

            if (!RecipeManager.Instance.IsRecipeOrderable(recipeSO))
            {
                reason = $"Receta no ordenable actualmente: {def.recipe.recipe_id}";
                return false;
            }

            // 2. Nivel de jugador >= unlock_level
            int currentLevel = (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null ? progressionManagerRef.CurrentLevel : (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.level : (int?)null) ?? 1);
            if (currentLevel < def.recipe.unlock_level)
            {
                reason = $"Requiere nivel {def.recipe.unlock_level} (actual: {currentLevel})";
                return false;
            }

            // 3. Maestría prerrequisito (si existe en RecipeSO)
            if (!string.IsNullOrEmpty(recipeSO.requiredMasteryRecipeID) && recipeSO.requiredMasteryStars > 0)
            {
                int currentStars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef && recipeMasteryManagerRef != null ? recipeMasteryManagerRef.GetStars(recipeSO.requiredMasteryRecipeID) : 0);
                if (currentStars < recipeSO.requiredMasteryStars)
                {
                    var prereqRecipe = RecipeManager.Instance.GetRecipeByID(recipeSO.requiredMasteryRecipeID);
                    string prereqName = prereqRecipe != null ? prereqRecipe.recipeName : recipeSO.requiredMasteryRecipeID;
                    reason = $"Requiere maestría {recipeSO.requiredMasteryStars}★ en '{prereqName}' (tienes {currentStars}★)";
                    return false;
                }
            }

            // 4. Misiones previas completadas (desde conditions en gameplay)
            if (def.gameplay?.conditions != null)
            {
                foreach (var condition in def.gameplay.conditions)
                {
                    if (condition.StartsWith("quest:", StringComparison.OrdinalIgnoreCase))
                    {
                        string questId = condition.Substring(6).Trim();
                        if (!QuestManager.Instance.IsQuestCompleted(questId))
                        {
                            reason = $"Requiere misión previa completada: {questId}";
                            return false;
                        }
                    }
                    else if (condition.StartsWith("mastery:", StringComparison.OrdinalIgnoreCase))
                    {
                        // mastery:recipe_id:stars
                        var parts = condition.Substring(8).Split(':');
                        if (parts.Length >= 2)
                        {
                            string reqRecipeId = parts[0];
                            int reqStars = int.TryParse(parts[1], out int s) ? s : 1;
                            int currentStars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef2 && recipeMasteryManagerRef2 != null ? recipeMasteryManagerRef2.GetStars(reqRecipeId) : 0);
                            if (currentStars < reqStars)
                            {
                                var reqRecipe = RecipeManager.Instance.GetRecipeByID(reqRecipeId);
                                string reqName = reqRecipe != null ? reqRecipe.recipeName : reqRecipeId;
                                reason = $"Requiere maestría {reqStars}★ en '{reqName}'";
                                return false;
                            }
                        }
                    }
                    else if (condition.StartsWith("flag:", StringComparison.OrdinalIgnoreCase))
                    {
                        // flag:flag_key
                        string flagKey = condition.Substring(5).Trim();
                        if (state != null && !state.GetFlag(flagKey))
                        {
                            reason = $"Requiere flag narrativa: {flagKey}";
                            return false;
                        }
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Activa el episodio: registra estado Active, genera order_id único.
        /// Requiere CanActivate == true. Idempotente por story_id + versión.
        /// </summary>
        public bool Activate(string storyId, out string orderId, out string introDialogue)
        {
            orderId = null;
            introDialogue = null;

            if (!CanActivate(storyId, out string reason))
            {
                Debug.LogWarning($"[StoryEpisodeService] No se puede activar {storyId}: {reason}");
                return false;
            }

            if (!_definitions.TryGetValue(storyId, out var def))
            {
                return false;
            }

            // Vínculo con la campaña: el capítulo canónico de esta historia debe estar desbloqueado.
            var campaign = VillaDelChef.Narrative.CampaignContractManager.Instance;
            if (campaign != null)
            {
                string chapterId = VillaDelChef.Narrative.CampaignContractManager.GetChapterIdForAct(def.act);
                if (!campaign.IsChapterUnlocked(chapterId))
                {
                    Debug.Log($"[StoryEpisodeService] {storyId} bloqueada: capítulo {chapterId} aún no desbloqueado.");
                    orderId = null;
                    introDialogue = null;
                    return false;
                }
            }

            // Generar order_id único
            orderId = GenerateOrderId(storyId);

            // Crear/actualizar estado
            var state = new StoryEpisodeState
            {
                story_id = storyId,
                version = CURRENT_SCHEMA_VERSION,
                status = EpisodeStatus.Active,
                current_order_id = orderId,
                rewardClaimed = false,
                startedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                completedTimestampSeconds = 0,
                currentDialogueIndex = 0
            };

            // Copiar flags existentes si los había
            if (_states.TryGetValue(storyId, out var oldState))
            {
                state.flagKeys = new List<string>(oldState.flagKeys);
                state.flagValues = new List<string>(oldState.flagValues);
            }

            _states[storyId] = state;
            _activeOrderToStory[orderId] = storyId;

            // Obtener diálogo de introducción
            introDialogue = GetDialogueForMomentInternal(storyId, DialogueMoment.Introduction, state);

            // Persistir y notificar
            PersistState(storyId);
            OnStoryEpisodeActivated?.Invoke(storyId, orderId);
            OnStoryDialogueReady?.Invoke(storyId, DialogueMoment.Introduction, introDialogue);

            Debug.Log($"[StoryEpisodeService] Activado episodio {storyId} con order_id {orderId}");
            return true;
        }

        /// <summary>
        /// Marca el episodio como completado (éxito o fallo).
        /// </summary>
        public void Complete(string storyId, bool success)
        {
            if (!_states.TryGetValue(storyId, out var state))
            {
                Debug.LogWarning($"[StoryEpisodeService] Complete llamado para episodio inexistente: {storyId}");
                return;
            }

            if (state.status != EpisodeStatus.Active)
            {
                Debug.LogWarning($"[StoryEpisodeService] Complete llamado para episodio no activo: {storyId} (status={state.status})");
                return;
            }

            // Obtener definición para flag persistente
            _definitions.TryGetValue(storyId, out var def);

            // Limpiar mapping de order_id
            if (!string.IsNullOrEmpty(state.current_order_id))
            {
                _activeOrderToStory.Remove(state.current_order_id);
            }

            state.status = success ? EpisodeStatus.Completed : EpisodeStatus.Failed;
            state.completedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            state.current_order_id = null;

            if (success)
            {
                // Marcar flag narrativa persistente si existe
                if (def != null && !string.IsNullOrEmpty(def.narrative?.persistent_consequence))
                {
                    string flagKey = $"story_{storyId}_completed";
                    state.SetFlag(flagKey, true);
                }

                // La recompensa narrativa se marca como reclamada aquí (idempotente)
                state.rewardClaimed = true;
            }

            PersistState(storyId);
            OnStoryEpisodeCompleted?.Invoke(storyId, success);

            // Avanzar el objetivo de campaña asociado (capítulo canónico de esta historia)
            if (success)
            {
                var campaign = VillaDelChef.Narrative.CampaignContractManager.Instance;
                if (campaign != null) campaign.OnStoryCompleted(storyId);
            }

            // Disparar diálogo apropiado
            var moment = success ? DialogueMoment.Success : DialogueMoment.Failure;
            string dialogue = GetDialogueForMomentInternal(storyId, moment, state);
            OnStoryDialogueReady?.Invoke(storyId, moment, dialogue);

            Debug.Log($"[StoryEpisodeService] Episodio {storyId} completado: {(success ? "ÉXITO" : "FALLO")}");
        }

        /// <summary>
        /// Obtiene el estado persistente actual de un episodio.
        /// </summary>
        public bool GetState(string storyId, out StoryEpisodeState state)
        {
            return _states.TryGetValue(storyId, out state);
        }

        public bool SetEpisodeFlag(string storyId, string flagKey, bool value)
        {
            if (string.IsNullOrWhiteSpace(flagKey) || !_states.TryGetValue(storyId, out StoryEpisodeState state))
            {
                return false;
            }

            state.SetFlag(flagKey, value);
            PersistState(storyId);
            return true;
        }

        /// <summary>
        /// Registra que la recompensa narrativa fue reclamada (idempotencia anti-duplicado).
        /// </summary>
        public void RegisterRewardClaimed(string storyId)
        {
            if (_states.TryGetValue(storyId, out var state))
            {
                if (!state.rewardClaimed)
                {
                    state.rewardClaimed = true;
                    state.completedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                    state.status = EpisodeStatus.Completed;
                    PersistState(storyId);
                    Debug.Log($"[StoryEpisodeService] Recompensa reclamada registrada para {storyId}");
                }
            }
        }

        /// <summary>
        /// Completa un episodio activo buscando por order_id.
        /// Usado por CustomerController cuando se sirve o abandona un cliente.
        /// </summary>
        public void CompleteByOrderId(string orderId, bool success)
        {
            if (string.IsNullOrEmpty(orderId)) return;

            if (_activeOrderToStory.TryGetValue(orderId, out var storyId))
            {
                Complete(storyId, success);
            }
            else
            {
                Debug.LogWarning($"[StoryEpisodeService] CompleteByOrderId: order_id no encontrado: {orderId}");
            }
        }

        /// <summary>
        /// Obtiene el story_id asociado a un order_id activo.
        /// </summary>
        public bool TryGetStoryIdByOrderId(string orderId, out string storyId)
        {
            return _activeOrderToStory.TryGetValue(orderId, out storyId);
        }

        /// <summary>
        /// Busca un episodio activable para un cliente específico basado en sus preferencias,
        /// arquetipo y condiciones actuales. Recorre todas las definiciones y verifica CanActivate.
        /// </summary>
        public bool TryGetActiveEpisodeForCustomer(CustomerSO customerData, RecipeSO currentOrderedDish, out StoryEpisodeDefinition episodeDef, out string episodeOrderId)
        {
            episodeDef = null;
            episodeOrderId = null;

            if (customerData == null) return false;

            // Iterar todas las definiciones de episodios
            foreach (var kvp in _definitions)
            {
                var def = kvp.Value;
                if (def == null || def.recipe == null || string.IsNullOrEmpty(def.recipe.recipe_id)) continue;

                // Verificar si el cliente tiene preferencia por la receta del episodio
                bool matchesPreference = false;
                if (customerData.preferredFoods != null)
                {
                    foreach (var pref in customerData.preferredFoods)
                    {
                        if (pref != null && pref.recipeID == def.recipe.recipe_id)
                        {
                            matchesPreference = true;
                            break;
                        }
                    }
                }

                // También verificar si la receta coincide con el pedido actual del cliente (si ya tiene uno)
                if (!matchesPreference && currentOrderedDish != null && currentOrderedDish.recipeID == def.recipe.recipe_id)
                {
                    matchesPreference = true;
                }

                // Si no hay match de preferencia, continuar (el episodio es para un tipo de cliente específico)
                if (!matchesPreference) continue;

                // Verificar si puede activarse
                if (CanActivate(def.story_id, out string reason))
                {
                    episodeDef = def;
                    // Generar order_id anticipado (el real se genera en Activate)
                    episodeOrderId = GenerateOrderId(def.story_id);
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Obtiene una lista priorizada de episodios activables para un cliente, filtrados por:
        /// - Receta ordenable (RecipeManager.IsRecipeOrderable)
        /// - Nivel del jugador >= unlock_level
        /// - Maestría requerida (si aplica)
        /// - Quests previas completadas (desde gameplay.conditions)
        /// - Flags narrativas requeridas
        /// - Arquetipo de cliente compatible (si narrative.participantes especifica)
        /// 
        /// La lista se ordena por:
        /// 1. Episodios del acto actual del jugador > actos previos > actos futuros
        /// 2. Dentro del acto: P0 > P1 > P2
        /// 3. Luego por chapter_index
        /// </summary>
        public List<StoryEpisodeDefinition> GetActivatableEpisodesForCustomer(
            CustomerSO customerData,
            RecipeSO candidateRecipe,
            List<RecipeSO> availableRecipes)
        {
            var result = new List<StoryEpisodeDefinition>();

            if (customerData == null || candidateRecipe == null)
                return result;

            int currentLevel = (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null ? progressionManagerRef.CurrentLevel : (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.level : (int?)null) ?? 1);
            string currentAct = GetCurrentPlayerAct(currentLevel);

            // Obtener todos los episodios para esta receta (usando el índice del loader)
            var episodesForRecipe = StoryEpisodeLoader.GetEpisodesByRecipeId(candidateRecipe.recipeID);

            // Prioridad de acto: actual (0), previos (1), futuros (2)
            var actPriority = new Dictionary<string, int>();
            var acts = StoryEpisodeLoader.GetAvailableActs();
            int currentActIndex = GetActIndex(currentAct);
            
            foreach (var act in acts)
            {
                int actIdx = GetActIndex(act);
                if (actIdx == currentActIndex) actPriority[act] = 0;
                else if (actIdx < currentActIndex) actPriority[act] = 1;
                else actPriority[act] = 2;
            }

            var priorityOrder = new Dictionary<string, int> { { "P0", 0 }, { "P1", 1 }, { "P2", 2 } };

            foreach (var def in episodesForRecipe)
            {
                if (def == null || def.recipe == null) continue;

                // Verificar estado del episodio (no activo, no completado con recompensa)
                if (_states.TryGetValue(def.story_id, out var state))
                {
                    if (state.status == EpisodeStatus.Active) continue;
                    if (state.status == EpisodeStatus.Completed && state.rewardClaimed) continue;
                }

                // 1. Verificar RecipeManager.IsRecipeOrderable
                var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(def.recipe.recipe_id) : null);
                if (recipeSO == null || !RecipeManager.Instance.IsRecipeOrderable(recipeSO))
                    continue;

                // 2. Nivel de jugador >= unlock_level
                if (currentLevel < def.recipe.unlock_level)
                    continue;

                // 3. Maestría prerrequisito
                if (!string.IsNullOrEmpty(recipeSO.requiredMasteryRecipeID) && recipeSO.requiredMasteryStars > 0)
                {
                    int currentStars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef && recipeMasteryManagerRef != null ? recipeMasteryManagerRef.GetStars(recipeSO.requiredMasteryRecipeID) : 0);
                    if (currentStars < recipeSO.requiredMasteryStars)
                        continue;
                }

                // 4. Misiones previas y flags (desde gameplay.conditions)
                bool conditionsMet = true;
                if (def.gameplay?.conditions != null)
                {
                    foreach (var condition in def.gameplay.conditions)
                    {
                        if (condition.StartsWith("quest:", StringComparison.OrdinalIgnoreCase))
                        {
                            string questId = condition.Substring(6).Trim();
                            if (!QuestManager.Instance.IsQuestCompleted(questId))
                            {
                                conditionsMet = false;
                                break;
                            }
                        }
                        else if (condition.StartsWith("mastery:", StringComparison.OrdinalIgnoreCase))
                        {
                            var parts = condition.Substring(8).Split(':');
                            if (parts.Length >= 2)
                            {
                                string reqRecipeId = parts[0];
                                int reqStars = int.TryParse(parts[1], out int s) ? s : 1;
                                int currentStars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef2 && recipeMasteryManagerRef2 != null ? recipeMasteryManagerRef2.GetStars(reqRecipeId) : 0);
                                if (currentStars < reqStars)
                                {
                                    conditionsMet = false;
                                    break;
                                }
                            }
                        }
                        else if (condition.StartsWith("flag:", StringComparison.OrdinalIgnoreCase))
                        {
                            string flagKey = condition.Substring(5).Trim();
                            if (state != null && !state.GetFlag(flagKey))
                            {
                                conditionsMet = false;
                                break;
                            }
                        }
                    }
                }

                if (!conditionsMet)
                    continue;

                // 5. Arquetipo de cliente compatible (opcional - verificar si narrative.participantes menciona un tipo)
                // Por ahora aceptamos todos los arquetipos; se puede extender si el JSON incluye customer_archetype

                // Calcular prioridad de ordenamiento
                int actPri = actPriority.TryGetValue(def.act, out var ap) ? ap : 3;
                int prio = priorityOrder.TryGetValue(def.priority, out var pp) ? pp : 99;
                
                result.Add(def);
            }

            // Ordenar: acto actual > previos > futuros, luego P0 > P1 > P2, luego chapter_index
            result.Sort((a, b) =>
            {
                int actA = actPriority.TryGetValue(a.act, out var aap) ? aap : 3;
                int actB = actPriority.TryGetValue(b.act, out var abp) ? abp : 3;
                if (actA != actB) return actA.CompareTo(actB);

                int prioA = priorityOrder.TryGetValue(a.priority, out var pa) ? pa : 99;
                int prioB = priorityOrder.TryGetValue(b.priority, out var pb) ? pb : 99;
                if (prioA != prioB) return prioA.CompareTo(prioB);

                return a.chapter_index.CompareTo(b.chapter_index);
            });

            return result;
        }

        /// <summary>
        /// Determina el acto actual del jugador basado en su nivel.
        /// Acto I: Niveles 1-5, Acto II: 6-10, Acto III: 11-15, Acto IV: 16-20,
        /// Acto V: 21-25, Acto VI: 26-30, Acto VII: 31-35, Acto VIII: 36-40+
        /// </summary>
        private string GetCurrentPlayerAct(int playerLevel)
        {
            if (playerLevel <= 5) return "I";
            if (playerLevel <= 10) return "II";
            if (playerLevel <= 15) return "III";
            if (playerLevel <= 20) return "IV";
            if (playerLevel <= 25) return "V";
            if (playerLevel <= 30) return "VI";
            if (playerLevel <= 35) return "VII";
            return "VIII";
        }

        /// <summary>
        /// Convierte número romano a índice (I=0, II=1, etc.)
        /// </summary>
        private int GetActIndex(string act)
        {
            switch (act)
            {
                case "I": return 0;
                case "II": return 1;
                case "III": return 2;
                case "IV": return 3;
                case "V": return 4;
                case "VI": return 5;
                case "VII": return 6;
                case "VIII": return 7;
                default: return 99;
            }
        }

        /// <summary>
        /// Obtiene el diálogo apropiado para el momento actual.
        /// Controla anti-repeat vía currentDialogueIndex.
        /// </summary>
        public string GetDialogueForMoment(string storyId, DialogueMoment moment)
        {
            if (!_states.TryGetValue(storyId, out var state))
            {
                return string.Empty;
            }

            return GetDialogueForMomentInternal(storyId, moment, state);
        }

        /// <summary>
        /// Callback de SaveManager al guardar partida.
        /// </summary>
        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            // Asegurar que el diccionario existe
            if (data.storyEpisodes == null)
            {
                data.storyEpisodes = new Dictionary<string, StoryEpisodeState>();
            }

            // Sincronizar estados actuales
            data.storyEpisodes.Clear();
            foreach (var kvp in _states)
            {
                data.storyEpisodes[kvp.Key] = kvp.Value;
            }

            // Versión del esquema del servicio narrativo
            data.storyServiceSchemaVersion = CURRENT_SCHEMA_VERSION;

            Debug.Log($"[StoryEpisodeService] OnSaveGame: {data.storyEpisodes.Count} episodios serializados.");
        }

        /// <summary>
        /// Callback de SaveManager al cargar partida.
        /// </summary>
        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v7 → v8: inicializar storyEpisodes si es null
            if (data.saveVersion < 8)
            {
                if (data.storyEpisodes == null)
                {
                    data.storyEpisodes = new Dictionary<string, StoryEpisodeState>();
                }
                // Migrar estados legacy si existieran
                foreach (var kvp in data.storyEpisodes)
                {
                    if (kvp.Value != null && kvp.Value.version < 1)
                    {
                        kvp.Value.version = 1;
                    }
                }
                data.storyServiceSchemaVersion = 1;
                // Nota: SaveManager se encarga de actualizar data.saveVersion = 8 en su migración
            }

            HydrateFromSave(data);
            Debug.Log($"[StoryEpisodeService] OnLoadGame completado. Episodios cargados: {_states.Count}");
        }

        // ==================== INTERNAL HELPERS ====================

        private string GetDialogueForMomentInternal(string storyId, DialogueMoment moment, StoryEpisodeState state)
        {
            if (!_definitions.TryGetValue(storyId, out var def) || def.narrative == null)
            {
                return string.Empty;
            }

            string dialogue = moment switch
            {
                DialogueMoment.Introduction => def.narrative.dialogue_order,
                DialogueMoment.Preparation60 => def.narrative.dialogue_complication,
                DialogueMoment.Preparation30 => def.narrative.dialogue_complication,
                DialogueMoment.Preparation10 => def.narrative.dialogue_complication,
                DialogueMoment.Success => def.narrative.dialogue_success,
                DialogueMoment.Failure => def.narrative.dialogue_failure,
                DialogueMoment.Recovery => def.narrative.recovery,
                _ => string.Empty
            };

            // Anti-repeat: incrementar índice solo para momentos de preparación
            if (moment >= DialogueMoment.Preparation60 && moment <= DialogueMoment.Preparation10)
            {
                state.currentDialogueIndex++;
            }

            return dialogue ?? string.Empty;
        }

        private string GenerateOrderId(string storyId)
        {
            return $"{storyId}_order_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{UnityEngine.Random.Range(1000, 9999)}";
        }

        private void PersistState(string storyId)
        {
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
        }

        // ==================== EVENT HANDLERS (Pasivos) ====================

        private void OnCustomerOrderedHandler(object customerObj)
        {
            // NOTA: Requiere que CustomerController exponga EpisodeOrderId
            // Cuando un cliente hace un pedido vinculado a un episodio narrativo,
            // CustomerController debe asignar customer.EpisodeOrderId = orderId
            // y este handler confirmaría la activación.
            // Implementación pendiente de integración en CustomerController.
        }

        private void OnCustomerServedHandler(object customerObj, bool satisfied)
        {
            // NOTA: Requiere que CustomerController exponga EpisodeOrderId
            // if (customerObj is Customers.CustomerController customer && !string.IsNullOrEmpty(customer.EpisodeOrderId))
            // {
            //     CompleteByOrderId(customer.EpisodeOrderId, satisfied);
            // }
            // Implementación pendiente de integración en CustomerController.
        }

        private void OnCustomerLeftHandler(object customerObj)
        {
            if (customerObj == null) return;

            // QC-05: la salida del cliente cierra el episodio que siga abierto.
            // Si fue servido, CustomerController ya lo completó con éxito y limpió el id.
            // Si abandonó el pedido, ya lo cerró como fallo antes de caminar a la salida.
            // Este cierre cubre las demás salidas (grupo disuelto, ruta fallida, retirada
            // temprana) que antes dejaban el episodio activo indefinidamente.
            string orderId = customerObj is VillaDelChef.Customers.CustomerController customer && customer != null
                ? customer.CurrentEpisodeOrderId
                : null;
            if (string.IsNullOrEmpty(orderId)) return;

            // No tocar episodios ya completados: solo se cierra un order_id aún activo.
            if (!_activeOrderToStory.TryGetValue(orderId, out string storyId)) return;
            if (string.IsNullOrEmpty(storyId) || !_states.TryGetValue(storyId, out StoryEpisodeState state) ||
                state == null || state.status != EpisodeStatus.Active || state.current_order_id != orderId) return;

            CompleteByOrderId(orderId, false);
        }

        private void OnRecipeMasteryUpgradedHandler(string recipeID, int newStars)
        {
            // Re-evaluar episodios en espera por maestría
            // No hacemos nada activo aquí; CanActivate lo verificará cuando se intente activar
        }

        private void OnQuestCompletedHandler(QuestSO quest)
        {
            // Re-evaluar episodios gated por misiones
            // CanActivate lo verificará cuando se intente activar
        }

        private void OnMealIntervalChangedHandler(string newIntervalName)
        {
            // Opcional: filtrar episodios por franja horaria si el diseño lo requiere
        }
    }
}
