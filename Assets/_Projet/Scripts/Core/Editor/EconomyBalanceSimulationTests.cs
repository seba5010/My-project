using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Simulador de economía para VDC-BALANCE-001.
    /// Simula 10/30/60 minutos de juego y verifica costos, porciones, XP, reputación y exploits.
    /// </summary>
    [Category("VDC_BALANCE_001")]
    public sealed class EconomyBalanceSimulationTests
    {
        private EconomyManager economy;
        private InventoryManager inventory;
        private List<RecipeSO> recipes;
        private List<IngredientSO> ingredients;
        private List<StationSO> stations;

        [SetUp]
        public void SetUp()
        {
            // Setup EconomyManager
            var ecoGO = new GameObject("EconomyManager");
            economy = ecoGO.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(economy, ChileEconomyPrices.InitialWorkingCapital);

            // Setup InventoryManager
            var invGO = new GameObject("InventoryManager");
            inventory = invGO.AddComponent<InventoryManager>();

            // Apply the CLP pricing table; EditMode does not always run RuntimeInitializeOnLoadMethod.
            ChileEconomyPrices.ApplyToLoadedResources();
            // Load data
            recipes = Resources.LoadAll<RecipeSO>("Recipes").ToList();
            ingredients = Resources.LoadAll<IngredientSO>("Ingredients").ToList();
            stations = Resources.LoadAll<StationSO>("Stations").ToList();

            // Mock data if empty
            if (recipes.Count == 0) CreateMockData();
        }

        [TearDown]
        public void TearDown()
        {
            if (economy != null) UnityEngine.Object.DestroyImmediate(economy.gameObject);
            if (inventory != null) UnityEngine.Object.DestroyImmediate(inventory.gameObject);
        }

        private void CreateMockData()
        {
            // Create basic mock recipes for simulation
            for (int i = 0; i < 10; i++)
            {
                var recipe = ScriptableObject.CreateInstance<RecipeSO>();
                recipe.recipeID = $"recipe_{i}";
                recipe.recipeName = $"Recipe {i}";
                recipe.sellPrice = UnityEngine.Random.Range(20, 200);
                recipe.unlockLevel = 1;
                recipe.cookTimeSeconds = UnityEngine.Random.Range(10, 120);
                recipe.experienceReward = UnityEngine.Random.Range(5, 50);
                recipe.requiredStation = (StationType)(UnityEngine.Random.Range(0, 5));
                recipe.requiredIngredients = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = CreateMockIngredient($"ing_{i}"), amount = UnityEngine.Random.Range(1, 3) }
                };
                recipe.sellPrice = ChileEconomyPrices.GetDishPrice(recipe);
                recipes.Add(recipe);
            }
        }

        private IngredientSO CreateMockIngredient(string id)
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = id;
            ing.ingredientName = id;
            ing.buyPrice = UnityEngine.Random.Range(5, 50);
            ing.sellPrice = UnityEngine.Random.Range(2, 25);
            return ing;
        }

        [Test]
        public void Simulate_10Minutes_NoNegativeCoins()
        {
            var result = RunSimulation(10);
            Assert.GreaterOrEqual(result.finalCoins, 0, "No debe haber monedas negativas a 10 min");
            Assert.Greater(result.totalRevenue, 0, "Debe haber ingresos positivos");
        }

        [Test]
        public void Simulate_30Minutes_PositiveBalance()
        {
            var result = RunSimulation(30);
            Assert.Greater(result.finalCoins, ChileEconomyPrices.InitialWorkingCapital, "Balance debe ser positivo a 30 min");
            Assert.Greater(result.totalXP, 0, "Debe ganar XP");
        }

        [Test]
        public void Simulate_60Minutes_Profitable()
        {
            var result = RunSimulation(60);
            Assert.Greater(result.finalCoins, result.initialCoins, "Debe ser rentable a 60 min");
            Assert.Greater(result.reputationGained, 0, "Debe ganar reputación");
        }

        [Test]
        public void NoExploit_InfiniteMoney()
        {
            // Verificar que no hay exploit de dinero infinito
            int initialCoins = economy.Coins;
            
            // Simular compra/venta rápida
            for (int i = 0; i < 100; i++)
            {
                var ing = CreateMockIngredient("test_exploit");
                ing.buyPrice = 10;
                ing.sellPrice = 5;
                
                if (economy.SpendCoins(ing.buyPrice))
                {
                    inventory.AddItem(ing.ingredientID, 1);
                    economy.AddCoins(ing.sellPrice);
                    inventory.RemoveItem(ing.ingredientID, 1);
                }
            }

            Assert.LessOrEqual(economy.Coins, initialCoins + 500, "No debe haber exploit de dinero infinito");
        }

        [Test]
        public void RecipePricing_CoversCosts()
        {
            foreach (var recipe in recipes)
            {
                if (recipe.outputIngredient != null) continue;
                if (recipe.requiredIngredients == null) continue;
                
                int totalCost = 0;
                foreach (var ing in recipe.requiredIngredients)
                {
                    if (ing.ingredient != null)
                        totalCost += ing.ingredient.buyPrice * ing.amount;
                }

                // Precio de venta debe cubrir costos + margen
                Assert.Greater(recipe.sellPrice, totalCost, 
                    $"Receta {recipe.recipeID}: precio {recipe.sellPrice} debe cubrir costo {totalCost}");
            }
        }

        [Test]
        public void XPProgression_Reasonable()
        {
            var result = RunSimulation(60);
            
            // XP debe ser proporcional al tiempo
            Assert.Greater(result.totalXP, 50, "XP mínimo a 60 min");
            Assert.Less(result.totalXP, 5000, "XP no debe ser excesivo");
        }

        [Test]
        public void ReputationGain_Reasonable()
        {
            var result = RunSimulation(30);
            
            Assert.GreaterOrEqual(result.reputationGained, 0, "Reputación no negativa");
            Assert.Less(result.reputationGained, 100, "Reputación no excesiva a 30 min");
        }

        private SimulationResult RunSimulation(int minutes)
        {
            int initialCoins = economy.Coins;
            int totalRevenue = 0;
            int totalXP = 0;
            int reputationGained = 0;
            int dishesServed = 0;

            // Simular ciclo de servicio simplificado
            int cycles = minutes * 2; // ~2 ciclos por minuto
            
            for (int i = 0; i < cycles; i++)
            {
                if (recipes.Count == 0) break;
                
                var recipe = recipes[UnityEngine.Random.Range(0, recipes.Count)];
                
                // Verificar si puede pagar ingredientes
                int cost = 0;
                if (recipe.requiredIngredients != null)
                {
                    foreach (var ing in recipe.requiredIngredients)
                    {
                        if (ing.ingredient != null)
                            cost += ing.ingredient.buyPrice * ing.amount;
                    }
                }

                if (economy.SpendCoins(cost))
                {
                    // Cocinar
                    inventory.AddItem("dish_" + recipe.recipeID, 1);
                    
                    // Servir (simplificado)
                    if (inventory.RemoveItem("dish_" + recipe.recipeID, 1))
                    {
                        economy.AddCoins(recipe.sellPrice);
                        totalRevenue += recipe.sellPrice;
                        totalXP += recipe.experienceReward;
                        dishesServed++;
                        
                        // Reputación basada en satisfacción simulada
                        reputationGained += UnityEngine.Random.Range(0, 3);
                    }
                }
            }

            return new SimulationResult
            {
                initialCoins = initialCoins,
                finalCoins = economy.Coins,
                totalRevenue = totalRevenue,
                totalXP = totalXP,
                reputationGained = reputationGained,
                dishesServed = dishesServed
            };
        }

        private class SimulationResult
        {
            public int initialCoins;
            public int finalCoins;
            public int totalRevenue;
            public int totalXP;
            public int reputationGained;
            public int dishesServed;
        }
    }
}
