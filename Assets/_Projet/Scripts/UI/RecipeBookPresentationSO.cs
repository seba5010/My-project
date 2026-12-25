using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    // La categoría editorial es una vista: NO modifica RecipeSO.category ni el guardado.
    public enum RecipeBookShelf { Otras = 0, Tradicionales = 1, Mar = 2, Postres = 3, Internacionales = 4 }

    [CreateAssetMenu(fileName = "RecipeBookPresentation", menuName = "VillaDelChef/Recetario/Presentacion")]
    public sealed class RecipeBookPresentationSO : ScriptableObject
    {
        [Tooltip("ID exacto de RecipeSO. No reemplaza recetas ni ingredientes.")]
        public string recipeID;
        public RecipeBookShelf shelf = RecipeBookShelf.Otras;
        [TextArea(2, 5)] public List<string> preparationSteps = new List<string>();
        [TextArea(2, 4)] public string contextualHint = "";

        private static readonly HashSet<string> Foreign = new HashSet<string>
            { "rec_pizza", "rec_ramen", "rec_sushi", "rec_tacos", "rec_burger", "rec_hotdog" };
        private static readonly HashSet<string> Sweets = new HashSet<string>
            { "rec_waffle", "rec_strawberry_cake", "rec_lemon_pie", "rec_apple_pie" };
        private static readonly HashSet<string> Simple = new HashSet<string>
            { "rec_fries", "rec_steak", "rec_pollo_frito", "rec_tostadas" };
        private static readonly string[] Seafood =
            { "salmon", "congrio", "jaiba", "marisco", "camaron", "machas", "pescado" };

        /// <summary>Sección de una receta que no tiene ficha propia en el recetario.</summary>
        public static RecipeBookShelf DefaultShelf(RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID) || !recipe.recipeID.StartsWith("rec_")) return RecipeBookShelf.Otras;
            if (recipe.category == RecipeCategory.Postre || recipe.category == RecipeCategory.Bebida || Sweets.Contains(recipe.recipeID))
                return RecipeBookShelf.Postres;
            if (Foreign.Contains(recipe.recipeID)) return RecipeBookShelf.Internacionales;
            if (Simple.Contains(recipe.recipeID)) return RecipeBookShelf.Otras;
            if (recipe.requiredIngredients != null)
                foreach (var need in recipe.requiredIngredients)
                    foreach (string sea in Seafood)
                        if (need?.ingredient != null && need.ingredient.ingredientID != null && need.ingredient.ingredientID.Contains(sea))
                            return RecipeBookShelf.Mar;
            return RecipeBookShelf.Tradicionales;
        }
    }
}
