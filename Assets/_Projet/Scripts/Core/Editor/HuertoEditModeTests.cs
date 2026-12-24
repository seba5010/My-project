#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_HUERTO: pruebas unitarias EditMode para la expansión Huerto (exp_crops):
    /// 6 parcelas CropPlot (índices 0..5), siembra, crecimiento, fertilización/riego,
    /// cosecha exacta sin duplicados, crecimiento offline (incluyendo tiempo negativo),
    /// bloqueo previo a exp_crops, no cobro de semillas si falla Plant,
    /// desbloqueo de station_horno en BuildManager/BuildUI y ciclo de vida de FarmingManager.
    /// </summary>
    [Category("QA_HUERTO")]
    public sealed class HuertoEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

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

            public override void RequestSaveSoon(string motivo)
            {
                isSaveDirty = true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<MonoBehaviour> enabledBehaviours = new List<MonoBehaviour>();

        private MockSaveManager mockSave;
        private ExpansionManager expansionManager;
        private FarmingManager farmingManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;
        private ProgressionManager progressionManager;

        [SetUp]
        public void SetUp()
        {
            CleanupPreviousSingletons();

            var saveGO = CreateInactiveHost("QA_Huerto_MockSave");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.NormalizeCollections();
            mockSave.CurrentSave.hasStartedGame = true;
            SetStaticMember(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = enabledBehaviours.Count - 1; i >= 0; i--)
                {
                    if (enabledBehaviours[i] != null)
                    {
                        InvokeMethod(enabledBehaviours[i], "OnDisable");
                    }
                }
                enabledBehaviours.Clear();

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
                SetStaticMember(typeof(FarmingManager), "Instance", null);
                SetStaticMember(typeof(ExpansionManager), "Instance", null);
                SetStaticMember(typeof(EconomyManager), "_instance", null);
                SetStaticMember(typeof(InventoryManager), "Instance", null);
                SetStaticMember(typeof(ProgressionManager), "Instance", null);
                SetStaticMember(typeof(BuildUI), "_instance", null);
                SetStaticMember(typeof(SaveManager), "_instance", null);
            }
        }

        [Test]
        public void AllSixPlots_ZeroToFive_PlantGrowFertilizeHarvest_AndSaveRoundTrip()
        {
            SetupCoreManagers(startingCoins: 500000, startingLevel: 5);
            UnlockExpCropsDirect();

            IngredientSO tomateIng = CreateTestIngredient("ing_tomate_test", "Tomate Test");
            CropSO tomateCrop = CreateTestCrop("crop_tomate_test", "Tomate", tomateIng, harvestAmount: 5, seedCost: 150, growthSeconds: 60f);
            farmingManager.allCrops.Add(tomateCrop);

            // Añadir fertilizante orgánico para probar aceleración en parcela índice 2
            Assert.IsTrue(inventoryManager.AddItem("ing_fertilizante_organico", 1, out _));

            var plots = new List<CropPlot>();
            for (int i = 0; i < 6; i++)
            {
                // Simular escena real: índices 0..2 con coords no nulas, índices 3..5 con (0,0)
                Vector2Int gridPos = i < 3 ? new Vector2Int(8 + i * 5, 17) : Vector2Int.zero;
                CropPlot plot = CreatePlot(i, gridPos);
                farmingManager.RegisterPlot(plot);
                plots.Add(plot);
                Assert.AreEqual(i, plot.plotIndex, $"La parcela {i} debe conservar su plotIndex.");
            }

            // Sembrar en las 6 parcelas
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(plots[i].Plant(tomateCrop), $"Debe permitir sembrar en parcela {i}.");
                Assert.AreEqual(PlotState.Growing, plots[i].currentState);
            }

            Assert.AreEqual(500000 - (6 * 150), economyManager.Coins, "Debe cobrar exactamente 6 semillas.");

            // Fertilizar parcela 2 (+50% velocidad => 40s efectivos alcanzan 60s)
            Assert.IsTrue(plots[2].ApplyFertilizer(), "Debe permitir fertilizar parcela en crecimiento.");
            Assert.IsTrue(plots[2].isFertilized);
            Assert.AreEqual(0, inventoryManager.GetItemCount("ing_fertilizante_organico"));

            long basePlantTime = plots[2].plantTimestampSeconds;
            plots[2].TickGrowth(basePlantTime + 40L);
            Assert.AreEqual(PlotState.ReadyToHarvest, plots[2].currentState, "Parcela fertilizada debe madurar a los 40s (40 * 1.5 = 60).");

            // Parcela 0 (sin fertilizar) aún sigue creciendo a los 40s
            plots[0].TickGrowth(plots[0].plantTimestampSeconds + 40L);
            Assert.AreEqual(PlotState.Growing, plots[0].currentState);

            // Guardar estado en SaveData y verificar persistencia de los 6 índices sin colisión
            farmingManager.PopulateSaveData(mockSave.CurrentSave);
            Assert.AreEqual(6, mockSave.CurrentSave.cropPlots.Count);

            // Madurar el resto de parcelas y cosechar todas
            for (int i = 0; i < 6; i++)
            {
                plots[i].TickGrowth(plots[i].plantTimestampSeconds + 60L);
                Assert.AreEqual(PlotState.ReadyToHarvest, plots[i].currentState, $"Parcela {i} debe madurar a los 60s.");
                plots[i].Harvest();
                Assert.AreEqual(PlotState.Empty, plots[i].currentState, $"Parcela {i} debe quedar vacía tras cosechar.");
            }

            Assert.AreEqual(30, inventoryManager.GetItemCount("ing_tomate_test"),
                "Las 6 parcelas deben entregar exactamente 6 x 5 = 30 tomates.");
        }

        [Test]
        public void Harvest_DeliversExactIdAndAmount_AndDoubleTapDoesNotDuplicate()
        {
            SetupCoreManagers(startingCoins: 10000, startingLevel: 3);
            UnlockExpCropsDirect();

            IngredientSO chocloIng = CreateTestIngredient("ing_choclo_qa", "Choclo QA");
            CropSO chocloCrop = CreateTestCrop("crop_choclo_qa", "Choclo", chocloIng, harvestAmount: 4, seedCost: 100, growthSeconds: 50f);

            CropPlot plot = CreatePlot(0, new Vector2Int(8, 17));
            Assert.IsTrue(plot.Plant(chocloCrop));
            plot.TickGrowth(plot.plantTimestampSeconds + 50L);
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState);

            // Doble toque consecutivo
            plot.Harvest();
            plot.Harvest();

            Assert.AreEqual(4, inventoryManager.GetItemCount("ing_choclo_qa"),
                "El doble toque en cosecha no debe duplicar el rendimiento.");
            Assert.AreEqual(PlotState.Empty, plot.currentState);
            Assert.IsNull(plot.plantedCrop);
        }

        [Test]
        public void OfflineGrowth_NegativeElapsedTimeClampsToZero_AndEventuallyMatures()
        {
            SetupCoreManagers(startingCoins: 10000, startingLevel: 3);
            UnlockExpCropsDirect();

            IngredientSO papaIng = CreateTestIngredient("ing_papa_qa", "Papa QA");
            CropSO papaCrop = CreateTestCrop("crop_papa_qa", "Papa", papaIng, harvestAmount: 3, seedCost: 50, growthSeconds: 90f);

            CropPlot plot = CreatePlot(1, new Vector2Int(13, 17));
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

            // Caso 1: timestamp en el futuro (tiempo transcurrido negativo por cambio de reloj)
            long futurePlantTimestamp = now + 3600L;
            plot.RestoreState(papaCrop, futurePlantTimestamp, fertilized: false);
            Assert.AreEqual(PlotState.Growing, plot.currentState,
                "Con timestamp futuro el cultivo no debe saltar a maduro ni fallar.");

            // Caso 2: el tiempo avanza más allá del timestamp futuro + duración -> debe madurar
            plot.TickGrowth(futurePlantTimestamp + 90L);
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState,
                "El cultivo debe poder madurar al alcanzar el tiempo requerido.");

            // Caso 3: offline suficiente en el pasado -> madura inmediatamente al restaurar
            plot.RestoreState(papaCrop, now - 100L, fertilized: false);
            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState,
                "Al volver tras superar el tiempo de crecimiento debe restaurarse listo para cosechar.");
        }

        [Test]
        public void PlotsLockedBeforeExpCrops_CannotPlantFertilizeOrHarvest()
        {
            SetupCoreManagers(startingCoins: 50000, startingLevel: 5);
            // NO desbloquear exp_crops

            IngredientSO ing = CreateTestIngredient("ing_zapallo_qa", "Zapallo QA");
            CropSO crop = CreateTestCrop("crop_zapallo_qa", "Zapallo", ing, harvestAmount: 3, seedCost: 200, growthSeconds: 60f);
            Assert.IsTrue(inventoryManager.AddItem("ing_fertilizante_organico", 1, out _));

            CropPlot plot = CreatePlot(0, new Vector2Int(8, 17));

            Assert.IsFalse(plot.CanInteract, "Parcela debe estar bloqueada antes de comprar exp_crops.");
            Assert.AreEqual("Huerto bloqueado", plot.InteractionPrompt);
            Assert.IsFalse(plot.Plant(crop), "No debe permitir sembrar con exp_crops bloqueada.");
            Assert.AreEqual(50000, economyManager.Coins, "No debe cobrar semillas si el huerto está bloqueado.");
            Assert.IsFalse(plot.ApplyFertilizer(), "No debe permitir fertilizar con exp_crops bloqueada.");
            Assert.AreEqual(1, inventoryManager.GetItemCount("ing_fertilizante_organico"));

            // Verificar también fallback por SaveData sin ExpansionManager (case-insensitive)
            SetStaticMember(typeof(ExpansionManager), "Instance", null);
            mockSave.CurrentSave.unlockedExpansions.Clear();
            Assert.IsFalse(plot.CanInteract, "Sin ExpansionManager, debe respetar SaveData bloqueado.");

            mockSave.CurrentSave.unlockedExpansions.Add("EXP_CROPS");
            Assert.IsTrue(plot.CanInteract, "Fallback de SaveData debe reconocer exp_crops sin sensibilidad a mayúsculas.");
        }

        [Test]
        public void SeedsNotCharged_WhenPlantFails()
        {
            SetupCoreManagers(startingCoins: 50, startingLevel: 3);
            UnlockExpCropsDirect();

            IngredientSO ing = CreateTestIngredient("ing_sandia_qa", "Sandía QA");
            CropSO expensiveCrop = CreateTestCrop("crop_sandia_qa", "Sandía", ing, harvestAmount: 2, seedCost: 250, growthSeconds: 120f);
            CropSO cheapCrop = CreateTestCrop("crop_fresa_qa", "Fresa", ing, harvestAmount: 4, seedCost: 50, growthSeconds: 60f);

            CropPlot plot = CreatePlot(0, new Vector2Int(8, 17));

            // 1. Saldo insuficiente
            Assert.IsFalse(plot.Plant(expensiveCrop));
            Assert.AreEqual(50, economyManager.Coins);
            Assert.AreEqual(PlotState.Empty, plot.currentState);

            // 2. Cultivo nulo
            Assert.IsFalse(plot.Plant(null));
            Assert.AreEqual(50, economyManager.Coins);

            // 3. Sembrar uno válido y luego intentar resembrar encima sin vaciar la parcela
            Assert.IsTrue(plot.Plant(cheapCrop));
            Assert.AreEqual(0, economyManager.Coins);

            economyManager.RestoreCoinsSnapshot(500);
            Assert.IsFalse(plot.Plant(expensiveCrop), "No debe permitir sembrar sobre una parcela ocupada.");
            Assert.AreEqual(500, economyManager.Coins, "No debe cobrar semillas si la parcela ya está ocupada.");
        }

        [Test]
        public void StationHorno_LockedBeforeExpCrops_UnlockedAndInCatalogAfterPurchase()
        {
            SetupCoreManagers(startingCoins: 500000, startingLevel: 5);

            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"),
                "station_horno debe estar bloqueado antes de comprar exp_crops.");
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno_stone"),
                "station_horno_stone debe estar bloqueado antes de comprar exp_crops.");

            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            Assert.IsNotNull(expCrops, "Debe existir Resources/Expansions/exp_crops.asset.");

            // Configurar estrella de maestría mínima requerida por exp_crops si aplica
            if (expCrops.requiredMasteryStars > 0)
            {
                mockSave.CurrentSave.unlockedExpansions.Clear();
                UnlockExpCropsDirect();
            }
            else
            {
                Assert.IsTrue(expansionManager.UnlockExpansion(expCrops));
            }

            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"),
                "station_horno debe desbloquearse tras adquirir exp_crops.");

            // Verificar que BuildUI muestra station_horno en el catálogo tras desbloquear exp_crops
            FurnitureSO hornoSO = Resources.Load<FurnitureSO>("Furniture/station_horno");
            Assert.IsNotNull(hornoSO, "Debe existir Resources/Furniture/station_horno.asset.");

            var buildUiGO = CreateInactiveHost("QA_Huerto_BuildUI");
            var itemsGO = CreateInactiveHost("QA_Huerto_BuildItems");
            itemsGO.AddComponent<RectTransform>();
            var buildUI = buildUiGO.AddComponent<BuildUI>();
            buildUI.panelRoot = buildUiGO;
            buildUI.itemsContainer = itemsGO.transform;
            buildUI.currentFilter = BuildUI.BuildFilter.Cocina;
            buildUI.catalogItems = new List<FurnitureSO> { hornoSO };
            SetStaticMember(typeof(BuildUI), "_instance", buildUI);
            EnableManually(buildUI);

            // PopulateCatalog carga todos los FurnitureSO de Resources/Furniture; verificamos por nombre de tarjeta.
            InvokeMethod(buildUI, "PopulateCatalog");
            Assert.IsNotNull(itemsGO.transform.Find(hornoSO.furnitureName),
                "BuildUI debe incluir station_horno en el filtro Cocina cuando exp_crops está desbloqueado.");
            Assert.GreaterOrEqual(itemsGO.transform.childCount, 1);
        }

        [Test]
        public void FarmingManager_OnDisableAndDestroy_CleansSingletonAndEventsSafely()
        {
            SetupCoreManagers(startingCoins: 10000, startingLevel: 1);
            UnlockExpCropsDirect();

            // Simular suscripciones de Start sin correr corrutina en EditMode
            InvokeMethod(farmingManager, "OnDisable");
            InvokeMethod(farmingManager, "OnEnable");

            Assert.AreSame(farmingManager, FarmingManager.Instance);

            // En EditMode, DestroyImmediate sobre un GameObject inactivo no invoca OnDestroy automáticamente.
            InvokeMethod(farmingManager, "OnDestroy");
            UnityEngine.Object.DestroyImmediate(farmingManager.gameObject);
            Assert.IsNull(FarmingManager.Instance, "FarmingManager.Instance debe quedar null tras destruirse al cambiar de escena.");

            // Verificar que eventos posteriores no fallan por referencias destruidas
            Assert.DoesNotThrow(() => GameEvents.TriggerCropPlanted(this, null));
        }

        private void SetupCoreManagers(int startingCoins, int startingLevel)
        {
            var expGO = CreateInactiveHost("QA_Huerto_ExpansionManager");
            expansionManager = expGO.AddComponent<ExpansionManager>();
            SetStaticMember(typeof(ExpansionManager), "Instance", expansionManager);
            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            var expList = new List<ExpansionSO>();
            if (expCrops != null) expList.Add(expCrops);
            SetInstanceField(expansionManager, "allExpansions", expList);
            EnableManually(expansionManager);

            var econGO = CreateInactiveHost("QA_Huerto_EconomyManager");
            economyManager = econGO.AddComponent<EconomyManager>();
            SetStaticMember(typeof(EconomyManager), "_instance", economyManager);
            economyManager.RestoreCoinsSnapshot(startingCoins);
            EnableManually(economyManager);

            var invGO = CreateInactiveHost("QA_Huerto_InventoryManager");
            inventoryManager = invGO.AddComponent<InventoryManager>();
            SetStaticMember(typeof(InventoryManager), "Instance", inventoryManager);
            SetInstanceField(inventoryManager, "inventory", new Dictionary<string, int>());
            EnableManually(inventoryManager);

            var progGO = CreateInactiveHost("QA_Huerto_ProgressionManager");
            progressionManager = progGO.AddComponent<ProgressionManager>();
            SetStaticMember(typeof(ProgressionManager), "Instance", progressionManager);
            SetInstanceField(progressionManager, "currentLevel", startingLevel);
            EnableManually(progressionManager);

            var farmGO = CreateInactiveHost("QA_Huerto_FarmingManager");
            farmingManager = farmGO.AddComponent<FarmingManager>();
            SetStaticMember(typeof(FarmingManager), "Instance", farmingManager);
            EnableManually(farmingManager);
        }

        private void UnlockExpCropsDirect()
        {
            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            if (expCrops != null)
            {
                expansionManager.ApplyExpansion(expCrops, isPurchase: false);
            }
            else
            {
                var unlocked = GetInstanceField<HashSet<string>>(expansionManager, "unlockedIDs");
                unlocked.Add("exp_crops");
            }
        }

        private CropPlot CreatePlot(int index, Vector2Int gridPos)
        {
            var go = CreateInactiveHost($"QA_CropPlot_{index}");
            go.SetActive(true);
            go.AddComponent<SpriteRenderer>();
            var plot = go.AddComponent<CropPlot>();
            plot.plotIndex = index;
            plot.gridPosition = gridPos;
            plot.EnsureVisualComponents();
            return plot;
        }

        private IngredientSO CreateTestIngredient(string id, string displayName)
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = id;
            ing.ingredientName = displayName;
            createdObjects.Add(ing);
            return ing;
        }

        private CropSO CreateTestCrop(string id, string displayName, IngredientSO harvestIng, int harvestAmount, int seedCost, float growthSeconds)
        {
            var crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = id;
            crop.cropName = displayName;
            crop.harvestIngredient = harvestIng;
            crop.harvestAmount = harvestAmount;
            crop.seedCost = seedCost;
            crop.totalGrowthTimeSeconds = growthSeconds;
            crop.unlockLevel = 1;
            createdObjects.Add(crop);
            return crop;
        }

        private GameObject CreateInactiveHost(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            createdObjects.Add(go);
            return go;
        }

        private void EnableManually(MonoBehaviour mb)
        {
            InvokeMethod(mb, "OnEnable");
            enabledBehaviours.Add(mb);
        }

        private static void CleanupPreviousSingletons()
        {
            DestroyIfExists(FarmingManager.Instance);
            DestroyIfExists(ExpansionManager.Instance);
            DestroyIfExists(InventoryManager.Instance);
            DestroyIfExists(ProgressionManager.Instance);
            DestroyIfExists(SaveManager.ExistingInstance);

            var prevEcon = GetStaticMember<EconomyManager>(typeof(EconomyManager), "_instance");
            DestroyIfExists(prevEcon);
            var prevBuildUi = GetStaticMember<BuildUI>(typeof(BuildUI), "_instance");
            DestroyIfExists(prevBuildUi);

            SetStaticMember(typeof(FarmingManager), "Instance", null);
            SetStaticMember(typeof(ExpansionManager), "Instance", null);
            SetStaticMember(typeof(EconomyManager), "_instance", null);
            SetStaticMember(typeof(InventoryManager), "Instance", null);
            SetStaticMember(typeof(ProgressionManager), "Instance", null);
            SetStaticMember(typeof(BuildUI), "_instance", null);
            SetStaticMember(typeof(SaveManager), "_instance", null);
        }

        private static void DestroyIfExists(MonoBehaviour mb)
        {
            if (mb != null && mb.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(mb.gameObject);
            }
        }

        private static void SetStaticMember(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null)
            {
                prop.SetValue(null, value);
            }
        }

        private static T GetStaticMember<T>(Type type, string memberName) where T : class
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null) return field.GetValue(null) as T;
            PropertyInfo prop = type.GetProperty(memberName, flags);
            return prop != null ? prop.GetValue(null) as T : null;
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo '{fieldName}' en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T GetInstanceField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo '{fieldName}' en {target.GetType().Name}.");
            return field.GetValue(target) as T;
        }

        private static void InvokeMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            method?.Invoke(target, null);
        }
    }
}
#endif
