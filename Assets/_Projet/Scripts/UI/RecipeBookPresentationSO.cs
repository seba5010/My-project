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
    }
}
