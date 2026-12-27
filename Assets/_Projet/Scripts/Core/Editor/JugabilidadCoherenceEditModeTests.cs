#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Restaurant;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Regresiones de coherencia: partida nueva y tutorial de servicio real.
    /// No abre escenas, no crea SaveManager y no modifica el guardado del jugador.
    /// </summary>
    public class JugabilidadCoherenceEditModeTests
    {
        [Test]
        public void Tutorial_OnlyDishRecipesCountForFirstCook()
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            var ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            try
            {
                Assert.IsFalse(TutorialManager.ProducesDish(null));
                Assert.IsTrue(TutorialManager.ProducesDish(recipe));
                recipe.outputIngredient = ingredient;
                Assert.IsFalse(TutorialManager.ProducesDish(recipe));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(ingredient);
            }
        }

        [Test]
        public void Tutorial_ServiceRequiresMatchingFreeDishAndWaitingDiner()
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            var other = ScriptableObject.CreateInstance<RecipeSO>();
            var tableObject = new GameObject("Table_Test");
            var counterObject = new GameObject("Counter_Test");
            var customerObject = new GameObject("Customer_Test");
            var dishObject = new GameObject("Dish_Test");
            try
            {
                recipe.recipeID = "order";
                other.recipeID = "other";
                var table = tableObject.AddComponent<Table>();
                var counter = counterObject.AddComponent<DeliveryCounter>();
                var customer = customerObject.AddComponent<CustomerController>();
                customer.assignedTable = table;
                customer.currentState = CustomerState.WaitingForFood;
                customer.orderedDish = recipe;
                var order = new Table.DinerOrderInfo { customer = customer, recipe = recipe };
                table.pendingDinerOrders.Add(order);
                var dish = dishObject.AddComponent<DishInstance>();
                dish.recipeData = other;
                counter.readyDishes.Add(dish);
                Assert.IsFalse(KitchenActor.TryFindReadyOrder(table, counter, out _, out _));
                dish.recipeData = recipe;
                Assert.IsTrue(KitchenActor.TryFindReadyOrder(table, counter, out var match, out var ready));
                Assert.AreSame(order, match);
                Assert.AreSame(dish, ready);
                Assert.IsFalse(order.isDeliveryReserved);
                dish.isReserved = true;
                Assert.IsFalse(KitchenActor.TryFindReadyOrder(table, counter, out _, out _));
            }
            finally
            {
                Object.DestroyImmediate(customerObject);
                Object.DestroyImmediate(tableObject);
                Object.DestroyImmediate(counterObject);
                Object.DestroyImmediate(dishObject);
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(other);
            }
        }

        private static readonly string[] TutorialKeys =
        {
            "VillaDelChef_TutorialCompleted",
            "VillaDelChef_Tip_Experiment",
            "VillaDelChef_Tip_Discovery",
            "VillaDelChef_Tip_Mastery",
            "VillaDelChef_Tip_Level",
            "VillaDelChef_Tip_ChefMatias"
        };

        [Test]
        public void NewGame_ClearsAllLegacyTutorialPreferences()
        {
            var original = new Dictionary<string, int>();
            var existed = new Dictionary<string, bool>();
            foreach (string key in TutorialKeys)
            {
                existed[key] = PlayerPrefs.HasKey(key);
                original[key] = PlayerPrefs.GetInt(key, 0);
            }
            try
            {
                foreach (string key in TutorialKeys) PlayerPrefs.SetInt(key, 1);
                SaveManager.ClearNewGameTutorialPreferences();
                foreach (string key in TutorialKeys)
                    Assert.IsFalse(PlayerPrefs.HasKey(key), "No se reinició la ayuda: " + key);
            }
            finally
            {
                foreach (string key in TutorialKeys)
                {
                    if (existed[key]) PlayerPrefs.SetInt(key, original[key]);
                    else PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
            }
        }

        [TestCase(TutorialStep.CobrarCuenta, true, true, true)]
        [TestCase(TutorialStep.ServeCustomer, true, true, true)]
        [TestCase(TutorialStep.CobrarCuenta, true, false, false)]
        [TestCase(TutorialStep.CobrarCuenta, false, true, false)]
        [TestCase(TutorialStep.Bienvenida, true, true, false)]
        [TestCase(TutorialStep.Moverse, true, true, false)]
        [TestCase(TutorialStep.ComprarIngredientes, true, true, false)]
        [TestCase(TutorialStep.ExplainQuestsAndFinish, true, true, false)]
        [TestCase(TutorialStep.Completed, true, true, false)]
        public void Tutorial_OnlyAdvancesOnSuccessfulPaidService(
            TutorialStep step, bool active, bool satisfied, bool expected)
        {
            Assert.AreEqual(expected,
                TutorialManager.ShouldAdvanceAfterPaidService(step, active, satisfied));
        }

        [Test]
        public void G07_CampaignContract_PersistsAndRestoresObjectiveProgress()
        {
            var contract = ScriptableObject.CreateInstance<VillaDelChef.Narrative.CampaignContract>();
            contract.InitializeDefaultContract();
            Assert.AreEqual(12, contract.chapters.Count);

            // Simular avance
            contract.chapters[0].objectives[0].Current = 1;
            contract.chapters[0].objectives[1].Current = 35;
            contract.SetCurrentState(VillaDelChef.Narrative.CampaignContract.CampaignState.InProgress);

            // Serializar en SaveData
            var saveData = new SaveData();
            saveData.campaignState = contract.currentState.ToString();
            saveData.campaignObjectives.Clear();
            foreach (var ch in contract.chapters)
            {
                foreach (var obj in ch.objectives)
                {
                    saveData.campaignObjectives.Add(new ChapterObjectiveProgressSave
                    {
                        chapterID = ch.chapterID,
                        objectiveID = obj.objectiveID,
                        current = obj.current,
                        isCompleted = obj.IsCompleted
                    });
                }
            }

            // Crear nuevo contrato y restaurar
            var restoredContract = ScriptableObject.CreateInstance<VillaDelChef.Narrative.CampaignContract>();
            restoredContract.InitializeDefaultContract();

            foreach (var savedObj in saveData.campaignObjectives)
            {
                var ch = restoredContract.chapters.Find(c => c.chapterID == savedObj.chapterID);
                var obj = ch?.objectives.Find(o => o.objectiveID == savedObj.objectiveID);
                if (obj != null) obj.current = savedObj.current;
            }

            Assert.AreEqual(1, restoredContract.chapters[0].objectives[0].current);
            Assert.AreEqual(35, restoredContract.chapters[0].objectives[1].current);
            Assert.IsTrue(restoredContract.chapters[0].objectives[0].IsCompleted);
            Assert.IsFalse(restoredContract.chapters[0].objectives[1].IsCompleted);

            Object.DestroyImmediate(contract);
            Object.DestroyImmediate(restoredContract);
        }

        [Test]
        public void G07_CampaignContract_ResetProgressClearsAllObjectives()
        {
            var contract = ScriptableObject.CreateInstance<VillaDelChef.Narrative.CampaignContract>();
            contract.InitializeDefaultContract();
            contract.chapters[0].objectives[0].Current = 1;
            contract.chapters[1].objectives[0].Current = 1;
            contract.SetCurrentState(VillaDelChef.Narrative.CampaignContract.CampaignState.InProgress);

            contract.ResetProgress();

            Assert.AreEqual(VillaDelChef.Narrative.CampaignContract.CampaignState.NotStarted, contract.currentState);
            foreach (var ch in contract.chapters)
            {
                foreach (var obj in ch.objectives)
                {
                    Assert.AreEqual(0, obj.current, $"Objetivo {obj.objectiveID} no se reinició.");
                }
            }

            Object.DestroyImmediate(contract);
        }

        [Test]
        public void G11_ChapterClassification_DifferentiatesStoryFromSystem()
        {
            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH01"));
            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH06"));
            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH12"));
            Assert.IsFalse(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH13"));
            Assert.IsFalse(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH24"));

            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH13"));
            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH20"));
            Assert.IsTrue(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH24"));
            Assert.IsFalse(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH01"));
            Assert.IsFalse(VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH12"));
        }
    }
}
#endif
