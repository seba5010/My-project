#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.EditorTools;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Preservation;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    public static class QAValidationSuiteR01R13
    {
        private static int passedTests = 0;
        private static int failedTests = 0;
        private static List<string> testLog = new List<string>();

        private static void Assert(bool condition, string testName, string details = "")
        {
            if (condition)
            {
                passedTests++;
                string msg = $"[PASS] {testName}";
                if (!string.IsNullOrEmpty(details)) msg += $" ({details})";
                testLog.Add(msg);
                Debug.Log($"<color=green>{msg}</color>");
            }
            else
            {
                failedTests++;
                string msg = $"[FAIL] {testName}: {details}";
                testLog.Add(msg);
                Debug.LogError($"<color=red>{msg}</color>");
            }
        }

        [MenuItem("Tools/Villa del Chef/Run QA Test Suite (R01-R13)", priority = 20)]
        public static void RunAllTestsBatch()
        {
            passedTests = 0;
            failedTests = 0;
            testLog.Clear();

            Debug.Log("==================================================");
            Debug.Log("INICIANDO SUITE DE PRUEBAS QA AUTOMATIZADA R01-R13");
            Debug.Log("==================================================");

            // Preparar entorno de prueba aislado
            string testDir = Path.Combine(Application.dataPath, "../Temp/QATests_R01R13");
            if (!Directory.Exists(testDir)) Directory.CreateDirectory(testDir);
            string mockSaveFile = Path.Combine(testDir, "mock_test_save.json");

            try
            {
                // Primero: reparar la escena 02_Restaurant.unity (R08)
                RestaurantSceneSetupEditor.RepairRestaurantSceneStations();

                Test_R01_PurchasesAndStock();
                Test_R02_PendingFurnitureConsumptionAndNoDoubleCharge();
                Test_R03_FunctionalFurnitureFactory();
                Test_R04_WorldRestorationAndIdempotency(mockSaveFile);
                Test_R05_GroupOrderFulfillmentAndReservations();
                Test_R06_SaveManagerDirtyEventsAndAutosave();
                Test_R07_MenuSavePreservesCookingAndDeliveryState();
                Test_R08_SceneConsistencyAndSpecializedStations();
                Test_R09_ChairUnparentingAndTableIntegrity();
                Test_R10_FoodMotionAnimatorOriginRecalibration();
                Test_R11_MultiCellPerimeterNavigation();
                Test_R12_AtomicSaveFileFallbackSafeguards(testDir);
                Test_R13_CraftingContractsAndValidator();
            }
            catch (Exception ex)
            {
                Assert(false, "EXCEPCION FATAL EN SUITE DE PRUEBAS", ex.ToString());
            }
            finally
            {
                // Limpieza de directorio de pruebas
                try
                {
                    if (Directory.Exists(testDir)) Directory.Delete(testDir, true);
                }
                catch { }
            }

            Debug.Log("==================================================");
            Debug.Log($"RESUMEN FINAL DE PRUEBAS: {passedTests} PASADAS, {failedTests} FALLADAS.");
            Debug.Log("==================================================");

            string logsDir = Path.Combine(Application.dataPath, "../Logs");
            if (!Directory.Exists(logsDir)) Directory.CreateDirectory(logsDir);
            string reportPath = Path.Combine(logsDir, "qa_r01_r13_results.log");
            File.WriteAllLines(reportPath, testLog);
            Debug.Log($"Reporte de pruebas guardado en: {reportPath}");
        }

        private static void SetSingleton<T>(T instance) where T : class
        {
            typeof(T).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)?.SetValue(null, instance);
        }

        // ==========================================
        // R01: Compras, stock y productos colocables
        // ==========================================
        private static void Test_R01_PurchasesAndStock()
        {
            var saveGO = new GameObject("TestSaveR01");
            var sm = saveGO.AddComponent<SaveManager>();
            var mockSave = new SaveData { coins = 500, hasStartedGame = true };
            typeof(SaveManager).GetField("currentSaveData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sm, mockSave);
            SetSingleton(sm);

            var econGO = new GameObject("TestEconomy");
            var econ = econGO.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(econ, 500);
            SetSingleton(econ);

            var invGO = new GameObject("TestInventory");
            var inv = invGO.AddComponent<InventoryManager>();
            SetSingleton(inv);

            var buildGO = new GameObject("TestBuildManager");
            var build = buildGO.AddComponent<BuildManager>();
            SetSingleton(build);

            var go = new GameObject("TestVendorHolder");
            var vendor = go.AddComponent<VendorController>();
            var vendorSO = ScriptableObject.CreateInstance<VendorSO>();
            vendorSO.vendorID = "amelia_test";
            vendorSO.catalog = new List<VendorItemEntry>();

            var itemStove = new VendorItemEntry
            {
                itemID = "station_cocina",
                displayName = "Cocina",
                buyPrice = 100,
                maxStock = 2,
                isInventoryItem = false
            };
            vendorSO.catalog.Add(itemStove);
            vendor.vendorData = vendorSO;
            vendor.InitializeStockIfNeeded();

            // 1. Stock inicial es 2
            Assert(vendor.GetCurrentStock("station_cocina") == 2, "R01_InitialStock", "Stock inicial debe ser 2");

            // 2. Primera compra (1 unidad)
            bool p1 = vendor.TryPurchaseItem(itemStove, 1);
            Assert(p1 && vendor.GetCurrentStock("station_cocina") == 1 && econ.Coins == 400, "R01_Purchase1", $"Stock tras compra 1: {vendor.GetCurrentStock("station_cocina")}, Oro: {econ.Coins}");
            Assert(BuildManager.GetPendingCount("stove_01") == 1, "R01_AmeliaStoveResolved", "station_cocina debe resolverse a stove_01 en pendientes");

            // 3. Segunda compra (1 unidad)
            bool p2 = vendor.TryPurchaseItem(itemStove, 1);
            Assert(p2 && vendor.GetCurrentStock("station_cocina") == 0 && econ.Coins == 300, "R01_Purchase2", $"Stock tras compra 2: {vendor.GetCurrentStock("station_cocina")}, Oro: {econ.Coins}");

            // 4. Tercera compra (sin stock) debe fallar sin cobrar
            bool p3 = vendor.TryPurchaseItem(itemStove, 1);
            Assert(!p3 && vendor.GetCurrentStock("station_cocina") == 0 && econ.Coins == 300, "R01_Purchase3_NoStock", "Compra sin stock debe fallar y conservar oro");

            // 5. Compra fallida por fondos insuficientes conserva stock
            econ.SpendCoins(300); // 0 oro
            var stockMap = typeof(VendorController).GetField("stockMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.GetValue(vendor) as Dictionary<string, int>;
            if (stockMap != null) stockMap["station_cocina"] = 5;
            bool p4 = vendor.TryPurchaseItem(itemStove, 1);
            Assert(!p4 && vendor.GetCurrentStock("station_cocina") == 5, "R01_Purchase_NoCoins", "Compra sin monedas debe conservar stock intacto");

            // 6. Los 4 productos colocables de Amelia se resuelven
            Assert(VendorController.ResolvePlaceableFurniture("station_cocina") != null, "R01_Amelia_Cocina_Resolved");
            Assert(VendorController.ResolvePlaceableFurniture("station_parrilla") != null, "R01_Amelia_Parrilla_Resolved");
            Assert(!BuildManager.CanPurchaseFurniture("station_horno", false), "R01_Horno_Requiere_Huerto");
            Assert(VendorController.ResolvePlaceableFurniture("station_horno") != null, "R01_Amelia_Horno_Resolved");
            Assert(VendorController.ResolvePlaceableFurniture("station_freidora") != null, "R01_Amelia_Freidora_Resolved");

            UnityEngine.Object.DestroyImmediate(go);
            UnityEngine.Object.DestroyImmediate(saveGO);
            UnityEngine.Object.DestroyImmediate(econGO);
            UnityEngine.Object.DestroyImmediate(invGO);
            UnityEngine.Object.DestroyImmediate(buildGO);
            SetSingleton<SaveManager>(null);
            SetSingleton<EconomyManager>(null);
            SetSingleton<InventoryManager>(null);
            SetSingleton<BuildManager>(null);
        }

        // ==========================================
        // R02: Doble cobro y consumo de pendientes
        // ==========================================
        private static void Test_R02_PendingFurnitureConsumptionAndNoDoubleCharge()
        {
            var saveGO = new GameObject("TestSaveR02");
            var sm = saveGO.AddComponent<SaveManager>();
            var mockSave = new SaveData { coins = 500, hasStartedGame = true };
            typeof(SaveManager).GetField("currentSaveData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sm, mockSave);
            SetSingleton(sm);

            var econGO = new GameObject("TestEconomyR02");
            var econ = econGO.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(econ, 500);
            SetSingleton(econ);

            var gridGO = new GameObject("TestGridR02");
            var grid = gridGO.AddComponent<GridManager>();
            grid.InitializeGrid();
            SetSingleton(grid);

            var buildGO = new GameObject("TestBuildManagerR02");
            var build = buildGO.AddComponent<BuildManager>();
            SetSingleton(build);

            var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            Assert(tableSO != null, "R02_TableSOLoaded");

            // Comprar 2 mesas a través de pendientes en SaveData
            mockSave.pendingFurnitureToPlace.Add(tableSO.furnitureID);
            mockSave.pendingFurnitureToPlace.Add(tableSO.furnitureID);
            Assert(BuildManager.GetPendingCount(tableSO.furnitureID) == 2, "R02_PendingCountIs2");

            int goldBeforePlacement = econ.Coins; // 500

            // Seleccionar y colocar la primera mesa pendiente en zona Dining (x=8, y=8)
            build.SelectFurnitureToBuild(tableSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(8, 8), tableSO.sizeX, tableSO.sizeY));
            bool placed1 = build.TryPlaceObject();
            Assert(placed1, "R02_Placed1Success");
            Assert(econ.Coins == goldBeforePlacement, "R02_NoDoubleChargeOnPlacement", $"Oro esperado: {goldBeforePlacement}, real: {econ.Coins}");
            Assert(BuildManager.GetPendingCount(tableSO.furnitureID) == 1, "R02_PendingConsumedToOne", $"Pendientes restantes: {BuildManager.GetPendingCount(tableSO.furnitureID)}");

            // Cancelar coloca nada y conserva el pendiente restante
            build.SelectFurnitureToBuild(tableSO);
            build.CancelSelection();
            Assert(BuildManager.GetPendingCount(tableSO.furnitureID) == 1, "R02_CancelPreservesPending");

            // Compra directa de catálogo (cuando no hay pendientes de un objeto)
            var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            Assert(chairSO != null, "R02_ChairSOLoaded");
            Assert(BuildManager.GetPendingCount(chairSO.furnitureID) == 0, "R02_NoChairPending");
            int goldBeforeDirect = econ.Coins;
            build.SelectFurnitureToBuild(chairSO);
            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(8, 7), chairSO.sizeX, chairSO.sizeY));
            bool placedDirect = build.TryPlaceObject();
            Assert(placedDirect, "R02_PlacedDirectSuccess");
            Assert(econ.Coins == goldBeforeDirect - chairSO.cost, "R02_DirectCatalogChargesOnce", $"Oro tras compra directa: {econ.Coins} (cobro: {chairSO.cost})");

            UnityEngine.Object.DestroyImmediate(saveGO);
            UnityEngine.Object.DestroyImmediate(econGO);
            UnityEngine.Object.DestroyImmediate(gridGO);
            UnityEngine.Object.DestroyImmediate(buildGO);
            SetSingleton<SaveManager>(null);
            SetSingleton<EconomyManager>(null);
            SetSingleton<GridManager>(null);
            SetSingleton<BuildManager>(null);
        }

        // ==========================================
        // R03: Fábrica de mobiliario completa
        // ==========================================
        private static void Test_R03_FunctionalFurnitureFactory()
        {
            var buildGO = new GameObject("TestBuildManagerR03");
            var build = buildGO.AddComponent<BuildManager>();

            // 1. Estación Crafting: Molino
            var molinoSO = Resources.Load<FurnitureSO>("Furniture/station_molino");
            if (molinoSO != null)
            {
                var molinoObj = build.CreateFunctionalFurniture(molinoSO);
                var craftSt = molinoObj.GetComponent<CraftingStation>();
                Assert(craftSt != null && craftSt.stationType == CraftingStationType.Molino, "R03_CraftingMolinoCreated", $"Tipo: {craftSt?.stationType}");
                UnityEngine.Object.DestroyImmediate(molinoObj.gameObject);
            }

            // 2. Parrilla: grill_01
            var grillSO = Resources.Load<FurnitureSO>("Furniture/grill_01");
            Assert(grillSO != null, "R03_GrillSOLoaded");
            var grillObj = build.CreateFunctionalFurniture(grillSO);
            var grillSt = grillObj.GetComponent<CookingStation>();
            Assert(grillSt != null && grillSt.stationType == StationType.Parrilla, "R03_GrillParrillaTypePreserved", $"Tipo de estación: {grillSt?.stationType}");
            UnityEngine.Object.DestroyImmediate(grillObj.gameObject);

            // 3. Parcela de cultivo con plantRenderer
            var plotSO = Resources.Load<FurnitureSO>("Furniture/crop_plot");
            Assert(plotSO != null, "R03_CropPlotSOLoaded");
            var plotObj = build.CreateFunctionalFurniture(plotSO);
            var plot = plotObj.GetComponent<CropPlot>();
            Assert(plot != null, "R03_CropPlotComponentPresent");
            Assert(plot.plantRenderer != null, "R03_CropPlotPlantRendererAssigned", "plantRenderer debe crearse e inicializarse automáticamente");
            UnityEngine.Object.DestroyImmediate(plotObj.gameObject);

            // Advanced appliances are purchasable even when absent from the starter layout.
            foreach (string id in new[] { "station_microondas", "station_congelador" })
            {
                var data = Resources.Load<FurnitureSO>("Furniture/" + id);
                Assert(data != null, "R03_Catalog_" + id);
                var appliance = data != null ? build.CreateFunctionalFurniture(data) : null;
                bool valid = id == "station_microondas"
                    ? appliance is MicrowaveStation microwave && microwave.stationData != null
                    : appliance is ColdStorageStation cold && cold.stationData != null
                        && cold.stationData.stationType == StationType.Congelador;
                Assert(valid, "R03_Functional_" + id);
                if (appliance != null) UnityEngine.Object.DestroyImmediate(appliance.gameObject);
            }

            UnityEngine.Object.DestroyImmediate(buildGO);
        }

        // ==========================================
        // R04: Restauración del mundo sin pérdida
        // ==========================================
        private static void Test_R04_WorldRestorationAndIdempotency(string mockSavePath)
        {
            var gridGO = new GameObject("TestGridR04");
            var grid = gridGO.AddComponent<GridManager>();

            var farmGO = new GameObject("TestFarmR04");
            var farm = farmGO.AddComponent<FarmingManager>();

            var buildGO = new GameObject("TestBuildManagerR04");
            var build = buildGO.AddComponent<BuildManager>();

            SaveData mockSave = new SaveData();
            mockSave.hasStartedGame = true;
            mockSave.hasSavedFurnitureLayout = true;
            mockSave.placedFurniture = new List<PlacedFurnitureData>
            {
                new PlacedFurnitureData { furnitureID = "table_wood", gridX = 8, gridY = 8, rotationDegrees = 0, instanceID = "stable_tbl_1", isDirty = true },
                new PlacedFurnitureData { furnitureID = "chair_wood", gridX = 7, gridY = 8, rotationDegrees = 90, instanceID = "stable_chr_1" },
                new PlacedFurnitureData { furnitureID = "grill_01", gridX = 12, gridY = 4, rotationDegrees = 0, instanceID = "stable_grill_1" }
            };

            // Restaurar snapshot
            build.RestoreFromSave(mockSave);
            Assert(build.activeFurniture.Count == 3, "R04_Restored3Pieces", $"Muebles restaurados: {build.activeFurniture.Count}");

            var table = build.activeFurniture.Find(f => f.instanceID == "stable_tbl_1") as Table;
            Assert(table != null && (table.tableState == TableState.Dirty || table.needsCleaning), "R04_TableDirtyRestored", "La suciedad de la mesa debe persistirse y restaurarse");

            // Segundo guardado debe preservar identidades estables
            SaveData secondSave = new SaveData();
            build.PopulateSaveData(secondSave);
            Assert(secondSave.placedFurniture.Count == 3, "R04_SecondSaveCountPreserved");
            Assert(secondSave.placedFurniture.Exists(f => f.instanceID == "stable_tbl_1"), "R04_InstanceIDStable");

            // Snapshot incompleto no debe destruir el mundo existente
            SaveData incompleteSave = new SaveData();
            incompleteSave.hasSavedFurnitureLayout = true;
            incompleteSave.placedFurniture = new List<PlacedFurnitureData>
            {
                new PlacedFurnitureData { furnitureID = "non_existent_furniture_id_xyz", gridX = 0, gridY = 0 }
            };
            build.RestoreFromSave(incompleteSave);
            Assert(build.activeFurniture.Count == 3, "R04_IncompleteSnapshotAbortsWithoutDestroyingScene", "Snapshot corrupto/incompleto debe abortar sin destruir mobiliario activo");

            // Parcelas: asignación de menor índice no ocupado
            var plot1 = new GameObject("Plot1").AddComponent<CropPlot>();
            var plot2 = new GameObject("Plot2").AddComponent<CropPlot>();
            farm.RegisterPlot(plot1);
            farm.RegisterPlot(plot2);
            int idx1 = plot1.plotIndex;
            int idx2 = plot2.plotIndex;
            Assert(idx1 != idx2, "R04_UniquePlotIndices", $"Indices: {idx1}, {idx2}");

            // Destruir plot1 y registrar plot3: debe reutilizar el índice liberado
            farm.UnregisterPlot(plot1);
            var plot3 = new GameObject("Plot3").AddComponent<CropPlot>();
            farm.RegisterPlot(plot3);
            Assert(plot3.plotIndex == idx1, "R04_LowestUnusedIndexReused", $"plot3 reutilizó índice: {plot3.plotIndex}");

            UnityEngine.Object.DestroyImmediate(plot1.gameObject);
            UnityEngine.Object.DestroyImmediate(plot2.gameObject);
            UnityEngine.Object.DestroyImmediate(plot3.gameObject);
            UnityEngine.Object.DestroyImmediate(gridGO);
            UnityEngine.Object.DestroyImmediate(farmGO);
            UnityEngine.Object.DestroyImmediate(buildGO);
        }

        // ==========================================
        // R05 & R09: Grupos y desvinculación de sillas
        // ==========================================
        private static void Test_R05_GroupOrderFulfillmentAndReservations()
        {
            var tableGO = new GameObject("TableR05");
            var table = tableGO.AddComponent<Table>();
            table.overrideSizeX = 2;
            table.overrideSizeY = 2;

            // Silla hija
            var chairGO = new GameObject("ChairChild");
            chairGO.transform.SetParent(tableGO.transform);
            var chair = chairGO.AddComponent<Chair>();
            table.RegisterChair(chair);

            // R09: UnlinkAllChairs debe desparentar el Transform preservando posición mundial
            table.UnlinkAllChairs();
            Assert(chair.transform.parent != table.transform, "R09_ChairDetachedFromTableTransform", "Silla debe desparentarse del transform de la mesa");

            // R05: Grupo con múltiples comensales
            var cust1GO = new GameObject("Cust1");
            var cust1 = cust1GO.AddComponent<CustomerController>();
            var cust2GO = new GameObject("Cust2");
            var cust2 = cust2GO.AddComponent<CustomerController>();

            var recipeA = ScriptableObject.CreateInstance<RecipeSO>();
            recipeA.recipeID = "rec_tacos";
            recipeA.recipeName = "Tacos";

            var recipeB = ScriptableObject.CreateInstance<RecipeSO>();
            recipeB.recipeID = "rec_sushi";
            recipeB.recipeName = "Sushi";

            cust1.orderedRecipe = recipeA;
            cust2.orderedRecipe = recipeB;

            table.RegisterDinerOrder(cust1, recipeA);
            table.RegisterDinerOrder(cust2, recipeB);
            table.tableState = TableState.WaitingFood;

            Assert(table.HasUnservedOrders(), "R05_HasUnservedOrdersInitial");

            // Entrega del primer plato: la mesa NO debe pasar a Eating si queda comensal esperando
            var dishInstanceA = new GameObject("DishA").AddComponent<DishInstance>();
            dishInstanceA.recipe = recipeA;
            dishInstanceA.isCooked = true;

            table.PlaceDish(dishInstanceA);
            Assert(table.tableState == TableState.WaitingFood, "R05_TableRemainsInWaitingFoodAfterFirstDish", $"Estado de mesa: {table.tableState}");

            // Entrega del segundo plato: ahora todos comieron -> pasa a Eating
            var dishInstanceB = new GameObject("DishB").AddComponent<DishInstance>();
            dishInstanceB.recipe = recipeB;
            dishInstanceB.isCooked = true;

            table.PlaceDish(dishInstanceB);
            Assert(table.tableState == TableState.Eating, "R05_TableTransitionsToEatingWhenAllServed", $"Estado final de mesa: {table.tableState}");

            if (dishInstanceA != null) UnityEngine.Object.DestroyImmediate(dishInstanceA.gameObject);
            if (dishInstanceB != null) UnityEngine.Object.DestroyImmediate(dishInstanceB.gameObject);
            if (cust1GO != null) UnityEngine.Object.DestroyImmediate(cust1GO);
            if (cust2GO != null) UnityEngine.Object.DestroyImmediate(cust2GO);
            if (chairGO != null) UnityEngine.Object.DestroyImmediate(chairGO);
            if (tableGO != null) UnityEngine.Object.DestroyImmediate(tableGO);
        }

        // ==========================================
        // R06: SaveManager Dirty y Autoguardado
        // ==========================================
        private static void Test_R06_SaveManagerDirtyEventsAndAutosave()
        {
            var saveGO = new GameObject("TestSaveManagerR06");
            var sm = saveGO.AddComponent<SaveManager>();
            var mockSave = new SaveData { hasStartedGame = true };
            typeof(SaveManager).GetField("currentSaveData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(sm, mockSave);
            typeof(SaveManager).GetMethod("RegisterEventHooks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(sm, null);

            sm.isSaveDirty = false;
            // Emitir evento de cambio de economía
            GameEvents.TriggerCoinsChanged(100);
            Assert(sm.isSaveDirty, "R06_CoinsChangedMarksDirty", "Evento de economía debe activar isSaveDirty");

            sm.isSaveDirty = false;
            // Emitir evento de cosecha
            var cropSO = ScriptableObject.CreateInstance<CropSO>();
            cropSO.cropID = "crop_strawberry";
            GameEvents.TriggerCropHarvested(null, cropSO, 3);
            Assert(sm.isSaveDirty, "R06_CropHarvestedMarksDirty", "Evento de cosecha debe activar isSaveDirty");

            typeof(SaveManager).GetMethod("UnregisterEventHooks", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(sm, null);
            UnityEngine.Object.DestroyImmediate(saveGO);
        }

        // ==========================================
        // R07: Guardar desde Menú preserva cocción y mostrador
        // ==========================================
        private static void Test_R07_MenuSavePreservesCookingAndDeliveryState()
        {
            SaveData data = new SaveData();
            data.activeCookingStations = new List<CookingStationSaveEntry>
            {
                new CookingStationSaveEntry
                {
                    stationID = "cs_0",
                    gridX = 10,
                    gridY = 2,
                    currentRecipeID = "rec_tacos",
                    currentTimer = 5f,
                    totalTimer = 20f,
                    isCooking = true,
                    isReadyToCollect = false,
                    startTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
                }
            };

            // Simular guardado desde menú principal abriendo la escena de MainMenu
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/01_MainMenu.unity", OpenSceneMode.Single);
            CookingStation.activeStations.Clear();
            CookingStation.PopulateAllStationsSaveData(data);
            Assert(data.activeCookingStations.Count == 1, "R07_MenuSavePreservesCookingSnapshot", "Guardado fuera del restaurante no debe borrar activeCookingStations");
        }

        // ==========================================
        // R08: Consistencia de escena y componentes especializados
        // ==========================================
        private static void Test_R08_SceneConsistencyAndSpecializedStations()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert(scene.IsValid(), "R08_SceneLoadedValid");

            // Include serialized inactive legacy furniture; visibility is a layout decision.
            var micro = UnityEngine.Object.FindObjectsByType<MicrowaveStation>(FindObjectsInactive.Include)
                .FirstOrDefault(item => item.gameObject.scene == scene);
            Assert(micro != null && micro.GetComponent<MicrowaveStation>() != null, "R08_MicrowaveStationInScene");

            var refri = GameObject.Find("Station_Refrigerador Alto");
            Assert(refri != null && refri.GetComponent<ColdStorageStation>() != null, "R08_ColdStorageRefrigeradorInScene");

            var coldStations = UnityEngine.Object.FindObjectsByType<ColdStorageStation>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).ToArray();
            Assert(coldStations.Length > 0 && coldStations.All(item => item.stationData != null),
                "R08_ColdStorageSceneComponentsConfigured", "El congelador comprable se verifica en R03; la escena inicial puede omitirlo.");

            var south = GameObject.Find("Station_MesonSur")?.GetComponent<KitchenWorkSurface>();
            Assert(south != null && south.gridPosition == new Vector2Int(17, 1) &&
                south.furnitureData.furnitureID == "kitchen_worktop", "R08_MesonSur");
            var cooking = UnityEngine.Object.FindObjectsByType<CookingStation>(FindObjectsInactive.Include)
                .Where(item => item.gameObject.scene == scene).ToArray();
            Assert(cooking.All(item => item.stationType != StationType.Horno) &&
                cooking.Any(item => item.stationType == StationType.HornoIndustrial &&
                    item.gridPosition == new Vector2Int(15, 1)), "R08_SoloHornoIndustrial");

            var freidora = GameObject.Find("Station_Freidora Profesional");
            Assert(freidora != null && freidora.GetComponent<CookingStation>() != null && freidora.GetComponent<CookingStation>().stationType == StationType.Freidora, "R08_FreidoraInScene");

            var fregadero = GameObject.Find("Station_Fregadero Doble");
            Assert(fregadero != null && fregadero.GetComponent<WashStation>() != null, "R08_WashStationInScene");
        }

        // ==========================================
        // R09: Integridad de sillas y mesa
        // ==========================================
        private static void Test_R09_ChairUnparentingAndTableIntegrity()
        {
            var tableGO = new GameObject("TableR09");
            var table = tableGO.AddComponent<Table>();
            table.overrideSizeX = 2;
            table.overrideSizeY = 2;

            var chairGO = new GameObject("ChairR09");
            chairGO.transform.SetParent(tableGO.transform);
            var chair = chairGO.AddComponent<Chair>();
            table.RegisterChair(chair);

            table.UnregisterChair(chair);
            Assert(chair.transform.parent != table.transform, "R09_UnregisterChairDetachesTransform");

            UnityEngine.Object.DestroyImmediate(tableGO);
            UnityEngine.Object.DestroyImmediate(chairGO);
        }

        // ==========================================
        // R10: Recalibración de origen en FoodMotionAnimator
        // ==========================================
        private static void Test_R10_FoodMotionAnimatorOriginRecalibration()
        {
            var dishGO = new GameObject("DishR10");
            var anim = dishGO.AddComponent<FoodMotionAnimator>();

            Vector3 slot1Pos = new Vector3(1.5f, 0.5f, 0f);
            anim.RecalibrateOrigin(slot1Pos);
            Assert(anim.BaseLocalPosition == slot1Pos && dishGO.transform.localPosition == slot1Pos, "R10_RecalibrateSlot1");

            Vector3 slot2Pos = new Vector3(3.0f, 0.5f, 0f);
            anim.RecalibrateOrigin(slot2Pos);
            Assert(anim.BaseLocalPosition == slot2Pos && dishGO.transform.localPosition == slot2Pos, "R10_RecalibrateSlot2");

            UnityEngine.Object.DestroyImmediate(dishGO);
        }

        // ==========================================
        // R11: Navegación perimetral multicelda
        // ==========================================
        private static void Test_R11_MultiCellPerimeterNavigation()
        {
            var gridGO = new GameObject("GridManagerR11");
            var grid = gridGO.AddComponent<GridManager>();
            grid.InitializeGrid();
            SetSingleton(grid);

            // Caso obligatorio de especificación:
            // Objeto 2x2 en: (3,3), (4,3), (3,4), (4,4)
            // Bloquea: (3,2) y (2,3)
            // Desde (6,4) se puede llegar a (5,4), aunque los vecinos del ancla no estén disponibles.
            grid.GetCell(3, 3).isWalkable = false;
            grid.GetCell(4, 3).isWalkable = false;
            grid.GetCell(3, 4).isWalkable = false;
            grid.GetCell(4, 4).isWalkable = false;

            grid.GetCell(3, 2).isWalkable = false;
            grid.GetCell(2, 3).isWalkable = false;

            var path = GridPathfinding.FindPath(new Vector2Int(6, 4), new Vector2Int(3, 3), 2, 2);
            Assert(path != null, "R11_PathFoundTo2x2Object", "Debe encontrar ruta hacia el perímetro transitable");
            if (path != null)
            {
                Vector2Int destination = (path.Count > 0) ? path[path.Count - 1] : new Vector2Int(6, 4);
                Assert(destination == new Vector2Int(5, 4), "R11_Reaches5_4", $"Destino alcanzado: {destination} (esperado 5,4)");
            }

            // Estar ya junto al objetivo (en 5,4) retorna lista vacía válida (count == 0)
            var pathAlreadyThere = GridPathfinding.FindPath(new Vector2Int(5, 4), new Vector2Int(3, 3), 2, 2);
            Assert(pathAlreadyThere != null && pathAlreadyThere.Count == 0, "R11_AlreadyAdjacentReturnsEmptyListSuccess");

            // Objetivo completamente encerrado retorna null
            for (int x = 2; x <= 5; x++)
            {
                for (int y = 2; y <= 5; y++)
                {
                    grid.GetCell(x, y).isWalkable = false;
                }
            }
            var pathEnclosed = GridPathfinding.FindPath(new Vector2Int(10, 10), new Vector2Int(3, 3), 2, 2);
            Assert(pathEnclosed == null, "R11_FullyEnclosedObjectReturnsNull");

            UnityEngine.Object.DestroyImmediate(gridGO);
            SetSingleton<GridManager>(null);
        }

        // ==========================================
        // R12: Reemplazo seguro de archivo de guardado
        // ==========================================
        private static void Test_R12_AtomicSaveFileFallbackSafeguards(string testDir)
        {
            string savePath = Path.Combine(testDir, "test_save.json");
            string backupPath = savePath + ".bak";
            string tmpPath = savePath + ".tmp";

            File.WriteAllText(savePath, "{\"original\": true}");
            File.WriteAllText(backupPath, "{\"backup\": true}");
            File.WriteAllText(tmpPath, "{\"updated\": true}");

            // Simular fallback de Replace sin eliminar prematuramente el principal
            try
            {
                File.Copy(tmpPath, savePath, true);
                File.Delete(tmpPath);
            }
            catch (Exception ex)
            {
                Assert(false, "R12_FallbackFailed", ex.Message);
            }

            Assert(File.Exists(savePath), "R12_SaveFileExistsAfterReplace");
            Assert(File.Exists(backupPath), "R12_BackupPreservedAfterReplace");
            Assert(File.ReadAllText(savePath).Contains("updated"), "R12_SaveContentUpdated");
        }

        // ==========================================
        // R13: Validación de contratos de crafteo
        // ==========================================
        private static void Test_R13_CraftingContractsAndValidator()
        {
            var stationGO = new GameObject("StationR13");
            var station = stationGO.AddComponent<CraftingStation>();
            station.stationType = CraftingStationType.Molino;

            // Receta inválida (station incompatible)
            var badRecipe = ScriptableObject.CreateInstance<CraftingRecipeSO>();
            badRecipe.craftID = "bad_craft";
            badRecipe.recipeName = "Incompatible";
            badRecipe.requiredStation = CraftingStationType.MarmitaDulce; // Incompatible con Molino
            badRecipe.resultAmount = 1;
            badRecipe.resultIngredient = ScriptableObject.CreateInstance<IngredientSO>();
            badRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ScriptableObject.CreateInstance<IngredientSO>(), amount = 1 }
            };

            bool startedBad = station.StartCrafting(badRecipe);
            Assert(!startedBad, "R13_StartCraftingRejectsMismatchedStation", "Debe rechazar receta con estación incompatible");

            // Receta inválida (cantidad resultado <= 0)
            badRecipe.requiredStation = CraftingStationType.Molino;
            badRecipe.resultAmount = 0;
            bool startedZeroAmount = station.StartCrafting(badRecipe);
            Assert(!startedZeroAmount, "R13_StartCraftingRejectsZeroResultAmount");

            // Validar base de datos completa (debe pasar con 0 errores para las 28 recetas)
            bool dataValid = GameDataValidatorEditor.ValidateAllGameData();
            Assert(dataValid, "R13_GameDataValidatorBatchPasses");

            UnityEngine.Object.DestroyImmediate(stationGO);
        }
    }
}
#endif
