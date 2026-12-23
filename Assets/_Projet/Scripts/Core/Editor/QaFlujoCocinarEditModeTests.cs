#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    [Category("QA_FLUJO_COCINAR")]
    public class QaFlujoCocinarEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            ResetSingletons();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = originalTimeScale;
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
            ResetSingletons();
        }

        private GameObject CreateGO(string name, params Type[] components)
        {
            var go = new GameObject(name, components);
            createdObjects.Add(go);
            return go;
        }

        private T CreateSO<T>() where T : ScriptableObject
        {
            var so = ScriptableObject.CreateInstance<T>();
            createdObjects.Add(so);
            return so;
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"Method '{methodName}' not found on {target.GetType().Name}");
            method.Invoke(target, args);
        }

        private static T GetField<T>(object target, string fieldName)
        {
            var field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"Field '{fieldName}' not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"Static field '{fieldName}' not found on {type.Name}");
            field.SetValue(null, value);
        }

        private static void ResetSingletons()
        {
            SetStaticField(typeof(InventoryManager), "<Instance>k__BackingField", null);
            SetStaticField(typeof(RecipeManager), "_instance", null);
            SetStaticField(typeof(DeliveryCounter), "<Instance>k__BackingField", null);
            SetStaticField(typeof(CookStationUI), "_instance", null);
            CookingStation.allActiveStations.Clear();
            KitchenActor.ActiveActors.Clear();
        }

        private (InventoryManager inv, RecipeManager recMgr, KitchenActor actor) SetupManagersAndActor()
        {
            var invGO = CreateGO("InventoryManager");
            var inv = invGO.AddComponent<InventoryManager>();
            InvokeMethod(inv, "Awake");
            SetField(inv, "hydratedFromSave", true);

            var recGO = CreateGO("RecipeManager");
            var recMgr = recGO.AddComponent<RecipeManager>();
            InvokeMethod(recMgr, "Awake");

            var actorGO = CreateGO("KitchenActor");
            var actor = actorGO.AddComponent<KitchenActor>();
            InvokeMethod(actor, "Awake");
            InvokeMethod(actor, "OnEnable");

            return (inv, recMgr, actor);
        }

        private (IngredientSO ing, RecipeSO recipe) CreateTestRecipe(
            string recipeId,
            string ingId,
            int amount = 2,
            float cookSeconds = 5f,
            bool canSpoil = true,
            float graceSeconds = 10f)
        {
            var ing = CreateSO<IngredientSO>();
            ing.ingredientID = ingId;
            ing.ingredientName = "Ingrediente " + ingId;

            var recipe = CreateSO<RecipeSO>();
            recipe.recipeID = recipeId;
            recipe.recipeName = "Plato " + recipeId;
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = cookSeconds;
            recipe.canSpoilOnStation = canSpoil;
            recipe.collectionGraceSeconds = graceSeconds;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = amount }
            };
            recipe.requiredToolIDs = new List<string>();
            return (ing, recipe);
        }

        private static void UnlockRecipe(RecipeManager recMgr, RecipeSO recipe)
        {
            var unlocked = GetField<HashSet<string>>(recMgr, "unlockedRecipeIDs");
            unlocked.Add(recipe.recipeID);
            if (!recMgr.allRecipes.Contains(recipe))
            {
                recMgr.allRecipes.Add(recipe);
            }
        }

        [Test]
        public void CookStart_DeductsIngredientsOnce_AndCancelDuringPrep_LeavesStockIntact()
        {
            var (inv, recMgr, actor) = SetupManagersAndActor();
            var (ing, recipe) = CreateTestRecipe("rec_qa_1", "ing_qa_1", amount: 2, cookSeconds: 5f);
            UnlockRecipe(recMgr, recipe);
            inv.AddItem(ing.ingredientID, 5);

            var stationGO = CreateGO("CookingStation");
            var station = stationGO.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            InvokeMethod(station, "OnEnable");

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            Assert.AreEqual(StationState.Preparing, station.currentState);
            Assert.AreEqual(5, inv.GetItemCount(ing.ingredientID), "No debe descontar ingredientes antes de confirmar la cocción.");

            station.ReleaseTask(actor);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.TaskOwner);
            Assert.AreEqual(5, inv.GetItemCount(ing.ingredientID), "Cancelar en preparación debe mantener el stock intacto.");

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetField(station, "nextPrepTime", -1f);
                station.AdvancePreparation(step);
            }

            Assert.IsTrue(station.CommitCooking(actor));
            Assert.AreEqual(StationState.Cooking, station.currentState);
            Assert.AreEqual(3, inv.GetItemCount(ing.ingredientID), "Debe descontar ingredientes una sola vez al iniciar cocción.");

            Assert.IsFalse(station.CommitCooking(actor), "Un segundo CommitCooking no debe ejecutarse ni descontar nuevamente.");
            Assert.AreEqual(3, inv.GetItemCount(ing.ingredientID));
        }

        [Test]
        public void Cooking_TransitionsCookingToReadyToBurnt_AndPauseStopsTime()
        {
            var (inv, recMgr, actor) = SetupManagersAndActor();
            var (ing, recipe) = CreateTestRecipe("rec_qa_2", "ing_qa_2", amount: 1, cookSeconds: 4f, canSpoil: true, graceSeconds: 6f);
            UnlockRecipe(recMgr, recipe);
            inv.AddItem(ing.ingredientID, 3);

            var stationGO = CreateGO("CookingStation");
            var station = stationGO.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            InvokeMethod(station, "OnEnable");

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetField(station, "nextPrepTime", -1f);
                station.AdvancePreparation(step);
            }
            Assert.IsTrue(station.CommitCooking(actor));

            Time.timeScale = 0f;
            float timerBeforePause = station.currentCookTimer;
            InvokeMethod(station, "Update");
            Assert.AreEqual(timerBeforePause, station.currentCookTimer, 0.0001f, "En pausa (timeScale = 0) el tiempo de cocción no debe avanzar.");
            Time.timeScale = 1f;

            station.AdvanceSuspendedTime(4f);
            Assert.AreEqual(StationState.DishReady, station.currentState, "Al cumplir cookTimeSeconds debe pasar a DishReady.");
            Assert.IsNotNull(station.finishedDish);

            station.AdvanceSuspendedTime(6f);
            Assert.AreEqual(StationState.Burnt, station.currentState, "Al agotar GraceSeconds debe pasar a Burnt.");
            Assert.IsFalse(station.finishedDish.isCooked);
        }

        [Test]
        public void TakeFinishedDish_MovesToActorOrCounter_WithoutDuplication()
        {
            var (inv, recMgr, actor) = SetupManagersAndActor();
            var (ing, recipe) = CreateTestRecipe("rec_qa_3", "ing_qa_3", amount: 1, cookSeconds: 3f, canSpoil: false);
            UnlockRecipe(recMgr, recipe);
            inv.AddItem(ing.ingredientID, 2);

            var counterGO = CreateGO("DeliveryCounter");
            var counter = counterGO.AddComponent<DeliveryCounter>();
            InvokeMethod(counter, "Awake");

            var stationGO = CreateGO("CookingStation");
            var station = stationGO.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            InvokeMethod(station, "OnEnable");

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetField(station, "nextPrepTime", -1f);
                station.AdvancePreparation(step);
            }
            Assert.IsTrue(station.CommitCooking(actor));
            station.AdvanceSuspendedTime(3f);
            Assert.AreEqual(StationState.DishReady, station.currentState);

            Assert.IsTrue(station.ReservePickup(actor));
            DishInstance taken = station.TakeFinishedDish(actor);
            Assert.IsNotNull(taken);
            createdObjects.Add(taken.gameObject);
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsNull(station.finishedDish);
            Assert.IsFalse(station.ReservePickup(actor), "No debe permitir una segunda recogida.");
            Assert.IsNull(station.TakeFinishedDish(actor), "No debe duplicar el plato.");

            Assert.IsTrue(counter.TryReserveKitchenSlot(actor));
            Assert.IsTrue(counter.DepositKitchenDish(actor, taken));
            Assert.AreEqual(1, counter.readyDishes.Count);
            Assert.IsFalse(counter.DepositKitchenDish(actor, taken), "No debe duplicar el mismo plato en el mostrador.");
            Assert.AreEqual(1, counter.readyDishes.Count);
        }

        [Test]
        public void TwoStationsCookingSimultaneously_DoNotMixStateOrTimers()
        {
            var (inv, recMgr, actor) = SetupManagersAndActor();
            var (ingA, recipeA) = CreateTestRecipe("rec_qa_4a", "ing_qa_4a", amount: 1, cookSeconds: 4f, canSpoil: false);
            var (ingB, recipeB) = CreateTestRecipe("rec_qa_4b", "ing_qa_4b", amount: 1, cookSeconds: 10f, canSpoil: false);
            UnlockRecipe(recMgr, recipeA);
            UnlockRecipe(recMgr, recipeB);
            inv.AddItem(ingA.ingredientID, 2);
            inv.AddItem(ingB.ingredientID, 2);

            var stationA = CreateGO("StationA").AddComponent<CookingStation>();
            stationA.stationType = StationType.Cocina;
            InvokeMethod(stationA, "OnEnable");

            var stationB = CreateGO("StationB").AddComponent<CookingStation>();
            stationB.stationType = StationType.Cocina;
            InvokeMethod(stationB, "OnEnable");

            Assert.IsTrue(stationA.ReservePreparation(actor, recipeA));
            stationA.ArriveForPreparation(actor);
            for (int step = 0; step < stationA.PreparationStepCount; step++)
            {
                SetField(stationA, "nextPrepTime", -1f);
                stationA.AdvancePreparation(step);
            }
            Assert.IsTrue(stationA.CommitCooking(actor));

            Assert.IsTrue(stationB.ReservePreparation(actor, recipeB));
            stationB.ArriveForPreparation(actor);
            for (int step = 0; step < stationB.PreparationStepCount; step++)
            {
                SetField(stationB, "nextPrepTime", -1f);
                stationB.AdvancePreparation(step);
            }
            Assert.IsTrue(stationB.CommitCooking(actor));

            stationA.AdvanceSuspendedTime(4f);
            Assert.AreEqual(StationState.DishReady, stationA.currentState);
            Assert.AreSame(recipeA, stationA.currentRecipe);

            Assert.AreEqual(StationState.Cooking, stationB.currentState);
            Assert.AreSame(recipeB, stationB.currentRecipe);
            Assert.AreEqual(0f, stationB.currentCookTimer, 0.0001f);
        }

        [Test]
        public void WalkingAwayOrCancellingActorWhileCooking_DoesNotLoseDish()
        {
            var (inv, recMgr, actor) = SetupManagersAndActor();
            var (ing, recipe) = CreateTestRecipe("rec_qa_5", "ing_qa_5", amount: 1, cookSeconds: 5f, canSpoil: false);
            UnlockRecipe(recMgr, recipe);
            inv.AddItem(ing.ingredientID, 2);

            var station = CreateGO("CookingStation").AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            InvokeMethod(station, "OnEnable");

            Assert.IsTrue(station.ReservePreparation(actor, recipe));
            station.ArriveForPreparation(actor);
            for (int step = 0; step < station.PreparationStepCount; step++)
            {
                SetField(station, "nextPrepTime", -1f);
                station.AdvancePreparation(step);
            }
            Assert.IsTrue(station.CommitCooking(actor));
            Assert.IsNull(station.TaskOwner, "Mientras cocina, la estación no depende del actor.");

            actor.CancelTask();
            Assert.AreEqual(StationState.Cooking, station.currentState);
            Assert.AreSame(recipe, station.currentRecipe);

            station.AdvanceSuspendedTime(5f);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.finishedDish);

            actor.CancelTask();
            Assert.AreEqual(StationState.DishReady, station.currentState);
            Assert.IsNotNull(station.finishedDish);
        }

        [Test]
        public void CookStationUI_MobileView_DoesNotCoverCloseButton_AndAllTextsAtLeast14Pt()
        {
            var (_, recMgr, _) = SetupManagersAndActor();
            var (_, recipe) = CreateTestRecipe("rec_qa_6", "ing_qa_6", amount: 2, cookSeconds: 5f);
            UnlockRecipe(recMgr, recipe);

            var uiGO = CreateGO("CookStationUI");
            var ui = uiGO.AddComponent<CookStationUI>();
            InvokeMethod(ui, "Awake");
            InvokeMethod(ui, "BuildReferenceView");

            var view = GetField<GameObject>(ui, "view");
            createdObjects.Add(view);
            var mobileRoot = GetField<RectTransform>(ui, "mobileRoot");
            var mobileViewport = GetField<RectTransform>(ui, "mobileViewport");
            var mobileTitle = GetField<Text>(ui, "mobileStationTitle");
            var mobileClose = GetField<Button>(ui, "mobileClose");

            Assert.IsNotNull(mobileRoot);
            Assert.IsNotNull(mobileClose);

            SetField(ui, "mobileWidth", 390f);
            SetField(ui, "mobileHeight", 844f);
            SetField(ui, "selectedRecipe", recipe);
            SetField(ui, "recipes", new List<RecipeSO> { recipe });
            InvokeMethod(ui, "LayoutMobileView");
            InvokeMethod(ui, "RefreshMobileContent");

            Assert.AreEqual(mobileRoot.childCount - 1, mobileClose.transform.GetSiblingIndex(),
                "El botón cerrar en móvil debe renderizarse encima de todos los demás elementos.");

            var closeRt = (RectTransform)mobileClose.transform;
            float closeLeft = closeRt.anchoredPosition.x;
            float closeBottom = closeRt.anchoredPosition.y - closeRt.sizeDelta.y;
            float titleRight = mobileTitle.rectTransform.anchoredPosition.x + mobileTitle.rectTransform.sizeDelta.x;
            float viewportTop = mobileViewport.anchoredPosition.y;

            Assert.LessOrEqual(titleRight, closeLeft, "El título no debe solapar el botón cerrar.");
            Assert.LessOrEqual(viewportTop, closeBottom, "El viewport de recetas no debe tapar el botón cerrar.");

            var allMobileTexts = mobileRoot.GetComponentsInChildren<Text>(true);
            Assert.IsNotEmpty(allMobileTexts);
            foreach (var txt in allMobileTexts)
            {
                Assert.GreaterOrEqual(txt.fontSize, 14, $"El texto '{txt.name}' en móvil tiene {txt.fontSize}pt (< 14pt).");
            }
        }
    }
}
#endif
