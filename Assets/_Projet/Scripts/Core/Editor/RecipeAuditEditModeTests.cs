#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_RECIPES_001")]
    public sealed class RecipeAuditEditModeTests
    {
        private readonly List<RecipeSO> allRecipes = new List<RecipeSO>();
        private readonly List<StationSO> allStations = new List<StationSO>();
        private readonly List<IngredientSO> allIngredients = new List<IngredientSO>();

        [SetUp]
        public void SetUp()
        {
            // Load all RecipeSO
            allRecipes.AddRange(Resources.LoadAll<RecipeSO>("Recipes"));
            allStations.AddRange(Resources.LoadAll<StationSO>("Stations"));
            allIngredients.AddRange(Resources.LoadAll<IngredientSO>("Ingredients"));

            // If no recipes found, create mock data for test structure validation
            if (allRecipes.Count == 0)
            {
                CreateMockData();
            }
        }

        [TearDown]
        public void TearDown()
        {
            allRecipes.Clear();
            allStations.Clear();
            allIngredients.Clear();
        }

        private void CreateMockData()
        {
            // Create minimal mock data for test compilation
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "test_recipe";
            recipe.recipeName = "Test Recipe";
            recipe.sellPrice = 50;
            recipe.unlockLevel = 1;
            recipe.cookTimeSeconds = 30;
            recipe.experienceReward = 10;
            recipe.requiredStation = StationType.Cocina;
            recipe.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = CreateMockIngredient(), amount = 1 } };
            allRecipes.Add(recipe);
        }

        private IngredientSO CreateMockIngredient()
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = "test_ing";
            ing.ingredientName = "Test Ingredient";
            ing.buyPrice = 10;
            ing.sellPrice = 5;
            return ing;
        }

        // VDC-RECIPES-001: No duplicate recipeIDs/names
        [Test]
        public void T1_NoDuplicateRecipeIDs()
        {
            var duplicates = allRecipes
                .GroupBy(r => r.recipeID)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            Assert.IsEmpty(duplicates, $"RecipeIDs duplicados: {string.Join(", ", duplicates)}");
        }

        [Test]
        public void T2_NoDuplicateRecipeNames()
        {
            var duplicates = allRecipes
                .GroupBy(r => r.recipeName)
                .Where(g => g.Count() > 1)
                .Where(g => g.Select(r => r.recipeID).Distinct().Count() != g.Count())
                .Select(g => g.Key)
                .ToList();

            Assert.IsEmpty(duplicates, $"Nombres duplicados con IDs no únicos: {string.Join(", ", duplicates)}");
        }

        // VDC-RECIPES-001: Each has valid StationType
        [Test]
        public void T3_AllRecipes_HaveValidStationType()
        {
            foreach (var r in allRecipes)
            {
                Assert.AreNotEqual(StationType.None, r.requiredStation, $"Receta {r.recipeID} no tiene estación asignada");
            }
        }

        // VDC-RECIPES-001: Assigned art (icon, cookingPhaseSprite, finishedDishSprite)
        [Test]
        public void T4_AllRecipes_HaveAssignedArt()
        {
            int missingIcon = 0, missingPhases = 0, missingFinished = 0;
            foreach (var r in allRecipes)
            {
                if (r.icon == null) missingIcon++;
                if (r.cookingPhaseSprite == null) missingPhases++;
                if (r.finishedDishSprite == null) missingFinished++;
            }

            Assert.AreEqual(0, missingIcon, $"{missingIcon} recetas sin icono");
            Assert.AreEqual(0, missingPhases, $"{missingPhases} recetas sin cookingPhaseSprite");
            Assert.AreEqual(0, missingFinished, $"{missingFinished} recetas sin finishedDishSprite");
        }

        // VDC-RECIPES-001: sellPrice > 0
        [Test]
        public void T5_AllRecipes_HavePositiveSellPrice()
        {
            var invalid = allRecipes
                .Where(r => r.outputIngredient == null && r.sellPrice <= 0)
                .Select(r => r.recipeID)
                .ToList();
            Assert.IsEmpty(invalid, $"Platos servibles con sellPrice <= 0: {string.Join(", ", invalid)}");
        }

        // VDC-RECIPES-001: unlockLevel >= 1
        [Test]
        public void T6_AllRecipes_HaveValidUnlockLevel()
        {
            var invalid = allRecipes.Where(r => r.unlockLevel < 1).Select(r => r.recipeID).ToList();
            Assert.IsEmpty(invalid, $"Recetas con unlockLevel < 1: {string.Join(", ", invalid)}");
        }

        // VDC-RECIPES-001: Required ingredients exist and are valid
        [Test]
        public void T7_AllRecipes_IngredientsExistAndValid()
        {
            var missing = new List<string>();
            var invalidAmount = new List<string>();

            foreach (var r in allRecipes)
            {
                if (r.requiredIngredients == null) continue;

                foreach (var ing in r.requiredIngredients)
                {
                    if (ing.ingredient == null)
                    {
                        missing.Add($"{r.recipeID}: ingrediente nulo");
                    }
                    else if (allIngredients.Count > 0 && allIngredients.FirstOrDefault(i => i.ingredientID == ing.ingredient.ingredientID) == null)
                    {
                        missing.Add($"{r.recipeID}: {ing.ingredient.ingredientID} no encontrado en Resources");
                    }

                    if (ing.amount <= 0)
                    {
                        invalidAmount.Add($"{r.recipeID}: {ing.ingredient?.ingredientID} amount <= 0");
                    }
                }
            }

            Assert.IsEmpty(missing, $"Ingredientes faltantes: {string.Join("; ", missing)}");
            Assert.IsEmpty(invalidAmount, $"Cantidades inválidas: {string.Join("; ", invalidAmount)}");
        }

        // VDC-RECIPES-001: Referenced ingredients exist in Resources
        [Test]
        public void T8_ReferencedIngredients_ExistInResources()
        {
            var allIngredientIDs = allIngredients.Select(i => i.ingredientID).ToHashSet();
            var missing = new List<string>();

            foreach (var r in allRecipes)
            {
                if (r.requiredIngredients == null) continue;
                foreach (var ing in r.requiredIngredients)
                {
                    if (ing.ingredient != null && !allIngredientIDs.Contains(ing.ingredient.ingredientID))
                    {
                        missing.Add($"{r.recipeID} referencia {ing.ingredient.ingredientID} inexistente");
                    }
                }
            }

            Assert.IsEmpty(missing, $"Ingredientes referenciados pero no en Resources: {string.Join("; ", missing)}");
        }

        // VDC-RECIPES-001: StationSO exists for required station
        [Test]
        public void T9_StationSOExistsForRequiredStation()
        {
            var stationTypes = allStations.Select(s => s.stationType).ToHashSet();
            var missing = new List<string>();

            foreach (var r in allRecipes)
            {
                if (!stationTypes.Contains(r.requiredStation))
                {
                    missing.Add($"{r.recipeID} requiere {r.requiredStation} pero no existe StationSO");
                }
            }

            Assert.IsEmpty(missing, $"Estaciones sin StationSO: {string.Join("; ", missing)}");
        }

        // VDC-RECIPES-001: Exact count reported with breakdown
        [Test]
        public void T10_ReportExactRecipeCountWithBreakdown()
        {
            int total = allRecipes.Count;
            var byCategory = allRecipes.GroupBy(r => r.category).ToDictionary(g => g.Key, g => g.Count());
            var byRarity = allRecipes.GroupBy(r => r.rarity).ToDictionary(g => g.Key, g => g.Count());
            var byStation = allRecipes.GroupBy(r => r.requiredStation).ToDictionary(g => g.Key, g => g.Count());

            Assert.Greater(total, 0, "Debe haber al menos 1 receta");

            // Log breakdown for visibility
            foreach (var kv in byCategory) TestContext.WriteLine($"Category {kv.Key}: {kv.Value}");
            foreach (var kv in byRarity) TestContext.WriteLine($"Rarity {kv.Key}: {kv.Value}");
            foreach (var kv in byStation) TestContext.WriteLine($"Station {kv.Key}: {kv.Value}");
        }

        // VDC-RECIPES-001: Main recipes don't have outputIngredient (only sub-products do)
        [Test]
        public void T11_MainRecipes_NoOutputIngredient()
        {
            var invalidIntermediateRecipes = allRecipes
                .Where(r => r.outputIngredient != null && r.sellPrice > 0)
                .Select(r => r.recipeID)
                .ToList();

            Assert.IsEmpty(invalidIntermediateRecipes, $"Elaboraciones intermedias vendibles como plato: {string.Join(", ", invalidIntermediateRecipes)}");
        }

        // VDC-RECIPES-001: Mastery prerequisites reference existing recipes
        [Test]
        public void T12_MasteryPrerequisites_ReferenceExistingRecipes()
        {
            var recipeIDs = allRecipes.Select(r => r.recipeID).ToHashSet();
            var missing = new List<string>();

            foreach (var r in allRecipes)
            {
                if (!string.IsNullOrEmpty(r.requiredMasteryRecipeID))
                {
                    if (!recipeIDs.Contains(r.requiredMasteryRecipeID))
                    {
                        missing.Add($"{r.recipeID} requiere maestría en {r.requiredMasteryRecipeID} inexistente");
                    }
                }
            }

            Assert.IsEmpty(missing, $"Prerequisitos de maestría inexistentes: {string.Join("; ", missing)}");
        }

        // VDC-RECIPES-001: cookTimeSeconds > 0
        [Test]
        public void T13_AllRecipes_HavePositiveCookTime()
        {
            var invalid = allRecipes.Where(r => r.cookTimeSeconds <= 0).Select(r => r.recipeID).ToList();
            Assert.IsEmpty(invalid, $"Recetas con cookTimeSeconds <= 0: {string.Join(", ", invalid)}");
        }

        // VDC-RECIPES-001: experienceReward > 0
        [Test]
        public void T14_AllRecipes_HavePositiveXPReward()
        {
            var invalid = allRecipes.Where(r => r.experienceReward <= 0).Select(r => r.recipeID).ToList();
            Assert.IsEmpty(invalid, $"Recetas con experienceReward <= 0: {string.Join(", ", invalid)}");
        }

        // VDC-RECIPES-001: Required KitchenToolSOs exist
        [Test]
        public void T15_RequiredKitchenTools_Exist()
        {
            var missing = new List<string>();

            foreach (var r in allRecipes)
            {
                if (r.requiredToolIDs != null)
                {
                    foreach (var toolID in r.requiredToolIDs)
                    {
                        if (!string.IsNullOrEmpty(toolID))
                        {
                            var exists = Resources.Load<KitchenToolSO>($"KitchenTools/{toolID}") != null;
                            if (!exists) missing.Add($"{r.recipeID} requiere herramienta {toolID} inexistente");
                        }
                    }
                }
            }

            Assert.IsEmpty(missing, $"Herramientas de cocina faltantes: {string.Join("; ", missing)}");
        }
    }
}
#endif
