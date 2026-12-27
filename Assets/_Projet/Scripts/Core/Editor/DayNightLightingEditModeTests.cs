#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Environment;
using VillaDelChef.Cooking;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_LIGHTING_001")]
    public sealed class DayNightLightingEditModeTests
    {
        [TestCase(9f, DayNightVisualState.Day)]
        [TestCase(18.5f, DayNightVisualState.Sunset)]
        [TestCase(21f, DayNightVisualState.Night)]
        [TestCase(23.5833f, DayNightVisualState.Midnight)]
        [TestCase(2f, DayNightVisualState.Midnight)]
        [TestCase(5.45f, DayNightVisualState.Dawn)]
        [TestCase(7.5f, DayNightVisualState.Dawn)]
        public void VisualState_MatchesCanonicalSchedule(float hour, DayNightVisualState expected)
        {
            Assert.AreEqual(expected, DayNightVisualController.GetVisualState(hour));
        }

        [Test]
        public void LegacyOverlay_IsTransparentNonBlockingAndDisabled()
        {
            GameObject overlayObject = new GameObject("DayNight_AmbientOverlay", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            GameObject controllerObject = new GameObject("DayNightVisualController_Test");
            try
            {
                Image overlay = overlayObject.GetComponent<Image>();
                overlay.color = Color.black;
                overlay.raycastTarget = true;

                DayNightVisualController controller = controllerObject.AddComponent<DayNightVisualController>();
                controller.ambientOverlayImage = overlay;
                controller.EnsureAmbientOverlay();

                Assert.AreEqual(0f, overlay.color.a);
                Assert.IsFalse(overlay.raycastTarget);
                Assert.IsFalse(overlay.enabled);
            }
            finally
            {
                Object.DestroyImmediate(controllerObject);
                Object.DestroyImmediate(overlayObject);
            }
        }

        [Test]
        public void DecorativeLights_UseOneSharedNightWindow()
        {
            Assert.IsFalse(DayNightVisualController.IsDecorativeLightActive(12f));
            Assert.IsTrue(DayNightVisualController.IsDecorativeLightActive(21f));
            Assert.IsTrue(DayNightVisualController.IsDecorativeLightActive(2f));
            Assert.IsFalse(DayNightVisualController.IsDecorativeLightActive(9f));
        }

        [Test]
        public void ProtectedGameplayRenderer_ProtectsFloorsAndFurniture_ExcludesBackgroundAndHalos()
        {
            GameObject floorObj = new GameObject("Floor_Kitchen", typeof(SpriteRenderer));
            GameObject playerObj = new GameObject("PlayerAvatar_Chef", typeof(SpriteRenderer));
            GameObject bgParent = new GameObject("Scenery_Background");
            GameObject bgChild = new GameObject("Sky", typeof(SpriteRenderer));
            bgChild.transform.SetParent(bgParent.transform);
            GameObject haloObj = new GameObject("StreetLamp_Halo_Glow", typeof(SpriteRenderer));

            try
            {
                Assert.IsTrue(DayNightVisualController.IsProtectedGameplayRenderer(floorObj.GetComponent<SpriteRenderer>()));
                Assert.IsTrue(DayNightVisualController.IsProtectedGameplayRenderer(playerObj.GetComponent<SpriteRenderer>()));
                Assert.IsFalse(DayNightVisualController.IsProtectedGameplayRenderer(bgChild.GetComponent<SpriteRenderer>()));
                Assert.IsFalse(DayNightVisualController.IsProtectedGameplayRenderer(haloObj.GetComponent<SpriteRenderer>()));
            }
            finally
            {
                Object.DestroyImmediate(haloObj);
                Object.DestroyImmediate(bgChild);
                Object.DestroyImmediate(bgParent);
                Object.DestroyImmediate(playerObj);
                Object.DestroyImmediate(floorObj);
            }
        }

        [Test]
        public void NightVariantController_SwapsSpritesCorrectly()
        {
            GameObject go = new GameObject("Test_NightVariant", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite nightSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                GameObject glow = new GameObject("Glow");
                glow.transform.SetParent(go.transform);

                var controller = go.AddComponent<NightVariantController>();
                controller.daySprite = daySp;
                controller.nightSprite = nightSp;
                controller.nightGlowChild = glow;
                controller.nightStartHour = 20.5f;
                controller.nightEndHour = 6.5f;

                controller.UpdateVisuals(12f); // Día
                Assert.AreEqual(daySp, sr.sprite);
                Assert.IsFalse(glow.activeSelf);

                controller.UpdateVisuals(22f); // Noche
                Assert.AreEqual(nightSp, sr.sprite);
                Assert.IsTrue(glow.activeSelf);

                controller.UpdateVisuals(3f); // Madrugada
                Assert.AreEqual(nightSp, sr.sprite);
                Assert.IsTrue(glow.activeSelf);

                controller.UpdateVisuals(8f); // Día
                Assert.AreEqual(daySp, sr.sprite);
                Assert.IsFalse(glow.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TimedLightProp_TogglesLitAndHalo()
        {
            GameObject go = new GameObject("Test_TimedLight", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite litSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite unlitSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                var prop = go.AddComponent<TimedLightProp>();
                prop.litSprite = litSp;
                prop.unlitSprite = unlitSp;
                prop.turnOnHour = 19.5f;
                prop.turnOffHour = 6.5f;

                prop.UpdateLightState(12f); // Día
                Assert.AreEqual(unlitSp, sr.sprite);
                if (prop.haloChild != null) Assert.IsFalse(prop.haloChild.activeSelf);

                prop.UpdateLightState(21f); // Noche
                Assert.AreEqual(litSp, sr.sprite);
                if (prop.haloChild != null) Assert.IsTrue(prop.haloChild.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TimedLightProp_PreassignedHalo_IsConfiguredAndToggled()
        {
            GameObject go = new GameObject("Test_TimedLight_Preassigned", typeof(SpriteRenderer));
            GameObject haloGO = new GameObject("CustomHalo", typeof(SpriteRenderer));
            try
            {
                haloGO.transform.SetParent(go.transform, false);
                var propRenderer = go.GetComponent<SpriteRenderer>();
                var haloRenderer = haloGO.GetComponent<SpriteRenderer>();
                haloRenderer.sprite = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                // Mantener inactivo hasta asignar las referencias evita que Awake
                // consuma el halo antes de que la prueba configure lightColor.
                go.SetActive(false);
                var prop = go.AddComponent<TimedLightProp>();
                prop.haloRenderer = haloRenderer;
                prop.lightColor = new Color(1f, 0.80f, 0.40f, 0.40f);
                go.SetActive(true);

                prop.EnsureHalo();

                Assert.AreSame(haloGO, prop.haloChild,
                    "haloChild debe ser el mismo GameObject que haloRenderer; no un hijo vacío paralelo.");
                Assert.AreEqual(prop.lightColor, haloRenderer.color,
                    "El halo preasignado debe adoptar lightColor (incluido el alpha) al configurarse.");
                Assert.Greater(haloRenderer.sortingOrder, propRenderer.sortingOrder,
                    "El halo debe renderizarse por delante del prop base.");

                prop.SetLit(false);
                Assert.IsFalse(haloGO.activeSelf, "SetLit(false) debe apagar el halo preasignado.");

                prop.SetLit(true);
                Assert.IsTrue(haloGO.activeSelf, "SetLit(true) debe reactivar el halo preasignado.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void StallVisualStateController_TransitionsAcrossHours()
        {
            GameObject go = new GameObject("Test_Stall", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite openSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite closedSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite closedLitSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                GameObject vendor = new GameObject("VendorNPC");
                vendor.transform.SetParent(go.transform);

                var controller = go.AddComponent<VillaDelChef.URBAN.StallVisualStateController>();
                controller.spriteOpen = openSp;
                controller.spriteClosed = closedSp;
                controller.spriteClosedLit = closedLitSp;
                controller.vendorNPC = vendor;
                // L6-06-DEV-B: el horario comercial lo decide DayPhaseSchedule (06:00 - 20:30).
                // openHour/closingHour quedaron obsoletos ([System.Obsolete] + [HideInInspector]).
                Assert.IsTrue(VillaDelChef.Environment.DayPhaseSchedule.IsShopOpen(12f));
                Assert.IsTrue(VillaDelChef.Environment.DayPhaseSchedule.IsShopOpen(20f));
                controller.closedWithLightHour = 20.5f;
                controller.closedDarkHour = 23.5f;

                controller.UpdateStallState(12f); // Día: Abierto
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.Open, controller.CurrentState);
                Assert.AreEqual(openSp, sr.sprite);
                Assert.IsTrue(vendor.activeSelf);

                // L6-06-DEV-A: horario único (DayPhaseSchedule). Los puestos atienden hasta las 20:30;
                // ya no existe una transición de cierre intermedia.
                controller.UpdateStallState(20f);
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.Open, controller.CurrentState);

                controller.UpdateStallState(21.5f); // Cerrado con luz
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.ClosedWithLight, controller.CurrentState);
                Assert.AreEqual(closedLitSp, sr.sprite);
                Assert.IsFalse(vendor.activeSelf);

                controller.UpdateStallState(2f); // Madrugada: Cerrado oscuro
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.ClosedDark, controller.CurrentState);
                Assert.AreEqual(closedSp, sr.sprite);
                Assert.IsFalse(vendor.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WindowLightController_SwapsLitAndUnlit()
        {
            GameObject go = new GameObject("Test_Facade", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite nightLitSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite nightUnlitSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                var controller = go.AddComponent<VillaDelChef.URBAN.WindowLightController>();
                controller.dayFacade = daySp;
                controller.nightLitFacade = nightLitSp;
                controller.nightUnlitFacade = nightUnlitSp;
                controller.forceLit = true; // Para prueba determinística
                controller.litHourStart = 19.5f;

                controller.UpdateFacadeState(12f); // Día
                Assert.AreEqual(daySp, sr.sprite);

                controller.UpdateFacadeState(21f); // Noche lit
                Assert.AreEqual(nightLitSp, sr.sprite);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void StreetLampController_SwapsLitAndActivatesGroundPuddle()
        {
            GameObject go = new GameObject("Test_StreetLamp", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite lampOff = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite lampLit = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                var controller = go.AddComponent<StreetLampController>();
                controller.lampOff = lampOff;
                controller.lampLit = lampLit;

                controller.SetNightGlow(false); // Día
                Assert.AreEqual(lampOff, sr.sprite);
                if (controller.nightGlow != null) Assert.IsFalse(controller.nightGlow.activeSelf);
                if (controller.groundPuddle != null) Assert.IsFalse(controller.groundPuddle.activeSelf);

                controller.SetNightGlow(true); // Noche
                Assert.AreEqual(lampLit, sr.sprite);
                if (controller.nightGlow != null) Assert.IsTrue(controller.nightGlow.activeSelf);
                if (controller.groundPuddle != null) Assert.IsTrue(controller.groundPuddle.activeSelf);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void StreetLampController_GroundPuddleMaterial_IsReusedAcrossUpdates()
        {
            GameObject go = new GameObject("Test_StreetLamp_Material", typeof(SpriteRenderer));
            try
            {
                var controller = go.AddComponent<StreetLampController>();
                controller.SetNightGlow(true);
                Assert.IsNotNull(controller.groundPuddle, "El charco de luz debe crearse al encender el farol.");

                var puddleRenderer = controller.groundPuddle.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(puddleRenderer, "El charco de luz debe tener SpriteRenderer.");
                Material firstMaterial = puddleRenderer.sharedMaterial;

                controller.SetNightGlow(false);
                controller.SetNightGlow(true);

                Assert.AreSame(firstMaterial, puddleRenderer.sharedMaterial,
                    "EnsureGroundPuddle no debe crear un Material nuevo en cada actualización horaria.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void CookingStation_CookingFX_RendersBehindStationAndPreservesVisibility()
        {
            GameObject stationGO = new GameObject("Test_Parrilla", typeof(SpriteRenderer), typeof(CookingStation));
            try
            {
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 2;

                var station = stationGO.GetComponent<CookingStation>();
                station.EnsureCookingFX();

                Transform fxTransform = stationGO.transform.Find("Station_CookingFX");
                Assert.IsNotNull(fxTransform, "Station_CookingFX debe ser instanciado como hijo.");

                var fxSR = fxTransform.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(fxSR, "Station_CookingFX debe poseer un SpriteRenderer.");

                // Directiva del usuario: La luz NUNCA debe opacar ni sobreponerse a los objetos de cocina.
                // Debe renderizarse estrictamente DETRÁS del mueble (sortingOrder < stationSR.sortingOrder).
                Assert.Less(fxSR.sortingOrder, stationSR.sortingOrder, "El resplandor de cocción debe estar detrás del mueble.");
                Assert.LessOrEqual(fxSR.color.a, 0.45f, "El resplandor debe ser ambiental suave (alpha <= 0.45), nunca opaco ni blanqueador.");

                // Auto-corrección si una instancia legacy existiese con sortingOrder frontal o alpha excesivo
                fxSR.sortingOrder = stationSR.sortingOrder + 5;
                fxSR.color = Color.white;
                station.EnsureCookingFX();
                Assert.Less(fxSR.sortingOrder, stationSR.sortingOrder, "EnsureCookingFX debe corregir automáticamente cualquier sortingOrder frontal legacy.");
                Assert.LessOrEqual(fxSR.color.a, 0.45f, "EnsureCookingFX debe corregir automáticamente cualquier alpha excesivo legacy.");
            }
            finally
            {
                Object.DestroyImmediate(stationGO);
            }
        }

        [Test]
        public void KitchenStations_HaveNoForegroundHalosAtNight()
        {
            GameObject controllerGO = new GameObject("Test_DayNightVisualController", typeof(DayNightVisualController));
            GameObject stationGO = new GameObject("Parrilla de Hierro", typeof(SpriteRenderer), typeof(CookingStation));
            try
            {
                var stationSR = stationGO.GetComponent<SpriteRenderer>();
                stationSR.sortingOrder = 2;

                // Simular existencia de un Station_NightEmber residual
                GameObject residualEmber = new GameObject("Station_NightEmber");
                residualEmber.transform.SetParent(stationGO.transform, false);

                var controller = controllerGO.GetComponent<DayNightVisualController>();
                controller.DiscoverRestaurantNightProps();

                // Directiva del usuario: Los muebles de cocina NUNCA deben tener halos ni ascuas frontales que opaquen el pixel art.
                Transform emberChild = stationGO.transform.Find("Station_NightEmber");
                Assert.IsNull(emberChild, "DiscoverRestaurantNightProps debe limpiar cualquier Station_NightEmber para evitar halos que opaquen la cocina.");
            }
            finally
            {
                Object.DestroyImmediate(stationGO);
                Object.DestroyImmediate(controllerGO);
            }
        }

        [Test]
        public void TableCandles_HaveCalibratedSoftBrightness_AndAnimatedFrames()
        {
            GameObject controllerGO = new GameObject("Test_DayNightController", typeof(DayNightVisualController));
            GameObject tableGO = new GameObject("Table_Wood", typeof(SpriteRenderer), typeof(VillaDelChef.Restaurant.Table));
            try
            {
                var controller = controllerGO.GetComponent<DayNightVisualController>();
                controller.DiscoverRestaurantNightProps();

                Transform candleChild = tableGO.transform.Find("Table_Candle");
                Assert.IsNotNull(candleChild, "Table_Candle debe ser instanciado en la mesa.");

                var prop = candleChild.GetComponent<TimedLightProp>();
                Assert.IsNotNull(prop, "Table_Candle debe tener TimedLightProp.");

                // Directiva expresa del usuario: Bajar un poco el brillo de las velas
                Assert.LessOrEqual(prop.lightColor.a, 0.30f, "El brillo de las velas debe estar suavizado (alpha <= 0.30) para atmósfera íntima.");
                Assert.LessOrEqual(prop.haloScale, 0.65f, "La escala del halo de vela debe ser moderada (<= 0.65) para no invadir el plato.");

                // Directiva expresa del usuario: Animaciones al fuego en sí
                Assert.IsNotNull(prop.litAnimationFrames, "La vela debe poseer secuencia de frames de fuego animado.");
                Assert.AreEqual(4, prop.litAnimationFrames.Length, "La llama de la vela debe contar con 4 frames de animación de pixel art.");
            }
            finally
            {
                Object.DestroyImmediate(tableGO);
                Object.DestroyImmediate(controllerGO);
            }
        }

        [Test]
        public void TimedLightProp_AnimatesFlameFrames_WhenLit()
        {
            GameObject go = new GameObject("Test_FlameProp", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite f0 = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite f1 = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                var prop = go.AddComponent<TimedLightProp>();
                prop.litAnimationFrames = new Sprite[] { f0, f1 };
                prop.unlitSprite = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                prop.enableFlameBreathe = true;

                prop.SetLit(true);
                Assert.AreEqual(f0, sr.sprite, "Al encenderse, debe adoptar el primer frame de animación.");

                prop.SetLit(false);
                Assert.AreEqual(prop.unlitSprite, sr.sprite, "Al apagarse, debe mostrar el sprite apagado.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProtectedGameplayRenderer_ProtectsRestaurantWindows_FromBlackout()
        {
            GameObject windowLeft = new GameObject("Window_Top_Left", typeof(SpriteRenderer));
            GameObject windowRight = new GameObject("Window_Top_Right", typeof(SpriteRenderer));
            try
            {
                Assert.IsTrue(DayNightVisualController.IsProtectedGameplayRenderer(windowLeft.GetComponent<SpriteRenderer>()),
                    "Window_Top_Left debe ser un renderer protegido para recibir material unlit y no oscurecerse a negro de noche.");
                Assert.IsTrue(DayNightVisualController.IsProtectedGameplayRenderer(windowRight.GetComponent<SpriteRenderer>()),
                    "Window_Top_Right debe ser un renderer protegido para recibir material unlit y no oscurecerse a negro de noche.");
            }
            finally
            {
                Object.DestroyImmediate(windowLeft);
                Object.DestroyImmediate(windowRight);
            }
        }

        [Test]
        public void RestaurantWindows_HaveCanonicalNightLitAndUnlitVariants()
        {
            Sprite day = Resources.Load<Sprite>("Construction/window_wood_curtains")
                      ?? Resources.Load<Sprite>("Exterior/window_wood_curtains");
            Sprite sunset = Resources.Load<Sprite>("Construction/window_wood_curtains_sunset")
                         ?? Resources.Load<Sprite>("Exterior/window_wood_curtains_sunset");
            Sprite lit = Resources.Load<Sprite>("Construction/window_wood_curtains_night_lit")
                      ?? Resources.Load<Sprite>("Exterior/window_wood_curtains_night_lit");
            Sprite unlit = Resources.Load<Sprite>("Construction/window_wood_curtains_night_unlit")
                        ?? Resources.Load<Sprite>("Exterior/window_wood_curtains_night_unlit");

            Assert.IsNotNull(day, "El sprite window_wood_curtains diurno debe existir.");
            Assert.IsNotNull(sunset, "El sprite window_wood_curtains_sunset crepuscular debe existir.");
            Assert.IsNotNull(lit, "El sprite window_wood_curtains_night_lit debe existir en Resources/Construction o Exterior.");
            Assert.IsNotNull(unlit, "El sprite window_wood_curtains_night_unlit debe existir en Resources/Construction o Exterior.");
            Assert.AreEqual(16, lit.rect.width, "El ancho del sprite de ventana iluminada debe ser de 16 px.");
            Assert.AreEqual(16, lit.rect.height, "El alto del sprite de ventana iluminada debe ser de 16 px.");
            Assert.AreEqual(16, sunset.rect.width, "El ancho del sprite de atardecer debe ser de 16 px.");
            Assert.AreEqual(16, sunset.rect.height, "El alto del sprite de atardecer debe ser de 16 px.");
        }

        [Test]
        public void RusticGlassWindows_HaveAllFourPhases()
        {
            Sprite day = Resources.Load<Sprite>("Construction/window_glass_rustic")
                      ?? Resources.Load<Sprite>("Exterior/window_glass_rustic");
            Sprite sunset = Resources.Load<Sprite>("Construction/window_glass_rustic_sunset")
                         ?? Resources.Load<Sprite>("Exterior/window_glass_rustic_sunset");
            Sprite lit = Resources.Load<Sprite>("Construction/window_glass_rustic_night_lit")
                      ?? Resources.Load<Sprite>("Exterior/window_glass_rustic_night_lit");
            Sprite unlit = Resources.Load<Sprite>("Construction/window_glass_rustic_night_unlit")
                        ?? Resources.Load<Sprite>("Exterior/window_glass_rustic_night_unlit");

            Assert.IsNotNull(day, "window_glass_rustic debe existir en Resources.");
            Assert.IsNotNull(sunset, "window_glass_rustic_sunset debe existir en Resources.");
            Assert.IsNotNull(lit, "window_glass_rustic_night_lit debe existir en Resources.");
            Assert.IsNotNull(unlit, "window_glass_rustic_night_unlit debe existir en Resources.");
            Assert.AreEqual(16, day.rect.width);
            Assert.AreEqual(16, sunset.rect.width);
            Assert.AreEqual(16, lit.rect.width);
            Assert.AreEqual(16, unlit.rect.width);
        }

        [Test]
        public void WindowLightController_SwapsToWarmLitAtNight_AndDayAtNoon()
        {
            GameObject windowGO = new GameObject("Test_Window", typeof(SpriteRenderer));
            try
            {
                var sr = windowGO.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite sunsetSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite litSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite unlitSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                sr.sprite = daySp;

                var controller = windowGO.AddComponent<WindowLightController>();
                controller.dayFacade = daySp;
                controller.sunsetFacade = sunsetSp;
                controller.nightLitFacade = litSp;
                controller.nightUnlitFacade = unlitSp;
                controller.forceLit = true;

                // A las 18:30 (Sunset/Atardecer), debe mostrar sunsetSp
                controller.UpdateFacadeState(18.5f);
                Assert.AreEqual(sunsetSp, sr.sprite, "A las 18:30 la ventana debe mostrar el sprite de atardecer.");

                // A las 21:00 (Noche), debe mostrar litSp
                controller.UpdateFacadeState(21.0f);
                Assert.AreEqual(litSp, sr.sprite, "A las 21:00 la ventana debe mostrar el sprite nocturno iluminado.");

                // A las 12:00 (Día), debe volver a daySp
                controller.UpdateFacadeState(12.0f);
                Assert.AreEqual(daySp, sr.sprite, "A las 12:00 la ventana debe mostrar el sprite diurno.");
            }
            finally
            {
                Object.DestroyImmediate(windowGO);
            }
        }

        [Test]
        public void WindowLightController_SwapsAcrossAllFourPhases()
        {
            GameObject windowGO = new GameObject("Test_Window_4Phases", typeof(SpriteRenderer));
            try
            {
                var sr = windowGO.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite dawnSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite sunsetSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite litSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                sr.sprite = daySp;
                var controller = windowGO.AddComponent<WindowLightController>();
                controller.dayFacade = daySp;
                controller.dawnFacade = dawnSp;
                controller.sunsetFacade = sunsetSp;
                controller.nightLitFacade = litSp;
                controller.forceLit = true;

                // 1. Mañana (06:30)
                controller.UpdateFacadeState(6.5f);
                Assert.AreEqual(dawnSp, sr.sprite, "A las 06:30 debe mostrar dawnFacade.");

                // 2. Día pleno (12:00)
                controller.UpdateFacadeState(12.0f);
                Assert.AreEqual(daySp, sr.sprite, "A las 12:00 debe mostrar dayFacade.");

                // 3. Tarde / Atardecer (18:30)
                controller.UpdateFacadeState(18.5f);
                Assert.AreEqual(sunsetSp, sr.sprite, "A las 18:30 debe mostrar sunsetFacade.");

                // 4. Noche (21:00)
                controller.UpdateFacadeState(21.0f);
                Assert.AreEqual(litSp, sr.sprite, "A las 21:00 debe mostrar nightLitFacade.");
            }
            finally
            {
                Object.DestroyImmediate(windowGO);
            }
        }

        [Test]
        public void NightVariantController_SwapsAcrossAllFourPhases()
        {
            GameObject go = new GameObject("Test_Wall_4Phases", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite dawnSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite sunsetSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite nightSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);

                sr.sprite = daySp;
                var controller = go.AddComponent<NightVariantController>();
                controller.daySprite = daySp;
                controller.dawnSprite = dawnSp;
                controller.sunsetSprite = sunsetSp;
                controller.nightSprite = nightSp;

                // 1. Mañana (06:30)
                controller.UpdateVisuals(6.5f);
                Assert.AreEqual(dawnSp, sr.sprite, "A las 06:30 el muro debe mostrar dawnSprite.");

                // 2. Día pleno (12:00)
                controller.UpdateVisuals(12.0f);
                Assert.AreEqual(daySp, sr.sprite, "A las 12:00 el muro debe mostrar daySprite.");

                // 3. Tarde / Atardecer (18:30)
                controller.UpdateVisuals(18.5f);
                Assert.AreEqual(sunsetSp, sr.sprite, "A las 18:30 el muro debe mostrar sunsetSprite.");

                // 4. Noche (21:00)
                controller.UpdateVisuals(21.0f);
                Assert.AreEqual(nightSp, sr.sprite, "A las 21:00 el muro debe mostrar nightSprite.");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void NightVariantController_ReappliesVariant_AfterReenable_InSamePhase()
        {
            GameObject go = new GameObject("Test_NightVariant_Reenable", typeof(SpriteRenderer));
            try
            {
                var sr = go.GetComponent<SpriteRenderer>();
                Sprite daySp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                Sprite nightSp = Sprite.Create(new Texture2D(2, 2), new Rect(0, 0, 2, 2), Vector2.zero);
                sr.sprite = daySp;

                var controller = go.AddComponent<NightVariantController>();
                controller.daySprite = daySp;
                controller.nightSprite = nightSp;

                // Mismo fase/hora antes y después: Día a las 12:00.
                controller.UpdateVisuals(12f);
                Assert.AreEqual(daySp, sr.sprite, "Precondición: en día debe usar daySprite.");

                go.SetActive(false);
                // Simula mutación externa mientras estaba inactivo (pool/reset/manual).
                sr.sprite = nightSp;
                Assert.AreEqual(nightSp, sr.sprite, "Precondición: el sprite quedó mutado mientras estaba inactivo.");

                go.SetActive(true);
                // En EditMode Unity no llama OnEnable: se invoca a mano como lo haría el juego.
                typeof(NightVariantController).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(controller, null);
                // OnEnable reevalúa con la hora por defecto (12:00, misma fase/hora) sin WorldClockManager.
                Assert.AreEqual(daySp, sr.sprite,
                    "Al reactivar en la misma fase/hora, debe reaplicar la variante correcta (no quedar stale por dedupe).");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ArchitectureAssets_HaveAllRequiredTimeVariants()
        {
            // Verificación de existencia de variantes en Resources
            Sprite wallDawn = Resources.Load<Sprite>("Construction/wall_wood_rustic_dawn");
            Sprite wallSunset = Resources.Load<Sprite>("Construction/wall_wood_rustic_sunset");
            Sprite wallNight = Resources.Load<Sprite>("Construction/wall_wood_rustic_night");

            Assert.IsNotNull(wallDawn, "wall_wood_rustic_dawn debe existir en Resources/Construction.");
            Assert.IsNotNull(wallSunset, "wall_wood_rustic_sunset debe existir en Resources/Construction.");
            Assert.IsNotNull(wallNight, "wall_wood_rustic_night debe existir en Resources/Construction.");

            Sprite doorDawn = Resources.Load<Sprite>("Decorations/door_restaurant_double_dawn");
            Sprite doorSunset = Resources.Load<Sprite>("Decorations/door_restaurant_double_sunset");
            Sprite doorNight = Resources.Load<Sprite>("Decorations/door_restaurant_double_night");

            Assert.IsNotNull(doorDawn, "door_restaurant_double_dawn debe existir en Resources/Decorations.");
            Assert.IsNotNull(doorSunset, "door_restaurant_double_sunset debe existir en Resources/Decorations.");
            Assert.IsNotNull(doorNight, "door_restaurant_double_night debe existir en Resources/Decorations.");

            Sprite facadeDawn = Resources.Load<Sprite>("Exterior/facade_hotel_viento_vicuna_dawn");
            Sprite facadeSunset = Resources.Load<Sprite>("Exterior/facade_hotel_viento_vicuna_sunset");
            Sprite facadeLit = Resources.Load<Sprite>("Exterior/facade_hotel_viento_vicuna_night_lit");

            Assert.IsNotNull(facadeDawn, "facade_hotel_viento_vicuna_dawn debe existir en Resources/Exterior.");
            Assert.IsNotNull(facadeSunset, "facade_hotel_viento_vicuna_sunset debe existir en Resources/Exterior.");
            Assert.IsNotNull(facadeLit, "facade_hotel_viento_vicuna_night_lit debe existir en Resources/Exterior.");
        }

        [MenuItem("Tools/Villa del Chef/QA/Run Day Night Lighting Tests Batch", priority = 28)]
        public static void RunDayNightLightingTestsBatch()
        {
            var suite = new DayNightLightingEditModeTests();
            int passed = 0;

            // Schedule tests
            suite.VisualState_MatchesCanonicalSchedule(9f, DayNightVisualState.Day);
            suite.VisualState_MatchesCanonicalSchedule(18.5f, DayNightVisualState.Sunset);
            suite.VisualState_MatchesCanonicalSchedule(21f, DayNightVisualState.Night);
            suite.VisualState_MatchesCanonicalSchedule(23.5833f, DayNightVisualState.Midnight);
            suite.VisualState_MatchesCanonicalSchedule(2f, DayNightVisualState.Midnight);
            suite.VisualState_MatchesCanonicalSchedule(5.45f, DayNightVisualState.Dawn);
            suite.VisualState_MatchesCanonicalSchedule(7.5f, DayNightVisualState.Dawn);
            passed += 7;

            Action[] tests = new Action[]
            {
                suite.LegacyOverlay_IsTransparentNonBlockingAndDisabled,
                suite.DecorativeLights_UseOneSharedNightWindow,
                suite.ProtectedGameplayRenderer_ProtectsFloorsAndFurniture_ExcludesBackgroundAndHalos,
                suite.NightVariantController_SwapsSpritesCorrectly,
                suite.TimedLightProp_TogglesLitAndHalo,
                suite.TimedLightProp_PreassignedHalo_IsConfiguredAndToggled,
                suite.StallVisualStateController_TransitionsAcrossHours,
                suite.WindowLightController_SwapsLitAndUnlit,
                suite.StreetLampController_SwapsLitAndActivatesGroundPuddle,
                suite.StreetLampController_GroundPuddleMaterial_IsReusedAcrossUpdates,
                suite.CookingStation_CookingFX_RendersBehindStationAndPreservesVisibility,
                suite.KitchenStations_HaveNoForegroundHalosAtNight,
                suite.TableCandles_HaveCalibratedSoftBrightness_AndAnimatedFrames,
                suite.TimedLightProp_AnimatesFlameFrames_WhenLit,
                suite.ProtectedGameplayRenderer_ProtectsRestaurantWindows_FromBlackout,
                suite.RestaurantWindows_HaveCanonicalNightLitAndUnlitVariants,
                suite.RusticGlassWindows_HaveAllFourPhases,
                suite.WindowLightController_SwapsToWarmLitAtNight_AndDayAtNoon,
                suite.WindowLightController_SwapsAcrossAllFourPhases,
                suite.NightVariantController_SwapsAcrossAllFourPhases,
                suite.NightVariantController_ReappliesVariant_AfterReenable_InSamePhase,
                suite.ArchitectureAssets_HaveAllRequiredTimeVariants
            };

            for (int i = 0; i < tests.Length; i++)
            {
                try
                {
                    tests[i]();
                    passed++;
                    Debug.Log($"<color=green>[PASS] {tests[i].Method.Name}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"<color=red>[FAIL] {tests[i].Method.Name}: {ex.Message}</color>");
                    throw;
                }
            }

            Debug.Log($"<color=green>[DAY NIGHT LIGHTING TESTS PASS] All {passed} tests PASSED successfully!</color>");
        }
    }
}
#endif
