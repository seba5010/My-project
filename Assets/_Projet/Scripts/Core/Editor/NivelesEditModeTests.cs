#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_L4_12_QA_NIVELES")]
    public class NivelesEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
            public override void RequestSaveSoon(string motivo) { isSaveDirty = true; }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();
            var saveGo = new GameObject("MockSaveManager_NivelesQA");
            createdObjects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                experience = 0,
                coins = 1000,
                reputation = 10,
                gameDay = 1,
                currentDay = 1
            };
            SetField(typeof(SaveManager), "_instance", null, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Cleanup();
            }
            finally
            {
                SetField(typeof(SaveManager), "_instance", null, null);
                SetProperty(typeof(ProgressionManager), "Instance", null, null);
                SetField(typeof(EconomyManager), "_instance", null, null);
                SetField(typeof(RecipeManager), "_instance", null, null);
                SetProperty(typeof(LevelUpModalUI), "Instance", null, null);
                SetProperty(typeof(HUDController), "Instance", null, null);
                SetField(typeof(BuildUI), "_instance", null, null);
                SetField(typeof(CookStationUI), "_instance", null, null);
            }
        }

        [Test]
        public void CustomerPayment_AwardsExperienceOncePerCustomerVisit()
        {
            var prog = CreateProgressionManager();
            var econ = CreateEconomyManager();

            var recipe = CreateRecipe("qa_xp_recipe", "Completo QA", 1, xpReward: 45, sellPrice: 2000);
            var customerGo = new GameObject("Customer_NivelesQA");
            createdObjects.Add(customerGo);
            var customer = customerGo.AddComponent<CustomerController>();
            customer.orderedDish = recipe;
            customer.maxPatience = 60f;
            customer.currentPatience = 60f;

            object[] args1 = { false, 0f };
            bool firstPaid = (bool)InvokeMethod(customer, "TryPayForMeal", args1);
            object[] args2 = { false, 0f };
            bool secondPaid = (bool)InvokeMethod(customer, "TryPayForMeal", args2);

            Assert.IsTrue(firstPaid);
            Assert.IsFalse(secondPaid, "El mismo cliente no debe pagar ni otorgar XP dos veces en la misma visita.");
            Assert.AreEqual(45, prog.CurrentExperience);
            Assert.NotNull(econ);
        }

        [Test]
        public void MultiLevelJump_PreservesIntermediateUnlocks_AndModalShowsCoherentSummary()
        {
            var prog = CreateProgressionManager();
            var econ = CreateEconomyManager();
            var rm = CreateRecipeManager();

            var r1 = CreateRecipe("qa_lvl_1", "Pan N1", 1);
            var r2 = CreateRecipe("qa_lvl_2", "Cazuela N2", 2);
            var r3 = CreateRecipe("qa_lvl_3", "Empanada N3", 3);
            rm.allRecipes = new List<RecipeSO> { r1, r2, r3 };
            InvokeMethod(rm, "Start");

            var canvasGo = new GameObject("Canvas_MultiLvlQA", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);
            var modalGo = new GameObject("LevelUpModal_MultiLvlQA", typeof(RectTransform), typeof(Image));
            createdObjects.Add(modalGo);
            modalGo.transform.SetParent(canvasGo.transform, false);

            var modal = modalGo.AddComponent<LevelUpModalUI>();
            modal.panelRoot = modalGo;
            modal.levelNumberText = CreateText("Level", modalGo.transform);
            modal.rewardText = CreateText("Reward", modalGo.transform);
            modal.descriptionText = CreateText("Desc", modalGo.transform);
            SetProperty(typeof(LevelUpModalUI), "Instance", null, modal);

            // Suscribir manualmente porque Awake en EditMode no se ejecuta con AddComponent si está inactivo,
            // pero aquí el GO está activo; aseguramos suscripción idempotente.
            GameEvents.OnLevelUp -= modal.HandleLevelUp;
            GameEvents.OnLevelUp += modal.HandleLevelUp;
            try
            {
                // Nivel 1 requiere 180, Nivel 2 requiere 415 => 600 XP sube de 1 a 3 de golpe
                prog.AddExperience(600);
            }
            finally
            {
                GameEvents.OnLevelUp -= modal.HandleLevelUp;
            }

            Assert.AreEqual(3, prog.CurrentLevel);
            Assert.IsTrue(rm.IsRecipeUnlocked("qa_lvl_2"), "No debe perderse el desbloqueo del nivel intermedio 2.");
            Assert.IsTrue(rm.IsRecipeUnlocked("qa_lvl_3"), "Debe desbloquearse la receta del nivel 3.");

            modal.ApplyPendingDescription();
            StringAssert.Contains("2–3", modal.levelNumberText.text);
            StringAssert.Contains("25.000", modal.rewardText.text, "Debe reflejar la suma total (10.000 + 15.000).");
            StringAssert.Contains("Cazuela N2", modal.descriptionText.text, "Debe incluir la receta intermedia del nivel 2.");
            Assert.AreEqual(1000 + 10000 + 15000, econ.Coins);
        }

        [Test]
        public void BuildUI_OpenCatalog_RefreshesFurnitureImmediatelyOnLevelUp()
        {
            var prog = CreateProgressionManager();

            var canvasGo = new GameObject("Canvas_BuildUIQA", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);
            var panelGo = new GameObject("BuildPanel_QA", typeof(RectTransform), typeof(Image));
            createdObjects.Add(panelGo);
            panelGo.transform.SetParent(canvasGo.transform, false);

            var containerGo = new GameObject("ItemsContainer_QA", typeof(RectTransform));
            createdObjects.Add(containerGo);
            containerGo.transform.SetParent(panelGo.transform, false);

            var buildUI = panelGo.AddComponent<BuildUI>();
            buildUI.panelRoot = panelGo;
            buildUI.itemsContainer = containerGo.transform;
            buildUI.currentFilter = BuildUI.BuildFilter.Disponibles;
            SetField(typeof(BuildUI), "_instance", null, buildUI);

            var furn1 = CreateFurniture("qa_furn_1", "Mesa N1", 1);
            var furn2 = CreateFurniture("qa_furn_2", "Horno N2", 2);
            buildUI.catalogItems = new List<FurnitureSO> { furn1, furn2 };

            InvokeMethod(buildUI, "OnEnable");
            buildUI.PopulateCatalog();
            Assert.IsNotNull(containerGo.transform.Find("Mesa N1"), "En nivel 1 debe mostrarse el mueble de nivel 1.");
            Assert.IsNull(containerGo.transform.Find("Horno N2"), "En nivel 1 no debe mostrarse el mueble de nivel 2.");

            try
            {
                prog.AddExperience(180); // Sube a nivel 2
            }
            finally
            {
                InvokeMethod(buildUI, "OnDisable");
            }

            Assert.AreEqual(2, prog.CurrentLevel);
            Assert.IsNotNull(containerGo.transform.Find("Mesa N1"));
            Assert.IsNotNull(containerGo.transform.Find("Horno N2"), "El catálogo abierto debe refrescarse al subir de nivel sin reiniciar.");
        }

        [Test]
        public void CookStationUI_OpenStation_UnlocksNewRecipeOnLevelUpWithoutReopening()
        {
            var prog = CreateProgressionManager();
            var rm = CreateRecipeManager();

            var r1 = CreateRecipe("qa_cook_1", "Té N1", 1);
            var r2 = CreateRecipe("qa_cook_2", "Guiso N2", 2);
            rm.allRecipes = new List<RecipeSO> { r1, r2 };
            InvokeMethod(rm, "Start");

            var stationGo = new GameObject("Station_CookQA");
            createdObjects.Add(stationGo);
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;

            var uiGo = new GameObject("CookStationUI_QA", typeof(RectTransform));
            createdObjects.Add(uiGo);
            var cookUI = uiGo.AddComponent<CookStationUI>();
            SetField(typeof(CookStationUI), "_instance", null, cookUI);

            // Configurar estado mínimo de estación abierta para probar Update() tras OnLevelUp
            SetField(typeof(CookStationUI), "targetStation", cookUI, station);
            SetField(typeof(CookStationUI), "menuSource", cookUI, new List<RecipeSO> { r1, r2 });
            var viewGo = new GameObject("View_QA", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            createdObjects.Add(viewGo);
            var stripGo = new GameObject("Strip_QA", typeof(RectTransform), typeof(ScrollRect));
            createdObjects.Add(stripGo);
            var contentGo = new GameObject("StripContent_QA", typeof(RectTransform));
            createdObjects.Add(contentGo);
            contentGo.transform.SetParent(stripGo.transform, false);
            var scroll = stripGo.GetComponent<ScrollRect>();
            scroll.content = contentGo.GetComponent<RectTransform>();

            SetField(typeof(CookStationUI), "view", cookUI, viewGo);
            SetField(typeof(CookStationUI), "strip", cookUI, scroll);
            SetField(typeof(CookStationUI), "stripContent", cookUI, contentGo.transform);
            SetField(typeof(CookStationUI), "ingredients", cookUI, new GameObject("Ing_QA", typeof(RectTransform)).transform);
            SetField(typeof(CookStationUI), "recipeDetail", cookUI, new GameObject("Det_QA", typeof(RectTransform)).transform);
            SetField(typeof(CookStationUI), "guideText", cookUI, CreateText("Guide", viewGo.transform));
            SetField(typeof(CookStationUI), "clock", cookUI, CreateText("Clock", viewGo.transform));
            SetField(typeof(CookStationUI), "selectionText", cookUI, CreateText("Sel", viewGo.transform));
            var dishImgGo = new GameObject("DishImg", typeof(RectTransform), typeof(Image));
            dishImgGo.transform.SetParent(viewGo.transform, false);
            SetField(typeof(CookStationUI), "dishImage", cookUI, dishImgGo.GetComponent<Image>());
            var startBtnGo = new GameObject("StartBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            startBtnGo.transform.SetParent(viewGo.transform, false);
            SetField(typeof(CookStationUI), "start", cookUI, startBtnGo.GetComponent<Button>());
            SetField(typeof(CookStationUI), "startLabel", cookUI, CreateText("StartLbl", startBtnGo.transform));
            var mobileRootGo = new GameObject("MobileRoot", typeof(RectTransform));
            mobileRootGo.transform.SetParent(viewGo.transform, false);
            mobileRootGo.SetActive(false);
            SetField(typeof(CookStationUI), "mobileRoot", cookUI, mobileRootGo.GetComponent<RectTransform>());
            var artboardGo = new GameObject("Artboard", typeof(RectTransform));
            artboardGo.transform.SetParent(viewGo.transform, false);
            SetField(typeof(CookStationUI), "artboard", cookUI, artboardGo.GetComponent<RectTransform>());
            SetField(typeof(CookStationUI), "_lastFitSafeArea", cookUI, Screen.safeArea);
            SetField(typeof(CookStationUI), "_lastFitScreenWidth", cookUI, Screen.width);
            SetField(typeof(CookStationUI), "_lastFitScreenHeight", cookUI, Screen.height);
            SetField(typeof(CookStationUI), "_lastFitScaleFactor", cookUI, viewGo.GetComponent<Canvas>().scaleFactor);

            InvokeMethod(cookUI, "OnEnable");
            try
            {
                InvokeMethod(cookUI, "SortMenu");
                InvokeMethod(cookUI, "BuildStripItems", new object[] { null });
                Assert.IsNotNull(contentGo.transform.Find("RecipeBlocked_qa_cook_2"), "Inicialmente la receta N2 debe estar bloqueada.");

                prog.AddExperience(180); // Sube a nivel 2 -> LevelChanged marca refreshPending = true
                InvokeMethod(cookUI, "Update");

                Assert.IsNotNull(contentGo.transform.Find("Recipe_qa_cook_2"), "Al subir de nivel, la receta debe desbloquearse en la tira sin reabrir la estación.");
                Assert.IsNull(contentGo.transform.Find("RecipeBlocked_qa_cook_2"));
            }
            finally
            {
                InvokeMethod(cookUI, "OnDisable");
            }
        }

        [Test]
        public void HUD_XPBar_UpdatesOnSaveLoad_AndShowsMaxAtLevel50()
        {
            var prog = CreateProgressionManager();

            var hudGo = new GameObject("HUD_NivelesQA", typeof(RectTransform));
            createdObjects.Add(hudGo);
            var hud = hudGo.AddComponent<HUDController>();
            hud.levelText = CreateText("Lvl", hudGo.transform);
            hud.xpText = CreateText("XP", hudGo.transform);
            var sliderGo = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(hudGo.transform, false);
            hud.xpSlider = sliderGo.GetComponent<Slider>();
            SetProperty(typeof(HUDController), "Instance", null, hud);

            InvokeMethod(hud, "RegisterEvents");
            try
            {
                var loadedSave = new SaveData { level = 4, experience = 250 };
                InvokeMethod(prog, "HydrateFromSave", new object[] { loadedSave });

                int req4 = prog.GetExperienceRequiredForLevel(4);
                Assert.AreEqual("Nivel 4", hud.levelText.text);
                Assert.AreEqual(req4, (int)hud.xpSlider.maxValue);
                Assert.AreEqual(250, (int)hud.xpSlider.value);
                Assert.AreEqual($"250 / {req4} XP", hud.xpText.text);

                var maxSave = new SaveData { level = ProgressionManager.MaxLevel, experience = 99999 };
                InvokeMethod(prog, "HydrateFromSave", new object[] { maxSave });

                Assert.AreEqual("Nivel 50", hud.levelText.text);
                Assert.AreEqual(1f, hud.xpSlider.value);
                Assert.AreEqual("NIVEL MÁX.", hud.xpText.text);
            }
            finally
            {
                InvokeMethod(hud, "OnDestroy");
            }
        }

        [Test]
        public void MaxLevel50_DoesNotAddMoreXP_AndDoesNotOverflow()
        {
            var prog = CreateProgressionManager();
            var maxSave = new SaveData { level = 49, experience = 0 };
            InvokeMethod(prog, "HydrateFromSave", new object[] { maxSave });

            prog.AddExperience(int.MaxValue);

            Assert.AreEqual(ProgressionManager.MaxLevel, prog.CurrentLevel);
            Assert.AreEqual(0, prog.CurrentExperience, "Al alcanzar el nivel 50 la XP restante debe quedar en 0 y sin desbordamiento.");

            int xpEvents = 0;
            int levelUpEvents = 0;
            Action<int, int> onXp = (_, __) => xpEvents++;
            Action<int> onLvl = _ => levelUpEvents++;
            GameEvents.OnExperienceChanged += onXp;
            GameEvents.OnLevelUp += onLvl;
            try
            {
                prog.AddExperience(500);
            }
            finally
            {
                GameEvents.OnExperienceChanged -= onXp;
                GameEvents.OnLevelUp -= onLvl;
            }

            Assert.AreEqual(ProgressionManager.MaxLevel, prog.CurrentLevel);
            Assert.AreEqual(0, prog.CurrentExperience, "En nivel 50 no debe seguir sumando XP.");
            Assert.AreEqual(0, xpEvents);
            Assert.AreEqual(0, levelUpEvents);
        }

        [Test]
        public void ReloadSave_DoesNotAwardLevelUpRewardsTwice()
        {
            var prog = CreateProgressionManager();
            var econ = CreateEconomyManager();

            var modalGo = new GameObject("Modal_ReloadQA", typeof(RectTransform));
            createdObjects.Add(modalGo);
            var modal = modalGo.AddComponent<LevelUpModalUI>();
            modal.panelRoot = modalGo;
            GameEvents.OnLevelUp -= modal.HandleLevelUp;
            GameEvents.OnLevelUp += modal.HandleLevelUp;

            int levelUpCount = 0;
            Action<int> onLvl = _ => levelUpCount++;
            GameEvents.OnLevelUp += onLvl;
            try
            {
                var save = new SaveData { level = 5, experience = 120, coins = 30000 };
                mockSave.CurrentSave = save;
                InvokeMethod(prog, "HandleLoadGame", new object[] { save });
                InvokeMethod(econ, "HandleSaveLoaded", new object[] { save });

                // Segunda recarga del mismo save
                InvokeMethod(prog, "HandleLoadGame", new object[] { save });
                InvokeMethod(econ, "HandleSaveLoaded", new object[] { save });
            }
            finally
            {
                GameEvents.OnLevelUp -= modal.HandleLevelUp;
                GameEvents.OnLevelUp -= onLvl;
            }

            Assert.AreEqual(0, levelUpCount, "Recargar el save no debe disparar OnLevelUp.");
            Assert.AreEqual(30000, econ.Coins, "Recargar el save no debe entregar bonificaciones de nivel otra vez.");
        }

        private ProgressionManager CreateProgressionManager()
        {
            var go = new GameObject("ProgressionManager_NivelesQA");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            SetProperty(typeof(ProgressionManager), "Instance", null, prog);
            return prog;
        }

        private EconomyManager CreateEconomyManager()
        {
            var go = new GameObject("EconomyManager_NivelesQA");
            createdObjects.Add(go);
            var econ = go.AddComponent<EconomyManager>();
            SetField(typeof(EconomyManager), "_instance", null, econ);
            SetField(typeof(EconomyManager), "coins", econ, 1000);
            return econ;
        }

        private RecipeManager CreateRecipeManager()
        {
            var go = new GameObject("RecipeManager_NivelesQA");
            createdObjects.Add(go);
            var rm = go.AddComponent<RecipeManager>();
            SetField(typeof(RecipeManager), "_instance", null, rm);
            return rm;
        }

        private RecipeSO CreateRecipe(string id, string name, int unlockLevel, int xpReward = 20, int sellPrice = 1000)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.unlockLevel = unlockLevel;
            r.experienceReward = xpReward;
            r.sellPrice = sellPrice;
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
            f.cost = 500;
            f.category = FurnitureCategory.Mesa;
            createdAssets.Add(f);
            return f;
        }

        private Text CreateText(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            createdObjects.Add(go);
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private void Cleanup()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            createdAssets.Clear();
        }

        private static object InvokeMethod(object target, string methodName, object[] args = null)
        {
            Type type = target.GetType();
            while (type != null)
            {
                var method = type.GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
                if (method != null) return method.Invoke(target, args);
                type = type.BaseType;
            }
            Assert.Fail($"No se encontró el método {methodName} en {target.GetType().Name}.");
            return null;
        }

        private static void SetField(Type type, string fieldName, object target, object value)
        {
            Type current = type;
            while (current != null)
            {
                var field = current.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                current = current.BaseType;
            }
            Assert.Fail($"No se encontró el campo {fieldName} en {type.Name}.");
        }

        private static void SetProperty(Type type, string propName, object target, object value)
        {
            Type current = type;
            while (current != null)
            {
                var prop = current.GetProperty(propName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (prop != null)
                {
                    var setter = prop.GetSetMethod(true);
                    if (setter != null)
                    {
                        setter.Invoke(target, new[] { value });
                        return;
                    }
                }
                current = current.BaseType;
            }
            Assert.Fail($"No se encontró la propiedad {propName} en {type.Name}.");
        }
    }
}
#endif
