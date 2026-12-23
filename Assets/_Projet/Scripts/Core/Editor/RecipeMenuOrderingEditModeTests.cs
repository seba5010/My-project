using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class RecipeMenuOrderingEditModeTests
    {
        private string previous;

        [SetUp]
        public void Setup()
        {
            previous = PlayerPrefs.HasKey(RecipeMenuOrdering.Key) ? PlayerPrefs.GetString(RecipeMenuOrdering.Key) : null;
            PlayerPrefs.DeleteKey(RecipeMenuOrdering.Key);
        }

        [TearDown]
        public void Cleanup()
        {
            PlayerPrefs.DeleteKey(RecipeMenuOrdering.Key);
            if (previous != null) PlayerPrefs.SetString(RecipeMenuOrdering.Key, previous);
            PlayerPrefs.Save();
        }

        [Test]
        public void TogglePersistsAndRemoves()
        {
            RecipeMenuOrdering.Toggle("a");
            Assert.AreEqual("a", PlayerPrefs.GetString(RecipeMenuOrdering.Key));
            RecipeMenuOrdering.Toggle("a");
            Assert.IsEmpty(RecipeMenuOrdering.LoadFavorites());
        }

        [Test]
        public void FavoriteThenBandThenStableCatalogOrder()
        {
            var items = new RecipeSO[4];
            try
            {
                for (int i = 0; i < items.Length; i++)
                {
                    items[i] = ScriptableObject.CreateInstance<RecipeSO>();
                    items[i].recipeID = "r" + i;
                    items[i].category = i == 2 ? RecipeCategory.PlatoPrincipal : RecipeCategory.Postre;
                }
                RecipeMenuOrdering.Toggle("r3");
                var favorites = RecipeMenuOrdering.LoadFavorites();
                CollectionAssert.AreEqual(new[] {items[3], items[2], items[0], items[1]},
                    RecipeMenuOrdering.Order(items, favorites, MealTimeInterval.Almuerzo).ToArray());
                CollectionAssert.AreEqual(new[] {items[3], items[0], items[1], items[2]},
                    RecipeMenuOrdering.Order(items, favorites, MealTimeInterval.Once).ToArray());
            }
            finally
            {
                foreach (var item in items) Object.DestroyImmediate(item);
            }
        }
    }
}
