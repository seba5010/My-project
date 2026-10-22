#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Discovery;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class RecipeExperimentEditModeTests
    {
        private RecipeSO recipe;
        private IngredientSO ingredient;
        private List<IngredientRequirement> offered;

        [SetUp]
        public void SetUp()
        {
            ingredient=ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID="ingrediente_prueba";
            recipe=ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID="receta_secreta_de_prueba";
            recipe.discoveryMode=RecipeDiscoveryMode.Experimentacion;
            recipe.unlockLevel=8;
            recipe.minExperimentLevel=8;
            recipe.experimentMethod=CookingMethod.Horneado;
            recipe.requiredIngredients=new List<IngredientRequirement>
            {
                new IngredientRequirement {ingredient=ingredient,amount=2}
            };
            offered=new List<IngredientRequirement>
            {
                new IngredientRequirement {ingredient=ingredient,amount=2}
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(ingredient);
        }

        private ExperimentEvaluation Evaluate(int level,CookingMethod method)
            => RecipeExperimentEvaluator.Evaluate(offered,new[]{recipe},level,method);

        [Test] public void NivelInsuficiente_ProduceMasaAmorfa()
            => Assert.AreEqual(ExperimentOutcome.MasaAmorfa,Evaluate(7,CookingMethod.Horneado).outcome);

        [Test] public void NivelCorrectoYTecnicaCorrecta_DescubreReceta()
            => Assert.AreEqual(ExperimentOutcome.Descubierta,Evaluate(8,CookingMethod.Horneado).outcome);

        [Test] public void TecnicaIncorrectaQuema()
            => Assert.AreEqual(ExperimentOutcome.Quemado,Evaluate(8,CookingMethod.Frito).outcome);

        [Test] public void MateriaPrimaIncorrecta_NoDescubreNada()
        {
            offered[0].amount=1;
            Assert.AreEqual(ExperimentOutcome.MezclaExtrana,Evaluate(8,CookingMethod.Horneado).outcome);
        }

        [Test] public void IngredienteCaducado_SeDistingueDelErrorDeNivel()
        {
            ingredient.preservationState=PreservationState.Descompuesto;
            Assert.AreEqual(ExperimentOutcome.Podrido,Evaluate(7,CookingMethod.Horneado).outcome);
        }

        [Test] public void RecetaAutomatica_NoSeDescubreExperimentalmente()
        {
            recipe.discoveryMode=RecipeDiscoveryMode.Automatico;
            Assert.AreEqual(ExperimentOutcome.MezclaExtrana,Evaluate(8,CookingMethod.Horneado).outcome);
        }

        [Test] public void MaestriaPendiente_ProducePlatoImperfecto()
        {
            Assert.AreEqual(ExperimentOutcome.PlatoImperfecto,
                RecipeExperimentEvaluator.Evaluate(offered,new[]{recipe},8,CookingMethod.Horneado,null,_=>false).outcome);
        }

        [Test] public void RecetaConocida_NoRecompensaDescubrimientoOtraVez()
        {
            Assert.AreEqual(ExperimentOutcome.YaConocida,
                RecipeExperimentEvaluator.Evaluate(offered,new[]{recipe},8,CookingMethod.Horneado,_=>true).outcome);
        }
    }
}
#endif
