using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public static class RecipeMenuOrdering
    {
        public const string Key = "VDC_FavoriteRecipes";

        public static HashSet<string> LoadFavorites() =>
            new HashSet<string>(PlayerPrefs.GetString(Key, "").Split(',')
                .Where(id => !string.IsNullOrEmpty(id)));

        public static void Toggle(string id)
        {
            if (string.IsNullOrEmpty(id) || id.Contains(",")) return;
            var ids = LoadFavorites();
            if (!ids.Add(id)) ids.Remove(id);
            PlayerPrefs.SetString(Key, string.Join(",", ids));
            PlayerPrefs.Save();
        }

        // The caller supplies the station's visible recipes in catalog order.
        public static List<RecipeSO> Order(IEnumerable<RecipeSO> source, ISet<string> favorites,
            MealTimeInterval interval, ICollection<string> recommended = null) =>
            source.OrderByDescending(r => favorites.Contains(r.recipeID))
                .ThenByDescending(r => RecipeManager.BandDemand(r, interval, recommended))
                .ToList();
    }
}
