using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Restos del Lote A de la Auditoría v2 cerrables con código: UAT-007 (opciones del menú
    /// principal con selector de ventana y guardado al cerrar) y UAT-018 (paciencia inicial
    /// calculada con el tiempo real de preparación, no solo con la cocción).
    /// </summary>
    public sealed class LoteARestosEditModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        // ------------------------------------------------------------------
        // UAT-007: menú principal
        // ------------------------------------------------------------------

        [Test]
        public void UAT007_FullscreenSelector_TogglesBetweenWindowedAndFullscreen()
        {
            Assert.AreEqual(FullScreenMode.FullScreenWindow, MainMenuController.NextFullscreenMode(FullScreenMode.Windowed));
            Assert.AreEqual(FullScreenMode.Windowed, MainMenuController.NextFullscreenMode(FullScreenMode.FullScreenWindow));
            Assert.AreEqual(FullScreenMode.Windowed, MainMenuController.NextFullscreenMode(FullScreenMode.MaximizedWindow));
        }

        [Test]
        public void UAT007_OptionsPanel_GetsFullscreenSelector_WhenSceneHasNone()
        {
            var controllerGO = new GameObject("LoteARestos_MainMenuController");
            var optionsPanel = new GameObject("OptionsPanel", typeof(RectTransform));
            try
            {
                var controller = controllerGO.AddComponent<MainMenuController>();
                controller.optionsPanel = optionsPanel;
                Assert.IsNull(controller.fullscreenToggleButton, "Sin selector serializado, el panel queda a cargo del código.");

                MethodInfo configure = typeof(MainMenuController).GetMethod("ConfigureFullscreenSelector", Private);
                Assert.IsNotNull(configure, "MainMenuController debe exponer la configuración del selector de ventana.");
                configure.Invoke(controller, null);

                Assert.IsNotNull(controller.fullscreenToggleButton, "El panel de Opciones debe tener selector de ventana/pantalla completa (UAT-007).");
                Assert.AreEqual(optionsPanel.transform, controller.fullscreenToggleButton.transform.parent);
                Text label = controller.fullscreenToggleButton.GetComponentInChildren<Text>(true);
                Assert.IsNotNull(label, "El selector debe mostrar su estado actual.");
                Assert.IsTrue(label.text == "Modo ventana" || label.text == "Pantalla completa",
                    "Etiqueta inesperada del selector: " + label.text);

                // Idempotente: una segunda configuración no duplica el selector.
                configure.Invoke(controller, null);
                Assert.AreEqual(1, optionsPanel.GetComponentsInChildren<Button>(true).Length);
            }
            finally
            {
                Object.DestroyImmediate(controllerGO);
                Object.DestroyImmediate(optionsPanel);
            }
        }

        [Test]
        public void UAT007_ClosingOptions_PersistsMenuSettings()
        {
            var root = new GameObject("LoteARestos_SaveManagerRoot");
            root.SetActive(false);
            var controllerGO = new GameObject("LoteARestos_MainMenuController");
            var optionsPanel = new GameObject("OptionsPanel", typeof(RectTransform));
            string tempDir = Path.Combine(Path.GetTempPath(), "VDC_LoteARestos_" + Guid.NewGuid().ToString("N"));
            string savePath = Path.Combine(tempDir, "partida.json");
            Directory.CreateDirectory(tempDir);

            FieldInfo instanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            object previousInstance = instanceField != null ? instanceField.GetValue(null) : null;
            AudioManager previousAudio = AudioManager.ExistingInstance;
            bool previousInMemoryFirstSession = UnityEditor.SessionState.GetBool("VDC.FirstSession.Memory", false);
            try
            {
                Assert.IsNotNull(instanceField, "SaveManager debe conservar su singleton privado _instance.");
                var save = root.AddComponent<SaveManager>();
                instanceField.SetValue(null, save);
                save.CurrentSave = new SaveData { musicVolume = 0.25f, sfxVolume = 0.5f, targetFrameRate = 30 };
                SaveManager.SetSaveFilePathForTests(savePath);
                UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", false);

                var controller = controllerGO.AddComponent<MainMenuController>();
                controller.optionsPanel = optionsPanel;

                MethodInfo close = typeof(MainMenuController).GetMethod("OnCloseOptionsClicked", Private);
                Assert.IsNotNull(close, "MainMenuController debe cerrar Opciones por un único método.");
                close.Invoke(controller, null);

                Assert.IsFalse(optionsPanel.activeSelf);
                Assert.IsTrue(File.Exists(savePath), "Cerrar Opciones debe guardar con SaveManager.SaveGame (UAT-007).");
                SaveData stored = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
                Assert.IsNotNull(stored);
                Assert.AreEqual(0.25f, stored.musicVolume, 0.001f);
                Assert.AreEqual(0.5f, stored.sfxVolume, 0.001f);
                Assert.AreEqual(30, stored.targetFrameRate);
            }
            finally
            {
                UnityEditor.SessionState.SetBool("VDC.FirstSession.Memory", previousInMemoryFirstSession);
                SaveManager.ClearSaveFilePathForTests();
                if (instanceField != null) instanceField.SetValue(null, previousInstance);
                AudioManager currentAudio = AudioManager.ExistingInstance;
                if (previousAudio == null && currentAudio != null) Object.DestroyImmediate(currentAudio.gameObject);
                Object.DestroyImmediate(controllerGO);
                Object.DestroyImmediate(optionsPanel);
                Object.DestroyImmediate(root);
                try { if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true); } catch { }
            }
        }

        // ------------------------------------------------------------------
        // UAT-018: tiempo real de preparación y paciencia
        // ------------------------------------------------------------------

        [Test]
        public void UAT018_PreparationTime_SumsCookingAndPreviousStages()
        {
            var created = new List<Object>();
            T Create<T>() where T : ScriptableObject
            {
                var asset = ScriptableObject.CreateInstance<T>();
                created.Add(asset);
                return asset;
            }

            try
            {
                var raw = Create<IngredientSO>();
                raw.ingredientID = "test_raw";

                var thawed = Create<IngredientSO>();
                thawed.ingredientID = "test_thawed";

                var frozen = Create<IngredientSO>();
                frozen.ingredientID = "test_frozen";
                frozen.preservationState = PreservationState.Congelado;
                frozen.thawedVariant = thawed;

                var washed = Create<IngredientSO>();
                washed.ingredientID = "test_washed";

                var vegetable = Create<IngredientSO>();
                vegetable.ingredientID = "test_vegetable";
                vegetable.washedVariant = washed;

                var prepared = Create<IngredientSO>();
                prepared.ingredientID = "test_prepared";

                var sauce = Create<IngredientSO>();
                sauce.ingredientID = "test_sauce";

                var craft = Create<CraftingRecipeSO>();
                craft.craftID = "test_craft";
                craft.craftTimeSeconds = 8f;
                craft.outputKind = CraftOutputKind.Ingredient;
                craft.resultIngredient = prepared;
                craft.requiredIngredients = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = raw, amount = 1 }
                };

                var intermediate = Create<RecipeSO>();
                intermediate.recipeID = "test_intermediate";
                intermediate.cookTimeSeconds = 10f;
                intermediate.outputIngredient = sauce;
                intermediate.requiredIngredients = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = raw, amount = 1 }
                };

                var dish = Create<RecipeSO>();
                dish.recipeID = "test_dish";
                dish.cookTimeSeconds = 12f;
                dish.requiredIngredients = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = frozen, amount = 1 },
                    new IngredientRequirement { ingredient = vegetable, amount = 1 },
                    new IngredientRequirement { ingredient = prepared, amount = 1 },
                    new IngredientRequirement { ingredient = sauce, amount = 1 }
                };

                float preparation = RecipePreparationTime.ComputeSeconds(dish,
                    new List<RecipeSO> { intermediate },
                    new List<CraftingRecipeSO> { craft });

                // 12 cocción final + 8 descongelado + 3 lavado + 8 elaboración + 10 cocción intermedia.
                Assert.AreEqual(41f, preparation, 0.001f,
                    "El tiempo real debe sumar descongelado, lavado, elaboraciones y cocciones intermedias.");
            }
            finally
            {
                foreach (Object asset in created) Object.DestroyImmediate(asset);
            }
        }

        [Test]
        public void UAT018_InitialRecipes_PatienceCoversPreparationWithoutHelper()
        {
            RecipeSO[] recipes = Resources.LoadAll<RecipeSO>("Recipes");
            CraftingRecipeSO[] crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            Assert.Greater(recipes.Length, 0);

            int checkedRecipes = 0;
            foreach (RecipeSO recipe in recipes)
            {
                if (recipe == null || recipe.unlockLevel > 1) continue;

                float preparation = RecipePreparationTime.ComputeSeconds(recipe, recipes, crafts);
                Assert.GreaterOrEqual(preparation, recipe.cookTimeSeconds, recipe.recipeID);
                Assert.Greater(CustomerController.ComputePatienceForRecipe(30f, preparation, 18f), preparation,
                    "Paciencia impaciente insuficiente para " + recipe.recipeID);
                Assert.Greater(CustomerController.ComputePatienceForRecipe(60f, preparation, 18f), preparation,
                    "Paciencia normal insuficiente para " + recipe.recipeID);
                checkedRecipes++;
            }

            Assert.Greater(checkedRecipes, 0, "Debe haber recetas iniciales (unlockLevel <= 1) para validar.");
        }
    }
}
