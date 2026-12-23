using System;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Discovery
{
    public enum ExperimentOutcome
    {
        SinIngredientes = 0,
        InventarioInsuficiente = 1,
        MezclaExtrana = 2,
        MasaAmorfa = 3,
        Crudo = 4,
        Quemado = 5,
        Podrido = 6,
        PlatoImperfecto = 7,
        Descubierta = 8,
        YaConocida = 9
    }

    public sealed class ExperimentEvaluation
    {
        public ExperimentOutcome outcome;
        public RecipeSO recipe;
        public string feedback;
        public string spritePath;
        public bool consumed;
        public bool gainedXP;

        public ExperimentEvaluation(ExperimentOutcome kind, RecipeSO found = null, string hint = null)
        {
            outcome = kind;
            recipe = found;
            feedback = hint ?? DefaultMessage(kind);
            spritePath = SpriteFor(kind);
        }

        public static string SpriteFor(ExperimentOutcome kind)
        {
            const string root = "RecipeDiscovery/Results/";
            switch (kind)
            {
                case ExperimentOutcome.MasaAmorfa: return root + "resultado_masa_amorfa";
                case ExperimentOutcome.Crudo: return root + "resultado_masa_cruda";
                case ExperimentOutcome.Quemado: return root + "resultado_comida_quemada";
                case ExperimentOutcome.Podrido: return root + "resultado_comida_podrida";
                case ExperimentOutcome.PlatoImperfecto: return root + "resultado_plato_imperfecto";
                case ExperimentOutcome.Descubierta:
                case ExperimentOutcome.YaConocida: return root + "resultado_empanada_correcta";
                default: return root + "resultado_mezcla_extrana";
            }
        }

        public static string DefaultMessage(ExperimentOutcome kind)
        {
            switch (kind)
            {
                case ExperimentOutcome.SinIngredientes: return "Selecciona al menos un ingrediente.";
                case ExperimentOutcome.InventarioInsuficiente: return "No tienes los ingredientes seleccionados.";
                case ExperimentOutcome.MasaAmorfa: return "La mezcla tiene potencial, pero necesitas más nivel culinario.";
                case ExperimentOutcome.Crudo: return "La técnica no produjo la cocción necesaria.";
                case ExperimentOutcome.Quemado: return "La técnica elegida estropeó la preparación.";
                case ExperimentOutcome.Podrido: return "Un ingrediente descompuesto arruinó el plato.";
                case ExperimentOutcome.PlatoImperfecto: return "Aún te falta maestría para perfeccionar esta preparación.";
                case ExperimentOutcome.Descubierta: return "¡Receta nueva descubierta! Revisa tu recetario.";
                case ExperimentOutcome.YaConocida: return "Esta receta ya está aprendida.";
                default: return "La combinación no coincide con ninguna receta experimental.";
            }
        }
    }

    // Sin MonoBehaviour para que el algoritmo sea determinista y se pueda probar en EditMode.
    public static class RecipeExperimentEvaluator
    {
        public static ExperimentEvaluation Evaluate(
            IList<IngredientRequirement> offered,
            IEnumerable<RecipeSO> catalog,
            int level,
            CookingMethod technique,
            Func<RecipeSO, bool> isUnlocked = null,
            Func<RecipeSO, bool> satisfiesMastery = null)
        {
            Dictionary<string, int> offeredTotals = Aggregate(offered);
            if (offeredTotals == null || offeredTotals.Count == 0)
                return new ExperimentEvaluation(ExperimentOutcome.SinIngredientes);

            foreach (var req in offered)
                if (req.ingredient.preservationState == PreservationState.Descompuesto ||
                    req.ingredient.ingredientID == "ing_comida_descompuesta")
                    return new ExperimentEvaluation(ExperimentOutcome.Podrido);

            if (catalog == null) return new ExperimentEvaluation(ExperimentOutcome.MezclaExtrana);
            var candidates = new List<RecipeSO>();
            foreach (var recipe in catalog)
            {
                if (recipe == null || string.IsNullOrEmpty(recipe.recipeID) || recipe.outputIngredient != null)
                    continue;
                if (recipe.discoveryMode != RecipeDiscoveryMode.Experimentacion &&
                    recipe.discoveryMode != RecipeDiscoveryMode.ExperimentoOFragmentos)
                    continue;
                var requiredTotals = Aggregate(recipe.requiredIngredients);
                if (requiredTotals != null && EqualsMap(offeredTotals, requiredTotals)) candidates.Add(recipe);
            }
            if (candidates.Count == 0) return new ExperimentEvaluation(ExperimentOutcome.MezclaExtrana);
            candidates.Sort((a, b) => string.CompareOrdinal(a.recipeID, b.recipeID));
            var target = candidates[0];

            // Si la receta ya está aprendida, reportarlo de forma clara aunque la técnica
            // o el nivel no coincidan: nunca se redescubre ni se anuncia como nueva.
            if (isUnlocked != null && isUnlocked(target))
                return new ExperimentEvaluation(ExperimentOutcome.YaConocida, target);

            // En una receta secreta subir de nivel permite intentar, NO desbloquea por sí solo.
            int minLevel = Math.Max(target.unlockLevel, target.minExperimentLevel);
            if (level < minLevel)
                return new ExperimentEvaluation(ExperimentOutcome.MasaAmorfa, target,
                    "La mezcla promete, pero aún no dominas la técnica. Requiere nivel " + minLevel + ".");

            if (target.experimentMethod != technique)
            {
                bool hot = technique == CookingMethod.Asado || technique == CookingMethod.Frito || technique == CookingMethod.Horneado;
                return new ExperimentEvaluation(hot ? ExperimentOutcome.Quemado : ExperimentOutcome.Crudo, target);
            }
            if (satisfiesMastery != null && !satisfiesMastery(target))
                return new ExperimentEvaluation(ExperimentOutcome.PlatoImperfecto, target);
            return new ExperimentEvaluation(ExperimentOutcome.Descubierta, target);
        }

        private static Dictionary<string, int> Aggregate(IList<IngredientRequirement> requirements)
        {
            if (requirements == null || requirements.Count == 0) return null;
            var totals = new Dictionary<string, int>();
            foreach (var entry in requirements)
            {
                if (entry == null || entry.ingredient == null || string.IsNullOrEmpty(entry.ingredient.ingredientID) || entry.amount <= 0)
                    return null;
                string id = entry.ingredient.ingredientID;
                int old = totals.TryGetValue(id, out int count) ? count : 0;
                if (old > int.MaxValue - entry.amount) return null;
                totals[id] = old + entry.amount;
            }
            return totals;
        }

        private static bool EqualsMap(Dictionary<string, int> a, Dictionary<string, int> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var pair in a)
                if (!b.TryGetValue(pair.Key, out int count) || pair.Value != count) return false;
            return true;
        }
    }
}
