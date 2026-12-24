using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor.Tests
{
    public class TactilEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData _mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => _mockData;
                set => _mockData = value ?? new SaveData();
            }

            public override SaveData SaveData => _mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private bool _previousSimulateMobile;
        private float _previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            _previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            _previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            CleanSingletons();
            InstallMockSaveManager();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                MobileTouchControlsUI.simulateMobileInEditor = _previousSimulateMobile;
                CleanSingletons();
                for (int i = _createdObjects.Count - 1; i >= 0; i--)
                {
                    if (_createdObjects[i] != null)
                        UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
                _createdObjects.Clear();
            }
            finally
            {
                Time.timeScale = _previousTimeScale > 0f ? _previousTimeScale : 1f;
            }
        }

        private T Track<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go.AddComponent<T>();
        }

        private GameObject TrackGO(string name, params Type[] components)
        {
            var go = new GameObject(name, components);
            _createdObjects.Add(go);
            return go;
        }

        private void InstallMockSaveManager()
        {
            var mock = Track<MockSaveManager>("MockSaveManager");
            SetStaticField(typeof(SaveManager), "_instance", mock);
        }

        private void CleanSingletons()
        {
            DestroyExisting<MobileTouchControlsUI>();
            DestroyExisting<VirtualJoystick>();
            DestroyExisting<TouchInputManager>();
            DestroyExisting<CameraController2D>();
            DestroyExisting<PlayerController>();
            DestroyExisting<PauseMenuUI>();
            DestroyExisting<PhoneUIController>();
            DestroyExisting<SaveManager>();
            DestroyExisting<EventSystem>();

            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            SetStaticProperty(typeof(VirtualJoystick), "Instance", null);
            SetStaticProperty(typeof(TouchInputManager), "Instance", null);
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(PlayerController), "Instance", null);
            SetStaticField(typeof(PauseMenuUI), "instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticField(typeof(SaveManager), "_instance", null);

            InvokeStatic(typeof(UIInputFocusGuard), "ResetForTests");
        }

        private static void DestroyExisting<T>() where T : Component
        {
            T[] all = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null)
                    UnityEngine.Object.DestroyImmediate(all[i].gameObject);
            }
        }

        private static MethodInfo FindMethod(Type type, string name, BindingFlags flags)
        {
            while (type != null)
            {
                MethodInfo m = type.GetMethod(name, flags | BindingFlags.DeclaredOnly);
                if (m != null) return m;
                type = type.BaseType;
            }
            return null;
        }

        private static FieldInfo FindField(Type type, string name, BindingFlags flags)
        {
            while (type != null)
            {
                FieldInfo f = type.GetField(name, flags | BindingFlags.DeclaredOnly);
                if (f != null) return f;
                type = type.BaseType;
            }
            return null;
        }

        private static object InvokeInstance(object target, string methodName, params object[] args)
        {
            MethodInfo m = FindMethod(target.GetType(), methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(m, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return m.Invoke(target, args);
        }

        private static object InvokeStatic(Type type, string methodName, params object[] args)
        {
            MethodInfo m = FindMethod(type, methodName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(m, $"No se encontró el método estático {type.Name}.{methodName}");
            return m.Invoke(null, args);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo f = FindField(type, fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(null, value);
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            PropertyInfo p = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null) p.SetValue(null, value);
        }

        private static T GetInstanceField<T>(object target, string fieldName)
        {
            FieldInfo f = FindField(target.GetType(), fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            return (T)f.GetValue(target);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo f = FindField(target.GetType(), fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            f.SetValue(target, value);
        }

        private Canvas CreateTestCanvas()
        {
            GameObject canvasGO = TrackGO("TestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            return canvas;
        }

        private CameraController2D CreateCameraController(Vector2 minBounds, Vector2 maxBounds)
        {
            GameObject camGO = TrackGO("TestCamera", typeof(Camera), typeof(CameraController2D));
            camGO.tag = "MainCamera";
            var cam = camGO.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            var controller = camGO.GetComponent<CameraController2D>();
            controller.targetCamera = cam;
            controller.useCustomBounds = true;
            controller.minBounds = minBounds;
            controller.maxBounds = maxBounds;
            controller.baseMinBounds = minBounds;
            controller.baseMaxBounds = maxBounds;
            controller.SetZoom(cam.orthographicSize);
            SetStaticProperty(typeof(CameraController2D), "Instance", controller);
            return controller;
        }

        [Test]
        public void ControlesTactiles_EnPC_QuedanDesactivados()
        {
            MobileTouchControlsUI.simulateMobileInEditor = false;
            Canvas canvas = CreateTestCanvas();

            MobileTouchControlsUI installed = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNull(installed);

            GameObject preInstalled = TrackGO("PreInstalledTouch", typeof(RectTransform), typeof(MobileTouchControlsUI));
            preInstalled.transform.SetParent(canvas.transform, false);
            var ctrl = preInstalled.GetComponent<MobileTouchControlsUI>();
            InvokeInstance(ctrl, "OnEnable");
            Assert.IsFalse(preInstalled.activeSelf, "MobileTouchControlsUI debe desactivarse en PC.");

            GameObject vjGO = TrackGO("TestVirtualJoystick", typeof(RectTransform), typeof(VirtualJoystick));
            vjGO.transform.SetParent(canvas.transform, false);
            var vj = vjGO.GetComponent<VirtualJoystick>();
            InvokeInstance(vj, "Awake");
            Assert.IsFalse(vjGO.activeSelf, "VirtualJoystick debe desactivarse en PC.");
        }

        [Test]
        public void ToqueQueEmpiezaSobreUI_NoMueveLaCamara_R32()
        {
            CameraController2D camCtrl = CreateCameraController(new Vector2(-20f, -20f), new Vector2(20f, 20f));
            camCtrl.isFollowing = false;
            Vector3 initialTarget = camCtrl.TargetPosition;

            TouchInputManager touchMgr = Track<TouchInputManager>("TouchInputManager");
            SetStaticProperty(typeof(TouchInputManager), "Instance", touchMgr);
            SetInstanceField(touchMgr, "mainCamera", camCtrl.targetCamera);

            touchMgr.ProcessSingleTouch(TouchPhase.Began, new Vector2(100f, 100f), Vector2.zero, isOverUI: true);
            Assert.IsTrue(touchMgr.TouchStartedOnUI);

            touchMgr.ProcessSingleTouch(TouchPhase.Moved, new Vector2(260f, 240f), new Vector2(160f, 140f), isOverUI: false);
            Assert.AreEqual(initialTarget, camCtrl.TargetPosition, "Un toque iniciado sobre UI no debe panear la cámara al moverse fuera.");

            touchMgr.ProcessSingleTouch(TouchPhase.Ended, new Vector2(260f, 240f), Vector2.zero, isOverUI: false);
            Assert.IsFalse(touchMgr.TouchStartedOnUI);
        }

        [Test]
        public void PellizcoZoom_AlLevantarUnDedo_NoSaltaNiInvierte()
        {
            CameraController2D camCtrl = CreateCameraController(new Vector2(-20f, -20f), new Vector2(20f, 20f));
            TouchInputManager touchMgr = Track<TouchInputManager>("TouchInputManager");
            SetStaticProperty(typeof(TouchInputManager), "Instance", touchMgr);

            // Simular estado de pellizco previo con distancia grande
            SetInstanceField(touchMgr, "prevNewInputPinchDistance", 320f);
            SetInstanceField(touchMgr, "pinchBlocked", false);

            // Al soltar todos los dedos o quedar < 2 dedos, CancelTouch reinicia prevNewInputPinchDistance
            InvokeInstance(touchMgr, "CancelTouch");
            float resetDist = GetInstanceField<float>(touchMgr, "prevNewInputPinchDistance");
            Assert.Less(resetDist, 0f, "prevNewInputPinchDistance debe reiniciarse a < 0 al terminar o interrumpirse el pellizco.");

            // Verificar que Zoom responde de forma monotónica y sin invertir
            float zoomAntes = camCtrl.TargetZoom;
            camCtrl.Zoom(10f);
            Assert.Less(camCtrl.TargetZoom, zoomAntes, "Separar dedos (delta positivo) debe acercar (reducir orthographicSize).");
        }

        [Test]
        public void Joystick_AlAbrirTelefonoOPausa_SeReiniciaYNoQuedaPegado()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            Canvas canvas = CreateTestCanvas();
            var player = Track<PlayerController>("Player");
            SetStaticProperty(typeof(PlayerController), "Instance", player);

            MobileTouchControlsUI ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl);
            ctrl.SetPosition(new Vector2(36f, 36f), save: false);

            var eventSystem = Track<EventSystem>("EventSystem");
            var pointer = new PointerEventData(eventSystem)
            {
                position = new Vector2(120f, 60f)
            };

            ctrl.HandleJoystickDown(pointer);
            Assert.Greater(player.touchMoveInput.sqrMagnitude, 0.01f, "El joystick debe enviar movimiento al jugador.");

            // Simular apertura de pausa (Bloquea mundo)
            PauseMenuUI pause = Track<PauseMenuUI>("PauseMenuUI");
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            InvokeInstance(pause, "Pause");
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            // Update de MobileTouchControlsUI y PlayerController deben limpiar el joystick y touchMoveInput
            InvokeInstance(ctrl, "Update");
            InvokeInstance(player, "ResetMovementInputState");

            Assert.AreEqual(Vector2.zero, ctrl.InputVector, "InputVector del joystick debe volver a cero al pausar.");
            Assert.AreEqual(Vector2.zero, ctrl.joystickKnob.anchoredPosition, "El knob visual debe volver al centro al pausar.");
            Assert.AreEqual(Vector2.zero, player.touchMoveInput, "PlayerController.touchMoveInput no debe quedar pegado tras pausar.");

            // Al reanudar, el jugador no debe moverse solo
            InvokeInstance(pause, "Resume");
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            InvokeInstance(player, "ReadMovementInput");
            Assert.AreEqual(Vector2.zero, player.MoveInput, "El jugador no debe seguir moviéndose al volver de la pausa.");
        }

        [Test]
        public void BotonDeAccion_SoloTieneUnListenerDeClic()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            Canvas canvas = CreateTestCanvas();
            MobileTouchControlsUI ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            Assert.IsNotNull(ctrl);
            ctrl.SetPosition(new Vector2(36f, 36f), save: false);
            Assert.IsNotNull(ctrl.actionButton);

            // Llamar BuildUIIfMissing de nuevo no debe duplicar el botón ni sus listeners
            ctrl.BuildUIIfMissing();
            Assert.AreEqual(0, ctrl.actionButton.onClick.GetPersistentEventCount());

            // Verificar que solo hay 1 hijo MobileActionButton bajo el controlador
            int actionButtons = 0;
            for (int i = 0; i < ctrl.transform.childCount; i++)
            {
                if (ctrl.transform.GetChild(i).name == "MobileActionButton") actionButtons++;
            }
            Assert.AreEqual(1, actionButtons, "No deben duplicarse instancias del botón de acción.");
        }

        [Test]
        public void Camara_NoSaleDeLimitesDelEdificio_YExpandeSoloHabitacionesDesbloqueadas()
        {
            Vector2 baseMin = new Vector2(-9f, -12f);
            Vector2 baseMax = new Vector2(9f, 6f);
            CameraController2D camCtrl = CreateCameraController(baseMin, baseMax);
            camCtrl.SetupInteriorFollowCamera(baseMin, baseMax, zoom: 5f, minZ: 3.5f, maxZ: 7.5f);

            // Habitación bloqueada no debe expandir límites
            var lockedRoom = Track<RestaurantExpansionRoom>("LockedRoom");
            lockedRoom.expansionID = "exp_crops";
            lockedRoom.roomBounds = new Rect(-25f, -12f, 16f, 18f);
            lockedRoom.ApplyLockState(false, notifyCamera: true);

            Assert.AreEqual(baseMin, camCtrl.minBounds, "Una habitación bloqueada no debe expandir los límites de cámara.");
            Assert.AreEqual(baseMax, camCtrl.maxBounds);

            // Pan extremo no debe sacar a la cámara de los límites del edificio base
            camCtrl.Pan(new Vector2(500f, 500f));
            Assert.GreaterOrEqual(camCtrl.TargetPosition.x, camCtrl.minBounds.x);
            Assert.LessOrEqual(camCtrl.TargetPosition.x, camCtrl.maxBounds.x);
            Assert.GreaterOrEqual(camCtrl.TargetPosition.y, camCtrl.minBounds.y);
            Assert.LessOrEqual(camCtrl.TargetPosition.y, camCtrl.maxBounds.y);

            // Al desbloquear la habitación, los límites se expanden para incluirla
            lockedRoom.ApplyLockState(true, notifyCamera: true);
            Assert.AreEqual(-25f, camCtrl.minBounds.x, 0.01f, "Al desbloquear habitación, minBounds.x debe expandirse.");
        }

        [Test]
        public void Controles_SeReactivanAlVolverDeTelefonoYPausa()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            Canvas canvas = CreateTestCanvas();
            MobileTouchControlsUI ctrl = MobileTouchControlsUI.EnsureInstalled(canvas);
            var player = Track<PlayerController>("Player");
            SetStaticProperty(typeof(PlayerController), "Instance", player);

            // 1. Abrir y cerrar teléfono
            var phoneGO = TrackGO("PhoneMock", typeof(PhoneUIController));
            var phone = phoneGO.GetComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phone);
            SetInstanceField(phone, "opened", true);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera, "El teléfono abierto debe bloquear los controles del mundo.");

            phone.ForceClosePhone();
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera, "Al cerrar el teléfono deben reactivarse los controles.");

            // 2. Abrir y cerrar pausa
            PauseMenuUI pause = Track<PauseMenuUI>("PauseMenuUI");
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            InvokeInstance(pause, "Pause");
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            Assert.AreEqual(0f, Time.timeScale);

            InvokeInstance(pause, "Resume");
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera, "Al reanudar desde pausa deben reactivarse los controles.");
            Assert.AreEqual(1f, Time.timeScale);

            // 3. Verificar que el joystick vuelve a responder tras reanudar
            var eventSystem = Track<EventSystem>("EventSystem");
            var pointer = new PointerEventData(eventSystem) { position = new Vector2(120f, 60f) };
            ctrl.HandleJoystickDown(pointer);
            Assert.Greater(player.touchMoveInput.sqrMagnitude, 0.01f, "El joystick debe volver a responder tras cerrar teléfono y pausa.");
        }
    }
}
