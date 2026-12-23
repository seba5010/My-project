#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-SAVE-FIXTURE-001-OC (19/10/2026).
    ///
    /// Fixtures EditMode de migración, backup y roundtrip de SaveManager (v1..v7).
    /// Alcance estricto: SOLO LECTURA sobre el save real del jugador. Todas las
    /// escrituras se realizan en un directorio temporal exclusivo por test; SetUp
    /// fotografía los bytes del save/backup reales y TearDown verifica que sigan
    /// intactos (misma existencia, tamaño y contenido).
    ///
    /// Esta suite NO corrige producto: si un caso falla se reporta como hallazgo
    /// para una tarjeta FIX de dirección.
    /// </summary>
    [Category("VDC_SAVE_FIXTURE_001_OC")]
    public class SaveMigrationEditModeTests
    {
        private const string SaveFileName = "villadelchef_save.json";
        private static readonly string RealSavePath = Path.Combine(Application.persistentDataPath, SaveFileName);
        private static readonly string RealBackupPath = RealSavePath + ".bak";

        private GameObject managerObject;
        private SaveManager manager;
        private string tempDirectory;
        private string savePath;
        private string backupPath;
        private string tempPath;

        private bool realSaveExisted;
        private byte[] realSaveBytes;
        private bool realBackupExisted;
        private byte[] realBackupBytes;

        [SetUp]
        public void SetUp()
        {
            SnapshotRealFiles();

            tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "VDC_SaveMigrationTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);

            savePath = Path.Combine(tempDirectory, SaveFileName);
            backupPath = savePath + ".bak";
            tempPath = savePath + ".tmp";

            CreateManager();
        }

        [TearDown]
        public void TearDown()
        {
            DestroyManager();

            try
            {
                if (Directory.Exists(tempDirectory))
                {
                    Directory.Delete(tempDirectory, true);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveMigrationTests] No se pudo limpiar {tempDirectory}: {ex.Message}");
            }

            // Invariante global: ningún test puede tocar el save real del jugador.
            AssertRealFilesUntouched();
        }

        [Test]
        public void OutsideRestaurant_SavePreservesTablesAndSlots()
        {
            var data = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 900);
            data.tableServings.Add(new TableServingSaveEntry());
            data.surfaceSlotHosts.Add(new SurfaceSlotHostSaveEntry());
            manager.CurrentSave = data;
            Assert.IsTrue(manager.SaveGame());
            var saved = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Assert.AreEqual(data.tableServings.Count, saved.tableServings.Count);
            Assert.IsNotEmpty(saved.tableServings);
            Assert.IsNotEmpty(saved.surfaceSlotHosts);
        }

        [Test]
        public void LateAffinityService_HydratesFromJsonAndSavesChanges()
        {
            var data = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION };
            string key = CharacterAffinityService.NormalizePairKey("alex", "diego");
            data.characterAffinityScores[key] = -32;
            WriteSave(data);
            manager.LoadOrCreateData();
            var service = managerObject.AddComponent<CharacterAffinityService>();
            typeof(CharacterAffinityService).GetMethod("BindSave", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(service, new object[] { manager });
            Assert.AreEqual(-32, service.GetAffinity("diego", "alex"));
            service.SetAffinity("alex", "diego", 47);
            Assert.IsTrue(manager.SaveGame());
            var saved = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Assert.AreEqual(47, saved.characterAffinityScores[key]);

            manager.CurrentSave = new SaveData();
            Assert.IsTrue(manager.SaveGame());
            Assert.IsEmpty(manager.CurrentSave.characterAffinityScores);
            Assert.IsFalse(service.HasAffinity("alex", "diego"));
        }

        [Test]
        public void VersionlessSave_MigratesAndRequiresConfirmationToReplace()
        {
            const string legacy = "{\"level\":4,\"experience\":37,\"coins\":987,\"economyPriceVersion\":1}";
            File.WriteAllText(savePath, legacy);
            manager.LoadOrCreateData();
            Assert.IsTrue(manager.CanContinueGame());
            Assert.IsTrue(manager.CurrentSave.prologueCompleted);
            Assert.IsTrue(manager.CurrentSave.starterItemsGranted);
            Assert.AreEqual(37, manager.CurrentSave.experience);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
            Assert.AreEqual(legacy, File.ReadAllText(backupPath));
        }

        [Test]
        public void V2Migration_DoesNotCaptureSceneOrRotateBackupTwice()
        {
            var data = CreateRichSave(2, 800);
            WriteSave(data);
            string original = File.ReadAllText(savePath);
            int captures = 0;
            manager.OnSaveGame += _ => captures++;
            manager.LoadOrCreateData();
            Assert.AreEqual(0, captures);
            Assert.AreEqual(original, File.ReadAllText(backupPath));
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
        }

        [Test]
        public void Quit_KeepsManagerAvailableDuringFinalSync()
        {
            manager.CurrentSave = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 700);
            bool syncAvailable = false;
            manager.OnSaveGame += _ => syncAvailable = SaveManager.Instance == manager;
            var flag = typeof(SaveManager).GetField("_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic);
            object previous = flag.GetValue(null);
            try
            {
                typeof(SaveManager).GetMethod("FinishSession", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(manager, new object[] { false });
                Assert.IsTrue(syncAvailable);
                Assert.IsNull(SaveManager.ExistingInstance);
            }
            finally { flag.SetValue(null, previous); }
        }

        [TestCase(true, 0)]
        [TestCase(false, 3)]
        public void EmptyInventory_RespectsStarterGrant(bool granted, int expected)
        {
            manager.CurrentSave = new SaveData { starterItemsGranted = granted };
            var inventory = managerObject.AddComponent<VillaDelChef.Inventory.InventoryManager>();
            var item = ScriptableObject.CreateInstance<IngredientSO>();
            try
            {
                item.ingredientID = "test_starter";
                inventory.defaultStartingItems.Add(new IngredientRequirement { ingredient = item, amount = 3 });
                typeof(VillaDelChef.Inventory.InventoryManager).GetMethod("LoadFromSaveOrDefaults",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(inventory, null);
                Assert.AreEqual(expected, inventory.GetItemCount(item.ingredientID));
            }
            finally { UnityEngine.Object.DestroyImmediate(item); }
        }

        // ------------------------------------------------------------------
        // T1 — Save de la versión actual: carga sin reescribir el archivo.
        // ------------------------------------------------------------------
        [Test]
        public void T1_CurrentVersionSave_LoadsWithoutRewritingFile()
        {
            SaveData rich = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 1234);
            WriteSave(rich);
            byte[] before = File.ReadAllBytes(savePath);

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.IsNotNull(loaded);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, loaded.saveVersion);
            Assert.AreEqual(1234, loaded.coins);
            Assert.AreEqual("alex", loaded.selectedHelperCharacterID);
            Assert.AreEqual(2, loaded.quests.Count);

            QuestSaveData quest = loaded.quests.Find(q => q.questID == "quest_linea_01");
            Assert.IsNotNull(quest);
            Assert.AreEqual("don_ramon", quest.merchantID);
            Assert.AreEqual(2, quest.merchantArcProgress);
            Assert.IsTrue(quest.isAccepted);

            Assert.AreEqual(2, loaded.phoneCartItems.Count);
            Assert.AreEqual("ing_tomate", loaded.phoneCartItems[0].itemID);
            Assert.AreEqual(4, loaded.phoneCartItems[0].quantity);

            Assert.AreEqual(2, loaded.placedFurniture.Count);
            PlacedFurnitureData chair = loaded.placedFurniture.Find(f => f.instanceID == "furn_002");
            Assert.IsNotNull(chair);
            Assert.AreEqual("furn_001", chair.surfaceHostID);
            Assert.AreEqual(2, chair.surfaceSlot);

            Assert.GreaterOrEqual(manager.OfflineSecondsElapsed, 30);
            Assert.LessOrEqual(manager.OfflineSecondsElapsed, 180);
            Assert.IsFalse(manager.RestoredFromBackup);

            CollectionAssert.AreEqual(
                before,
                File.ReadAllBytes(savePath),
                "Cargar un save de la versión actual no debe reescribir el archivo.");
        }

        // ------------------------------------------------------------------
        // T2 — Versión anterior (v6 -> v7): migra y conserva quests,
        //      helper, carrito y muebles; rota el save anterior a .bak.
        // ------------------------------------------------------------------
        [Test]
        public void T2_PreviousVersion_MigratesToCurrent_AndKeepsFeatureData()
        {
            WriteSave(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION - 1, 888));

            manager.LoadOrCreateData();

            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
            Assert.AreEqual(888, manager.CurrentSave.coins);
            Assert.AreEqual("alex", manager.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(2, manager.CurrentSave.quests.Count);
            Assert.AreEqual(2, manager.CurrentSave.phoneCartItems.Count);
            Assert.AreEqual(2, manager.CurrentSave.placedFurniture.Count);
            Assert.IsFalse(manager.RestoredFromBackup);

            SaveData onDisk = ReadSave();
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, onDisk.saveVersion);

            Assert.IsTrue(File.Exists(backupPath), "La migración debe rotar el save anterior a .bak.");
            Assert.AreEqual(
                SaveManager.CURRENT_SAVE_VERSION - 1,
                ReadSave(backupPath).saveVersion,
                "El backup debe conservar el contenido anterior a la migración.");
        }

        // ------------------------------------------------------------------
        // T3 — Save legado v1 con progreso: migra v1 -> v2 -> v3 -> v7.
        // ------------------------------------------------------------------
        [Test]
        public void T3_LegacyV1WithProgress_MigratesThroughAllSteps()
        {
            SaveData legacy = new SaveData
            {
                saveVersion = 1,
                economyPriceVersion = 1,
                coins = 500,
                level = 3,
                experience = 120,
                reputation = 14
            };
            legacy.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 2 });
            WriteSave(legacy);

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, loaded.saveVersion);
            Assert.IsTrue(loaded.hasStartedGame, "Un save v1 con progreso debe continuar la partida, no reiniciarla.");
            Assert.IsTrue(loaded.starterItemsGranted);
            Assert.IsTrue(loaded.prologueCompleted);
            Assert.AreEqual("Chef", loaded.playerName);
            Assert.AreEqual("alex", loaded.selectedPlayerCharacterID);
            Assert.IsTrue(loaded.playerCharacterLocked);
            Assert.IsFalse(loaded.restaurantOpen, "ADR-ORDER-01 exige cargar con el restaurante cerrado.");
            Assert.AreEqual(500, loaded.coins);
            Assert.AreEqual(1, loaded.inventory.Count);
            Assert.AreEqual("ing_tomate", loaded.inventory[0].itemID);
            Assert.AreEqual(2, loaded.inventory[0].amount);
        }

        // ------------------------------------------------------------------
        // T3b — Save legado v1 sin progreso: NO debe fabricar progreso.
        // ------------------------------------------------------------------
        [Test]
        public void T3b_LegacyV1FreshState_DoesNotFakeProgress()
        {
            WriteSave(new SaveData
            {
                saveVersion = 1,
                coins = 250,
                level = 1,
                experience = 0,
                reputation = 10
            });

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, loaded.saveVersion);
            Assert.IsFalse(loaded.hasStartedGame, "Un save v1 sin progreso no debe marcar la partida como iniciada.");
            Assert.IsFalse(loaded.prologueCompleted);
            Assert.IsFalse(loaded.restaurantOpen);
            Assert.AreEqual(string.Empty, loaded.playerName);
        }

        // ------------------------------------------------------------------
        // T4 — Principal truncado + backup válido: restaura el backup y,
        //      al autoguardar, NO sobrescribe ese backup con el corrupto.
        // ------------------------------------------------------------------
        [Test]
        public void T4_TruncatedPrimaryWithValidBackup_RestoresBackup_AndPreservesIt()
        {
            WriteSave(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 777), backupPath);

            string validJson = ToJson(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 111));
            File.WriteAllText(savePath, validJson.Substring(0, Math.Max(10, validJson.Length / 3)));

            manager.LoadOrCreateData();

            Assert.IsTrue(manager.RestoredFromBackup, "Con el principal truncado debe restaurarse el backup.");
            Assert.AreEqual(777, manager.CurrentSave.coins);
            Assert.AreEqual("alex", manager.CurrentSave.selectedHelperCharacterID);

            byte[] backupBeforeAutosave = File.ReadAllBytes(backupPath);
            Assert.IsTrue(manager.SaveGame(), "El autoguardado posterior a una restauración debe completarse.");
            Assert.IsFalse(manager.RestoredFromBackup);

            CollectionAssert.AreEqual(
                backupBeforeAutosave,
                File.ReadAllBytes(backupPath),
                "Tras restaurar, el backup válido no debe sobrescribirse con el principal corrupto.");
            Assert.AreEqual(777, ReadSave().coins, "El principal reescrito debe conservar los datos restaurados.");
        }

        // ------------------------------------------------------------------
        // T5 — Principal truncado sin backup: crea partida por defecto.
        // ------------------------------------------------------------------
        [Test]
        public void T5_TruncatedPrimaryWithoutBackup_CreatesFreshDefault()
        {
            string validJson = ToJson(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 555));
            File.WriteAllText(savePath, validJson.Substring(0, Math.Max(10, validJson.Length / 4)));

            manager.LoadOrCreateData();

            Assert.IsFalse(manager.RestoredFromBackup);
            Assert.IsNotNull(manager.CurrentSave);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, manager.CurrentSave.coins, "La partida por defecto usa 250000 CLP.");
            Assert.IsFalse(manager.CurrentSave.hasStartedGame);

            SaveData onDisk = ReadSave();
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, onDisk.saveVersion);
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, onDisk.coins);
        }

        // ------------------------------------------------------------------
        // T6 — Principal y backup truncados: crea partida por defecto.
        // ------------------------------------------------------------------
        [Test]
        public void T6_TruncatedPrimaryAndBackup_CreatesFreshDefault()
        {
            string validJson = ToJson(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 999));
            string truncated = validJson.Substring(0, Math.Max(10, validJson.Length / 5));
            File.WriteAllText(savePath, truncated);
            File.WriteAllText(backupPath, truncated);

            manager.LoadOrCreateData();

            Assert.IsFalse(manager.RestoredFromBackup);
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, manager.CurrentSave.coins);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);
        }

        // ------------------------------------------------------------------
        // T7 — Rotación de backup en guardados sucesivos y limpieza del .tmp.
        // ------------------------------------------------------------------
        [Test]
        public void T7_SaveGame_RotatesBackup_AndLeavesNoTempFile()
        {
            manager.LoadOrCreateData(); // Sin archivos: partida por defecto (250000 CLP).
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, manager.CurrentSave.coins);
            Assert.IsTrue(File.Exists(savePath));
            Assert.IsFalse(File.Exists(backupPath), "El primer guardado no tiene un 'anterior' que respaldar.");

            manager.CurrentSave.coins = 999;
            Assert.IsTrue(manager.SaveGame());
            Assert.AreEqual(999, ReadSave().coins);
            Assert.IsTrue(File.Exists(backupPath), "El segundo guardado debe crear el backup con el estado anterior.");
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, ReadSave(backupPath).coins);

            manager.CurrentSave.coins = 1000;
            Assert.IsTrue(manager.SaveGame());
            Assert.AreEqual(1000, ReadSave().coins);
            Assert.AreEqual(999, ReadSave(backupPath).coins, "El backup debe contener el guardado inmediatamente anterior.");
            Assert.IsFalse(File.Exists(tempPath), "No debe quedar un .tmp tras guardar.");
            Assert.IsFalse(manager.isSaveDirty);
        }

        // ------------------------------------------------------------------
        // T8 — Roundtrip: guardar y recargar quests, helper, carrito y muebles.
        // ------------------------------------------------------------------
        [Test]
        public void T8_SaveAndReload_RoundTripsQuestsHelperCartAndFurniture()
        {
            manager.LoadOrCreateData(); // Partida por defecto.
            SaveData data = manager.CurrentSave;

            data.coins = 4321;
            data.selectedHelperCharacterID = "dafne";
            data.helperChefOutfit = CharacterOutfit.ChefBlack;
            data.quests.Add(new QuestSaveData
            {
                questID = "quest_roundtrip",
                currentProgress = 3,
                isCompleted = false,
                merchantID = "don_ramon",
                relationshipChange = 2,
                merchantArcProgress = 1,
                isAccepted = true
            });
            data.phoneCartItems.Add(new PhoneCartLine("ing_palta", 5));
            data.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "table_2x2",
                gridX = 8,
                gridY = 2,
                rotationDegrees = 270,
                instanceID = "furn_rt"
            });

            Assert.IsTrue(manager.SaveGame());

            SaveData reloaded = Reload();
            Assert.AreEqual(4321, reloaded.coins);
            Assert.AreEqual("dafne", reloaded.selectedHelperCharacterID);
            Assert.AreEqual(CharacterOutfit.ChefBlack, reloaded.helperChefOutfit);

            QuestSaveData quest = reloaded.quests.Find(q => q.questID == "quest_roundtrip");
            Assert.IsNotNull(quest);
            Assert.AreEqual("don_ramon", quest.merchantID);
            Assert.AreEqual(2, quest.relationshipChange);
            Assert.AreEqual(1, quest.merchantArcProgress);
            Assert.IsTrue(quest.isAccepted);

            Assert.AreEqual(1, reloaded.phoneCartItems.Count);
            Assert.AreEqual("ing_palta", reloaded.phoneCartItems[0].itemID);
            Assert.AreEqual(5, reloaded.phoneCartItems[0].quantity);

            PlacedFurnitureData furniture = reloaded.placedFurniture.Find(f => f.instanceID == "furn_rt");
            Assert.IsNotNull(furniture);
            Assert.AreEqual(270, furniture.rotationDegrees);
            Assert.AreEqual(8, furniture.gridX);
        }

        // ------------------------------------------------------------------
        // T9 — JSON mínimo sin listas: normaliza colecciones sin excepción.
        // ------------------------------------------------------------------
        [Test]
        public void T9_MinimalJsonWithoutLists_LoadsWithNormalizedCollections()
        {
            File.WriteAllText(savePath, "{\"saveVersion\":7,\"economyPriceVersion\":1,\"coins\":321,\"level\":2}");

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.IsNotNull(loaded);
            Assert.AreEqual(321, loaded.coins);
            Assert.AreEqual(2, loaded.level);
            Assert.IsNotNull(loaded.inventory);
            Assert.IsNotNull(loaded.quests);
            Assert.IsNotNull(loaded.phoneCartItems);
            Assert.IsNotNull(loaded.placedFurniture);
            Assert.IsNotNull(loaded.deliveryCounterDishes);
            Assert.IsNotNull(loaded.activeCookingStations);
        }

        // ------------------------------------------------------------------
        // T10 — Verificación explícita del invariante de aislamiento.
        // ------------------------------------------------------------------
        [Test]
        public void T10_TestHarness_NeverTouchesRealPlayerSave()
        {
            Assert.AreEqual(realSaveExisted, File.Exists(RealSavePath));
            Assert.AreEqual(realBackupExisted, File.Exists(RealBackupPath));

            manager.LoadOrCreateData();
            manager.CurrentSave.coins = 987654;
            Assert.IsTrue(manager.SaveGame());
            Assert.AreEqual(987654, ReadSave().coins);

            AssertRealFilesUntouched();
        }

        [Test]
        public void T11_CurrentSave_LoadsClosedInMemory_WithoutRewritingFile()
        {
            SaveData source = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 444);
            source.restaurantOpen = true;
            WriteSave(source);
            byte[] before = File.ReadAllBytes(savePath);
            bool? openObservedByLoadListener = null;
            manager.OnLoadGame += data => openObservedByLoadListener = data.restaurantOpen;

            manager.LoadOrCreateData();

            Assert.IsFalse(manager.CurrentSave.restaurantOpen);
            Assert.AreEqual(false, openObservedByLoadListener);
            CollectionAssert.AreEqual(before, File.ReadAllBytes(savePath),
                "Aplicar la política runtime no debe reescribir silenciosamente un save vigente.");
        }

        [Test]
        public void T12_BackupRestore_LoadsClosed_AndPreservesBackupBytes()
        {
            File.WriteAllText(savePath, "{truncated");
            SaveData backup = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 555);
            backup.restaurantOpen = true;
            WriteSave(backup, backupPath);
            byte[] backupBefore = File.ReadAllBytes(backupPath);

            manager.LoadOrCreateData();

            Assert.IsTrue(manager.RestoredFromBackup);
            Assert.IsFalse(manager.CurrentSave.restaurantOpen);
            Assert.AreEqual(555, manager.CurrentSave.coins);
            CollectionAssert.AreEqual(backupBefore, File.ReadAllBytes(backupPath));
        }

        [Test]
        public void T14_LegacySave_AdoptsStarterLayoutAndPreservesCustomFurnitureAndJobs()
        {
            SaveData source = CreateRichSave(14, 777);
            source.starterLayoutInitialized = false;
            source.starterLayoutVersion = 0;
            source.hasSavedFurnitureLayout = true;
            source.placedFurniture.Clear();
            source.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "kitchen_worktop",
                gridX = 21,
                gridY = 4,
                rotationDegrees = 90,
                instanceID = "custom_worktop"
            });
            source.activeCookingStations.Clear();
            source.activeCookingStations.Add(new CookingStationSaveEntry
            {
                instanceID = "custom_stove_job",
                stationID = "stove_01",
                gridX = 12,
                gridY = 1,
                currentRecipeID = "rec_humita",
                currentTimer = 12f,
                totalTimer = 20f,
                isCooking = true
            });
            WriteSave(source);

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, loaded.saveVersion);
            Assert.IsTrue(loaded.starterLayoutInitialized,
                "Una partida antigua debe marcarse inicializada para que el organizador no la reacomode.");
            Assert.AreEqual(VillaDelChef.Building.KitchenLayoutPlan.Version, loaded.starterLayoutVersion);
            PlacedFurnitureData custom = loaded.placedFurniture.Find(f => f.instanceID == "custom_worktop");
            Assert.IsNotNull(custom);
            Assert.AreEqual(21, custom.gridX);
            Assert.AreEqual(4, custom.gridY);
            Assert.AreEqual(90, custom.rotationDegrees);
            Assert.AreEqual(1, loaded.activeCookingStations.Count);
            Assert.AreEqual("rec_humita", loaded.activeCookingStations[0].currentRecipeID);
            Assert.IsTrue(loaded.activeCookingStations[0].isCooking,
                "La migración no debe borrar trabajos de cocina activos.");

            SaveData onDisk = ReadSave();
            Assert.IsTrue(onDisk.starterLayoutInitialized);
            Assert.IsNotNull(onDisk.placedFurniture.Find(f => f.instanceID == "custom_worktop"));
            Assert.AreEqual("rec_humita", onDisk.activeCookingStations[0].currentRecipeID);
        }

        [Test]
        public void T13_SaveSchema_DoesNotPersistRuntimeServiceTickets()
        {
            string json = JsonUtility.ToJson(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 666));

            StringAssert.DoesNotContain("customerSessionId", json);
            StringAssert.DoesNotContain("pendingDinerOrders", json);
            StringAssert.DoesNotContain("activeServiceTickets", json);
            Assert.IsNull(typeof(SaveData).GetField("customerSessionId"));
            Assert.IsNull(typeof(SaveData).GetField("pendingDinerOrders"));
            Assert.IsNull(typeof(SaveData).GetField("activeServiceTickets"));
        }

        [Test]
        public void T15_LoadListenerFailure_DoesNotFallbackOrBlockOtherListeners()
        {
            WriteSave(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 1234));

            bool healthyListenerCalled = false;
            manager.OnLoadGame += _ => throw new InvalidOperationException("fallo intencional del listener de carga");
            manager.OnLoadGame += _ => healthyListenerCalled = true;

            bool previousIgnore = false;
            try { previousIgnore = LogAssert.ignoreFailingMessages; LogAssert.ignoreFailingMessages = true; } catch { }
            try
            {
                Assert.DoesNotThrow(() => manager.LoadOrCreateData());
            }
            finally
            {
                try { LogAssert.ignoreFailingMessages = previousIgnore; } catch { }
            }

            Assert.IsFalse(manager.RestoredFromBackup,
                "Un listener roto no debe hacer que se descarte el save principal.");
            Assert.AreEqual(1234, manager.CurrentSave.coins,
                "El save principal debía conservarse a pesar del listener roto.");
            Assert.IsTrue(healthyListenerCalled,
                "Los listeners posteriores deben recibir la carga aunque uno anterior falle.");
        }

        [Test]
        public void T16_SaveListenerFailure_DoesNotAbortSaveOrLeaveTempFile()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.coins = 4321;
            manager.OnSaveGame += _ => throw new InvalidOperationException("fallo intencional del listener de guardado");

            bool saved = false;
            bool previousIgnore = false;
            try { previousIgnore = LogAssert.ignoreFailingMessages; LogAssert.ignoreFailingMessages = true; } catch { }
            try
            {
                Assert.DoesNotThrow(() => saved = manager.SaveGame());
            }
            finally
            {
                try { LogAssert.ignoreFailingMessages = previousIgnore; } catch { }
            }

            Assert.IsTrue(saved, "Un listener auxiliar roto no debe abortar el guardado.");
            Assert.AreEqual(4321, ReadSave().coins);
            Assert.IsFalse(File.Exists(tempPath), "El guardado fallido no debe dejar el archivo .tmp huérfano.");
        }

        [Test]
        public void T17_ChapterSentinels_JsonRoundTripPreservesLegitimateZeroAndFalseValues()
        {
            SaveData source = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 321);
            source.totalMisionesCompletadas = 0;
            source.progresoGeneral = 0f;
            source.estacionActual = 0;
            source.ch15Unlocked = true;
            source.usarCompresion = false;

            SaveData loaded = JsonUtility.FromJson<SaveData>(ToJson(source));

            Assert.IsNotNull(loaded);
            Assert.AreEqual(0, loaded.totalMisionesCompletadas);
            Assert.AreEqual(0f, loaded.progresoGeneral);
            Assert.AreEqual(0, loaded.estacionActual);
            Assert.IsTrue(loaded.ch15Unlocked);
            Assert.IsFalse(loaded.usarCompresion,
                "false es una preferencia válida en v16 y no debe confundirse con un campo ausente.");
        }

        [Test]
        public void T18_LegacyV15WithoutNullableChapterFields_MigratesCompressionDefault()
        {
            File.WriteAllText(
                savePath,
                "{\"saveVersion\":15,\"economyPriceVersion\":1,\"coins\":654,\"level\":2}",
                new System.Text.UTF8Encoding(false));

            manager.LoadOrCreateData();
            SaveData loaded = manager.CurrentSave;

            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, loaded.saveVersion);
            Assert.AreEqual(654, loaded.coins);
            Assert.IsTrue(loaded.usarCompresion,
                "Las partidas anteriores a v16 usaban compresión activada por defecto.");
            Assert.IsNotNull(loaded.historialGuardados);
            Assert.IsNotNull(loaded.listaMisiones);

            SaveData persisted = ReadSave();
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, persisted.saveVersion);
            Assert.IsTrue(persisted.usarCompresion);
        }

        [Test]
        public void QG09_InvalidTimestampsGrantNoOfflineProgress()
        {
            foreach (long timestamp in new[] { 0L, -1L, long.MinValue, long.MaxValue })
            {
                var data = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 1234);
                data.lastSaveTimestampSeconds = timestamp;
                WriteSave(data);
                manager.LoadOrCreateData();

                Assert.AreEqual(1234, manager.CurrentSave.coins);
                Assert.AreEqual(0L, manager.OfflineSecondsElapsed, $"timestamp = {timestamp}");
            }
        }

        [Test]
        public void QG09_PrimaryAndBackupCapOfflineProgressAtEightHours()
        {
            var data = CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 1234);
            data.lastSaveTimestampSeconds = 1;
            WriteSave(data, backupPath);
            manager.LoadOrCreateData();
            Assert.IsTrue(manager.RestoredFromBackup);
            Assert.AreEqual(28800L, manager.OfflineSecondsElapsed);

            WriteSave(data);
            manager.LoadOrCreateData();
            Assert.IsFalse(manager.RestoredFromBackup);
            Assert.AreEqual(28800L, manager.OfflineSecondsElapsed);
        }

        [Test]
        public void QG10_BothRoutesNormalizeNullCollectionsAndPreserveExistingData()
        {
            var direct = new SaveData();
            var managed = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION };
            var collections = Array.FindAll(typeof(SaveData).GetFields(BindingFlags.Instance | BindingFlags.Public),
                field => typeof(System.Collections.IList).IsAssignableFrom(field.FieldType)
                      || typeof(System.Collections.IDictionary).IsAssignableFrom(field.FieldType));
            foreach (var field in collections)
            {
                field.SetValue(direct, null);
                field.SetValue(managed, null);
            }

            direct.NormalizeCollections();
            var normalize = typeof(SaveManager).GetMethod("NormalizeCollections",
                BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(normalize);
            normalize.Invoke(manager, new object[] { managed });

            foreach (var field in collections)
            {
                Assert.IsNotNull(field.GetValue(direct), "SaveData." + field.Name);
                Assert.IsNotNull(field.GetValue(managed), "SaveManager -> " + field.Name);
            }

            direct.recipeBookFavorites.Add("rec_test");
            direct.completedObjectives.Add("CH01");
            direct.ocupacionGrilla["A"] = true;
            normalize.Invoke(manager, new object[] { direct });
            CollectionAssert.AreEqual(new[] { "rec_test" }, direct.recipeBookFavorites);
            CollectionAssert.AreEqual(new[] { "CH01" }, direct.completedObjectives);
            Assert.IsTrue(direct.ocupacionGrilla["A"]);
        }

        [Test]
        public void QG11_LegacyAndCurrentSavesMergeBothCampaignFields()
        {
            foreach (int version in new[] { 13, SaveManager.CURRENT_SAVE_VERSION })
            {
                foreach (string key in new[] { "campañaGlobalCompletada", "campanaGlobalCompletada" })
                {
                    string json = "{\"saveVersion\":" + version + ",\"economyPriceVersion\":1,\"" + key + "\":true}";
                    File.WriteAllText(savePath, json, new System.Text.UTF8Encoding(false));
                    manager.LoadOrCreateData();

                    Assert.IsTrue(manager.CurrentSave.campañaGlobalCompletada, key);
                    Assert.IsTrue(manager.CurrentSave.campanaGlobalCompletada, key);
                    if (version == SaveManager.CURRENT_SAVE_VERSION)
                        Assert.IsTrue(manager.SaveGame());

                    SaveData persisted = ReadSave();
                    Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, persisted.saveVersion);
                    Assert.IsTrue(persisted.campañaGlobalCompletada, key);
                    Assert.IsTrue(persisted.campanaGlobalCompletada, key);
                }
            }
        }

        [Test]
        public void QG11_Chapter12PersistsCompletionUnderBothNames()
        {
            WriteSave(CreateRichSave(SaveManager.CURRENT_SAVE_VERSION, 1234));
            manager.LoadOrCreateData();
            var chapter = managerObject.AddComponent<VillaDelChef.Narrative.Chapter12_CampanaCompleta>();
            chapter.Initialize();
            Assert.IsFalse(chapter.IsCampañaGlobalCompletada());
            manager.LoadOrCreateData();
            chapter.campañaGlobalCompletada = true;
            Assert.IsTrue(manager.SaveGame());

            SaveData persisted = ReadSave();
            Assert.IsTrue(persisted.campañaGlobalCompletada);
            Assert.IsTrue(persisted.campanaGlobalCompletada);

            chapter.campañaGlobalCompletada = false;
            manager.LoadOrCreateData();
            Assert.IsTrue(chapter.IsCampañaGlobalCompletada());
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------
        private void CreateManager()
        {
            // Crear el objeto inactivo permite inyectar saveFilePath y _instance
            // ANTES de que Awake se ejecute. Si se activa primero, Awake carga el
            // save real del jugador y luego el test lo reemplaza por el temporal.
            managerObject = new GameObject("SaveManager_MigrationTest");
            managerObject.SetActive(false);
            manager = managerObject.AddComponent<SaveManager>();

            FieldInfo pathField = typeof(SaveManager).GetField(
                "saveFilePath", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(pathField, "No se encontró saveFilePath (contrato interno de SaveManager).");
            pathField.SetValue(manager, savePath);

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(instanceField, "No se encontró _instance (contrato interno de SaveManager).");
            instanceField.SetValue(null, manager);

            managerObject.SetActive(true);
        }

        private void DestroyManager()
        {
            if (managerObject != null)
            {
                UnityEngine.Object.DestroyImmediate(managerObject);
            }

            managerObject = null;
            manager = null;

            FieldInfo instanceField = typeof(SaveManager).GetField(
                "_instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (instanceField != null)
            {
                instanceField.SetValue(null, null);
            }
        }

        private SaveData Reload()
        {
            DestroyManager();
            CreateManager();
            manager.LoadOrCreateData();
            return manager.CurrentSave;
        }

        private static SaveData CreateRichSave(int version, int coins)
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            SaveData data = new SaveData
            {
                saveVersion = version,
                economyPriceVersion = 1,
                coins = coins,
                experience = 130,
                level = 6,
                reputation = 24,
                currentDay = 3,
                gameDay = 3,
                gameTimeMinutes = 615,
                hasStartedGame = true,
                starterItemsGranted = true,
                playerName = "Sebas",
                selectedPlayerCharacterID = "dafne",
                selectedChefOutfit = CharacterOutfit.ChefBlack,
                playerCharacterLocked = true,
                prologueCompleted = true,
                selectedHelperCharacterID = "alex",
                helperChefOutfit = CharacterOutfit.ChefWhite,
                helperIntroTriggered = true,
                restaurantOpen = true,
                lastSaveTimestampSeconds = now - 35
            };

            data.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 7 });
            data.inventory.Add(new InventoryItemEntry { itemID = "ing_palta", amount = 3 });
            data.unlockedRecipes.Add("rec_completo_italiano");
            data.unlockedRecipes.Add("rec_steak");

            data.quests.Add(new QuestSaveData
            {
                questID = "quest_linea_01",
                currentProgress = 2,
                isCompleted = false,
                merchantID = "don_ramon",
                relationshipChange = 1,
                merchantArcProgress = 2,
                isAccepted = true
            });
            data.quests.Add(new QuestSaveData
            {
                questID = "quest_linea_02",
                currentProgress = 5,
                isCompleted = true,
                merchantID = "dona_rosa",
                relationshipChange = 2,
                merchantArcProgress = 3,
                isAccepted = true
            });

            data.phoneCartItems.Add(new PhoneCartLine("ing_tomate", 4));
            data.phoneCartItems.Add(new PhoneCartLine("ing_queso", 2));
            data.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "order_001",
                itemID = "ing_tomate",
                itemName = "Tomate",
                quantity = 4,
                totalPaid = 44,
                orderedAtUtc = now - 90,
                availableAtUtc = now + 30,
                deliveryMode = PhoneDeliveryMode.Paquete,
                status = PhoneOrderStatus.EnCamino
            });

            data.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "table_2x2",
                gridX = 4,
                gridY = 6,
                rotationDegrees = 90,
                instanceID = "furn_001"
            });
            data.placedFurniture.Add(new PlacedFurnitureData
            {
                furnitureID = "chair",
                gridX = 5,
                gridY = 7,
                rotationDegrees = 180,
                isDirty = true,
                instanceID = "furn_002",
                surfaceHostID = "furn_001",
                surfaceSlot = 2
            });
            data.hasSavedFurnitureLayout = true;
            data.pendingFurnitureToPlace.Add("chair");

            data.coldStorageInventory.Add(new ColdStorageItemEntry
            {
                itemID = "ing_palta",
                amount = 2,
                isFrozen = false,
                storedTimestampSeconds = now - 120
            });
            data.deliveryCounterDishes.Add(new ReadyDishSaveEntry
            {
                recipeID = "rec_completo_italiano",
                appliedDressingID = "ing_mayo",
                dressingTipBonus = 0.1f,
                heatLevel = 0.8f,
                slotIndex = 0
            });
            data.recipeMastery.Add(new RecipeMasteryEntry
            {
                recipeID = "rec_completo_italiano",
                completedBatches = 3,
                successfulServings = 9,
                preparationCount = 4,
                masteryStars = 2
            });

            return data;
        }

        private static string ToJson(SaveData data)
        {
            return JsonUtility.ToJson(data, true);
        }

        private void WriteSave(SaveData data, string path = null)
        {
            File.WriteAllText(path ?? savePath, ToJson(data), new System.Text.UTF8Encoding(false));
        }

        private SaveData ReadSave(string path = null)
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path ?? savePath));
        }

        private void SnapshotRealFiles()
        {
            realSaveExisted = File.Exists(RealSavePath);
            realSaveBytes = realSaveExisted ? File.ReadAllBytes(RealSavePath) : null;
            realBackupExisted = File.Exists(RealBackupPath);
            realBackupBytes = realBackupExisted ? File.ReadAllBytes(RealBackupPath) : null;
        }

        private void AssertRealFilesUntouched()
        {
            AssertFileUnchanged(RealSavePath, realSaveExisted, realSaveBytes, "Save principal real");
            AssertFileUnchanged(RealBackupPath, realBackupExisted, realBackupBytes, "Backup real");
        }

        private static void AssertFileUnchanged(string path, bool existed, byte[] snapshot, string label)
        {
            bool existsNow = File.Exists(path);
            Assert.AreEqual(existed, existsNow, $"{label}: cambió la existencia del archivo real del jugador.");
            if (!existed)
            {
                return;
            }

            byte[] current = File.ReadAllBytes(path);
            Assert.AreEqual(snapshot.Length, current.Length, $"{label}: cambió el tamaño del archivo real.");
            for (int i = 0; i < snapshot.Length; i++)
            {
                if (snapshot[i] != current[i])
                {
                    Assert.Fail($"{label}: el byte {i} del archivo real fue modificado.");
                }
            }
        }

        [UnityEditor.MenuItem("Tools/Villa del Chef/QA/Run Save Migration Tests Batch", priority = 27)]
        public static void RunSaveMigrationTestsBatch()
        {
            var suite = new SaveMigrationEditModeTests();
            int passed = 0;
            Action[] tests = new Action[]
            {
                suite.T1_CurrentVersionSave_LoadsWithoutRewritingFile,
                suite.T2_PreviousVersion_MigratesToCurrent_AndKeepsFeatureData,
                suite.T3_LegacyV1WithProgress_MigratesThroughAllSteps,
                suite.T3b_LegacyV1FreshState_DoesNotFakeProgress,
                suite.T4_TruncatedPrimaryWithValidBackup_RestoresBackup_AndPreservesIt,
                suite.T5_TruncatedPrimaryWithoutBackup_CreatesFreshDefault,
                suite.T6_TruncatedPrimaryAndBackup_CreatesFreshDefault,
                suite.T7_SaveGame_RotatesBackup_AndLeavesNoTempFile,
                suite.T8_SaveAndReload_RoundTripsQuestsHelperCartAndFurniture,
                suite.T9_MinimalJsonWithoutLists_LoadsWithNormalizedCollections,
                suite.T10_TestHarness_NeverTouchesRealPlayerSave,
                suite.T11_CurrentSave_LoadsClosedInMemory_WithoutRewritingFile,
                suite.T12_BackupRestore_LoadsClosed_AndPreservesBackupBytes,
                suite.T13_SaveSchema_DoesNotPersistRuntimeServiceTickets,
                suite.T14_LegacySave_AdoptsStarterLayoutAndPreservesCustomFurnitureAndJobs,
                suite.T15_LoadListenerFailure_DoesNotFallbackOrBlockOtherListeners,
                suite.T16_SaveListenerFailure_DoesNotAbortSaveOrLeaveTempFile,
                suite.T17_ChapterSentinels_JsonRoundTripPreservesLegitimateZeroAndFalseValues,
                suite.T18_LegacyV15WithoutNullableChapterFields_MigratesCompressionDefault,
                suite.QG09_InvalidTimestampsGrantNoOfflineProgress,
                suite.QG09_PrimaryAndBackupCapOfflineProgressAtEightHours,
                suite.QG10_BothRoutesNormalizeNullCollectionsAndPreserveExistingData,
                suite.QG11_LegacyAndCurrentSavesMergeBothCampaignFields,
                suite.QG11_Chapter12PersistsCompletionUnderBothNames
            };

            for (int i = 0; i < tests.Length; i++)
            {
                suite.SetUp();
                try
                {
                    tests[i]();
                    passed++;
                    Debug.Log($"<color=green>[PASS] {tests[i].Method.Name}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"<color=red>[FAIL] {tests[i].Method.Name}: {ex.Message}</color>");
                    throw;
                }
                finally
                {
                    suite.TearDown();
                }
            }

            Debug.Log($"<color=green>[SAVE MIGRATION TESTS PASS] All {passed} tests PASSED successfully!</color>");
        }
    }
}
#endif
