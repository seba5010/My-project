using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class HarvestBridgeEditModeTests
    {
        private CropSO crop;
        private RecipeSO recipe;
        private HarvestBridge bridge;

        [SetUp]
        public void Setup()
        {
            bridge = new HarvestBridge();
            crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = "crop_tomate";
            crop.harvestAmount = 3;
            crop.harvestIngredient = ScriptableObject.CreateInstance<IngredientSO>();
            crop.harvestIngredient.ingredientID = "ing_tomate";
            crop.harvestIngredient.ingredientName = "tomate";
            recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_ensalada_chilena";
            recipe.recipeName = "Ensalada Chilena";
            recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = crop.harvestIngredient });
        }

        [TearDown]
        public void Cleanup()
        {
            Object.DestroyImmediate(recipe);
            Object.DestroyImmediate(crop.harvestIngredient);
            Object.DestroyImmediate(crop);
        }

        [Test]
        public void HarvestReportsCropAndQuantityExactlyOnce()
        {
            var go = new GameObject("HarvestTest");
            var previousInventory = InventoryManager.Instance;
            var instance = typeof(InventoryManager).GetProperty(nameof(InventoryManager.Instance));
            int harvests = 0;
            void RecordHarvest(object source, CropSO item, int amount) => harvests++;
            int calls = 0, quantity = 0;
            string target = null;
            void Record(QuestType type, string id, int amount)
            {
                if (type != QuestType.HarvestCrops) return;
                calls++;
                target = id;
                quantity = amount;
            }
            GameEvents.OnQuestProgressMade += Record;
            GameEvents.OnCropHarvested += RecordHarvest;
            try
            {
                var inventory = go.AddComponent<InventoryManager>();
                instance.SetValue(null, inventory);
                var plot = go.AddComponent<CropPlot>();
                plot.plantRenderer = go.AddComponent<SpriteRenderer>();
                plot.plantedCrop = crop;
                plot.currentState = PlotState.ReadyToHarvest;
                plot.Harvest();
                plot.Harvest();
                Assert.AreEqual(3, inventory.GetItemCount(crop.harvestIngredient.ingredientID));
                Assert.AreEqual(1, harvests);
                Assert.AreEqual(1, calls);
                Assert.AreEqual(crop.cropID, target);
                Assert.AreEqual(3, quantity);
            }
            finally
            {
                GameEvents.OnQuestProgressMade -= Record;
                GameEvents.OnCropHarvested -= RecordHarvest;
                instance.SetValue(null, previousInventory);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HintRequiresVisibleUnlockedRecipeWithIngredient()
        {
            string message = null;
            bool Show(bool unlocked) => bridge.TryNotify(crop, 1, new[] { recipe }, id => unlocked,
                text => { message = text; return true; });
            Assert.IsFalse(Show(false));
            recipe.hiddenInV1 = true;
            Assert.IsFalse(Show(true));
            recipe.hiddenInV1 = false;
            recipe.requiredIngredients.Clear();
            Assert.IsFalse(Show(true));
            recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = crop.harvestIngredient });
            Assert.IsTrue(Show(true));
            Assert.AreEqual("Cosechaste tomate: sirve para Ensalada Chilena", message);
        }

        [Test]
        public void OnlySuccessfulHintsCountOncePerCropPerDay()
        {
            bool Show(int day, bool success = true) =>
                bridge.TryNotify(crop, day, new[] { recipe }, id => true, text => success);
            Assert.IsFalse(Show(1, false));
            Assert.IsTrue(Show(1));
            Assert.IsFalse(Show(1));
            Assert.IsTrue(Show(2));
            crop.cropID = "crop_tomate_cherry";
            Assert.IsTrue(Show(2));
        }
    }
}
