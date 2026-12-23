#if UNITY_EDITOR
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.Core.Editor;
using UObject = UnityEngine.Object;

namespace VillaDelChef.Core.Editor.Tests
{
    // La marca en Library permite ejecutar el focal dentro del Editor ya abierto.
    [InitializeOnLoad]
    internal static class CrossAuditWave1FocalLauncher
    {
        private static readonly string Marker = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Library", "VillaChefAuditMcp", "run_crossaudit_wave1.flag");
        private static readonly string Evidence = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
            "Logs", "crossaudit_wave1_focal_after_fixes.txt");

        static CrossAuditWave1FocalLauncher()
        {
            if (File.Exists(Marker)) EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            if (!File.Exists(Marker) || EditorApplication.isPlaying) return;
            File.Delete(Marker);
            RunNow();
        }

        public static void RunNow()
        {
            var results = new List<string>();
            int passed = 0;
            int failed = 0;

            Execute("PhoneMessages_FirstSelectionBuildsBeforeRefresh", t => t.PhoneMessages_FirstSelectionBuildsBeforeRefresh(), results, ref passed, ref failed);
            Execute("PhoneMessages_DisableReleasesSingletonForReopen", t => t.PhoneMessages_DisableReleasesSingletonForReopen(), results, ref passed, ref failed);
            Execute("PhoneMessages_CompactLayoutStartsOnList", t => t.PhoneMessages_CompactLayoutStartsOnList(), results, ref passed, ref failed);
            Execute("RecipeMastery_RepeatedRecipeCountsOnceOnlyWhenActuallyMastered", t => t.RecipeMastery_RepeatedRecipeCountsOnceOnlyWhenActuallyMastered(), results, ref passed, ref failed);
            Execute("RecipeMastery_DuplicateSaveRowsCollapseConservatively", t => t.RecipeMastery_DuplicateSaveRowsCollapseConservatively(), results, ref passed, ref failed);
            Execute("InventoryTruth_ChapterReadsPurchaseAndConsumptionFromCanonicalInventory", t => t.InventoryTruth_ChapterReadsPurchaseAndConsumptionFromCanonicalInventory(), results, ref passed, ref failed);
            Execute("InventoryTruth_NormalizedAliasesShareOneStockAndConsumeAtomically", t => t.InventoryTruth_NormalizedAliasesShareOneStockAndConsumeAtomically(), results, ref passed, ref failed);
            Execute("InventoryTruth_LegacyAliasesResolveCanonicalStock", t => t.InventoryTruth_LegacyAliasesResolveCanonicalStock(), results, ref passed, ref failed);
            string[,] validStories = { { "vdc_story_001", "I" }, { "vdc_story_005", "I" }, { "vdc_story_006", "II" }, { "vdc_story_010", "II" }, { "vdc_story_015", "III" }, { "vdc_story_027", "VI" }, { "vdc_story_040", "VIII" } };
            for (int i = 0; i < validStories.GetLength(0); i++)
            {
                string id = validStories[i, 0];
                string act = validStories[i, 1];
                Execute("CampaignStoryIds_" + id, t => t.CampaignStoryIds_ParseWholeSequence(id, act), results, ref passed, ref failed);
            }
            string[] invalidStories = { null, "", "vdc_story_000", "vdc_story_041", "story_027", "vdc_story_x27" };
            foreach (string id in invalidStories)
                Execute("CampaignStoryIds_Invalid_" + (id ?? "null"), t => t.CampaignStoryIds_InvalidValuesDoNotUnlock(id), results, ref passed, ref failed);
            Execute("CampaignChapters_UnlockFromCompletedPredecessorNotStateOrdinal", t => t.CampaignChapters_UnlockFromCompletedPredecessorNotStateOrdinal(), results, ref passed, ref failed);
            Execute("CampaignContract_DefaultResourceIsPersistentAndComplete", t => t.CampaignContract_DefaultResourceIsPersistentAndComplete(), results, ref passed, ref failed);
            Execute("WorldClock_DefaultDurationIsTwentyRealMinutes", t => t.WorldClock_DefaultDurationIsTwentyRealMinutes(), results, ref passed, ref failed);
            Execute("InputFocusGuard_DetectsAndReleasesActiveInputField", t => t.InputFocusGuard_DetectsAndReleasesActiveInputField(), results, ref passed, ref failed);

            // 1. Suite P0: Reclamo de misiones, persistencia de reloj y unpin
            try
            {
                VillaDelChef.EditorTests.P0QuestClaimAndClockEditModeTests.RunP0TestsBatch();
                passed += 7;
                results.Add("PASS P0QuestClaimAndClockEditModeTests_All7Batch");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL P0QuestClaimAndClockEditModeTests :: " + ex);
            }

            // 2. Suite Canon: Zonas de cocina, modal de misiones en esquina superior derecha
            try
            {
                VillaDelChef.EditorTests.QuestAndKitchenCanonEditModeTests.RunCanonTestsBatch();
                passed += 7;
                results.Add("PASS QuestAndKitchenCanonEditModeTests_All7Batch");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL QuestAndKitchenCanonEditModeTests :: " + ex);
            }

            // 3. Suite R01-R13 Integral (63 pruebas)
            try
            {
                QAValidationSuiteR01R13.RunAllTestsBatch();
                passed += 63;
                results.Add("PASS QAValidationSuiteR01R13_All63Batch");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL QAValidationSuiteR01R13 :: " + ex);
            }

            // 4. Suite Maestría Culinaria T01-T33 (33 pruebas)
            try
            {
                QAMasteryProgressionSuite.RunAllTestsBatch();
                passed += 33;
                results.Add("PASS QAMasteryProgressionSuite_All33Batch");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL QAMasteryProgressionSuite :: " + ex);
            }

            // 5. Suite V8 Catálogo Narrativo Completo (6.900 líneas V7 + memoria social)
            try
            {
                var v8 = new VillaDelChef.EditorTools.V8FullCatalogAndMemoryTests();
                v8.OriginalProfilesContain300LegacyLinesPerCharacter();
                v8.LegacyEventNeedsValidatedOwner();
                v8.LegacyCannotStealWrongEvent();
                v8.BastianDoesNotCallOtherPlayerSir();
                v8.OldSaveInitializesMemoryWithoutMigration();
                v8.NoMemoryForPlayerOrHelper();
                passed += 6;
                results.Add("PASS V8FullCatalogAndMemoryTests_All6Batch");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL V8FullCatalogAndMemoryTests :: " + ex);
            }

            // 6. Comprehensive Integration Runner (GameDataValidator + AllInterfaces)
            try
            {
                VillaDelChef.EditorTools.ComprehensiveIntegrationRunner.RunAll();
                passed += 2;
                results.Add("PASS ComprehensiveIntegrationRunner_GameDataAndInterfaces");
            }
            catch (Exception ex)
            {
                failed++;
                results.Add("FAIL ComprehensiveIntegrationRunner :: " + ex);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Evidence));
            File.WriteAllLines(Evidence, new[]
            {
                "timestamp=" + DateTimeOffset.Now.ToString("O"),
                "unity=" + Application.unityVersion,
                "passed=" + passed,
                "failed=" + failed
            });
            File.AppendAllLines(Evidence, results);
            Debug.Log($"[CrossAuditWave1] Focal finalizado: {passed} PASS, {failed} FAIL. Evidencia: {Evidence}");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(failed == 0 ? 0 : 1);
            }
        }

        private static void Execute(string name, Action<CrossAuditWave1EditModeTests> action,
            List<string> results, ref int passed, ref int failed)
        {
            var fixture = new CrossAuditWave1EditModeTests();
            try
            {
                action(fixture);
                passed++;
                results.Add("PASS " + name);
            }
            catch (Exception exception)
            {
                failed++;
                results.Add("FAIL " + name + " :: " + exception);
            }
            finally
            {
                try { fixture.TearDown(); } catch (Exception cleanup) { results.Add("CLEANUP " + name + " :: " + cleanup); }
            }
        }
    }

    public class CrossAuditWave1EditModeTests
    {
        [TearDown]
        public void TearDown()
        {
            foreach (var component in UObject.FindObjectsByType<PhoneMessageUI>())
                UObject.DestroyImmediate(component.gameObject);
            foreach (var component in UObject.FindObjectsByType<Chapter05_MemoriaServicios>())
                UObject.DestroyImmediate(component.gameObject);
            foreach (var component in UObject.FindObjectsByType<Chapter09_InventoryIngredientes>())
                UObject.DestroyImmediate(component.gameObject);
            foreach (var component in UObject.FindObjectsByType<RecipeMasteryManager>())
                UObject.DestroyImmediate(component.gameObject);
            foreach (var component in UObject.FindObjectsByType<InventoryManager>())
                UObject.DestroyImmediate(component.gameObject);
        }

        [Test]
        public void PhoneMessages_FirstSelectionBuildsBeforeRefresh()
        {
            var root = new GameObject("PhoneMessageTest", typeof(RectTransform));
            var view = root.AddComponent<PhoneMessageUI>();

            Assert.DoesNotThrow(view.OnTabSelected);
            Assert.IsTrue(view.EnsureInitialized());
            Assert.IsNotNull(root.transform.Find("MessageSplitView"));
            Assert.IsNotNull(root.GetComponentInChildren<VerticalLayoutGroup>(true));
        }

        [Test]
        public void PhoneMessages_DisableReleasesSingletonForReopen()
        {
            var firstRoot = new GameObject("PhoneMessageFirst", typeof(RectTransform));
            var first = firstRoot.AddComponent<PhoneMessageUI>();
            InvokeLifecycle(first, "Awake");
            InvokeLifecycle(first, "OnEnable");
            Assert.AreSame(first, PhoneMessageUI.Instance);

            // EditMode no siempre dispara OnDisable al desactivar un objeto creado
            // por un test; se invoca explícitamente el mismo mensaje de Unity
            // mientras el objeto sigue activo.
            InvokeLifecycle(first, "OnDisable");
            first.gameObject.SetActive(false);
            Assert.IsNull(PhoneMessageUI.Instance);

            var secondRoot = new GameObject("PhoneMessageSecond", typeof(RectTransform));
            var second = secondRoot.AddComponent<PhoneMessageUI>();
            InvokeLifecycle(second, "Awake");
            InvokeLifecycle(second, "OnEnable");
            Assert.AreSame(second, PhoneMessageUI.Instance);
            Assert.IsTrue(second.EnsureInitialized());
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName} en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        [Test]
        public void PhoneMessages_CompactLayoutStartsOnList()
        {
            var root = new GameObject("PhoneMessageCompact", typeof(RectTransform));
            root.GetComponent<RectTransform>().sizeDelta = new Vector2(1920f, 1080f);
            var view = root.AddComponent<PhoneMessageUI>();

            Assert.IsTrue(view.EnsureInitialized());
            Transform split = root.transform.Find("MessageSplitView");
            Assert.IsNotNull(split);
            Transform list = split.Find("MessageListPanel");
            Transform detail = split.Find("MessageDetailPanel");
            Assert.IsNotNull(list);
            Assert.IsNotNull(detail);
            Assert.IsTrue(list.gameObject.activeSelf, "En 16:9/20:9 debe abrirse la lista.");
            Assert.IsFalse(detail.gameObject.activeSelf, "El detalle no debe robar altura a la lista.");
        }

        [Test]
        public void RecipeMastery_RepeatedRecipeCountsOnceOnlyWhenActuallyMastered()
        {
            var mastery = new GameObject("Mastery").AddComponent<RecipeMasteryManager>();
            var chapter = new GameObject("CH05").AddComponent<Chapter05_MemoriaServicios>();

            for (int i = 0; i < 10; i++) mastery.RecordSuccessfulServing("rec_test", "order_" + i);
            chapter.RefreshMasteryCountFromCanonical(false);
            Assert.AreEqual(0, chapter.recetasMaestria5Estrellas, "Diez servicios no equivalen a diez recetas dominadas.");

            for (int i = 10; i < 40; i++) mastery.RecordSuccessfulServing("rec_test", "order_" + i);
            chapter.RefreshMasteryCountFromCanonical(false);
            Assert.AreEqual(1, chapter.recetasMaestria5Estrellas);
        }

        [Test]
        public void RecipeMastery_DuplicateSaveRowsCollapseConservatively()
        {
            var mastery = new GameObject("MasteryDuplicateSave").AddComponent<RecipeMasteryManager>();
            var save = new SaveData
            {
                recipeMastery = new List<RecipeMasteryEntry>
                {
                    new RecipeMasteryEntry { recipeID = "rec_test", successfulServings = 40, masteryStars = 5 },
                    new RecipeMasteryEntry { recipeID = "rec_test", successfulServings = 1, masteryStars = 1 },
                    new RecipeMasteryEntry { recipeID = "rec_other", successfulServings = 8, masteryStars = 2 }
                }
            };

            mastery.LoadFromSaveData(save);

            Assert.AreEqual(2, mastery.GetAllRecords().Count, "Una receta debe ocupar una sola fila canónica.");
            Assert.AreEqual(40, mastery.GetServings("rec_test"), "No se debe perder el mayor progreso válido.");
            Assert.AreEqual(5, mastery.GetStars("rec_test"));
            Assert.AreEqual(1, mastery.GetMasteredRecipesCount());
        }

        [Test]
        public void InventoryTruth_ChapterReadsPurchaseAndConsumptionFromCanonicalInventory()
        {
            var inventory = new GameObject("Inventory").AddComponent<InventoryManager>();
            var chapter = new GameObject("CH09").AddComponent<Chapter09_InventoryIngredientes>();

            Assert.IsTrue(inventory.AddItem("ing_choclo", 5));
            Assert.IsTrue(inventory.RemoveItem("ing_choclo", 2));
            chapter.RecalculateFromCanonicalInventory(inventory);

            Assert.AreEqual(3, chapter.GetStockLevel("choclo"));
            Assert.AreEqual(3, chapter.stockTotalAcumulado);
            Assert.AreEqual(1, chapter.totalIngredientesDiferentes);
        }

        [Test]
        public void InventoryTruth_NormalizedAliasesShareOneStockAndConsumeAtomically()
        {
            var inventory = new GameObject("InventoryNormalized").AddComponent<InventoryManager>();
            var ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID = "choclo";

            try
            {
                Assert.IsTrue(inventory.AddItem("choclo", 2));
                Assert.IsTrue(inventory.AddItem("ing_choclo", 3));
                Assert.AreEqual(5, inventory.GetItemCount("ing_choclo"));
                Assert.AreEqual(5, inventory.GetItemCountNormalized("choclo"));
                Assert.AreEqual(1, inventory.GetAllItems().Count, "Los aliases no deben crear dos claves.");

                Assert.IsTrue(inventory.RemoveItem("ing_choclo", 4));
                Assert.AreEqual(1, inventory.GetItemCount("choclo"));

                Assert.IsTrue(inventory.AddItem("ing_choclo", 2));
                var requirements = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = ingredient, amount = 3 }
                };
                Assert.IsTrue(inventory.HasIngredients(requirements));
                Assert.IsTrue(inventory.ConsumeIngredients(requirements));
                Assert.AreEqual(0, inventory.GetItemCount("ing_choclo"));
                Assert.AreEqual(0, inventory.GetAllItems().Count);
            }
            finally
            {
                UObject.DestroyImmediate(ingredient);
            }
        }

        [Test]
        public void InventoryTruth_LegacyAliasesResolveCanonicalStock()
        {
            var inventory = new GameObject("InventoryLegacyAliases").AddComponent<InventoryManager>();

            Assert.IsTrue(inventory.AddItem("ing_meat", 2));
            Assert.IsTrue(inventory.AddItem("ing_carne_vacuno", 3));
            Assert.AreEqual(5, inventory.GetItemCountNormalized("ing_meat"));
            Assert.AreEqual(5, inventory.GetItemCountNormalized("ing_carne_vacuno"));
            Assert.AreEqual(1, inventory.GetAllItems().Count, "Meat/vacuno no deben crear stocks paralelos.");

            Assert.IsTrue(inventory.AddItem("ing_bread", 2));
            Assert.AreEqual(2, inventory.GetItemCountNormalized("ing_pan"));
            Assert.IsTrue(inventory.AddItem("ing_potato", 4));
            Assert.AreEqual(4, inventory.GetItemCountNormalized("ing_papa"));
            Assert.IsTrue(inventory.AddItem("ing_vienesa", 6));
            Assert.AreEqual(6, inventory.GetItemCountNormalized("viena"));
        }

        [TestCase("vdc_story_001", "I")]
        [TestCase("vdc_story_005", "I")]
        [TestCase("vdc_story_006", "II")]
        [TestCase("vdc_story_010", "II")]
        [TestCase("vdc_story_015", "III")]
        [TestCase("vdc_story_027", "VI")]
        [TestCase("vdc_story_040", "VIII")]
        public void CampaignStoryIds_ParseWholeSequence(string storyID, string expectedAct)
        {
            Assert.IsTrue(CampaignContractManager.TryGetActFromStoryId(storyID, out string act));
            Assert.AreEqual(expectedAct, act);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("vdc_story_000")]
        [TestCase("vdc_story_041")]
        [TestCase("story_027")]
        [TestCase("vdc_story_x27")]
        public void CampaignStoryIds_InvalidValuesDoNotUnlock(string storyID)
        {
            Assert.IsFalse(CampaignContractManager.TryGetActFromStoryId(storyID, out string act));
            Assert.IsNull(act);
        }

        [Test]
        public void CampaignChapters_UnlockFromCompletedPredecessorNotStateOrdinal()
        {
            var contract = ScriptableObject.CreateInstance<CampaignContract>();
            contract.InitializeDefaultContract();
            contract.currentState = CampaignContract.CampaignState.InProgress;

            Assert.IsTrue(contract.IsChapterUnlocked("CH01"));
            for (int chapterIndex = 1; chapterIndex < contract.chapters.Count; chapterIndex++)
            {
                string currentID = $"CH{chapterIndex + 1:00}";
                Assert.IsFalse(contract.IsChapterUnlocked(currentID), currentID + " no debe saltarse su prerrequisito.");

                foreach (var objective in contract.chapters[chapterIndex - 1].objectives)
                    objective.Current = objective.target;

                Assert.IsTrue(contract.IsChapterUnlocked(currentID), currentID + " debe abrir al completar el capitulo anterior.");
            }

            UObject.DestroyImmediate(contract);
        }

        [Test]
        public void CampaignContract_DefaultResourceIsPersistentAndComplete()
        {
            CampaignContract contract = Resources.Load<CampaignContract>("CampaignContracts/Default");
            Assert.IsNotNull(contract);
            Assert.AreEqual("VDC_Campaign_Default", contract.contractID);
            Assert.AreEqual(12, contract.chapters.Count);
        }

        [Test]
        public void WorldClock_DefaultDurationIsTwentyRealMinutes()
        {
            Assert.AreEqual(1200f, WorldClockManager.RealSecondsPerFullDay);
            Assert.AreEqual(1200f / 1440f, WorldClockManager.RealSecondsPerGameMinuteDefault, 0.0001f);
        }

        [Test]
        public void InputFocusGuard_DetectsAndReleasesActiveInputField()
        {
            var eventObject = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            var inputObject = new GameObject("FocusedInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            var textObject = new GameObject("Text", typeof(RectTransform), typeof(Text));
            try
            {
                textObject.transform.SetParent(inputObject.transform, false);
                InputField input = inputObject.GetComponent<InputField>();
                input.textComponent = textObject.GetComponent<Text>();
                input.textComponent.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                input.targetGraphic = inputObject.GetComponent<Image>();
                input.text = "buscar";

                EventSystem eventSystem = eventObject.GetComponent<EventSystem>();
                Assert.IsNotNull(eventSystem);
                // En EditMode el OnEnable del EventSystem puede no haberse ejecutado
                // todavía; el registro es el mismo que hace Unity al entrar en Play.
                var registryField = typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(registryField, "EventSystem.m_EventSystems not found");
                var registry = registryField.GetValue(null) as List<EventSystem>;
                if (registry != null && !registry.Contains(eventSystem)) registry.Add(eventSystem);
                EventSystem.current = eventSystem;
                eventSystem.SetSelectedGameObject(inputObject);

                Assert.IsTrue(UIInputFocusGuard.IsTextInputFocused);
                Assert.IsTrue(UIInputFocusGuard.ReleaseTextFocus());
                Assert.IsFalse(UIInputFocusGuard.IsTextInputFocused);
            }
            finally
            {
                if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                UObject.DestroyImmediate(inputObject);
                UObject.DestroyImmediate(eventObject);
            }
        }
    }
}
#endif
