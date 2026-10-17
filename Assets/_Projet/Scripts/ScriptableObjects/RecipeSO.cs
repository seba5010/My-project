using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    [Serializable]
    public class IngredientRequirement
    {
        public IngredientSO ingredient;
        public int amount = 1;
    }

    public enum RecipeCategory
    {
        PlatoPrincipal,
        Acompanamiento,
        Bebida,
        Postre
    }

    public enum RecipeRarity
    {
        Comun,
        Raro,
        Especial,
        Gourmet
    }

    [CreateAssetMenu(fileName = "NewRecipe", menuName = "VillaDelChef/Recipe")]
    public class RecipeSO : ScriptableObject
    {
        [Header("Recipe Information")]
        public string recipeID;
        public string recipeName;
        public Sprite icon;
        public Sprite cookingPhaseSprite;
        public Sprite finishedDishSprite;
        public RecipeCategory category = RecipeCategory.PlatoPrincipal;
        public RecipeRarity rarity = RecipeRarity.Comun;

        [Header("Cooking Requirements")]
        public StationType requiredStation = StationType.Cocina;
        public List<IngredientRequirement> requiredIngredients = new List<IngredientRequirement>();
        public List<string> requiredToolIDs = new List<string>();
        public float cookTimeSeconds = 15f;
        [Tooltip("Tiempo para retirar el plato. 0 = máximo entre 60 s y el doble de la cocción.")]
        public float collectionGraceSeconds = 0f;
        public bool canSpoilOnStation = true;

        [Header("Salida intermedia (vacío = plato para servir)")]
        public IngredientSO outputIngredient;
        public int outputAmount = 1;

        [Header("Rewards & Progression")]
        public int sellPrice = 50;
        public int experienceReward = 15;
        public int unlockLevel = 1;

        [Header("Mastery Prerequisites")]
        [Tooltip("ID de otra receta que debe dominarse previamente para desbloquear esta")]
        public string requiredMasteryRecipeID = "";
        [Tooltip("Cantidad de estrellas requeridas en la receta prerrequisito (1 a 5)")]
        [Range(0, 5)]
        public int requiredMasteryStars = 0;
        [Tooltip("Estrellas totales acumuladas de maestría en el restaurante requeridas")]
        public int requiredTotalMasteryStars = 0;

        [TextArea(2, 4)]
        public string description;
    }
}

