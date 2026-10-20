using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Cargador estático de definiciones de episodios narrativos desde JSON en Resources.
    /// Utiliza JsonUtility (ya probado en StoryRecipeCatalog40). Provee cache, validación de 40 entradas
    /// y acceso thread-safe a las definiciones parseadas.
    /// Incluye índices por recipe_id y act para consultas rápidas en runtime.
    /// </summary>
    public static class StoryEpisodeLoader
    {
        private const string JSON_RESOURCE_PATH = "Narrative/historias_40_datos";
        private const int EXPECTED_EPISODE_COUNT = 40;

        private static Dictionary<string, StoryEpisodeDefinition> _cachedDefinitions;
        private static Dictionary<string, List<StoryEpisodeDefinition>> _indexByRecipeId;
        private static Dictionary<string, List<StoryEpisodeDefinition>> _indexByAct;
        private static readonly object _lock = new object();

        /// <summary>
        /// Carga y parsea el JSON de episodios desde Resources.
        /// Retorna true si la carga fue exitosa y se obtuvieron las 40 entradas esperadas.
        /// </summary>
        public static bool LoadDefinitions(out Dictionary<string, StoryEpisodeDefinition> definitions, out string errorMessage)
        {
            lock (_lock)
            {
                definitions = null;
                errorMessage = null;

                if (_cachedDefinitions != null)
                {
                    definitions = _cachedDefinitions;
                    return true;
                }

                TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
                if (jsonAsset == null)
                {
                    errorMessage = $"[StoryEpisodeLoader] No se encontró JSON en Resources/{JSON_RESOURCE_PATH}";
                    Debug.LogError(errorMessage);
                    return false;
                }

                try
                {
                    var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
                    if (container?.stories == null)
                    {
                        errorMessage = "[StoryEpisodeLoader] JSON no contiene array 'stories' válido.";
                        Debug.LogError(errorMessage);
                        return false;
                    }

                    var dict = new Dictionary<string, StoryEpisodeDefinition>(container.stories.Count);
                    int duplicateCount = 0;
                    int nullIdCount = 0;

                    foreach (var episode in container.stories)
                    {
                        if (string.IsNullOrEmpty(episode.story_id))
                        {
                            nullIdCount++;
                            continue;
                        }

                        if (dict.ContainsKey(episode.story_id))
                        {
                            duplicateCount++;
                            Debug.LogWarning($"[StoryEpisodeLoader] story_id duplicado ignorado: {episode.story_id}");
                            continue;
                        }

                        dict[episode.story_id] = episode;
                    }

                    if (nullIdCount > 0)
                    {
                        Debug.LogWarning($"[StoryEpisodeLoader] {nullIdCount} episodios con story_id nulo/vacío fueron omitidos.");
                    }

                    if (dict.Count != EXPECTED_EPISODE_COUNT)
                    {
                        errorMessage = $"[StoryEpisodeLoader] Se esperaban {EXPECTED_EPISODE_COUNT} episodios, se cargaron {dict.Count}.";
                        Debug.LogWarning(errorMessage);
                        // No retornamos false aquí; permitimos continuar con lo que haya
                    }

                    _cachedDefinitions = dict;
                    BuildIndexes(dict);
                    definitions = dict;

                    Debug.Log($"[StoryEpisodeLoader] Cargadas {dict.Count} definiciones de episodios desde JSON (esperados: {EXPECTED_EPISODE_COUNT}).");
                    return dict.Count == EXPECTED_EPISODE_COUNT;
                }
                catch (Exception ex)
                {
                    errorMessage = $"[StoryEpisodeLoader] Error parseando JSON: {ex.Message}";
                    Debug.LogError(errorMessage);
                    return false;
                }
            }
        }

        /// <summary>
        /// Construye índices auxiliares para consultas rápidas.
        /// </summary>
        private static void BuildIndexes(Dictionary<string, StoryEpisodeDefinition> definitions)
        {
            _indexByRecipeId = new Dictionary<string, List<StoryEpisodeDefinition>>();
            _indexByAct = new Dictionary<string, List<StoryEpisodeDefinition>>();

            foreach (var def in definitions.Values)
            {
                // Índice por recipe_id
                if (def.recipe != null && !string.IsNullOrEmpty(def.recipe.recipe_id))
                {
                    if (!_indexByRecipeId.TryGetValue(def.recipe.recipe_id, out var list))
                    {
                        list = new List<StoryEpisodeDefinition>();
                        _indexByRecipeId[def.recipe.recipe_id] = list;
                    }
                    list.Add(def);
                }

                // Índice por act
                if (!string.IsNullOrEmpty(def.act))
                {
                    if (!_indexByAct.TryGetValue(def.act, out var actList))
                    {
                        actList = new List<StoryEpisodeDefinition>();
                        _indexByAct[def.act] = actList;
                    }
                    actList.Add(def);
                }
            }

            // Ordenar cada lista por prioridad (P0 > P1 > P2) y luego por chapter_index
            var priorityOrder = new Dictionary<string, int> { { "P0", 0 }, { "P1", 1 }, { "P2", 2 } };

            foreach (var list in _indexByRecipeId.Values)
            {
                list.Sort((a, b) =>
                {
                    int pa = priorityOrder.TryGetValue(a.priority, out var ia) ? ia : 99;
                    int pb = priorityOrder.TryGetValue(b.priority, out var ib) ? ib : 99;
                    if (pa != pb) return pa.CompareTo(pb);
                    return a.chapter_index.CompareTo(b.chapter_index);
                });
            }

            foreach (var list in _indexByAct.Values)
            {
                list.Sort((a, b) =>
                {
                    int pa = priorityOrder.TryGetValue(a.priority, out var ia) ? ia : 99;
                    int pb = priorityOrder.TryGetValue(b.priority, out var ib) ? ib : 99;
                    if (pa != pb) return pa.CompareTo(pb);
                    return a.chapter_index.CompareTo(b.chapter_index);
                });
            }
        }

        /// <summary>
        /// Obtiene las definiciones cacheadas. Si no se han cargado, intenta cargarlas.
        /// </summary>
        public static Dictionary<string, StoryEpisodeDefinition> GetDefinitions()
        {
            if (_cachedDefinitions != null)
                return _cachedDefinitions;

            if (LoadDefinitions(out var defs, out _))
                return defs;

            return new Dictionary<string, StoryEpisodeDefinition>();
        }

        /// <summary>
        /// Obtiene una definición por story_id. Retorna null si no existe o no se cargó.
        /// </summary>
        public static bool TryGetDefinition(string storyId, out StoryEpisodeDefinition definition)
        {
            var defs = GetDefinitions();
            return defs.TryGetValue(storyId, out definition);
        }

        /// <summary>
        /// Obtiene todos los episodios que referencian un recipe_id específico.
        /// La lista ya viene ordenada por prioridad (P0 > P1 > P2) y chapter_index.
        /// </summary>
        public static List<StoryEpisodeDefinition> GetEpisodesByRecipeId(string recipeId)
        {
            var defs = GetDefinitions();
            if (_indexByRecipeId != null && _indexByRecipeId.TryGetValue(recipeId, out var list))
                return list;

            // Fallback si no hay índice
            var result = new List<StoryEpisodeDefinition>();
            foreach (var def in defs.Values)
            {
                if (def.recipe != null && def.recipe.recipe_id == recipeId)
                    result.Add(def);
            }
            return result;
        }

        /// <summary>
        /// Obtiene todos los episodios de un acto específico (I..VIII).
        /// La lista ya viene ordenada por prioridad (P0 > P1 > P2) y chapter_index.
        /// </summary>
        public static List<StoryEpisodeDefinition> GetEpisodesByAct(string act)
        {
            var defs = GetDefinitions();
            if (_indexByAct != null && _indexByAct.TryGetValue(act, out var list))
                return list;

            // Fallback si no hay índice
            var result = new List<StoryEpisodeDefinition>();
            foreach (var def in defs.Values)
            {
                if (def.act == act)
                    result.Add(def);
            }
            return result;
        }

        /// <summary>
        /// Obtiene todos los actos disponibles (claves del índice).
        /// </summary>
        public static ICollection<string> GetAvailableActs()
        {
            var defs = GetDefinitions();
            if (_indexByAct != null)
                return new List<string>(_indexByAct.Keys);
            return new List<string>();
        }

        /// <summary>
        /// Valida que todas las 40 entradas existan y tengan recipe_id válido.
        /// </summary>
        public static ValidationResult ValidateAllDefinitions()
        {
            var result = new ValidationResult();
            var defs = GetDefinitions();

            result.TotalEntries = defs.Count;
            result.ExpectedCount = EXPECTED_EPISODE_COUNT;

            if (defs.Count != EXPECTED_EPISODE_COUNT)
            {
                result.AddError($"Conteo de episodios: {defs.Count}/{EXPECTED_EPISODE_COUNT}");
            }

            var seenIds = new HashSet<string>();
            var seenQaKeys = new HashSet<string>();

            foreach (var kvp in defs)
            {
                var def = kvp.Value;

                // Validar story_id único y formato
                if (string.IsNullOrEmpty(def.story_id))
                {
                    result.AddError("Episodio con story_id nulo/vacío");
                    continue;
                }

                if (!seenIds.Add(def.story_id))
                {
                    result.AddError($"story_id duplicado: {def.story_id}");
                }

                if (!def.story_id.StartsWith("vdc_story_"))
                {
                    result.AddWarning($"story_id no sigue patrón 'vdc_story_###': {def.story_id}");
                }

                // Validar qa_key único
                if (!string.IsNullOrEmpty(def.qa_key))
                {
                    if (!seenQaKeys.Add(def.qa_key))
                    {
                        result.AddError($"qa_key duplicado: {def.qa_key}");
                    }
                }
                else
                {
                    result.AddWarning($"Episodio {def.story_id} sin qa_key");
                }

                // Validar recipe reference
                if (def.recipe == null || string.IsNullOrEmpty(def.recipe.recipe_id))
                {
                    result.AddError($"Episodio {def.story_id} sin recipe_id válido");
                }
                else
                {
                    result.RecipesReferenced.Add(def.recipe.recipe_id);
                }

                // Validar chapter_index en rango
                if (def.chapter_index < 1 || def.chapter_index > 40)
                {
                    result.AddWarning($"Episodio {def.story_id} chapter_index fuera de rango: {def.chapter_index}");
                }

                // Validar act
                if (string.IsNullOrEmpty(def.act))
                {
                    result.AddWarning($"Episodio {def.story_id} sin act");
                }

                // Validar narrative data
                if (def.narrative == null)
                {
                    result.AddWarning($"Episodio {def.story_id} sin NarrativeData");
                }
                else
                {
                    if (string.IsNullOrEmpty(def.narrative.dialogue_order))
                        result.AddWarning($"Episodio {def.story_id} sin dialogue_order");
                    if (string.IsNullOrEmpty(def.narrative.dialogue_success))
                        result.AddWarning($"Episodio {def.story_id} sin dialogue_success");
                    if (string.IsNullOrEmpty(def.narrative.dialogue_failure))
                        result.AddWarning($"Episodio {def.story_id} sin dialogue_failure");
                }
            }

            result.IsValid = result.Errors.Count == 0;
            return result;
        }

        /// <summary>
        /// Fuerza recarga limpiando cache (útil para tests o recarga en editor).
        /// </summary>
        public static void ClearCache()
        {
            lock (_lock)
            {
                _cachedDefinitions = null;
                _indexByRecipeId = null;
                _indexByAct = null;
            }
        }

        /// <summary>
        /// Resultado de validación de definiciones.
        /// </summary>
        public class ValidationResult
        {
            public int TotalEntries = 0;
            public int ExpectedCount = 40;
            public bool IsValid = false;
            public List<string> Errors = new List<string>();
            public List<string> Warnings = new List<string>();
            public HashSet<string> RecipesReferenced = new HashSet<string>();

            public void AddError(string msg) => Errors.Add(msg);
            public void AddWarning(string msg) => Warnings.Add(msg);

            public override string ToString()
            {
                return $"ValidationResult: Valid={IsValid}, Entries={TotalEntries}/{ExpectedCount}, Errors={Errors.Count}, Warnings={Warnings.Count}, UniqueRecipes={RecipesReferenced.Count}";
            }
        }
    }
}