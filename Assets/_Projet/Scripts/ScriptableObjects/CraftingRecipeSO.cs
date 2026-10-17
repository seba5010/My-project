using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum CraftingStationType
    {
        Molino = 0,             // Molienda de granos/trigo a harina
        MesaAmasado = 1,        // Amasado de pan, pizza, pastas
        Procesador = 2,         // Triturado de salsas, purés, dips
        PrensaLactea = 3,       // Maduración de quesos, mantequillas
        MarmitaDulce = 4,       // Mermeladas, jaleas, jarabes dulces
        FregaderoLavado = 5,    // Lavado e higienización de verduras de huerta
        CongeladorPreservacion = 6, // Existing values remain unchanged
        Batidora = 7,
        Juguera = 8,
        Tostadora = 9,
        Cafetera = 10,
        Hervidor = 11
    }

    public enum CraftOutputKind { Ingredient = 0, PreparedDish = 1 }

    [CreateAssetMenu(fileName = "NewCraftRecipe", menuName = "VillaDelChef/Crafting Recipe")]
    public class CraftingRecipeSO : ScriptableObject
    {
        [Header("Recipe Identity")]
        public string craftID;
        public string recipeName;
        [TextArea(2, 3)]
        public string description;
        public CraftingStationType requiredStation;
        public Sprite icon;
        [Tooltip("Oculta recetas migradas sin impedir recuperar trabajos de guardados antiguos.")]
        public bool availableInRecipeBook = true;

        [Header("Production Timing")]
        public float craftTimeSeconds = 8f;
        public bool canSpoilOnStation;
        public float collectionGraceSeconds;

        [Header("Ingredients Required")]
        public List<IngredientRequirement> requiredIngredients = new List<IngredientRequirement>();
        public List<string> requiredToolIDs = new List<string>();

        [Header("Result Output")]
        public CraftOutputKind outputKind = CraftOutputKind.Ingredient;
        public RecipeSO resultDish;
        public IngredientSO resultIngredient;
        public int resultAmount = 1;

        [Header("Progression Rewards")]
        public int experienceReward = 15;
        public int requiredPlayerLevel = 1;
    }
}

