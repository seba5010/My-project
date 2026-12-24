#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Environment;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    [Category("QA_NOCHE_COCINA")]
    public sealed class NocheCocinaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData _mockData = new SaveData();
            public override SaveData CurrentSave
            {
                get => _mockData;
                set => _mockData = value;
            }
            public override SaveData SaveData => _mockData;
            public override void MarkDirty() { isSaveDirty = true; }
            public override void RequestSaveSoon(string motivo) { isSaveDirty = true; }
        }

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private SaveManager _previousSaveManager;
        private DayNightVisualController _previousDayNightController;

        [SetUp]
        public void SetUp()
        {
            _previousSaveManager = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            if (_previousSaveManager != null)
            {
                UnityEngine.Object.DestroyImmediate(_previousSaveManager.gameObject);
                SetStaticField(typeof(SaveManager), "_instance", null);
            }

            _previousDayNightController = DayNightVisualController.Instance;
            if (_previousDayNightController != null)
            {
                UnityEngine.Object.DestroyImmediate(_previousDayNightController.gameObject);
                SetAutoPropertyBackingOrSetter(typeof(DayNightVisualController), "Instance", null);
            }

            var saveGo = Track(new GameObject("MockSaveManager"));
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = _createdObjects.Count - 1; i >= 0; i--)
                {
                    var obj = _createdObjects[i];
                    if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
                }
            }
            finally
            {
                _createdObjects.Clear();
                CookingStation.allActiveStations.Clear();
                SetStaticField(typeof(SaveManager), "_instance", null);
                SetAutoPropertyBackingOrSetter(typeof(DayNightVisualController), "Instance", null);
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) _createdObjects.Add(obj);
            return obj;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetAutoPropertyBackingOrSetter(Type type, string propName, object value)
        {
            var prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            var setter = prop?.GetSetMethod(true);
            if (setter != null) setter.Invoke(null, new[] { value });
        }

        private static MethodInfo FindMethodInHierarchy(Type type, string methodName, BindingFlags flags)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var m = t.GetMethod(methodName, flags | BindingFlags.DeclaredOnly);
                if (m != null) return m;
            }
            return null;
        }

        private static Material GetSharedUnlitMaterial()
        {
            var prop = typeof(DayNightVisualController).GetProperty(
                "SharedUnlitSpriteMaterial",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return prop?.GetValue(null) as Material;
        }

        [Test]
        public void CookingStation_EnsureCookingFX_AlwaysPlacesGlowStrictlyBehindStation_AndDoesNotDuplicate()
        {
            // Caso 1: SpriteRenderer en raíz con sortingOrder = 0 (R18 mobiliario >= 0)
            var stationGo = Track(new GameObject("Station_Root"));
            var rootSR = stationGo.AddComponent<SpriteRenderer>();
            rootSR.sortingOrder = 0;
            var station = stationGo.AddComponent<CookingStation>();
            station.currentState = StationState.Cooking;

            station.EnsureCookingFX();
            station.EnsureCookingFX();

            int fxCount = 0;
            for (int i = 0; i < stationGo.transform.childCount; i++)
            {
                if (stationGo.transform.GetChild(i).name == "Station_CookingFX") fxCount++;
            }
            Assert.AreEqual(1, fxCount, "No debe duplicar Station_CookingFX al reevaluar.");

            var fxSR = station.cookingFX.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(fxSR);
            Assert.AreEqual(-1, fxSR.sortingOrder, "El resplandor debe quedar exactamente en station.sortingOrder - 1.");
            Assert.Less(fxSR.sortingOrder, rootSR.sortingOrder);

            // Caso 2: Estación modular con root deshabilitado y KitchenVisual activo en sortingOrder = 3
            rootSR.enabled = false;
            var visualGo = new GameObject("KitchenVisual", typeof(SpriteRenderer));
            visualGo.transform.SetParent(stationGo.transform, false);
            var visualSR = visualGo.GetComponent<SpriteRenderer>();
            visualSR.sortingOrder = 3;

            // Simular un FX pre-existente mal calibrado por delante de la estación
            fxSR.sortingOrder = 10;
            station.EnsureCookingFX();

            Assert.AreEqual(2, fxSR.sortingOrder, "Debe usar el renderer activo (KitchenVisual) y fijar sortingOrder = 3 - 1 = 2.");
            Assert.Less(fxSR.sortingOrder, visualSR.sortingOrder);

            Material expectedUnlit = GetSharedUnlitMaterial();
            if (expectedUnlit != null)
            {
                Assert.AreSame(expectedUnlit, fxSR.sharedMaterial);
            }
        }

        [Test]
        public void CookingStation_SpawnCookingPhaseVisual_UsesUnlitMaterialAndRendersAboveStation()
        {
            var stationGo = Track(new GameObject("Station_CookFood"));
            var stationSR = stationGo.AddComponent<SpriteRenderer>();
            stationSR.sortingOrder = 2;
            var station = stationGo.AddComponent<CookingStation>();

            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.hideFlags = HideFlags.DontSave;
            recipe.recipeID = "test_cazuela";
            recipe.recipeName = "Cazuela Test";

            var spawnMethod = FindMethodInHierarchy(
                typeof(CookingStation),
                "SpawnCookingPhaseVisual",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(spawnMethod);
            spawnMethod.Invoke(station, new object[] { recipe });

            var foodField = typeof(CookingStation).GetField("cookingFoodVisualGO", BindingFlags.Instance | BindingFlags.NonPublic);
            var foodGo = foodField?.GetValue(station) as GameObject;
            Assert.IsNotNull(foodGo);

            var foodSR = foodGo.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(foodSR);
            Assert.Greater(foodSR.sortingOrder, stationSR.sortingOrder, "La comida en cocción debe renderizarse por encima de la estación.");

            Material expectedUnlit = GetSharedUnlitMaterial();
            if (expectedUnlit != null)
            {
                Assert.AreSame(expectedUnlit, foodSR.sharedMaterial, "La comida en cocción debe usar el material unlit compartido.");
            }
        }

        [Test]
        public void DayNightVisualController_DiscoverRestaurantNightProps_RemovesForbiddenStationHalos()
        {
            var cookingGo = Track(new GameObject("Test_CookingStation"));
            cookingGo.AddComponent<SpriteRenderer>();
            cookingGo.AddComponent<CookingStation>();
            new GameObject("LightHalo").transform.SetParent(cookingGo.transform, false);
            new GameObject("Station_NightEmber").transform.SetParent(cookingGo.transform, false);

            var craftingGo = Track(new GameObject("Test_CraftingStation"));
            craftingGo.AddComponent<SpriteRenderer>();
            craftingGo.AddComponent<CraftingStation>();
            new GameObject("LightHalo").transform.SetParent(craftingGo.transform, false);
            new GameObject("Station_NightEmber").transform.SetParent(craftingGo.transform, false);

            var controllerGo = Track(new GameObject("DayNightVisualController"));
            var controller = controllerGo.AddComponent<DayNightVisualController>();

            controller.DiscoverRestaurantNightProps();

            Assert.IsNull(cookingGo.transform.Find("LightHalo"), "R10: prohibido LightHalo en CookingStation.");
            Assert.IsNull(cookingGo.transform.Find("Station_NightEmber"), "R10: prohibido Station_NightEmber en CookingStation.");
            Assert.IsNull(craftingGo.transform.Find("LightHalo"), "R10: prohibido LightHalo en CraftingStation.");
            Assert.IsNull(craftingGo.transform.Find("Station_NightEmber"), "R10: prohibido Station_NightEmber en CraftingStation.");
        }

        [Test]
        public void DayNightVisualController_EntranceWarmLight_TurnsOffAtDay_OnAtNight_WithoutDuplicates()
        {
            var entranceGo = Track(new GameObject("Entrance_DoubleDoors"));
            var controllerGo = Track(new GameObject("DayNightVisualController"));
            var controller = controllerGo.AddComponent<DayNightVisualController>();

            controller.EnsureRestaurantAmbientLighting();
            controller.EnsureRestaurantAmbientLighting();

            int lightCount = 0;
            for (int i = 0; i < entranceGo.transform.childCount; i++)
            {
                if (entranceGo.transform.GetChild(i).name == "Entrance_WarmLight") lightCount++;
            }
            Assert.AreEqual(1, lightCount, "No debe crear Entrance_WarmLight dos veces al recargar.");

            Transform warmLight = entranceGo.transform.Find("Entrance_WarmLight");
            Assert.IsNotNull(warmLight);

            controller.UpdateDayNightVisuals(true, 12f);
            Assert.IsFalse(warmLight.gameObject.activeSelf, "La luz de entrada debe apagarse durante el día.");

            controller.UpdateDayNightVisuals(true, 22f);
            Assert.IsTrue(warmLight.gameObject.activeSelf, "La luz de entrada debe encenderse durante la noche.");

            controller.UpdateDayNightVisuals(true, 10f);
            Assert.IsFalse(warmLight.gameObject.activeSelf, "La luz de entrada debe volver a apagarse al llegar el día.");
        }

        [Test]
        public void DayNightVisualController_NightTint_DoesNotAffectUIOrCookingFood_AndDisablesLegacyOverlay()
        {
            var overlayGo = Track(new GameObject("DayNight_AmbientOverlay", typeof(RectTransform), typeof(Image)));
            var overlayImg = overlayGo.GetComponent<Image>();
            overlayImg.color = new Color(0f, 0f, 0.2f, 0.5f);
            overlayImg.raycastTarget = true;
            overlayImg.enabled = true;

            var uiGo = Track(new GameObject("HUD_Panel", typeof(RectTransform), typeof(Image)));
            var uiImg = uiGo.GetComponent<Image>();
            uiImg.color = Color.white;

            var bgRoot = Track(new GameObject("scenery_background"));
            var bgChild = new GameObject("SkyLayer", typeof(SpriteRenderer));
            bgChild.transform.SetParent(bgRoot.transform, false);
            var bgSR = bgChild.GetComponent<SpriteRenderer>();
            bgSR.color = Color.white;

            var stationGo = Track(new GameObject("Station_TintCheck", typeof(SpriteRenderer)));
            var station = stationGo.AddComponent<CookingStation>();
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.hideFlags = HideFlags.DontSave;
            recipe.recipeID = "test_pastel";
            recipe.recipeName = "Pastel Test";
            var spawnMethod = FindMethodInHierarchy(
                typeof(CookingStation),
                "SpawnCookingPhaseVisual",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            spawnMethod.Invoke(station, new object[] { recipe });
            var foodField = typeof(CookingStation).GetField("cookingFoodVisualGO", BindingFlags.Instance | BindingFlags.NonPublic);
            var foodSR = (foodField?.GetValue(station) as GameObject)?.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(foodSR);

            var controllerGo = Track(new GameObject("DayNightVisualController"));
            var controller = controllerGo.AddComponent<DayNightVisualController>();
            controller.EnsureAmbientOverlay();
            controller.DiscoverBackgroundRenderers();
            controller.ApplyGameplayVisibilityPolicy();
            controller.UpdateDayNightVisuals(true, 23f);

            Assert.IsFalse(overlayImg.enabled, "El overlay nocturno heredado debe permanecer deshabilitado.");
            Assert.IsFalse(overlayImg.raycastTarget, "El overlay heredado no debe bloquear raycasts.");
            Assert.AreEqual(Color.clear, overlayImg.color);
            Assert.AreEqual(Color.white, uiImg.color, "El tinte nocturno nunca debe aplicarse a la interfaz.");
            Assert.AreEqual(Color.white, foodSR.color, "El tinte nocturno nunca debe aplicarse a la comida en cocción.");
            Assert.AreNotEqual(Color.white, bgSR.color, "El fondo sí debe recibir el tinte nocturno.");
        }

        [Test]
        public void TimedLightProp_TurnsOffAtDay_AndDoesNotDuplicateHalo()
        {
            var propGo = Track(new GameObject("Table_Candle"));
            var propSR = propGo.AddComponent<SpriteRenderer>();
            propSR.sortingOrder = 4;
            var prop = propGo.AddComponent<TimedLightProp>();
            prop.turnOnHour = 19.5f;
            prop.turnOffHour = 6.5f;
            prop.lightColor = new Color(1f, 0.86f, 0.52f, 0.26f);

            prop.EnsureHalo();
            prop.EnsureHalo();

            int haloCount = 0;
            for (int i = 0; i < propGo.transform.childCount; i++)
            {
                if (propGo.transform.GetChild(i).name == "LightHalo") haloCount++;
            }
            Assert.AreEqual(1, haloCount, "No debe crear LightHalo duplicado.");
            Assert.IsNotNull(prop.haloChild);

            prop.UpdateLightState(21f);
            Assert.IsTrue(prop.haloChild.activeSelf, "La vela debe encenderse de noche.");

            prop.UpdateLightState(12f);
            Assert.IsFalse(prop.haloChild.activeSelf, "La vela debe apagarse al llegar el día.");
        }
    }
}
#endif
