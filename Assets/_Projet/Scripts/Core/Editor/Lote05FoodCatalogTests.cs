#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Discovery;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_LOTE05_RECETAS")]
    public sealed class Lote05FoodCatalogTests
    {
        [TestCase("rec_dulce_papaya_elqui",5)]
        [TestCase("rec_churrasca_queso_cabra",7)]
        [TestCase("rec_cabrito_al_jugo",11)]
        public void FinalRecipes_AreRealExperimentalDiscoveries(string id,int level)
        {
            var r=Resources.Load<RecipeSO>("Recipes/"+id);
            Assert.NotNull(r,"Primero ejecuta el menú 'Lote 05 - Crear ingredientes y platos'.");
            Assert.AreEqual(RecipeDiscoveryMode.Experimentacion,r.discoveryMode);
            Assert.AreEqual(level,r.minExperimentLevel);
            Assert.IsNull(r.outputIngredient);
            Assert.NotNull(r.icon);
            Assert.IsTrue(r.requiredIngredients.All(i=>i.ingredient!=null && i.amount>0));
            var tooEarly=RecipeExperimentEvaluator.Evaluate(r.requiredIngredients,new[]{r},level-1,r.experimentMethod);
            Assert.AreEqual(ExperimentOutcome.MasaAmorfa,tooEarly.outcome);
            var correct=RecipeExperimentEvaluator.Evaluate(r.requiredIngredients,new[]{r},level,r.experimentMethod);
            Assert.AreEqual(ExperimentOutcome.Descubierta,correct.outcome);
        }
        [TestCase("prep_partir_papaya","ing_papaya_partida")]
        [TestCase("prep_cortar_papaya","ing_papaya_cortada")]
        [TestCase("prep_almibar_papaya","ing_papaya_almibar")]
        [TestCase("prep_amasar_churrasca","ing_masa_churrasca")]
        [TestCase("prep_dorar_churrasca","ing_churrasca_dorada")]
        [TestCase("prep_guisar_cabrito","ing_cabrito_guisado")]
        public void PreparationProducesAnIngredientNotACustomerDish(string id,string target)
        {
            var r=Resources.Load<RecipeSO>("Recipes/"+id);
            Assert.NotNull(r);
            Assert.NotNull(r.outputIngredient);
            Assert.AreEqual(target,r.outputIngredient.ingredientID);
            Assert.Greater(r.outputAmount,0);
        }
        [Test]
        public void NewRecipesHaveDistinctIDs()
        {
            var all=Resources.LoadAll<RecipeSO>("Recipes");
            var ids=all.Where(r=>r!=null && r.recipeID!="").GroupBy(r=>r.recipeID).Where(g=>g.Count()>1);
            Assert.IsEmpty(ids,"No se deben duplicar los identificadores de recetas.");
        }
    }
}
#endif
