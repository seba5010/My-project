#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class TiendaNivelEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private object previousSaveInstance;
        private object previousProgressionInstance;
        private string tempSavePath;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField(typeof(SaveManager), "_instance");
            previousProgressionInstance = GetStaticPropertyOrField(typeof(VillaDelChef.Progression.ProgressionManager), "Instance");

            var saveGo = new GameObject("MockSaveManager_TiendaNivel_Test");
            saveGo.SetActive(false);
            createdObjects.Add(saveGo);
            var save = saveGo.AddComponent<MockSaveManager>();
            save.CurrentSave.level = 1;
            tempSavePath = Path.Combine(Path.GetTempPath(), "VDC_TiendaNivel_" + Guid.NewGuid().ToString("N") + ".json");
            SaveManager.SetSaveFilePathForTests(tempSavePath);
            SetStaticField(typeof(SaveManager), "_instance", save);

            // Aísla el criterio de nivel efectivo para que el test sea determinista en nivel 1.
            SetStaticPropertyOrField(typeof(VillaDelChef.Progression.ProgressionManager), "Instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyOrField(typeof(VillaDelChef.Progression.ProgressionManager), "Instance", previousProgressionInstance);
            SaveManager.ClearSaveFilePathForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            if (!string.IsNullOrEmpty(tempSavePath) && File.Exists(tempSavePath))
                File.Delete(tempSavePath);
        }

        [Test]
        public void Nivel1_NoMuestraIngredientesDeNivelSuperior()
        {
            var go = new GameObject("PhoneShopService_TiendaNivel_Test");
            createdObjects.Add(go);
            var service = go.AddComponent<PhoneShopService>();

            IReadOnlyList<IngredientSO> visible = service.GetVisibleCatalog();

            Assert.IsNotNull(visible);
            Assert.IsTrue(visible.Count > 0, "La tienda visible de nivel 1 no debería quedar vacía.");

            foreach (IngredientSO item in visible)
            {
                Assert.IsNotNull(item, "El catálogo visible no debe contener entradas nulas.");
                Assert.LessOrEqual(item.unlockLevel, 1,
                    $"El ingrediente visible '{item.ingredientID}' ({item.ingredientName}) tiene unlockLevel {item.unlockLevel} y no debería verse en nivel 1.");
            }
        }

        [Test]
        public void Nivel1_IncluyeIngredientesDeRecetasPediblesDeNivel1()
        {
            var go = new GameObject("PhoneShopService_TiendaNivel_Recipes_Test");
            createdObjects.Add(go);
            var service = go.AddComponent<PhoneShopService>();

            IReadOnlyList<IngredientSO> visible = service.GetVisibleCatalog();
            HashSet<string> visibleIds = new HashSet<string>(
                visible.Where(i => i != null && !string.IsNullOrWhiteSpace(i.ingredientID)).Select(i => i.ingredientID));

            HashSet<string> catalogIds = new HashSet<string>(
                service.GetCatalog().Where(i => i != null && !string.IsNullOrWhiteSpace(i.ingredientID)).Select(i => i.ingredientID));

            RecipeSO[] allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            var level1OrderableRecipes = allRecipes
                .Where(r => r != null
                    && r.unlockLevel <= 1
                    && !r.hiddenInV1
                    && r.outputIngredient == null
                    && r.requiredIngredients != null)
                .ToList();

            Assert.IsTrue(level1OrderableRecipes.Count > 0, "Debe existir al menos una receta pedible de nivel 1 para validar la tienda.");

            var missing = new List<string>();
            foreach (RecipeSO recipe in level1OrderableRecipes)
            {
                foreach (IngredientRequirement req in recipe.requiredIngredients)
                {
                    if (req == null || req.ingredient == null || string.IsNullOrWhiteSpace(req.ingredient.ingredientID)) continue;
                    if (req.ingredient.unlockLevel > 1) continue; // ingrediente de nivel superior no debe forzarse en nivel 1
                    if (!catalogIds.Contains(req.ingredient.ingredientID)) continue; // no comprable/no está en catálogo de tienda

                    if (!visibleIds.Contains(req.ingredient.ingredientID))
                    {
                        missing.Add($"{recipe.recipeID} -> {req.ingredient.ingredientID} ({req.ingredient.ingredientName}, unlock {req.ingredient.unlockLevel})");
                    }
                }
            }

            Assert.IsEmpty(missing,
                "Faltan en la tienda visible de nivel 1 ingredientes requeridos por recetas pedibles de nivel 1:\n" + string.Join("\n", missing));
        }

        private static object GetStaticField(Type type, string name)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo estático '{name}' en {type.Name}.");
            return field.GetValue(null);
        }

        private static void SetStaticField(Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo estático '{name}' en {type.Name}.");
            field.SetValue(null, value);
        }

        private static object GetStaticPropertyOrField(Type type, string name)
        {
            PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanRead)
                return property.GetValue(null);

            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                ?? type.GetField($"<{name}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró singleton '{name}' en {type.Name}.");
            return field.GetValue(null);
        }

        private static void SetStaticPropertyOrField(Type type, string name, object value)
        {
            PropertyInfo property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                ?? type.GetField($"<{name}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró singleton '{name}' en {type.Name}.");
            field.SetValue(null, value);
        }

        private static void SetInstanceField(object instance, string name, object value)
        {
            FieldInfo field = instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo '{name}' en {instance.GetType().Name}.");
            field.SetValue(instance, value);
        }
    }
}
#endif
