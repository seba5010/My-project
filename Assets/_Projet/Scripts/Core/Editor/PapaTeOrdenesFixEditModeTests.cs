#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UIEnhancement;

namespace VillaDelChef.EditorTests
{
    [Category("L4_12_PAPA_TE_ORDENES")]
    public class PapaTeOrdenesFixEditModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags StaticPrivate = BindingFlags.Static | BindingFlags.NonPublic;
        private GameObject root;
        private InventoryManager inventory;
        private PhoneShopService phone;
        private SaveManager oldSave;
        private InventoryManager oldInventory;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("PapaTeOrdenes", typeof(RectTransform));
            root.SetActive(false);
            oldSave = (SaveManager)typeof(SaveManager).GetField("_instance", StaticPrivate).GetValue(null);
            oldInventory = InventoryManager.Instance;
            var save = root.AddComponent<SaveManager>();
            save.CurrentSave = new SaveData { level = 1 };
            typeof(SaveManager).GetField("_instance", StaticPrivate).SetValue(null, save);
            inventory = root.AddComponent<InventoryManager>();
            typeof(InventoryManager).GetProperty("Instance").SetValue(null, inventory);
            phone = root.AddComponent<PhoneShopService>();
        }

        [TearDown]
        public void TearDown()
        {
            typeof(InventoryManager).GetProperty("Instance").SetValue(null, oldInventory);
            typeof(SaveManager).GetField("_instance", StaticPrivate).SetValue(null, oldSave);
            Object.DestroyImmediate(root);
        }

        private IngredientSO Receive(string id, int amount)
        {
            var requested = Resources.Load<IngredientSO>("Ingredients/" + id);
            Assert.IsNotNull(requested, id);
            Assert.LessOrEqual(requested.unlockLevel, 1);
            CollectionAssert.Contains(phone.GetVisibleCatalog(), requested);
            var delivered = phone.GetFrozenDeliveryVariant(requested);
            Assert.IsTrue(inventory.AddItem(delivered.ingredientID, amount));
            return delivered;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Papa_DescongeladaSirveParaLasCincoPreparaciones(bool microwave)
        {
            var frozen = Receive("ing_potato", 2);
            Assert.AreEqual("ing_papa_congelada", frozen.ingredientID);
            var preservation = root.AddComponent<PreservationManager>();
            Assert.IsTrue(microwave ? preservation.QuickDefrostInMicrowave(frozen.ingredientID, 2)
                                    : preservation.ThawIngredient(frozen.ingredientID, 2));
            Assert.AreEqual(0, inventory.GetItemCount(frozen.ingredientID));
            Assert.AreEqual(0, inventory.GetItemCount("ing_papa_lavada"));
            Assert.AreEqual(2, inventory.GetItemCount("ing_potato"));
            foreach (var method in new[] { "asar", "cocer", "freir" })
            {
                var prep = Resources.Load<RecipeSO>("Recipes/prep_" + method + "_ing_potato");
                Assert.IsTrue(inventory.HasIngredients(prep.requiredIngredients), method);
            }
            foreach (var id in new[] { "craft_flour", "craft_sauce" })
            {
                var craft = Resources.Load<CraftingRecipeSO>("CraftingRecipes/" + id);
                Assert.IsTrue(inventory.HasIngredients(craft.requiredIngredients), id);
            }
        }

        [Test]
        public void Te_AguaPotableYHojasPermitenHervirEInfusionar()
        {
            Receive("ing_agua_potable", 1);
            Receive("ing_te_seco", 1);
            var boil = Resources.Load<CraftingRecipeSO>("CraftingRecipes/craft_hervir_agua");
            var steep = Resources.Load<CraftingRecipeSO>("CraftingRecipes/craft_te");
            var tea = Resources.Load<RecipeSO>("Recipes/rec_te");
            foreach (var step in new[] { boil, steep })
            {
                Assert.IsTrue(ProductionRecipeValidation.Valid(step));
                Assert.AreEqual(CraftingStationType.Hervidor, step.requiredStation);
                Assert.IsTrue(step.availableInRecipeBook);
                Assert.LessOrEqual(step.requiredPlayerLevel, 1);
                foreach (string tool in step.requiredToolIDs) Assert.IsNotNull(KitchenEquipment.Find(tool), tool);
            }
            Assert.AreEqual(StationType.Hervidor, tea.requiredStation);
            StringAssert.Contains("agua potable", tea.description);
            StringAssert.Contains("hervidor", tea.description);
            Assert.IsFalse(inventory.HasIngredients(tea.requiredIngredients));
            var water = ApplianceWorkstation.FromCraft(boil);
            Assert.IsTrue(inventory.ConsumeIngredients(water.requirements));
            Assert.AreEqual("ing_agua_hervida", water.output.ingredientID);
            Assert.IsTrue(inventory.AddItem(water.output.ingredientID, water.amount));
            Assert.IsTrue(inventory.HasIngredients(tea.requiredIngredients));
            var infusion = ApplianceWorkstation.FromCraft(steep);
            Assert.IsTrue(inventory.ConsumeIngredients(infusion.requirements));
            Assert.AreSame(tea, infusion.dishRecipe);
        }

        [Test]
        public void Pizarra_RefrescarTimersNoSobrescribeElEstadoVacio()
        {
            var board = root.AddComponent<OrderBoardUI>();
            board.contentContainer = (RectTransform)root.transform;
            board.orderCardPrefab = root;
            board.ordersCountText = root.AddComponent<Text>();
            var previous = OrderBoardService.Instance;
            try
            {
                typeof(OrderBoardService).GetProperty("Instance").SetValue(null, null);
                typeof(OrderBoardUI).GetMethod("RebuildOrderList", Private).Invoke(board, null);
                typeof(OrderBoardUI).GetMethod("RefreshAllCards", Private).Invoke(board, null);
                Assert.AreEqual("Sin comandas pendientes", board.ordersCountText.text);
            }
            finally
            {
                typeof(OrderBoardService).GetProperty("Instance").SetValue(null, previous);
            }
        }

        [Test]
        public void Comandas_EventoUnicoActualizaBannerYConservaCuentaAtras()
        {
            var service = root.AddComponent<OrderBoardService>();
            var previous = OrderBoardService.Instance;
            KitchenVisualOverlayAddon.Install(root, (RectTransform)root.transform);
            var addon = root.GetComponent<KitchenVisualOverlayAddon>();
            var banner = root.transform.Find("Addon_LiveOrders");
            var handlers = typeof(OrderBoardService).GetField("OnOrdersChanged", StaticPrivate);
            int Count() => ((System.Action)handlers.GetValue(null))?.GetInvocationList().Count(d => ReferenceEquals(d.Target, addon)) ?? 0;
            void Call(string method) => typeof(KitchenVisualOverlayAddon).GetMethod(method, Private).Invoke(addon, null);
            try
            {
                typeof(OrderBoardService).GetProperty("Instance").SetValue(null, service);
                Call("OnEnable");
                Call("OnEnable");
                Assert.AreEqual(1, Count());
                Assert.IsFalse(banner.gameObject.activeSelf);
                var table = root.AddComponent<Table>();
                var customer = root.AddComponent<CustomerController>();
                customer.OnSpawnFromPool();
                customer.currentPatience = customer.maxPatience = 60f;
                var recipe = Resources.Load<RecipeSO>("Recipes/rec_te");
                table.RegisterDinerOrder(customer, recipe);
                Assert.IsTrue(service.RestoreOrderFromTable(table, customer, recipe));
                // B1: el cartel Addon_LiveOrders ya no se muestra en la cocina (las recetas muestran cinta PEDIDO).
                Assert.IsFalse(banner.gameObject.activeSelf);
                var cache = typeof(KitchenVisualOverlayAddon).GetField("orders", Private);
                var snapshot = cache.GetValue(addon) as System.Collections.Generic.List<OrderBoardService.ActiveOrderInfo>;
                Assert.IsNotNull(snapshot);
                Assert.AreEqual(1, snapshot.Count);
                StringAssert.Contains("01:00", snapshot[0].PatienceTimeText);
                customer.currentPatience = 9f;
                typeof(KitchenVisualOverlayAddon).GetField("refreshElapsed", Private).SetValue(addon, 1f);
                Call("Update");
                Assert.AreSame(snapshot, cache.GetValue(addon));
                StringAssert.Contains("00:09", snapshot[0].PatienceTimeText);
                Assert.IsFalse(banner.gameObject.activeSelf);
                service.ClearAllOrders();
                Assert.IsFalse(banner.gameObject.activeSelf);
                Call("OnDisable");
                Assert.AreEqual(0, Count());
            }
            finally
            {
                Call("OnDisable");
                typeof(OrderBoardService).GetProperty("Instance").SetValue(null, previous);
            }
        }
    }
}
#endif
