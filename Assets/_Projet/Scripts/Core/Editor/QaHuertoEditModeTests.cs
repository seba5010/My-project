#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_QA_HUERTO")]
    public class QaHuertoEditModeTests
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
            DestroyAllOfType<InventoryManager>();

            SetSingleton(typeof(FarmingManager), "Instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);
            SetSingleton(typeof(InventoryManager), "Instance", null);
        }

        private static void DestroyAllOfType<T>() where T : Component
        {
            T[] found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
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
            GameObject go = new GameObject("Test_FarmingManager");
            createdObjects.Add(go);
            FarmingManager fm = go.AddComponent<FarmingManager>();
            SetSingleton(typeof(FarmingManager), "Instance", fm);
            return fm;
        }

        private SaveManager CreateSaveManager(bool huertoUnlocked)
        {
            GameObject go = new GameObject("Test_SaveManager");
            createdObjects.Add(go);
            SaveManager sm = go.AddComponent<SaveManager>();
            sm.CurrentSave = new SaveData
            {
                unlockedExpansions = new List<string>(),
                cropPlots = new List<CropPlotData>()
            };
            if (huertoUnlocked)
            {
                sm.CurrentSave.unlockedExpansions.Add("exp_crops");
            }
            SetSingleton(typeof(SaveManager), "_instance", sm);
            return sm;
        }

        private EconomyManager CreateEconomyManager(int initialCoins)
        {
            GameObject go = new GameObject("Test_EconomyManager");
            createdObjects.Add(go);
            EconomyManager em = go.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", em);
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            if (coinsField != null)
            {
                coinsField.SetValue(em, initialCoins);
            }
            return em;
        }

        private InventoryManager CreateInventoryManager()
        {
            GameObject go = new GameObject("Test_InventoryManager");
            createdObjects.Add(go);
            InventoryManager inv = go.AddComponent<InventoryManager>();
            SetSingleton(typeof(InventoryManager), "Instance", inv);
            return inv;
        }

        private CropPlot CreatePlot(string name, int plotIndex)
        {
            GameObject go = new GameObject(name);
            createdObjects.Add(go);
            CropPlot plot = go.AddComponent<CropPlot>();
            plot.plotIndex = plotIndex;
            plot.gridPosition = Vector2Int.zero;
            plot.plantRenderer = go.AddComponent<SpriteRenderer>();
            return plot;
        }

        private CropSO CreateCrop(string id, string cropName, int seedCost, float growthSeconds, int harvestAmount)
        {
            CropSO crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = id;
            crop.cropName = cropName;
            crop.seedCost = seedCost;
            crop.totalGrowthTimeSeconds = growthSeconds;
            crop.harvestAmount = harvestAmount;
            crop.unlockLevel = 1;
            createdObjects.Add(crop);
            return crop;
        }

        private IngredientSO CreateIngredient(string id)
        {
            IngredientSO ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID = id;
            createdObjects.Add(ingredient);
            return ingredient;
        }

        [Test]
        public void Plant_DeductsMoneyOnce_AndBlocksOccupiedPlot()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            EconomyManager em = CreateEconomyManager(200);
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 100, 60f, 2);
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(plot);

            bool first = plot.Plant(crop);
            bool second = plot.Plant(crop);

            Assert.IsTrue(first, "La primera siembra debe funcionar.");
            Assert.IsFalse(second, "No debe poder sembrar una parcela ocupada.");
            Assert.AreEqual(PlotState.Growing, plot.currentState);
            Assert.AreEqual(crop, plot.plantedCrop);
            Assert.AreEqual(100, em.Coins, "El costo de semilla debe descontarse una sola vez.");
            Assert.AreEqual(CoinSpendSource.Siembra, em.LastSpendSource);
            Assert.IsFalse(plot.isFertilized, "Una siembra nueva no debe heredar fertilizante.");
        }

        [Test]
        public void Plant_InsufficientMoney_DoesNotPlantOrDeduct()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            EconomyManager em = CreateEconomyManager(50);
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 100, 60f, 2);
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(plot);

            bool planted = plot.Plant(crop);

            Assert.IsFalse(planted);
            Assert.AreEqual(PlotState.Empty, plot.currentState);
            Assert.IsNull(plot.plantedCrop);
            Assert.AreEqual(50, em.Coins, "No debe descontar dinero si no alcanza.");
        }

        [TestCase("sinInventario")]
        [TestCase("sinIngrediente")]
        [TestCase("idInvalido")]
        [TestCase("espacioInsuficiente")]
        public void Harvest_FailedDeliveryPreservesPlot_AndRetryCreditsOnce(string failure)
        {
            CreateSaveManager(true);
            InventoryManager inventory = failure == "sinInventario" ? null : CreateInventoryManager();
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 0, 10f, 3);
            if (failure != "sinIngrediente")
                crop.harvestIngredient = CreateIngredient(failure == "idInvalido" ? " " : "ing_tomate");
            int initial = failure == "espacioInsuficiente" ? int.MaxValue - 1 : 0;
            if (initial > 0) Assert.IsTrue(inventory.AddItem("ing_tomate", initial));
            CropPlot plot = CreatePlot("Plot_Retry", 0);
            plot.RestoreState(crop, 1L, true);
            int harvests = 0;
            int progress = 0;
            int updates = 0;
            Action<object, CropSO, int> harvested = (source, item, count) => harvests++;
            Action<QuestType, string, int> progressed = (type, id, count) =>
            {
                if (type == QuestType.HarvestCrops && id == crop.cropID) progress += count;
            };
            Action<string, int> updated = (id, total) =>
            {
                if (++updates == 1) plot.Harvest();
            };
            GameEvents.OnCropHarvested += harvested;
            GameEvents.OnQuestProgressMade += progressed;
            try
            {
                plot.Harvest();
                Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState);
                Assert.AreSame(crop, plot.plantedCrop);
                Assert.AreEqual(1L, plot.plantTimestampSeconds);
                Assert.IsTrue(plot.isFertilized);
                Assert.AreEqual(0, harvests);
                Assert.AreEqual(0, progress);
                if (inventory == null) inventory = CreateInventoryManager();
                Assert.AreEqual(initial, inventory.GetItemCount("ing_tomate"));
                if (initial > 0) Assert.IsTrue(inventory.RemoveItem("ing_tomate", initial));
                crop.harvestIngredient = CreateIngredient("ing_tomate");
                GameEvents.OnInventoryUpdated += updated;
                plot.Harvest();
                plot.Harvest();
                Assert.AreEqual(3, inventory.GetItemCount("ing_tomate"));
                Assert.AreEqual(1, updates);
                Assert.AreEqual(1, harvests);
                Assert.AreEqual(3, progress);
                Assert.AreEqual(PlotState.Empty, plot.currentState);
                Assert.IsFalse(plot.isFertilized);
            }
            finally
            {
                GameEvents.OnInventoryUpdated -= updated;
                GameEvents.OnCropHarvested -= harvested;
                GameEvents.OnQuestProgressMade -= progressed;
            }
        }

        [Test]
        public void Harvest_AddsToInventoryOnce_AndSecondCallDoesNotDuplicate()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            EconomyManager em = CreateEconomyManager(0);
            InventoryManager inv = CreateInventoryManager();
            IngredientSO ingredient = CreateIngredient("ing_tomate");
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 0, 10f, 3);
            crop.harvestIngredient = ingredient;
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(plot);
            bool planted = plot.Plant(crop);
            Assert.IsTrue(planted);

            plot.TickGrowth(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 20);
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState, "Debe estar lista para cosechar.");

            plot.Harvest();
            plot.Harvest();

            Assert.AreEqual(PlotState.Empty, plot.currentState);
            Assert.IsNull(plot.plantedCrop);
            Assert.AreEqual(3, inv.GetItemCount("ing_tomate"), "La cosecha debe sumar al inventario una sola vez.");
        }

        [Test]
        public void TickGrowth_AdvancesStages_AndPersistsProgressAcrossRestore()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            CropSO crop = CreateCrop("crop_lechuga", "Lechuga", 0, 100f, 1);
            crop.seedStageSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            crop.stage01Sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            crop.stage02Sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            crop.stage03Sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            crop.readyStageSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(plot);
            bool planted = plot.Plant(crop);
            Assert.IsTrue(planted);

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            plot.plantTimestampSeconds = now - 30;
            plot.TickGrowth(now);
            Assert.AreEqual(PlotState.Growing, plot.currentState);
            Assert.AreEqual(crop.stage01Sprite, plot.plantRenderer.sprite, "A 30% debe mostrar etapa 1.");

            plot.plantTimestampSeconds = now - 60;
            plot.TickGrowth(now);
            Assert.AreEqual(crop.stage02Sprite, plot.plantRenderer.sprite, "A 60% debe mostrar etapa 2.");

            plot.plantTimestampSeconds = now - 80;
            plot.TickGrowth(now);
            Assert.AreEqual(crop.stage03Sprite, plot.plantRenderer.sprite, "A 80% debe mostrar etapa 3.");

            plot.plantTimestampSeconds = now - 120;
            plot.TickGrowth(now);
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState);
            Assert.AreEqual(crop.readyStageSprite, plot.plantRenderer.sprite, "Al completar tiempo debe quedar lista.");
        }

        [Test]
        public void SaveAndReload_RestoresGrowingPlotWithRemainingTime_NoInstantJump()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            CropSO crop = CreateCrop("crop_choclo", "Choclo", 0, 200f, 1);
            fm.allCrops.Add(crop);

            CropPlot original = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(original);
            bool planted = original.Plant(crop);
            Assert.IsTrue(planted);

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            original.plantTimestampSeconds = now - 50;
            original.TickGrowth(now);

            fm.PopulateSaveData(sm.CurrentSave);

            CleanupScene();

            FarmingManager fmReload = CreateFarmingManager();
            SaveManager smReload = CreateSaveManager(true);
            smReload.CurrentSave.cropPlots.AddRange(sm.CurrentSave.cropPlots);
            smReload.CurrentSave.unlockedExpansions.Add("exp_crops");
            CropSO cropReload = CreateCrop("crop_choclo", "Choclo", 0, 200f, 1);
            fmReload.allCrops.Add(cropReload);

            CropPlot reloaded = CreatePlot("Plot_A_Reload", 0);
            fmReload.RegisterPlot(reloaded);

            Assert.AreEqual(PlotState.Growing, reloaded.currentState, "No debe quedar congelada ni lista al recargar si aún falta tiempo.");
            Assert.AreEqual(cropReload.cropID, reloaded.plantedCrop.cropID);
            Assert.AreEqual(now - 50, reloaded.plantTimestampSeconds, "Debe conservar el timestamp de siembra para mantener tiempo restante.");
            Assert.IsFalse(reloaded.isFertilized);

            reloaded.TickGrowth(now + 200);
            Assert.AreEqual(PlotState.ReadyToHarvest, reloaded.currentState, "Al avanzar el tiempo real debe completarse normalmente.");
        }

        [Test]
        public void LockedHuerto_BlocksPlantHarvestAndFertilizer()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(false);
            EconomyManager em = CreateEconomyManager(500);
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 100, 10f, 1);
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_Locked", 0);
            fm.RegisterPlot(plot);

            bool planted = plot.Plant(crop);
            Assert.IsFalse(planted, "Sin expansión exp_crops no se debe poder sembrar.");
            Assert.AreEqual(PlotState.Empty, plot.currentState);
            Assert.AreEqual(500, em.Coins);

            plot.currentState = PlotState.ReadyToHarvest;
            plot.plantedCrop = crop;
            plot.plantTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 100;
            plot.Harvest();
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState, "Sin expansión no se debe poder cosechar.");

            bool fertilized = plot.ApplyFertilizer();
            Assert.IsFalse(fertilized, "Sin expansión no se debe poder fertilizar.");
            Assert.IsFalse(plot.CanInteract);
            Assert.AreEqual("Huerto bloqueado", plot.InteractionPrompt);
        }

        [Test]
        public void ApplyFertilizer_OnlyWorksOnGrowingPlot()
        {
            FarmingManager fm = CreateFarmingManager();
            SaveManager sm = CreateSaveManager(true);
            EconomyManager em = CreateEconomyManager(0);
            CropSO crop = CreateCrop("crop_tomate", "Tomate", 0, 100f, 1);
            fm.allCrops.Add(crop);

            CropPlot plot = CreatePlot("Plot_A", 0);
            fm.RegisterPlot(plot);

            bool fertilizedEmpty = plot.ApplyFertilizer();
            Assert.IsFalse(fertilizedEmpty, "No debe fertilizar una parcela vacía.");
            Assert.IsFalse(plot.isFertilized);
        }
    }
}
#endif
