using System;
using System.Collections.Generic;

namespace VillaDelChef.Save
{
    [Serializable]
    public sealed class RecipeExperimentSaveEntry
    {
        public const int MaxTriedCombinations = 40;

        public string recipeID;
        public int attempts;
        public int firstFailureXPGranted;
        public int lastOutcome;

        public List<string> confirmedIngredients = new List<string>();
        public List<string> discardedIngredients = new List<string>();
        public List<int> discardedTechniques = new List<int>();
        public List<string> triedCombinations = new List<string>();

        /// <summary>
        /// Garantiza listas no nulas al deserializar partidas viejas con JsonUtility.
        /// </summary>
        public void EnsureLists()
        {
            if (confirmedIngredients == null) confirmedIngredients = new List<string>();
            if (discardedIngredients == null) discardedIngredients = new List<string>();
            if (discardedTechniques == null) discardedTechniques = new List<int>();
            if (triedCombinations == null) triedCombinations = new List<string>();
        }

        public void AddConfirmedIngredient(string ingredientID)
        {
            if (string.IsNullOrEmpty(ingredientID)) return;
            EnsureLists();
            if (!confirmedIngredients.Contains(ingredientID))
                confirmedIngredients.Add(ingredientID);
            discardedIngredients.Remove(ingredientID);
        }

        public void AddDiscardedIngredient(string ingredientID)
        {
            if (string.IsNullOrEmpty(ingredientID)) return;
            EnsureLists();
            if (confirmedIngredients.Contains(ingredientID)) return;
            if (!discardedIngredients.Contains(ingredientID))
                discardedIngredients.Add(ingredientID);
        }

        public void AddDiscardedTechnique(int technique)
        {
            EnsureLists();
            if (!discardedTechniques.Contains(technique))
                discardedTechniques.Add(technique);
        }

        public bool HasTriedCombination(string signature)
        {
            if (string.IsNullOrEmpty(signature) || triedCombinations == null) return false;
            return triedCombinations.Contains(signature);
        }

        public void AddTriedCombination(string signature)
        {
            if (string.IsNullOrEmpty(signature)) return;
            EnsureLists();
            if (triedCombinations.Contains(signature)) return;
            while (triedCombinations.Count >= MaxTriedCombinations)
                triedCombinations.RemoveAt(0);
            triedCombinations.Add(signature);
        }
    }

    [Serializable]
    public sealed class RecipeFragmentSaveEntry
    {
        public string recipeID;
        public List<string> collectedFragmentIDs = new List<string>();
    }

    // Listas en vez de Dictionary: Unity JsonUtility sí serializa estas estructuras.
    public partial class SaveData
    {
        public List<RecipeExperimentSaveEntry> experimentRecords = new List<RecipeExperimentSaveEntry>();
        public List<RecipeFragmentSaveEntry> discoveredRecipeFragments = new List<RecipeFragmentSaveEntry>();
    }
}
