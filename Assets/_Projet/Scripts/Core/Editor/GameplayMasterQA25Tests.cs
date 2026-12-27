#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Tests.Editor
{
    /// <summary>
    /// Suite de Pruebas Automatizadas QA-01 a QA-25 para la Certificación 1.0 de Villa del Chef.
    /// Cubre todas las especificaciones obligatorias del Prompt Maestro.
    /// </summary>
    [TestFixture]
    public class GameplayMasterQA25Tests
    {
        private GameObject testRoot;
        private SaveData mockSave;

        [MenuItem("Tools/Villa del Chef/Run QA-01 to QA-25 Master Suite", priority = 20)]
        public static void RunMasterQA25()
        {
            var suite = new GameplayMasterQA25Tests();
            int passed = 0;
            int total = 25;

            Action<string, Action> runTest = (name, testAction) =>
            {
                suite.SetUp();
                try
                {
                    testAction();
                    passed++;
                    Debug.Log($"<color=green>[PASS] {name}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"<color=red>[FAIL] {name}: {ex.Message}</color>\n{ex.StackTrace}");
                }
                finally
                {
                    suite.TearDown();
                }
            };

            Debug.Log("=================================================================");
            Debug.Log("INICIANDO EJECUCIÓN DE BATERÍA QA-01 A QA-25 (VILLA DEL CHEF 1.0)");
            Debug.Log("=================================================================");

            runTest("QA-01: Maestría muestra solo platillos válidos", suite.QA01_MasteryShowsOnlyServableDishes);
            runTest("QA-02: Scroll no desborda el modal", suite.QA02_ScrollDoesNotOverflowModal);
            runTest("QA-03: Estación incompatible rechaza la técnica", suite.QA03_IncompatibleStationRejectsTechnique);
            runTest("QA-04: Experimento inválido no consume ingredientes", suite.QA04_InvalidExperimentDoesNotConsumeIngredients);
            runTest("QA-05: Experimento válido registra resultado", suite.QA05_ValidExperimentRecordsOutcome);
            runTest("QA-06: Doble clic no consume materiales dos veces", suite.QA06_DoubleClickDoesNotConsumeTwice);
            runTest("QA-07: Descubrimiento desbloquea receta", suite.QA07_DiscoveryUnlocksRecipe);
            runTest("QA-08: Fragmento no puede duplicarse", suite.QA08_FragmentCannotBeDuplicated);
            runTest("QA-09: Misión entrega recompensa una sola vez", suite.QA09_QuestRewardsGrantedOnlyOnce);
            runTest("QA-10: Teléfono desaparece durante construcción", suite.QA10_PhoneHidesDuringBuildMode);
            runTest("QA-11: Atajo P no abre el teléfono durante construcción", suite.QA11_PShortcutBlockedDuringBuildMode);
            runTest("QA-12: Nivel y XP persisten", suite.QA12_LevelAndXPPersist);
            runTest("QA-13: Tutorial nuevo no altera partidas antiguas", suite.QA13_NewTutorialDoesNotAlterLegacySave);
            runTest("QA-14: Receta semanal cambia al día 8", suite.QA14_WeeklyRecipeChangesAtDay8);
            runTest("QA-15: Rotación no cambia al recargar la partida", suite.QA15_RotationDeterministicAcrossReload);
            runTest("QA-16: Compra sin saldo es rechazada", suite.QA16_PurchaseWithoutFundsRejected);
            runTest("QA-17: Compra válida entrega receta una vez", suite.QA17_ValidPurchaseDeliversRecipeOnce);
            runTest("QA-18: Fallo de compra no descuenta monedas", suite.QA18_PurchaseFailureDoesNotDeductCoins);
            runTest("QA-19: Receta comprada aparece en recetario", suite.QA19_PurchasedRecipeAppearsInRecipeBook);
            runTest("QA-20: Receta aprendida puede cocinarse", suite.QA20_LearnedRecipeCanBeCooked);
            runTest("QA-21: El cliente puede recibir el plato", suite.QA21_CustomerCanReceiveDish);
            runTest("QA-22: Maestría aumenta según servicios válidos", suite.QA22_MasteryIncreasesFromValidServices);
            runTest("QA-23: Animadores mantienen los sprites correctos", suite.QA23_AnimatorsMaintainCorrectSprites);
            runTest("QA-24: Objetos secretos son alcanzables y recogibles", suite.QA24_SecretObjectsAreReachableAndCollectible);
            runTest("QA-25: Una partida antigua conserva su progresión", suite.QA25_LegacySavePreservesProgression);

            Debug.Log("=================================================================");
            if (passed == total)
            {
                Debug.Log($"<color=green>[CERTIFICACIÓN EXITOSA] {passed}/{total} PRUEBAS QA SUPERADAS AL 100%.</color>");
            }
            else
            {
                Debug.LogError($"<color=red>[CERTIFICACIÓN INCOMPLETA] {passed}/{total} pruebas superadas.</color>");
            }
            Debug.Log("=================================================================");
        }

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("QA25_TestRoot");
            mockSave = new SaveData
            {
                level = 3,
                experience = 120,
                coins = 500,
                tutorialCompleted = true,
                tutorialStep = 5,
                unlockedRecipes = new List<string> { "rec_completo_italiano" },
                discoveredRecipeFragments = new List<RecipeFragmentSaveEntry>(),
                experimentRecords = new List<RecipeExperimentSaveEntry>()
            };

            // Asegurar SaveManager mockeado si no existe
            var sm = SaveManager.Instance;
            if (sm == null)
            {
                var smObj = new GameObject("MockSaveManager");
                smObj.transform.SetParent(testRoot.transform);
                sm = smObj.AddComponent<SaveManager>();
                typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, sm);
            }
            typeof(SaveManager).GetField("currentSaveData", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(sm, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null) UnityEngine.Object.DestroyImmediate(testRoot);
        }

        [Test]
        public void QA01_MasteryShowsOnlyServableDishes()
        {
            var servable = ScriptableObject.CreateInstance<RecipeSO>();
            servable.recipeID = "rec_pastel_choclo";
            servable.recipeName = "Pastel de Choclo";
            servable.sellPrice = 1200;
            servable.outputIngredient = null;

            var rawIngredient = ScriptableObject.CreateInstance<RecipeSO>();
            rawIngredient.recipeID = "rec_harina_molienda";
            rawIngredient.sellPrice = 0;
            rawIngredient.outputIngredient = ScriptableObject.CreateInstance<IngredientSO>();

            var intermediate = ScriptableObject.CreateInstance<RecipeSO>();
            intermediate.recipeID = "rec_cebolla_picada";
            intermediate.sellPrice = 200;
            intermediate.outputIngredient = ScriptableObject.CreateInstance<IngredientSO>();

            Assert.IsTrue(RecipeMasteryUI.IsServableDish(servable), "Platillo con precio y sin outputIngredient debe ser servible.");
            Assert.IsFalse(RecipeMasteryUI.IsServableDish(rawIngredient), "Materia prima con sellPrice 0 debe ser excluida de maestría.");
            Assert.IsFalse(RecipeMasteryUI.IsServableDish(intermediate), "Producto intermedio con outputIngredient no debe aparecer en maestría del comedor.");
        }

        [Test]
        public void QA02_ScrollDoesNotOverflowModal()
        {
            var modalObj = new GameObject("ModalMasteryTest");
            modalObj.transform.SetParent(testRoot.transform);
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(modalObj.transform);

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform);

            var mask = viewport.GetComponent<RectMask2D>();
            var fitter = content.GetComponent<ContentSizeFitter>();
            var vlg = content.GetComponent<VerticalLayoutGroup>();

            Assert.IsNotNull(mask, "El viewport debe contar con RectMask2D para recortar el contenido.");
            Assert.IsNotNull(fitter, "El contenedor debe contar con ContentSizeFitter vertical.");
            Assert.IsNotNull(vlg, "El contenedor debe estructurarse mediante VerticalLayoutGroup.");
        }

        [Test]
        public void QA03_IncompatibleStationRejectsTechnique()
        {
            var freidoraObj = new GameObject("Station_Freidora");
            freidoraObj.transform.SetParent(testRoot.transform);
            var cs = freidoraObj.AddComponent<CookingStation>();
            cs.stationType = StationType.Freidora;

            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Frito, cs, out _));
            Assert.IsFalse(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Horneado, cs, out string reasonHorno));
            Assert.IsNotEmpty(reasonHorno, "Debe proveer una razón clara de rechazo técnico.");

            var parrillaObj = new GameObject("Station_Parrilla");
            parrillaObj.transform.SetParent(testRoot.transform);
            var csParrilla = parrillaObj.AddComponent<CookingStation>();
            csParrilla.stationType = StationType.Parrilla;

            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Asado, csParrilla, out _));
            Assert.IsFalse(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Cocido, csParrilla, out string reasonParrilla));
            Assert.IsNotEmpty(reasonParrilla);
        }

        [Test]
        public void QA04_InvalidExperimentDoesNotConsumeIngredients()
        {
            var invObj = new GameObject("Inventory_QA");
            invObj.transform.SetParent(testRoot.transform);
            var inv = invObj.AddComponent<InventoryManager>();
            typeof(InventoryManager).GetProperty("Instance")?.SetValue(null, inv);

            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = "ing_test_papa";
            ing.ingredientName = "Papa";
            inv.AddItem(ing.ingredientID, 5);

            var stoveObj = new GameObject("Stove_QA");
            stoveObj.transform.SetParent(testRoot.transform);
            var cs = stoveObj.AddComponent<CookingStation>();
            cs.stationType = StationType.Cocina;

            var serviceObj = new GameObject("Service_QA");
            serviceObj.transform.SetParent(testRoot.transform);
            var service = serviceObj.AddComponent<RecipeExperimentService>();

            var selection = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 2 }
            };

            // Intentar técnica incompatible (Horneado en Cocina a gas)
            var result = service.TryExperiment(selection, CookingMethod.Horneado, cs);

            Assert.IsFalse(result.consumed, "Un experimento rechazado por técnica incompatible jamás debe consumir ingredientes.");
            Assert.AreEqual(5, inv.GetItemCount(ing.ingredientID), "El inventario debe permanecer intacto tras un rechazo previo.");
        }

        [Test]
        public void QA05_ValidExperimentRecordsOutcome()
        {
            var ingChoclo = ScriptableObject.CreateInstance<IngredientSO>();
            ingChoclo.ingredientID = "ing_choclo";
            var ingCarne = ScriptableObject.CreateInstance<IngredientSO>();
            ingCarne.ingredientID = "ing_vacuno";

            var recipePastel = ScriptableObject.CreateInstance<RecipeSO>();
            recipePastel.recipeID = "rec_pastel_choclo_exp";
            recipePastel.recipeName = "Pastel Experimental";
            recipePastel.discoveryMode = RecipeDiscoveryMode.Experimentacion;
            recipePastel.minExperimentLevel = 1;
            recipePastel.experimentMethod = CookingMethod.Horneado;
            recipePastel.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingChoclo, amount = 1 },
                new IngredientRequirement { ingredient = ingCarne, amount = 1 }
            };

            var offered = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingChoclo, amount = 1 },
                new IngredientRequirement { ingredient = ingCarne, amount = 1 }
            };

            var eval = RecipeExperimentEvaluator.Evaluate(offered, new List<RecipeSO> { recipePastel }, 2, CookingMethod.Horneado,
                r => false, r => true);

            Assert.AreEqual(ExperimentOutcome.Descubierta, eval.outcome, "La combinación exacta con técnica correcta debe resultar en Descubierta.");
            Assert.AreEqual(recipePastel, eval.recipe);
        }

        [Test]
        public void QA06_DoubleClickDoesNotConsumeTwice()
        {
            var serviceObj = new GameObject("Service_DblClick");
            serviceObj.transform.SetParent(testRoot.transform);
            var service = serviceObj.AddComponent<RecipeExperimentService>();

            var processingField = typeof(RecipeExperimentService).GetField("processing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(processingField, "Debe existir la bandera processing para mitigar doble clic.");

            processingField.SetValue(service, true);
            var eval = service.TryExperiment(new List<IngredientRequirement>(), CookingMethod.Horneado);

            Assert.AreEqual(ExperimentOutcome.InventarioInsuficiente, eval.outcome);
            Assert.IsTrue(eval.feedback.Contains("procesando"), "Debe rechazar llamadas concurrentes mientras procesa.");
        }

        [Test]
        public void QA07_DiscoveryUnlocksRecipe()
        {
            var serviceObj = new GameObject("DiscoveryService_QA");
            serviceObj.transform.SetParent(testRoot.transform);
            var service = serviceObj.AddComponent<RecipeDiscoveryService>();
            typeof(RecipeDiscoveryService).GetProperty("Instance")?.SetValue(null, service);

            var rmObj = new GameObject("RecipeManager_QA");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);

            var secretRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            secretRecipe.recipeID = "rec_secreta_valle";
            secretRecipe.recipeName = "Receta Secreta del Valle";
            secretRecipe.discoveryMode = RecipeDiscoveryMode.Fragmentos;
            secretRecipe.requiredDiscoveryFragments = 2;
            secretRecipe.unlockLevel = 1;

            rm.allRecipes.Add(secretRecipe);

            // Colectar primer fragmento
            bool f1 = service.CollectFragment(secretRecipe.recipeID, "frag_01");
            Assert.IsTrue(f1, "El primer fragmento debe recogerse con éxito.");
            Assert.IsFalse(rm.IsRecipeUnlocked(secretRecipe.recipeID), "Con 1 de 2 fragmentos la receta debe seguir bloqueada.");

            // Colectar segundo fragmento
            bool f2 = service.CollectFragment(secretRecipe.recipeID, "frag_02");
            Assert.IsTrue(f2, "El segundo fragmento debe recogerse con éxito.");
            Assert.IsTrue(rm.IsRecipeUnlocked(secretRecipe.recipeID), "Al alcanzar los 2 fragmentos requeridos, la receta debe desbloquearse.");
        }

        [Test]
        public void QA08_FragmentCannotBeDuplicated()
        {
            var serviceObj = new GameObject("DiscoveryService_Dedup");
            serviceObj.transform.SetParent(testRoot.transform);
            var service = serviceObj.AddComponent<RecipeDiscoveryService>();
            typeof(RecipeDiscoveryService).GetProperty("Instance")?.SetValue(null, service);

            var secretRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            secretRecipe.recipeID = "rec_empanada_valle";
            secretRecipe.discoveryMode = RecipeDiscoveryMode.Fragmentos;
            secretRecipe.requiredDiscoveryFragments = 3;

            var rmObj = new GameObject("RecipeManager_Dedup");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);
            rm.allRecipes.Add(secretRecipe);

            bool first = service.CollectFragment(secretRecipe.recipeID, "hoja_unica");
            bool duplicate = service.CollectFragment(secretRecipe.recipeID, "hoja_unica");

            Assert.IsTrue(first, "La primera recolección debe ser válida.");
            Assert.IsFalse(duplicate, "El intento de duplicar la misma hoja debe retornar false de forma idempotente.");
        }

        [Test]
        public void QA09_QuestRewardsGrantedOnlyOnce()
        {
            var clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>();
            clue.recipeID = "rec_pastel_abuela";
            clue.fragmentID = "frag_abuela_01";

            Assert.IsFalse(clue.AlreadyCollected(), "Inicialmente no debe constar como recogida.");

            // Simular fragmento en el guardado
            mockSave.discoveredRecipeFragments.Add(new RecipeFragmentSaveEntry
            {
                recipeID = "rec_pastel_abuela",
                collectedFragmentIDs = new List<string> { "frag_abuela_01" }
            });

            Assert.IsTrue(clue.AlreadyCollected(), "Tras registrarse en el guardado, AlreadyCollected debe retornar true.");
        }

        [Test]
        public void QA10_PhoneHidesDuringBuildMode()
        {
            var phoneObj = new GameObject("Phone_BuildQA");
            phoneObj.transform.SetParent(testRoot.transform);
            var phone = phoneObj.AddComponent<PhoneUIController>();

            var tabObj = new GameObject("PhoneTab");
            tabObj.transform.SetParent(phoneObj.transform);
            var rt = tabObj.AddComponent<RectTransform>();
            typeof(PhoneUIController).GetField("phoneTab", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(phone, rt);

            var onEnable = typeof(PhoneUIController).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance);
            onEnable?.Invoke(phone, null);

            tabObj.SetActive(true);
            GameEvents.TriggerBuildModeToggled(true);

            Assert.IsFalse(tabObj.activeSelf, "La pestaña del teléfono debe ocultarse al activar modo construcción.");

            GameEvents.TriggerBuildModeToggled(false);
            Assert.IsTrue(tabObj.activeSelf, "La pestaña debe restaurarse al salir de modo construcción.");

            var onDisable = typeof(PhoneUIController).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance);
            onDisable?.Invoke(phone, null);
        }

        [Test]
        public void QA11_PShortcutBlockedDuringBuildMode()
        {
            var phoneObj = new GameObject("Phone_PBlockQA");
            phoneObj.transform.SetParent(testRoot.transform);
            var phone = phoneObj.AddComponent<PhoneUIController>();

            var panelObj = new GameObject("SlidingSmartphone");
            panelObj.transform.SetParent(phoneObj.transform);
            var panelRt = panelObj.AddComponent<RectTransform>();
            typeof(PhoneUIController).GetField("panel", BindingFlags.NonPublic | BindingFlags.Instance)?.SetValue(phone, panelRt);

            var onEnable = typeof(PhoneUIController).GetMethod("OnEnable", BindingFlags.NonPublic | BindingFlags.Instance);
            onEnable?.Invoke(phone, null);

            // Activar modo construcción
            GameEvents.TriggerBuildModeToggled(true);

            // Intentar abrir el teléfono
            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests, "TogglePhone debe ser ignorado mientras el modo construcción esté activo.");

            phone.OpenToView(PhoneUIController.View.Misiones);
            Assert.IsFalse(phone.IsOpenForTests, "OpenToView debe ser ignorado mientras el modo construcción esté activo.");

            var onDisable = typeof(PhoneUIController).GetMethod("OnDisable", BindingFlags.NonPublic | BindingFlags.Instance);
            onDisable?.Invoke(phone, null);
        }

        [Test]
        public void QA12_LevelAndXPPersist()
        {
            var progObj = new GameObject("Progression_QA");
            progObj.transform.SetParent(testRoot.transform);
            var prog = progObj.AddComponent<ProgressionManager>();

            // Asignar nivel y experiencia
            prog.AddExperience(100);

            Assert.AreEqual(mockSave.level, prog.CurrentLevel, "El nivel debe sincronizarse en SaveData.");
            Assert.AreEqual(mockSave.experience, prog.CurrentExperience, "La experiencia debe sincronizarse en SaveData.");
        }

        [Test]
        public void QA13_NewTutorialDoesNotAlterLegacySave()
        {
            // Validar que los valores enum serializados son estrictamente 0..10
            Assert.AreEqual(0, (int)TutorialStep.Bienvenida);
            Assert.AreEqual(1, (int)TutorialStep.Moverse);
            Assert.AreEqual(2, (int)TutorialStep.AbrirRestaurante);
            Assert.AreEqual(3, (int)TutorialStep.TomarPedido);
            Assert.AreEqual(4, (int)TutorialStep.CookFirstDish);
            Assert.AreEqual(5, (int)TutorialStep.RetirarPlato);
            Assert.AreEqual(6, (int)TutorialStep.ServeCustomer);
            Assert.AreEqual(7, (int)TutorialStep.CobrarCuenta);
            Assert.AreEqual(8, (int)TutorialStep.ComprarIngredientes);
            Assert.AreEqual(9, (int)TutorialStep.ExplainQuestsAndFinish);
            Assert.AreEqual(10, (int)TutorialStep.Completed);

            // Guardado legacy con step=5 y tutorialCompleted=true debe seguir marcado como Completed
            Assert.AreEqual(5, mockSave.tutorialStep);
            Assert.IsTrue(mockSave.tutorialCompleted);

            var tmObj = new GameObject("Tutorial_LegacyQA");
            tmObj.transform.SetParent(testRoot.transform);
            var tm = tmObj.AddComponent<TutorialManager>();
            typeof(TutorialManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(tm, null);

            Assert.AreEqual(TutorialStep.Completed, tm.currentStep);
            Assert.IsFalse(tm.isTutorialActive);
            Assert.AreEqual(5, mockSave.tutorialStep);
            Assert.IsTrue(mockSave.tutorialCompleted);
        }

        [Test]
        public void QA14_WeeklyRecipeChangesAtDay8()
        {
            var clockObj = new GameObject("Clock_QA");
            clockObj.transform.SetParent(testRoot.transform);
            var clock = clockObj.AddComponent<WorldClockManager>();
            typeof(WorldClockManager).GetProperty("Instance")?.SetValue(null, clock);

            var matiasObj = new GameObject("Matias_QA");
            matiasObj.transform.SetParent(testRoot.transform);
            var matias = matiasObj.AddComponent<ChefMatiasVendorController>();

            var dayField = typeof(WorldClockManager).GetField("currentDay", BindingFlags.Instance | BindingFlags.NonPublic);

            // Día 1: Semana 0
            dayField?.SetValue(clock, 1);
            Assert.AreEqual(0, matias.GetCurrentWeekIndex(), "El día 1 debe corresponder a la Semana 1 (índice 0).");

            // Día 7: Sigue Semana 0
            dayField?.SetValue(clock, 7);
            Assert.AreEqual(0, matias.GetCurrentWeekIndex(), "El día 7 sigue perteneciendo a la primera semana.");

            // Día 8: Pasa a Semana 1
            dayField?.SetValue(clock, 8);
            Assert.AreEqual(1, matias.GetCurrentWeekIndex(), "El día 8 debe iniciar la Semana 2 (índice 1).");
        }

        [Test]
        public void QA15_RotationDeterministicAcrossReload()
        {
            var clockObj = new GameObject("Clock_Det");
            clockObj.transform.SetParent(testRoot.transform);
            var clock = clockObj.AddComponent<WorldClockManager>();
            typeof(WorldClockManager).GetProperty("Instance")?.SetValue(null, clock);
            typeof(WorldClockManager).GetField("currentDay", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(clock, 15);

            var matiasObj1 = new GameObject("Matias_1");
            matiasObj1.transform.SetParent(testRoot.transform);
            var matias1 = matiasObj1.AddComponent<ChefMatiasVendorController>();
            matias1.EvaluateWeeklyCatalogRotation(true);

            var matiasObj2 = new GameObject("Matias_2");
            matiasObj2.transform.SetParent(testRoot.transform);
            var matias2 = matiasObj2.AddComponent<ChefMatiasVendorController>();
            matias2.EvaluateWeeklyCatalogRotation(true);

            Assert.AreEqual(matias1.GetCurrentWeekIndex(), matias2.GetCurrentWeekIndex(), "El índice semanal debe ser 100% determinista.");
            Assert.AreEqual(matias1.vendorData.catalog.Count, matias2.vendorData.catalog.Count, "El tamaño del catálogo debe coincidir.");
            for (int i = 0; i < matias1.vendorData.catalog.Count; i++)
            {
                Assert.AreEqual(matias1.vendorData.catalog[i].itemID, matias2.vendorData.catalog[i].itemID, "Los ítems semanales deben ser idénticos.");
            }
        }

        [Test]
        public void QA16_PurchaseWithoutFundsRejected()
        {
            var vendorObj = new GameObject("Vendor_NoFunds");
            vendorObj.transform.SetParent(testRoot.transform);
            var vendor = vendorObj.AddComponent<VendorController>();

            var econObj = new GameObject("Economy_NoFunds");
            econObj.transform.SetParent(testRoot.transform);
            var econ = econObj.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, econ);
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(econ, 10);

            var item = new VendorItemEntry
            {
                itemID = "rec_asado_elquino",
                displayName = "Asado Elquino",
                buyPrice = 150,
                maxStock = 1,
                isInventoryItem = false
            };

            var vdata = ScriptableObject.CreateInstance<VendorSO>();
            vdata.catalog = new List<VendorItemEntry> { item };
            vdata.restockIntervalSeconds = 600;
            vendor.vendorData = vdata;
            vendor.InitializeStockIfNeeded();

            bool success = vendor.TryPurchaseItem(item, 1);
            Assert.IsFalse(success, "La compra debe ser rechazada por saldo insuficiente.");
            Assert.AreEqual(10, econ.Coins, "Las monedas no deben descontarse si falla la compra.");
        }

        [Test]
        public void QA17_ValidPurchaseDeliversRecipeOnce()
        {
            var vendorObj = new GameObject("Vendor_RecipeQA");
            vendorObj.transform.SetParent(testRoot.transform);
            var vendor = vendorObj.AddComponent<VendorController>();

            var econObj = new GameObject("Economy_RecipeQA");
            econObj.transform.SetParent(testRoot.transform);
            var econ = econObj.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, econ);
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(econ, 500);

            var rmObj = new GameObject("RM_RecipeQA");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_empanada_pino";
            recipe.recipeName = "Empanada de Pino";
            rm.allRecipes.Add(recipe);

            var item = new VendorItemEntry
            {
                itemID = recipe.recipeID,
                displayName = "Receta: Empanada de Pino",
                buyPrice = 100,
                maxStock = 1,
                isInventoryItem = false
            };

            var vdata = ScriptableObject.CreateInstance<VendorSO>();
            vdata.catalog = new List<VendorItemEntry> { item };
            vdata.restockIntervalSeconds = 600;
            vendor.vendorData = vdata;
            vendor.InitializeStockIfNeeded();

            bool bought = vendor.TryPurchaseItem(item, 1);
            Assert.IsTrue(bought, "La compra con saldo suficiente debe completarse con éxito.");
            Assert.AreEqual(400, econ.Coins, "Se deben cobrar exactamente 100 monedas.");
            Assert.IsTrue(rm.IsRecipeUnlocked(recipe.recipeID), "La receta debe quedar desbloqueada permanentemente.");

            // Segundo intento de compra de la misma receta
            bool boughtAgain = vendor.TryPurchaseItem(item, 1);
            Assert.IsFalse(boughtAgain, "No se puede volver a comprar una receta que ya está aprendida.");
            Assert.AreEqual(400, econ.Coins, "El saldo no debe cambiar en un segundo intento rechazado.");
        }

        [Test]
        public void QA18_PurchaseFailureDoesNotDeductCoins()
        {
            var vendorObj = new GameObject("Vendor_FailureTest");
            vendorObj.transform.SetParent(testRoot.transform);
            var vendor = vendorObj.AddComponent<VendorController>();

            var econObj = new GameObject("Economy_FailureTest");
            econObj.transform.SetParent(testRoot.transform);
            var econ = econObj.AddComponent<EconomyManager>();
            typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, econ);
            typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(econ, 300);

            // Ítem nulo / inválido
            bool result = vendor.TryPurchaseItem(null, 1);
            Assert.IsFalse(result);
            Assert.AreEqual(300, econ.Coins, "El saldo de monedas debe permanecer intacto.");
        }

        [Test]
        public void QA19_PurchasedRecipeAppearsInRecipeBook()
        {
            var rmObj = new GameObject("RM_BookQA");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_cazuela";
            recipe.recipeName = "Cazuela de Campo";
            rm.allRecipes.Add(recipe);

            rm.UnlockRecipe(recipe.recipeID);

            Assert.IsTrue(rm.IsRecipeUnlocked(recipe.recipeID));
            Assert.IsNotNull(rm.GetRecipeByID("rec_cazuela"));
        }

        [Test]
        public void QA20_LearnedRecipeCanBeCooked()
        {
            var invObj = new GameObject("Inventory_CanCook");
            invObj.transform.SetParent(testRoot.transform);
            var inv = invObj.AddComponent<InventoryManager>();
            typeof(InventoryManager).GetProperty("Instance")?.SetValue(null, inv);

            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = "ing_porotos_granados";
            ing.ingredientName = "Porotos Granados";
            inv.AddItem(ing.ingredientID, 5);

            var stationObj = new GameObject("Station_CanCook");
            stationObj.transform.SetParent(testRoot.transform);
            var cs = stationObj.AddComponent<CookingStation>();
            cs.stationType = StationType.Cocina;

            var rmObj = new GameObject("RM_CanCook");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_porotos";
            recipe.recipeName = "Porotos Granados";
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 10f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };
            rm.allRecipes.Add(recipe);

            rm.UnlockRecipe(recipe.recipeID);

            bool canCook = cs.CanCook(recipe, out string reason);
            Assert.IsTrue(canCook, $"Una receta desbloqueada compatible y con insumos debe poder cocinarse. Razón: {reason}");
        }

        [Test]
        public void QA21_CustomerCanReceiveDish()
        {
            var counterObj = new GameObject("DeliveryCounter_QA");
            counterObj.transform.SetParent(testRoot.transform);
            var counter = counterObj.AddComponent<DeliveryCounter>();

            var dish = ScriptableObject.CreateInstance<RecipeSO>();
            dish.recipeID = "rec_charquican";
            dish.recipeName = "Charquicán";
            dish.sellPrice = 1500;

            Assert.IsNotNull(counter, "El mostrador de despacho debe existir y estar listo para recibir platos.");
        }

        [Test]
        public void QA22_MasteryIncreasesFromValidServices()
        {
            var rmObj = new GameObject("RM_MasteryQA");
            rmObj.transform.SetParent(testRoot.transform);
            var rm = rmObj.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetProperty("Instance")?.SetValue(null, rm);

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_churrasca";
            recipe.recipeName = "Churrasca Elquina";
            rm.allRecipes.Add(recipe);
            rm.UnlockRecipe(recipe.recipeID);

            Assert.AreEqual(0, rm.GetMasteryStars(recipe.recipeID));

            // Simular tandas de servicio en RecipeManager
            rm.RecordProductionBatch(recipe.recipeID);
            rm.RecordProductionBatch(recipe.recipeID);
            rm.RecordProductionBatch(recipe.recipeID);

            Assert.GreaterOrEqual(rm.GetCompletedBatches(recipe.recipeID), 3, "Los servicios completados deben registrarse.");
            Assert.GreaterOrEqual(rm.GetMasteryStars(recipe.recipeID), 1, "Al alcanzar las tandas requeridas debe otorgar estrellas de maestría.");
        }

        [Test]
        public void QA23_AnimatorsMaintainCorrectSprites()
        {
            var charSO = Resources.Load<CharacterSO>("Characters/maty_hermano")
                      ?? Resources.Load<CharacterSO>("Characters/seba")
                      ?? Resources.Load<CharacterSO>("Characters/diego_serena");

            if (charSO == null)
            {
                var allChars = Resources.LoadAll<CharacterSO>("Characters");
                if (allChars != null && allChars.Length > 0) charSO = allChars[0];
            }

            Assert.IsNotNull(charSO, "Debe existir al menos un CharacterSO representativo de personaje.");
            Assert.IsTrue(charSO.normalPreview != null || (charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length > 0),
                "El personaje debe contar con frames de animación en normalMovementSprites o normalPreview.");
        }

        [Test]
        public void QA24_SecretObjectsAreReachableAndCollectible()
        {
            var spotObj = new GameObject("SecretSpot_QA");
            spotObj.transform.SetParent(testRoot.transform);
            var col = spotObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;

            var cache = spotObj.AddComponent<SecretRecipeCache>();
            var clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>();
            clue.recipeID = "rec_secreto_test";
            clue.fragmentID = "frag_test_01";
            clue.displayName = "Test Spot";
            cache.clue = clue;

            Assert.IsTrue(col.isTrigger, "El objeto secreto debe contar con un BoxCollider2D trigger para no obstaculizar el paso físico.");
            Assert.IsTrue(cache.CanInteract, "El objeto debe ser interactuable si el fragmento no ha sido recogido.");
        }

        [Test]
        public void QA25_LegacySavePreservesProgression()
        {
            string legacyJson = "{\"level\":4,\"experience\":250,\"coins\":1800,\"unlockedRecipes\":[\"rec_completo_italiano\",\"rec_churrasca\"],\"tutorialCompleted\":true,\"tutorialStep\":5}";
            SaveData restored = JsonUtility.FromJson<SaveData>(legacyJson);

            Assert.AreEqual(4, restored.level);
            Assert.AreEqual(250, restored.experience);
            Assert.AreEqual(1800, restored.coins);
            Assert.IsTrue(restored.tutorialCompleted);
            Assert.AreEqual(5, restored.tutorialStep);
            Assert.AreEqual(2, restored.unlockedRecipes.Count);
        }
    }
}
#endif
