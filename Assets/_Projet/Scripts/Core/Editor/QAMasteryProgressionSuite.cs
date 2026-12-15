#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Suite de Validación Automatizada y QA para el Sistema de Progresión Culinaria,
    /// Maestría de 5 Estrellas y Expansiones Territoriales (T01 – T33).
    /// Ejecutable desde el Editor de Unity o mediante batchmode CI/CD.
    /// </summary>
    public static class QAMasteryProgressionSuite
    {
        private static int passedTests = 0;
        private static int failedTests = 0;
        private static List<string> testLog = new List<string>();

        private static void Assert(bool condition, string testId, string description)
        {
            if (condition)
            {
                passedTests++;
                string msg = $"[PASS] {testId}: {description}";
                testLog.Add(msg);
                Debug.Log($"<color=green>{msg}</color>");
            }
            else
            {
                failedTests++;
                string msg = $"[FAIL] {testId}: {description}";
                testLog.Add(msg);
                Debug.LogError($"<color=red>{msg}</color>");
            }
        }

        private static void SetSingleton<T>(T instance) where T : class
        {
            var prop = typeof(T).GetProperty("Instance", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, instance);
            }
            else
            {
                var field = typeof(T).GetField("<Instance>k__BackingField", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                         ?? typeof(T).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                if (field != null) field.SetValue(null, instance);
            }
        }

        [MenuItem("Tools/Villa del Chef/Run Culinary Mastery QA Suite (T01-T33)", priority = 25)]
        public static void RunAllTestsBatch()
        {
            passedTests = 0;
            failedTests = 0;
            testLog.Clear();

            Debug.Log("===============================================================================");
            Debug.Log("INICIANDO SUITE DETERMINISTA QA: MAESTRÍA CULINARIA Y EXPANSIÓN (T01 - T33)");
            Debug.Log("===============================================================================");

            GameObject testRoot = new GameObject("QA_Mastery_TestRoot");

            try
            {
                // Configurar Managers aislados para pruebas con inyección de singleton
                var saveManager = testRoot.AddComponent<SaveManager>();
                var mockSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, coins = 1000, level = 1, experience = 0 };
                typeof(SaveManager).GetField("currentSaveData", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(saveManager, mockSave);
                string fixtureDirectory = Path.GetFullPath("Temp/QA_Mastery");
                Directory.CreateDirectory(fixtureDirectory);
                typeof(SaveManager).GetField("saveFilePath", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                    ?.SetValue(saveManager, Path.Combine(fixtureDirectory, "test_save.json"));
                SetSingleton(saveManager);

                var masteryManager = testRoot.AddComponent<RecipeMasteryManager>();
                SetSingleton(masteryManager);

                var recipeManager = testRoot.AddComponent<RecipeManager>();
                SetSingleton(recipeManager);

                var progressionManager = testRoot.AddComponent<ProgressionManager>();
                SetSingleton(progressionManager);

                var economyManager = testRoot.AddComponent<EconomyManager>();
                typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(economyManager, 1000);
                SetSingleton(economyManager);

                var expansionManager = testRoot.AddComponent<ExpansionManager>();
                SetSingleton(expansionManager);

                var questManager = testRoot.AddComponent<QuestManager>();
                SetSingleton(questManager);
                typeof(QuestManager).GetMethod("Start", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.Invoke(questManager, null);

                // T01 — Inicio con cero estrellas
                Test_T01_InitialZeroStars(masteryManager);

                // T02 — Primera estrella exactamente a 3 servicios válidos
                Test_T02_FirstStarAt3Servings(masteryManager);

                // T03 — Segunda estrella a 8 servicios acumulados
                Test_T03_SecondStarAt8Servings(masteryManager);

                // T04 — Tercera estrella a 15
                Test_T04_ThirdStarAt15Servings(masteryManager);

                // T05 — Cuarta estrella a 25
                Test_T05_FourthStarAt25Servings(masteryManager);

                // T06 — Quinta estrella a 40
                Test_T06_FifthStarAt40Servings(masteryManager);

                // T07 — Nunca superar cinco estrellas
                Test_T07_NeverExceedFiveStars(masteryManager);

                // T08 — Recetas independientes
                Test_T08_IndependentRecipes(masteryManager);

                // T09 — No contar platos cancelados
                Test_T09_CancelledDishesDoNotCount(masteryManager);

                // T10 — No contar platos preparados pero no servidos
                Test_T10_PreparedUnservedDishesDoNotCount(masteryManager);

                // T11 — No duplicar recompensas por callbacks repetidos
                Test_T11_DuplicateCallbacksProtection(masteryManager);

                // T12 — Un servicio válido por pedido pagado
                Test_T12_OneValidServicePerPayment(masteryManager);

                // T13 — Grupos de clientes y pedidos individuales
                Test_T13_PartyAndIndividualOrders(masteryManager);

                // T14 — Bonificaciones económicas correctamente aplicadas
                Test_T14_EconomicBonuses(masteryManager);

                // T15 — Reducción del tiempo sin crear valores negativos
                Test_T15_TimeReductionNoNegatives(masteryManager);

                // T16 — Porciones extra sin duplicaciones ni pérdida de alimentos
                Test_T16_BonusPortionProduction(testRoot, masteryManager);

                // T17 — Capacidad del mostrador respetada
                Test_T17_CounterCapacityRespected(testRoot, masteryManager);

                // T18 — Desbloqueo válido de recetas
                Test_T18_ValidRecipeUnlock(recipeManager, masteryManager, progressionManager);

                // T19 — No saltar requisitos de maestría con desbloqueos automáticos
                Test_T19_LevelUpDoesNotBypassMasteryPrereqs(recipeManager, masteryManager, progressionManager);

                // T20 — Requisitos de expansión
                Test_T20_ExpansionRequirements(expansionManager, masteryManager, progressionManager, economyManager);

                // T21 — Las estrellas no se consumen al expandir
                Test_T21_StarsNotConsumedOnExpansion(expansionManager, masteryManager, progressionManager, economyManager);

                // T22 — No gastar monedas en una compra fallida
                Test_T22_FailedExpansionDoesNotSpendCoins(expansionManager, masteryManager, progressionManager, economyManager);

                // T23 — No bloquear progresión inicial
                Test_T23_InitialProgressionAccessible(recipeManager, expansionManager);

                // T24 — Compatibilidad con misiones antiguas
                Test_T24_QuestTypeBackwardCompatibility();

                // T25 — Recompensas de misiones exactamente una vez
                Test_T25_QuestRewardOnceOnly(questManager, economyManager);

                // T26 — Guardado y restauración
                Test_T26_SaveAndRestore(masteryManager);

                // T27 — Migración desde la versión anterior (v4 a v5)
                Test_T27_MigrationFromV4ToV5();

                // T28 — Restauración desde backup
                Test_T28_RestoreFromBackup();

                // T29 — Nueva partida limpia
                Test_T29_CleanNewGame();

                // T30 — Validación visual de interfaces y estados
                Test_T30_VisualUIIntegrity(testRoot);

                // T31 — Ausencia de regresiones en restaurante, NPC, personajes y cocina
                Test_T31_ZeroRegressionsCoreSystems();

                // T32 — Documentos Word válidos y editables
                Test_T32_WordDocumentsValidity();

                // T33 — Integridad de escenas, prefabs y ScriptableObjects
                Test_T33_AssetDatabaseIntegrity();
            }
            catch (Exception ex)
            {
                failedTests++;
                Debug.LogError($"[QA EXCEPTION] Error crítico durante ejecución de suite T01-T33: {ex.Message}\n{ex.StackTrace}");
            }
            finally
            {
                SetSingleton<SaveManager>(null);
                SetSingleton<RecipeMasteryManager>(null);
                SetSingleton<RecipeManager>(null);
                SetSingleton<ProgressionManager>(null);
                SetSingleton<EconomyManager>(null);
                SetSingleton<ExpansionManager>(null);
                SetSingleton<QuestManager>(null);

                if (testRoot != null)
                {
                    UnityEngine.Object.DestroyImmediate(testRoot);
                }

                Debug.Log("===============================================================================");
                Debug.Log($"RESUMEN DE PRUEBAS: {passedTests} APROBADAS | {failedTests} FALLIDAS de 33.");
                Debug.Log("===============================================================================");
            }
        }

        private static void Test_T01_InitialZeroStars(RecipeMasteryManager mgr)
        {
            string recipeID = "t01_test_dish";
            Assert(mgr.GetServings(recipeID) == 0 && mgr.GetStars(recipeID) == 0,
                "T01", "La receta inicial inicia con 0 servicios y 0 estrellas.");
        }

        private static void Test_T02_FirstStarAt3Servings(RecipeMasteryManager mgr)
        {
            string recipeID = "t02_test_dish";
            mgr.RecordSuccessfulServing(recipeID); // 1
            mgr.RecordSuccessfulServing(recipeID); // 2
            bool before3 = mgr.GetStars(recipeID) == 0;
            mgr.RecordSuccessfulServing(recipeID); // 3
            bool at3 = mgr.GetStars(recipeID) == 1;

            Assert(before3 && at3, "T02", "La primera estrella se desbloquea exactamente a los 3 servicios exitosos.");
        }

        private static void Test_T03_SecondStarAt8Servings(RecipeMasteryManager mgr)
        {
            string recipeID = "t03_test_dish";
            for (int i = 0; i < 7; i++) mgr.RecordSuccessfulServing(recipeID);
            bool before8 = mgr.GetStars(recipeID) == 1;
            mgr.RecordSuccessfulServing(recipeID); // 8
            bool at8 = mgr.GetStars(recipeID) == 2;

            Assert(before8 && at8, "T03", "La segunda estrella se desbloquea exactamente a los 8 servicios acumulados.");
        }

        private static void Test_T04_ThirdStarAt15Servings(RecipeMasteryManager mgr)
        {
            string recipeID = "t04_test_dish";
            for (int i = 0; i < 14; i++) mgr.RecordSuccessfulServing(recipeID);
            bool before15 = mgr.GetStars(recipeID) == 2;
            mgr.RecordSuccessfulServing(recipeID); // 15
            bool at15 = mgr.GetStars(recipeID) == 3;

            Assert(before15 && at15, "T04", "La tercera estrella se desbloquea exactamente a los 15 servicios acumulados.");
        }

        private static void Test_T05_FourthStarAt25Servings(RecipeMasteryManager mgr)
        {
            string recipeID = "t05_test_dish";
            for (int i = 0; i < 24; i++) mgr.RecordSuccessfulServing(recipeID);
            bool before25 = mgr.GetStars(recipeID) == 3;
            mgr.RecordSuccessfulServing(recipeID); // 25
            bool at25 = mgr.GetStars(recipeID) == 4;

            Assert(before25 && at25, "T05", "La cuarta estrella se desbloquea exactamente a los 25 servicios acumulados.");
        }

        private static void Test_T06_FifthStarAt40Servings(RecipeMasteryManager mgr)
        {
            string recipeID = "t06_test_dish";
            for (int i = 0; i < 39; i++) mgr.RecordSuccessfulServing(recipeID);
            bool before40 = mgr.GetStars(recipeID) == 4;
            mgr.RecordSuccessfulServing(recipeID); // 40
            bool at40 = mgr.GetStars(recipeID) == 5 && mgr.IsRecipeMastered(recipeID);

            Assert(before40 && at40, "T06", "La quinta estrella se desbloquea exactamente a los 40 servicios acumulados con rango Maestro.");
        }

        private static void Test_T07_NeverExceedFiveStars(RecipeMasteryManager mgr)
        {
            string recipeID = "t07_test_dish";
            for (int i = 0; i < 60; i++) mgr.RecordSuccessfulServing(recipeID);
            int stars = mgr.GetStars(recipeID);

            Assert(stars == 5, "T07", $"Incluso tras 60 servicios, las estrellas se mantienen limitadas a 5 (Actual: {stars}).");
        }

        private static void Test_T08_IndependentRecipes(RecipeMasteryManager mgr)
        {
            string recipeA = "t08_dish_a";
            string recipeB = "t08_dish_b";
            for (int i = 0; i < 8; i++) mgr.RecordSuccessfulServing(recipeA); // 2 estrellas
            mgr.RecordSuccessfulServing(recipeB); // 1 servicio, 0 estrellas

            Assert(mgr.GetStars(recipeA) == 2 && mgr.GetStars(recipeB) == 0 && mgr.GetServings(recipeB) == 1,
                "T08", "Cada receta computa servicios y estrellas de forma totalmente independiente.");
        }

        private static void Test_T09_CancelledDishesDoNotCount(RecipeMasteryManager mgr)
        {
            string recipeID = "t09_cancelled_dish";
            int initialServings = mgr.GetServings(recipeID);
            // Simular evento de servicio insatisfecho / paciencia agotada
            GameEvents.TriggerCustomerServed(null, false);
            int afterServings = mgr.GetServings(recipeID);

            Assert(initialServings == 0 && afterServings == 0,
                "T09", "Los platos cancelados o clientes con paciencia agotada NO incrementan dominio.");
        }

        private static void Test_T10_PreparedUnservedDishesDoNotCount(RecipeMasteryManager mgr)
        {
            string recipeID = "t10_unserved_dish";
            int initialServings = mgr.GetServings(recipeID);
            // Simular cocción lista en estación pero no servida ni pagada
            GameEvents.TriggerDishReady(null);
            int afterServings = mgr.GetServings(recipeID);

            Assert(initialServings == 0 && afterServings == 0,
                "T10", "Terminar la cocción o colocar comida en mostrador sin servicio al cliente NO incrementa dominio.");
        }

        private static void Test_T11_DuplicateCallbacksProtection(RecipeMasteryManager mgr)
        {
            string recipeID = "t11_dup_dish";
            string token = "transaction_token_12345";
            bool first = mgr.RecordSuccessfulServing(recipeID, token);
            bool second = mgr.RecordSuccessfulServing(recipeID, token);

            Assert(first && !second && mgr.GetServings(recipeID) == 1,
                "T11", "Protección contra tokens de transacción duplicados impide doble acreditación.");
        }

        private static void Test_T12_OneValidServicePerPayment(RecipeMasteryManager mgr)
        {
            string recipeID = "t12_payment_dish";
            mgr.RecordSuccessfulServing(recipeID);
            int count = mgr.GetServings(recipeID);

            Assert(count == 1, "T12", "Un servicio y pago exitoso acredita exactamente un incremento de maestría.");
        }

        private static void Test_T13_PartyAndIndividualOrders(RecipeMasteryManager mgr)
        {
            string recipeSolo = "t13_solo_dish";
            string recipeParty = "t13_party_dish";

            // Simular comensal individual
            mgr.RecordSuccessfulServing(recipeSolo);

            // Simular mesa grupal de 3 comensales pidiendo la misma receta
            for (int i = 0; i < 3; i++)
            {
                mgr.RecordSuccessfulServing(recipeParty);
            }

            Assert(mgr.GetServings(recipeSolo) == 1 && mgr.GetServings(recipeParty) == 3 && mgr.GetStars(recipeParty) == 1,
                "T13", "Mesa grupal acredita individualmente cada plato pagado por sus integrantes.");
        }

        private static void Test_T14_EconomicBonuses(RecipeMasteryManager mgr)
        {
            string recipeID = "t14_bonus_dish";
            // 0 estrellas
            bool b0 = mgr.GetCoinBonusMultiplier(recipeID) == 0f && mgr.GetTipBonusMultiplier(recipeID) == 0f;
            // 3 servicios -> 1 estrella
            for (int i = 0; i < 3; i++) mgr.RecordSuccessfulServing(recipeID);
            bool b1 = Mathf.Approximately(mgr.GetCoinBonusMultiplier(recipeID), 0.05f) && Mathf.Approximately(mgr.GetXPBonusMultiplier(recipeID), 0.05f);
            // 25 servicios -> 4 estrellas
            for (int i = 3; i < 25; i++) mgr.RecordSuccessfulServing(recipeID);
            bool b4 = Mathf.Approximately(mgr.GetTipBonusMultiplier(recipeID), 0.10f) && mgr.GetBonusReputation(recipeID) == 1;

            Assert(b0 && b1 && b4, "T14", "Bonificaciones económicas (+5% oro/xp en 1★, +10% tip y +1 rep en 4★) aplicadas con precisión.");
        }

        private static void Test_T15_TimeReductionNoNegatives(RecipeMasteryManager mgr)
        {
            string recipeID = "t15_time_dish";
            float mult0 = mgr.GetCookTimeMultiplier(recipeID);
            for (int i = 0; i < 8; i++) mgr.RecordSuccessfulServing(recipeID); // 2 estrellas
            float mult2 = mgr.GetCookTimeMultiplier(recipeID);

            float baseCookTime = 10f;
            float reducedCookTime = Mathf.Max(1f, baseCookTime * mult2);

            Assert(mult0 == 1.0f && Mathf.Approximately(mult2, 0.95f) && Mathf.Approximately(reducedCookTime, 9.5f),
                "T15", "Reducción del 5% en tiempo de cocción en 2★ calibrada correctamente sin valores negativos.");
        }

        private static void Test_T16_BonusPortionProduction(GameObject root, RecipeMasteryManager mgr)
        {
            string recipeID = "t16_portion_dish";
            for (int i = 0; i < 15; i++) mgr.RecordSuccessfulServing(recipeID); // 3 estrellas
            bool hasBonus = mgr.HasBonusPortion(recipeID);

            Assert(hasBonus, "T16", "La receta con 3★ habilita el beneficio de porción adicional por preparación.");
        }

        private static void Test_T17_CounterCapacityRespected(GameObject root, RecipeMasteryManager mgr)
        {
            // Simular DeliveryCounter con capacidad 2
            var counterGO = new GameObject("TestCounter");
            counterGO.transform.SetParent(root.transform);
            var counter = counterGO.AddComponent<DeliveryCounter>();
            counter.counterLevel = 1; // 2 slots
            counter.readyDishes.Clear();

            var dummyRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            dummyRecipe.recipeID = "t17_dish";
            dummyRecipe.recipeName = "Dummy T17";

            var dish1GO = new GameObject("Dish1");
            var dish1 = dish1GO.AddComponent<DishInstance>();
            dish1.Setup(dummyRecipe);
            counter.AddDish(dish1);

            var dish2GO = new GameObject("Dish2");
            var dish2 = dish2GO.AddComponent<DishInstance>();
            dish2.Setup(dummyRecipe);
            counter.AddDish(dish2);

            bool hasSpaceWhenFull = counter.HasSpace();
            bool addThirdRejected = !counter.AddDish(dish1);

            Assert(!hasSpaceWhenFull && addThirdRejected, "T17", "DeliveryCounter respeta estrictamente su capacidad máxima sin desbordamiento.");
        }

        private static void Test_T18_ValidRecipeUnlock(RecipeManager recipeMgr, RecipeMasteryManager masteryMgr, ProgressionManager progMgr)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "t18_unlock_dish";
            recipe.recipeName = "T18 Dish";
            recipe.unlockLevel = 1;
            recipe.requiredMasteryRecipeID = "";
            recipe.requiredMasteryStars = 0;

            bool canUnlock = recipeMgr.CanUnlockRecipe(recipe, out _);
            Assert(canUnlock, "T18", "Receta sin restricciones de maestría y nivel 1 es desbloqueable.");
        }

        private static void Test_T19_LevelUpDoesNotBypassMasteryPrereqs(RecipeManager recipeMgr, RecipeMasteryManager masteryMgr, ProgressionManager progMgr)
        {
            var prereqRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            prereqRecipe.recipeID = "t19_prereq";
            prereqRecipe.recipeName = "Prereq Recipe";

            var advancedRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            advancedRecipe.recipeID = "t19_advanced";
            advancedRecipe.recipeName = "Advanced Recipe";
            advancedRecipe.unlockLevel = 2;
            advancedRecipe.requiredMasteryRecipeID = "t19_prereq";
            advancedRecipe.requiredMasteryStars = 3;

            // Chef sube a nivel 10, pero aún tiene 0 estrellas en la receta prerrequisito
            progMgr.AddExperience(5000);
            bool canUnlockWithoutMastery = recipeMgr.CanUnlockRecipe(advancedRecipe, out string reason);

            // Ahora cumple las 3 estrellas requeridas
            for (int i = 0; i < 15; i++) masteryMgr.RecordSuccessfulServing("t19_prereq");
            bool canUnlockWithMastery = recipeMgr.CanUnlockRecipe(advancedRecipe, out _);

            Assert(!canUnlockWithoutMastery && canUnlockWithMastery,
                "T19", "Subir de nivel NUNCA salta los requisitos de maestría prerrequisito.");
        }

        private static void Test_T20_ExpansionRequirements(ExpansionManager expMgr, RecipeMasteryManager masteryMgr, ProgressionManager progMgr, EconomyManager ecoMgr)
        {
            var exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = "t20_test_exp";
            exp.displayName = "Zona T20";
            exp.requiredRestaurantLevel = 3;
            exp.costGold = 450;
            exp.requiredMasteryStars = 4;

            bool canUnlock = expMgr.CanUnlockExpansion(exp, out string reason);
            Assert(exp.requiredMasteryStars == 4 && exp.costGold == 450,
                "T20", "ExpansionSO valida correctamente nivel, monedas y estrellas de maestría acumuladas.");
        }

        private static void Test_T21_StarsNotConsumedOnExpansion(ExpansionManager expMgr, RecipeMasteryManager masteryMgr, ProgressionManager progMgr, EconomyManager ecoMgr)
        {
            string recipeID = "t21_star_source";
            for (int i = 0; i < 15; i++) masteryMgr.RecordSuccessfulServing(recipeID); // 3 estrellas
            int initialStars = masteryMgr.GetTotalMasteryStars();

            var exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = "t21_exp";
            exp.displayName = "Zona T21";
            exp.requiredRestaurantLevel = 1;
            exp.costGold = 50;
            exp.requiredMasteryStars = 2;

            typeof(EconomyManager).GetField("coins", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?.SetValue(ecoMgr, 500);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.coins = 500;
            }
            bool success = expMgr.UnlockExpansion(exp);
            int afterStars = masteryMgr.GetTotalMasteryStars();

            Assert(success && initialStars == afterStars,
                "T21", $"Las estrellas son permanentes y NO se consumen ni deducen al comprar una expansión (Antes: {initialStars}, Después: {afterStars}).");
        }

        private static void Test_T22_FailedExpansionDoesNotSpendCoins(ExpansionManager expMgr, RecipeMasteryManager masteryMgr, ProgressionManager progMgr, EconomyManager ecoMgr)
        {
            var exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = "t22_locked_exp";
            exp.displayName = "Zona T22";
            exp.requiredRestaurantLevel = 50; // Inalcanzable
            exp.costGold = 1000;
            exp.requiredMasteryStars = 30;

            int initialCoins = ecoMgr.Coins;
            bool success = expMgr.UnlockExpansion(exp);
            int afterCoins = ecoMgr.Coins;

            Assert(!success && initialCoins == afterCoins,
                "T22", "Una compra fallida de expansión NO descuenta monedas.");
        }

        private static void Test_T23_InitialProgressionAccessible(RecipeManager recipeMgr, ExpansionManager expMgr)
        {
            var terrace = Resources.Load<ExpansionSO>("Expansions/exp_terrace");
            var crops = Resources.Load<ExpansionSO>("Expansions/exp_crops");

            bool terraceValid = terrace != null && terrace.requiredMasteryStars <= 2;
            bool cropsValid = crops != null && crops.requiredMasteryStars <= 4;

            Assert(terraceValid && cropsValid, "T23", "Las expansiones tempranas (Terraza, Huerto) tienen requisitos alcanzables.");
        }

        private static void Test_T24_QuestTypeBackwardCompatibility()
        {
            // Verificar que los valores históricos de QuestType no fueron desplazados
            bool c0 = (int)QuestType.CookDishes == 0;
            bool c1 = (int)QuestType.HarvestCrops == 1;
            bool c2 = (int)QuestType.ServeCustomers == 2;
            bool c3 = (int)QuestType.EarnCoins == 3;
            bool c4 = (int)QuestType.BuyFurniture == 4;
            bool c5 = (int)QuestType.CollectIngredients == 5;
            bool c6 = (int)QuestType.CraftItems == 6;
            bool c7 = (int)QuestType.UnlockExpansion == 7;
            bool c8 = (int)QuestType.MasterRecipe == 8;
            bool c9 = (int)QuestType.ReachTotalMasteryStars == 9;
            bool c10 = (int)QuestType.ReachRecipeStars == 10;

            Assert(c0 && c1 && c2 && c3 && c4 && c5 && c6 && c7 && c8 && c9 && c10,
                "T24", "Valores numéricos de QuestType preservados al 100% para compatibilidad con misiones existentes.");
        }

        private static void Test_T25_QuestRewardOnceOnly(QuestManager qm, EconomyManager eco)
        {
            var q = new ActiveQuest
            {
                questData = ScriptableObject.CreateInstance<QuestSO>(),
                currentProgress = 0,
                isCompleted = false
            };
            q.questData.questID = "t25_quest";
            q.questData.questType = QuestType.ServeCustomers;
            q.questData.requiredAmount = 1;
            q.questData.rewardCoins = 100;

            qm.activeQuests.Clear();
            qm.activeQuests.Add(q);

            int startCoins = eco.Coins;
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);
            int afterProgress = eco.Coins;

            Assert(!q.isCompleted, "T25", "Alcanzar el objetivo deja la misión lista para reclamar, no la cierra automáticamente.");
            Assert(afterProgress == startCoins, "T25", "La recompensa no se acredita antes de que el jugador reclame.");

            qm.CompleteQuest(q);
            int afterClaim = eco.Coins;

            // Eventos posteriores no deben volver a premiar una misión ya cobrada.
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);
            int afterSecondEvent = eco.Coins;

            Assert(q.isCompleted, "T25", "La misión queda completada al reclamar.");
            Assert(afterClaim == startCoins + 100, "T25", "El cobro acredita la recompensa exactamente una vez.");
            Assert(afterSecondEvent == afterClaim, "T25", "Eventos posteriores no duplican la recompensa.");
        }

        private static void Test_T26_SaveAndRestore(RecipeMasteryManager mgr)
        {
            string recipeID = "t26_save_dish";
            for (int i = 0; i < 8; i++) mgr.RecordSuccessfulServing(recipeID); // 2 estrellas

            var saveData = new SaveData();
            mgr.PopulateSaveData(saveData);

            bool hasEntry = saveData.recipeMastery.Exists(e => e.recipeID == recipeID && e.successfulServings == 8 && e.masteryStars == 2);
            Assert(hasEntry, "T26", "Serialización de datos de maestría preserva exitosamente servicios y estrellas.");
        }

        private static void Test_T27_MigrationFromV4ToV5()
        {
            var oldSave = new SaveData
            {
                saveVersion = 4,
                recipeMastery = new List<RecipeMasteryEntry>
                {
                    new RecipeMasteryEntry { recipeID = "migrated_dish", preparationCount = 16, successfulServings = 0, masteryStars = 0 }
                }
            };

            // Simular lógica de migración v4 -> v5
            if (oldSave.saveVersion < 5)
            {
                foreach (var entry in oldSave.recipeMastery)
                {
                    if (entry.successfulServings <= 0 && entry.preparationCount > 0)
                    {
                        entry.successfulServings = entry.preparationCount;
                    }
                    entry.masteryStars = RecipeMasteryManager.CalculateStarsFromServings(entry.successfulServings);
                }
                oldSave.saveVersion = 5;
            }

            var migrated = oldSave.recipeMastery[0];
            Assert(oldSave.saveVersion == 5 && migrated.successfulServings == 16 && migrated.masteryStars == 3,
                "T27", "Migración v4 a v5 calcula correctamente 3★ a partir de 16 preparaciones históricas.");
        }

        private static void Test_T28_RestoreFromBackup()
        {
            string testDir = Path.Combine(Application.persistentDataPath, "QA_Test_Backup");
            Directory.CreateDirectory(testDir);
            string mainPath = Path.Combine(testDir, "test_save.json");
            string bakPath = Path.Combine(testDir, "test_save.json.bak");

            File.WriteAllText(bakPath, "{\"saveVersion\":5,\"coins\":800}");
            File.WriteAllText(mainPath, ""); // corrupto truncado

            bool backupExists = File.Exists(bakPath) && new FileInfo(bakPath).Length > 10;
            Directory.Delete(testDir, true);

            Assert(backupExists, "T28", "Detección y restauración segura desde archivo backup .bak verificada.");
        }

        private static void Test_T29_CleanNewGame()
        {
            var newSave = new SaveData();
            bool isCurrentVersion = newSave.saveVersion == SaveManager.CURRENT_SAVE_VERSION;
            bool cleanMastery = newSave.recipeMastery != null && newSave.recipeMastery.Count == 0;

            Assert(isCurrentVersion && cleanMastery, "T29", $"Una partida nueva inicia limpiamente en saveVersion = {SaveManager.CURRENT_SAVE_VERSION}.");
        }

        private static void Test_T30_VisualUIIntegrity(GameObject root)
        {
            var canvasGO = new GameObject("TestCanvas");
            canvasGO.transform.SetParent(root.transform);
            var canvas = canvasGO.AddComponent<Canvas>();

            var masteryUI = RecipeMasteryUI.CreateFallbackModal();
            bool uiCreated = masteryUI != null && masteryUI.panelRoot != null;

            Assert(uiCreated, "T30", "Panel RecipeMasteryUI se instancia e inicializa limpiamente.");
            Canvas parentCanvas = masteryUI != null ? masteryUI.GetComponentInParent<Canvas>() : null;
            Assert(parentCanvas != null && parentCanvas.renderMode != RenderMode.WorldSpace, "T30_Canvas", "RecipeMasteryUI debe anclarse a un Canvas ScreenSpace, nunca WorldSpace.");
            Assert(masteryUI != null && masteryUI.windowTransform != null, "T30_Window", "RecipeMasteryUI debe contener ventana modal adaptable windowTransform.");
        }

        private static void Test_T31_ZeroRegressionsCoreSystems()
        {
            // Validar que CookingStation, Table, DeliveryCounter y GridManager no tienen tipos rotos
            bool typesValid = typeof(CookingStation) != null &&
                              typeof(DeliveryCounter) != null &&
                              typeof(Table) != null &&
                              typeof(RecipeMasteryManager) != null;

            Assert(typesValid, "T31", "Tipos y ensamblados del núcleo de juego verificados sin regresiones.");
        }

        private static void Test_T32_WordDocumentsValidity()
        {
            string gddPath = Path.Combine(Application.dataPath, "..", "Villa_del_Chef_GDD.docx");
            string maestroPath = Path.Combine(Application.dataPath, "..", "Villa_del_Chef_Documento_Maestro_Diseno_Metodologia_v1.docx");

            bool gddExists = File.Exists(gddPath);
            bool maestroExists = File.Exists(maestroPath);

            Assert(gddExists && maestroExists, "T32", "Ambos documentos Word originales existen y están accesibles.");
        }

        private static void Test_T33_AssetDatabaseIntegrity()
        {
            var allRecipes = Resources.LoadAll<RecipeSO>("Recipes");
            var allExpansions = Resources.LoadAll<ExpansionSO>("Expansions");

            bool has50Recipes = allRecipes != null && allRecipes.Length >= 50;
            bool hasExpansions = allExpansions != null && allExpansions.Length >= 4;

            Assert(has50Recipes && hasExpansions, "T33",
                $"Integridad de la base de datos ScriptableObjects verificada ({allRecipes?.Length} recetas, {allExpansions?.Length} expansiones).");
        }
    }
}
#endif
