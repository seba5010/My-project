#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_PEDIDOS_COCINABLES")]
    public sealed class QA_PedidosCocinablesEditModeTests
    {
        private readonly List<Object> created = new List<Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();
        private readonly Dictionary<PropertyInfo, object> previousStaticProps = new Dictionary<PropertyInfo, object>();

        private CookingStation[] stations;
        private ApplianceWorkstation[] appliances;

        [SetUp]
        public void SetUp()
        {
            stations = CookingStation.allActiveStations.ToArray();
            appliances = ApplianceWorkstation.Active.ToArray();
            CookingStation.allActiveStations.Clear();
            ApplianceWorkstation.Active.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in created.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            created.Clear();

            foreach (KeyValuePair<FieldInfo, object> pair in previousStatics)
            {
                pair.Key.SetValue(null, pair.Value);
            }
            previousStatics.Clear();

            foreach (KeyValuePair<PropertyInfo, object> pair in previousStaticProps)
            {
                pair.Key.SetValue(null, pair.Value);
            }
            previousStaticProps.Clear();

            CookingStation.allActiveStations.Clear();
            ApplianceWorkstation.Active.Clear();
            CookingStation.allActiveStations.AddRange(stations);
            ApplianceWorkstation.Active.AddRange(appliances);
        }

        [Test]
        public void Recipe_NotOrderable_WhenRequiredStationMissing()
        {
            RecipeManager recipes = CreateRecipeManager();
            IngredientSO ing = CreateIngredient("ing_test", "Ingrediente test", 10);
            RecipeSO recipe = CreateRecipe("rec_test_grill", "Parrilla test", StationType.Parrilla, ing, 1);
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);

            Assert.IsFalse(recipes.IsRecipeOrderable(recipe),
                "No debe pedirse una receta cuya estación requerida no existe/está activa.");

            CookingStation grill = CreateStation(StationType.Parrilla);
            Assert.IsTrue(recipes.IsRecipeOrderable(recipe),
                "La receta debe ser ordenable cuando la estación requerida está activa.");
            Object.DestroyImmediate(grill.gameObject);
        }

        [Test]
        public void HornoRecipe_Orderable_WithIndustrialOven_AndNotWithoutAnyOven()
        {
            RecipeManager recipes = CreateRecipeManager();
            IngredientSO ing = CreateIngredient("ing_horno", "Masa", 10);
            RecipeSO hornoRecipe = CreateRecipe("rec_horno", "Pan al horno", StationType.Horno, ing, 1);
            recipes.allRecipes.Add(hornoRecipe);
            recipes.UnlockRecipe(hornoRecipe.recipeID);

            Assert.IsFalse(recipes.IsRecipeOrderable(hornoRecipe),
                "Sin horno activo no se debe pedir receta de horno.");

            CookingStation industrial = CreateStation(StationType.HornoIndustrial);
            Assert.IsTrue(recipes.IsRecipeOrderable(hornoRecipe),
                "El horno industrial cubre recetas de horno (compatibilidad canónica).");
            Object.DestroyImmediate(industrial.gameObject);
        }

        [Test]
        public void WoodOvenStation_NotRequired_WhenIndustrialOvenExists_ButMissingStationBlocksOrder()
        {
            RecipeManager recipes = CreateRecipeManager();
            IngredientSO ing = CreateIngredient("ing_freidora", "Papa", 10);
            RecipeSO fryerRecipe = CreateRecipe("rec_freidora", "Papas fritas", StationType.Freidora, ing, 1);
            recipes.allRecipes.Add(fryerRecipe);
            recipes.UnlockRecipe(fryerRecipe.recipeID);

            // Cocina inicial tiene horno industrial, pero NO freidora => esta receta no debe pedirse.
            CreateStation(StationType.HornoIndustrial);
            Assert.IsFalse(recipes.IsRecipeOrderable(fryerRecipe),
                "Una receta de freidora no debe pedirse si solo existe horno industrial.");

            CreateStation(StationType.Freidora);
            Assert.IsTrue(recipes.IsRecipeOrderable(fryerRecipe));
        }

        [Test]
        public void RandomUnlockedRecipe_NeverReturnsRecipeWithoutStation()
        {
            RecipeManager recipes = CreateRecipeManager();
            IngredientSO ing = CreateIngredient("ing_mix", "Ingrediente", 10);
            RecipeSO blocked = CreateRecipe("rec_blocked", "Receta bloqueada", StationType.Parrilla, ing, 1);
            RecipeSO allowed = CreateRecipe("rec_allowed", "Receta permitida", StationType.Cocina, ing, 1);
            recipes.allRecipes.Add(blocked);
            recipes.allRecipes.Add(allowed);
            recipes.UnlockRecipe(blocked.recipeID);
            recipes.UnlockRecipe(allowed.recipeID);

            CreateStation(StationType.Cocina); // solo cocina, sin parrilla

            for (int i = 0; i < 20; i++)
            {
                RecipeSO picked = recipes.GetRandomUnlockedRecipe();
                Assert.IsNotNull(picked, "Debe existir una receta cocinable disponible.");
                Assert.AreEqual("rec_allowed", picked.recipeID,
                    "El cliente no debe pedir recetas cuya estación no está activa/comprada.");
            }
        }

        [Test]
        public void Recipe_NotOrderable_WhenIngredientsNotObtainable()
        {
            RecipeManager recipes = CreateRecipeManager();
            IngredientSO ing = CreateIngredient("ing_raro", "Ingrediente no obtenible", 0);
            ing.buyPrice = 0; // no comprable
            RecipeSO recipe = CreateRecipe("rec_raro", "Receta imposible", StationType.Cocina, ing, 1);
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);

            CreateStation(StationType.Cocina);

            Assert.IsFalse(recipes.IsRecipeOrderable(recipe),
                "No debe pedirse una receta sin insumos obtenibles (sin stock, sin compra, sin producción).");

            // Con stock en inventario sí es ordenable.
            CreateInventory().AddItem(ing.ingredientID, 1);
            recipes.InvalidateOrderableCacheForTest();
            Assert.IsTrue(recipes.IsRecipeOrderable(recipe),
                "Con insumo disponible en inventario la receta vuelve a ser ordenable.");
        }

        [Test]
        public void CustomerPatience_Expires_AndDoesNotWaitForever_WhenOrderPending()
        {
            var customer = Track(new GameObject("QA_Customer")).AddComponent<CustomerController>();
            customer.currentState = CustomerState.WaitingForFood;
            customer.currentPatience = 0.01f;
            Assert.IsFalse(customer.AdvancePatience(0f));
            Assert.IsTrue(customer.AdvancePatience(1f));
            Assert.AreEqual(0f, customer.currentPatience);
            Assert.IsFalse(customer.AdvancePatience(1f), "El vencimiento se procesa una sola vez.");
        }

        [Test]
        public void MissingOrderWarning_RequiresActivePendingOrderWithoutDelivery()
        {
            var customer = Track(new GameObject("Customer")).AddComponent<CustomerController>();
            var table = Track(new GameObject("Table")).AddComponent<VillaDelChef.Restaurant.Table>();
            customer.currentState = CustomerState.WaitingForFood;
            customer.assignedTable = table;
            customer.orderedDish = Track(ScriptableObject.CreateInstance<RecipeSO>());
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var check = typeof(CustomerController).GetMethod("CanWarnMissingOrder", flags);
            bool Eligible() => (bool)check.Invoke(customer, null);
            Assert.IsFalse(Eligible());
            table.RegisterDinerOrder(customer, customer.orderedDish);
            var order = table.pendingDinerOrders.Single();
            Assert.IsTrue(Eligible());
            order.isDeliveryReserved = true;
            Assert.IsFalse(Eligible());
            order.isDeliveryReserved = false;
            order.isServed = true;
            Assert.IsFalse(Eligible());
            order.isServed = false;
            customer.gameObject.SetActive(false);
            Assert.IsFalse(Eligible());
            customer.gameObject.SetActive(true);
            Assert.IsTrue(Eligible());
            typeof(CustomerController).GetField("nextMissingOrderWarningTime", flags)
                .SetValue(customer, Time.time + 12f);
            Assert.IsFalse(Eligible());
        }

        private RecipeManager CreateRecipeManager()
        {
            RecipeManager recipes = Track(new GameObject("QA_Recipes")).AddComponent<RecipeManager>();
            BindSingleton(typeof(RecipeManager), "_instance", recipes);
            recipes.allRecipes = new List<RecipeSO>();
            return recipes;
        }

        private InventoryManager CreateInventory()
        {
            // Ensure previous singleton is cleared so Awake can bind cleanly.
            PropertyInfo prop = typeof(InventoryManager).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            if (prop != null && !previousStaticProps.ContainsKey(prop))
                previousStaticProps[prop] = prop.GetValue(null);
            if (prop != null) prop.SetValue(null, null);

            InventoryManager inv = Track(new GameObject("QA_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inv, "Awake");
            return inv;
        }

        private CookingStation CreateStation(StationType type)
        {
            CookingStation station = Track(new GameObject("QA_Station_" + type)).AddComponent<CookingStation>();
            station.stationType = type;
            station.enabled = true;
            station.gameObject.SetActive(true);
            // OnEnable registra en allActiveStations.
            InvokeLifecycle(station, "OnEnable");
            return station;
        }

        private IngredientSO CreateIngredient(string id, string name, int buyPrice)
        {
            IngredientSO ing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = id;
            ing.ingredientName = name;
            ing.buyPrice = buyPrice;
            return ing;
        }

        private RecipeSO CreateRecipe(string id, string name, StationType station, IngredientSO ing, int amount)
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = name;
            recipe.requiredStation = station;
            recipe.cookTimeSeconds = 10f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = amount }
            };
            return recipe;
        }

        private T Track<T>(T obj) where T : Object
        {
            created.Add(obj);
            return obj;
        }

        private void BindSingleton(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} not found");
            if (!previousStatics.ContainsKey(field))
            {
                previousStatics[field] = field.GetValue(null);
            }
            field.SetValue(null, value);
        }

        private static void InvokeLifecycle(object target, string method)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (info == null) return;
            info.Invoke(target, null);
        }
    }

    internal static class RecipeManagerQaTestExtensions
    {
        public static void InvalidateOrderableCacheForTest(this RecipeManager manager)
        {
            if (manager == null) return;
            MethodInfo method = typeof(RecipeManager).GetMethod("InvalidateOrderableCache", BindingFlags.Instance | BindingFlags.NonPublic);
            method?.Invoke(manager, null);
        }
    }
}
#endif
