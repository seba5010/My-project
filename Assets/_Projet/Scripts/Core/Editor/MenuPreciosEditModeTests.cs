#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_MENU_PRECIOS")]
    public sealed class MenuPreciosEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData
            {
                hasStartedGame = true,
                level = 1,
                coins = ChileEconomyPrices.InitialWorkingCapital
            };

            public override SaveData SaveData => CurrentSave;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private GameObject root;
        private MockSaveManager mockSave;
        private RecipeManager recipeManager;
        private EconomyManager economyManager;
        private RecipeMasteryManager masteryManager;
        private WorldClockManager clockManager;

        [SetUp]
        public void SetUp()
        {
            CookingStation.allActiveStations.Clear();

            DestroyPreviousSingleton<RecipeManager>("_instance");
            DestroyPreviousSingleton<EconomyManager>("_instance");
            DestroyPreviousSingleton<RecipeMasteryManager>("_instance");
            DestroyPreviousSingleton<WorldClockManager>();
            DestroyPreviousSingleton<SaveManager>("_instance");

            root = Track(new GameObject(nameof(MenuPreciosEditModeTests)));

            var saveGo = new GameObject("MockSaveManager");
            saveGo.transform.SetParent(root.transform, false);
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStaticField<SaveManager>("_instance", mockSave);

            var recipeGo = new GameObject("RecipeManager");
            recipeGo.transform.SetParent(root.transform, false);
            recipeManager = recipeGo.AddComponent<RecipeManager>();
            InvokeLifecycle(recipeManager, "Awake");
            InvokeLifecycle(recipeManager, "BindSaveManager");

            var econGo = new GameObject("EconomyManager");
            econGo.transform.SetParent(root.transform, false);
            economyManager = econGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economyManager, "Awake");
            InvokeLifecycle(economyManager, "OnEnable");
            economyManager.ResetAccounting();

            var masteryGo = new GameObject("RecipeMasteryManager");
            masteryGo.transform.SetParent(root.transform, false);
            masteryManager = masteryGo.AddComponent<RecipeMasteryManager>();
            InvokeLifecycle(masteryManager, "Awake");

            var clockGo = new GameObject("WorldClockManager");
            clockGo.transform.SetParent(root.transform, false);
            clockGo.SetActive(false);
            clockManager = clockGo.AddComponent<WorldClockManager>();
            // WorldClockManager.Awake llama DontDestroyOnLoad: asignamos el singleton por reflexión.
            SetStaticProperty<WorldClockManager>("Instance", clockManager);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                CookingStation.allActiveStations.Clear();

                if (economyManager != null)
                {
                    InvokeLifecycle(economyManager, "OnDisable");
                    InvokeLifecycle(economyManager, "OnDestroy");
                }
                if (recipeManager != null) InvokeLifecycle(recipeManager, "OnDestroy");
                if (masteryManager != null) InvokeLifecycle(masteryManager, "OnDestroy");
            }
            finally
            {
                try
                {
                    SetStaticProperty<WorldClockManager>("Instance", null);
                    SetStaticField<SaveManager>("_instance", null);
                    SetStaticField<RecipeManager>("_instance", null);
                    SetStaticField<EconomyManager>("_instance", null);
                    SetStaticField<RecipeMasteryManager>("_instance", null);
                }
                finally
                {
                    for (int i = createdObjects.Count - 1; i >= 0; i--)
                    {
                        if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                    createdObjects.Clear();
                }
            }
        }

        [Test]
        public void LockedRecipeByLevel_IsNotUnlockedOrOrderable()
        {
            var station = CreateActiveStation(StationType.Cocina);
            var locked = CreateRecipe("rec_locked_lvl5", "Plato Nivel 5", StationType.Cocina, 3500, unlockLevel: 5);
            var unlocked = CreateRecipe("rec_open_lvl1", "Plato Nivel 1", StationType.Cocina, 1500, unlockLevel: 1);

            recipeManager.allRecipes.Add(locked);
            recipeManager.allRecipes.Add(unlocked);
            mockSave.CurrentSave.level = 1;
            InvokeLifecycle(recipeManager, "LoadUnlockedRecipes");

            Assert.IsTrue(station.isActiveAndEnabled);
            Assert.IsFalse(recipeManager.CanUnlockRecipe(locked, out _));
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(locked.recipeID));
            Assert.IsFalse(recipeManager.IsRecipeOrderable(locked));

            Assert.IsTrue(recipeManager.IsRecipeUnlocked(unlocked.recipeID));
            Assert.IsTrue(recipeManager.IsRecipeOrderable(unlocked));

            List<RecipeSO> menu = recipeManager.GetAvailableMenuRecipes();
            Assert.IsFalse(menu.Contains(locked));
            Assert.IsTrue(menu.Contains(unlocked));
        }

        [Test]
        public void UnlockedRecipeWithoutActiveStation_IsExcludedFromMenuAndCustomerSelection()
        {
            var grillRecipe = CreateRecipe("rec_asado_test", "Asado Test", StationType.Parrilla, 5950, unlockLevel: 1);
            recipeManager.allRecipes.Add(grillRecipe);
            InvokeLifecycle(recipeManager, "LoadUnlockedRecipes");

            Assert.IsTrue(recipeManager.IsRecipeUnlocked(grillRecipe.recipeID));
            Assert.IsFalse(recipeManager.HasAvailableStationFor(grillRecipe));
            Assert.IsFalse(recipeManager.IsRecipeOrderable(grillRecipe));
            Assert.IsFalse(recipeManager.GetAvailableMenuRecipes().Contains(grillRecipe));
            Assert.IsNull(recipeManager.ChooseOrderRecipe(new List<RecipeSO> { grillRecipe }));

            CreateActiveStation(StationType.Parrilla);
            Assert.IsTrue(recipeManager.HasAvailableStationFor(grillRecipe));
            Assert.IsTrue(recipeManager.IsRecipeOrderable(grillRecipe));
            Assert.AreSame(grillRecipe, recipeManager.ChooseOrderRecipe(new List<RecipeSO> { grillRecipe }));
        }

        [Test]
        public void HiddenInV1AndIntermediateRecipes_AreNeverOrderable()
        {
            CreateActiveStation(StationType.Cocina);
            var hidden = CreateRecipe("rec_hidden_test", "Oculto", StationType.Cocina, 2000, unlockLevel: 1);
            hidden.hiddenInV1 = true;

            var intermediate = CreateRecipe("prep_masa_test", "Masa Intermedia", StationType.Cocina, 100, unlockLevel: 1);
            intermediate.outputIngredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            intermediate.outputIngredient.ingredientID = "ing_masa_test";

            recipeManager.allRecipes.Add(hidden);
            recipeManager.allRecipes.Add(intermediate);
            recipeManager.UnlockRecipe(hidden.recipeID);
            recipeManager.UnlockRecipe(intermediate.recipeID);

            Assert.IsFalse(recipeManager.IsRecipeOrderable(hidden));
            Assert.IsFalse(recipeManager.IsRecipeOrderable(intermediate));

            List<RecipeSO> menu = recipeManager.GetAvailableMenuRecipes();
            Assert.IsFalse(menu.Contains(hidden));
            Assert.IsFalse(menu.Contains(intermediate));
        }

        [Test]
        public void CustomerPayment_CreditsExactDishSellPriceAndManualTipOnce()
        {
            var dish = CreateRecipe("rec_completo_test", "Completo Test", StationType.Cocina, 3650, unlockLevel: 1);
            var customerData = Track(ScriptableObject.CreateInstance<CustomerSO>());
            customerData.tipProbability = 0f;
            customerData.tipMultiplier = 1f;
            customerData.reputationReward = 1;

            var customerGo = Track(new GameObject("CustomerTest"));
            var customer = customerGo.AddComponent<CustomerController>();
            customer.customerData = customerData;
            customer.orderedDish = dish;
            customer.maxPatience = 10f;
            customer.currentPatience = 10f;
            SetInstanceField(customer, "manualOrderBonus", true);

            int initialCoins = economyManager.Coins;
            object[] args = { false, 0f };
            bool firstPaid = InvokeTryPayForMeal(customer, args);
            float satisfaction = (float)args[1];
            bool secondPaid = InvokeTryPayForMeal(customer, args);

            Assert.IsTrue(firstPaid);
            Assert.IsFalse(secondPaid);
            Assert.AreEqual(1f, satisfaction, 0.001f);
            Assert.AreEqual(3650L, economyManager.TotalDishSales);
            Assert.AreEqual(365L, economyManager.TotalRegularTips);
            Assert.AreEqual(initialCoins + 3650 + 365, economyManager.Coins);
        }

        [Test]
        public void CustomerPayment_WithNullRecipeIdDoesNotThrow_And_AppliesMasteryOnce()
        {
            var nullIdDish = CreateRecipe(null, "Sin ID", StationType.Cocina, 1200, unlockLevel: 1);
            var customerGo1 = Track(new GameObject("CustomerNullId"));
            var c1 = customerGo1.AddComponent<CustomerController>();
            c1.orderedDish = nullIdDish;
            c1.maxPatience = 10f;
            c1.currentPatience = 6f;

            Assert.DoesNotThrow(() => InvokeTryPayForMeal(c1, new object[] { false, 0f }));
            Assert.AreEqual(1200L, economyManager.TotalDishSales);

            economyManager.ResetAccounting();
            var masteredDish = CreateRecipe("rec_mastered_test", "Pastel Maestro", StationType.Horno, 3650, unlockLevel: 1);
            for (int i = 0; i < 25; i++)
            {
                masteryManager.RecordSuccessfulServing(masteredDish.recipeID);
            }
            Assert.AreEqual(4, masteryManager.GetStars(masteredDish.recipeID));

            var customerData = Track(ScriptableObject.CreateInstance<CustomerSO>());
            customerData.tipProbability = 0f;
            var customerGo2 = Track(new GameObject("CustomerMastered"));
            var c2 = customerGo2.AddComponent<CustomerController>();
            c2.customerData = customerData;
            c2.orderedDish = masteredDish;
            c2.maxPatience = 10f;
            c2.currentPatience = 10f;

            Assert.IsTrue(InvokeTryPayForMeal(c2, new object[] { false, 0f }));
            int expectedCoinBonus = Mathf.RoundToInt(3650 * 0.05f);
            int expectedTipBonus = Mathf.RoundToInt(3650 * 0.10f);
            Assert.AreEqual(3650 + expectedCoinBonus, economyManager.TotalDishSales);
            Assert.AreEqual(expectedTipBonus, economyManager.TotalRegularTips);
        }

        [Test]
        public void WorldClockManager_DailySpecial_RequiresOrderableStationAndPreservesPrice()
        {
            var dish = CreateRecipe("rec_cazuela_test", "Cazuela Test", StationType.Cocina, 5250, unlockLevel: 1);
            recipeManager.allRecipes.Add(dish);
            InvokeLifecycle(recipeManager, "LoadUnlockedRecipes");

            clockManager.dailyMenuSpecials = new List<string> { dish.recipeID };
            Assert.IsFalse(clockManager.IsDailySpecial(dish.recipeID));

            CreateActiveStation(StationType.Cocina);
            Assert.IsTrue(clockManager.IsDailySpecial(dish.recipeID));
            Assert.AreEqual(5250, dish.sellPrice);
        }

        [Test]
        public void ChileanCurrency_FormatsPricesConsistently()
        {
            Assert.AreEqual("$0", ChileanCurrency.Format(0));
            Assert.AreEqual("$1.250", ChileanCurrency.Format(1250));
            Assert.AreEqual("$250.000", ChileanCurrency.Format(250000));
            Assert.AreEqual("$3.650", ChileanCurrency.FormatCompact(3650));
            Assert.AreEqual("+$1.500", ChileanCurrency.FormatGain(1500));
            Assert.AreEqual("-$500", ChileanCurrency.FormatGain(-500));
        }

        private CookingStation CreateActiveStation(StationType stationType)
        {
            var go = Track(new GameObject("Station_" + stationType));
            var station = go.AddComponent<CookingStation>();
            station.stationType = stationType;
            InvokeLifecycle(station, "OnEnable");
            return station;
        }

        private RecipeSO CreateRecipe(string id, string name, StationType station, int sellPrice, int unlockLevel)
        {
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = name;
            recipe.requiredStation = station;
            recipe.sellPrice = sellPrice;
            recipe.unlockLevel = unlockLevel;
            recipe.discoveryMode = RecipeDiscoveryMode.Automatico;
            return recipe;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static bool InvokeTryPayForMeal(CustomerController customer, object[] args)
        {
            MethodInfo method = typeof(CustomerController).GetMethod("TryPayForMeal", InstanceMembers);
            Assert.IsNotNull(method, "CustomerController.TryPayForMeal not found.");
            return (bool)method.Invoke(customer, args);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceMembers);
            method?.Invoke(target, null);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceMembers);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField<T>(string fieldName, object value)
        {
            FieldInfo field = typeof(T).GetField(fieldName, StaticMembers);
            Assert.IsNotNull(field, $"Static field '{fieldName}' not found on {typeof(T).Name}.");
            field.SetValue(null, value);
        }

        private static void SetStaticProperty<T>(string propertyName, object value)
        {
            PropertyInfo prop = typeof(T).GetProperty(propertyName, StaticMembers);
            Assert.IsNotNull(prop, $"Static property '{propertyName}' not found on {typeof(T).Name}.");
            prop.SetValue(null, value);
        }

        private static void DestroyPreviousSingleton<T>(string backingFieldName = null) where T : Component
        {
            T existing = UnityEngine.Object.FindAnyObjectByType<T>();
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            if (!string.IsNullOrEmpty(backingFieldName))
            {
                FieldInfo field = typeof(T).GetField(backingFieldName, StaticMembers);
                field?.SetValue(null, null);
            }
            else
            {
                PropertyInfo prop = typeof(T).GetProperty("Instance", StaticMembers);
                if (prop != null && prop.CanWrite)
                {
                    prop.SetValue(null, null);
                }
            }
        }
    }
}
#endif
