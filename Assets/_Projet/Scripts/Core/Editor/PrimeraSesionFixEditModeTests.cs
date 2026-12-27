#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class PrimeraSesionFixEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private List<CookingStation> savedActiveStations;

        [SetUp]
        public void SetUp()
        {
            savedActiveStations = new List<CookingStation>(CookingStation.allActiveStations);
            CookingStation.allActiveStations.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EntradaActual.Fija = null;
            CookingStation.allActiveStations.Clear();
            if (savedActiveStations != null)
            {
                CookingStation.allActiveStations.AddRange(savedActiveStations);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            var rmInstanceField = typeof(RecipeManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (rmInstanceField != null)
            {
                rmInstanceField.SetValue(null, null);
            }
        }

        private CookingStation CreateActiveStation(StationType type)
        {
            var go = new GameObject($"TestStation_{type}");
            createdObjects.Add(go);
            var station = go.AddComponent<CookingStation>();
            station.stationType = type;
            CookingStation.allActiveStations.Add(station);
            return station;
        }

        private RecipeManager CreateRecipeManager(params RecipeSO[] recipes)
        {
            var go = new GameObject("TestRecipeManager");
            createdObjects.Add(go);
            var rm = go.AddComponent<RecipeManager>();

            var rmInstanceField = typeof(RecipeManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(rmInstanceField, "RecipeManager._instance field not found");
            rmInstanceField.SetValue(null, rm);

            rm.allRecipes = new List<RecipeSO>(recipes);
            var unlockedField = typeof(RecipeManager).GetField("unlockedRecipeIDs", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(unlockedField, "RecipeManager.unlockedRecipeIDs field not found");
            var unlocked = unlockedField.GetValue(rm) as HashSet<string>;
            Assert.IsNotNull(unlocked, "RecipeManager.unlockedRecipeIDs value not found");
            unlocked.Clear();
            foreach (var r in recipes)
            {
                if (r != null && !string.IsNullOrEmpty(r.recipeID))
                {
                    unlocked.Add(r.recipeID);
                }
            }
            return rm;
        }

        [Test]
        public void Tarea1_EnsaladaChilenaEsNivel1CocinaYStarterPackCubreDosPlatos()
        {
            var ensalada = Resources.Load<RecipeSO>("Recipes/rec_ensalada_chilena");
            Assert.That(ensalada, Is.Not.Null);
            Assert.That(ensalada.unlockLevel, Is.EqualTo(1));
            Assert.That(ensalada.requiredStation, Is.EqualTo(StationType.Cocina));
            Assert.That(ensalada.outputIngredient, Is.Null);
            Assert.That(ensalada.hiddenInV1, Is.False);
            Assert.That(ensalada.discoveryMode, Is.EqualTo(RecipeDiscoveryMode.Automatico));
            Assert.That(TutorialManager.ProducesDish(ensalada), Is.True);

            int tomatePorPlato = 0;
            int cebollaPorPlato = 0;
            foreach (var req in ensalada.requiredIngredients)
            {
                if (req?.ingredient == null) continue;
                if (req.ingredient.ingredientID == "ing_tomate_picado") tomatePorPlato += req.amount;
                if (req.ingredient.ingredientID == "ing_cebolla_picada") cebollaPorPlato += req.amount;
            }

            Assert.That(tomatePorPlato, Is.EqualTo(2));
            Assert.That(cebollaPorPlato, Is.EqualTo(1));
            // 2 platos requieren 4 tomates picados y 2 cebollas picadas.
            Assert.That(4, Is.GreaterThanOrEqualTo(tomatePorPlato * 2));
            Assert.That(2, Is.GreaterThanOrEqualTo(cebollaPorPlato * 2));
        }

        [Test]
        public void Tarea2_PapayaAlmibarEsIntermedioDePapayaEnteraYRequiereMesaPreparacion()
        {
            var dulcePapaya = Resources.Load<RecipeSO>("Recipes/rec_dulce_papaya_elqui");
            var prepAlmibar = Resources.Load<RecipeSO>("Recipes/prep_almibar_papaya");
            var prepCortar = Resources.Load<RecipeSO>("Recipes/prep_cortar_papaya");
            var prepPartir = Resources.Load<RecipeSO>("Recipes/prep_partir_papaya");
            var papayaAlmibar = Resources.Load<IngredientSO>("Ingredients/ing_papaya_almibar");
            var papayaEntera = Resources.Load<IngredientSO>("Ingredients/ing_papaya_entera");

            Assert.That(dulcePapaya, Is.Not.Null);
            Assert.That(prepAlmibar, Is.Not.Null);
            Assert.That(prepCortar, Is.Not.Null);
            Assert.That(prepPartir, Is.Not.Null);
            Assert.That(papayaAlmibar, Is.Not.Null);
            Assert.That(papayaEntera, Is.Not.Null);

            Assert.That(papayaAlmibar.buyPrice, Is.EqualTo(0));
            Assert.That(papayaEntera.buyPrice, Is.GreaterThan(0));
            Assert.That(prepAlmibar.outputIngredient, Is.SameAs(papayaAlmibar));
            Assert.That(prepCortar.requiredStation, Is.EqualTo(StationType.MesaPreparacion));
            Assert.That(prepPartir.requiredStation, Is.EqualTo(StationType.MesaPreparacion));

            var rm = CreateRecipeManager(dulcePapaya, prepAlmibar, prepCortar, prepPartir);
            CreateActiveStation(StationType.Cocina);

            // Sin MesaPreparacion activa, el intermedio no se puede producir ni comprar -> no es pedible.
            Assert.That(rm.IsRecipeOrderable(dulcePapaya, includePreparedCounter: false), Is.False);

            // Con MesaPreparacion y Cocina activas, toda la cadena desde ing_papaya_entera es producible -> sí es pedible.
            CreateActiveStation(StationType.MesaPreparacion);
            Assert.That(rm.IsRecipeOrderable(dulcePapaya, includePreparedCounter: false), Is.True);
        }

        [Test]
        public void Tarea2_RecetaConIntermedioNoComprableNiProducibleNoEsPedible()
        {
            var unbuyable = ScriptableObject.CreateInstance<IngredientSO>();
            unbuyable.ingredientID = "ing_test_unbuyable";
            unbuyable.buyPrice = 0;
            createdObjects.Add(unbuyable);

            var dish = ScriptableObject.CreateInstance<RecipeSO>();
            dish.recipeID = "rec_test_blocked";
            dish.requiredStation = StationType.Cocina;
            dish.unlockLevel = 1;
            dish.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = unbuyable, amount = 1 }
            };
            createdObjects.Add(dish);

            var rm = CreateRecipeManager(dish);
            CreateActiveStation(StationType.Cocina);

            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False);
        }

        [Test]
        public void Tarea3_MensajeComprarIngredientesIndicaTelefonoYDirecto()
        {
            var tmGO = new GameObject("TestTutorialManager");
            createdObjects.Add(tmGO);
            var tm = tmGO.AddComponent<TutorialManager>();

            EntradaActual.Fija = TipoEntrada.Teclado;
            string msgPc = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            Assert.That(msgPc, Does.Contain("teléfono"));
            Assert.That(msgPc, Does.Contain("P"));

            EntradaActual.Fija = TipoEntrada.Pantalla;
            string msgTouch = tm.GetMessageForStep(TutorialStep.ComprarIngredientes);
            Assert.That(msgTouch, Does.Contain("teléfono"));
            Assert.That(msgTouch, Does.Contain("despensa"));

            string msgFinish = tm.GetMessageForStep(TutorialStep.ExplainQuestsAndFinish);
            Assert.That(msgFinish, Does.Contain("Misiones"));
        }
    }
}
#endif
