#if UNITY_EDITOR
using UnityEditor;
#endif
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Tests.Editor
{
    [TestFixture]
    public class GameplayIntegrationEditModeTests
    {
        private GameObject testRoot;

#if UNITY_EDITOR
        [MenuItem("Tools/Villa del Chef/Run Gameplay Integration Tests", priority = 25)]
        public static void RunFromMenu()
        {
            var suite = new GameplayIntegrationEditModeTests();
            try
            {
                suite.SetUp();
                suite.BuildMode_HidesPhoneTab_AndRestoresItOnExit();
                suite.TearDown();

                suite.SetUp();
                suite.RecipeExperiment_TechniqueAllowed_FiltersByStationType();
                suite.TearDown();

                suite.SetUp();
                suite.ChefMatias_7DayRotation_ChangesCatalogProperly();
                suite.TearDown();

                suite.SetUp();
                suite.RecipeMastery_RankTitles_FollowCanonicalProgression();
                suite.TearDown();

                suite.SetUp();
                suite.ServingTransactionToken_PreventsDoubleMasteryCredit();
                suite.TearDown();

                suite.SetUp();
                suite.ChefMatias_PurchaseRecipe_UnlocksRecipe();
                suite.TearDown();

                Debug.Log("<color=green>[GAMEPLAY_TESTS_PASS] Todos los 6 tests de integración de jugabilidad se ejecutaron con éxito.</color>");
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"[GAMEPLAY_TESTS_FAIL] Error en tests de integración: {ex}");
            }
        }
#endif

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("GameplayIntegrationTestRoot");
        }

        [TearDown]
        public void TearDown()
        {
            var instField = typeof(Economy.EconomyManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (instField != null) instField.SetValue(null, null);
            var recipeField = typeof(RecipeManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (recipeField != null) recipeField.SetValue(null, null);
            if (testRoot != null) Object.DestroyImmediate(testRoot);
        }

        [Test]
        public void BuildMode_HidesPhoneTab_AndRestoresItOnExit()
        {
            // Setup PhoneUIController
            var phoneObj = new GameObject("PhoneTestObj");
            phoneObj.transform.SetParent(testRoot.transform);
            var phone = phoneObj.AddComponent<PhoneUIController>();

            // Access phoneTab private field via reflection
            var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.IsNotNull(phoneTabField, "phoneTab field should exist in PhoneUIController");

            var tabObj = new GameObject("PhoneTab");
            tabObj.transform.SetParent(phoneObj.transform);
            var rt = tabObj.AddComponent<RectTransform>();
            phoneTabField.SetValue(phone, rt);

            // In EditMode without scene playmode lifecycle, invoke OnEnable via reflection
            var onEnableMethod = typeof(PhoneUIController).GetMethod("OnEnable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (onEnableMethod != null) onEnableMethod.Invoke(phone, null);

            tabObj.SetActive(true);
            Assert.IsTrue(tabObj.activeSelf, "Phone tab should initially be active");

            // Trigger BuildMode enter
            GameEvents.TriggerBuildModeToggled(true);
            Assert.IsFalse(tabObj.activeSelf, "Phone tab should be hidden during build mode");

            // Trigger BuildMode exit
            GameEvents.TriggerBuildModeToggled(false);
            Assert.IsTrue(tabObj.activeSelf, "Phone tab should be restored when exiting build mode");

            var onDisableMethod = typeof(PhoneUIController).GetMethod("OnDisable", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (onDisableMethod != null) onDisableMethod.Invoke(phone, null);
        }

        [Test]
        public void RecipeExperiment_TechniqueAllowed_FiltersByStationType()
        {
            var stationObj = new GameObject("StoveStation");
            stationObj.transform.SetParent(testRoot.transform);
            var station = stationObj.AddComponent<Cooking.CookingStation>();
            station.stationType = StationType.Cocina;

            // Cocina allows Cocido and Ninguno, disallows Frito and Horneado
            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Cocido, station, out _));
            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Ninguno, station, out _));
            Assert.IsFalse(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Frito, station, out string reasonFrito));
            Assert.IsNotEmpty(reasonFrito);

            station.stationType = StationType.Horno;
            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Horneado, station, out _));
            Assert.IsTrue(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Asado, station, out _));
            Assert.IsFalse(RecipeExperimentService.IsTechniqueAllowedForStation(CookingMethod.Cocido, station, out _));
        }

        [Test]
        public void ChefMatias_7DayRotation_ChangesCatalogProperly()
        {
            var matiasObj = new GameObject("ChefMatiasObj");
            matiasObj.transform.SetParent(testRoot.transform);
            var matias = matiasObj.AddComponent<ChefMatiasVendorController>();

            // Day 1: Week 0
            matias.RebuildCatalogForWeek(0);
            Assert.IsNotNull(matias.vendorData);
            Assert.Greater(matias.vendorData.catalog.Count, 0);
            string firstItemWeek0 = matias.vendorData.catalog[0].itemID;

            // Day 8: Week 1
            matias.RebuildCatalogForWeek(1);
            Assert.Greater(matias.vendorData.catalog.Count, 0);
            string firstItemWeek1 = matias.vendorData.catalog[0].itemID;

            Assert.AreNotEqual(firstItemWeek0, firstItemWeek1, "Weekly catalog should rotate items between weeks");

            // Dialogue test
            string dialogue = matias.GetCurrentDialogue();
            Assert.IsNotNull(dialogue);
            Assert.IsNotEmpty(dialogue);
        }

        [Test]
        public void RecipeMastery_RankTitles_FollowCanonicalProgression()
        {
            Assert.AreEqual("Sin Dominio", RecipeMasteryManager.GetRankTitle(0));
            Assert.IsTrue(RecipeMasteryManager.GetRankTitle(1).Contains("+5%"));
            Assert.IsTrue(RecipeMasteryManager.GetRankTitle(2).Contains("-5%"));
            Assert.IsTrue(RecipeMasteryManager.GetRankTitle(3).Contains("+1 Porción"));
            Assert.IsTrue(RecipeMasteryManager.GetRankTitle(4).Contains("+10% Propina"));
            Assert.IsTrue(RecipeMasteryManager.GetRankTitle(5).Contains("Maestro Culinario"));
        }

        [Test]
        public void ServingTransactionToken_PreventsDoubleMasteryCredit()
        {
            var masteryObj = new GameObject("RecipeMasteryMgr");
            masteryObj.transform.SetParent(testRoot.transform);
            var mastery = masteryObj.AddComponent<RecipeMasteryManager>();

            string recipeID = "rec_test_cazuela";
            string transactionToken = "session_token_customer_99";

            // Primer servicio con token válido -> Acredita
            bool firstAttempt = mastery.RecordSuccessfulServing(recipeID, transactionToken);
            Assert.IsTrue(firstAttempt, "El primer servicio debe acreditarse exitosamente.");
            Assert.AreEqual(1, mastery.GetServings(recipeID));

            // Segundo servicio con el mismo token -> Rechazado para evitar doble pago/doble maestría
            bool secondAttempt = mastery.RecordSuccessfulServing(recipeID, transactionToken);
            Assert.IsFalse(secondAttempt, "Un intento duplicado con el mismo transactionToken debe ser rechazado.");
            Assert.AreEqual(1, mastery.GetServings(recipeID), "El contador no debe incrementarse en un intento duplicado.");
        }

        [Test]
        public void ChefMatias_PurchaseRecipe_UnlocksRecipe()
        {
            var economyObj = new GameObject("EconomyManagerObj");
            economyObj.transform.SetParent(testRoot.transform);
            var economy = economyObj.AddComponent<Economy.EconomyManager>();
            var instField = typeof(Economy.EconomyManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (instField != null) instField.SetValue(null, economy);
            economy.AddCoins(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital);

            var recipeManagerObj = new GameObject("RecipeManagerObj");
            recipeManagerObj.transform.SetParent(testRoot.transform);
            var recipeMgr = recipeManagerObj.AddComponent<RecipeManager>();
            var recipeInstField = typeof(RecipeManager).GetField("_instance", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            if (recipeInstField != null) recipeInstField.SetValue(null, recipeMgr);

            var matiasObj = new GameObject("ChefMatiasObj");
            matiasObj.transform.SetParent(testRoot.transform);
            var matias = matiasObj.AddComponent<ChefMatiasVendorController>();

            matias.RebuildCatalogForWeek(0);
            var recipeEntry = matias.vendorData.catalog.Find(c => !c.isInventoryItem);
            Assert.IsNotNull(recipeEntry, "Chef Matías debe ofrecer al menos una receta en la semana 0");

            bool purchased = matias.TryPurchaseItem(recipeEntry, 1);
            Assert.IsTrue(purchased, "La compra de la receta debe ser exitosa");
            Assert.IsTrue(recipeMgr.IsRecipeUnlocked(recipeEntry.itemID), "La receta comprada debe quedar desbloqueada en RecipeManager");
        }
    }
}

