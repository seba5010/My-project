using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.StoryEpisodes
{
    /// <summary>
    /// Estado de un episodio narrativo para persistencia en SaveData.
    /// </summary>
    [Serializable]
    public class StoryEpisodeState
    {
        public string story_id;                    // Clave primaria: "vdc_story_001"
        public int version = 1;                    // Versión del esquema del episodio (migración)
        public EpisodeStatus status = EpisodeStatus.NotStarted; // NotStarted | Active | Completed | Failed
        public string current_order_id;            // ID de comanda vinculada (si está activa)
        public bool rewardClaimed = false;         // ¿Recompensa narrativa ya entregada?
        public long startedTimestampSeconds = 0;   // Cuándo se activó
        public long completedTimestampSeconds = 0; // Cuándo se completó
        public int currentDialogueIndex = 0;       // Índice de diálogo mostrado (anti-repeat)
        public List<string> flagKeys = new List<string>();    // Claves de flags narrativas
        public List<string> flagValues = new List<string>();  // Valores de flags narrativas (serializados como JSON string)

        /// <summary>
        /// Obtiene un flag narrativo por clave.
        /// </summary>
        public bool GetFlag(string key)
        {
            int idx = flagKeys.IndexOf(key);
            if (idx >= 0 && idx < flagValues.Count)
            {
                return bool.TryParse(flagValues[idx], out bool result) && result;
            }
            return false;
        }

        /// <summary>
        /// Establece un flag narrativo.
        /// </summary>
        public void SetFlag(string key, bool value)
        {
            int idx = flagKeys.IndexOf(key);
            if (idx >= 0)
            {
                flagValues[idx] = value.ToString();
            }
            else
            {
                flagKeys.Add(key);
                flagValues.Add(value.ToString());
            }
        }

        /// <summary>
        /// Convierte flags a diccionario para uso en runtime.
        /// </summary>
        public Dictionary<string, object> ToFlagsDictionary()
        {
            var dict = new Dictionary<string, object>();
            for (int i = 0; i < flagKeys.Count && i < flagValues.Count; i++)
            {
                if (bool.TryParse(flagValues[i], out bool b))
                    dict[flagKeys[i]] = b;
                else
                    dict[flagKeys[i]] = flagValues[i];
            }
            return dict;
        }

        /// <summary>
        /// Carga flags desde diccionario runtime.
        /// </summary>
        public void FromFlagsDictionary(Dictionary<string, object> dict)
        {
            flagKeys.Clear();
            flagValues.Clear();
            if (dict != null)
            {
                foreach (var kvp in dict)
                {
                    flagKeys.Add(kvp.Key);
                    flagValues.Add(kvp.Value?.ToString() ?? "false");
                }
            }
        }
    }

    /// <summary>
    /// Estados posibles de un episodio narrativo.
    /// </summary>
    public enum EpisodeStatus
    {
        NotStarted,
        Active,
        Completed,
        Failed
    }

    /// <summary>
    /// Momentos de diálogo disponibles para un episodio.
    /// </summary>
    public enum DialogueMoment
    {
        Introduction,      // Al activar (dialogue_order)
        Preparation60,     // Umbral paciencia 60% (dialogue_complication)
        Preparation30,     // Umbral paciencia 30%
        Preparation10,     // Umbral paciencia 10%
        Success,           // Entrega exitosa (dialogue_success)
        Failure,           // Abandono/fallo (dialogue_failure)
        Recovery           // Reintento (recovery)
    }

    /// <summary>
    /// Referencia a una receta en el JSON de episodios.
    /// </summary>
    [Serializable]
    public class RecipeReference
    {
        public string recipe_id;                   // ID de RecipeSO (ej. "rec_ensalada_chilena")
        public string recipe_name;
        public int unlock_level;
        public string required_station;
        public int base_cook_seconds;
        public int sell_price_in_game;
        public string description_asset;
        public List<IngredientRef> ingredients_from_recipe_so;
        public string scriptable_object_path;
        public string dish_art_path;
        public string dish_art_reuse_status;
        public string art_category;
    }

    /// <summary>
    /// Referencia a un ingrediente en la receta.
    /// </summary>
    [Serializable]
    public class IngredientRef
    {
        public string id;
        public int quantity;
        public bool needs_guid_review;
    }

    /// <summary>
    /// Datos narrativos del episodio (diálogos, estructura).
    /// </summary>
    [Serializable]
    public class NarrativeData
    {
        public string participantes;               // Descripción de personajes (ficticios)
        public string time_frame;                  // Marco temporal ficticio
        public string presentation;                // Texto de presentación
        public string conflict;                    // Conflicto narrativo
        public string dialogue_order;              // Diálogo al hacer el pedido
        public string dialogue_complication;       // Diálogo durante complicación
        public string dialogue_success;            // Diálogo en éxito
        public string choice_a;                    // Opción A (ramificación futura)
        public string choice_b;                    // Opción B (ramificación futura)
        public string persistent_consequence;      // Consecuencia persistente (flag narrativa)
        public string dialogue_failure;            // Diálogo en fallo/abandono
        public string recovery;                    // Texto de recuperación para reintento
    }

    /// <summary>
    /// Datos de gameplay del episodio (objetivos, condiciones, recompensas).
    /// </summary>
    [Serializable]
    public class GameplayData
    {
        public string core_mechanic;
        public string special_objective;
        public List<string> goals;                 // Objetivos verificables
        public List<string> conditions;            // Condiciones de activación
        public List<string> failures;              // Modos de fallo
        public List<string> reward_plan;           // Plan de recompensas
        public string qa_key;                      // "STORY-001".."STORY-040"
        public string priority;                    // "P0" | "P1" | "P2"
        public List<string> design_deps;           // Dependencias de sistemas existentes
        public List<string> content_safety;        // Validaciones de seguridad
    }

    /// <summary>
    /// Definición completa de un episodio narrativo (cargada desde JSON).
    /// </summary>
    [Serializable]
    public class StoryEpisodeDefinition
    {
        public string story_id;                    // Identificador estable: "vdc_story_001".."vdc_story_040"
        public int chapter_index;                  // 1..40
        public string act;                         // "I".."VIII"
        public string act_title;                   // Título del acto
        public string title;                       // Título del episodio
        public string story_status;                // "PROPUESTA_NO_IMPLEMENTADA" | "IMPLEMENTADA" | "TESTEADA" | "APROBADA"

        public RecipeReference recipe;             // Receta real vinculada
        public NarrativeData narrative;            // Diálogos y estructura narrativa
        public GameplayData gameplay;              // Objetivos, condiciones, fallos, recompensas
        public string qa_key => gameplay?.qa_key;
        public string priority => gameplay?.priority;
        public List<string> design_deps => gameplay?.design_deps;
        public List<string> content_safety => gameplay?.content_safety;
    }

    /// <summary>
    /// Contenedor para el array de episodios en el JSON.
    /// </summary>
    [Serializable]
    public class StoryEpisodesContainer
    {
        public string project;
        public string repo_main_sha;
        public string source;
        public string status;
        public string updated;
        public string schema_version;
        public List<StoryEpisodeDefinition> stories;
    }
}
