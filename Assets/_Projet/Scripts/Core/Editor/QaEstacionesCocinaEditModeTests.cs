#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Core;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Preservation;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_ESTACIONES_COCINA")]
    public sealed class QaEstacionesCocinaEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private InventoryManager inventory;
        private RecipeManager recipes;
        private PreservationManager preservation;
        private SaveManager saveManager;
        private KitchenActor actorA;
        private KitchenActor actorB;

        [SetUp]
        public void SetUp()
        {
            ClearSingleton(typeof(InventoryManager));
            ClearSingleton(typeof(RecipeManager));
            ClearSingleton(typeof(PreservationManager));
            ClearSingleton(typeof(SaveManager));

            GameObject saveGO = Track(new GameObject("QA_SaveManager"));
            saveGO.SetActive(false);
            saveManager = saveGO.AddComponent<SaveManager>();
            // Evitar la carga de la partida real y DontDestroyOnLoad en EditMode.
            SetPropertyOrField(typeof(SaveManager), "Instance", saveManager);
            saveManager.CurrentSave = new SaveData();

            inventory = Track(new GameObject("QA_Inventory")).AddComponent<InventoryManager>();
            InvokeLifecycle(inventory, "Awake");

            recipes = Track(new GameObject("QA_Recipes")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipes, "Awake");

            preservation = Track(new GameObject("QA_Preservation")).AddComponent<PreservationManager>();
            SetPropertyOrField(typeof(PreservationManager), "Instance", preservation);

            actorA = Track(new GameObject("QA_ActorA")).AddComponent<KitchenActor>();
            actorB = Track(new GameObject("QA_ActorB")).AddComponent<KitchenActor>();
            InvokeLifecycle(actorA, "Awake");
            InvokeLifecycle(actorB, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();

            ClearSingleton(typeof(InventoryManager));
            ClearSingleton(typeof(RecipeManager));
            ClearSingleton(typeof(PreservationManager));
            ClearSingleton(typeof(SaveManager));
        }

        [Test]
        public void T01_CookingStations_FourFamilies_FullCycle_ConsumeOnce_Ready_Burnt_Clean()
        {
            StationType[] types =
            {
                StationType.Cocina,
                StationType.Freidora,
                StationType.Parrilla,
                StationType.HornoIndustrial
            };

            foreach (StationType st in types)
            {
                IngredientSO ing = CreateIngredient($"ing_qa_{st}", $"Ing {st}");
                RecipeSO rec = CreateRecipe($"rec_qa_{st}", $"Rec {st}", st, ing, 2, 1.0f, true, 5.0f);
                recipes.allRecipes.Add(rec);
                recipes.UnlockRecipe(rec.recipeID);
                inventory.AddItem(ing.ingredientID, 4);

                CookingStation station = Track(new GameObject($"QA_Station_{st}")).AddComponent<CookingStation>();
                station.stationType = st;

                Assert.IsTrue(station.CanCook(rec, out string reason), $"{st}: {reason}");
                Assert.IsTrue(station.ReservePreparation(actorA, rec));
                station.ArriveForPreparation(actorA);
                AdvanceCookingSteps(station);

                Assert.IsTrue(station.CommitCooking(actorA), $"{st}: CommitCooking");
                Assert.AreEqual(2, inventory.GetItemCount(ing.ingredientID), $"{st}: debe descontar una sola vez");
                Assert.IsFalse(station.CommitCooking(actorA), $"{st}: no debe permitir segundo commit");
                Assert.AreEqual(StationState.Cooking, station.currentState);

                station.AdvanceSuspendedTime(1.0f);
                Assert.AreEqual(StationState.DishReady, station.currentState, $"{st}: debe pasar a DishReady");
                Assert.IsNotNull(station.FinishedDish);

                station.AdvanceSuspendedTime(6.0f);
                Assert.AreEqual(StationState.Burnt, station.currentState, $"{st}: debe quemarse tras GraceSeconds");

                Assert.IsTrue(station.ReserveCleaning(actorA));
                Assert.AreEqual(StationState.Cleaning, station.currentState);
                Assert.IsTrue(station.FinishCleaning(actorA));
                Assert.AreEqual(StationState.Idle, station.currentState);
                Assert.IsNull(station.TaskOwner);
            }
        }

        [Test]
        public void T02_CookingStation_CancelAndTwoActors_NoLostIngredients_ExclusiveOwnership()
        {
            IngredientSO ing = CreateIngredient("ing_qa_cancel", "Ing Cancel");
            RecipeSO rec = CreateRecipe("rec_qa_cancel", "Rec Cancel", StationType.Parrilla, ing, 2, 1.0f, true, 10.0f);
            recipes.allRecipes.Add(rec);
            recipes.UnlockRecipe(rec.recipeID);
            inventory.AddItem(ing.ingredientID, 2);

            CookingStation station = Track(new GameObject("QA_Grill_TwoActors")).AddComponent<CookingStation>();
            station.stationType = StationType.Parrilla;

            // Actor A reserva preparación; Actor B es rechazado
            Assert.IsTrue(station.ReservePreparation(actorA, rec));
            Assert.IsFalse(station.ReservePreparation(actorB, rec));
            Assert.IsFalse(station.CanCook(rec, out _));

            // Actor A cancela: vuelve a Idle sin perder ingredientes
            station.ReleaseTask(actorA);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);
            Assert.AreEqual(2, inventory.GetItemCount(ing.ingredientID));

            // Cocinar hasta DishReady
            Assert.IsTrue(station.ReservePreparation(actorA, rec));
            station.ArriveForPreparation(actorA);
            AdvanceCookingSteps(station);
            bool notified = false;
            void CancelDuringDebit(string id, int count)
            {
                if (InventoryManager.NormalizeItemID(id) != InventoryManager.NormalizeItemID(ing.ingredientID) || count != 0) return;
                notified = true;
                station.ReleaseTask(actorA);
            }
            GameEvents.OnInventoryUpdated += CancelDuringDebit;
            try { Assert.IsTrue(station.CommitCooking(actorA)); }
            finally { GameEvents.OnInventoryUpdated -= CancelDuringDebit; }
            Assert.IsTrue(notified);
            Assert.IsNull(station.TaskOwner);
            Assert.AreEqual(StationState.Cooking, station.currentState);
            Assert.AreEqual(0, inventory.GetItemCount(ing.ingredientID));
            station.AdvanceSuspendedTime(1.0f);
            Assert.AreEqual(StationState.DishReady, station.currentState);

            // Actor A reserva recogida; Actor B rechazado; Actor A cancela y Actor B puede recoger
            Assert.IsTrue(station.ReservePickup(actorA));
            Assert.IsFalse(station.ReservePickup(actorB));
            station.ReleaseTask(actorA);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNull(station.TaskOwner);

            Assert.IsTrue(station.ReservePickup(actorB));
            DishInstance dish = station.TakeFinishedDish(actorB);
            Assert.IsNotNull(dish);
            createdObjects.Add(dish.gameObject);
            Assert.AreEqual(StationState.Idle, station.currentState);
        }

        [Test]
        public void T03_CraftingStations_ProcesadorMolinoMesaAmasado_FullCycle_Ready_Burnt_Clean()
        {
            CraftingStationType[] craftTypes =
            {
                CraftingStationType.Procesador,
                CraftingStationType.Molino,
                CraftingStationType.MesaAmasado
            };

            foreach (CraftingStationType ct in craftTypes)
            {
                IngredientSO input = CreateIngredient($"ing_in_{ct}", $"In {ct}");
                IngredientSO output = CreateIngredient($"ing_out_{ct}", $"Out {ct}");
                CraftingRecipeSO craft = CreateCraftRecipe($"craft_qa_{ct}", $"Craft {ct}", ct, input, output, 2, 1.0f, false);
                inventory.AddItem(input.ingredientID, 4);

                GameObject go = Track(new GameObject($"QA_Craft_{ct}"));
                CraftingStation craftStation = go.AddComponent<CraftingStation>();
                craftStation.stationType = ct;
                ApplianceWorkstation app = ApplianceWorkstation.Ensure(craftStation);
                InvokeLifecycle(app, "Awake");

                ApplianceOperation op = ApplianceWorkstation.FromCraft(craft);
                Assert.IsTrue(app.Reserve(actorA, op), $"{ct}: Reserve");
                app.Arrive(actorA);
                AdvanceApplianceSteps(app);
                Assert.IsTrue(app.Commit(actorA), $"{ct}: Commit");
                Assert.AreEqual(2, inventory.GetItemCount(input.ingredientID), $"{ct}: descuenta una sola vez");
                Assert.AreEqual(StationState.Cooking, app.State);

                craftStation.TickCrafting(1.0f, 0);
                Assert.AreEqual(StationState.DishReady, app.State);

                Assert.IsTrue(app.ReserveCollection(actorA));
                Assert.IsTrue(app.CollectIngredient(actorA));
                Assert.AreEqual(1, inventory.GetItemCount(output.ingredientID));
                Assert.AreEqual(StationState.Idle, app.State);
            }

            // Ciclo quemado y limpieza en CraftingStation
            IngredientSO spoilIn = CreateIngredient("ing_in_spoil", "In Spoil");
            IngredientSO spoilOut = CreateIngredient("ing_out_spoil", "Out Spoil");
            CraftingRecipeSO spoilCraft = CreateCraftRecipe("craft_qa_spoil", "Craft Spoil", CraftingStationType.MesaAmasado, spoilIn, spoilOut, 1, 1.0f, true);
            spoilCraft.collectionGraceSeconds = 2.0f;
            inventory.AddItem(spoilIn.ingredientID, 1);

            GameObject spoilGO = Track(new GameObject("QA_Craft_Spoil"));
            CraftingStation spoilStation = spoilGO.AddComponent<CraftingStation>();
            spoilStation.stationType = CraftingStationType.MesaAmasado;
            ApplianceWorkstation spoilApp = ApplianceWorkstation.Ensure(spoilStation);
            InvokeLifecycle(spoilApp, "Awake");

            Assert.IsTrue(spoilApp.Reserve(actorA, ApplianceWorkstation.FromCraft(spoilCraft)));
            spoilApp.Arrive(actorA);
            AdvanceApplianceSteps(spoilApp);
            Assert.IsTrue(spoilApp.Commit(actorA));
            spoilStation.TickCrafting(1.0f, 0);
            Assert.AreEqual(StationState.DishReady, spoilApp.State);
            spoilStation.TickCrafting(2.5f, 0);
            Assert.AreEqual(StationState.Burnt, spoilApp.State);

            Assert.IsTrue(spoilApp.ReserveCleaning(actorA));
            Assert.IsFalse(spoilApp.ReserveCleaning(actorB));
            Assert.IsTrue(spoilApp.FinishCleaning(actorA));
            Assert.AreEqual(StationState.Idle, spoilApp.State);
        }

        [Test]
        public void T04_ApplianceWorkstation_TwoActors_And_Cancel_NoDuplicates()
        {
            IngredientSO raw = CreateIngredient("ing_qa_raw", "Raw");
            IngredientSO washed = CreateIngredient("ing_qa_washed", "Washed");
            raw.washedVariant = washed;
            inventory.AddItem(raw.ingredientID, 2);

            GameObject go = Track(new GameObject("QA_Wash_TwoActors"));
            WashStation wash = go.AddComponent<WashStation>();
            ApplianceWorkstation app = ApplianceWorkstation.Ensure(wash);
            InvokeLifecycle(app, "Awake");

            ApplianceOperation op = new ApplianceOperation
            {
                id = "wash:" + raw.ingredientID,
                name = "Lavar " + raw.ingredientName,
                kind = ApplianceOperationKind.Wash,
                action = ProductionAction.Wash,
                input = raw,
                output = washed,
                seconds = 1.0f,
                requirements = new List<IngredientRequirement> { new IngredientRequirement { ingredient = raw, amount = 1 } }
            };

            // Actor A reserva, Actor B rechazado, Actor A cancela sin pérdida
            Assert.IsTrue(app.Reserve(actorA, op));
            Assert.IsFalse(app.Reserve(actorB, op));
            app.ReleaseTask(actorA);
            Assert.AreEqual(StationState.Idle, app.State);
            Assert.AreEqual(2, inventory.GetItemCount(raw.ingredientID));

            // Actor B completa lavado
            Assert.IsTrue(app.Reserve(actorB, op));
            app.Arrive(actorB);
            AdvanceApplianceSteps(app);
            Assert.IsTrue(app.Commit(actorB));
            Assert.AreEqual(1, inventory.GetItemCount(raw.ingredientID));

            InvokeApplianceTick(app, 1.0f);
            Assert.AreEqual(StationState.DishReady, app.State);

            // Recogida exclusiva
            Assert.IsTrue(app.ReserveCollection(actorA));
            Assert.IsFalse(app.ReserveCollection(actorB));
            app.ReleaseTask(actorA);
            Assert.IsTrue(app.ReserveCollection(actorB));
            Assert.IsTrue(app.CollectIngredient(actorB));
            Assert.AreEqual(1, inventory.GetItemCount(washed.ingredientID));
            Assert.AreEqual(StationState.Idle, app.State);
        }

        [Test]
        public void T05_ColdStorage_FridgeAndFreezer_StoreRetrieve_And_NullInputGuard()
        {
            IngredientSO tomato = CreateIngredient("ing_qa_tomato", "Tomate");
            inventory.AddItem(tomato.ingredientID, 3);

            GameObject fridgeGO = Track(new GameObject("QA_Fridge"));
            ColdStorageStation fridge = fridgeGO.AddComponent<ColdStorageStation>();
            StationSO fridgeSO = Track(ScriptableObject.CreateInstance<StationSO>());
            fridgeSO.stationType = StationType.Refrigerador;
            fridge.stationData = fridgeSO;
            ApplianceWorkstation fridgeApp = ApplianceWorkstation.Ensure(fridge);
            InvokeLifecycle(fridgeApp, "Awake");
            Assert.IsFalse(fridgeApp.IsFreezer);

            ApplianceOperation storeOp = new ApplianceOperation
            {
                id = "store:" + tomato.ingredientID,
                name = "Guardar",
                kind = ApplianceOperationKind.StoreIngredient,
                action = ProductionAction.Store,
                input = tomato,
                output = tomato,
                frozen = false,
                seconds = 0f,
                requirements = new List<IngredientRequirement> { new IngredientRequirement { ingredient = tomato, amount = 1 } }
            };
            Assert.IsTrue(fridgeApp.Reserve(actorA, storeOp));
            fridgeApp.Arrive(actorA);
            AdvanceApplianceSteps(fridgeApp);
            fridge.instanceID = "qa_fridge";
            SaveData duringTransfer = null;
            void SnapshotTransfer(string id, int count)
            {
                if (count != 2) return;
                duringTransfer = new SaveData();
                ApplianceWorkstation.PopulateSaveData(duringTransfer);
            }
            InvokeLifecycle(fridgeApp, "OnEnable");
            GameEvents.OnInventoryUpdated += SnapshotTransfer;
            try { Assert.IsTrue(fridgeApp.Commit(actorA)); }
            finally
            {
                GameEvents.OnInventoryUpdated -= SnapshotTransfer;
                InvokeLifecycle(fridgeApp, "OnDisable");
            }
            Assert.IsNotNull(duringTransfer);
            Assert.IsFalse(duringTransfer.applianceJobs.Any(job => job.instanceID == fridge.instanceID));
            Assert.AreEqual(2, inventory.GetItemCount(tomato.ingredientID));
            Assert.IsTrue(preservation.HasColdItem(tomato.ingredientID, false, 1));
            Assert.AreEqual(StationState.Idle, fridgeApp.State);

            // Retirar del refrigerador
            ApplianceOperation retrieveOp = new ApplianceOperation
            {
                id = "retrieve:" + tomato.ingredientID + ":False",
                name = "Retirar",
                kind = ApplianceOperationKind.RetrieveIngredient,
                action = ProductionAction.Retrieve,
                input = tomato,
                output = tomato,
                frozen = false,
                seconds = 0f
            };
            Assert.IsTrue(fridgeApp.Reserve(actorA, retrieveOp));
            fridgeApp.Arrive(actorA);
            AdvanceApplianceSteps(fridgeApp);
            Assert.IsTrue(fridgeApp.Commit(actorA));
            Assert.AreEqual(3, inventory.GetItemCount(tomato.ingredientID));
            Assert.AreEqual(StationState.Idle, fridgeApp.State);

            // Guard contra input nulo en RetrieveIngredient
            ApplianceOperation badRetrieve = new ApplianceOperation
            {
                id = "retrieve:null",
                kind = ApplianceOperationKind.RetrieveIngredient,
                action = ProductionAction.Retrieve,
                input = null
            };
            Assert.IsFalse(fridgeApp.Check(badRetrieve, out _));

            // Congelador
            GameObject freezerGO = Track(new GameObject("QA_Freezer"));
            ColdStorageStation freezer = freezerGO.AddComponent<ColdStorageStation>();
            StationSO freezerSO = Track(ScriptableObject.CreateInstance<StationSO>());
            freezerSO.stationType = StationType.Congelador;
            freezer.stationData = freezerSO;
            ApplianceWorkstation freezerApp = ApplianceWorkstation.Ensure(freezer);
            InvokeLifecycle(freezerApp, "Awake");
            Assert.IsTrue(freezerApp.IsFreezer);
        }

        [Test]
        public void T06_MicrowaveStation_Defrost_And_ThawNullGuard()
        {
            IngredientSO frozen = CreateIngredient("ing_qa_frozen", "Palta Congelada");
            frozen.preservationState = PreservationState.Congelado;
            IngredientSO thawed = CreateIngredient("ing_qa_thawed", "Palta");
            frozen.thawedVariant = thawed;
            inventory.AddItem(frozen.ingredientID, 1);

            GameObject microGO = Track(new GameObject("QA_Microwave"));
            MicrowaveStation micro = microGO.AddComponent<MicrowaveStation>();
            ApplianceWorkstation microApp = ApplianceWorkstation.Ensure(micro);
            InvokeLifecycle(microApp, "Awake");

            ApplianceOperation defrostOp = new ApplianceOperation
            {
                id = "defrost:" + frozen.ingredientID,
                name = "Descongelar",
                kind = ApplianceOperationKind.Defrost,
                action = ProductionAction.Defrost,
                input = frozen,
                output = thawed,
                seconds = 1.4f,
                requirements = new List<IngredientRequirement> { new IngredientRequirement { ingredient = frozen, amount = 1 } }
            };

            Assert.IsTrue(microApp.Reserve(actorA, defrostOp));
            microApp.Arrive(actorA);
            AdvanceApplianceSteps(microApp);
            Assert.IsTrue(microApp.Commit(actorA));
            Assert.AreEqual(0, inventory.GetItemCount(frozen.ingredientID));
            Assert.AreEqual(StationState.Cooking, microApp.State);

            InvokeApplianceTick(microApp, 1.5f);
            Assert.AreEqual(StationState.DishReady, microApp.State);
            Assert.IsTrue(microApp.ReserveCollection(actorA));
            Assert.IsTrue(microApp.CollectIngredient(actorA));
            Assert.AreEqual(1, inventory.GetItemCount(thawed.ingredientID));
            Assert.AreEqual(StationState.Idle, microApp.State);
            SetPropertyOrField(typeof(PreservationManager), "Instance", null);
            var thaw = new ApplianceOperation
            {
                kind = ApplianceOperationKind.ThawDish,
                action = ProductionAction.Defrost,
                storedDishID = "missing"
            };
            Assert.IsFalse(microApp.Reserve(actorA, thaw));
            Assert.IsNull(microApp.TaskOwner);
            Assert.AreEqual(StationState.Idle, microApp.State);
        }

        [Test]
        public void T07_ReloadSave_DoesNotLeaveStationsStuck_And_AbortsInvalidApplianceRestore()
        {
            // 1. CookingStation en Preparing NO se guarda -> al recargar queda Idle
            IngredientSO ing = CreateIngredient("ing_qa_reload", "Ing Reload");
            RecipeSO rec = CreateRecipe("rec_qa_reload", "Rec Reload", StationType.Cocina, ing, 1, 2.0f, false, 0f);
            recipes.allRecipes.Add(rec);
            recipes.UnlockRecipe(rec.recipeID);
            inventory.AddItem(ing.ingredientID, 1);

            CookingStation prepStation = Track(new GameObject("QA_Reload_Prep")).AddComponent<CookingStation>();
            prepStation.stationType = StationType.Cocina;
            prepStation.instanceID = "qa_prep_1";
            InvokeLifecycle(prepStation, "OnEnable");
            Assert.IsTrue(prepStation.ReservePreparation(actorA, rec));

            SaveData snapshot = new SaveData();
            CookingStation.PopulateAllStationsSaveData(snapshot);
            Assert.IsFalse(snapshot.activeCookingStations.Any(entry => entry.instanceID == prepStation.instanceID));
            prepStation.ReleaseTask(actorA);
            InvokeLifecycle(prepStation, "OnDisable");

            // 2. ApplianceWorkstation con entrada corrupta (output/recipe inexistente) NO debe quedar atascada en DishReady
            GameObject washGO = Track(new GameObject("QA_Reload_CorruptWash"));
            WashStation wash = washGO.AddComponent<WashStation>();
            wash.instanceID = "qa_corrupt_wash_1";
            ApplianceWorkstation washApp = ApplianceWorkstation.Ensure(wash);
            InvokeLifecycle(washApp, "Awake");

            saveManager.CurrentSave.applianceJobs.Add(null);
            saveManager.CurrentSave.applianceJobs.Add(new ApplianceJobSaveEntry
            {
                instanceID = "qa_corrupt_wash_1",
                family = nameof(WashStation),
                operationID = "wash:missing_ing",
                kind = (int)ApplianceOperationKind.Wash,
                action = (int)ProductionAction.Wash,
                name = "Lavar fantasma",
                inputID = "missing_ing",
                outputID = "missing_out",
                amount = 1,
                totalSeconds = 3f,
                remainingSeconds = 0f,
                hasRemainingSeconds = true,
                isReady = true
            });

            LogAssert.Expect(LogType.Error, "Cannot restore appliance job: wash:missing_ing");
            InvokeLifecycle(washApp, "Restore");
            Assert.AreEqual(StationState.Idle, washApp.State, "Un trabajo inválido al recargar no debe dejar la estación atascada en DishReady");
        }

        [Test]
        public void T08_Rule10_StationFX_NeverOccludeFront()
        {
            // CookingStation
            GameObject cookGO = Track(new GameObject("QA_R10_Cook"));
            SpriteRenderer cookSR = cookGO.AddComponent<SpriteRenderer>();
            cookSR.sortingOrder = 5;
            CookingStation cookStation = cookGO.AddComponent<CookingStation>();
            GameObject frontHalo = new GameObject("FrontHalo");
            frontHalo.transform.SetParent(cookGO.transform, false);
            SpriteRenderer haloSR = frontHalo.AddComponent<SpriteRenderer>();
            haloSR.sortingOrder = 50;
            haloSR.color = new Color(1f, 0.8f, 0.4f, 1f);
            cookStation.cookingFX = frontHalo;
            cookStation.EnsureCookingFX();
            Assert.Less(haloSR.sortingOrder, cookSR.sortingOrder, "R10: CookingFX debe quedar detrás del mueble");
            Assert.LessOrEqual(haloSR.color.a, 0.45f, "R10: CookingFX no debe ser opaco");

            // CraftingStation
            GameObject craftGO = Track(new GameObject("QA_R10_Craft"));
            SpriteRenderer craftSR = craftGO.AddComponent<SpriteRenderer>();
            craftSR.sortingOrder = 5;
            CraftingStation craftStation = craftGO.AddComponent<CraftingStation>();
            craftStation.stationRenderer = craftSR;
            GameObject craftFX = new GameObject("CraftFX");
            craftFX.transform.SetParent(craftGO.transform, false);
            SpriteRenderer craftFXSR = craftFX.AddComponent<SpriteRenderer>();
            craftFXSR.sortingOrder = 30;
            craftFXSR.color = new Color(1f, 1f, 1f, 0.9f);
            craftStation.activeFX = craftFX;
            craftStation.EnsureActiveFXBehindStation();
            Assert.Less(craftFXSR.sortingOrder, craftSR.sortingOrder, "R10: activeFX debe quedar detrás del mueble");
            Assert.LessOrEqual(craftFXSR.color.a, 0.45f, "R10: activeFX no debe ser opaco");

            // MicrowaveStation
            GameObject microGO = Track(new GameObject("QA_R10_Micro"));
            SpriteRenderer microSR = microGO.AddComponent<SpriteRenderer>();
            microSR.sortingOrder = 5;
            MicrowaveStation microStation = microGO.AddComponent<MicrowaveStation>();
            microStation.stationRenderer = microSR;
            GameObject microFX = new GameObject("MicroFX");
            microFX.transform.SetParent(microGO.transform, false);
            SpriteRenderer microFXSR = microFX.AddComponent<SpriteRenderer>();
            microFXSR.sortingOrder = 30;
            microFXSR.color = new Color(1f, 1f, 1f, 0.9f);
            microStation.runningFX = microFX;
            microStation.EnsureRunningFXBehindStation();
            Assert.Less(microFXSR.sortingOrder, microSR.sortingOrder, "R10: runningFX debe quedar detrás del mueble");
            Assert.LessOrEqual(microFXSR.color.a, 0.45f, "R10: runningFX no debe ser opaco");
        }

        private void AdvanceCookingSteps(CookingStation station)
        {
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetPrivateField(station, "nextPrepTime", 0f);
                station.AdvancePreparation(step);
            }
            Assert.AreEqual(station.PreparationStepCount, station.PreparationStep);
        }

        private void AdvanceApplianceSteps(ApplianceWorkstation app)
        {
            for (int step = 0; step < app.PreparationStepCount; step++)
            {
                SetPrivateField(app, "nextStepTime", 0f);
                app.AdvancePreparation(step);
            }
            Assert.AreEqual(app.PreparationStepCount, app.PreparationStep);
        }

        private IngredientSO CreateIngredient(string id, string displayName)
        {
            IngredientSO ing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = id;
            ing.ingredientName = displayName;
            return ing;
        }

        private RecipeSO CreateRecipe(string id, string displayName, StationType stationType, IngredientSO ing, int amount, float cookSeconds, bool canSpoil, float graceSeconds)
        {
            RecipeSO rec = Track(ScriptableObject.CreateInstance<RecipeSO>());
            rec.recipeID = id;
            rec.recipeName = displayName;
            rec.requiredStation = stationType;
            rec.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = ing, amount = amount } };
            rec.cookTimeSeconds = cookSeconds;
            rec.canSpoilOnStation = canSpoil;
            rec.collectionGraceSeconds = graceSeconds;
            return rec;
        }

        private CraftingRecipeSO CreateCraftRecipe(string id, string displayName, CraftingStationType stationType, IngredientSO input, IngredientSO output, int amount, float seconds, bool canSpoil)
        {
            CraftingRecipeSO craft = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            craft.craftID = id;
            craft.recipeName = displayName;
            craft.requiredStation = stationType;
            craft.availableInRecipeBook = true;
            craft.craftTimeSeconds = seconds;
            craft.canSpoilOnStation = canSpoil;
            craft.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = input, amount = amount } };
            craft.outputKind = CraftOutputKind.Ingredient;
            craft.resultIngredient = output;
            craft.resultAmount = 1;
            return craft;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName} en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        private static void InvokeApplianceTick(ApplianceWorkstation app, float seconds)
        {
            MethodInfo method = typeof(ApplianceWorkstation).GetMethod("TickProduction", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontró TickProduction en ApplianceWorkstation.");
            method.Invoke(app, new object[] { seconds });
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void ClearSingleton(System.Type type)
        {
            SetPropertyOrField(type, "Instance", null);
        }

        private static void SetPropertyOrField(System.Type type, string name, object value)
        {
            PropertyInfo prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (field != null) field.SetValue(null, value);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }
    }
}
#endif
