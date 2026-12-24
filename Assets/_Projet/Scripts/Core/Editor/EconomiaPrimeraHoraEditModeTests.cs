#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class EconomiaPrimeraHoraEditModeTests
    {
        private const BindingFlags Fields = BindingFlags.Public | BindingFlags.NonPublic |
                                            BindingFlags.Instance | BindingFlags.Static;
        private readonly List<Object> created = new List<Object>();
        private EditModeStaticScope scope;

        [SetUp]
        public void Isolate()
        {
            scope = new EditModeStaticScope(typeof(MiracleManager), typeof(RecipeManager), typeof(InventoryManager),
                typeof(EconomyManager), typeof(ExpansionManager), typeof(SaveManager), typeof(PhoneShopService));
            scope.Isolate(CookingStation.allActiveStations);
        }

        private T Create<T>() where T : ScriptableObject
        {
            var item = ScriptableObject.CreateInstance<T>();
            created.Add(item);
            return item;
        }

        private T Manager<T>() where T : MonoBehaviour
        {
            var go = new GameObject(typeof(T).Name);
            created.Add(go);
            go.SetActive(false);
            var component = go.AddComponent<T>();
            EditModeStaticScope.InstanceField(typeof(T)).SetValue(null, component);
            return component;
        }

        [TearDown]
        public void Restore()
        {
            foreach (var item in created) Object.DestroyImmediate(item);
            scope.Dispose();
            created.Clear();
        }

        private IngredientSO Ingredient(string id, int price)
        {
            var item = Create<IngredientSO>();
            item.ingredientID = id;
            item.buyPrice = price;
            return item;
        }

        [Test]
        public void Caja_ConfirmaSoloBajoElPisoYSinStockDelPlatoMasBarato()
        {
            var recipes = Manager<RecipeManager>();
            var inventory = Manager<InventoryManager>();
            var inventoryField = typeof(InventoryManager).GetField("inventory", Fields);
            Assert.IsNotNull(inventoryField, "InventoryManager.inventory field not found");
            var stock = (Dictionary<string, int>)inventoryField.GetValue(inventory);
            var station = new GameObject("Estación de prueba");
            created.Add(station);
            var stove = station.AddComponent<CookingStation>();
            CookingStation.allActiveStations.Add(stove);
            var unlockedField = typeof(RecipeManager).GetField("unlockedRecipeIDs", Fields);
            Assert.IsNotNull(unlockedField, "RecipeManager.unlockedRecipeIDs field not found");
            var unlocked = (HashSet<string>)unlockedField.GetValue(recipes);
            foreach (var item in new[] { Ingredient("prueba_a", 100), Ingredient("prueba_b", 200) })
            {
                var recipe = Create<RecipeSO>();
                recipe.recipeID = item.ingredientID;
                recipe.requiredStation = stove.stationType;
                recipe.requiredIngredients.Add(new IngredientRequirement { ingredient = item, amount = 1 });
                recipes.allRecipes.Add(recipe);
                unlocked.Add(recipe.recipeID);
            }
            stock["prueba_b"] = 1;
            var expansion = Create<ExpansionSO>();
            expansion.expansionID = "exp_prueba_caja";
            expansion.costGold = 220000;
            var manager = Manager<ExpansionManager>();
            var economy = Manager<EconomyManager>();
            var coinsField = typeof(EconomyManager).GetField("coins", Fields);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 229999);
            var cashConfirmationField = typeof(ExpansionManager).GetField("CashConfirmation", Fields);
            Assert.IsNotNull(cashConfirmationField, "ExpansionManager.CashConfirmation field not found");
            var guard = cashConfirmationField.GetValue(manager);
            bool Confirm(int balance)
            {
                var canProceedMethod = guard.GetType().GetMethod("CanProceed", Fields);
                Assert.IsNotNull(canProceedMethod, "CashConfirmation.CanProceed method not found");
                return (bool)canProceedMethod.Invoke(guard, new object[] { expansion, 220000, 220000 + balance, float.PositiveInfinity });
            }

            Assert.IsTrue(Confirm(10000));
            Assert.IsFalse(manager.UnlockExpansion(expansion));
            Assert.AreEqual(229999, economy.Coins);
            Assert.IsFalse(manager.IsExpansionUnlocked(expansion.expansionID));
            var warningProp = guard.GetType().GetProperty("Warning", Fields);
            Assert.IsNotNull(warningProp, "CashConfirmation.Warning property not found");
            StringAssert.Contains("$9.999", (string)warningProp.GetValue(guard));
            Assert.IsFalse(Confirm(9999), "Dos entradas en el mismo frame son un solo gesto.");
            var warningFrameField = guard.GetType().GetField("warningFrame", Fields);
            Assert.IsNotNull(warningFrameField, "CashConfirmation.warningFrame field not found");
            warningFrameField.SetValue(guard, Time.frameCount - 1);
            Assert.IsTrue(Confirm(9999));
            Assert.IsFalse(Confirm(0), "La confirmación anterior ya se consumió.");
            recipes.allRecipes[1].requiredIngredients[0].ingredient.buyPrice = 100;
            Assert.IsTrue(Confirm(1), "En empate basta con tener una opción.");
            stock.Clear();
            Assert.IsFalse(Confirm(0));
            warningFrameField.SetValue(guard, Time.frameCount - 1);
            Assert.IsFalse(Confirm(0), "Repetir la compra no permite dejar la despensa y la caja vacías.");
            stock["prueba_a"] = 1;
            Assert.IsTrue(Confirm(0), "Reponer un plato permite gastar el saldo.");
        }

        [TestCase(PhoneDeliveryMode.Directo)]
        [TestCase(PhoneDeliveryMode.Paquete)]
        public void Carrito_ComparaAmbosModosConUnSoloEnvio(PhoneDeliveryMode mode)
        {
            var save = Manager<SaveManager>();
            save.CurrentSave = new SaveData { level = 1 };
            var shop = Manager<PhoneShopService>();
            var catalogField = typeof(PhoneShopService).GetField("catalog", Fields);
            Assert.IsNotNull(catalogField, "PhoneShopService.catalog field not found");
            var catalog = (List<IngredientSO>)catalogField.GetValue(shop);
            var catalogLoadedField = typeof(PhoneShopService).GetField("catalogLoaded", Fields);
            Assert.IsNotNull(catalogLoadedField, "PhoneShopService.catalogLoaded field not found");
            catalogLoadedField.SetValue(shop, true);
            catalog.Add(Ingredient("prueba_a", 101));
            catalog.Add(Ingredient("prueba_b", 339));
            foreach (var item in catalog) PhoneCartService.GetLines().Add(new PhoneCartLine(item.ingredientID, 1));
            string Comparison()
            {
                Assert.IsTrue(PhoneCartService.TryGetTotals(mode, out int total, out string reason), reason);
                return PhoneShopService.CartDeliveryComparison(mode, total);
            }
            Assert.AreEqual("Directo $551 vs Paquete $1.940 (+2 min)", Comparison());
            catalog[0].buyPrice = 3000;
            catalog[1].buyPrice = 3000;
            Assert.IsNull(Comparison());
            catalog[1].buyPrice = 4000;
            Assert.IsNull(Comparison());
        }

        [TestCase(5000, 25000, "25.000")]
        [TestCase(32000, 32000, "32.000")]
        public void Diaria_TextosSiguenLaMetaEfectiva(int initial, int effective, string formatted)
        {
            var quest = Create<QuestSO>();
            quest.questID = "daily_02_earn_5000";
            quest.questType = QuestType.EarnCoins;
            quest.requiredAmount = initial;
            var applySalesGoalMethod = typeof(ChileEconomyPrices).GetMethod("ApplySalesGoal", Fields);
            Assert.IsNotNull(applySalesGoalMethod, "ChileEconomyPrices.ApplySalesGoal method not found");
            applySalesGoalMethod.Invoke(null, new object[] { quest });
            Assert.AreEqual(effective, quest.requiredAmount);
            StringAssert.Contains(formatted, quest.description);
            Assert.AreEqual(quest.description, quest.hintText);
        }
    }
}
#endif
