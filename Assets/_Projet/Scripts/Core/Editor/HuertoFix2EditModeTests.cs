#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_HUERTO_FIX2")]
    public class HuertoFix2EditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            CleanupScene();
        }

        [TearDown]
        public void TearDown()
        {
            CleanupScene();
        }

        private void CleanupScene()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            DestroyAllOfType<CropPlot>();
            DestroyAllOfType<FarmingManager>();
            DestroyAllOfType<EconomyManager>();
            DestroyAllOfType<SaveManager>();
            DestroyAllOfType<CropSelectionUI>();
            DestroyAllOfType<Canvas>();

            SetSingleton(typeof(FarmingManager), "Instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);
            SetSingleton(typeof(CropSelectionUI), "_instance", null);
        }

        private static void DestroyAllOfType<T>() where T : Component
        {
            var found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(found[i].gameObject);
                }
            }
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + memberName + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró propiedad ni campo '{memberName}' en {type.Name}.");
        }

        private FarmingManager CreateFarmingManager()
        {
            var go = new GameObject("Test_FarmingManager");
            createdObjects.Add(go);
            var fm = go.AddComponent<FarmingManager>();
            SetSingleton(typeof(FarmingManager), "Instance", fm);
            return fm;
        }

        private SaveManager CreateSaveManagerWithHuertoUnlocked()
        {
            var go = new GameObject("Test_SaveManager");
            createdObjects.Add(go);
            var sm = go.AddComponent<SaveManager>();
            sm.CurrentSave = new SaveData
            {
                unlockedExpansions = new List<string> { "exp_crops" },
                cropPlots = new List<CropPlotData>()
            };
            SetSingleton(typeof(SaveManager), "_instance", sm);
            return sm;
        }

        private EconomyManager CreateEconomyManager(int initialCoins)
        {
            var go = new GameObject("Test_EconomyManager");
            createdObjects.Add(go);
            var em = go.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", em);
            var coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            if (coinsField != null) coinsField.SetValue(em, initialCoins);
            return em;
        }

        private CropPlot CreatePlot(string name, int plotIndex, Vector2Int gridPos)
        {
            var go = new GameObject(name);
            createdObjects.Add(go);
            var plot = go.AddComponent<CropPlot>();
            plot.plotIndex = plotIndex;
            plot.gridPosition = gridPos;
            plot.plantRenderer = go.AddComponent<SpriteRenderer>();
            return plot;
        }

        private CropSO CreateCrop(string id, string cropName, int seedCost, float growthSeconds = 60f)
        {
            var crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = id;
            crop.cropName = cropName;
            crop.seedCost = seedCost;
            crop.totalGrowthTimeSeconds = growthSeconds;
            crop.unlockLevel = 1;
            createdObjects.Add(crop);
            return crop;
        }

        [Test]
        public void Requirement1_RegisterPlot_PreservesValidUniqueSceneIndices_AndReassignsMissingOrColliding()
        {
            var fm = CreateFarmingManager();

            int[] sceneOrder = { 5, 3, 1, 4, 0, 2 };
            var registered = new List<CropPlot>();
            for (int i = 0; i < sceneOrder.Length; i++)
            {
                var plot = CreatePlot($"Plot_{sceneOrder[i]}", sceneOrder[i], Vector2Int.zero);
                fm.RegisterPlot(plot);
                registered.Add(plot);
            }

            for (int i = 0; i < sceneOrder.Length; i++)
            {
                Assert.AreEqual(sceneOrder[i], registered[i].plotIndex,
                    "RegisterPlot debe respetar el plotIndex único configurado en la escena.");
            }

            // Si falta (< 0) o colisiona con uno activo, asigna el menor índice libre.
            fm.UnregisterPlot(registered[4]); // libera índice 0
            fm.UnregisterPlot(registered[2]); // libera índice 1

            var missingPlot = CreatePlot("Plot_Missing", -1, Vector2Int.zero);
            fm.RegisterPlot(missingPlot);
            Assert.AreEqual(0, missingPlot.plotIndex, "Un plotIndex < 0 debe recibir el menor índice libre (0).");

            var collidingPlot = CreatePlot("Plot_Colliding", 5, Vector2Int.zero);
            fm.RegisterPlot(collidingPlot);
            Assert.AreEqual(1, collidingPlot.plotIndex, "Un plotIndex en colisión debe recibir el menor índice libre (1).");
        }

        [Test]
        public void Requirement2_RestorePlotFromSave_PrioritizesPlotIndexForRow2AtZeroZero_AndFallsBackToGridForOldSaves()
        {
            var fm = CreateFarmingManager();
            var sm = CreateSaveManagerWithHuertoUnlocked();

            var tomato = CreateCrop("crop_tomate", "Tomate", 50);
            var lettuce = CreateCrop("crop_lechuga", "Lechuga", 40);
            var corn = CreateCrop("crop_choclo", "Choclo", 60);
            fm.allCrops.AddRange(new[] { tomato, lettuce, corn });

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            // Simula las 3 parcelas de fila 2 en 02_Restaurant.unity (plotIndex 3, 4, 5 con gridPosition = 0,0)
            // más un save viejo donde plotIndex 99 no coincide con el plotIndex 0 de escena pero sí con gridX/gridY (8,17).
            sm.CurrentSave.cropPlots.Add(new CropPlotData { plotIndex = 3, gridX = 0, gridY = 0, cropID = "crop_tomate", plantTimestampSeconds = now, isPlanted = true });
            sm.CurrentSave.cropPlots.Add(new CropPlotData { plotIndex = 4, gridX = 0, gridY = 0, cropID = "crop_lechuga", plantTimestampSeconds = now, isPlanted = true });
            sm.CurrentSave.cropPlots.Add(new CropPlotData { plotIndex = 5, gridX = 0, gridY = 0, cropID = "crop_choclo", plantTimestampSeconds = now, isPlanted = true });
            sm.CurrentSave.cropPlots.Add(new CropPlotData { plotIndex = 99, gridX = 8, gridY = 17, cropID = "crop_tomate", plantTimestampSeconds = now, isPlanted = true });

            var plot3 = CreatePlot("CropPlot_West_Row2_1", 3, Vector2Int.zero);
            var plot4 = CreatePlot("CropPlot_West_Row2_2", 4, Vector2Int.zero);
            var plot5 = CreatePlot("CropPlot_West_Row2_3", 5, Vector2Int.zero);
            var oldSavePlot = CreatePlot("CropPlot_Legacy", 0, new Vector2Int(8, 17));

            // Registrar en orden inverso para verificar independencia del orden de Start().
            fm.RegisterPlot(plot5);
            fm.RegisterPlot(plot4);
            fm.RegisterPlot(plot3);
            fm.RegisterPlot(oldSavePlot);

            Assert.AreEqual(tomato, plot3.plantedCrop, "Parcela 3 debe restaurar su propio cultivo por plotIndex.");
            Assert.AreEqual(lettuce, plot4.plantedCrop, "Parcela 4 debe restaurar su propio cultivo por plotIndex.");
            Assert.AreEqual(corn, plot5.plantedCrop, "Parcela 5 debe restaurar su propio cultivo por plotIndex.");
            Assert.AreEqual(tomato, oldSavePlot.plantedCrop, "Save viejo sin coincidencia de plotIndex debe usar respaldo gridX/gridY.");
        }

        [Test]
        public void Requirement3_FallbackPlantingWithoutCropSelectionUI_ChargesSeedCostOnce_AndBlocksWhenInsufficient()
        {
            var fm = CreateFarmingManager();
            var sm = CreateSaveManagerWithHuertoUnlocked();
            var em = CreateEconomyManager(150);

            var crop = CreateCrop("crop_tomate", "Tomate", 100);
            fm.allCrops.Add(crop);
            fm.selectedCrop = crop;

            // Sin CropSelectionUI en escena, OnInteract debe usar la ruta de respaldo sin auto-crear modal.
            Assert.IsNull(UnityEngine.Object.FindAnyObjectByType<CropSelectionUI>(FindObjectsInactive.Include), "La prueba requiere que no exista CropSelectionUI activo.");

            var plot1 = CreatePlot("Plot_Fallback_1", 0, Vector2Int.zero);
            fm.RegisterPlot(plot1);
            plot1.OnInteract();

            Assert.AreEqual(PlotState.Growing, plot1.currentState, "La ruta de respaldo debe sembrar cuando alcanza el saldo.");
            Assert.AreEqual(crop, plot1.plantedCrop);
            Assert.AreEqual(50, em.Coins, "La ruta de respaldo debe cobrar seedCost exactamente una vez.");
            Assert.AreEqual(CoinSpendSource.Siembra, em.LastSpendSource);

            // Con 50 CLP (< 100), no debe sembrar ni descontar.
            var plot2 = CreatePlot("Plot_Fallback_2", 1, new Vector2Int(1, 0));
            fm.RegisterPlot(plot2);
            plot2.OnInteract();

            Assert.AreEqual(PlotState.Empty, plot2.currentState, "Sin saldo suficiente no debe sembrar en la ruta de respaldo.");
            Assert.AreEqual(50, em.Coins, "No debe descontar monedas cuando el saldo es insuficiente.");
        }

        [Test]
        public void Requirement3_CropSelectionUIPlanting_ChargesSeedCostOnce_NotTwice()
        {
            var fm = CreateFarmingManager();
            var sm = CreateSaveManagerWithHuertoUnlocked();
            var em = CreateEconomyManager(250);

            var crop = CreateCrop("crop_choclo", "Choclo", 100);
            fm.allCrops.Add(crop);

            var canvasGO = new GameObject("Test_Canvas", typeof(Canvas), typeof(GraphicRaycaster));
            createdObjects.Add(canvasGO);
            var uiGO = new GameObject("Test_CropSelectionUI", typeof(RectTransform), typeof(CropSelectionUI));
            uiGO.transform.SetParent(canvasGO.transform, false);
            var ui = uiGO.GetComponent<CropSelectionUI>();
            SetSingleton(typeof(CropSelectionUI), "_instance", ui);

            var plot = CreatePlot("Plot_UI", 0, Vector2Int.zero);
            fm.RegisterPlot(plot);

            ui.OpenForPlot(plot);
            Transform plantBtnTransform = ui.cropsContainer.Find($"Card_{crop.cropID}/PlantButton");
            Assert.IsNotNull(plantBtnTransform, "Debe generarse la tarjeta con PlantButton en CropSelectionUI.");

            Button plantBtn = plantBtnTransform.GetComponent<Button>();
            plantBtn.onClick.Invoke();

            Assert.AreEqual(PlotState.Growing, plot.currentState);
            Assert.AreEqual(crop, plot.plantedCrop);
            Assert.AreEqual(150, em.Coins, "Sembrar desde CropSelectionUI debe cobrar seedCost una sola vez (250 - 100 = 150).");
            Assert.AreEqual(CoinSpendSource.Siembra, em.LastSpendSource);
        }
    }
}
#endif
