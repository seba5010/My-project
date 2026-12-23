#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_TACTIL")]
    [Category("MobileAndCamera")]
    public class QaTactilEditModeTests
    {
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

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();

        }

        [Test]
        public void UIInputFocusGuard_AllowsBuilding_BlocksOpenPhone()
        {
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            var buildGO = Track(new GameObject("QATactil_Build"));
            var build = buildGO.AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), "Instance", build);
            build.isBuildMode = true;

            Assert.IsTrue(UIInputFocusGuard.IsBuildModeActive);
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            build.isBuildMode = false;
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            var phoneGO = Track(new GameObject("QATactil_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetPrivateField(phone, "opened", true);

            Assert.IsTrue(UIInputFocusGuard.IsPhoneBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
        }

        [Test]
        public void CameraController2D_AllowsConstructionPanAndZoom_BlocksOpenPhone()
        {
            var camGO = Track(new GameObject("QATactil_Cam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.0f;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.SetZoom(6.0f);
            camCtrl.isFollowing = true;

            var buildGO = Track(new GameObject("QATactil_Build"));
            var build = buildGO.AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), "Instance", build);
            build.isBuildMode = true;

            Vector3 posBefore = camCtrl.TargetPosition;
            float zoomBefore = camCtrl.TargetZoom;

            camCtrl.Pan(new Vector2(5f, 5f));
            camCtrl.Zoom(10f);

            Assert.IsFalse(camCtrl.isFollowing);
            Assert.AreNotEqual(posBefore, camCtrl.TargetPosition);
            Assert.Less(camCtrl.TargetZoom, zoomBefore);

            posBefore = camCtrl.TargetPosition;
            zoomBefore = camCtrl.TargetZoom;
            camCtrl.isFollowing = true;
            build.isBuildMode = false;

            var phoneGO = Track(new GameObject("QATactil_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetPrivateField(phone, "opened", true);

            camCtrl.Pan(new Vector2(5f, 5f));
            camCtrl.Zoom(10f);

            Assert.IsTrue(camCtrl.isFollowing, "Con el telefono abierto en restaurante el pan no debe mover la camara.");
            Assert.AreEqual(posBefore, camCtrl.TargetPosition);
            Assert.AreEqual(zoomBefore, camCtrl.TargetZoom, 0.001f);
        }

        [Test]
        public void CameraController2D_FollowsPlayer_WithinRestaurantAndExpansionBounds()
        {
            var camGO = Track(new GameObject("QATactil_CamBounds"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = 16f / 9f;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;

            camCtrl.SetupInteriorFollowCamera(new Vector2(-9f, -12f), new Vector2(9f, 6f), 5.0f, 3.5f, 7.5f);
            Assert.AreEqual(new Vector2(-9f, -12f), camCtrl.minBounds);
            Assert.AreEqual(new Vector2(9f, 6f), camCtrl.maxBounds);

            var roomGO = Track(new GameObject("QATactil_ExpansionRoom"));
            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_terrace";
            room.roomBounds = new Rect(9f, -12f, 12f, 18f);
            SetPrivateField(room, "isUnlocked", true);

            camCtrl.RefreshInteriorRoomBounds();
            Assert.AreEqual(new Vector2(-9f, -12f), camCtrl.minBounds);
            Assert.AreEqual(new Vector2(21f, 6f), camCtrl.maxBounds);
        }

        [Test]
        public void MobileTouchControlsUI_AllowsConstructionJoystick_ResetsWithPhone()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var canvasGO = Track(new GameObject("QATactil_Canvas", typeof(Canvas), typeof(CanvasScaler)));
            var canvas = canvasGO.GetComponent<Canvas>();
            var ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl);
            Track(ctrl.gameObject);

            var buildGO = Track(new GameObject("QATactil_Build"));
            var build = buildGO.AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), "Instance", build);
            build.isBuildMode = true;

            var evSysGO = Track(new GameObject("QATactil_EventSystem", typeof(EventSystem)));
            var ped = new PointerEventData(evSysGO.GetComponent<EventSystem>())
            {
                position = new Vector2(120f, 120f)
            };

            ctrl.HandleJoystickDown(ped);
            ctrl.HandleJoystickDrag(ped);
            Assert.AreNotEqual(Vector2.zero, ctrl.InputVector);
            build.isBuildMode = false;
            var phone = Track(new GameObject("QATactil_Phone")).AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetPrivateField(phone, "opened", true);
            ctrl.HandleJoystickDrag(ped);
            Assert.AreEqual(Vector2.zero, ctrl.InputVector);
        }

        [Test]
        public void TouchInputManager_ProcessSingleTouch_OverUI_NeverPansCamera()
        {
            var camGO = Track(new GameObject("QATactil_TouchCam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            SetStaticProperty(typeof(CameraController2D), "Instance", camCtrl);

            var touchGO = Track(new GameObject("QATactil_TouchMgr"));
            var touchMgr = touchGO.AddComponent<TouchInputManager>();
            SetStaticProperty(typeof(TouchInputManager), "Instance", touchMgr);

            Vector3 initialPos = camCtrl.TargetPosition;
            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(50f, 50f), Vector2.zero, true);
            Assert.IsTrue(touchMgr.TouchStartedOnUI);

            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(400f, 300f), new Vector2(350f, 250f), false);
            Assert.IsTrue(camCtrl.isFollowing);
            Assert.AreEqual(initialPos, camCtrl.TargetPosition);

            touchMgr.ProcessSingleTouch(TouchPhase.Ended, new Vector2(400f, 300f), Vector2.zero, false);
            Assert.IsFalse(touchMgr.TouchStartedOnUI);
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void SetStaticProperty(System.Type type, string propName, object value)
        {
            if (type == typeof(PhoneUIController) && propName == "Instance")
            {
                type.GetField("active", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, value);
                return;
            }
            var prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            var backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static)
                ?? type.GetField(propName, BindingFlags.NonPublic | BindingFlags.Static);
            backing?.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            field?.SetValue(target, value);
        }
    }
}
#endif
