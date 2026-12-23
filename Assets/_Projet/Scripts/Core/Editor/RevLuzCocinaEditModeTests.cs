#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Environment;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_REV_LUZ_COCINA")]
    public sealed class RevLuzCocinaEditModeTests
    {
        [Test]
        public void CookingStation_EnsureCookingFX_RendersBehindStation_OnSameSortingLayer()
        {
            GameObject stationGO = new GameObject("Test_Estacion_Cocina", typeof(SpriteRenderer), typeof(CookingStation));
            try
            {
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 2;

                var station = stationGO.GetComponent<CookingStation>();
                station.EnsureCookingFX();

                Transform fxTransform = stationGO.transform.Find("Station_CookingFX");
                Assert.IsNotNull(fxTransform, "Station_CookingFX debe existir.");

                var fxSR = fxTransform.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(fxSR);
                Assert.AreEqual(stationSR.sortingLayerID, fxSR.sortingLayerID);
                Assert.AreEqual(stationSR.sortingOrder - 1, fxSR.sortingOrder);
                Assert.LessOrEqual(fxSR.color.a, 0.45f);

                fxSR.sortingOrder = stationSR.sortingOrder + 4;
                fxSR.color = Color.white;
                station.EnsureCookingFX();
                Assert.AreEqual(stationSR.sortingOrder - 1, fxSR.sortingOrder);
                Assert.LessOrEqual(fxSR.color.a, 0.45f);
            }
            finally
            {
                Object.DestroyImmediate(stationGO);
            }
        }

        [Test]
        public void CookingStation_CookingFood_WithoutSocket_RendersAtLeastOrder9()
        {
            GameObject stationGO = new GameObject("Test_Cocina_SinSocket", typeof(SpriteRenderer), typeof(CookingStation));
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            try
            {
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 2;

                recipe.recipeID = "test_cazuela";
                recipe.recipeName = "Cazuela";

                var station = stationGO.GetComponent<CookingStation>();
                MethodInfo spawnMethod = typeof(CookingStation).GetMethod(
                    "SpawnCookingPhaseVisual",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(spawnMethod, "No se encontró SpawnCookingPhaseVisual.");

                spawnMethod.Invoke(station, new object[] { recipe });

                Transform foodTransform = stationGO.transform.Find("Cooking_Cazuela");
                Assert.IsNotNull(foodTransform, "Debe crearse el visual de cocción.");
                var foodSR = foodTransform.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(foodSR);
                Assert.AreEqual(stationSR.sortingLayerID, foodSR.sortingLayerID);
                Assert.GreaterOrEqual(foodSR.sortingOrder, 9, "La comida en cocción debe renderizarse nítida en orden >= 9.");
            }
            finally
            {
                Object.DestroyImmediate(recipe);
                Object.DestroyImmediate(stationGO);
            }
        }

        [Test]
        public void MicrowaveStation_RunningFX_EnforcedBehindStationAndSoftAlpha()
        {
            GameObject stationGO = new GameObject("Test_Microondas", typeof(SpriteRenderer));
            GameObject fxGO = new GameObject("RunningFX", typeof(SpriteRenderer));
            try
            {
                fxGO.transform.SetParent(stationGO.transform, false);
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 3;

                var fxSR = fxGO.GetComponent<SpriteRenderer>();
                fxSR.sortingOrder = 12;
                fxSR.color = Color.white;

                stationGO.SetActive(false);
                var microwave = stationGO.AddComponent<MicrowaveStation>();
                microwave.stationRenderer = stationSR;
                microwave.runningFX = fxGO;
                stationGO.SetActive(true);

                microwave.EnsureRunningFXBehindStation();

                Assert.AreEqual(stationSR.sortingLayerID, fxSR.sortingLayerID);
                Assert.AreEqual(stationSR.sortingOrder - 1, fxSR.sortingOrder);
                Assert.LessOrEqual(fxSR.color.a, 0.45f);
            }
            finally
            {
                Object.DestroyImmediate(stationGO);
            }
        }

        [Test]
        public void CraftingStation_ActiveFX_EnforcedBehindStationAndSoftAlpha()
        {
            GameObject stationGO = new GameObject("Test_Molino", typeof(SpriteRenderer));
            GameObject fxGO = new GameObject("ActiveFX", typeof(SpriteRenderer));
            try
            {
                fxGO.transform.SetParent(stationGO.transform, false);
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 4;

                var fxSR = fxGO.GetComponent<SpriteRenderer>();
                fxSR.sortingOrder = 15;
                fxSR.color = Color.white;

                stationGO.SetActive(false);
                var crafting = stationGO.AddComponent<CraftingStation>();
                crafting.stationRenderer = stationSR;
                crafting.activeFX = fxGO;
                stationGO.SetActive(true);

                crafting.EnsureActiveFXBehindStation();

                Assert.AreEqual(stationSR.sortingLayerID, fxSR.sortingLayerID);
                Assert.AreEqual(stationSR.sortingOrder - 1, fxSR.sortingOrder);
                Assert.LessOrEqual(fxSR.color.a, 0.45f);
            }
            finally
            {
                Object.DestroyImmediate(stationGO);
            }
        }

        [Test]
        public void DayNightVisualController_CleansNightEmbersAndHalos_FromAllKitchenStationsAndCounters()
        {
            GameObject controllerGO = new GameObject("Test_DayNight", typeof(DayNightVisualController));
            GameObject overlayGO = new GameObject("DayNight_AmbientOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            GameObject cookGO = new GameObject("Test_CookingStation", typeof(SpriteRenderer), typeof(CookingStation));
            GameObject craftingGO = new GameObject("Test_CraftingStation", typeof(SpriteRenderer), typeof(CraftingStation));
            GameObject counterGO = new GameObject("Test_WorkSurface", typeof(SpriteRenderer), typeof(KitchenWorkSurface));
            try
            {
                foreach (var parent in new[] { cookGO, craftingGO, counterGO })
                {
                    var ember = new GameObject("Station_NightEmber", typeof(SpriteRenderer));
                    ember.transform.SetParent(parent.transform, false);
                    var halo = new GameObject("LightHalo", typeof(SpriteRenderer));
                    halo.transform.SetParent(parent.transform, false);
                }

                var overlayImg = overlayGO.GetComponent<Image>();
                overlayImg.color = new Color(0f, 0f, 0.2f, 0.6f);
                overlayImg.raycastTarget = true;

                var controller = controllerGO.GetComponent<DayNightVisualController>();
                controller.ambientOverlayImage = overlayImg;
                controller.EnsureAmbientOverlay();
                controller.DiscoverRestaurantNightProps();

                Assert.AreEqual(0f, overlayImg.color.a);
                Assert.IsFalse(overlayImg.enabled);
                Assert.IsFalse(overlayImg.raycastTarget);

                foreach (var parent in new[] { cookGO, craftingGO, counterGO })
                {
                    Assert.IsNull(parent.transform.Find("Station_NightEmber"));
                    Assert.IsNull(parent.transform.Find("LightHalo"));
                }
            }
            finally
            {
                Object.DestroyImmediate(counterGO);
                Object.DestroyImmediate(craftingGO);
                Object.DestroyImmediate(cookGO);
                Object.DestroyImmediate(overlayGO);
                Object.DestroyImmediate(controllerGO);
            }
        }
    }
}
#endif
