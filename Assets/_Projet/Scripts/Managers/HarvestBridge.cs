using System;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public sealed class HarvestBridge
    {
        private readonly Dictionary<string, int> lastHintDay = new Dictionary<string, int>();

        public bool TryNotify(CropSO crop, int day, IEnumerable<RecipeSO> recipes,
            Func<string, bool> unlocked, Func<string, bool> notify)
        {
            if (crop == null || string.IsNullOrEmpty(crop.cropID) || crop.harvestIngredient == null ||
                recipes == null || (lastHintDay.TryGetValue(crop.cropID, out int last) && last == day))
                return false;

            var ingredient = crop.harvestIngredient;
            if (string.IsNullOrEmpty(ingredient.ingredientID)) return false;
            foreach (var recipe in recipes)
            {
                if (recipe == null || RecipeManager.IsHiddenInV1(recipe) || recipe.requiredIngredients == null ||
                    string.IsNullOrWhiteSpace(recipe.recipeName) || !unlocked(recipe.recipeID)) continue;
                if (!recipe.requiredIngredients.Exists(req => req?.ingredient != null &&
                    req.ingredient.ingredientID == ingredient.ingredientID)) continue;

                var name = string.IsNullOrWhiteSpace(ingredient.ingredientName) ? crop.cropName : ingredient.ingredientName;
                if (!notify($"Cosechaste {name}: sirve para {recipe.recipeName}")) return false;
                lastHintDay[crop.cropID] = day;
                return true;
            }
            return false;
        }
    }
}
