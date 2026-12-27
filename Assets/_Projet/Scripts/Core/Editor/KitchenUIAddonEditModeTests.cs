using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UIEnhancement;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    [Category("VDC_KITCHEN_UI_ADDON")]
    public class KitchenUIAddonEditModeTests
    {
        private GameObject testRoot;
        private RectTransform artboard;

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("Test_CookStationUI_Root");
            var artboardGO = new GameObject("ReferenceComposition", typeof(RectTransform));
            artboardGO.transform.SetParent(testRoot.transform, false);
            artboard = (RectTransform)artboardGO.transform;
            artboard.sizeDelta = new Vector2(1350, 727);

            // Dummy DishPanel
            var dishPanel = new GameObject("DishPanel", typeof(RectTransform));
            dishPanel.transform.SetParent(artboard, false);
        }

        [TearDown]
        public void TearDown()
        {
            if (testRoot != null) Object.DestroyImmediate(testRoot);
        }

        [Test]
        public void Addon_Install_CreatesBackdropAndBannerWithoutBlockingRaycasts()
        {
            KitchenVisualOverlayAddon.Install(testRoot, artboard);
            var addon = testRoot.GetComponent<KitchenVisualOverlayAddon>();
            Assert.IsNotNull(addon, "KitchenVisualOverlayAddon should be attached to root.");

            var backdrop = artboard.Find("Addon_StationBackdrop");
            Assert.IsNotNull(backdrop, "Addon_StationBackdrop must exist as child of artboard.");
            var backdropImg = backdrop.GetComponent<Image>();
            Assert.IsNotNull(backdropImg);
            Assert.IsFalse(backdropImg.raycastTarget, "Backdrop must have raycastTarget=false to avoid blocking clicks.");

            var banner = testRoot.transform.Find("Addon_LiveOrders");
            Assert.IsNotNull(banner, "Addon_LiveOrders banner must exist.");
            var group = banner.GetComponent<CanvasGroup>();
            Assert.IsNotNull(group);
            Assert.IsFalse(group.blocksRaycasts, "Banner CanvasGroup must have blocksRaycasts=false.");
            Assert.IsFalse(banner.gameObject.activeSelf, "B1: Addon_LiveOrders must stay hidden on cooking screen.");
        }

        [Test]
        public void Addon_Show_AppliesStationThemeWithoutErrors()
        {
            KitchenVisualOverlayAddon.Install(testRoot, artboard);

            // Test 5 dedicated station types
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Cocina));
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Parrilla));
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Horno));
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Freidora));
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Cafetera));

            // Test fallback/generic station type (should safely handle null theme)
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.Congelador));
            Assert.DoesNotThrow(() => KitchenVisualOverlayAddon.Show(testRoot, StationType.None, "Microondas"));
        }

        [Test]
        public void StationThemeLookup_InfersCorrectStationFromTitle()
        {
            Assert.AreEqual(StationType.Parrilla, StationThemeLookup.InferFromTitle("Parrilla Rústica"));
            Assert.AreEqual(StationType.Freidora, StationThemeLookup.InferFromTitle("Freidora Doble"));
            Assert.AreEqual(StationType.Horno, StationThemeLookup.InferFromTitle("Horno de Piedra"));
            Assert.AreEqual(StationType.Cocina, StationThemeLookup.InferFromTitle("Cocina a Gas"));
            Assert.AreEqual(StationType.Cafetera, StationThemeLookup.InferFromTitle("Cafetera Express"));
            Assert.AreEqual(StationType.Microondas, StationThemeLookup.InferFromTitle("Microondas"));
            Assert.AreEqual(StationType.Congelador, StationThemeLookup.InferFromTitle("Congelador"));
            Assert.AreEqual(StationType.None, StationThemeLookup.InferFromTitle("Mesa Común"));
        }

        [Test]
        public void KitchenTimingReadOnly_CalculatesAccuratelyWithoutSideEffects()
        {
            var stationGO = new GameObject("Test_Station");
            var station = stationGO.AddComponent<CookingStation>();
            station.currentState = StationState.Cooking;
            station.totalCookTime = 20f;
            station.currentCookTimer = 5f;

            float remaining = KitchenTimingReadOnly.RemainingCook(station);
            float ratio = KitchenTimingReadOnly.CookRatio(station);

            Assert.AreEqual(15f, remaining, 0.001f);
            Assert.AreEqual(0.25f, ratio, 0.001f);

            Object.DestroyImmediate(stationGO);
        }

        [Test]
        public void AddonResources_SmokeCheck_AllSpritesResolve()
        {
            string[] keys = { "cocina", "parrilla", "horno", "freidora", "cafetera" };
            foreach (var k in keys)
            {
                var bg = Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Backgrounds/bg_" + k + "_scene");
                Assert.IsNotNull(bg, $"Background for {k} must be loadable from Resources.");
                var icon = Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Icons/icon_" + k);
                Assert.IsNotNull(icon, $"Icon for {k} must be loadable from Resources.");
            }
        }

        [Test]
        public void StationThemes_Presets_AreLoadedAndMatchStationType()
        {
            VillaDelChef.UIEnhancement.Editor.StationThemeCreator.CreateThemes();
            StationType[] stations = { StationType.Cocina, StationType.Parrilla, StationType.Horno, StationType.Freidora, StationType.Cafetera };
            foreach (var st in stations)
            {
                var preset = StationThemeLookup.Find(st);
                Assert.IsNotNull(preset, $"Preset for {st} should exist in Resources/VillaDelChef/UIEnhancement/Themes");
                Assert.AreEqual(st, preset.station);
                Assert.IsNotNull(preset.background, $"Background for {st} must be assigned in preset");
                Assert.IsNotNull(preset.icon, $"Icon for {st} must be assigned in preset");
            }
        }

        [Test]
        public void StationVFXObserver_TracksState_WithoutMutatingGameplay()
        {
            var stationGO = new GameObject("Test_Station_VFX");
            var station = stationGO.AddComponent<CookingStation>();
            var vfxGO = new GameObject("Test_Cooking_FX");
            vfxGO.transform.SetParent(stationGO.transform, false);
            station.cookingFX = vfxGO;

            var observer = stationGO.AddComponent<StationVFXObserver>();
            observer.cookingVFX = vfxGO;

            // In Idle, cookingVFX should be false
            station.currentState = StationState.Idle;
            observer.RefreshVFX();
            Assert.IsFalse(vfxGO.activeSelf, "Cooking VFX should be inactive in Idle state");

            // In Cooking, cookingVFX should be true
            station.currentState = StationState.Cooking;
            observer.RefreshVFX();
            Assert.IsTrue(vfxGO.activeSelf, "Cooking VFX should be active in Cooking state");

            // Timers and recipe should remain untouched
            Assert.AreEqual(0f, station.currentCookTimer);

            Object.DestroyImmediate(stationGO);
        }
    }
}
