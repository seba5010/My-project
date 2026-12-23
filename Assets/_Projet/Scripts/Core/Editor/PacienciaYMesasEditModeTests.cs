#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class PacienciaYMesasEditModeTests
    {
        readonly List<ScriptableObject> assets = new();
        readonly List<IngredientSO> ingredients = new();

        T Create<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            assets.Add(asset);
            return asset;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var asset in assets) Object.DestroyImmediate(asset);
            assets.Clear();
            ingredients.Clear();
        }

        IngredientSO Ingredient(string id, PreservationState state = PreservationState.Ambiente)
        {
            var item = Create<IngredientSO>();
            item.ingredientID = id;
            item.preservationState = state;
            ingredients.Add(item);
            return item;
        }

        RecipeSO Dish(IngredientSO item, int amount = 1)
        {
            var recipe = Create<RecipeSO>();
            recipe.cookTimeSeconds = 10f;
            recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = item, amount = amount });
            return recipe;
        }

        [TestCase("washed", false, 10f)]
        [TestCase("washed", true, 18f)]
        [TestCase("raw", false, 13f)]
        [TestCase("raw", true, 21f)]
        [TestCase("frozen", false, 21f)]
        [TestCase("frozen", true, 21f)]
        public void ColdStorage_OnlyMissingSteps(string id, bool frozen, float expected)
        {
            var raw = Ingredient("raw");
            raw.washedVariant = Ingredient("washed", PreservationState.Lavado);
            Ingredient("frozen", PreservationState.Congelado).previousStage = raw;
            var entry = new ColdStorageItemEntry { itemID = id, amount = 1, isFrozen = frozen };
            var dish = Dish(raw.washedVariant);
            Assert.AreEqual(expected, RecipePreparationTime.ComputeSeconds(dish, null, null,
                ingredients, null, new[] { entry }));
            Assert.AreEqual(1, entry.amount);
        }

        [Test]
        public void CombinedInventoryAndFridge_CoverDemandBeforeFreezer()
        {
            var washed = Ingredient("washed", PreservationState.Lavado);
            var dish = Dish(washed, 2);
            var stock = new Dictionary<string, int> { ["washed"] = 1 };
            var cold = new[]
            {
                new ColdStorageItemEntry { itemID = "washed", amount = 1, isFrozen = true },
                new ColdStorageItemEntry { itemID = "washed", amount = 1, isFrozen = false }
            };
            Assert.AreEqual(10f, RecipePreparationTime.ComputeSeconds(dish, null, null, ingredients, stock, cold));
            dish.requiredIngredients[0].amount = 3;
            Assert.AreEqual(18f, RecipePreparationTime.ComputeSeconds(dish, null, null, ingredients, stock, cold));
        }

        [Test]
        public void Inventory_PartialPreparedStock_ThawsAndWashesOnlyMissingBatch()
        {
            var raw = Ingredient("raw");
            raw.washedVariant = Ingredient("washed", PreservationState.Lavado);
            Ingredient("frozen", PreservationState.Congelado).thawedVariant = raw;
            var chopped = Ingredient("chopped");
            var craft = Create<CraftingRecipeSO>();
            craft.resultIngredient = chopped;
            craft.craftTimeSeconds = 4f;
            craft.requiredIngredients.Add(new IngredientRequirement { ingredient = raw.washedVariant });
            var stock = new Dictionary<string, int> { ["chopped"] = 1, ["frozen"] = 1 };
            var dish = Dish(chopped, 2);
            float Estimate() => RecipePreparationTime.ComputeSeconds(dish, null, new[] { craft }, ingredients, stock, null);
            Assert.AreEqual(25f, Estimate());
            Assert.AreEqual(1, stock["frozen"]);
            stock["raw"] = 1;
            Assert.AreEqual(17f, Estimate());
            stock["chopped"] = 2;
            Assert.AreEqual(10f, Estimate());
        }

        [Test]
        public void ExplicitSinkRecipe_ReplacesGenericWash_ThawedWashedNeedsNoWash()
        {
            var raw = Ingredient("raw");
            var washed = raw.washedVariant = Ingredient("washed", PreservationState.Lavado);
            Ingredient("frozen", PreservationState.Congelado).thawedVariant = washed;
            var sink = Create<CraftingRecipeSO>();
            sink.resultIngredient = washed;
            sink.requiredStation = CraftingStationType.FregaderoLavado;
            sink.craftTimeSeconds = 2f;
            sink.requiredIngredients.Add(new IngredientRequirement { ingredient = raw });
            var dish = Dish(washed);
            float Estimate(string id) => RecipePreparationTime.ComputeSeconds(dish, null, new[] { sink },
                ingredients, new Dictionary<string, int> { [id] = 1 }, null);
            Assert.AreEqual(12f, Estimate("raw"));
            Assert.AreEqual(18f, Estimate("frozen"));
        }

        [Test]
        public void ReadyAndFrozenStockAcrossTwoRequirements_CountsThawOnce()
        {
            var meat = Ingredient("ing_vacuno");
            Ingredient("frozen", PreservationState.Congelado).thawedVariant = meat;
            var dish = Dish(meat);
            dish.requiredIngredients.Add(new IngredientRequirement { ingredient = meat });
            var stock = new Dictionary<string, int> { ["meat"] = 1, ["frozen"] = 1 };
            Assert.AreEqual(18f, RecipePreparationTime.ComputeSeconds(dish, null, null, ingredients, stock, null));
            stock["meat"] = 2;
            Assert.AreEqual(10f, RecipePreparationTime.ComputeSeconds(dish, null, null, ingredients, stock, null));
        }

        [TestCase("quest_lucas_01", "table_bistro_small", 1)]
        [TestCase("quest_amelia_01", "table_round", 1)]
        [TestCase("quest_lucas_01", "table_bistro_small", 2)]
        [TestCase("quest_amelia_01", "table_round", 2)]
        public void Accept_CountsPlacedOnce_AndMovingDoesNotDuplicate(string id, string target, int required)
        {
            using var scope = new EditModeStaticScope(typeof(SaveManager), typeof(QuestManager),
                typeof(TutorialManager), typeof(ProgressionManager), typeof(GridManager));
            scope.IsolateEvents(typeof(QuestManager));
            var host = new GameObject("Test_PacienciaMesas");
            try
            {
                var memory = host.AddComponent<KitchenTestSaveManager>();
                EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, memory);
                memory.CurrentSave.NormalizeCollections();
                var tutorial = host.AddComponent<TutorialManager>();
                tutorial.isTutorialActive = false;
                EditModeStaticScope.InstanceField(typeof(TutorialManager)).SetValue(null, tutorial);
                var manager = host.AddComponent<QuestManager>();
                EditModeStaticScope.InstanceField(typeof(QuestManager)).SetValue(null, manager);
                var quest = Create<QuestSO>();
                quest.questID = id;
                quest.merchantID = id.Split('_')[1];
                quest.questType = QuestType.BuyFurniture;
                quest.isPartOfArc = true;
                quest.targetID = target;
                quest.requiredAmount = required;
                manager.allQuests.Add(quest);
                GameObject Place(string furnitureID)
                {
                    var go = new GameObject(furnitureID);
                    go.transform.SetParent(host.transform);
                    var furniture = Create<FurnitureSO>();
                    furniture.furnitureID = furnitureID;
                    go.AddComponent<GridObject>().furnitureData = furniture;
                    return go;
                }
                Place("table_wood");
                Place(target);
                var second = Place(target);
                second.SetActive(false);
                int ready = 0;
                GameEvents.OnQuestReadyToClaim += q => { if (q == quest) ready++; };
                Assert.IsTrue(manager.AcceptArcQuest(quest));
                var active = manager.activeQuests.Find(q => q.questData == quest);
                Assert.AreEqual(1, active.currentProgress);
                Assert.AreEqual(required == 1 ? 1 : 0, ready);
                var progress = typeof(QuestManager).GetMethod("HandleQuestProgress",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                var lastProgressFrameField = typeof(QuestManager).GetField("lastProgressFrame",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                void NotifyPlacement() => progress.Invoke(manager, new object[] { QuestType.BuyFurniture, target, 1 });
                NotifyPlacement();
                Assert.AreEqual(1, active.currentProgress);
                Assert.AreEqual(required == 1 ? 1 : 0, ready);
                second.SetActive(true);
                // En EditMode Time.frameCount no avanza entre llamadas; simular el frame siguiente al colocar el segundo mueble.
                lastProgressFrameField?.SetValue(manager, -1);
                NotifyPlacement();
                NotifyPlacement();
                Assert.AreEqual(required, active.currentProgress);
                Assert.AreEqual(1, ready);
                Assert.AreEqual(QuestState.ListaParaCobrar, manager.GetQuestState(id));
                typeof(QuestManager).GetMethod("SyncOneTimeQuestProgress",
                    BindingFlags.Instance | BindingFlags.NonPublic).Invoke(manager, null);
                Assert.AreEqual(required, active.currentProgress);
                Assert.AreEqual(1, ready);
                Assert.AreEqual(required, memory.CurrentSave.quests.Find(q => q.questID == id).currentProgress);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
#endif
