#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Tests
{
    [Category("VDC_FIX_PRIMERA2_BAJOS")]
    public class FixPrimera2BajosEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            ClearSingletons();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = spawned.Count - 1; i >= 0; i--)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
            ClearSingletons();
        }

        private static void ClearSingletons()
        {
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(TouchInputManager), "Instance", null);
            SetStaticProperty(typeof(BuildManager), "Instance", null);
            SetStaticProperty(typeof(OrderBoardUI), "Instance", null);
            SetStaticProperty(typeof(PhoneUIController), "Instance", null);
            SetStaticProperty(typeof(TutorialUI), "Instance", null);
            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", null);
        }

        [Test]
        public void TouchInputManager_BlocksPanWhenModalOpen_AllowsPanInBuildMode()
        {
            var camGO = Track(new GameObject("FixBajos_Cam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.pixelRect = new Rect(0f, 0f, 1920f, 1080f);
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            SetStaticProperty(typeof(CameraController2D), "Instance", camCtrl);
            camCtrl.isFollowing = true;

            var touchGO = Track(new GameObject("FixBajos_Touch"));
            var touchMgr = touchGO.AddComponent<TouchInputManager>();
            SetStaticProperty(typeof(TouchInputManager), "Instance", touchMgr);
            SetPrivateField(touchMgr, "mainCamera", cam);

            var modalGO = Track(new GameObject("FixBajos_OrderBoard", typeof(RectTransform)));
            var orderBoard = modalGO.AddComponent<OrderBoardUI>();
            var modalPanel = Track(new GameObject("FixBajos_OrderBoardPanel", typeof(RectTransform)));
            modalPanel.transform.SetParent(modalGO.transform, false);
            modalPanel.SetActive(true);
            orderBoard.panelRoot = modalPanel;
            SetStaticProperty(typeof(OrderBoardUI), "Instance", orderBoard);

            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Vector3 posWithModal = camCtrl.TargetPosition;

            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(300f, 300f), Vector2.zero, false);
            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(650f, 550f), new Vector2(350f, 250f), false);
            touchMgr.ProcessSingleTouch(TouchPhase.Ended, new Vector2(650f, 550f), Vector2.zero, false);

            Assert.IsTrue(camCtrl.isFollowing, "Con un modal abierto no debe desacoplarse la cámara por paneo.");
            Assert.AreEqual(posWithModal, camCtrl.TargetPosition, "Con un modal abierto el paneo táctil no debe mover la cámara.");

            modalPanel.SetActive(false);
            Assert.IsFalse(UIInputFocusGuard.IsModalBlockingWorld);

            var buildGO = Track(new GameObject("FixBajos_Build"));
            var buildMgr = buildGO.AddComponent<BuildManager>();
            buildMgr.isBuildMode = true;
            SetStaticProperty(typeof(BuildManager), "Instance", buildMgr);

            Vector3 posBeforeBuildPan = camCtrl.TargetPosition;
            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(300f, 300f), Vector2.zero, false);
            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(650f, 550f), new Vector2(350f, 250f), false);
            touchMgr.ProcessSingleTouch(TouchPhase.Ended, new Vector2(650f, 550f), Vector2.zero, false);

            Assert.IsFalse(camCtrl.isFollowing, "En modo construcción sin modal debe permitirse el paneo libre.");
            Assert.AreNotEqual(posBeforeBuildPan, camCtrl.TargetPosition, "En modo construcción la cámara debe desplazarse.");
        }

        [Test]
        public void TutorialTargetIndicator_Hide_ResumesCameraFollowingAfterFocusOn()
        {
            var camGO = Track(new GameObject("FixBajos_TutCam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            SetStaticProperty(typeof(CameraController2D), "Instance", camCtrl);
            camCtrl.isFollowing = true;

            var targetGO = Track(new GameObject("FixBajos_Stove"));
            targetGO.transform.position = new Vector3(12f, -6f, 0f);

            var indicatorGO = Track(new GameObject("FixBajos_Indicator"));
            var indicator = indicatorGO.AddComponent<TutorialTargetIndicator>();
            SetStaticProperty(typeof(TutorialTargetIndicator), "Instance", indicator);

            indicator.PointToTransform(targetGO.transform, "¡A COCINAR!", 1.8f);
            Assert.IsFalse(camCtrl.isFollowing, "FocusOn debe enfocar el objetivo del tutorial.");

            indicator.Hide();
            Assert.IsTrue(camCtrl.isFollowing, "Al cerrar/ocultar el indicador tras FocusOn, la cámara debe volver a seguir al jugador.");
        }

        [Test]
        public void TutorialUI_DisablesBannerRaycastsWhilePhoneOpen_AndRestoresWhenClosed()
        {
            var canvasGO = Track(new GameObject("FixBajos_Canvas", typeof(RectTransform), typeof(Canvas)));
            var tutGO = Track(new GameObject("FixBajos_TutorialUI", typeof(RectTransform)));
            tutGO.transform.SetParent(canvasGO.transform, false);
            var tutUI = tutGO.AddComponent<TutorialUI>();
            SetStaticProperty(typeof(TutorialUI), "Instance", tutUI);
            tutUI.EnsureVisualHierarchy();
            tutUI.ShowTutorialPanel();

            Assert.IsTrue(tutUI.tutorialRaycaster.enabled);
            Assert.IsTrue(tutUI.canvasGroup.interactable);
            Assert.IsTrue(tutUI.canvasGroup.blocksRaycasts);

            var phoneGO = Track(new GameObject("FixBajos_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticProperty(typeof(PhoneUIController), "Instance", phone);
            SetPrivateField(phone, "opened", true);

            tutUI.SyncPhoneRaycastBlock();
            Assert.IsFalse(tutUI.tutorialRaycaster.enabled, "Con el teléfono abierto, el GraphicRaycaster del tutorial debe desactivarse.");
            Assert.IsFalse(tutUI.canvasGroup.interactable, "Con el teléfono abierto, el banner del tutorial no debe ser interactivo.");
            Assert.IsFalse(tutUI.canvasGroup.blocksRaycasts, "Con el teléfono abierto, el banner del tutorial no debe recibir raycasts.");

            SetPrivateField(phone, "opened", false);
            tutUI.SyncPhoneRaycastBlock();
            Assert.IsTrue(tutUI.tutorialRaycaster.enabled, "Al cerrar el teléfono, el GraphicRaycaster del tutorial debe reactivarse.");
            Assert.IsTrue(tutUI.canvasGroup.interactable, "Al cerrar el teléfono, el banner del tutorial debe volver a ser interactivo.");
            Assert.IsTrue(tutUI.canvasGroup.blocksRaycasts, "Al cerrar el teléfono, el banner del tutorial debe volver a recibir raycasts.");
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
                var activeField = type.GetField("active", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.IsNotNull(activeField, $"{type.Name}.active not found");
                activeField.SetValue(null, value);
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
            Assert.IsNotNull(backing, $"{type.Name}.{propName} backing field not found");
            backing.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"{target.GetType().Name}.{fieldName} not found");
            field.SetValue(target, value);
        }
    }
}
#endif
