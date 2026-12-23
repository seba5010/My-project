#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Crafting;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_QA_NOCHE_INTERIOR")]
    public sealed class QaNocheInteriorEditModeTests
    {
        private sealed class MockNightSaveManager : SaveManager
        {
            private SaveData _mockSave = new SaveData();
            public override SaveData CurrentSave
            {
                get => _mockSave;
                set => _mockSave = value;
            }
            public override SaveData SaveData => _mockSave;
            public override void MarkDirty() { }
        }

        private static Sprite MakeTestSprite(string name)
        {
            var tex = new Texture2D(2, 2);
            var sp = Sprite.Create(tex, new Rect(0, 0, 2, 2), Vector2.zero);
            sp.name = name;
            return sp;
        }

        // En EditMode los callbacks OnEnable de MonoBehaviour no se ejecutan
        // automáticamente (mismo patrón usado en UatP0RegressionTests).
        private static void InvokeLifecycle(MonoBehaviour component, string methodName)
        {
            MethodInfo method = component.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{component.GetType().Name}.{methodName} debe existir.");
            method.Invoke(component, null);
        }

        [Test]
        public void NightVariantController_TransitionsOnce_At2030And0500_WithoutSkippingOrFlickering()
        {
            GameObject go = new GameObject("Test_Wall_Boundary", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = MakeTestSprite("wall_day");
                Sprite dawnSp = MakeTestSprite("wall_dawn");
                Sprite sunsetSp = MakeTestSprite("wall_sunset");
                Sprite nightSp = MakeTestSprite("wall_night");
                Sprite midnightSp = MakeTestSprite("wall_midnight");

                sr.sprite = daySp;
                var controller = go.AddComponent<NightVariantController>();
                controller.daySprite = daySp;
                controller.dawnSprite = dawnSp;
                controller.sunsetSprite = sunsetSp;
                controller.nightSprite = nightSp;
                controller.midnightSprite = midnightSp;

                // 20:28 -> 20:29 -> 20:30 (1-minute ticks: 1/60 = 0.01667h)
                controller.UpdateVisuals(20f + 28f / 60f);
                Assert.AreEqual(sunsetSp, sr.sprite, "20:28 debe permanecer en sunset.");

                controller.UpdateVisuals(20f + 29f / 60f);
                Assert.AreEqual(sunsetSp, sr.sprite, "20:29 debe permanecer en sunset.");

                controller.UpdateVisuals(20f + 30f / 60f);
                Assert.AreEqual(nightSp, sr.sprite, "20:30 exacto debe cambiar a nightSprite sin saltar el tick.");

                // Segunda llamada en el mismo minuto (ej. OnVisualStateChanged tras OnClockTick): sin parpadeo
                controller.UpdateVisuals(20f + 30f / 60f);
                Assert.AreEqual(nightSp, sr.sprite, "Llamadas repetidas en 20:30 deben mantener nightSprite.");

                // 04:58 -> 04:59 -> 05:00
                controller.UpdateVisuals(4f + 58f / 60f);
                Assert.AreEqual(midnightSp, sr.sprite, "04:58 debe permanecer en madrugada/noche.");

                controller.UpdateVisuals(4f + 59f / 60f);
                Assert.AreEqual(midnightSp, sr.sprite, "04:59 debe permanecer en madrugada/noche.");

                controller.UpdateVisuals(5f + 0f / 60f);
                Assert.AreEqual(dawnSp, sr.sprite, "05:00 exacto debe cambiar a dawnSprite sin saltar el tick.");

                controller.UpdateVisuals(5f + 0f / 60f);
                Assert.AreEqual(dawnSp, sr.sprite, "Llamadas repetidas en 05:00 deben mantener dawnSprite.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WindowLightController_TransitionsOnce_At2030And0500_WithoutSkipping()
        {
            GameObject go = new GameObject("Test_Window_Boundary", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = MakeTestSprite("win_day");
                Sprite dawnSp = MakeTestSprite("win_dawn");
                Sprite sunsetSp = MakeTestSprite("win_sunset");
                Sprite litSp = MakeTestSprite("win_night_lit");
                Sprite unlitSp = MakeTestSprite("win_night_unlit");

                sr.sprite = daySp;
                var controller = go.AddComponent<WindowLightController>();
                controller.dayFacade = daySp;
                controller.dawnFacade = dawnSp;
                controller.sunsetFacade = sunsetSp;
                controller.nightLitFacade = litSp;
                controller.nightUnlitFacade = unlitSp;
                controller.forceLit = true;

                controller.UpdateFacadeState(20f + 29f / 60f);
                Assert.AreEqual(sunsetSp, sr.sprite, "20:29 debe mostrar sunsetFacade.");

                controller.UpdateFacadeState(20f + 30f / 60f);
                Assert.AreEqual(litSp, sr.sprite, "20:30 exacto debe cambiar a nightLitFacade.");

                controller.UpdateFacadeState(4f + 59f / 60f);
                Assert.AreEqual(litSp, sr.sprite, "04:59 debe permanecer nocturno.");

                controller.UpdateFacadeState(5f + 0f / 60f);
                Assert.AreEqual(dawnSp, sr.sprite, "05:00 exacto debe cambiar a dawnFacade.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TimedLightProp_DoesNotResetFlameAnimation_OnSubsequentClockTicksWhileLit()
        {
            GameObject go = new GameObject("Test_Candle_NoFlicker", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite f0 = MakeTestSprite("candle_0");
                Sprite f1 = MakeTestSprite("candle_1");
                Sprite unlit = MakeTestSprite("candle_unlit");

                var prop = go.AddComponent<TimedLightProp>();
                prop.litAnimationFrames = new[] { f0, f1 };
                prop.unlitSprite = unlit;
                prop.turnOnHour = 19.5f;
                prop.turnOffHour = 6.5f;

                prop.UpdateLightState(21.0f);
                Assert.AreEqual(f0, sr.sprite, "Al encenderse por primera vez debe usar frame 0.");

                // Simular avance de animación en Update() a frame 1
                sr.sprite = f1;

                // Siguiente tick de reloj estando ya encendida: no debe reiniciar a frame 0
                prop.UpdateLightState(21f + 1f / 60f);
                Assert.AreEqual(f1, sr.sprite, "Los ticks sucesivos mientras está encendida no deben reiniciar la animación de llama.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight()
        {
            GameObject saveGO = new GameObject("MockSaveManager", typeof(MockNightSaveManager));
            GameObject clockGO = new GameObject("WorldClockManager", typeof(WorldClockManager));
            GameObject visualGO = new GameObject("DayNightVisualController", typeof(DayNightVisualController));
            GameObject wallGO = new GameObject("Wall_Interior", typeof(SpriteRenderer));
            GameObject tableGO = new GameObject("Table_Wood", typeof(SpriteRenderer), typeof(Table));

            try
            {
                var mockSave = saveGO.GetComponent<MockNightSaveManager>();
                mockSave.CurrentSave.gameTimeMinutes = 22 * 60; // 22:00 (Noche)
                mockSave.CurrentSave.gameDay = 3;
                mockSave.CurrentSave.worldClockInitialized = true;

                var wallSR = wallGO.GetComponent<SpriteRenderer>();
                Sprite wallDay = MakeTestSprite("wall_wood_rustic");
                Sprite wallNight = MakeTestSprite("wall_wood_rustic_night");
                wallSR.sprite = wallDay;

                var nightVariant = wallGO.AddComponent<NightVariantController>();
                nightVariant.daySprite = wallDay;
                nightVariant.nightSprite = wallNight;

                var visualController = visualGO.GetComponent<DayNightVisualController>();
                visualController.DiscoverRestaurantNightProps();

                Transform candleTransform = tableGO.transform.Find("Table_Candle");
                Assert.IsNotNull(candleTransform, "La vela de mesa debe existir.");
                var candleProp = candleTransform.GetComponent<TimedLightProp>();
                Assert.IsNotNull(candleProp);

                // En runtime, OnEnable de ambos controladores ya se ejecutó (y suscribió
                // a OnClockTick) antes de Start. En EditMode no ocurre solo: forzarlo
                // mantiene la prueba fiel al ciclo de vida real sin debilitarla.
                var clock = clockGO.GetComponent<WorldClockManager>();
                typeof(WorldClockManager).GetProperty("Instance")?.SetValue(null, clock);
                InvokeLifecycle(nightVariant, "OnEnable");
                InvokeLifecycle(candleProp, "OnEnable");

                // Invocar WorldClockManager.Start() como ocurre al iniciar la escena con partida guardada
                MethodInfo startMethod = typeof(WorldClockManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(startMethod, "WorldClockManager.Start debe existir.");
                startMethod.Invoke(clock, null);

                Assert.AreEqual(22, clock.CurrentHour, "WorldClockManager debe cargar las 22:00 desde el guardado.");
                Assert.AreEqual(wallNight, wallSR.sprite, "El muro interior debe iniciar con la variante nocturna al cargar partida de noche.");
                if (candleProp.haloChild != null)
                {
                    Assert.IsTrue(candleProp.haloChild.activeSelf, "La vela de mesa debe iniciar encendida al cargar partida de noche.");
                }
            }
            finally
            {
                Object.DestroyImmediate(tableGO);
                Object.DestroyImmediate(wallGO);
                Object.DestroyImmediate(visualGO);
                Object.DestroyImmediate(clockGO);
                Object.DestroyImmediate(saveGO);
                MethodInfo resetSave = typeof(SaveManager).GetMethod("ResetStaticState", BindingFlags.Static | BindingFlags.NonPublic);
                resetSave?.Invoke(null, null);
            }
        }

        [Test]
        public void MultipleNightCycles_DoNotCreateDuplicateLightObjects()
        {
            GameObject visualGO = new GameObject("DayNightVisualController", typeof(DayNightVisualController));
            GameObject entranceGO = new GameObject("Entrance_DoubleDoors", typeof(SpriteRenderer));
            GameObject tableGO = new GameObject("Table_Wood", typeof(SpriteRenderer), typeof(Table));
            GameObject stationGO = new GameObject("Estufa_Gas", typeof(SpriteRenderer), typeof(CookingStation));
            GameObject craftingGO = new GameObject("Molino", typeof(SpriteRenderer), typeof(CraftingStation));
            GameObject counterGO = new GameObject("Meson", typeof(SpriteRenderer), typeof(KitchenWorkSurface));

            try
            {
                var visual = visualGO.GetComponent<DayNightVisualController>();

                // Simular 3 ciclos completos Día -> Noche -> Mañana con redescubrimiento
                float[] cycleHours = { 12f, 21f, 6f, 12f, 22f, 5.5f, 12f, 23f, 6f };
                for (int i = 0; i < cycleHours.Length; i++)
                {
                    visual.DiscoverRestaurantNightProps();
                    visual.EnsureRestaurantAmbientLighting();
                    visual.DiscoverWallsAndDoors();
                    visual.UpdateDayNightVisuals(false, cycleHours[i]);
                }

                // Contar hijos con nombre Table_Candle y LightHalo
                int candleCount = 0;
                for (int i = 0; i < tableGO.transform.childCount; i++)
                {
                    if (tableGO.transform.GetChild(i).name == "Table_Candle") candleCount++;
                }
                Assert.AreEqual(1, candleCount, "No deben crearse velas Table_Candle duplicadas tras múltiples noches.");

                Transform candle = tableGO.transform.Find("Table_Candle");
                Assert.IsNotNull(candle);
                int haloCount = 0;
                for (int i = 0; i < candle.childCount; i++)
                {
                    if (candle.GetChild(i).name == "LightHalo") haloCount++;
                }
                Assert.LessOrEqual(haloCount, 1, "No deben crearse halos LightHalo duplicados en la vela.");

                int entranceLightCount = 0;
                for (int i = 0; i < entranceGO.transform.childCount; i++)
                {
                    if (entranceGO.transform.GetChild(i).name == "Entrance_WarmLight") entranceLightCount++;
                }
                Assert.AreEqual(1, entranceLightCount, "No deben crearse luces Entrance_WarmLight duplicadas.");

                // R10: ninguna estación o mesón de cocina debe tener Station_NightEmber ni LightHalo
                foreach (var parent in new[] { stationGO, craftingGO, counterGO })
                {
                    Assert.IsNull(parent.transform.Find("Station_NightEmber"), $"{parent.name} no debe tener Station_NightEmber.");
                    Assert.IsNull(parent.transform.Find("LightHalo"), $"{parent.name} no debe tener LightHalo.");
                }
            }
            finally
            {
                Object.DestroyImmediate(counterGO);
                Object.DestroyImmediate(craftingGO);
                Object.DestroyImmediate(stationGO);
                Object.DestroyImmediate(tableGO);
                Object.DestroyImmediate(entranceGO);
                Object.DestroyImmediate(visualGO);
            }
        }
    }
}
#endif
