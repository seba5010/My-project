#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.EditorTools;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Suite de pruebas EditMode para la certificación de calidad de controles móviles,
    /// cámara 2D, pipeline de compilación Android y paridad canónica hacia Villa del Chef 1.0 (Puerta G3).
    /// </summary>
    [TestFixture]
    [Category("MobileAndCamera")]
    [Category("VDC_QA_1_0")]
    public class MobileAndCameraQualityEditModeTests
    {
        private readonly List<GameObject> spawnedGameObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            spawnedGameObjects.Clear();
            MobileTouchControlsUI.simulateMobileInEditor = false;
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = false;

            foreach (var go in spawnedGameObjects)
            {
                if (go != null)
                {
                    Object.DestroyImmediate(go);
                }
            }
            spawnedGameObjects.Clear();

            // Limpieza defensiva de PlayerPrefs usados en pruebas
            PlayerPrefs.DeleteKey("TouchPad_Opacity");
            PlayerPrefs.DeleteKey("TouchPad_PosX");
            PlayerPrefs.DeleteKey("TouchPad_PosY");
            PlayerPrefs.DeleteKey("TouchPad_IsFloating");
        }

        [Test]
        public void T01_CameraController_CanonicalDefaults_AndZoomBounds()
        {
            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();

            Assert.AreEqual(3.5f, camCtrl.minZoom, 0.001f, "minZoom debe ser 3.5f según canon.");
            Assert.AreEqual(12.0f, camCtrl.maxZoom, 0.001f, "maxZoom debe ser 12.0f según canon.");
            Assert.AreEqual(7.5f, camCtrl.defaultZoom, 0.001f, "defaultZoom debe ser 7.5f según canon.");
            Assert.AreEqual(1.0f, camCtrl.panSpeed, 0.001f, "panSpeed debe ser 1.0f.");
            Assert.AreEqual(8.0f, camCtrl.panDamping, 0.001f, "panDamping debe ser 8.0f.");
            Assert.IsTrue(camCtrl.isFollowing, "El seguimiento debe estar activo por defecto.");
        }

        [Test]
        public void T02_CameraController_SetZoom_ClampsStrictlyWithinMinAndMax()
        {
            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;

            camCtrl.SetZoom(1.0f);
            Assert.AreEqual(camCtrl.minZoom, camCtrl.TargetZoom, 0.001f, "Zoom menor al mínimo debe acotarse a minZoom.");

            camCtrl.SetZoom(100.0f);
            Assert.AreEqual(camCtrl.maxZoom, camCtrl.TargetZoom, 0.001f, "Zoom mayor al máximo debe acotarse a maxZoom.");

            camCtrl.SetZoom(5.5f);
            Assert.AreEqual(5.5f, camCtrl.TargetZoom, 0.001f, "Zoom en rango válido debe asignarse exactamente.");
        }

        [Test]
        public void T03_CameraController_RelativeZoom_AppliesZoomSpeedAndClamps()
        {
            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.SetZoom(7.5f);

            // Zoom in positivo (reduce targetZoom)
            camCtrl.Zoom(10.0f);
            float expectedZoom = 7.5f - (10.0f * camCtrl.zoomSpeed);
            Assert.AreEqual(expectedZoom, camCtrl.TargetZoom, 0.01f, "Zoom relativo debe aplicar factor zoomSpeed.");

            // Zoom out masivo
            camCtrl.Zoom(-500.0f);
            Assert.AreEqual(camCtrl.maxZoom, camCtrl.TargetZoom, 0.001f, "Zoom out masivo debe acotarse a maxZoom.");

            // Zoom in masivo
            camCtrl.Zoom(500.0f);
            Assert.AreEqual(camCtrl.minZoom, camCtrl.TargetZoom, 0.001f, "Zoom in masivo debe acotarse a minZoom.");
        }

        [Test]
        public void T04_CameraController_Pan_UncouplesTracking_AndClampsWithinWorldBounds()
        {
            var targetGO = new GameObject("Test_Target");
            spawnedGameObjects.Add(targetGO);
            targetGO.transform.position = Vector3.zero;

            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.SetTarget(targetGO.transform);

            Assert.IsTrue(camCtrl.isFollowing, "Debe seguir al objetivo inicialmente.");

            // Paneo manual
            camCtrl.Pan(new Vector2(20.0f, 10.0f));
            Assert.IsFalse(camCtrl.isFollowing, "Pan debe desacoplar el seguimiento automático para exploración libre.");

            // Reanudar seguimiento
            camCtrl.ResumeFollowing();
            Assert.IsTrue(camCtrl.isFollowing, "ResumeFollowing debe re-acoplar el seguimiento del personaje.");
        }

        [Test]
        public void T05_CameraController_SetupInteriorCamera_LocksFramingForShopScenes()
        {
            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;

            Vector2 interiorMin = new Vector2(-6.0f, -6.0f);
            Vector2 interiorMax = new Vector2(6.0f, 6.0f);
            camCtrl.SetupInteriorCamera(interiorMin, interiorMax, 6.8f);

            Assert.IsTrue(camCtrl.useCustomBounds, "Interior debe activar useCustomBounds.");
            Assert.AreEqual(6.8f, camCtrl.minZoom, 0.001f, "Interior debe fijar minZoom.");
            Assert.AreEqual(6.8f, camCtrl.maxZoom, 0.001f, "Interior debe fijar maxZoom.");
            Assert.AreEqual(interiorMin, camCtrl.minBounds, "Interior debe limitar minBounds.");
            Assert.AreEqual(interiorMax, camCtrl.maxBounds, "Interior debe limitar maxBounds.");
        }

        [Test]
        public void T06_CameraController_SetTarget_PositionsCameraOverTargetSafely()
        {
            var targetGO = new GameObject("Test_Target");
            spawnedGameObjects.Add(targetGO);
            targetGO.transform.position = new Vector3(10f, -5f, 0f);

            var go = new GameObject("Test_CamGO");
            spawnedGameObjects.Add(go);

            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;

            var camCtrl = go.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.SetTarget(targetGO.transform, snapImmediately: true);

            Assert.AreSame(targetGO.transform, camCtrl.targetToFollow, "El target asignado debe ser el objetivo.");
            Assert.IsTrue(camCtrl.isFollowing, "isFollowing debe ser true tras SetTarget.");
            Assert.AreEqual(targetGO.transform.position.x, camCtrl.transform.position.x, 0.1f, "Snap inmediato debe centrar posición X.");
        }

        [Test]
        public void T07_TouchInputManager_DefaultSettings_AreTunedForMobileUX()
        {
            var go = new GameObject("Test_TouchInputManager");
            spawnedGameObjects.Add(go);

            var manager = go.AddComponent<TouchInputManager>();

            Assert.AreEqual(0.25f, manager.tapThreshold, 0.001f, "tapThreshold debe ser 0.25s.");
            Assert.AreEqual(12.0f, manager.dragThreshold, 0.001f, "dragThreshold debe ser 12 píxeles.");
            Assert.AreEqual(0.6f, manager.longPressDuration, 0.001f, "longPressDuration debe ser 0.6s.");
            Assert.AreEqual(0.05f, manager.pinchZoomSensitivity, 0.001f, "pinchZoomSensitivity debe ser 0.05f.");
        }

        [Test]
        public void T08_MobileTouchControlsUI_OpacityClamping_AndPreferences()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            var canvasGO = new GameObject("Test_Canvas", typeof(RectTransform), typeof(Canvas));
            spawnedGameObjects.Add(canvasGO);
            var canvas = canvasGO.GetComponent<Canvas>();

            var ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl, "MobileTouchControlsUI debe instalarse correctamente cuando simulateMobileInEditor=true.");

            // Opacidad mínima
            ctrl.SetOpacity(0.05f, save: false);
            Assert.AreEqual(0.20f, ctrl.currentOpacity, 0.001f, "Opacidad inferior a 0.20 debe acotarse a 0.20f.");

            // Opacidad máxima
            ctrl.SetOpacity(2.0f, save: false);
            Assert.AreEqual(1.0f, ctrl.currentOpacity, 0.001f, "Opacidad superior a 1.0 debe acotarse a 1.0f.");

            // Opacidad intermedia válida
            ctrl.SetOpacity(0.70f, save: false);
            Assert.AreEqual(0.70f, ctrl.currentOpacity, 0.001f, "Opacidad válida debe asignarse fielmente.");
        }

        [Test]
        public void T09_MobileTouchControlsUI_PositionClamping_StaysWithinCanvas()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            var canvasGO = new GameObject("Test_Canvas", typeof(RectTransform), typeof(Canvas));
            spawnedGameObjects.Add(canvasGO);
            var canvas = canvasGO.GetComponent<Canvas>();
            var canvasRect = canvasGO.GetComponent<RectTransform>();
            canvasRect.sizeDelta = new Vector2(1920f, 1080f);

            var ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl);

            // Coordenada negativa extrema
            ctrl.SetPosition(new Vector2(-500f, -500f), save: false);
            Assert.GreaterOrEqual(ctrl.joystickBase.anchoredPosition.x, 10f, "X debe ser al menos 10px desde el borde.");
            Assert.GreaterOrEqual(ctrl.joystickBase.anchoredPosition.y, 10f, "Y debe ser al menos 10px desde el borde.");

            // Reset a posición por defecto
            ctrl.ResetToDefaultPosition();
            Assert.AreEqual(new Vector2(36f, 36f), ctrl.joystickBase.anchoredPosition, "Reset debe restaurar posición canónica (36, 36).");
        }

        [Test]
        public void T10_MobileTouchControlsUI_FloatingMode_ToggleAndPreferences()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            var canvasGO = new GameObject("Test_Canvas", typeof(RectTransform), typeof(Canvas));
            spawnedGameObjects.Add(canvasGO);
            var canvas = canvasGO.GetComponent<Canvas>();

            var ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl);

            ctrl.SetFloatingMode(true, save: false);
            Assert.IsTrue(ctrl.isFloatingMode, "Modo flotante debe ser true tras SetFloatingMode(true).");

            ctrl.SetFloatingMode(false, save: false);
            Assert.IsFalse(ctrl.isFloatingMode, "Modo flotante debe ser false tras SetFloatingMode(false).");
        }

        [Test]
        public void T11_PlayerController_TouchInput_ClampsMagnitudeAndDirection()
        {
            var playerGO = new GameObject("Test_PlayerAvatar_Chef");
            spawnedGameObjects.Add(playerGO);

            var spriteRenderer = playerGO.AddComponent<SpriteRenderer>();
            var playerCtrl = playerGO.AddComponent<PlayerController>();

            // Asignar vector de magnitud mayor a 1 (ej. (3, 4) con magnitud 5)
            playerCtrl.SetTouchInput(new Vector2(3f, 4f));

            Assert.LessOrEqual(playerCtrl.touchMoveInput.magnitude, 1.0001f, "La magnitud del input táctil debe acotarse a 1.0f.");
            Assert.AreEqual(0.6f, playerCtrl.touchMoveInput.x, 0.001f, "Dirección normalizada X debe ser 0.6f.");
            Assert.AreEqual(0.8f, playerCtrl.touchMoveInput.y, 0.001f, "Dirección normalizada Y debe ser 0.8f.");

            // Input en reposo
            playerCtrl.SetTouchInput(Vector2.zero);
            Assert.AreEqual(Vector2.zero, playerCtrl.touchMoveInput, "Input táctil en reposo debe ser (0,0).");
        }

        [Test]
        public void T12_BuildAndroid_RequiredScenes_MatchCanonicalOrderAndExistOnDisk()
        {
            Assert.IsNotNull(BuildAndroid.RequiredScenes, "BuildAndroid.RequiredScenes no debe ser nulo.");
            Assert.AreEqual(6, BuildAndroid.RequiredScenes.Length, "Deben existir exactamente 6 escenas requeridas.");

            string[] expectedScenes =
            {
                "Assets/_Projet/Scenes/00_Boot.unity",
                "Assets/_Projet/Scenes/01_MainMenu.unity",
                "Assets/_Projet/Scenes/02_Restaurant.unity",
                "Assets/_Projet/Scenes/03_Prologue.unity",
                "Assets/_Projet/Scenes/02_Restaurant_Plaza.unity",
                "Assets/_Projet/Scenes/04_ShopInterior.unity"
            };

            CollectionAssert.AreEqual(expectedScenes, BuildAndroid.RequiredScenes, "Las escenas deben coincidir con la lista canónica.");

            foreach (var scenePath in BuildAndroid.RequiredScenes)
            {
                Assert.IsTrue(File.Exists(scenePath), $"La escena requerida debe existir físicamente en disco: {scenePath}");
            }

            var enabledScenes = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => s.path)
                .ToList();

            foreach (var req in BuildAndroid.RequiredScenes)
            {
                Assert.IsTrue(enabledScenes.Contains(req), $"La escena {req} debe estar habilitada en EditorBuildSettings.");
            }
        }

        [Test]
        public void T13_AndroidPlayerSettings_PackageIdentityAndArchitectures_MeetGooglePlayStandard()
        {
            string appId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            Assert.AreEqual("com.seba5010.villadelchef", appId, "El ID de paquete Android debe ser com.seba5010.villadelchef.");

            int minSdk = (int)PlayerSettings.Android.minSdkVersion;
            Assert.GreaterOrEqual(minSdk, 26, "El minSdkVersion de Android debe ser al menos API 26 (Android 8.0 Oreo).");

            AndroidArchitecture arch = PlayerSettings.Android.targetArchitectures;
            bool hasArm64 = (arch & AndroidArchitecture.ARM64) != 0;
            Assert.IsTrue(hasArm64, "El build de Android debe incluir obligatoriamente arquitectura ARM64 (64-bit Google Play requirement).");

            Assert.AreEqual("Seba5010", PlayerSettings.companyName, "El companyName oficial debe ser Seba5010.");
            Assert.AreEqual("Villa del Chef", PlayerSettings.productName, "El productName oficial debe ser Villa del Chef.");
        }

        [Test]
        public void T14_MobileTouchSprites_ExistInResources_AndFollowPixelArtContracts()
        {
            Sprite joystickBase = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_base");
            Assert.IsNotNull(joystickBase, "El sprite ui_touch_joystick_base debe existir en Resources/UI/Touch/.");
            Assert.AreEqual(16f, joystickBase.pixelsPerUnit, 0.001f, "PPU debe ser estrictamente 16 para ui_touch_joystick_base.");

            Sprite joystickKnob = Resources.Load<Sprite>("UI/Touch/ui_touch_joystick_knob");
            Assert.IsNotNull(joystickKnob, "El sprite ui_touch_joystick_knob debe existir en Resources/UI/Touch/.");
            Assert.AreEqual(16f, joystickKnob.pixelsPerUnit, 0.001f, "PPU debe ser estrictamente 16 para ui_touch_joystick_knob.");

            Sprite actionBtn = Resources.Load<Sprite>("UI/Touch/ui_touch_action_button");
            Assert.IsNotNull(actionBtn, "El sprite ui_touch_action_button debe existir en Resources/UI/Touch/.");
            Assert.AreEqual(16f, actionBtn.pixelsPerUnit, 0.001f, "PPU debe ser estrictamente 16 para ui_touch_action_button.");
        }
    }
}
#endif
