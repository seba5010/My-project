using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Experimentación culinaria: ingredientes reales + nivel + técnica + descubrimiento.
    /// Solo recetas explicitamente marcadas como experimentales; no toca recetas normales.
    /// </summary>
    public sealed class RecipeExperimentService : MonoBehaviour
    {
        public static RecipeExperimentService Instance { get; private set; }
        public static event Action<ExperimentEvaluation> OnExperimentResolved;
        private bool processing;
        private float nextAllowedAttemptTime;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null) return;
            var existing = UnityEngine.Object.FindAnyObjectByType<RecipeExperimentService>();
            if (existing != null) return;
            var go = new GameObject("RecipeExperimentService");
            go.AddComponent<RecipeExperimentService>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        public ExperimentEvaluation TryExperiment(IList<IngredientRequirement> selection, CookingMethod technique)
        {
            if (processing || Time.unscaledTime < nextAllowedAttemptTime)
                return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente, null, "Ya se está procesando otro experimento.");
            processing = true;
            try
            {
                var inv = InventoryManager.Instance;
                var recipes = RecipeManager.Instance;
                var save = SaveManager.Instance?.CurrentSave;
                if (inv == null || recipes == null || !recipes.IsInitialized || save == null)
                    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente, null, "La cocina o la partida aún no están listas.");
                var offered = selection == null ? null : new List<IngredientRequirement>(selection);
                if (offered == null || offered.Count == 0)
                    return new ExperimentEvaluation(ExperimentOutcome.SinIngredientes);
                // No gastar ningún insumo si la selección es inválida o insuficiente.
                if (!inv.HasIngredients(offered))
                    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente);

                int level = ProgressionManager.Instance?.CurrentLevel ?? save.level;
                var evaluated = RecipeExperimentEvaluator.Evaluate(offered, recipes.allRecipes, level, technique,
                    recipe => recipes.IsRecipeUnlocked(recipe.recipeID),
                    recipe => recipes.CanUnlockRecipe(recipe, out _));
                if (evaluated.outcome == ExperimentOutcome.SinIngredientes) return evaluated;
                if (!inv.ConsumeIngredients(offered))
                    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente);
                evaluated.consumed = true;
                nextAllowedAttemptTime = Time.unscaledTime + 0.5f;

                if (evaluated.recipe != null)
                {
                    if (save.experimentRecords == null)
                        save.experimentRecords = new List<RecipeExperimentSaveEntry>();
                    var record = save.experimentRecords.Find(x => x != null && x.recipeID == evaluated.recipe.recipeID);
                    if (record == null)
                    {
                        record = new RecipeExperimentSaveEntry { recipeID = evaluated.recipe.recipeID };
                        save.experimentRecords.Add(record);
                    }
                    record.attempts++;
                    record.lastOutcome = (int)evaluated.outcome;
                    if (evaluated.outcome == ExperimentOutcome.Descubierta)
                    {
                        recipes.UnlockRecipe(evaluated.recipe.recipeID);
                        // Nunca otorgar maestría de servicio simplemente por descubrir una receta.
                    }
                    else if (evaluated.outcome != ExperimentOutcome.YaConocida && record.firstFailureXPGranted == 0)
                    {
                        record.firstFailureXPGranted = 1;
                        ProgressionManager.Instance?.AddExperience(2);
                        evaluated.gainedXP = true;
                    }
                }

                // Las recetas fallidas no pueden terminar en un plato vendible al cliente.
                // Materiales reutilizables de fallo se crean desde el menú Editor del lote.
                string failureID = FailureIngredientFor(evaluated.outcome);
                if (!string.IsNullOrEmpty(failureID) &&
                    Resources.Load<IngredientSO>("Ingredients/" + failureID) != null)
                    inv.AddItem(failureID, 1);

                SaveManager.Instance.MarkDirty();
                OnExperimentResolved?.Invoke(evaluated);
                return evaluated;
            }
            finally { processing = false; }
        }

        private static string FailureIngredientFor(ExperimentOutcome kind)
        {
            switch (kind)
            {
                case ExperimentOutcome.MasaAmorfa: return "ing_masa_amorfa";
                case ExperimentOutcome.Crudo: return "ing_masa_cruda_experimental";
                case ExperimentOutcome.Quemado: return "ing_comida_quemada_experimental";
                case ExperimentOutcome.Podrido: return "ing_comida_descompuesta";
                case ExperimentOutcome.MezclaExtrana: return "ing_mezcolanza_experimental";
                case ExperimentOutcome.PlatoImperfecto: return "ing_plato_imperfecto_experimental";
                default: return null;
            }
        }
    }
}
