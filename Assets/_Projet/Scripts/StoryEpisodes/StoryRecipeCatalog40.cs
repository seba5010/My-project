using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.StoryEpisodes
{
    // Contrato exclusivamente de lectura. Ningún evento de gameplay ni recompensa se modifica.
    [Serializable]
    public sealed class StoryRecipePack40
    {
        public string project;
        public string repo_main_sha;
        public int schema_version;
        public StoryRecipeEpisode40[] stories;
    }

    [Serializable]
    public sealed class StoryRecipeEpisode40
    {
        public string story_id;
        public string title;
        public int chapter_index;
        public string act;
        public string act_title;
        public string story_status;
        public StoryRecipeInfo40 recipe;
        public StoryNarrativeInfo40 narrative;
        public StoryGameplayInfo40 gameplay;
    }

    [Serializable]
    public sealed class StoryRecipeInfo40
    {
        public string recipe_id;
        public string recipe_name;
        public int unlock_level;
        public string required_station;
        public float base_cook_seconds;
        public int sell_price_in_game;
        public string scriptable_object_path;
        public string dish_art_path;
        public StoryIngredientInfo40[] ingredients_from_recipe_so;
    }

    [Serializable]
    public sealed class StoryIngredientInfo40
    {
        public string id;
        public int quantity;
        public bool needs_guid_review;
    }

    [Serializable]
    public sealed class StoryNarrativeInfo40
    {
        public string participantes;
        public string time_frame;
        public string presentation;
        public string conflict;
        public string dialogue_order;
        public string dialogue_complication;
        public string dialogue_success;
        public string dialogue_failure;
        public string choice_a;
        public string choice_b;
        public string persistent_consequence;
        public string recovery;
    }

    [Serializable]
    public sealed class StoryGameplayInfo40
    {
        public string core_mechanic;
        public string special_objective;
        public string[] goals;
        public string[] conditions;
        public string[] failures;
        public string[] reward_plan;
        public string qa_key;
        public string priority;
    }

    /// <summary>
    /// Repositorio read-only de 40 historias y sus RecipeSO reales. No completa misiones,
    /// no duplica el sistema de pedidos y no toca el guardado de la partida.
    /// Futura integración sujeta a coordinación VDC-ORD/VDC-ATR.
    /// </summary>
    public static class StoryRecipeCatalog40
    {
        public const string ResourcePath = "Narrative/historias_40_datos";
        private static StoryRecipePack40 cache;
        private static Dictionary<string, StoryRecipeEpisode40> byId;
        private static Dictionary<string, StoryRecipeEpisode40> byRecipe;

        public static bool TryLoad(out StoryRecipePack40 pack)
        {
            if (cache == null)
            {
                TextAsset json = Resources.Load<TextAsset>(ResourcePath);
                if (json == null)
                {
                    Debug.LogWarning("[StoryRecipeCatalog40] Falta Resources/" + ResourcePath + ".json");
                    pack = null;
                    return false;
                }
                try { cache = JsonUtility.FromJson<StoryRecipePack40>(json.text); }
                catch (Exception error)
                {
                    Debug.LogError("[StoryRecipeCatalog40] JSON inválido: " + error.Message);
                    pack = null;
                    return false;
                }
                if (cache == null || cache.stories == null || cache.stories.Length != 40)
                {
                    Debug.LogError("[StoryRecipeCatalog40] Se esperaban 40 historias.");
                    cache = null;
                    pack = null;
                    return false;
                }
                byId = new Dictionary<string, StoryRecipeEpisode40>(StringComparer.Ordinal);
                byRecipe = new Dictionary<string, StoryRecipeEpisode40>(StringComparer.Ordinal);
                foreach (StoryRecipeEpisode40 story in cache.stories)
                {
                    if (story == null || string.IsNullOrEmpty(story.story_id) || story.recipe == null ||
                        string.IsNullOrEmpty(story.recipe.recipe_id) ||
                        byId.ContainsKey(story.story_id) || byRecipe.ContainsKey(story.recipe.recipe_id))
                    {
                        Debug.LogError("[StoryRecipeCatalog40] ID vacío/duplicado.");
                        cache = null;
                        byId = null;
                        byRecipe = null;
                        pack = null;
                        return false;
                    }
                    byId.Add(story.story_id, story);
                    byRecipe.Add(story.recipe.recipe_id, story);
                }
            }
            pack = cache;
            return true;
        }

        public static StoryRecipeEpisode40 FindByStoryId(string storyId)
        {
            if (string.IsNullOrEmpty(storyId) || !TryLoad(out _)) return null;
            return byId.TryGetValue(storyId, out StoryRecipeEpisode40 value) ? value : null;
        }

        public static StoryRecipeEpisode40 FindByRecipeId(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId) || !TryLoad(out _)) return null;
            return byRecipe.TryGetValue(recipeId, out StoryRecipeEpisode40 value) ? value : null;
        }

        public static RecipeSO ResolveRecipe(StoryRecipeEpisode40 story)
        {
            if (story == null || story.recipe == null || string.IsNullOrEmpty(story.recipe.recipe_id)) return null;
            if (RecipeManager.Instance != null)
            {
                RecipeSO existing = RecipeManager.Instance.GetRecipeByID(story.recipe.recipe_id);
                if (existing != null) return existing;
            }
            return Resources.Load<RecipeSO>("Recipes/" + story.recipe.recipe_id);
        }

        public static Sprite ResolveDishArt(StoryRecipeEpisode40 story)
        {
            RecipeSO recipe = ResolveRecipe(story);
            if (recipe == null) return null;
            return recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
        }

        public static bool CanOfferFromMenu(StoryRecipeEpisode40 story)
        {
            RecipeSO recipe = ResolveRecipe(story);
            return recipe != null && RecipeManager.Instance != null &&
                   RecipeManager.Instance.IsRecipeOrderable(recipe);
        }

        // Para pruebas después de reimportar assets; no llamar mientras se guarda una partida.
        public static void ClearCacheForTests()
        {
            cache = null;
            byId = null;
            byRecipe = null;
        }
    }
}
