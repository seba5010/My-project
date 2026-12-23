using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    /// <summary>Fragmentos narrativos vinculados con la política de desbloqueo de RecipeSO.</summary>
    public sealed class RecipeDiscoveryService : MonoBehaviour
    {
        public static RecipeDiscoveryService Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null || UnityEngine.Object.FindAnyObjectByType<RecipeDiscoveryService>() != null) return;
            new GameObject("RecipeDiscoveryService").AddComponent<RecipeDiscoveryService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnEnable() { GameEvents.OnLevelUp += CheckPendingUnlocks; }
        private void OnDisable() { GameEvents.OnLevelUp -= CheckPendingUnlocks; }
        private IEnumerator Start()
        {
            // Esperar a que RecipeManager haya cargado su catálogo y sus desbloqueos guardados.
            while (RecipeManager.Instance == null || !RecipeManager.Instance.IsInitialized)
                yield return null;
            CheckPendingUnlocks(0);
        }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public bool CollectFragment(string recipeID, string fragmentID)
        {
            if (string.IsNullOrEmpty(recipeID) || string.IsNullOrEmpty(fragmentID)) return false;
            var manager = RecipeManager.Instance;
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var recipe = (manager != null ? manager.GetRecipeByID(recipeID) : null);
            if (recipe == null || save == null ||
                (recipe.discoveryMode != RecipeDiscoveryMode.Fragmentos && recipe.discoveryMode != RecipeDiscoveryMode.ExperimentoOFragmentos))
                return false;

            if (save.discoveredRecipeFragments == null) save.discoveredRecipeFragments = new List<RecipeFragmentSaveEntry>();
            var record = save.discoveredRecipeFragments.Find(e => e != null && e.recipeID == recipeID);
            if (record == null)
            {
                record = new RecipeFragmentSaveEntry { recipeID = recipeID };
                save.discoveredRecipeFragments.Add(record);
            }
            if (record.collectedFragmentIDs == null) record.collectedFragmentIDs = new List<string>();
            if (record.collectedFragmentIDs.Contains(fragmentID)) return false;
            record.collectedFragmentIDs.Add(fragmentID);
            SaveManager.Instance.MarkDirty();
            TryUnlock(recipe, record);
            Debug.Log("[RecipeDiscovery] Hoja encontrada: " + recipeID + " / " + fragmentID);
            return true;
        }

        private void CheckPendingUnlocks(int _)
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var manager = RecipeManager.Instance;
            if (save?.discoveredRecipeFragments == null || manager == null) return;
            foreach (var record in save.discoveredRecipeFragments)
            {
                if (record == null) continue;
                var recipe = manager.GetRecipeByID(record.recipeID);
                if (recipe != null) TryUnlock(recipe, record);
            }
        }

        private static void TryUnlock(RecipeSO recipe, RecipeFragmentSaveEntry record)
        {
            if (recipe.discoveryMode != RecipeDiscoveryMode.Fragmentos && recipe.discoveryMode != RecipeDiscoveryMode.ExperimentoOFragmentos) return;
            if (record.collectedFragmentIDs == null || record.collectedFragmentIDs.Count < Mathf.Max(1, recipe.requiredDiscoveryFragments)) return;
            var manager = RecipeManager.Instance;
            if (manager != null && manager.CanUnlockRecipe(recipe, out _)) manager.UnlockRecipe(recipe.recipeID);
        }
    }
}
