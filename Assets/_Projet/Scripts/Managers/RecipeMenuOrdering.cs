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
        // Favoritos se pinchan arriba (orden de entrada) y el resto se ordena solo por demanda de banda.
        public static List<RecipeSO> Order(IEnumerable<RecipeSO> source, ISet<string> favorites,
            MealTimeInterval interval, ICollection<string> recommended = null)
        {
            var list = source == null
                ? new List<RecipeSO>()
                : source.Where(r => r != null).ToList();
            var favs = list.Where(r => favorites != null && favorites.Contains(r.recipeID)).ToList();
            var nonFavs = list.Where(r => favorites == null || !favorites.Contains(r.recipeID))
                .OrderByDescending(r => RecipeManager.BandDemand(r, interval, recommended))
                .ToList();
            favs.AddRange(nonFavs);
            return favs;
        }

        // Favoritos fijados arriba; dentro de cada grupo se conserva el orden de entrada.
        public static List<RecipeSO> PinFavorites(IEnumerable<RecipeSO> source, ISet<string> favorites) =>
            source == null
                ? new List<RecipeSO>()
                : source.Where(r => r != null)
                    .OrderByDescending(r => favorites != null && favorites.Contains(r.recipeID))
                    .ToList();

        // Índice de la receta conservada tras reordenar; si ya no está, acota el índice anterior.
        public static int ResolveSelectionIndex(IReadOnlyList<RecipeSO> ordered, RecipeSO selected, int fallbackIndex)
        {
            if (ordered == null || ordered.Count == 0) return -1;
            if (selected != null)
                for (int i = 0; i < ordered.Count; i++)
                    if (ordered[i] == selected) return i;
            return Mathf.Clamp(fallbackIndex, 0, ordered.Count - 1);
        }
    }
}
