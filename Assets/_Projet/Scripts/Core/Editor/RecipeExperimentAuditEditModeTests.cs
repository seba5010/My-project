#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Discovery;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Cobertura de auditoría para el botón Experimentar (L4_12 REV_EXPERIMENTAR).
    /// Enfocado en regresiones reales: receta conocida no se reanuncia como nueva/fallo,
    /// combinaciones inválidas son claras y el gate de nivel bloquea descubrimientos.
    /// </summary>
    public sealed class RecipeExperimentAuditEditModeTests
    {
        private RecipeSO recipe;
        private IngredientSO ingredient;
        private List<IngredientRequirement> offered;

        [SetUp]
        public void SetUp()
        {
            ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID = "ing_audit_prueba";
            recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "receta_audit_experimental";
            recipe.discoveryMode = RecipeDiscoveryMode.Experimentacion;
            recipe.unlockLevel = 5;
            recipe.minExperimentLevel = 5;
            recipe.experimentMethod = CookingMethod.Horneado;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 2 }
            };
            offered = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = 2 }
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(ingredient);
        }

        [Test]
        public void RecetaConocida_ConTecnicaIncorrecta_ReportaYaConocida_NoFallo()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 10, CookingMethod.Frito,
                isUnlocked: _ => true);

            Assert.AreEqual(ExperimentOutcome.YaConocida, result.outcome);
            Assert.AreSame(recipe, result.recipe);
            StringAssert.Contains("aprendida", result.feedback.ToLowerInvariant());
        }

        [Test]
        public void RecetaConocida_ConNivelInsuficiente_ReportaYaConocida_NoMasaAmorfa()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 1, CookingMethod.Horneado,
                isUnlocked: _ => true);

            Assert.AreEqual(ExperimentOutcome.YaConocida, result.outcome);
            Assert.AreSame(recipe, result.recipe);
        }

        [Test]
        public void RecetaConocida_NoSeRedescubreAunqueCumplaTodo()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 10, CookingMethod.Horneado,
                isUnlocked: _ => true,
                satisfiesMastery: _ => true);

            Assert.AreEqual(ExperimentOutcome.YaConocida, result.outcome);
            Assert.AreNotEqual(ExperimentOutcome.Descubierta, result.outcome);
        }

        [Test]
        public void CombinacionInvalida_DevuelveMezclaExtranaConMensajeClaro()
        {
            offered[0].amount = 1; // no coincide con la receta
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 10, CookingMethod.Horneado);

            Assert.AreEqual(ExperimentOutcome.MezclaExtrana, result.outcome);
            Assert.IsNull(result.recipe);
            Assert.IsFalse(string.IsNullOrEmpty(result.feedback));
            StringAssert.DoesNotContain("descubierta", result.feedback.ToLowerInvariant());
        }

        [Test]
        public void RecetaDeNivelSuperior_BloqueaDescubrimiento()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 4, CookingMethod.Horneado,
                isUnlocked: _ => false,
                satisfiesMastery: _ => true);

            Assert.AreEqual(ExperimentOutcome.MasaAmorfa, result.outcome);
            Assert.AreSame(recipe, result.recipe);
            StringAssert.Contains("nivel", result.feedback.ToLowerInvariant());
        }

        [Test]
        public void CombinacionValida_NoConocida_DescubreReceta()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                offered, new[] { recipe }, 10, CookingMethod.Horneado,
                isUnlocked: _ => false,
                satisfiesMastery: _ => true);

            Assert.AreEqual(ExperimentOutcome.Descubierta, result.outcome);
            Assert.AreSame(recipe, result.recipe);
        }

        [Test]
        public void SeleccionVacia_NoDescubreNiConfunde()
        {
            var result = RecipeExperimentEvaluator.Evaluate(
                new List<IngredientRequirement>(), new[] { recipe }, 10, CookingMethod.Horneado);

            Assert.AreEqual(ExperimentOutcome.SinIngredientes, result.outcome);
            Assert.IsNull(result.recipe);
        }
    }
}
#endif
