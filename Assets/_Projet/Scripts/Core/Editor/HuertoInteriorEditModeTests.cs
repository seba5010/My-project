#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_HUERTO_INTERIOR: auditoría EditMode de la expansión Huerto (exp_crops) en 02_Restaurant
    /// según R37 y la decisión del horno a leña (station_horno):
    /// a) Bloqueo de siembra, cosecha y paso antes de comprar exp_crops.
    /// b) Habilitación de las 6 parcelas (0..5 en grilla 3x2) sin duplicarlas al recargar.
    /// c) Persistencia y carga por índice (cultivo, tiempo restante) sin salto temporal ni valores negativos.
    /// d) Cosecha ingresa al inventario con el IngredientSO correcto y dispara OnCropHarvested una vez.
    /// e) station_horno aparece en catálogo solo con exp_crops comprada.
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed class HuertoInteriorEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            protected override bool IsLoadingSession => false;

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                if (ExpansionManager.Instance != null)
                {
                    ExpansionManager.Instance.PopulateSaveData(mockData);
                }
                if (FarmingManager.Instance != null)
                {
                    FarmingManager.Instance.PopulateSaveData(mockData);
                }
                return true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private SaveManager previousSaveManager;
        private ExpansionManager previousExpansionManager;
        private FarmingManager previousFarmingManager;
        private InventoryManager previousInventoryManager;
        private EconomyManager previousEconomyManager;
        private ProgressionManager previousProgressionManager;
        private RecipeMasteryManager previousMasteryManager;
        private BuildManager previousBuildManager;
        private CameraController2D previousCameraController;
        private GridManager previousGridManager;

        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            previousSaveManager = SaveManager.ExistingInstance;
            previousExpansionManager = ExpansionManager.Instance;
            previousFarmingManager = FarmingManager.Instance;
            previousInventoryManager = InventoryManager.Instance;
            previousEconomyManager = EconomyManager.Instance;
            previousProgressionManager = ProgressionManager.Instance;
            previousMasteryManager = GetPrivateStaticField<RecipeMasteryManager>(typeof(RecipeMasteryManager), "_instance");
            previousBuildManager = BuildManager.Instance;
            previousCameraController = CameraController2D.Instance;
            previousGridManager = GridManager.Instance;

            SetStaticProperty(typeof(ExpansionManager), "Instance", null);
            SetStaticProperty(typeof(FarmingManager), "Instance", null);
            SetStaticProperty(typeof(InventoryManager), "Instance", null);
            SetStaticProperty(typeof(EconomyManager), "Instance", null);
            SetStaticProperty(typeof(ProgressionManager), "Instance", null);
            SetPrivateStaticField(typeof(RecipeMasteryManager), "_instance", null);
            SetStaticProperty(typeof(BuildManager), "Instance", null);
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(GridManager), "Instance", null);

            GameObject saveGO = TrackGO("HuertoTest_SaveManager");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.NormalizeCollections();
            mockSave.CurrentSave.hasStartedGame = true;
            SetPrivateStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                SetPrivateStaticField(typeof(SaveManager), "_instance", previousSaveManager);
                SetStaticProperty(typeof(ExpansionManager), "Instance", previousExpansionManager);
                SetStaticProperty(typeof(FarmingManager), "Instance", previousFarmingManager);
                SetStaticProperty(typeof(InventoryManager), "Instance", previousInventoryManager);
                SetStaticProperty(typeof(EconomyManager), "Instance", previousEconomyManager);
                SetStaticProperty(typeof(ProgressionManager), "Instance", previousProgressionManager);
                SetPrivateStaticField(typeof(RecipeMasteryManager), "_instance", previousMasteryManager);
                SetStaticProperty(typeof(BuildManager), "Instance", previousBuildManager);
                SetStaticProperty(typeof(CameraController2D), "Instance", previousCameraController);
                SetStaticProperty(typeof(GridManager), "Instance", previousGridManager);
            }
        }

        [Test]
        public void HuertoBloqueado_ImpideSembrarCosecharYEntrarHabitacion()
        {
            ExpansionSO expCrops = GetOrCreateHuertoExpansion();
            ExpansionManager expManager = CreateExpansionManager(expCrops);
            FarmingManager farming = CreateFarmingManager();
            InventoryManager inventory = CreateInventoryManager();
            RestaurantExpansionRoom room = CreateHuertoRoom();
            CropPlot[] plots = CreateSixPlots3x2(farming);
            CropSO crop = CreateTestCrop("crop_qa_tomate", "ing_qa_tomate", growthSeconds: 60f, harvestAmount: 2);
            farming.allCrops.Add(crop);

            int harvestEvents = 0;
            void OnHarvest(object p, CropSO c, int amt) => harvestEvents++;
            GameEvents.OnCropHarvested += OnHarvest;
            try
            {
                InvokeMethod(room, "OnEnable");
                InvokeMethod(room, "Start");
                InvokeMethod(expManager, "Start");

                Assert.IsFalse(expManager.IsExpansionUnlocked("exp_crops"));
                Assert.IsFalse(room.IsUnlocked);
                Assert.IsTrue(room.lockedDoorBlocker.activeSelf);
                Assert.IsFalse(room.openDoorVisual.activeSelf);
                Assert.IsFalse(room.openDoorTrigger.enabled);
                Assert.IsTrue(room.lockedInteriorOverlay.activeSelf);
                Assert.IsFalse(room.unlockedInteriorGroup.activeSelf);

                for (int i = 0; i < plots.Length; i++)
                {
                    CropPlot plot = plots[i];
                    Assert.IsFalse(plot.CanInteract, $"Parcela {i} no debe ser interactuable antes de comprar exp_crops.");
                    Assert.AreEqual("Huerto bloqueado", plot.InteractionPrompt);
                    Assert.IsFalse(plot.Plant(crop), $"Parcela {i} no debe permitir sembrar antes de comprar.");
                    Assert.AreEqual(PlotState.Empty, plot.currentState);
                    Assert.IsFalse(plot.ApplyFertilizer());

                    // Incluso forzando estado listo para cosechar, Harvest() debe bloquearse sin exp_crops.
                    plot.plantedCrop = crop;
                    plot.currentState = PlotState.ReadyToHarvest;
                    plot.Harvest();
                    Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState);
                    Assert.AreEqual(0, inventory.GetItemCount(crop.harvestIngredient.ingredientID));
                    Assert.AreEqual(0, harvestEvents);
                }
            }
            finally
            {
                GameEvents.OnCropHarvested -= OnHarvest;
                InvokeMethod(room, "OnDisable");
            }
        }

        [Test]
        public void CompraHuerto_HabilitaSeisParcelas_YNoDuplicaAlRecargar()
        {
            ExpansionSO expCrops = GetOrCreateHuertoExpansion();
            EconomyManager economy = CreateEconomyManager(expCrops.costGold + 10000);
            CreateProgressionManager(Mathf.Max(2, expCrops.requiredRestaurantLevel));
            CreateMasteryManager(Mathf.Max(1, expCrops.requiredMasteryStars));
            ExpansionManager expManager = CreateExpansionManager(expCrops);
            FarmingManager farming = CreateFarmingManager();
            RestaurantExpansionRoom room = CreateHuertoRoom();
            CropPlot[] plots = CreateSixPlots3x2(farming);

            try
            {
                InvokeMethod(room, "OnEnable");
                InvokeMethod(room, "Start");
                InvokeMethod(expManager, "Start");

                Assert.IsFalse(room.IsUnlocked);
                Assert.AreEqual(6, farming.activePlots.Count);

                expManager.UnlockExpansion(expCrops);
                if (!expManager.IsExpansionUnlocked("exp_crops"))
                {
                    Assert.IsTrue(expManager.UnlockExpansion(expCrops));
                }
                Assert.IsTrue(expManager.IsExpansionUnlocked("exp_crops"));
                Assert.IsTrue(room.IsUnlocked);
                Assert.IsFalse(room.lockedDoorBlocker.activeSelf);
                Assert.IsTrue(room.openDoorVisual.activeSelf);
                Assert.IsTrue(room.openDoorTrigger.enabled);
                Assert.IsTrue(room.unlockedInteriorGroup.activeSelf);

                var uniqueIndices = new HashSet<int>();
                for (int i = 0; i < plots.Length; i++)
                {
                    Assert.IsTrue(plots[i].CanInteract);
                    Assert.IsTrue(uniqueIndices.Add(plots[i].plotIndex), "Los índices 0..5 deben ser únicos.");
                }
                Assert.AreEqual(6, uniqueIndices.Count);

                // Guardar y recargar partida en gestores frescos manteniendo las 6 parcelas en escena.
                mockSave.SaveGame();
                string json = JsonUtility.ToJson(mockSave.CurrentSave);
                mockSave.CurrentSave = JsonUtility.FromJson<SaveData>(json);
                mockSave.CurrentSave.NormalizeCollections();

                room.ApplyLockState(false, notifyCamera: false);
                ExpansionManager reloadedExp = CreateExpansionManager(expCrops);
                FarmingManager reloadedFarming = CreateFarmingManager();
                for (int i = 0; i < plots.Length; i++)
                {
                    reloadedFarming.RegisterPlot(plots[i]);
                    // Simular intento duplicado de registro en recarga.
                    reloadedFarming.RegisterPlot(plots[i]);
                }

                InvokeMethod(reloadedExp, "Start");
                InvokeMethod(reloadedFarming, "LoadPlotStates");

                Assert.IsTrue(reloadedExp.IsExpansionUnlocked("exp_crops"));
                Assert.IsTrue(room.IsUnlocked);
                Assert.AreEqual(6, reloadedFarming.activePlots.Count, "No debe duplicar las 6 parcelas al recargar.");
                for (int i = 0; i < 6; i++)
                {
                    Assert.AreEqual(i, plots[i].plotIndex);
                    Assert.IsTrue(plots[i].CanInteract);
                }
                Assert.AreEqual(10000, economy.Coins);
            }
            finally
            {
                InvokeMethod(room, "OnDisable");
            }
        }

        [Test]
        public void SembrarCrecerYCosechar_GuardaYCargaPorIndice_SinSaltoTemporalNiNegativo()
        {
            ExpansionSO expCrops = GetOrCreateHuertoExpansion();
            ExpansionManager expManager = CreateExpansionManager(expCrops);
            mockSave.CurrentSave.unlockedExpansions.Add("exp_crops");

            FarmingManager farming = CreateFarmingManager();
            InventoryManager inventory = CreateInventoryManager();
            CropSO cropA = CreateTestCrop("crop_qa_a", "ing_qa_a", growthSeconds: 120f, harvestAmount: 2);
            CropSO cropB = CreateTestCrop("crop_qa_b", "ing_qa_b", growthSeconds: 200f, harvestAmount: 3);
            farming.allCrops.Add(cropA);
            farming.allCrops.Add(cropB);

            CropPlot[] plots = CreateSixPlots3x2(farming);
            InvokeMethod(expManager, "Start");

            // Sembrar índice 0 (con grid (8,17)) e índice 3 (con grid (0,0) como en 02_Restaurant),
            // dejando vacíos 1, 2, 4 y 5 (4 y 5 también comparten grid (0,0)).
            Assert.IsTrue(plots[0].Plant(cropA));
            Assert.IsTrue(plots[3].Plant(cropB));
            long savedTs0 = plots[0].plantTimestampSeconds;
            long savedTs3 = plots[3].plantTimestampSeconds;

            mockSave.SaveGame();
            string json = JsonUtility.ToJson(mockSave.CurrentSave);
            mockSave.CurrentSave = JsonUtility.FromJson<SaveData>(json);
            mockSave.CurrentSave.NormalizeCollections();

            // Recargar en un FarmingManager limpio y verificar estado por índice.
            FarmingManager reloadedFarming = CreateFarmingManager();
            reloadedFarming.allCrops.Add(cropA);
            reloadedFarming.allCrops.Add(cropB);
            for (int i = 0; i < plots.Length; i++)
            {
                plots[i].RestoreState(null, 0, false);
                reloadedFarming.RegisterPlot(plots[i]);
            }
            InvokeMethod(reloadedFarming, "LoadPlotStates");

            Assert.AreEqual(PlotState.Growing, plots[0].currentState);
            Assert.AreEqual(cropA, plots[0].plantedCrop);
            Assert.AreEqual(savedTs0, plots[0].plantTimestampSeconds);

            Assert.AreEqual(PlotState.Growing, plots[3].currentState);
            Assert.AreEqual(cropB, plots[3].plantedCrop);
            Assert.AreEqual(savedTs3, plots[3].plantTimestampSeconds);

            // Parcelas 4 y 5 en (0,0) NO deben heredar el cultivo de la parcela 3.
            Assert.AreEqual(PlotState.Empty, plots[1].currentState);
            Assert.AreEqual(PlotState.Empty, plots[2].currentState);
            Assert.AreEqual(PlotState.Empty, plots[4].currentState);
            Assert.AreEqual(PlotState.Empty, plots[5].currentState);

            // Timestamp futuro (reloj atrasado) no debe producir estado listo ni tiempo negativo.
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            plots[0].RestoreState(cropA, now + 3600, false);
            Assert.AreEqual(PlotState.Growing, plots[0].currentState);
            plots[0].TickGrowth(now);
            Assert.AreEqual(PlotState.Growing, plots[0].currentState);
            long elapsedClamped = Math.Max(0L, now - plots[0].plantTimestampSeconds);
            float remaining = Mathf.Max(0f, cropA.totalGrowthTimeSeconds - elapsedClamped);
            Assert.AreEqual(0L, elapsedClamped);
            Assert.GreaterOrEqual(remaining, 0f);
            Assert.AreEqual(cropA.totalGrowthTimeSeconds, remaining, 0.01f);

            // Avanzar reloj lo suficiente para madurar y cosechar índice 3; guardar y recargar vacío.
            plots[3].TickGrowth(savedTs3 + 205);
            Assert.AreEqual(PlotState.ReadyToHarvest, plots[3].currentState);
            plots[3].Harvest();
            Assert.AreEqual(PlotState.Empty, plots[3].currentState);
            Assert.AreEqual(3, inventory.GetItemCount("ing_qa_b"));

            reloadedFarming.PopulateSaveData(mockSave.CurrentSave);
            // Simular que en memoria quedó sucio antes de recargar el save ya cosechado.
            plots[3].RestoreState(cropB, savedTs3, false);
            InvokeMethod(reloadedFarming, "LoadPlotStates");
            Assert.AreEqual(PlotState.Empty, plots[3].currentState);
            Assert.IsNull(plots[3].plantedCrop);
        }

        [Test]
        public void Cosecha_AgregaIngredientSOCorrectoAlInventario_YDisparaOnCropHarvestedUnaVez()
        {
            ExpansionSO expCrops = GetOrCreateHuertoExpansion();
            ExpansionManager expManager = CreateExpansionManager(expCrops);
            mockSave.CurrentSave.unlockedExpansions.Add("exp_crops");

            FarmingManager farming = CreateFarmingManager();
            InventoryManager inventory = CreateInventoryManager();
            CropSO crop = CreateTestCrop("crop_qa_choclo", "ing_qa_choclo", growthSeconds: 30f, harvestAmount: 4);
            farming.allCrops.Add(crop);
            CropPlot[] plots = CreateSixPlots3x2(farming);

            InvokeMethod(expManager, "Start");

            int eventCount = 0;
            object eventPlot = null;
            CropSO eventCrop = null;
            int eventAmount = 0;
            void Handler(object p, CropSO c, int amt)
            {
                eventCount++;
                eventPlot = p;
                eventCrop = c;
                eventAmount = amt;
            }

            GameEvents.OnCropHarvested += Handler;
            try
            {
                Assert.IsTrue(plots[2].Plant(crop));
                long plantedAt = plots[2].plantTimestampSeconds;
                plots[2].TickGrowth(plantedAt + 35);
                Assert.AreEqual(PlotState.ReadyToHarvest, plots[2].currentState);

                plots[2].Harvest();

                Assert.AreEqual(1, eventCount, "OnCropHarvested debe dispararse exactamente una vez.");
                Assert.AreSame(plots[2], eventPlot);
                Assert.AreSame(crop, eventCrop);
                Assert.AreEqual(4, eventAmount);
                Assert.AreEqual(4, inventory.GetItemCount("ing_qa_choclo"));
                Assert.AreEqual(PlotState.Empty, plots[2].currentState);
                Assert.IsNull(plots[2].plantedCrop);
            }
            finally
            {
                GameEvents.OnCropHarvested -= Handler;
            }
        }

        [Test]
        public void HornoALena_DisponibleEnCatalogoSoloConExpCropsComprada()
        {
            ExpansionSO expCrops = GetOrCreateHuertoExpansion();
            CreateEconomyManager(expCrops.costGold + 50000);
            CreateProgressionManager(Mathf.Max(5, expCrops.requiredRestaurantLevel));
            CreateMasteryManager(Mathf.Max(1, expCrops.requiredMasteryStars));
            ExpansionManager expManager = CreateExpansionManager(expCrops);

            FurnitureSO horno = Resources.Load<FurnitureSO>("Furniture/station_horno");
            if (horno == null)
            {
                horno = ScriptableObject.CreateInstance<FurnitureSO>();
                horno.furnitureID = "station_horno";
                horno.furnitureName = "Horno a Leña";
                horno.category = FurnitureCategory.Cocina;
                horno.unlockLevel = 1;
                createdObjects.Add(horno);
            }

            FurnitureSO cocina = ScriptableObject.CreateInstance<FurnitureSO>();
            cocina.furnitureID = "stove_01_qa";
            cocina.furnitureName = "Cocina QA";
            cocina.category = FurnitureCategory.Cocina;
            cocina.unlockLevel = 1;
            createdObjects.Add(cocina);

            GameObject buildUIGO = new GameObject("HuertoTest_BuildUI", typeof(RectTransform));
            createdObjects.Add(buildUIGO);
            GameObject itemsContainerGO = new GameObject("ItemsContainer", typeof(RectTransform));
            itemsContainerGO.transform.SetParent(buildUIGO.transform, false);
            BuildUI buildUI = buildUIGO.AddComponent<BuildUI>();
            buildUI.itemsContainer = itemsContainerGO.transform;
            buildUI.catalogItems = new List<FurnitureSO> { cocina, horno };

            try
            {
                InvokeMethod(expManager, "Start");
                InvokeMethod(buildUI, "OnEnable");

                Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"));
                buildUI.PopulateCatalog();
                Assert.IsFalse(ContainsChildNamed(itemsContainerGO.transform, horno.furnitureName),
                    "station_horno no debe aparecer en el catálogo antes de comprar exp_crops.");

                expManager.UnlockExpansion(expCrops);
                if (!expManager.IsExpansionUnlocked("exp_crops"))
                {
                    Assert.IsTrue(expManager.UnlockExpansion(expCrops));
                }
                Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"));

                // OnExpansionUnlocked dispara RefreshExpansion -> PopulateCatalog automáticamente.
                Assert.IsTrue(ContainsChildNamed(itemsContainerGO.transform, horno.furnitureName),
                    "station_horno debe aparecer en el catálogo tras comprar exp_crops.");
            }
            finally
            {
                InvokeMethod(buildUI, "OnDisable");
            }
        }

        private GameObject TrackGO(string name)
        {
            var go = new GameObject(name);
            createdObjects.Add(go);
            return go;
        }

        private ExpansionSO GetOrCreateHuertoExpansion()
        {
            ExpansionSO loaded = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            if (loaded != null) return loaded;

            var created = ScriptableObject.CreateInstance<ExpansionSO>();
            created.expansionID = "exp_crops";
            created.displayName = "Huerto";
            created.costGold = 300000;
            created.requiredRestaurantLevel = 2;
            createdObjects.Add(created);
            return created;
        }

        private ExpansionManager CreateExpansionManager(ExpansionSO expCrops)
        {
            if (ExpansionManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(ExpansionManager.Instance.gameObject);
                SetStaticProperty(typeof(ExpansionManager), "Instance", null);
            }

            GameObject go = TrackGO("HuertoTest_ExpansionManager");
            var manager = go.AddComponent<ExpansionManager>();
            SetStaticProperty(typeof(ExpansionManager), "Instance", manager);
            var list = new List<ExpansionSO> { expCrops };
            typeof(ExpansionManager).GetField("allExpansions", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(manager, list);
            return manager;
        }

        private FarmingManager CreateFarmingManager()
        {
            if (FarmingManager.Instance != null)
            {
                UnityEngine.Object.DestroyImmediate(FarmingManager.Instance.gameObject);
                SetStaticProperty(typeof(FarmingManager), "Instance", null);
            }

            GameObject go = TrackGO("HuertoTest_FarmingManager");
            var manager = go.AddComponent<FarmingManager>();
            SetStaticProperty(typeof(FarmingManager), "Instance", manager);
            return manager;
        }

        private InventoryManager CreateInventoryManager()
        {
            GameObject go = TrackGO("HuertoTest_InventoryManager");
            var inv = go.AddComponent<InventoryManager>();
            SetStaticProperty(typeof(InventoryManager), "Instance", inv);
            return inv;
        }

        private EconomyManager CreateEconomyManager(int coins)
        {
            GameObject go = TrackGO("HuertoTest_EconomyManager");
            var econ = go.AddComponent<EconomyManager>();
            SetStaticProperty(typeof(EconomyManager), "Instance", econ);
            econ.RestoreCoinsSnapshot(coins);
            return econ;
        }

        private ProgressionManager CreateProgressionManager(int level)
        {
            GameObject go = TrackGO("HuertoTest_ProgressionManager");
            var prog = go.AddComponent<ProgressionManager>();
            SetStaticProperty(typeof(ProgressionManager), "Instance", prog);
            typeof(ProgressionManager).GetField("currentLevel", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(prog, level);
            return prog;
        }

        private RecipeMasteryManager CreateMasteryManager(int stars)
        {
            GameObject go = TrackGO("HuertoTest_RecipeMasteryManager");
            var mastery = go.AddComponent<RecipeMasteryManager>();
            SetPrivateStaticField(typeof(RecipeMasteryManager), "_instance", mastery);
            var field = typeof(RecipeMasteryManager).GetField("records", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(mastery) is Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord> dict)
            {
                dict["qa_mastery"] = new RecipeMasteryManager.RecipeMasteryRecord
                {
                    recipeID = "qa_mastery",
                    successfulServings = 40,
                    masteryStars = stars
                };
            }
            return mastery;
        }

        private RestaurantExpansionRoom CreateHuertoRoom()
        {
            GameObject root = TrackGO("Room_exp_crops");
            var room = root.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_crops";
            room.roomBounds = new Rect(-16f, -5.5f, 7f, 10f);
            room.sharedWallName = "Wall_Left_Test";

            room.lockedDoorBlocker = new GameObject("LockedDoorBlocker");
            room.lockedDoorBlocker.transform.SetParent(root.transform, false);

            room.openDoorVisual = new GameObject("OpenDoorVisual");
            room.openDoorVisual.transform.SetParent(root.transform, false);

            room.openDoorTrigger = root.AddComponent<BoxCollider2D>();
            room.openDoorTrigger.isTrigger = true;

            room.lockedInteriorOverlay = new GameObject("LockedInteriorOverlay");
            room.lockedInteriorOverlay.transform.SetParent(root.transform, false);

            room.unlockedInteriorGroup = new GameObject("UnlockedInteriorGroup");
            room.unlockedInteriorGroup.transform.SetParent(root.transform, false);

            return room;
        }

        private CropPlot[] CreateSixPlots3x2(FarmingManager farming)
        {
            Vector2Int[] coords =
            {
                new Vector2Int(8, 17),
                new Vector2Int(13, 17),
                new Vector2Int(18, 17),
                new Vector2Int(0, 0),
                new Vector2Int(0, 0),
                new Vector2Int(0, 0)
            };

            var plots = new CropPlot[6];
            for (int i = 0; i < 6; i++)
            {
                GameObject go = TrackGO($"CropPlot_{i}");
                var plot = go.AddComponent<CropPlot>();
                plot.plotIndex = i;
                plot.gridPosition = coords[i];
                plot.EnsureVisualComponents();
                farming.RegisterPlot(plot);
                plots[i] = plot;
            }
            return plots;
        }

        private CropSO CreateTestCrop(string cropId, string ingredientId, float growthSeconds, int harvestAmount)
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = ingredientId;
            ing.ingredientName = ingredientId;
            createdObjects.Add(ing);

            var crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = cropId;
            crop.cropName = cropId;
            crop.harvestIngredient = ing;
            crop.harvestAmount = harvestAmount;
            crop.totalGrowthTimeSeconds = growthSeconds;
            crop.seedCost = 0;
            createdObjects.Add(crop);
            return crop;
        }

        private static bool ContainsChildNamed(Transform parent, string targetName)
        {
            for (int i = 0; i < parent.childCount; i++)
            {
                if (string.Equals(parent.GetChild(i).name, targetName, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static void InvokeMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Método '{methodName}' no encontrado en {target.GetType().Name}");
            method.Invoke(target, null);
        }

        private static void SetStaticProperty(Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            prop?.SetValue(null, value);
        }

        private static T GetPrivateStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            return field?.GetValue(null) as T;
        }

        private static void SetPrivateStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            field?.SetValue(null, value);
        }
    }
}
#endif
