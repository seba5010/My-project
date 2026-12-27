#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public sealed class UiCocinaHudFixEditModeTests
    {
        private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private GameObject root;

        [SetUp] public void SetUp() => root = new GameObject("KitchenHudTest", typeof(RectTransform));
        [TearDown] public void TearDown() => Object.DestroyImmediate(root);

        private GameObject Child(string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(root.transform, false);
            return child;
        }

        private static void Set(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, Instance);
            Assert.IsNotNull(field, $"Field '{name}' not found on {target.GetType().Name}");
            field.SetValue(target, value);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AvailabilityMatchesManualStepCooldown(bool appliance)
        {
            root.SetActive(false);
            IProductionFeedback station = appliance
                ? (IProductionFeedback)root.AddComponent<ApplianceWorkstation>()
                : root.AddComponent<CookingStation>();
            Set(station, appliance ? "state" : "currentState", StationState.Preparing);
            string timer = appliance ? "nextStepTime" : "nextPrepTime";
            Set(station, timer, -1f);
            Assert.IsFalse(station.CanAdvancePreparation);
            Set(station, "<IsPreparingAtStation>k__BackingField", true);
            Set(station, timer, float.MaxValue);
            Assert.IsFalse(station.CanAdvancePreparation);
            station.AdvancePreparation(0);
            Assert.AreEqual(0, station.PreparationStep);
            Set(station, timer, -1f);
            Assert.IsTrue(station.CanAdvancePreparation);
            station.AdvancePreparation(0);
            Assert.AreEqual(1, station.PreparationStep);
            Assert.IsFalse(station.CanAdvancePreparation);
        }

        [Test]
        public void FocusLinksRecipeAndStartWithoutLeavingPanel()
        {
            var tile = Child("Recipe_a").AddComponent<Button>();
            Child("RecipeBlocked_b").AddComponent<Button>();
            var start = Child("StartRecipe").AddComponent<Button>();
            var bind = typeof(UIInputFocusGuard).GetMethod("BindKitchenButtons", Static);
            Assert.IsNotNull(bind, "UIInputFocusGuard.BindKitchenButtons method not found");
            Assert.AreSame(tile, bind.Invoke(null, new object[] { root.transform, tile.name, start }));
            Assert.AreSame(start, tile.FindSelectableOnUp());
            Assert.AreSame(tile, start.FindSelectableOnDown());
            Assert.AreSame(start, tile.FindSelectableOnRight());
        }

        [Test]
        public void CloseReservesRestOfFrame()
        {
            var frame = typeof(UIInputFocusGuard).GetField("kitchenClosedFrame", Static);
            Assert.IsNotNull(frame, "UIInputFocusGuard.kitchenClosedFrame field not found");
            object previous = frame.GetValue(null);
            try
            {
                var ui = root.AddComponent<CookStationUI>();
                Set(ui, "view", Child("Book"));
                ui.Close();
                Set(ui, "view", null);
                Assert.AreEqual(Time.frameCount, frame.GetValue(null));
                var kitchenBlocksInputProp = typeof(UIInputFocusGuard).GetProperty("KitchenBlocksInput", Static);
                Assert.IsNotNull(kitchenBlocksInputProp, "UIInputFocusGuard.KitchenBlocksInput property not found");
                Assert.IsTrue((bool)kitchenBlocksInputProp.GetValue(null));
            }
            finally { frame.SetValue(null, previous); }
        }

        [Test]
        public void FifthIngredientFitsInsideScrollableContent()
        {
            int row = (int)typeof(CookStationUI).GetField("IngredientRowHeight", Static).GetRawConstantValue();
            int height = (int)typeof(CookStationUI).GetMethod("IngredientContentHeight", Static).Invoke(null, new object[] { 5 });
            Assert.Greater(height, 4 * row);
            Assert.GreaterOrEqual(height, 5 * row);
        }

        [Test]
        public void ThawCountdownRefreshesAtDeadline()
        {
            var ui = root.AddComponent<CookStationUI>();
            var text = Child("Time").AddComponent<Text>();
            var thawLabelsField = typeof(CookStationUI).GetField("thawLabels", Instance);
            Assert.IsNotNull(thawLabelsField, "CookStationUI.thawLabels field not found");
            var labels = (Dictionary<Text, long>)thawLabelsField.GetValue(ui);
            labels.Add(text, 100);
            var thawDeadlinesField = typeof(CookStationUI).GetField("thawDeadlines", Instance);
            Assert.IsNotNull(thawDeadlinesField, "CookStationUI.thawDeadlines field not found");
            var deadlines = (Dictionary<RecipeSO, long>)thawDeadlinesField.GetValue(ui);
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            try
            {
                deadlines.Add(recipe, 100L);
                var tick = typeof(CookStationUI).GetMethod("TickColdView", Instance);
                Assert.IsNotNull(tick, "CookStationUI.TickColdView method not found");
                var pending = typeof(CookStationUI).GetField("refreshPending", Instance);
                Assert.IsNotNull(pending, "CookStationUI.refreshPending field not found");
                tick.Invoke(ui, new object[] { 99L });
                Assert.AreEqual("1 s", text.text);
                Assert.IsFalse((bool)pending.GetValue(ui));
                tick.Invoke(ui, new object[] { 100L });
                Assert.IsTrue((bool)pending.GetValue(ui));
            }
            finally { Object.DestroyImmediate(recipe); }
        }

        [Test]
        public void DiscardRequiresConfirmationAndKeepsChilledPortion()
        {
            using var scope = new EditModeStaticScope(typeof(PreservationManager), typeof(SaveManager));
            var host = Child("Managers");
            host.SetActive(false);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            var cold = host.AddComponent<PreservationManager>();
            EditModeStaticScope.InstanceField(typeof(PreservationManager)).SetValue(null, cold);
            var dishes = new List<StoredPreparedDishEntry> {
                new StoredPreparedDishEntry { preservationState = PreparedDishState.Expired },
                new StoredPreparedDishEntry { preservationState = PreparedDishState.Chilled, expiresAtTimestampSeconds = long.MaxValue }
            };
            Set(cold, "storedDishes", dishes);
            var ui = root.AddComponent<CookStationUI>();
            Set(ui, "ingredients", Child("Left").transform);
            Set(ui, "recipeDetail", Child("Right").transform);
            Set(ui, "clock", Child("Clock").AddComponent<Text>());
            Set(ui, "start", Child("Start").AddComponent<Button>());
            Set(ui, "startLabel", Child("Label").AddComponent<Text>());
            Set(ui, "dishImage", Child("Dish").AddComponent<Image>());
            Set(ui, "expiredCount", 1);
            var discard = typeof(CookStationUI).GetMethod("DiscardExpired", Instance);
            discard.Invoke(ui, null);
            Assert.AreEqual(2, dishes.Count);
            root.transform.Find("Left/DiscardExpired").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, dishes.Count);
            Assert.AreEqual(PreparedDishState.Chilled, dishes[0].preservationState);
        }

        [Test]
        public void PauseReserveCoversButtonAndSafeInset()
        {
            var pause = root.AddComponent<PauseMenuUI>();
            var buildUIMethod = typeof(PauseMenuUI).GetMethod("BuildUI", Instance);
            Assert.IsNotNull(buildUIMethod, "PauseMenuUI.BuildUI method not found");
            buildUIMethod.Invoke(pause, null);
            var button = (RectTransform)root.transform.Find("PauseCanvas/PauseSafeArea/PauseButton");
            Assert.IsNotNull(button.parent.GetComponent<SafeAreaFitter>());
            var pauseReservePixelsMethod = typeof(PauseMenuUI).GetMethod("PauseReservePixels", Static);
            Assert.IsNotNull(pauseReservePixelsMethod, "PauseMenuUI.PauseReservePixels method not found");
            float reserve = (float)pauseReservePixelsMethod.Invoke(null, new object[] { 1f });
            Assert.GreaterOrEqual(reserve, button.sizeDelta.x - button.anchoredPosition.x);
        }
    }
}
#endif
