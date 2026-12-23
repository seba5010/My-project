using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Servicio singleton para obtener diálogos contextuales de CustomerMomentSO.
    /// Prioridad: historia activa → arquetipo+receta+franja → arquetipo+franja → arquetipo → general.
    /// Incluye anti-repeat por (customerSessionId, momentId).
    /// </summary>
    public class CustomerMomentService : MonoBehaviour
    {
        public static CustomerMomentService Instance { get; private set; }

        [Header("Configuration")]
        [Tooltip("Catálogo de momentos narrativos (Resources/Narrative/customer_moments_catalog)")]
        public CustomerMomentSO[] momentsCatalog;

        [Tooltip("Cargar automáticamente desde Resources al iniciar")]
        public bool autoLoadFromResources = true;

        [Tooltip("Ruta en Resources para el catálogo")]
        public string resourcesPath = "Narrative/customer_moments_catalog";

        // Anti-repeat tracking: (customerSessionId, momentId) -> lastUsedVariantId
        private readonly Dictionary<string, string> _lastUsedVariant = new Dictionary<string, string>();

        // Cache de momentos indexados por momentId para lookup rápido
        private readonly Dictionary<string, List<CustomerMomentSO>> _momentsById = new Dictionary<string, List<CustomerMomentSO>>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                Initialize();
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Initialize()
        {
            LoadCatalog();
            BuildIndex();
        }

        private void LoadCatalog()
        {
            if (momentsCatalog == null || momentsCatalog.Length == 0)
            {
                if (autoLoadFromResources)
                {
                    var loaded = Resources.LoadAll<CustomerMomentSO>(resourcesPath);
                    if (loaded != null && loaded.Length > 0)
                    {
                        momentsCatalog = loaded;
                        Debug.Log($"[CustomerMomentService] Cargados {momentsCatalog.Length} momentos desde Resources/{resourcesPath}");
                    }
                    else
                    {
                        Debug.LogWarning($"[CustomerMomentService] No se encontraron momentos en Resources/{resourcesPath}");
                    }
                }
            }
            else
            {
                Debug.Log($"[CustomerMomentService] Usando catálogo asignado en Inspector: {momentsCatalog.Length} momentos");
            }
        }

        private void BuildIndex()
        {
            _momentsById.Clear();
            if (momentsCatalog == null) return;

            foreach (var moment in momentsCatalog)
            {
                if (moment == null || string.IsNullOrWhiteSpace(moment.momentId)) continue;

                if (!_momentsById.TryGetValue(moment.momentId, out var list))
                {
                    list = new List<CustomerMomentSO>();
                    _momentsById[moment.momentId] = list;
                }
                list.Add(moment);
            }

            // Ordenar cada lista por prioridad descendente
            foreach (var kvp in _momentsById)
            {
                kvp.Value.Sort((a, b) => b.priority.CompareTo(a.priority));
            }
        }

        /// <summary>
        /// Obtiene el diálogo apropiado para un momento y contexto dados.
        /// </summary>
        /// <param name="momentId">ID del momento (arrival, order, waiting_60, waiting_30, waiting_10, served, failed)</param>
        /// <param name="customer">CustomerSO del cliente actual</param>
        /// <param name="recipe">RecipeSO del plato pedido (opcional)</param>
        /// <param name="context">Diccionario de contexto adicional: timeOfDay, storyFlags, level, etc.</param>
        /// <returns>Texto del diálogo seleccionado, o string.Empty si no hay coincidencia</returns>
        public string GetDialogueForMoment(
            string momentId,
            CustomerSO customer,
            RecipeSO recipe,
            Dictionary<string, object> context = null)
        {
            if (string.IsNullOrWhiteSpace(momentId))
            {
                Debug.LogWarning("[CustomerMomentService] momentId vacío");
                return string.Empty;
            }

            // 1. PRIORIDAD MÁXIMA: Historia activa (StoryEpisodeService)
            if (!string.IsNullOrWhiteSpace(GetActiveStoryId(context)))
            {
                string storyDialogue = GetStoryEpisodeDialogue(momentId, context);
                if (!string.IsNullOrWhiteSpace(storyDialogue))
                {
                    return storyDialogue;
                }
            }

            // 2. Buscar en catálogo de CustomerMomentSO
            if (!_momentsById.TryGetValue(momentId, out var candidates) || candidates.Count == 0)
            {
                Debug.LogWarning($"[CustomerMomentService] No hay momentos definidos para momentId: {momentId}");
                return string.Empty;
            }

            string customerSessionId = GetCustomerSessionId(context);
            string archetypeKey = (customer != null ? customer.archetype.ToString() : null) ?? "Normal";
            string recipeTagsKey = GetRecipeTagsKey(recipe);
            string timeOfDayKey = GetTimeOfDayKey(context);
            string storyTagsKey = GetStoryTagsKey(context);

            // Filtrar y ordenar candidatos por prioridad de matching
            var scoredCandidates = new List<(CustomerMomentSO moment, int score, DialogueVariant variant)>();

            foreach (var moment in candidates)
            {
                if (!moment.IsValid(out _)) continue;

                // Verificar condiciones
                if (!CheckConditions(moment.conditions, context)) continue;

                // Calcular score de coincidencia
                int score = CalculateMatchScore(moment, archetypeKey, recipeTagsKey, timeOfDayKey, storyTagsKey);
                if (score < 0) continue; // No coincide

                // Seleccionar mejor variante para este momento
                var variant = SelectBestVariant(moment, customerSessionId, momentId);
                if (!string.IsNullOrWhiteSpace(variant.text))
                {
                    scoredCandidates.Add((moment, score, variant));
                }
            }

            if (scoredCandidates.Count == 0)
            {
                return string.Empty;
            }

            // Ordenar por score descendente, luego por prioridad del momento
            scoredCandidates.Sort((a, b) =>
            {
                if (a.score != b.score) return b.score.CompareTo(a.score);
                return b.moment.priority.CompareTo(a.moment.priority);
            });

            var selected = scoredCandidates[0];
            MarkVariantUsed(customerSessionId, momentId, selected.variant.variantId);
            return selected.variant.text;
        }

        /// <summary>
        /// Obtiene diálogo directamente de StoryEpisodeService si hay episodio activo.
        /// </summary>
        private string GetStoryEpisodeDialogue(string momentId, Dictionary<string, object> context)
        {
            if (StoryEpisodeService.Instance == null) return string.Empty;

            string activeStoryId = GetActiveStoryId(context);
            if (string.IsNullOrWhiteSpace(activeStoryId)) return string.Empty;

            // Mapear momentId a DialogueMoment
            DialogueMoment dialogueMoment = MapMomentIdToDialogueMoment(momentId);
            return StoryEpisodeService.Instance.GetDialogueForMoment(activeStoryId, dialogueMoment);
        }

        private DialogueMoment MapMomentIdToDialogueMoment(string momentId)
        {
            return momentId switch
            {
                "arrival" => DialogueMoment.Introduction,
                "order" => DialogueMoment.Introduction, // order usa introduction en episodios
                "waiting_60" => DialogueMoment.Preparation60,
                "waiting_30" => DialogueMoment.Preparation30,
                "waiting_10" => DialogueMoment.Preparation10,
                "served" => DialogueMoment.Success,
                "failed" => DialogueMoment.Failure,
                _ => DialogueMoment.Introduction
            };
        }

        private string GetActiveStoryId(Dictionary<string, object> context)
        {
            if (context != null && context.TryGetValue("activeStoryId", out var storyIdObj))
            {
                return storyIdObj as string;
            }
            return null;
        }

        private string GetCustomerSessionId(Dictionary<string, object> context)
        {
            if (context != null && context.TryGetValue("customerSessionId", out var sessionIdObj))
            {
                return sessionIdObj as string;
            }
            return Guid.NewGuid().ToString("N");
        }

        private string GetRecipeTagsKey(RecipeSO recipe)
        {
            if (recipe == null) return string.Empty;
            // Podría extraerse de recipe.tags o recipe.recipeID
            return recipe.recipeID ?? string.Empty;
        }

        private string GetTimeOfDayKey(Dictionary<string, object> context)
        {
            if (context != null && context.TryGetValue("timeOfDay", out var todObj))
            {
                return todObj as string;
            }
            // Default basado en hora real del juego si WorldClock está disponible
            return "lunch";
        }

        private string GetStoryTagsKey(Dictionary<string, object> context)
        {
            if (context != null && context.TryGetValue("storyTags", out var tagsObj))
            {
                return tagsObj as string;
            }
            return string.Empty;
        }

        private bool CheckConditions(string[] conditions, Dictionary<string, object> context)
        {
            if (conditions == null || conditions.Length == 0) return true;
            if (context == null) return false;

            foreach (var condition in conditions)
            {
                if (string.IsNullOrWhiteSpace(condition)) continue;

                // Formato: "key>=value", "key==value", "key<=value", "flag:key", "story:story_id_completed"
                if (condition.StartsWith("flag:", StringComparison.OrdinalIgnoreCase))
                {
                    string flagKey = condition.Substring(5).Trim();
                    if (!context.TryGetValue(flagKey, out var flagVal) || !(bool)flagVal)
                        return false;
                }
                else if (condition.StartsWith("story:", StringComparison.OrdinalIgnoreCase))
                {
                    string storyKey = condition.Substring(6).Trim();
                    if (!context.TryGetValue(storyKey, out var storyVal) || !(bool)storyVal)
                        return false;
                }
                else if (condition.Contains(">="))
                {
                    var parts = condition.Split(new[] { ">=" }, StringSplitOptions.None);
                    if (parts.Length == 2 && context.TryGetValue(parts[0].Trim(), out var val))
                    {
                        if (val is int intVal && int.TryParse(parts[1].Trim(), out int required))
                        {
                            if (intVal < required) return false;
                        }
                        else if (val is float floatVal && float.TryParse(parts[1].Trim(), out float reqF))
                        {
                            if (floatVal < reqF) return false;
                        }
                    }
                }
                else if (condition.Contains("<="))
                {
                    var parts = condition.Split(new[] { "<=" }, StringSplitOptions.None);
                    if (parts.Length == 2 && context.TryGetValue(parts[0].Trim(), out var val))
                    {
                        if (val is int intVal && int.TryParse(parts[1].Trim(), out int required))
                        {
                            if (intVal > required) return false;
                        }
                    }
                }
                else if (condition.Contains("=="))
                {
                    var parts = condition.Split(new[] { "==" }, StringSplitOptions.None);
                    if (parts.Length == 2 && context.TryGetValue(parts[0].Trim(), out var val))
                    {
                        if (!val.Equals(parts[1].Trim())) return false;
                    }
                }
            }
            return true;
        }

        private int CalculateMatchScore(
            CustomerMomentSO moment,
            string archetypeKey,
            string recipeTagsKey,
            string timeOfDayKey,
            string storyTagsKey)
        {
            int score = 0;

            // Match arquetipo (obligatorio para score > 0 base)
            if (moment.archetype.ToString() == archetypeKey)
            {
                score += 100;
            }
            else if (moment.archetype != CustomerArchetype.Normal)
            {
                // Solo momentos genéricos (Normal) aplican a otros arquetipos como fallback
                return -1;
            }

            // Match recipe tags (bonus)
            if (moment.recipeTags != null && moment.recipeTags.Length > 0 && !string.IsNullOrWhiteSpace(recipeTagsKey))
            {
                foreach (var tag in moment.recipeTags)
                {
                    if (recipeTagsKey.Contains(tag, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 50;
                        break;
                    }
                }
            }

            // Match time of day (bonus)
            if (moment.timeOfDayTags != null && moment.timeOfDayTags.Length > 0 && !string.IsNullOrWhiteSpace(timeOfDayKey))
            {
                foreach (var tag in moment.timeOfDayTags)
                {
                    if (string.Equals(tag, timeOfDayKey, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 30;
                        break;
                    }
                }
            }

            // Match story tags (bonus)
            if (moment.storyTags != null && moment.storyTags.Length > 0 && !string.IsNullOrWhiteSpace(storyTagsKey))
            {
                foreach (var tag in moment.storyTags)
                {
                    if (storyTagsKey.Contains(tag, StringComparison.OrdinalIgnoreCase))
                    {
                        score += 20;
                        break;
                    }
                }
            }

            // Bonus por prioridad explícita del momento
            score += moment.priority;

            return score;
        }

        private DialogueVariant SelectBestVariant(CustomerMomentSO moment, string customerSessionId, string momentId)
        {
            if (moment.dialogueVariants == null || moment.dialogueVariants.Length == 0)
                return default;

            string antiRepeatKey = $"{customerSessionId}:{momentId}";
            string lastUsedId = _lastUsedVariant.TryGetValue(antiRepeatKey, out var id) ? id : null;

            // Filtrar variantes válidas y no usadas recientemente
            var validVariants = new List<DialogueVariant>();
            foreach (var variant in moment.dialogueVariants)
            {
                if (string.IsNullOrWhiteSpace(variant.text)) continue;
                if (!string.IsNullOrWhiteSpace(lastUsedId) && variant.variantId == lastUsedId) continue;
                validVariants.Add(variant);
            }

            // Si todas fueron usadas recientemente, resetear y permitir todas
            if (validVariants.Count == 0)
            {
                validVariants.AddRange(moment.dialogueVariants.Where(v => !string.IsNullOrWhiteSpace(v.text)));
            }

            if (validVariants.Count == 0) return default;

            // Selección ponderada por weight
            float totalWeight = 0f;
            foreach (var v in validVariants) totalWeight += Mathf.Max(0.01f, v.weight);

            float roll = UnityEngine.Random.value * totalWeight;
            float accum = 0f;
            foreach (var v in validVariants)
            {
                accum += Mathf.Max(0.01f, v.weight);
                if (roll <= accum) return v;
            }

            return validVariants[validVariants.Count - 1];
        }

        private void MarkVariantUsed(string customerSessionId, string momentId, string variantId)
        {
            if (string.IsNullOrWhiteSpace(variantId)) return;
            string key = $"{customerSessionId}:{momentId}";
            _lastUsedVariant[key] = variantId;
        }

        /// <summary>
        /// Limpia el tracking anti-repeat para una sesión de cliente (al terminar la visita).
        /// </summary>
        public void ClearCustomerSession(string customerSessionId)
        {
            var keysToRemove = _lastUsedVariant.Keys.Where(k => k.StartsWith(customerSessionId + ":")).ToList();
            foreach (var key in keysToRemove)
            {
                _lastUsedVariant.Remove(key);
            }
        }

        /// <summary>
        /// Recarga el catálogo desde Resources (útil para hot-reload en editor).
        /// </summary>
        public void ReloadCatalog()
        {
            LoadCatalog();
            BuildIndex();
        }

        /// <summary>
        /// Obtiene todos los momentIds definidos en el catálogo.
        /// </summary>
        public string[] GetAvailableMomentIds()
        {
            return _momentsById.Keys.ToArray();
        }

        /// <summary>
        /// Verifica si existe al menos un momento válido para el momentId dado.
        /// </summary>
        public bool HasMoment(string momentId)
        {
            return _momentsById.TryGetValue(momentId, out var list) && list.Count > 0;
        }
    }
}
