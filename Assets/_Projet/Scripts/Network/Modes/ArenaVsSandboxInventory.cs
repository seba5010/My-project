using System.Collections.Generic;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Inventario normalizado e idéntico para ambos contendientes de la Arena VS.
    /// Todas las IDs coinciden con los assets verificados en Resources/Ingredients y Resources/Recipes.
    /// </summary>
    public static class ArenaVsSandboxInventory
    {
        public const int DefaultInitialQuantity = 50;

        public static readonly string[] NormalizedIngredientIDs =
        {
            // Ingredientes primarios y procesados verificados en Resources/Ingredients
            "ing_carne_vacuno",
            "ing_vacuno_cocido",
            "ing_tomate",
            "ing_tomate_picado",
            "ing_dough",
            "ing_flour_con_polvo",
            "ing_potato",
            "ing_papa_cocida",
            "ing_papa_frita",
            "ing_cebolla",
            "ing_bread",
            "ing_vienesa",
            "ing_vienesa_cocida",
            "ing_palta",
            "ing_palta_molida",
            "ing_mayonesa",
            "ing_choclo",
            "ing_choclo_cocido",
            "ing_zapallo",
            "ing_arroz",
            "ing_leche",
            "ing_ketchup"
        };

        public static readonly string[] SandboxRecipes =
        {
            "rec_completo_italiano",
            "rec_cazuela_vacuno",
            "rec_pan_amasado",
            "rec_fries"
        };

        public static Dictionary<string, int> CreateNormalizedStartingInventory()
        {
            var dict = new Dictionary<string, int>(NormalizedIngredientIDs.Length);
            foreach (string ingId in NormalizedIngredientIDs)
            {
                dict[ingId] = DefaultInitialQuantity;
            }
            return dict;
        }

        public static bool IsRecipeAllowedInArena(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;
            foreach (string r in SandboxRecipes)
            {
                if (r == recipeID) return true;
            }
            return false;
        }
    }
}
