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
        public void PhoneShippingUsesWholeLineAndRejectsOverflow()
        {
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(190, 2, PhoneDeliveryMode.Directo, out int direct));
            Assert.AreEqual(475, direct);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(190, 2, PhoneDeliveryMode.Paquete, out int parcel));
            Assert.AreEqual(1880, parcel);
            Assert.IsFalse(PhoneShopPricing.TryGetTotal(int.MaxValue, 2, PhoneDeliveryMode.Directo, out _));
        }

        [TestCase(int.MaxValue, 1)]
        [TestCase(int.MaxValue - 1, 2)]
        public void PurchaseRejectsInsufficientSpaceWithoutPartialDelivery(int count, int quantity)
        {
            var go = new GameObject("QA inventory");
            go.SetActive(false);
            try
            {
                var stock = go.AddComponent<VillaDelChef.Inventory.InventoryManager>();
                var field = stock.GetType().GetField("inventory",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                var items = (System.Collections.Generic.Dictionary<string, int>)field.GetValue(stock);
                items["ing_sal"] = count;
                Assert.IsFalse(stock.TryAddPurchase("ing_sal", quantity));
                Assert.AreEqual(count, items["ing_sal"]);
            }
            finally { Object.DestroyImmediate(go); }
        }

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
            Assert.AreEqual(80, ChileEconomyPrices.GetIngredientPortionPrice("ing_egg", 6));
            Assert.AreEqual(80, ChileEconomyPrices.GetIngredientPortionPrice("ing_egg", 80));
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
                meat.buyPrice = 800;
                bread.buyPrice = 80;
                recipe.recipeID = "rec_burger";
                recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = meat, amount = 1 });
                recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = bread, amount = 1 });
                int sale = ChileEconomyPrices.GetDishPrice(recipe);
                Assert.AreEqual(3650, sale);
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
            Assert.AreEqual(108000, ChileEconomyPrices.GetFurniturePrice("station_horno_industrial", FurnitureCategory.Cocina));
            Assert.AreEqual(18900, ChileEconomyPrices.GetFurniturePrice("chair_wood", FurnitureCategory.Silla));
            Assert.AreEqual(1500, PhoneShopPricing.ParcelFlatFee);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(300, 2, PhoneDeliveryMode.Paquete, out int parcel));
            Assert.AreEqual(2100, parcel);
            Assert.IsTrue(PhoneShopPricing.TryGetTotal(300, 2, PhoneDeliveryMode.Directo, out int direct));
            Assert.AreEqual(750, direct);
        }

        [Test]
        public void OwnerAnchors_CompletosAndMainDishesMatchApprovedClpProposal()
        {
            Assert.AreEqual(1400, GetSyntheticDishPrice("rec_completo_italiano"));
            Assert.AreEqual(1400, GetSyntheticDishPrice("rec_completo_completo"));
            Assert.AreEqual(1500, GetSyntheticDishPrice("rec_completo_dinamico"));
            Assert.That(GetSyntheticDishPrice("rec_completo_italiano"), Is.InRange(1200, 1500));
            Assert.That(GetSyntheticDishPrice("rec_completo_completo"), Is.InRange(1200, 1500));
            Assert.That(GetSyntheticDishPrice("rec_completo_dinamico"), Is.InRange(1200, 1500));

            var mainDishes = new (string id, int expectedClp)[]
            {
                ("rec_cazuela_vacuno", 5250),
                ("rec_carbonada", 5100),
                ("rec_pastel_de_choclo", 5500),
                ("rec_charquican", 4350),
                ("rec_tomatican", 4500),
                ("rec_porotos_con_riendas", 4100),
            };
            foreach (var dish in mainDishes)
            {
                int price = GetSyntheticDishPrice(dish.id);
                Assert.AreEqual(dish.expectedClp, price, $"{dish.id} debe respetar el precio CLP aprobado.");
                Assert.That(price, Is.InRange(4000, 6000), $"{dish.id} debe quedar en la banda ~500 monedas.");
            }
        }

        [Test]
        public void IngredientPrices_MatchApprovedClpMatrixAndAreIdempotent()
        {
            var anchors = new (string id, int expectedClp)[]
            {
                ("ing_egg", 80),
                ("ing_sal_mar", 80),
                ("ing_bread", 80),
                ("ing_mayonesa", 50),
                ("ing_tomate_picado", 60),
                ("ing_flour", 140),
                ("ing_caldo", 500),
                ("ing_vacuno_asado", 800),
                ("ing_pollo_desmenuzado", 400),
            };
            foreach (var anchor in anchors)
            {
                Assert.AreEqual(anchor.expectedClp, ChileEconomyPrices.GetIngredientPortionPrice(anchor.id, 10),
                    $"{anchor.id} debe usar el valor CLP aprobado.");
                Assert.AreEqual(anchor.expectedClp, ChileEconomyPrices.GetIngredientPortionPrice(anchor.id, anchor.expectedClp),
                    $"{anchor.id} debe ser idempotente.");
            }
        }

        [Test]
        public void AppliedResources_AreCoherentWithApprovedClpAnchors()
        {
            ChileEconomyPrices.ApplyToLoadedResources();

            var completo = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            var cazuela = Resources.Load<RecipeSO>("Recipes/rec_cazuela_vacuno");
            var egg = Resources.Load<IngredientSO>("Ingredients/ing_egg");
            var crops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            var chair = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            var oven = Resources.Load<FurnitureSO>("Furniture/station_horno_industrial");
            var worker = Resources.Load<WorkerSO>("Workers/worker_tomas");

            Assert.IsNotNull(completo);
            Assert.IsNotNull(cazuela);
            Assert.IsNotNull(egg);
            Assert.IsNotNull(crops);
            Assert.IsNotNull(chair);
            Assert.IsNotNull(oven);
            Assert.IsNotNull(worker);

            Assert.AreEqual(1400, completo.sellPrice);
            Assert.AreEqual(ChileEconomyPrices.GetDishPrice(completo), completo.sellPrice);
            Assert.AreEqual(5250, cazuela.sellPrice);
            Assert.AreEqual(ChileEconomyPrices.GetDishPrice(cazuela), cazuela.sellPrice);
            Assert.AreEqual(80, egg.buyPrice);
            Assert.AreEqual(26, egg.sellPrice);
            Assert.AreEqual(300000, crops.costGold);
            Assert.AreEqual(18900, chair.cost);
            Assert.AreEqual(9450, chair.sellPrice);
            Assert.AreEqual(108000, oven.cost);
            Assert.AreEqual(54000, oven.sellPrice);
            Assert.AreEqual(29300, worker.hireCost);

            ChileEconomyPrices.ApplyToLoadedResources();
            Assert.AreEqual(1400, completo.sellPrice);
            Assert.AreEqual(80, egg.buyPrice);
            Assert.AreEqual(300000, crops.costGold);
            Assert.AreEqual(29300, worker.hireCost);
        }

        private static int GetSyntheticDishPrice(string recipeId)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            try
            {
                recipe.recipeID = recipeId;
                return ChileEconomyPrices.GetDishPrice(recipe);
            }
            finally
            {
                Object.DestroyImmediate(recipe);
            }
        }
    }
}
#endif
