#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Preservation;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public sealed class InventarioDespensaEditModeTests
    {
        private sealed class NoWriteSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { starterItemsGranted = true };
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() => isSaveDirty = true;
        }

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private EditModeStaticScope scope;
        private SaveManager saveManager;
        private InventoryManager inventoryManager;
        private PreservationManager preservationManager;

        [SetUp]
        public void SetUp()
        {
            DestroyExistingSingleton<InventoryManager>();
            DestroyExistingSingleton<PreservationManager>();
            DestroyExistingSingleton<InventoryUI>();
            DestroyExistingSingleton<DeliveryCounter>();

            scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(InventoryManager),
                typeof(PreservationManager),
                typeof(DeliveryCounter));
            scope.IsolateActors();

            var saveGo = Track(new GameObject("Test_NoWriteSaveManager"));
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<NoWriteSaveManager>();
            saveManager.CurrentSave = new SaveData { starterItemsGranted = true };
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, saveManager);

            var invGo = Track(new GameObject("Test_InventoryManager"));
            invGo.SetActive(false);
            inventoryManager = invGo.AddComponent<InventoryManager>();
            InvokeLifecycle(inventoryManager, "Awake");
            InvokeLifecycle(inventoryManager, "OnEnable");
            InvokeLifecycle(inventoryManager, "LoadFromSaveOrDefaults");

            var presGo = Track(new GameObject("Test_PreservationManager"));
            presGo.SetActive(false);
            preservationManager = presGo.AddComponent<PreservationManager>();
            // PreservationManager.Awake invoca DontDestroyOnLoad, prohibido en EditMode.
            EditModeStaticScope.InstanceField(typeof(PreservationManager)).SetValue(null, preservationManager);
            InitializePreservationManager(preservationManager);
            InvokeLifecycle(preservationManager, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = created.Count - 1; i >= 0; i--)
                {
                    if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
                }
                created.Clear();
            }
            finally
            {
                scope?.Dispose();
                scope = null;
                saveManager = null;
                inventoryManager = null;
                preservationManager = null;
            }
        }

        [Test]
        public void InventoryManager_AliasIdsAndNegativeQuantities_StackWithoutNegatives()
        {
            Assert.IsFalse(inventoryManager.AddItem("ing_papa", -3));
            Assert.IsFalse(inventoryManager.AddItem("ing_papa", 0));
            Assert.IsTrue(inventoryManager.AddItem("ing_papa", 2));
            Assert.IsTrue(inventoryManager.AddItem("ing_potato", 3));

            Assert.AreEqual(5, inventoryManager.GetItemCount("ing_papa"));
            Assert.AreEqual(5, inventoryManager.GetItemCount("ing_potato"));
            Assert.IsFalse(inventoryManager.RemoveItem("ing_potato", 6));
            Assert.AreEqual(5, inventoryManager.GetItemCount("ing_papa"));

            Assert.IsTrue(inventoryManager.RemoveItem("ing_potato", 5));
            Assert.AreEqual(0, inventoryManager.GetItemCount("ing_papa"));
            Assert.AreEqual(0, inventoryManager.GetAllItems().Count);
        }

        [Test]
        public void InventoryManager_ConsumeIngredients_IsAtomicWhenAnyRequirementMissing()
        {
            var tomate = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            var palta = Resources.Load<IngredientSO>("Ingredients/ing_palta");
            Assert.IsNotNull(tomate);
            Assert.IsNotNull(palta);

            Assert.IsTrue(inventoryManager.AddItem(tomate.ingredientID, 3));
            var reqs = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = tomate, amount = 2 },
                new IngredientRequirement { ingredient = palta, amount = 1 }
            };

            Assert.IsFalse(inventoryManager.ConsumeIngredients(reqs));
            Assert.AreEqual(3, inventoryManager.GetItemCount(tomate.ingredientID));
            Assert.AreEqual(0, inventoryManager.GetItemCount(palta.ingredientID));
        }

        [Test]
        public void InventoryUI_OnEnableBeforeStart_RefreshesOnInventoryUpdate_AndHidesNullIconR27()
        {
            var canvasGo = Track(new GameObject("Test_Canvas", typeof(Canvas)));
            var uiGo = Track(new GameObject("Test_InventoryUI", typeof(RectTransform)));
            uiGo.transform.SetParent(canvasGo.transform, false);
            var panelGo = Track(new GameObject("PanelRoot", typeof(RectTransform)));
            panelGo.transform.SetParent(uiGo.transform, false);
            var containerGo = Track(new GameObject("ItemsContainer", typeof(RectTransform)));
            containerGo.transform.SetParent(panelGo.transform, false);

            var ui = uiGo.AddComponent<InventoryUI>();
            ui.panelRoot = panelGo;
            ui.itemsContainer = containerGo.transform;

            InvokeLifecycle(ui, "Awake");
            InvokeLifecycle(ui, "OnEnable");
            ui.Open();

            Assert.AreEqual(0, containerGo.transform.childCount);

            // Adding an ingredient fires GameEvents.OnInventoryUpdated; InventoryUI must refresh even before Start().
            Assert.IsTrue(inventoryManager.AddItem("ing_tomate", 2));
            Assert.AreEqual(1, containerGo.transform.childCount);

            // R27: CreateItemCard with null icon must disable Image so no white square is shown.
            var nullIconIng = ScriptableObject.CreateInstance<IngredientSO>();
            Track(nullIconIng);
            nullIconIng.ingredientID = "ing_test_sin_icono";
            nullIconIng.ingredientName = "Sin Icono";
            nullIconIng.icon = null;

            MethodInfo createCard = typeof(InventoryUI).GetMethod("CreateItemCard", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(createCard);
            createCard.Invoke(ui, new object[] { nullIconIng, 1 });

            Transform lastCard = containerGo.transform.GetChild(containerGo.transform.childCount - 1);
            Image iconImg = lastCard.Find("Icon").GetComponent<Image>();
            Assert.IsFalse(iconImg.enabled, "R27: un icono nulo debe deshabilitar Image.enabled.");
        }

        [Test]
        public void ColdStorage_StoreAndRetrieveSplitBatchesAndAliases_PreservesExactCount()
        {
            Assert.IsTrue(inventoryManager.AddItem("ing_papa", 4));

            Assert.IsTrue(preservationManager.StoreInColdStorage("ing_papa", 2, asFrozen: false));
            Assert.IsTrue(preservationManager.StoreInColdStorage("ing_potato", 2, asFrozen: true));
            Assert.AreEqual(0, inventoryManager.GetItemCount("ing_papa"));

            // ApplianceWorkstation must resolve alias 'ing_papa' to Ingredients/ing_potato.
            var fridgeGo = Track(new GameObject("Test_Fridge"));
            fridgeGo.SetActive(false);
            var coldStation = fridgeGo.AddComponent<ColdStorageStation>();
            var appliance = ApplianceWorkstation.Ensure(coldStation);
            var ops = appliance.Operations();
            Assert.IsTrue(ops.Exists(o => o.kind == ApplianceOperationKind.RetrieveIngredient &&
                                          InventoryManager.NormalizeItemID(o.input.ingredientID) == "potato"),
                "El refrigerador debe listar items almacenados aunque la clave en inventario sea un alias.");

            // Retrieve 3 units split across chilled (2) and frozen (2) entries.
            Assert.IsTrue(preservationManager.RetrieveFromColdStorage("ing_potato", 3));
            Assert.AreEqual(3, inventoryManager.GetItemCount("ing_papa"));
            Assert.AreEqual(1, preservationManager.GetColdStorageItems().Count);
            Assert.AreEqual(1, preservationManager.GetColdStorageItems()[0].amount);
        }

        [Test]
        public void PreservationManager_WashAndFreeze_DoNotLoseSourceOnTargetSaturation()
        {
            var tomate = Resources.Load<IngredientSO>("Ingredients/ing_tomate");
            Assert.IsNotNull(tomate);
            Assert.IsNotNull(tomate.washedVariant);
            Assert.IsNotNull(tomate.frozenVariant);

            Assert.IsTrue(inventoryManager.AddItem(tomate.ingredientID, 2));
            Assert.IsTrue(inventoryManager.AddItem(tomate.washedVariant.ingredientID, int.MaxValue));
            Assert.IsTrue(inventoryManager.AddItem(tomate.frozenVariant.ingredientID, int.MaxValue));

            Assert.IsFalse(preservationManager.WashIngredient(tomate.ingredientID, 1));
            Assert.IsFalse(preservationManager.FreezeIngredient(tomate.ingredientID, 1));
            Assert.AreEqual(2, inventoryManager.GetItemCount(tomate.ingredientID));
        }

        [Test]
        public void PreservationManager_LoadSaveWithNullStoredDish_DoesNotThrow()
        {
            saveManager.CurrentSave.storedPreparedDishes = new List<StoredPreparedDishEntry> { null };
            InvokeLifecycle(preservationManager, "LoadColdStorageFromSave");

            var stored = preservationManager.GetStoredDishes();
            Assert.IsNotNull(stored);
            Assert.AreEqual(0, stored.Count);
        }

        [Test]
        public void DeliveryCounter_StoreLeftoverDishInColdStorage_MovesWithoutDuplicating()
        {
            var counterGo = Track(new GameObject("Test_DeliveryCounter"));
            var counter = counterGo.AddComponent<DeliveryCounter>();
            InvokeLifecycle(counter, "Awake");

            var recipe = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            Assert.IsNotNull(recipe);

            var dishGo = Track(new GameObject("Test_LeftoverDish"));
            var dish = dishGo.AddComponent<DishInstance>();
            dish.Setup(recipe);

            Assert.IsTrue(counter.AddDish(dish));
            Assert.AreEqual(1, counter.readyDishes.Count);

            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode"));
            Assert.IsTrue(DeliveryCounter.TryStoreCounterDish(dish));
            Assert.AreEqual(0, counter.readyDishes.Count);
            Assert.AreEqual(1, preservationManager.GetStoredDishes().Count);
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            created.Add(obj);
            return obj;
        }

        private static void DestroyExistingSingleton<T>() where T : Component
        {
            FieldInfo field = EditModeStaticScope.InstanceField(typeof(T));
            if (field.GetValue(null) is T existing && existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
        }

        private static void InitializePreservationManager(PreservationManager manager)
        {
            SetField(manager, "checkTimer", 0f);
            SetField(manager, "activePerishableTimers", new Dictionary<string, float>());
            SetField(manager, "coldStorage", new List<ColdStorageItemEntry>());
            SetField(manager, "storedDishes", new List<StoredPreparedDishEntry>());
            SetField(manager, "boundSaveManager", null);
            SetField(manager, "inventoryEventsBound", false);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontro {target.GetType().Name}.{fieldName}.");
            field.SetValue(target, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"No se encontro {target.GetType().Name}.{methodName}.");
            method.Invoke(target, null);
        }
    }
}
#endif
