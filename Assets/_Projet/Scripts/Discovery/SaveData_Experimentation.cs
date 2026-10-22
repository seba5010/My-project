using System;
using System.Collections.Generic;

namespace VillaDelChef.Save
{
    [Serializable]
    public sealed class RecipeExperimentSaveEntry
    {
        public string recipeID;
        public int attempts;
        public int firstFailureXPGranted;
        public int lastOutcome;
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
