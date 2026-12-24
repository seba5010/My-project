#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_RECETAS_MAESTRIA")]
    public sealed class RecetasMaestriaEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private sealed class MockSaveManager : SaveManager
        {
            public void SetSave(SaveData save)
            {
                typeof(SaveManager)
                    .GetField("currentSaveData", BindingFlags.NonPublic | BindingFlags.Instance)
                    ?.SetValue(this, save);
            }

            public override bool SaveGame() => true;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            target.GetType()
                .GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                ?.Invoke(target, null);
        }

        private static void SetStaticInstance(Type type, object value)
        {
            PropertyInfo prop = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
            prop?.SetValue(null, value);
            FieldInfo field = type.GetField("_instance", BindingFlags.NonPublic | BindingFlags.Static);
            field?.SetValue(null, value);
        }

        private MockSaveManager CreateMockSave(int coins = 1000, int level = 10)
        {
            var saveMgr = Track(new GameObject("MockSaveManager")).AddComponent<MockSaveManager>();
            SetStaticInstance(typeof(SaveManager), saveMgr);
            var save = new SaveData { coins = coins, level = level };
            saveMgr.SetSave(save);
            return saveMgr;
        }

        [SetUp]
        public void SetUp()
        {
            ResetStaticSingletons();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (UnityEngine.Object obj in createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
            }
            createdObjects.Clear();
            ResetStaticSingletons();
        }

        private static void ResetStaticSingletons()
        {
            SetStaticInstance(typeof(SaveManager), null);
            SetStaticInstance(typeof(RecipeManager), null);
            SetStaticInstance(typeof(CraftingManager), null);
            SetStaticInstance(typeof(RecipeMasteryManager), null);
            SetStaticInstance(typeof(EconomyManager), null);
            SetStaticInstance(typeof(InventoryManager), null);
            SetStaticInstance(typeof(QuestManager), null);
            SetStaticInstance(typeof(RecipeMasteryUI), null);
            SetStaticInstance(typeof(HUDController), null);
            CookingStation.allActiveStations.Clear();
            ApplianceWorkstation.Active.Clear();
        }

        [Test]
        public void T1_RecipeMastery_AccumulationCapAndReloadPreservesStars()
        {
            var saveMgr = CreateMockSave();
            var mastery = Track(new GameObject("MasteryMgr")).AddComponent<RecipeMasteryManager>();
            InvokeLifecycle(mastery, "Awake");
            mastery.LoadFromSaveData(saveMgr.CurrentSave);

            // Duplicate token must be ignored
            Assert.IsTrue(mastery.RecordSuccessfulServing("rec_cazuela", "tok_1"));
            Assert.IsFalse(mastery.RecordSuccessfulServing("rec_cazuela", "tok_1"));
            Assert.AreEqual(1, mastery.GetServings("rec_cazuela"));
            Assert.AreEqual(0, mastery.GetStars("rec_cazuela"));

            // Progress through thresholds: 3->1, 8->2, 15->3, 25->4, 40->5, and cap at 5
            for (int i = 2; i <= 45; i++)
            {
                Assert.IsTrue(mastery.RecordSuccessfulServing("rec_cazuela", "tok_" + i));
            }
            Assert.AreEqual(45, mastery.GetServings("rec_cazuela"));
            Assert.AreEqual(5, mastery.GetStars("rec_cazuela"));
            Assert.IsTrue(mastery.IsRecipeMastered("rec_cazuela"));

            // Simulate reload into a fresh RecipeMasteryManager instance
            var persisted = saveMgr.CurrentSave;
            mastery.PopulateSaveData(persisted);
            UnityEngine.Object.DestroyImmediate(mastery.gameObject);
            SetStaticInstance(typeof(RecipeMasteryManager), null);

            var reloaded = Track(new GameObject("MasteryMgr_Reloaded")).AddComponent<RecipeMasteryManager>();
            InvokeLifecycle(reloaded, "Awake");
            reloaded.LoadFromSaveData(persisted);

            Assert.AreEqual(45, reloaded.GetServings("rec_cazuela"));
            Assert.AreEqual(5, reloaded.GetStars("rec_cazuela"));
            Assert.AreEqual(5, reloaded.GetTotalMasteryStars());
        }

        [Test]
        public void T2_BurntDish_CannotBeCollectedOrGrantMastery()
        {
            var saveMgr = CreateMockSave();
            var inv = Track(new GameObject("Inv")).AddComponent<InventoryManager>();
            InvokeLifecycle(inv, "Awake");
            var recipes = Track(new GameObject("Recipes")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipes, "Awake");
            var mastery = Track(new GameObject("Mastery")).AddComponent<RecipeMasteryManager>();
            InvokeLifecycle(mastery, "Awake");
            mastery.LoadFromSaveData(saveMgr.CurrentSave);

            var ing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = "ing_test_burn";
            ing.ingredientName = "Ing Test";
            ing.buyPrice = 10;

            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_burn";
            recipe.recipeName = "Receta Quemada";
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 1f;
            recipe.canSpoilOnStation = true;
            recipe.collectionGraceSeconds = 1f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };
            recipes.allRecipes.Add(recipe);
            recipes.UnlockRecipe(recipe.recipeID);

            inv.AddItem(ing.ingredientID, 1);

            var station = Track(new GameObject("Station")).AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            var actor = Track(new GameObject("Actor")).AddComponent<KitchenActor>();

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            FieldInfo nextPrepTimeField = typeof(CookingStation).GetField("nextPrepTime", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(nextPrepTimeField, "No se encontró CookingStation.nextPrepTime");
            const int maxPrepIterations = 50;
            for (int iter = 0; iter < maxPrepIterations && station.PreparationStep < station.PreparationStepCount; iter++)
            {
                nextPrepTimeField.SetValue(station, -1f);
                station.AdvancePreparation(station.PreparationStep);
            }
            if (station.PreparationStep < station.PreparationStepCount)
            {
                Assert.Fail($"La preparación en CookingStation no terminó tras {maxPrepIterations} iteraciones (PreparationStep={station.PreparationStep}/{station.PreparationStepCount}).");
            }
            Assert.IsTrue(station.CommitCooking(actor));

            // Advance past cook time + grace period so it burns
            station.AdvanceSuspendedTime(10f);
            Assert.AreEqual(StationState.Burnt, station.currentState);
            Assert.IsFalse(station.ReservePickup(actor));
            Assert.IsNull(station.TakeFinishedDish(actor));

            // Even if a burnt dish existed, RecordKitchenBatch must not credit it
            var burntDish = Track(new GameObject("BurntDish")).AddComponent<DishInstance>();
            burntDish.Setup(recipe);
            burntDish.isCooked = false;
            recipes.RecordKitchenBatch(burntDish);
            Assert.AreEqual(0, recipes.GetCompletedBatches(recipe.recipeID));
            Assert.AreEqual(0, mastery.GetServings(recipe.recipeID));
            Assert.AreEqual(0, mastery.GetStars(recipe.recipeID));
        }

        [Test]
        public void T3_ClientMenu_HidesApplianceRecipesWithoutAppliance_AndShowsWhenPlaced()
        {
            CreateMockSave();
            var recipes = Track(new GameObject("Recipes")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipes, "Awake");

            var ing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = "ing_menu_base";
            ing.ingredientName = "Base";
            ing.buyPrice = 5;

            RecipeSO MakeDish(string id, StationType stationType)
            {
                var r = Track(ScriptableObject.CreateInstance<RecipeSO>());
                r.recipeID = id;
                r.recipeName = id;
                r.requiredStation = stationType;
                r.sellPrice = 50;
                r.cookTimeSeconds = 2f;
                r.requiredIngredients = new List<IngredientRequirement>
                {
                    new IngredientRequirement { ingredient = ing, amount = 1 }
                };
                recipes.allRecipes.Add(r);
                recipes.UnlockRecipe(id);
                return r;
            }

            var rCocina = MakeDish("rec_cocina_test", StationType.Cocina);
            var rCafe = MakeDish("rec_cafe", StationType.Cafetera);
            var rTe = MakeDish("rec_te", StationType.Hervidor);
            var rTostadas = MakeDish("rec_tostadas", StationType.Tostadora);
            var rJugo = MakeDish("rec_bebida_frutilla", StationType.Juguera);

            var cocina = Track(new GameObject("CocinaStation")).AddComponent<CookingStation>();
            cocina.stationType = StationType.Cocina;
            InvokeLifecycle(cocina, "OnEnable");

            // Without appliances, only cocina recipe is orderable; coffee, tea, toast, juice are hidden
            var menu = recipes.GetAvailableMenuRecipes();
            Assert.IsTrue(menu.Contains(rCocina));
            Assert.IsFalse(menu.Contains(rCafe));
            Assert.IsFalse(menu.Contains(rTe));
            Assert.IsFalse(menu.Contains(rTostadas));
            Assert.IsFalse(menu.Contains(rJugo));

            // Place Cafetera appliance + CraftingStation -> rec_cafe becomes orderable, others stay hidden
            var craftMgr = Track(new GameObject("CraftingMgr")).AddComponent<CraftingManager>();
            SetStaticInstance(typeof(CraftingManager), craftMgr);
            var craftCafe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            craftCafe.craftID = "craft_cafe";
            craftCafe.recipeName = "Café";
            craftCafe.requiredStation = CraftingStationType.Cafetera;
            craftCafe.availableInRecipeBook = true;
            craftCafe.outputKind = CraftOutputKind.PreparedDish;
            craftCafe.resultDish = rCafe;
            craftCafe.resultAmount = 1;
            craftCafe.requiredPlayerLevel = 1;
            craftCafe.craftTimeSeconds = 2f;
            craftCafe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };
            craftMgr.allCraftRecipes.Add(craftCafe);

            var cafGo = Track(new GameObject("CafeteraStation"));
            var craftStation = cafGo.AddComponent<CraftingStation>();
            craftStation.stationType = CraftingStationType.Cafetera;
            var appliance = ApplianceWorkstation.Ensure(craftStation);
            InvokeLifecycle(appliance, "OnEnable");

            var menuWithCafetera = recipes.GetAvailableMenuRecipes();
            Assert.IsTrue(menuWithCafetera.Contains(rCocina));
            Assert.IsTrue(menuWithCafetera.Contains(rCafe));
            Assert.IsFalse(menuWithCafetera.Contains(rTe));
            Assert.IsFalse(menuWithCafetera.Contains(rTostadas));
            Assert.IsFalse(menuWithCafetera.Contains(rJugo));
        }

        [Test]
        public void T4_VendorRecipePurchase_UnlocksWithoutRecipeManagerAndBlocksDoubleCharge()
        {
            var saveMgr = CreateMockSave(coins: 500, level: 5);
            var economy = Track(new GameObject("Economy")).AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            economy.RestoreCoinsSnapshot(saveMgr.CurrentSave.coins);

            var vendorData = Track(ScriptableObject.CreateInstance<VendorSO>());
            vendorData.vendorID = "vendor_test_recipes";
            var entry = new VendorItemEntry
            {
                itemID = "rec_cafe",
                displayName = "Receta de Café",
                buyPrice = 100,
                maxStock = 1,
                isInventoryItem = false
            };
            vendorData.catalog = new List<VendorItemEntry> { entry };

            var vendor = Track(new GameObject("Vendor")).AddComponent<VendorController>();
            vendor.vendorData = vendorData;
            vendor.InitializeStockIfNeeded();

            // RecipeManager.Instance is null (e.g. village scene)
            Assert.IsNull(RecipeManager.Instance);
            Assert.IsTrue(vendor.IsCatalogEntryPurchasable(entry));
            Assert.IsTrue(vendor.TryPurchaseItem(entry, 1));

            // Charged once and persisted in SaveData.unlockedRecipes
            Assert.AreEqual(400, economy.Coins);
            Assert.IsTrue(saveMgr.CurrentSave.unlockedRecipes.Contains("rec_cafe"));

            // Cannot be purchased a second time even if stock were restored
            Assert.IsFalse(vendor.IsCatalogEntryPurchasable(entry));
            Assert.IsFalse(vendor.TryPurchaseItem(entry, 1));
            Assert.AreEqual(400, economy.Coins);
        }

        [Test]
        public void T5_RetroactiveMasteryQuests_SyncFromSaveBeforeMasteryHydration()
        {
            var saveMgr = CreateMockSave(coins: 100, level: 5);
            saveMgr.CurrentSave.recipeMastery.Add(new RecipeMasteryEntry
            {
                recipeID = "rec_completo",
                successfulServings = 15, // 3 stars
                masteryStars = 3
            });
            saveMgr.CurrentSave.recipeMastery.Add(new RecipeMasteryEntry
            {
                recipeID = "rec_cazuela",
                successfulServings = 40, // 5 stars (mastered)
                masteryStars = 5
            });

            // Notice RecipeMasteryManager has NOT been hydrated yet
            var questMgr = Track(new GameObject("QuestMgr")).AddComponent<QuestManager>();
            InvokeLifecycle(questMgr, "Awake");

            QuestSO MakeQuest(string id, QuestType type, string targetID, int req)
            {
                var q = Track(ScriptableObject.CreateInstance<QuestSO>());
                q.questID = id;
                q.title = id;
                q.questType = type;
                q.targetID = targetID;
                q.requiredAmount = req;
                return q;
            }

            var qTotal = new ActiveQuest
            {
                questData = MakeQuest("q_total", QuestType.ReachTotalMasteryStars, "", 8),
                isAccepted = true
            };
            var qRecipeStars = new ActiveQuest
            {
                questData = MakeQuest("q_stars", QuestType.ReachRecipeStars, "rec_completo", 3),
                isAccepted = true
            };
            var qMasterSpecific = new ActiveQuest
            {
                questData = MakeQuest("q_master_one", QuestType.MasterRecipe, "rec_cazuela", 1),
                isAccepted = true
            };
            var qMasterAny = new ActiveQuest
            {
                questData = MakeQuest("q_master_any", QuestType.MasterRecipe, "", 1),
                isAccepted = true
            };

            questMgr.activeQuests.AddRange(new[] { qTotal, qRecipeStars, qMasterSpecific, qMasterAny });
            InvokeLifecycle(questMgr, "SyncOneTimeQuestProgress");

            Assert.AreEqual(8, qTotal.currentProgress);
            Assert.AreEqual(3, qRecipeStars.currentProgress);
            Assert.AreEqual(1, qMasterSpecific.currentProgress);
            Assert.AreEqual(1, qMasterAny.currentProgress);
        }

        [Test]
        public void T6_HUDMasteryButton_FirstClickOpensModalWithoutClosing()
        {
            CreateMockSave();
            var recipes = Track(new GameObject("Recipes")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipes, "Awake");
            var mastery = Track(new GameObject("Mastery")).AddComponent<RecipeMasteryManager>();
            InvokeLifecycle(mastery, "Awake");

            var canvasGo = Track(new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var btnGo = Track(new GameObject("MasteryBtn", typeof(RectTransform), typeof(Image), typeof(Button)));
            btnGo.transform.SetParent(canvasGo.transform, false);
            var btn = btnGo.GetComponent<Button>();

            var hud = canvasGo.AddComponent<HUDController>();
            hud.masteryButton = btn;
            InvokeLifecycle(hud, "Start");

            Assert.IsNull(RecipeMasteryUI.Instance);

            // First click creates and opens the modal (must stay open!)
            btn.onClick.Invoke();
            Assert.IsNotNull(RecipeMasteryUI.Instance);
            Track(RecipeMasteryUI.Instance.gameObject);
            Assert.IsTrue(RecipeMasteryUI.Instance.IsOpen, "First click on MAESTRÍA must leave the modal open");
            InvokeLifecycle(RecipeMasteryUI.Instance, "Start");
            Assert.IsTrue(RecipeMasteryUI.Instance.IsOpen, "Start corre un frame después y no debe cerrarla");

            // Second click toggles it closed
            btn.onClick.Invoke();
            Assert.IsFalse(RecipeMasteryUI.Instance.IsOpen, "Second click on MAESTRÍA must close the modal");
        }
    }
}
#endif
