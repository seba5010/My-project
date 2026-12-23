using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Servicio de seguimiento de progreso de historias narrativas.
    /// Calcula % de progreso por historia, verifica desbloqueos y progreso por acto.
    /// Integra: StoryEpisodeService, NotebookService, RestaurantIdentityEvaluator.
    /// </summary>
    public class StoryProgressTracker : MonoBehaviour
    {
        public static StoryProgressTracker Instance { get; private set; }

        [Header("Config")]
        [Tooltip("Peso del estado del episodio en el progreso total (0-1)")]
        [Range(0f, 1f)] public float episodeStateWeight = 0.4f;
        [Tooltip("Peso de páginas de cuaderno desbloqueadas en el progreso total (0-1)")]
        [Range(0f, 1f)] public float notebookWeight = 0.2f;
        [Tooltip("Peso de identidad de restaurante evaluada en el progreso total (0-1)")]
        [Range(0f, 1f)] public float identityWeight = 0.2f;
        [Tooltip("Peso de recetas maestras relacionadas en el progreso total (0-1)")]
        [Range(0f, 1f)] public float masteryWeight = 0.2f;

        private bool _initialized = false;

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

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // Esperar a que los servicios estén listos
            StartCoroutine(WaitForServices());
        }

        private System.Collections.IEnumerator WaitForServices()
        {
            yield return new WaitUntil(() =>
                StoryEpisodeService.Instance != null &&
                StoryEpisodeLoader.GetDefinitions().Count > 0);

            _initialized = true;
            Debug.Log("[StoryProgressTracker] Inicializado y listo.");
        }

        /// <summary>
        /// Obtiene el progreso total de una historia (0-100%).
        /// Basado en: estado del episodio + páginas de cuaderno + identidad + maestría.
        /// </summary>
        public float GetStoryProgress(string storyId)
        {
            if (!_initialized) return 0f;
            if (string.IsNullOrEmpty(storyId)) return 0f;

            var service = StoryEpisodeService.Instance;
            if (service == null) return 0f;

            if (!service.TryGetEpisode(storyId, out var def)) return 0f;

            float totalProgress = 0f;
            float totalWeight = 0f;

            // 1. Estado del episodio (40%)
            float episodeProgress = GetEpisodeStateProgress(storyId);
            totalProgress += episodeProgress * episodeStateWeight;
            totalWeight += episodeStateWeight;

            // 2. Páginas de cuaderno relacionadas (20%)
            float notebookProgress = GetNotebookProgressForStory(storyId, def);
            totalProgress += notebookProgress * notebookWeight;
            totalWeight += notebookWeight;

            // 3. Identidad del restaurante (20%)
            float identityProgress = GetIdentityProgressForStory(storyId, def);
            totalProgress += identityProgress * identityWeight;
            totalWeight += identityWeight;

            // 4. Maestría de receta relacionada (20%)
            float masteryProgress = GetMasteryProgressForStory(storyId, def);
            totalProgress += masteryProgress * masteryWeight;
            totalWeight += masteryWeight;

            // Normalizar si los pesos no suman 1
            if (totalWeight > 0f)
            {
                totalProgress /= totalWeight;
            }

            return Mathf.Clamp01(totalProgress) * 100f;
        }

        /// <summary>
        /// Progreso basado en el estado del episodio.
        /// NotStarted=0%, Active=50%, Completed=100%, Failed=25%
        /// </summary>
        private float GetEpisodeStateProgress(string storyId)
        {
            var service = StoryEpisodeService.Instance;
            if (service == null) return 0f;

            if (!service.GetState(storyId, out var state)) return 0f;

            return state.status switch
            {
                EpisodeStatus.NotStarted => 0f,
                EpisodeStatus.Active => 0.5f,
                EpisodeStatus.Completed => state.rewardClaimed ? 1f : 0.9f,
                EpisodeStatus.Failed => 0.25f,
                _ => 0f
            };
        }

        /// <summary>
        /// Progreso basado en páginas de cuaderno relacionadas con la historia.
        /// </summary>
        private float GetNotebookProgressForStory(string storyId, StoryEpisodeDefinition def)
        {
            var notebook = NotebookService.Instance;
            if (notebook == null) return 0f;

            var allPages = notebook.GetAllPages();
            var unlockedPages = notebook.GetUnlockedPages();

            if (allPages.Count == 0) return 0f;

            // Páginas relacionadas: las que comparten acto o receta con la historia
            int relatedTotal = 0;
            int relatedUnlocked = 0;

            foreach (var kvp in allPages)
            {
                var page = kvp.Value;
                bool isRelated = IsPageRelatedToStory(page, def);

                if (isRelated)
                {
                    relatedTotal++;
                    if (page.isUnlocked) relatedUnlocked++;
                }
            }

            // Si no hay páginas directamente relacionadas, usar progreso global del cuaderno
            if (relatedTotal == 0)
            {
                return allPages.Count > 0 ? (float)unlockedPages.Count / allPages.Count : 0f;
            }

            return (float)relatedUnlocked / relatedTotal;
        }

        /// <summary>
        /// Verifica si una página de cuaderno está relacionada con una historia.
        /// </summary>
        private bool IsPageRelatedToStory(NotebookPage page, StoryEpisodeDefinition def)
        {
            // Relación por acto (páginas del mismo acto)
            // Las páginas actuales no tienen acto explícito, pero podemos inferir por contenido
            // vc_nota_01 (Elena) -> Acto I/II
            // vc_nota_02 (Regional) -> Acto I/II/III
            // vc_nota_03 (Bruno) -> Acto II/III
            // vc_nota_04 (Habituales) -> Acto III/IV
            // vc_nota_05 (5★) -> Acto IV+

            string act = def.act;
            int actIndex = GetActIndex(act);

            return page.pageId switch
            {
                "vc_nota_01" => actIndex <= 1,  // Elena: Actos I-II
                "vc_nota_02" => actIndex <= 2,  // Regional: Actos I-III
                "vc_nota_03" => actIndex >= 1 && actIndex <= 2, // Bruno: Actos II-III
                "vc_nota_04" => actIndex >= 2 && actIndex <= 3, // Habituales: Actos III-IV
                "vc_nota_05" => actIndex >= 3,  // 5★: Actos IV+
                _ => false
            };
        }

        /// <summary>
        /// Progreso basado en identidad de restaurante evaluada.
        /// </summary>
        private float GetIdentityProgressForStory(string storyId, StoryEpisodeDefinition def)
        {
            var identity = (RestaurantIdentityEvaluator.Instance is var restaurantIdentityEvaluatorRef && restaurantIdentityEvaluatorRef != null ? restaurantIdentityEvaluatorRef.GetIdentity() : null);
            if (identity == null || identity.metrics == null) return 0f;

            // Evaluar cuánto la identidad actual coincide con el tema de la historia
            float matchScore = 0f;

            string act = def.act;
            int actIndex = GetActIndex(act);

            // Por acto, diferentes estilos son más relevantes
            switch (actIndex)
            {
                case 0: // Acto I - Inicios, tradicionales
                case 1: // Acto II - Tradicionales, huerta
                    matchScore = Mathf.Max(
                        identity.metrics.GetValueOrDefault("traditionalRecipesRatio"),
                        identity.metrics.GetValueOrDefault("regionalRecipesRatio"),
                        identity.metrics.GetValueOrDefault("gardenRecipesRatio"));
                    break;

                case 2: // Acto III - Familiar, habituales
                case 3: // Acto IV - Familiar, maestría
                    matchScore = Mathf.Max(
                        identity.metrics.GetValueOrDefault("regularCustomerRate"),
                        identity.metrics.GetValueOrDefault("tableCompletionRate"),
                        identity.metrics.GetValueOrDefault("traditionalRecipesRatio"));
                    break;

                case 4: // Acto V - Maestría, agilidad
                case 5: // Acto VI - Maestría, agilidad
                    matchScore = Mathf.Max(
                        identity.metrics.GetValueOrDefault("fastRecipesRatio"),
                        identity.metrics.GetValueOrDefault("avgServiceTimeMinutes") > 0
                            ? Mathf.Clamp01(1f - identity.metrics.GetValueOrDefault("avgServiceTimeMinutes") / 10f)
                            : 0f,
                        identity.metrics.GetValueOrDefault("uniqueRecipesServed") / 20f);
                    break;

                default: // Actos VII-VIII - Todo
                    matchScore = (identity.metrics.GetValueOrDefault("traditionalRecipesRatio") +
                                 identity.metrics.GetValueOrDefault("fastRecipesRatio") +
                                 identity.metrics.GetValueOrDefault("gardenRecipesRatio") +
                                 identity.metrics.GetValueOrDefault("regionalRecipesRatio") +
                                 identity.metrics.GetValueOrDefault("regularCustomerRate")) / 5f;
                    break;
            }

            return Mathf.Clamp01(matchScore);
        }

        /// <summary>
        /// Progreso basado en maestría de la receta vinculada a la historia.
        /// </summary>
        private float GetMasteryProgressForStory(string storyId, StoryEpisodeDefinition def)
        {
            if (def.recipe == null || string.IsNullOrEmpty(def.recipe.recipe_id)) return 0f;

            var mastery = RecipeMasteryManager.Instance;
            if (mastery == null) return 0f;

            int stars = mastery.GetStars(def.recipe.recipe_id);
            // 5 estrellas = 100%
            return Mathf.Clamp01(stars / 5f);
        }

        /// <summary>
        /// Verifica si una historia está desbloqueada.
        /// Valida: nivel, acto anterior completado, condiciones narrativas.
        /// </summary>
        public bool IsStoryUnlocked(string storyId, out string reason)
        {
            reason = string.Empty;

            if (!_initialized)
            {
                reason = "Sistema no inicializado";
                return false;
            }

            var service = StoryEpisodeService.Instance;
            if (service == null)
            {
                reason = "StoryEpisodeService no disponible";
                return false;
            }

            if (!service.TryGetEpisode(storyId, out var def))
            {
                reason = $"Episodio no encontrado: {storyId}";
                return false;
            }

            // 1. Verificar estado actual
            if (service.GetState(storyId, out var state))
            {
                if (state.status == EpisodeStatus.Active || state.status == EpisodeStatus.Completed)
                {
                    reason = "Historia ya activa o completada";
                    return true; // Ya desbloqueada si está activa/completada
                }
            }

            // 2. Verificar CanActivate del servicio (nivel, maestría, quests, flags)
            if (service.CanActivate(storyId, out reason))
            {
                return true;
            }

            // 3. Verificar acto anterior completado (para historias no-P0)
            if (def.priority != "P0" && !IsPreviousActCompleted(def.act))
            {
                reason = $"Requiere completar el acto anterior ({GetPreviousAct(def.act)})";
                return false;
            }

            return false;
        }

        /// <summary>
        /// Verifica si el acto anterior tiene al menos una historia completada.
        /// </summary>
        private bool IsPreviousActCompleted(string currentAct)
        {
            string prevAct = GetPreviousAct(currentAct);
            if (string.IsNullOrEmpty(prevAct)) return true; // Acto I no tiene anterior

            var prevEpisodes = StoryEpisodeLoader.GetEpisodesByAct(prevAct);
            var service = StoryEpisodeService.Instance;

            foreach (var ep in prevEpisodes)
            {
                if (service.GetState(ep.story_id, out var state))
                {
                    if (state.status == EpisodeStatus.Completed && state.rewardClaimed)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private string GetPreviousAct(string act)
        {
            switch (act)
            {
                case "II": return "I";
                case "III": return "II";
                case "IV": return "III";
                case "V": return "IV";
                case "VI": return "V";
                case "VII": return "VI";
                case "VIII": return "VII";
                default: return null;
            }
        }

        /// <summary>
        /// Obtiene el porcentaje de historias completadas en un acto.
        /// </summary>
        public float GetActProgress(string act)
        {
            if (!_initialized) return 0f;
            if (string.IsNullOrEmpty(act)) return 0f;

            var episodes = StoryEpisodeLoader.GetEpisodesByAct(act);
            if (episodes.Count == 0) return 0f;

            var service = StoryEpisodeService.Instance;
            if (service == null) return 0f;

            int completedCount = 0;
            foreach (var ep in episodes)
            {
                if (service.GetState(ep.story_id, out var state))
                {
                    if (state.status == EpisodeStatus.Completed && state.rewardClaimed)
                    {
                        completedCount++;
                    }
                }
            }

            return (float)completedCount / episodes.Count * 100f;
        }

        /// <summary>
        /// Obtiene el número de historias completadas en un acto.
        /// </summary>
        public int GetActCompletedCount(string act)
        {
            if (!_initialized) return 0;

            var episodes = StoryEpisodeLoader.GetEpisodesByAct(act);
            var service = StoryEpisodeService.Instance;
            if (service == null) return 0;

            int count = 0;
            foreach (var ep in episodes)
            {
                if (service.GetState(ep.story_id, out var state))
                {
                    if (state.status == EpisodeStatus.Completed && state.rewardClaimed)
                        count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Obtiene el total de historias en un acto.
        /// </summary>
        public int GetActTotalCount(string act)
        {
            return StoryEpisodeLoader.GetEpisodesByAct(act)?.Count ?? 0;
        }

        /// <summary>
        /// Convierte número de acto romano a índice (I=0, II=1, etc.)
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
        /// Fuerza recálculo de progreso (para UI o testing).
        /// </summary>
        public void ForceRefresh()
        {
            // No hay estado interno que refrescar, los cálculos son en tiempo real
        }
    }
}
