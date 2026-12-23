#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_DESPENSA_CONSERVACION: pruebas EditMode aisladas (sin escribir el save real)
    /// para inventario, refrigerador/congelador, vencimiento en mostrador, stock en cero
    /// con pedidos activos y proteccion ante inventario lleno en tienda y cosecha.
    /// </summary>
    [Category("QA_DESPENSA_CONSERVACION")]
    public sealed class DespensaConservacionQAEditModeTests
    {
        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private object previousSaveInstance;
        private object previousQuitting;
        private InventoryManager previousInventoryInstance;
        private PreservationManager previousPreservationInstance;
        private EconomyManager previousEconomyInstance;
        private SaveManager saveManager;
        private InventoryManager inventory;
        private PreservationManager preservation;
        private EconomyManager economy;

        [SetUp]
        public void SetUp()
        {
            FieldInfo saveInstField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            FieldInfo quittingField = typeof(SaveManager).GetField("_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(saveInstField);
            Assert.IsNotNull(quittingField);

            previousSaveInstance = saveInstField.GetValue(null);
            previousQuitting = quittingField.GetValue(null);
            previousInventoryInstance = InventoryManager.Instance;
            previousPreservationInstance = PreservationManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;

            quittingField.SetValue(null, false);
            saveInstField.SetValue(null, null);

            var saveGo = Track(new GameObject("QA_SaveManager"));
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<SaveManager>();
            saveManager.CurrentSave = new SaveData { starterItemsGranted = true, coins = 5000, level = 10 };
            saveInstField.SetValue(null, saveManager);

            var invGo = Track(new GameObject("QA_InventoryManager"));
            invGo.SetActive(false);
            inventory = invGo.AddComponent<InventoryManager>();
            SetAutoProperty(typeof(InventoryManager), "Instance", inventory);
            InvokePrivate(inventory, "LoadFromSaveOrDefaults");

            var presGo = Track(new GameObject("QA_PreservationManager"));
            presGo.SetActive(false);
            preservation = presGo.AddComponent<PreservationManager>();
            SetAutoProperty(typeof(PreservationManager), "Instance", preservation);
            preservation.ResetForNewGame();

            var econGo = Track(new GameObject("QA_EconomyManager"));
            econGo.SetActive(false);
            economy = econGo.AddComponent<EconomyManager>();
            SetAutoProperty(typeof(EconomyManager), "Instance", economy);
            economy.RestoreCoinsSnapshot(5000);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            SetAutoProperty(typeof(InventoryManager), "Instance", previousInventoryInstance);
            SetAutoProperty(typeof(PreservationManager), "Instance", previousPreservationInstance);
            SetAutoProperty(typeof(EconomyManager), "Instance", previousEconomyInstance);

            FieldInfo saveInstField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            FieldInfo quittingField = typeof(SaveManager).GetField("_applicationQuitting", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (saveInstField != null) saveInstField.SetValue(null, previousSaveInstance);
            if (quittingField != null) quittingField.SetValue(null, previousQuitting);
        }

        [Test]
        public void ColdStorage_StoreAndRetrieve_RefrigeratorAndFreezer_PreservesExactQuantitiesWithoutDuplication()
        {
            Assert.IsTrue(inventory.AddItem("ing_tomate", 5));

            // Guardar 2 en refrigerador (isFrozen = false) y 2 en congelador (isFrozen = true)
            Assert.IsTrue(preservation.StoreInColdStorage("ing_tomate", 2, asFrozen: false));
            Assert.IsTrue(preservation.StoreInColdStorage("ing_tomate", 2, asFrozen: true));
            Assert.AreEqual(1, inventory.GetItemCount("ing_tomate"));

            Assert.IsTrue(preservation.HasColdItem("ing_tomate", frozen: false, 2));
            Assert.IsTrue(preservation.HasColdItem("ing_tomate", frozen: true, 2));

            // Retirar exactamente por modo frio
            Assert.IsTrue(preservation.RetrieveColdItemForProduction("ing_tomate", frozen: false, 2));
            Assert.IsFalse(preservation.HasColdItem("ing_tomate", frozen: false, 1));
            Assert.IsTrue(preservation.HasColdItem("ing_tomate", frozen: true, 2));
            Assert.AreEqual(3, inventory.GetItemCount("ing_tomate"));

            Assert.IsTrue(preservation.RetrieveColdItemForProduction("ing_tomate", frozen: true, 2));
            Assert.AreEqual(0, preservation.GetColdStorageItems().Count);
            Assert.AreEqual(5, inventory.GetItemCount("ing_tomate"));
        }

        [Test]
        public void ColdStorage_InventoryListenerCannotWithdrawSameUnitTwice()
        {
            const string id = "ing_tomate";
            Assert.IsTrue(inventory.AddItem(id, 1));
            Assert.IsTrue(preservation.StoreInColdStorage(id, 1, true));
            bool called = false, duplicated = false;
            void OnUpdate(string key, int count)
            {
                if (called || key != id) return;
                called = true;
                duplicated = preservation.RetrieveColdItemForProduction(id, true, 1);
            }
            VillaDelChef.Core.GameEvents.OnInventoryUpdated += OnUpdate;
            try { Assert.IsTrue(preservation.RetrieveFromColdStorage(id)); }
            finally { VillaDelChef.Core.GameEvents.OnInventoryUpdated -= OnUpdate; }
            Assert.IsTrue(called);
            Assert.IsFalse(duplicated);
            Assert.AreEqual(1, inventory.GetItemCount(id));
            Assert.IsEmpty(preservation.GetColdStorageItems());
        }

        [Test]
        public void ColdStorage_RetrieveWhenInventorySaturated_DoesNotLoseItems()
        {
            Assert.IsTrue(inventory.AddItem("ing_tomate", 3));
            Assert.IsTrue(preservation.StoreInColdStorage("ing_tomate", 3, asFrozen: true));
            Assert.AreEqual(0, inventory.GetItemCount("ing_tomate"));

            // Saturar inventario hasta int.MaxValue - 1 (solo cabria 1 unidad, no 3)
            Assert.IsTrue(inventory.AddItem("ing_tomate", int.MaxValue - 1));

            Assert.IsFalse(preservation.RetrieveFromColdStorage("ing_tomate", 3),
                "No debe retirar parcialmente si no caben las 3 unidades.");
            Assert.IsFalse(preservation.RetrieveColdItemForProduction("ing_tomate", frozen: true, 3),
                "No debe descontar del congelador si el inventario esta saturado.");

            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount("ing_tomate"),
                "El inventario debe quedar intacto tras el rollback.");
            Assert.IsTrue(preservation.HasColdItem("ing_tomate", frozen: true, 3),
                "Las 3 unidades deben permanecer intactas en almacenamiento frio.");
        }

        [Test]
        public void CounterDishes_ExpiredOnCounter_AreRejectedAndDiscarded()
        {
            var counter = Track(new GameObject("QA_Counter")).AddComponent<DeliveryCounter>();
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_qa_test";
            recipe.recipeName = "Cazuela QA";

            var dish = Track(new GameObject("QA_Dish")).AddComponent<DishInstance>();
            dish.Setup(recipe);
            Assert.IsTrue(counter.AddDish(dish));
            Assert.AreEqual(1, counter.readyDishes.Count);

            // Simular que excedio la ventana de servicio fresco (15 min)
            dish.stateChangedTimestampSeconds -= PreservationManager.FreshServingWindowSeconds + 10;

            Assert.IsFalse(dish.IsSafeToServe());
            var expiredMethod = typeof(DishInstance).GetMethod("IsExpiredForDelivery",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.NotNull(expiredMethod);
            Assert.IsTrue((bool)expiredMethod.Invoke(dish, null));
            Assert.IsNull(counter.FindMatchingDish(recipe), "Un plato vencido no debe ser servible.");
            Assert.IsNull(counter.TakeNextDish(), "TakeNextDish no debe entregar un plato vencido.");

            int discarded = counter.DiscardUnsafeDishes();
            Assert.AreEqual(1, discarded);
            Assert.AreEqual(0, counter.readyDishes.Count);
        }

        [Test]
        public void ActiveOrderStockZero_ConsumeIngredients_RejectsAtomicallyWithoutPartialSpend()
        {
            var tomato = Track(ScriptableObject.CreateInstance<IngredientSO>());
            tomato.ingredientID = "ing_tomate";
            var bread = Track(ScriptableObject.CreateInstance<IngredientSO>());
            bread.ingredientID = "ing_pan";

            Assert.IsTrue(inventory.AddItem("ing_tomate", 2));
            // Pan en 0 (stock agotado con pedido activo)

            var reqs = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = tomato, amount = 2 },
                new IngredientRequirement { ingredient = bread, amount = 1 }
            };

            Assert.IsFalse(inventory.HasIngredients(reqs));
            Assert.IsFalse(inventory.ConsumeIngredients(reqs));
            Assert.AreEqual(2, inventory.GetItemCount("ing_tomate"),
                "Si falta un ingrediente, no debe descontarse el otro.");
            Assert.AreEqual(0, inventory.GetItemCount("ing_pan"));
        }

        [Test]
        public void FullInventory_CropHarvest_PreservesReadyCropWithoutLoss()
        {
            var tomato = Track(ScriptableObject.CreateInstance<IngredientSO>());
            tomato.ingredientID = "ing_tomate";
            tomato.ingredientName = "Tomate";

            var crop = Track(ScriptableObject.CreateInstance<CropSO>());
            crop.cropID = "crop_tomate";
            crop.cropName = "Tomate";
            crop.harvestIngredient = tomato;
            crop.harvestAmount = 2;

            var plot = Track(new GameObject("QA_CropPlot")).AddComponent<CropPlot>();
            plot.plantedCrop = crop;
            plot.currentState = PlotState.ReadyToHarvest;

            Assert.IsTrue(inventory.AddItem("ing_tomate", int.MaxValue - 1));
            plot.Harvest();

            Assert.AreEqual(PlotState.ReadyToHarvest, plot.currentState,
                "Con inventario lleno, la parcela debe seguir lista para cosechar.");
            Assert.AreEqual(crop, plot.plantedCrop);
            Assert.AreEqual(int.MaxValue - 1, inventory.GetItemCount("ing_tomate"));
        }

        [Test]
        public void FullInventory_PhoneShopDirectOrder_RollsBackCoinsAndOrder()
        {
            var shopGo = Track(new GameObject("QA_PhoneShop"));
            shopGo.SetActive(false);
            var shop = shopGo.AddComponent<PhoneShopService>();
            var catalog = shop.GetCatalog();
            IngredientSO candidate = null;
            foreach (var item in catalog)
            {
                if (item != null && item.IsPurchasable && item.unlockLevel <= 10)
                {
                    candidate = item;
                    break;
                }
            }
            if (candidate == null)
            {
                Assert.Inconclusive("No se encontro ingrediente comprable en Resources/Ingredients.");
                return;
            }

            IngredientSO delivered = shop.GetFrozenDeliveryVariant(candidate) ?? candidate;
            Assert.IsTrue(inventory.AddItem(delivered.ingredientID, int.MaxValue));
            int coinsBefore = economy.Coins;
            int ordersBefore = saveManager.CurrentSave.phoneShopOrders.Count;

            bool ok = shop.TryOrder(candidate, 1, PhoneDeliveryMode.Directo, out string message);

            Assert.IsFalse(ok, "Con inventario saturado, la compra directa debe revertirse.");
            StringAssert.Contains("revertida", message);
            Assert.AreEqual(coinsBefore, economy.Coins, "No debe perder dinero al fallar la entrega.");
            Assert.AreEqual(ordersBefore, saveManager.CurrentSave.phoneShopOrders.Count, "No debe quedar pedido fantasma.");
            Assert.AreEqual(int.MaxValue, inventory.GetItemCount(delivered.ingredientID));
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            created.Add(obj);
            return obj;
        }

        private static void SetAutoProperty(Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(backing, $"No se encontro backing field para {type.Name}.{propertyName}");
            backing.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"No se encontro metodo {methodName}");
            method.Invoke(target, null);
        }
    }
}
#endif
