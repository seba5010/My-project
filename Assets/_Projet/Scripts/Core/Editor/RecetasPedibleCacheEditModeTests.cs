#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public sealed class RecetasPedibleCacheEditModeTests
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

        private static T GetPrivateField<T>(object instance, string fieldName) where T : class
        {
            var field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, $"No se encontró el campo privado '{fieldName}'.");
            return field.GetValue(instance) as T;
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
            var go = new GameObject("TestRecipeManager_Cache");
            createdObjects.Add(go);
            var rm = go.AddComponent<RecipeManager>();

            var rmInstanceField = typeof(RecipeManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(rmInstanceField, "RecipeManager._instance field not found");
            rmInstanceField.SetValue(null, rm);

            rm.allRecipes = new List<RecipeSO>(recipes);
            var unlocked = GetPrivateField<HashSet<string>>(rm, "unlockedRecipeIDs");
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

        private RecipeSO CreateDishRecipe(string recipeId, StationType stationType, params IngredientRequirement[] requirements)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = recipeId;
            recipe.recipeName = recipeId;
            recipe.requiredStation = stationType;
            recipe.unlockLevel = 1;
            recipe.requiredIngredients = new List<IngredientRequirement>(requirements ?? new IngredientRequirement[0]);
            createdObjects.Add(recipe);
            return recipe;
        }

        [Test]
        public void IsRecipeOrderable_EditMode_ReflejaCambioDeEstacionesEnLaMismaPrueba()
        {
            var dish = CreateDishRecipe("rec_cache_station", StationType.Cocina);
            var rm = CreateRecipeManager(dish);

            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False,
                "Sin estación activa no debe ser pedible.");

            var station = CreateActiveStation(StationType.Cocina);
            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.True,
                "Al agregar la estación en la misma prueba EditMode debe volver a ser pedible.");

            CookingStation.allActiveStations.Remove(station);
            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False,
                "Al quitar la estación en la misma prueba EditMode no debe quedar en cache stale.");
        }

        [Test]
        public void GetAvailableMenuRecipes_EditMode_NoUsaResultadoStaleCuandoCambiaLaEstacion()
        {
            var dish = CreateDishRecipe("rec_cache_menu_station", StationType.Cocina);
            var rm = CreateRecipeManager(dish);

            CollectionAssert.DoesNotContain(rm.GetAvailableMenuRecipes(), dish);

            var station = CreateActiveStation(StationType.Cocina);
            CollectionAssert.Contains(rm.GetAvailableMenuRecipes(), dish);

            CookingStation.allActiveStations.Remove(station);
            CollectionAssert.DoesNotContain(rm.GetAvailableMenuRecipes(), dish);
        }

        [Test]
        public void IsRecipeOrderable_EditMode_UsaEstadoActualSinCacheStaleEntreLlamadas()
        {
            var dish = CreateDishRecipe("rec_cache_repeat", StationType.Cocina);
            var rm = CreateRecipeManager(dish);

            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False);
            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.False,
                "Repetir la evaluación en la misma prueba no debe cambiar el resultado sin cambios reales.");

            CreateActiveStation(StationType.Cocina);
            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.True);
            Assert.That(rm.IsRecipeOrderable(dish, includePreparedCounter: false), Is.True,
                "Con la estación activa, llamadas repetidas en la misma prueba deben mantenerse consistentes.");
        }
    }
}
#endif
