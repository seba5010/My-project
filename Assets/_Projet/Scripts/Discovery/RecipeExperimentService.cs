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

        public static bool IsValidStation(Component stationContext)
        {
            if (stationContext == null) return false;
            return stationContext is Cooking.CookingStation
                || stationContext is Cooking.ApplianceWorkstation
                || stationContext is Crafting.CraftingStation;
        }

        public static bool IsTechniqueAllowedForStation(CookingMethod technique, Component stationContext, out string reason)
        {
            reason = string.Empty;
            if (stationContext == null) return true; // Para pruebas unitarias sin GameObject de estación

            if (stationContext is Cooking.CookingStation cs)
            {
                switch (cs.stationType)
                {
                    case StationType.Horno:
                    case StationType.HornoIndustrial:
                        if (technique == CookingMethod.Horneado || technique == CookingMethod.Asado) return true;
                        reason = $"El Horno requiere técnica de Horneado o Asado (técnica seleccionada: {technique}).";
                        return false;
                    case StationType.Freidora:
                        if (technique == CookingMethod.Frito) return true;
                        reason = $"La Freidora requiere técnica de Fritura (técnica seleccionada: {technique}).";
                        return false;
                    case StationType.Parrilla:
                        if (technique == CookingMethod.Asado) return true;
                        reason = $"La Parrilla requiere técnica de Asado (técnica seleccionada: {technique}).";
                        return false;
                    case StationType.Cocina:
                        if (technique == CookingMethod.Cocido || technique == CookingMethod.Ninguno) return true;
                        reason = $"La Cocina a Gas admite cocción en olla o mezcla fría (técnica seleccionada: {technique}).";
                        return false;
                    case StationType.MesaPreparacion:
                        if (technique == CookingMethod.Ninguno) return true;
                        reason = $"La Mesa de Preparación es para mezclas sin fuego.";
                        return false;
                    default:
                        reason = $"La estación {cs.stationType} no admite la técnica seleccionada: {technique}.";
                        return false;
                }
            }

            if (stationContext is Cooking.ApplianceWorkstation aw)
            {
                if (aw.IsFreezer || (aw.Object != null && aw.Object.GetComponent<VillaDelChef.Preservation.ColdStorageStation>() != null))
                {
                    reason = "El congelador/refrigerador es para almacenamiento, no para experimentación culinaria.";
                    return false;
                }
                if (aw.Object != null && aw.Object.GetComponent<VillaDelChef.Preservation.WashStation>() != null)
                {
                    reason = "El fregadero es únicamente para lavado e higienización de ingredientes.";
                    return false;
                }
                if (aw.Object != null && aw.Object.GetComponent<VillaDelChef.Cooking.MicrowaveStation>() != null)
                {
                    if (technique == CookingMethod.Cocido || technique == CookingMethod.Ninguno) return true;
                    reason = $"El microondas admite calentar/cocer o mezclas frías (técnica seleccionada: {technique}).";
                    return false;
                }
                if (aw.Craft != null)
                {
                    return IsTechniqueAllowedForCrafting(technique, aw.Craft.stationType, aw.Title, out reason);
                }
                reason = $"El electrodoméstico {aw.Title} no admite experimentación culinaria.";
                return false;
            }

            if (stationContext is Crafting.CraftingStation craft)
            {
                return IsTechniqueAllowedForCrafting(technique, craft.stationType, craft.stationName, out reason);
            }

            reason = "El objeto seleccionado no es una estación culinaria válida para experimentación.";
            return false;
        }

        private static bool IsTechniqueAllowedForCrafting(CookingMethod technique, CraftingStationType type, string stationName, out string reason)
        {
            reason = string.Empty;
            switch (type)
            {
                case CraftingStationType.MesaAmasado:
                case CraftingStationType.Procesador:
                case CraftingStationType.Batidora:
                case CraftingStationType.Juguera:
                case CraftingStationType.Molino:
                case CraftingStationType.PrensaLactea:
                    if (technique == CookingMethod.Ninguno) return true;
                    reason = $"{stationName} requiere técnica sin fuego (Mezclar).";
                    return false;
                case CraftingStationType.MarmitaDulce:
                case CraftingStationType.Hervidor:
                    if (technique == CookingMethod.Cocido) return true;
                    reason = $"{stationName} requiere técnica de Cocción/Hervido.";
                    return false;
                case CraftingStationType.Tostadora:
                    if (technique == CookingMethod.Asado || technique == CookingMethod.Horneado) return true;
                    reason = $"{stationName} requiere técnica de Asado u Horneado.";
                    return false;
                case CraftingStationType.FregaderoLavado:
                case CraftingStationType.CongeladorPreservacion:
                    reason = $"{stationName} no admite experimentación culinaria.";
                    return false;
                default:
                    reason = $"{stationName} no admite la técnica seleccionada: {technique}.";
                    return false;
            }
        }

        public ExperimentEvaluation TryExperimentAtStation(IList<IngredientRequirement> selection, CookingMethod technique, Component stationContext)
        {
            if (stationContext == null || !IsValidStation(stationContext))
            {
                return new ExperimentEvaluation(ExperimentOutcome.Quemado, null, "Se requiere una estación culinaria física válida para experimentar.");
            }
            if (!IsTechniqueAllowedForStation(technique, stationContext, out string reason))
            {
                return new ExperimentEvaluation(ExperimentOutcome.Quemado, null, reason);
            }
            return TryExperiment(selection, technique);
        }

        public ExperimentEvaluation TryExperiment(IList<IngredientRequirement> selection, CookingMethod technique, Component stationContext)
        {
            if (stationContext != null && !IsTechniqueAllowedForStation(technique, stationContext, out string reason))
            {
                // Error de precondición: jamás descuenta insumos
                return new ExperimentEvaluation(ExperimentOutcome.Quemado, null, reason);
            }
            return TryExperiment(selection, technique);
        }

        public ExperimentEvaluation TryExperiment(IList<IngredientRequirement> selection, CookingMethod technique)
        {
            if (processing || Time.unscaledTime < nextAllowedAttemptTime)
                return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente, null, "Ya se está procesando otro experimento.");
            processing = true;
            try
            {
                var inv = InventoryManager.Instance;
                var recipes = RecipeManager.Instance;
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (inv == null || recipes == null || !recipes.IsInitialized || save == null)
                    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente, null, "La cocina o la partida aún no están listas.");
                var offered = selection == null ? null : new List<IngredientRequirement>(selection);
                if (offered == null || offered.Count == 0)
                    return new ExperimentEvaluation(ExperimentOutcome.SinIngredientes);
                // No gastar ningún insumo si la selección es inválida o insuficiente.
                if (!inv.HasIngredients(offered))
                    return new ExperimentEvaluation(ExperimentOutcome.InventarioInsuficiente);

                int level = (ProgressionManager.Instance is var progressionManagerRef && progressionManagerRef != null ? progressionManagerRef.CurrentLevel : save.level);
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
                        if (ProgressionManager.Instance is var progressionManagerRef2 && progressionManagerRef2 != null) progressionManagerRef2.AddExperience(2);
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
                VillaDelChef.Core.GameEvents.SafeInvokeAction(OnExperimentResolved, evaluated, nameof(OnExperimentResolved));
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
