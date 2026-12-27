#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_NOCHE_CIUDAD")]
    public sealed class NocheCiudadEditModeTests
    {
        private Scene _previewScene;
        private Scene _restaurantScene;

        [TearDown]
        public void TearDown()
        {
            if (_previewScene.IsValid())
            {
                if (EditorSceneManager.IsPreviewScene(_previewScene))
                    EditorSceneManager.ClosePreviewScene(_previewScene);
                else if (_previewScene.isLoaded)
                    EditorSceneManager.CloseScene(_previewScene, true);
            }

            if (_restaurantScene.IsValid() && _restaurantScene.isLoaded)
                EditorSceneManager.CloseScene(_restaurantScene, true);
        }

        [Test]
        public void TinteFondo_A21h00Y22h05_EsIgualAlDeNoche_YAmanecerA05h30()
        {
            GameObject go = new GameObject("Test_DayNight_NightTint");
            try
            {
                DayNightVisualController ctrl = go.AddComponent<DayNightVisualController>();
                Color expectedNight = new Color(0.52f, 0.60f, 0.88f, 1f);
                AssertColorApprox(expectedNight, ctrl.nightBackgroundTint, 0.001f);
                AssertColorApprox(new Color(0.44f, 0.52f, 0.82f, 1f), ctrl.midnightBackgroundTint, 0.001f);

                ctrl.EvaluatePalette(21f, out _, out Color tint21);
                AssertColorApprox(ctrl.nightBackgroundTint, tint21, 0.001f);

                ctrl.EvaluatePalette(22f + 5f / 60f, out _, out Color tint2205);
                AssertColorApprox(ctrl.nightBackgroundTint, tint2205, 0.001f);

                ctrl.EvaluatePalette(5.5f, out _, out Color tintDawn);
                AssertColorApprox(ctrl.dawnBackgroundTint, tintDawn, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TinteFondo_A20h29_EsElDeAtardecer()
        {
            GameObject go = new GameObject("Test_DayNight_SunsetTint");
            try
            {
                DayNightVisualController ctrl = go.AddComponent<DayNightVisualController>();
                ctrl.EvaluatePalette(20f + 29f / 60f, out _, out Color tint2029);
                AssertColorApprox(ctrl.sunsetBackgroundTint, tint2029, 0.005f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CurvaCielo_NoCambioEn20h30_22h00_Y23h29()
        {
            GameObject go = new GameObject("Test_DayNight_SkyCurve");
            try
            {
                DayNightVisualController ctrl = go.AddComponent<DayNightVisualController>();
                float[] hours = { 20.5f, 22f, 23f + 29f / 60f };
                for (int i = 0; i < hours.Length; i++)
                {
                    float h = hours[i];
                    float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.NightStart, DayPhaseSchedule.DeepNightStart, h));
                    Color expectedSky = Color.Lerp(ctrl.sunsetSkyColor, ctrl.nightSkyColor, t);
                    ctrl.EvaluatePalette(h, out Color actualSky, out _);
                    AssertColorApprox(expectedSky, actualSky, 0.0005f);
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Vehiculo_ConSpriteNightQuedaBlancoPuro_YConSpriteDiaQuedaTenido()
        {
            GameObject ctrlGo = new GameObject("Test_DayNight_Vehiculo");
            GameObject vehNightGo = new GameObject("Vehiculo_Night");
            GameObject vehDayGo = new GameObject("Vehiculo_Day");
            Texture2D tex = new Texture2D(2, 2);
            Sprite spNight = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            spNight.name = "bus_costa_frente_0_night";
            Sprite spDay = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            spDay.name = "bus_costa_frente_0";

            try
            {
                DayNightVisualController ctrl = ctrlGo.AddComponent<DayNightVisualController>();
                typeof(DayNightVisualController).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ctrl, null);

                SpriteRenderer srNight = vehNightGo.AddComponent<SpriteRenderer>();
                srNight.sprite = spNight;
                TerminalVehiculoTinteNocturno tinteNight = vehNightGo.AddComponent<TerminalVehiculoTinteNocturno>();
                tinteNight.AplicarTinte(22f);
                AssertColorApprox(Color.white, srNight.color, 0.001f);

                SpriteRenderer srDay = vehDayGo.AddComponent<SpriteRenderer>();
                srDay.sprite = spDay;
                TerminalVehiculoTinteNocturno tinteDay = vehDayGo.AddComponent<TerminalVehiculoTinteNocturno>();
                tinteDay.AplicarTinte(22f);
                AssertColorApprox(ctrl.nightBackgroundTint, srDay.color, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(vehDayGo);
                Object.DestroyImmediate(vehNightGo);
                Object.DestroyImmediate(ctrlGo);
                Object.DestroyImmediate(spDay);
                Object.DestroyImmediate(spNight);
                Object.DestroyImmediate(tex);
            }
        }

        [Test]
        public void Tilemap_FueraDeRestauranteSeTine_YEn02RestaurantNo()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("NocheCiudadTilemaps");
            _previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            GameObject ctrlGo = new GameObject("Test_DayNight_Tilemap");
            SceneManager.MoveGameObjectToScene(ctrlGo, _previewScene);

            GameObject gridCity = new GameObject("Grid_Ciudad");
            SceneManager.MoveGameObjectToScene(gridCity, _previewScene);
            gridCity.AddComponent<Grid>();
            GameObject tmCityGo = new GameObject("Tilemap_GroundBase");
            tmCityGo.transform.SetParent(gridCity.transform, false);
            Tilemap tmCity = tmCityGo.AddComponent<Tilemap>();
            tmCityGo.AddComponent<TilemapRenderer>();

            const string restScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            _restaurantScene = EditorSceneManager.OpenScene(restScenePath, OpenSceneMode.Additive);
            // El restaurante no trae Tilemap propio: se agrega uno en memoria (la escena nunca se guarda).
            GameObject gridRest = new GameObject("Grid_Restaurante_Prueba");
            SceneManager.MoveGameObjectToScene(gridRest, _restaurantScene);
            gridRest.AddComponent<Grid>();
            GameObject tmRestGo = new GameObject("Tilemap_Restaurante_Prueba");
            tmRestGo.transform.SetParent(gridRest.transform, false);
            Tilemap tmRest = tmRestGo.AddComponent<Tilemap>();
            tmRestGo.AddComponent<TilemapRenderer>();
            Color restInitialColor = tmRest.color;

            try
            {
                DayNightVisualController ctrl = ctrlGo.AddComponent<DayNightVisualController>();
                ctrl.DiscoverTintableTilemaps();
                ctrl.UpdateDayNightVisuals(true, 22f);

                AssertColorApprox(ctrl.nightBackgroundTint, tmCity.color, 0.001f);
                AssertColorApprox(restInitialColor, tmRest.color, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(ctrlGo);
                Object.DestroyImmediate(gridCity);
            }
        }

        [Test]
        public void SpriteRendererFijoSinNocheSeTine_ConNocheCambiaSprite_YExcluyeProtegidos()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("NocheCiudadSprites");
            _previewScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);

            GameObject ctrlGo = new GameObject("Test_DayNight_StaticSprites");
            SceneManager.MoveGameObjectToScene(ctrlGo, _previewScene);

            GameObject staticGo = new GameObject("PasoCebra_Test");
            SceneManager.MoveGameObjectToScene(staticGo, _previewScene);
            SpriteRenderer staticSr = staticGo.AddComponent<SpriteRenderer>();

            GameObject facadeGo = new GameObject("POI_Casa_Test");
            SceneManager.MoveGameObjectToScene(facadeGo, _previewScene);
            SpriteRenderer facadeSr = facadeGo.AddComponent<SpriteRenderer>();
            Texture2D tex = new Texture2D(2, 2);
            Sprite daySp = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            Sprite nightSp = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            facadeSr.sprite = daySp;
            WindowLightController wlc = facadeGo.AddComponent<WindowLightController>();
            wlc.dayFacade = daySp;
            wlc.nightLitFacade = nightSp;
            wlc.forceLit = true;

            GameObject memorialGo = new GameObject("Memorial_Plaza_Reviewed_Override");
            SceneManager.MoveGameObjectToScene(memorialGo, _previewScene);
            SpriteRenderer memorialSr = memorialGo.AddComponent<SpriteRenderer>();

            GameObject torreGo = new GameObject("Landmark_Torre_Bauer");
            SceneManager.MoveGameObjectToScene(torreGo, _previewScene);
            SpriteRenderer torreSr = torreGo.AddComponent<SpriteRenderer>();

            GameObject haloGo = new GameObject("NightGlow_Test");
            SceneManager.MoveGameObjectToScene(haloGo, _previewScene);
            SpriteRenderer haloSr = haloGo.AddComponent<SpriteRenderer>();

            GameObject npcGo = new GameObject("NPC_Test");
            SceneManager.MoveGameObjectToScene(npcGo, _previewScene);
            SpriteRenderer npcSr = npcGo.AddComponent<SpriteRenderer>();
            npcGo.AddComponent<NPCController>();

            try
            {
                DayNightVisualController ctrl = ctrlGo.AddComponent<DayNightVisualController>();
                ctrl.DiscoverFacades();
                ctrl.DiscoverTintableStaticRenderers();
                ctrl.UpdateDayNightVisuals(true, 22f);
                wlc.UpdateFacadeState(22f);

                AssertColorApprox(ctrl.nightBackgroundTint, staticSr.color, 0.001f);
                Assert.AreEqual(nightSp, facadeSr.sprite);
                AssertColorApprox(Color.white, facadeSr.color, 0.001f);
                AssertColorApprox(Color.white, memorialSr.color, 0.001f);
                AssertColorApprox(Color.white, torreSr.color, 0.001f);
                AssertColorApprox(Color.white, haloSr.color, 0.001f);
                AssertColorApprox(Color.white, npcSr.color, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(daySp);
                Object.DestroyImmediate(nightSp);
                Object.DestroyImmediate(tex);
            }
        }

        private static void AssertColorApprox(Color expected, Color actual, float tol)
        {
            Assert.AreEqual(expected.r, actual.r, tol, $"R esperado {expected.r} != {actual.r}");
            Assert.AreEqual(expected.g, actual.g, tol, $"G esperado {expected.g} != {actual.g}");
            Assert.AreEqual(expected.b, actual.b, tol, $"B esperado {expected.b} != {actual.b}");
            Assert.AreEqual(expected.a, actual.a, tol, $"A esperado {expected.a} != {actual.a}");
        }
    }
}
#endif
