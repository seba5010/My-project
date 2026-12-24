#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Interaction;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_FIX_TACTIL")]
    [Category("MobileAndCamera")]
    public class FixTactilEditModeTests
    {
        private sealed class MockInteractable : MonoBehaviour, IInteractable
        {
            public bool WasInteracted { get; private set; }
            public string InteractionPrompt => "Mock";
            public bool CanInteract => true;

            public void Interact()
            {
                WasInteracted = true;
            }
        }

        private readonly List<GameObject> spawned = new List<GameObject>();
        private bool prevSimulateMobile;

        [SetUp]
        public void SetUp()
        {
            prevSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            spawned.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = prevSimulateMobile;

            SetStaticProperty(typeof(PhoneUIController), "Instance", null);
            SetStaticProperty(typeof(BuildManager), "Instance", null);
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(TouchInputManager), "Instance", null);
            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            SetStaticProperty(typeof(PlayerController), "Instance", null);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        [Test]
        public void TouchInputManager_HandleTap_BlockedWhenPhoneOpen()
        {
            var camGO = Track(new GameObject("FixTactil_Cam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);

            var targetGO = Track(new GameObject("FixTactil_Interactable"));
            targetGO.transform.position = Vector3.zero;
            var col = targetGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2f, 2f);
            var mock = targetGO.AddComponent<MockInteractable>();

            var timGO = Track(new GameObject("FixTactil_TIM"));
            var tim = timGO.AddComponent<TouchInputManager>();
            SetStaticProperty(typeof(TouchInputManager), "Instance", tim);
            SetInstanceField(tim, "mainCamera", cam);

            var phoneGO = Track(new GameObject("FixTactil_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetInstanceField(phone, "opened", true);

            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            Vector2 screenPos = cam.WorldToScreenPoint(Vector3.zero);
            InvokeInstanceMethod(tim, "HandleTap", screenPos);

            Assert.IsFalse(mock.WasInteracted, "HandleTap no debe interactuar con el mundo cuando hay un panel abierto (PhoneUIController).");
        }

        [Test]
        public void PlayerController_TryInteractWithNearby_BlockedWhenPhoneOpen()
        {
            var playerGO = Track(new GameObject("FixTactil_Player"));
            playerGO.transform.position = Vector3.zero;
            var player = playerGO.AddComponent<PlayerController>();
            SetStaticProperty(typeof(PlayerController), "Instance", player);

            var targetGO = Track(new GameObject("FixTactil_NearbyInteractable"));
            targetGO.transform.position = new Vector3(0.3f, 0f, 0f);
            var col = targetGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);
            var mock = targetGO.AddComponent<MockInteractable>();

            var phoneGO = Track(new GameObject("FixTactil_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetInstanceField(phone, "opened", true);

            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            player.TryInteractWithNearby();

            Assert.IsFalse(mock.WasInteracted, "TryInteractWithNearby no debe interactuar con el mundo cuando PhoneUIController bloquea el input.");
        }

        [Test]
        public void MobileTouchControlsUI_OnApplicationFocusFalse_AndPauseTrue_ResetsJoystickAndPlayerInput()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            var playerGO = Track(new GameObject("FixTactil_Player"));
            var player = playerGO.AddComponent<PlayerController>();
            SetStaticProperty(typeof(PlayerController), "Instance", player);

            var canvasGO = Track(new GameObject("FixTactil_Canvas", typeof(RectTransform), typeof(Canvas)));
            var controlsGO = Track(new GameObject("FixTactil_MobileControls", typeof(RectTransform)));
            controlsGO.transform.SetParent(canvasGO.transform, false);
            var controls = controlsGO.AddComponent<MobileTouchControlsUI>();
            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", controls);
            controls.BuildUIIfMissing();

            // Simular joystick activo manualmente + input en PlayerController
            SetInstanceField(controls, "inputVector", new Vector2(0.8f, 0.4f));
            player.SetTouchInput(new Vector2(0.8f, 0.4f));
            Assert.Greater(controls.InputVector.sqrMagnitude, 0.01f);
            Assert.Greater(player.touchMoveInput.sqrMagnitude, 0.01f);

            InvokeInstanceMethod(controls, "OnApplicationFocus", false);
            Assert.AreEqual(Vector2.zero, controls.InputVector, "OnApplicationFocus(false) debe resetear InputVector del joystick.");
            Assert.AreEqual(Vector2.zero, player.touchMoveInput, "OnApplicationFocus(false) debe resetear touchMoveInput del jugador.");

            SetInstanceField(controls, "inputVector", new Vector2(-0.5f, 0.6f));
            player.SetTouchInput(new Vector2(-0.5f, 0.6f));

            InvokeInstanceMethod(controls, "OnApplicationPause", true);
            Assert.AreEqual(Vector2.zero, controls.InputVector, "OnApplicationPause(true) debe resetear InputVector del joystick.");
            Assert.AreEqual(Vector2.zero, player.touchMoveInput, "OnApplicationPause(true) debe resetear touchMoveInput del jugador.");
        }

        [Test]
        public void TouchInputManager_OnApplicationFocusFalse_AndPauseTrue_ResetsTouchState()
        {
            var camGO = Track(new GameObject("FixTactil_Cam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;

            var timGO = Track(new GameObject("FixTactil_TIM"));
            var tim = timGO.AddComponent<TouchInputManager>();
            SetStaticProperty(typeof(TouchInputManager), "Instance", tim);
            SetInstanceField(tim, "mainCamera", cam);

            tim.ProcessSingleTouch(TouchPhase.Began, new Vector2(200f, 200f), Vector2.zero, false);
            Assert.IsTrue((bool)GetInstanceField(tim, "singleTouchActive"));

            InvokeInstanceMethod(tim, "OnApplicationFocus", false);
            Assert.IsFalse((bool)GetInstanceField(tim, "singleTouchActive"), "OnApplicationFocus(false) debe cancelar singleTouchActive.");

            tim.ProcessSingleTouch(TouchPhase.Began, new Vector2(200f, 200f), Vector2.zero, false);
            Assert.IsTrue((bool)GetInstanceField(tim, "singleTouchActive"));

            InvokeInstanceMethod(tim, "OnApplicationPause", true);
            Assert.IsFalse((bool)GetInstanceField(tim, "singleTouchActive"), "OnApplicationPause(true) debe cancelar singleTouchActive.");
        }

        [Test]
        public void CameraController2D_HandleMouseWheelZoom_BlockedWhenPhoneOpen()
        {
            var camGO = Track(new GameObject("FixTactil_CamCtrl"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 6f;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.SetZoom(6f);

            var phoneGO = Track(new GameObject("FixTactil_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetInstanceField(phone, "opened", true);

            Assert.IsTrue((bool)GetInstanceProperty(camCtrl, "IsCameraInputBlocked"));

            float zoomBefore = camCtrl.TargetZoom;
            InvokeInstanceMethod(camCtrl, "HandleMouseWheelZoom");
            camCtrl.Zoom(2f);

            Assert.AreEqual(zoomBefore, camCtrl.TargetZoom, 0.001f, "El zoom debe permanecer bloqueado cuando la UI modal/teléfono está abierta.");
        }

        [Test]
        public void MobileTouchControlsUI_HiddenOnPC_R28()
        {
            MobileTouchControlsUI.simulateMobileInEditor = false;

            var canvasGO = Track(new GameObject("FixTactil_CanvasPC", typeof(RectTransform), typeof(Canvas)));
            var installed = MobileTouchControlsUI.EnsureInstalled(canvasGO.GetComponent<Canvas>());
            Assert.IsNull(installed, "R28: en PC EnsureInstalled debe retornar null y no crear controles táctiles.");

            var controlsGO = Track(new GameObject("FixTactil_ControlsPC", typeof(RectTransform)));
            controlsGO.transform.SetParent(canvasGO.transform, false);
            var controls = controlsGO.AddComponent<MobileTouchControlsUI>();
            InvokeInstanceMethod(controls, "Awake");
            Assert.IsFalse(controlsGO.activeSelf, "R28: en PC Awake debe desactivar el GameObject de controles táctiles.");
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void SetStaticProperty(System.Type type, string name, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var prop = type.GetProperty(name, flags);
            if (prop != null && prop.GetSetMethod(true) != null)
            {
                prop.SetValue(null, value);
                return;
            }

            string[] candidateFields =
            {
                $"<{name}>k__BackingField",
                "active",
                "_instance",
                "instance",
                name
            };

            for (int i = 0; i < candidateFields.Length; i++)
            {
                var field = type.GetField(candidateFields[i], flags);
                if (field != null)
                {
                    field.SetValue(null, value);
                    return;
                }
            }

            Assert.Fail($"No se encontró setter ni campo backing estático para '{type.Name}.{name}'.");
        }

        private static void SetInstanceField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }

        private static object GetInstanceField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field?.GetValue(target);
        }

        private static object GetInstanceProperty(object target, string name)
        {
            var prop = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return prop?.GetValue(target);
        }

        private static void InvokeInstanceMethod(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            method?.Invoke(target, args);
        }
    }
}
#endif
