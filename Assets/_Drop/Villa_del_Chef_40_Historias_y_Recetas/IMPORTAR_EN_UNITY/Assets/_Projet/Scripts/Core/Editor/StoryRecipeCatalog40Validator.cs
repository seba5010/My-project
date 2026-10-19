#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.EditorTools
{
    public static class StoryRecipeCatalog40Validator
    {
        [MenuItem("Tools/Villa del Chef/Validar 40 historias y recetas")]
        public static void Validate()
        {
            StoryRecipeCatalog40.ClearCacheForTests();
            if (!StoryRecipeCatalog40.TryLoad(out StoryRecipePack40 pack))
            {
                Debug.LogError("[VDC-40] Catálogo JSON ausente o corrupto.");
                return;
            }
            int errors = 0;
            int warnings = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (StoryRecipeEpisode40 episode in pack.stories)
            {
                if (!seen.Add(episode.recipe.recipe_id))
                {
                    Debug.LogError("[VDC-40] RecipeID repetido: " + episode.recipe.recipe_id);
                    errors++;
                }
                RecipeSO recipe = StoryRecipeCatalog40.ResolveRecipe(episode);
                if (recipe == null)
                {
                    Debug.LogError("[VDC-40] No existe RecipeSO: " + episode.recipe.recipe_id);
                    errors++;
                    continue;
                }
                if (recipe.outputIngredient != null)
                {
                    Debug.LogError("[VDC-40] No es plato final: " + episode.recipe.recipe_id);
                    errors++;
                }
                if (recipe.finishedDishSprite == null && recipe.icon == null)
                {
                    Debug.LogWarning("[VDC-40] Arte final/icono pendiente: " + episode.recipe.recipe_id);
                    warnings++;
                }
                if (recipe.unlockLevel != episode.recipe.unlock_level)
                {
                    Debug.LogWarning("[VDC-40] Nivel cambió en Git: " + episode.recipe.recipe_id);
                    warnings++;
                }
            }
            Debug.Log("[VDC-40] Validadas " + pack.stories.Length + " historias; " +
                      errors + " errores, " + warnings + " advertencias. " +
                      (errors == 0 ? "PASS estático" : "FAIL") + ". No equivale a Play Mode.");
        }
    }
}
#endif
