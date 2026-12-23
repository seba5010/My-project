#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_QA_PROGRESION")]
    public class QaProgresionEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();
            var saveGo = new GameObject("MockSaveManager_QA_PROGRESION");
            createdObjects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                experience = 0
            };
            SetField(typeof(SaveManager), "_instance", null, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            Cleanup();
        }

        [Test]
        public void ProgressionManager_Curve_And_MaxLevel50()
        {
            var prog = CreateProgressionManager();

            Assert.AreEqual(50, ProgressionManager.MaxLevel);
            Assert.AreEqual(180, prog.GetExperienceRequiredForLevel(1));
            Assert.AreEqual(415, prog.GetExperienceRequiredForLevel(2));
            Assert.AreEqual(720, prog.GetExperienceRequiredForLevel(3));
            Assert.AreEqual(1095, prog.GetExperienceRequiredForLevel(4));
            Assert.AreEqual(1540, prog.GetExperienceRequiredForLevel(5));

            prog.AddExperience(10000000);

            Assert.AreEqual(50, prog.CurrentLevel, "El nivel maximo debe ser 50.");
            Assert.LessOrEqual(prog.CurrentExperience, prog.GetExperienceRequiredForLevel(50));

            int xpBeforeExtra = prog.CurrentExperience;
            prog.AddExperience(5000);
            Assert.AreEqual(50, prog.CurrentLevel);
            Assert.AreEqual(xpBeforeExtra, prog.CurrentExperience, "Al alcanzar el tope de nivel 50 no debe seguir desbordando.");
        }

        [Test]
        public void ProgressionManager_MultiLevelUp_FiresOnLevelUpOnce()
        {
            var prog = CreateProgressionManager();
            int levelUpCount = 0;
            int lastNewLevel = 0;

            Action<int> handler = lvl =>
            {
                levelUpCount++;
                lastNewLevel = lvl;
            };

            GameEvents.OnLevelUp += handler;
            try
            {
                // Nivel 1->2 (180) + 2->3 (415) + 3->4 (720) = 1315. Con 2000 XP queda en Nivel 4 con 685 XP.
                prog.AddExperience(2000);
            }
            finally
            {
                GameEvents.OnLevelUp -= handler;
            }

            Assert.AreEqual(4, prog.CurrentLevel);
            Assert.AreEqual(685, prog.CurrentExperience);
            Assert.AreEqual(1, levelUpCount, "OnLevelUp debe dispararse una sola vez aunque se suban varios niveles juntos.");
            Assert.AreEqual(4, lastNewLevel);
        }

        [Test]
        public void ProgressionManager_SaveAndReload_PreservesLevelAndXP()
        {
            var prog = CreateProgressionManager();
            prog.AddExperience(300); // 180 para nivel 2, sobra 120 XP

            Assert.AreEqual(2, prog.CurrentLevel);
            Assert.AreEqual(120, prog.CurrentExperience);
            Assert.AreEqual(2, mockSave.CurrentSave.level);
            Assert.AreEqual(120, mockSave.CurrentSave.experience);

            // Simular recarga con nueva instancia de ProgressionManager
            UnityEngine.Object.DestroyImmediate(prog.gameObject);
            SetProperty(typeof(ProgressionManager), "Instance", null, null);

            var reloaded = CreateProgressionManager();
            Assert.AreEqual(2, reloaded.CurrentLevel);
            Assert.AreEqual(120, reloaded.CurrentExperience);

            // Simular carga tardia via OnLoadGame
            var lateSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 7,
                experience = 250
            };
            mockSave.CurrentSave = lateSave;
            InvokeMethod(reloaded, "HandleLoadGame", lateSave);

            Assert.AreEqual(7, reloaded.CurrentLevel);
            Assert.AreEqual(250, reloaded.CurrentExperience);
        }

        [Test]
        public void RecipeManager_MultiLevelUp_UnlocksAllIntermediateRecipes()
        {
            var prog = CreateProgressionManager();

            var rmGo = new GameObject("RecipeManager_QA");
            createdObjects.Add(rmGo);
            var rm = rmGo.AddComponent<RecipeManager>();
            SetField(typeof(RecipeManager), "_instance", null, rm);

            var r1 = CreateRecipe("qa_r1", "Receta N1", 1);
            var r2 = CreateRecipe("qa_r2", "Receta N2", 2);
            var r3 = CreateRecipe("qa_r3", "Receta N3", 3);
            var r4 = CreateRecipe("qa_r4", "Receta N4", 4);
            var r5 = CreateRecipe("qa_r5", "Receta N5", 5);
            rm.allRecipes = new List<RecipeSO> { r1, r2, r3, r4, r5 };

            InvokeMethod(rm, "Start");

            Assert.IsTrue(rm.IsRecipeUnlocked("qa_r1"));
            Assert.IsFalse(rm.IsRecipeUnlocked("qa_r2"));
            Assert.IsFalse(rm.IsRecipeUnlocked("qa_r3"));
            Assert.IsFalse(rm.IsRecipeUnlocked("qa_r4"));
            Assert.IsFalse(rm.IsRecipeUnlocked("qa_r5"));

            prog.AddExperience(2000); // Salta de nivel 1 a 4

            Assert.IsTrue(rm.IsRecipeUnlocked("qa_r2"));
            Assert.IsTrue(rm.IsRecipeUnlocked("qa_r3"));
            Assert.IsTrue(rm.IsRecipeUnlocked("qa_r4"));
            Assert.IsFalse(rm.IsRecipeUnlocked("qa_r5"));
        }

        [Test]
        public void BuildUI_Catalog_RespectsUnlockLevel()
        {
            var prog = CreateProgressionManager();

            var containerGo = new GameObject("BuildCatalogContainer");
            createdObjects.Add(containerGo);
            var uiGo = new GameObject("BuildUI_QA");
            createdObjects.Add(uiGo);
            var buildUI = uiGo.AddComponent<BuildUI>();
            buildUI.itemsContainer = containerGo.transform;
            buildUI.currentFilter = BuildUI.BuildFilter.Disponibles;

            var f1 = CreateFurniture("qa_f1", "Mesa N1", 1);
            var f3 = CreateFurniture("qa_f3", "Mesa N3", 3);
            buildUI.catalogItems = new List<FurnitureSO> { f1, f3 };

            buildUI.PopulateCatalog();
            int level1Count = containerGo.transform.childCount;
            Assert.IsNotNull(containerGo.transform.Find("Mesa N1"), "En nivel 1 debe mostrarse el mueble de nivel 1 en Disponibles.");
            Assert.IsNull(containerGo.transform.Find("Mesa N3"), "En nivel 1 no debe mostrarse el mueble de nivel 3 en Disponibles.");

            prog.AddExperience(700); // Nivel 1 (180) + Nivel 2 (415) = 595 -> Nivel 3 con 105 XP
            Assert.AreEqual(3, prog.CurrentLevel);

            buildUI.PopulateCatalog();
            Assert.IsNotNull(containerGo.transform.Find("Mesa N1"), "En nivel 3 debe seguir mostrándose el mueble de nivel 1.");
            Assert.IsNotNull(containerGo.transform.Find("Mesa N3"), "En nivel 3 debe mostrarse el mueble de nivel 3.");
            Assert.Greater(containerGo.transform.childCount, level1Count, "En nivel 3 deben mostrarse más muebles que en nivel 1.");
        }

        [Test]
        public void HUDController_XPBar_DisplaysCorrectLevelAndXP()
        {
            var prog = CreateProgressionManager();

            var hudGo = new GameObject("HUDController_QA");
            createdObjects.Add(hudGo);
            var hud = hudGo.AddComponent<HUDController>();

            var levelGo = new GameObject("LevelText");
            createdObjects.Add(levelGo);
            hud.levelText = levelGo.AddComponent<Text>();

            var sliderGo = new GameObject("XPSlider");
            createdObjects.Add(sliderGo);
            hud.xpSlider = sliderGo.AddComponent<Slider>();

            var xpTextGo = new GameObject("XPText");
            createdObjects.Add(xpTextGo);
            hud.xpText = xpTextGo.AddComponent<Text>();

            InvokeMethod(hud, "RegisterEvents");
            prog.AddExperience(250); // Nivel 2, 70 XP (requerido para nivel 2 = 415)

            Assert.AreEqual("Nivel 2", hud.levelText.text);
            Assert.AreEqual(0f, hud.xpSlider.minValue, 0.001f);
            Assert.AreEqual(415f, hud.xpSlider.maxValue, 0.001f);
            Assert.AreEqual(70f, hud.xpSlider.value, 0.001f);
            Assert.AreEqual("70 / 415 XP", hud.xpText.text);
        }

        [Test]
        public void CustomerManager_Levels1And2_MaxTwoCustomers()
        {
            var prog = CreateProgressionManager();

            var cmGo = new GameObject("CustomerManager_QA");
            createdObjects.Add(cmGo);
            var cm = cmGo.AddComponent<CustomerManager>();
            cm.maxSimultaneousCustomers = 5;

            int limitLv1 = GetProperty<int>(cm, "SpawnLimit");
            Assert.AreEqual(2, limitLv1, "Nivel 1 debe limitar a maximo 2 clientes.");

            prog.AddExperience(180); // Nivel 2
            Assert.AreEqual(2, prog.CurrentLevel);
            int limitLv2 = GetProperty<int>(cm, "SpawnLimit");
            Assert.AreEqual(2, limitLv2, "Nivel 2 debe limitar a maximo 2 clientes.");

            prog.AddExperience(415); // Nivel 3
            Assert.AreEqual(3, prog.CurrentLevel);
            int limitLv3 = GetProperty<int>(cm, "SpawnLimit");
            Assert.AreEqual(5, limitLv3, "Nivel 3+ debe permitir maxSimultaneousCustomers.");
        }

        private ProgressionManager CreateProgressionManager()
        {
            var go = new GameObject("ProgressionManager_QA");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            InvokeMethod(prog, "Awake");
            InvokeMethod(prog, "Start");
            return prog;
        }

        private RecipeSO CreateRecipe(string id, string name, int unlockLevel)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.unlockLevel = unlockLevel;
            r.discoveryMode = RecipeDiscoveryMode.Automatico;
            r.hiddenInV1 = false;
            createdAssets.Add(r);
            return r;
        }

        private FurnitureSO CreateFurniture(string id, string name, int unlockLevel)
        {
            var f = ScriptableObject.CreateInstance<FurnitureSO>();
            f.furnitureID = id;
            f.furnitureName = name;
            f.unlockLevel = unlockLevel;
            createdAssets.Add(f);
            return f;
        }

        private void Cleanup()
        {
            SetProperty(typeof(ProgressionManager), "Instance", null, null);
            SetField(typeof(SaveManager), "_instance", null, null);
            SetField(typeof(RecipeManager), "_instance", null, null);
            SetProperty(typeof(HUDController), "Instance", null, null);
            SetProperty(typeof(CustomerManager), "Instance", null, null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            var flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var method = target.GetType().GetMethod(methodName, flags);
            Assert.IsNotNull(method, $"Metodo {methodName} no encontrado en {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private static void SetField(Type type, string fieldName, object target, object value)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | (target == null ? BindingFlags.Static : BindingFlags.Instance);
            var field = type.GetField(fieldName, flags);
            if (field != null) field.SetValue(target, value);
        }

        private static void SetProperty(Type type, string propName, object target, object value)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | (target == null ? BindingFlags.Static : BindingFlags.Instance);
            var prop = type.GetProperty(propName, flags);
            if (prop != null && prop.CanWrite) prop.SetValue(target, value);
        }

        private static T GetProperty<T>(object target, string propName)
        {
            var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
            var prop = target.GetType().GetProperty(propName, flags);
            Assert.IsNotNull(prop, $"Propiedad {propName} no encontrada en {target.GetType().Name}");
            return (T)prop.GetValue(target);
        }
    }
}
#endif
