#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Environment;
using VillaDelChef.Cooking;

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
                controller.openHour = 8.0f;
                controller.closingHour = 19.5f;
                controller.closedWithLightHour = 20.5f;
                controller.closedDarkHour = 23.5f;

                controller.UpdateStallState(12f); // Día: Abierto
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.Open, controller.CurrentState);
                Assert.AreEqual(openSp, sr.sprite);
                Assert.IsTrue(vendor.activeSelf);

                controller.UpdateStallState(20f); // Transición de cierre
                Assert.AreEqual(VillaDelChef.URBAN.StallVisualState.ClosingTransition, controller.CurrentState);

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
    }
}
#endif
