using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-08 (GDD §45.2/§49.2): el panel de recetas reordena por franja con los favoritos
    /// fijados arriba, sin alterar la demanda real de los clientes.
    /// </summary>
    public class MenuFranjaEditModeTests
    {
        private readonly List<RecipeSO> created = new List<RecipeSO>();
        private string previousFavorites;

        private static readonly MealTimeInterval[] AllBands =
            (MealTimeInterval[])Enum.GetValues(typeof(MealTimeInterval));

        [SetUp]
        public void Setup()
        {
            previousFavorites = PlayerPrefs.HasKey(RecipeMenuOrdering.Key)
                ? PlayerPrefs.GetString(RecipeMenuOrdering.Key)
                : null;
            PlayerPrefs.DeleteKey(RecipeMenuOrdering.Key);
        }

        [TearDown]
        public void Cleanup()
        {
            PlayerPrefs.DeleteKey(RecipeMenuOrdering.Key);
            if (previousFavorites != null) PlayerPrefs.SetString(RecipeMenuOrdering.Key, previousFavorites);
            PlayerPrefs.Save();
            foreach (RecipeSO recipe in created)
                if (recipe != null) UnityEngine.Object.DestroyImmediate(recipe);
            created.Clear();
        }

        private RecipeSO Make(string id, RecipeCategory category)
        {
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = id;
            recipe.recipeName = id;
            recipe.category = category;
            created.Add(recipe);
            return recipe;
        }

        [Test]
        public void Favorites_StayPinnedOnTop_InEveryBand()
        {
            RecipeSO main = Make("rec_sopa", RecipeCategory.PlatoPrincipal);
            RecipeSO dessert = Make("rec_queque", RecipeCategory.Postre);
            RecipeSO drink = Make("rec_jugo", RecipeCategory.Bebida);
            var items = new List<RecipeSO> { main, dessert, drink };
            RecipeMenuOrdering.Toggle(dessert.recipeID);
            HashSet<string> favorites = RecipeMenuOrdering.LoadFavorites();

            foreach (MealTimeInterval interval in AllBands)
            {
                List<RecipeSO> ordered = RecipeMenuOrdering.Order(items, favorites, interval);
                Assert.AreEqual(dessert, ordered[0], "El favorito debe quedar fijo arriba en " + interval);
                Assert.AreEqual(3, ordered.Count, "Ninguna receta se pierde en " + interval);
            }
        }

        [Test]
        public void BandChange_ReordersNonFavorites()
        {
            RecipeSO pastel = Make("rec_pastel_de_choclo", RecipeCategory.PlatoPrincipal);
            RecipeSO queque = Make("rec_queque", RecipeCategory.Postre);
            RecipeSO te = Make("rec_te", RecipeCategory.PlatoPrincipal);
            RecipeSO jugo = Make("rec_jugo", RecipeCategory.Bebida);
            var items = new[] { pastel, queque, te, jugo };
            var none = new HashSet<string>();

            CollectionAssert.AreEqual(new[] { te, jugo, queque, pastel },
                RecipeMenuOrdering.Order(items, none, MealTimeInterval.Desayuno));
            CollectionAssert.AreEqual(new[] { pastel, te, jugo, queque },
                RecipeMenuOrdering.Order(items, none, MealTimeInterval.Almuerzo));
            CollectionAssert.AreEqual(new[] { te, queque, jugo, pastel },
                RecipeMenuOrdering.Order(items, none, MealTimeInterval.Once));
        }

        [Test]
        public void RecommendedRecipe_GetsBandBoost()
        {
            RecipeSO first = Make("rec_a", RecipeCategory.PlatoPrincipal);
            RecipeSO second = Make("rec_b", RecipeCategory.PlatoPrincipal);
            var none = new HashSet<string>();
            var recommended = new List<string> { second.recipeID };

            Assert.AreEqual(4f, RecipeManager.BandDemand(first, MealTimeInterval.Almuerzo, null), 0.001f);
            Assert.AreEqual(6f, RecipeManager.BandDemand(second, MealTimeInterval.Almuerzo, recommended), 0.001f);
            List<RecipeSO> ordered = RecipeMenuOrdering.Order(new[] { first, second }, none,
                MealTimeInterval.Almuerzo, recommended);
            Assert.AreEqual(second, ordered[0], "El recomendado por el reloj sube en el panel");
        }

        [Test]
        public void Favorites_DoNotChangeRealCustomerDemand()
        {
            var recipes = new[]
            {
                Make("rec_cazuela", RecipeCategory.PlatoPrincipal),
                Make("rec_te", RecipeCategory.PlatoPrincipal),
                Make("rec_queque", RecipeCategory.Postre)
            };
            var expected = new float[AllBands.Length, recipes.Length];
            for (int band = 0; band < AllBands.Length; band++)
                for (int i = 0; i < recipes.Length; i++)
                    expected[band, i] = RecipeManager.BandDemand(recipes[i], AllBands[band], null);

            foreach (RecipeSO recipe in recipes) RecipeMenuOrdering.Toggle(recipe.recipeID);
            HashSet<string> favorites = RecipeMenuOrdering.LoadFavorites();
            foreach (MealTimeInterval interval in AllBands)
                RecipeMenuOrdering.Order(recipes, favorites, interval);

            for (int band = 0; band < AllBands.Length; band++)
                for (int i = 0; i < recipes.Length; i++)
                    Assert.AreEqual(expected[band, i],
                        RecipeManager.BandDemand(recipes[i], AllBands[band], null), 0.0001f,
                        "Favoritear no altera la demanda real: " + recipes[i].recipeID + " en " + AllBands[band]);
            CollectionAssert.AreEqual(new[] { "rec_cazuela", "rec_te", "rec_queque" },
                new[] { recipes[0].recipeID, recipes[1].recipeID, recipes[2].recipeID },
                "El ordenamiento no muta el catálogo de entrada");
        }

        [Test]
        public void EqualDemand_KeepsCatalogOrder()
        {
            RecipeSO first = Make("rec_a", RecipeCategory.PlatoPrincipal);
            RecipeSO second = Make("rec_b", RecipeCategory.PlatoPrincipal);
            RecipeSO third = Make("rec_c", RecipeCategory.PlatoPrincipal);

            CollectionAssert.AreEqual(new[] { third, first, second },
                RecipeMenuOrdering.Order(new[] { third, first, second }, new HashSet<string>(),
                    MealTimeInterval.Almuerzo));
        }

        [Test]
        public void PinFavorites_KeepsCatalogOrderWithinGroups()
        {
            RecipeSO first = Make("rec_a", RecipeCategory.PlatoPrincipal);
            RecipeSO second = Make("rec_b", RecipeCategory.Postre);
            RecipeSO third = Make("rec_c", RecipeCategory.Bebida);
            RecipeSO fourth = Make("rec_d", RecipeCategory.Postre);
            var favorites = new HashSet<string> { second.recipeID, fourth.recipeID };

            CollectionAssert.AreEqual(new[] { second, fourth, first, third },
                RecipeMenuOrdering.PinFavorites(new[] { first, second, third, fourth }, favorites));
        }

        [Test]
        public void SelectionIndex_FollowsRecipe_WhenBandReorders()
        {
            RecipeSO pastel = Make("rec_pastel_de_choclo", RecipeCategory.PlatoPrincipal);
            RecipeSO te = Make("rec_te", RecipeCategory.PlatoPrincipal);
            RecipeSO queque = Make("rec_queque", RecipeCategory.Postre);
            var items = new[] { pastel, te, queque };
            var none = new HashSet<string>();

            List<RecipeSO> lunch = RecipeMenuOrdering.Order(items, none, MealTimeInterval.Almuerzo);
            int index = RecipeMenuOrdering.ResolveSelectionIndex(lunch, te, 0);
            Assert.AreEqual(1, index);

            List<RecipeSO> once = RecipeMenuOrdering.Order(items, none, MealTimeInterval.Once);
            index = RecipeMenuOrdering.ResolveSelectionIndex(once, lunch[index], index);
            Assert.AreEqual(0, index);
            Assert.AreEqual(te, once[index], "La selección sigue a la receta al reordenar la franja");
        }

        [Test]
        public void SelectionIndex_Clamps_WhenRecipeIsGone()
        {
            RecipeSO first = Make("rec_a", RecipeCategory.PlatoPrincipal);
            RecipeSO second = Make("rec_b", RecipeCategory.PlatoPrincipal);
            RecipeSO gone = Make("rec_gone", RecipeCategory.Postre);

            Assert.AreEqual(1, RecipeMenuOrdering.ResolveSelectionIndex(new[] { first, second }, gone, 9));
            Assert.AreEqual(0, RecipeMenuOrdering.ResolveSelectionIndex(new[] { first, second }, null, -3));
            Assert.AreEqual(-1, RecipeMenuOrdering.ResolveSelectionIndex(new RecipeSO[0], gone, 0));
        }

        [Test]
        public void TeToken_MatchesOnlyWholeIDToken()
        {
            RecipeSO te = Make("rec_te", RecipeCategory.PlatoPrincipal);
            RecipeSO pastel = Make("rec_pastel_de_choclo", RecipeCategory.PlatoPrincipal);
            RecipeSO lentejas = Make("rec_lentejas_con_longaniza", RecipeCategory.PlatoPrincipal);
            RecipeSO mote = Make("rec_mote_huesillos", RecipeCategory.PlatoPrincipal);
            RecipeSO steak = Make("rec_steak", RecipeCategory.PlatoPrincipal);

            Assert.AreEqual(4f, RecipeManager.BandDemand(te, MealTimeInterval.Desayuno, null), 0.001f,
                "rec_te sí es desayuno");
            foreach (RecipeSO recipe in new[] { pastel, lentejas, mote, steak })
                Assert.AreEqual(0.3f, RecipeManager.BandDemand(recipe, MealTimeInterval.Desayuno, null), 0.001f,
                    "La subcadena 'te' no debe marcar desayuno: " + recipe.recipeID);

            Assert.AreEqual(3.5f, RecipeManager.BandDemand(te, MealTimeInterval.Once, null), 0.001f);
            foreach (RecipeSO recipe in new[] { pastel, lentejas, steak })
                Assert.AreEqual(0.35f, RecipeManager.BandDemand(recipe, MealTimeInterval.Once, null), 0.001f,
                    "La subcadena 'te' no debe marcar once: " + recipe.recipeID);
            Assert.AreEqual(3.5f, RecipeManager.BandDemand(mote, MealTimeInterval.Once, null), 0.001f,
                "mote con huesillo sí es once por su propio nombre");
        }

        [Test]
        public void EveryRecommendedRecipeID_ResolvesInResources()
        {
            foreach (MealTimeInterval interval in AllBands)
            {
                List<string> ids = WorldClockManager.GetRecommendedRecipes(interval);
                Assert.IsNotEmpty(ids, "Cada franja debe recomendar al menos una receta: " + interval);
                foreach (string id in ids)
                    Assert.IsNotNull(Resources.Load<RecipeSO>("Recipes/" + id),
                        interval + ": el recomendado '" + id + "' no existe en Resources/Recipes");
            }
        }
    }
}
