#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CHILE_ECONOMY_2026")]
    public class ChileEconomy2026EditModeTests
    {
        [Test]
        public void NewSaveStartsWithChileanWorkingCapital()
        {
            Assert.AreEqual(250000, ChileEconomyPrices.InitialWorkingCapital);
            Assert.AreEqual(250000, new SaveData().coins);
        }

        [Test]
        public void LegacySaveReceivesOneTimeUpgradeWithoutLosingProgress()
        {
            var save = new SaveData
            {
                economyPriceVersion = 0, coins = 200, level = 17, experience = 800,
                hasStartedGame = true
            };
            Assert.IsTrue(SaveManager.MigrateChileanEconomyIfNeeded(save));
            Assert.AreEqual(250000, save.coins);
            Assert.AreEqual(1, save.economyPriceVersion);
            Assert.AreEqual(17, save.level);
            save.coins = 111000;
            Assert.IsFalse(SaveManager.MigrateChileanEconomyIfNeeded(save));
            Assert.AreEqual(111000, save.coins);
        }

        [Test]
        public void LegacyWealthDoesNotGetReduced()
        {
            var save = new SaveData { coins = 320000, economyPriceVersion = 0 };
            Assert.IsTrue(SaveManager.MigrateChileanEconomyIfNeeded(save));
            Assert.AreEqual(320000, save.coins);
        }

        [Test]
        public void UnitPricesAreIdempotentAndRespectNonPurchasableIngredients()
        {
            Assert.AreEqual(300, ChileEconomyPrices.GetIngredientPortionPrice("ing_egg", 6));
            Assert.AreEqual(300, ChileEconomyPrices.GetIngredientPortionPrice("ing_egg", 300));
            Assert.AreEqual(650, ChileEconomyPrices.GetIngredientPortionPrice("ing_unknown", 10));
            Assert.AreEqual(650, ChileEconomyPrices.GetIngredientPortionPrice("ing_unknown", 650));
            Assert.AreEqual(0, ChileEconomyPrices.GetIngredientPortionPrice("ing_masa_churrasca", 0));
        }

        [Test]
        public void RestaurantSaleIsHigherThanIngredientCost()
        {
            var meat = ScriptableObject.CreateInstance<IngredientSO>();
            var bread = ScriptableObject.CreateInstance<IngredientSO>();
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            try
            {
                meat.buyPrice = 2600;
                bread.buyPrice = 450;
                recipe.recipeID = "rec_burger";
                recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = meat, amount = 1 });
                recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = bread, amount = 1 });
                int sale = ChileEconomyPrices.GetDishPrice(recipe);
                Assert.GreaterOrEqual(sale, 6900);
                Assert.Greater(sale, meat.buyPrice + bread.buyPrice);
                recipe.outputIngredient = bread;
                recipe.sellPrice = 0;
                Assert.AreEqual(0, ChileEconomyPrices.GetDishPrice(recipe));
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(meat);
                Object.DestroyImmediate(bread);
            }
        }

        [Test]
        public void FurnitureAndPhonePricingUseSameClpScale()
        {
            Assert.AreEqual(1600000, ChileEconomyPrices.GetFurniturePrice("station_horno_industrial", FurnitureCategory.Cocina));
            Assert.AreEqual(29000, ChileEconomyPrices.GetFurniturePrice("chair_wood", FurnitureCategory.Silla));
            Assert.AreEqual(1500, PhoneShopPricing.ParcelFlatFee);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(300, 2, PhoneDeliveryMode.Paquete, out int parcel));
            Assert.AreEqual(2100, parcel);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(300, 2, PhoneDeliveryMode.Directo, out int direct));
            Assert.AreEqual(750, direct);
        }
    }
}
#endif
