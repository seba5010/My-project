#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_CAMARA_INTERIOR")]
    [Category("MobileAndCamera")]
    public class CamaraInteriorEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private void Awake()
            {
                // No DontDestroyOnLoad ni I/O en EditMode.
            }
        }

        private readonly List<GameObject> spawned = new List<GameObject>();

        private SaveManager prevSaveManager;
        private CameraController2D prevCamera;
        private TouchInputManager prevTouch;
        private ExpansionManager prevExpansion;
        private BuildManager prevBuild;
        private PhoneUIController prevPhone;
        private CookStationUI prevCook;
        private InventoryUI prevInventory;
        private PauseMenuUI prevPause;

        private static readonly BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            spawned.Clear();
            prevSaveManager = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            prevCamera = GetStaticField<CameraController2D>(typeof(CameraController2D), "<Instance>k__BackingField");
            prevTouch = GetStaticField<TouchInputManager>(typeof(TouchInputManager), "<Instance>k__BackingField");
            prevExpansion = GetStaticField<ExpansionManager>(typeof(ExpansionManager), "<Instance>k__BackingField");
            prevBuild = GetStaticField<BuildManager>(typeof(BuildManager), "<Instance>k__BackingField");
            prevPhone = GetStaticField<PhoneUIController>(typeof(PhoneUIController), "active");
            prevCook = GetStaticField<CookStationUI>(typeof(CookStationUI), "_instance");
            prevInventory = GetStaticField<InventoryUI>(typeof(InventoryUI), "_instance");
            prevPause = GetStaticField<PauseMenuUI>(typeof(PauseMenuUI), "instance");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null)
                        UnityEngine.Object.DestroyImmediate(spawned[i]);
                }
                spawned.Clear();
            }
            finally
            {
                SetStaticField(typeof(SaveManager), "_instance", prevSaveManager);
                SetStaticField(typeof(CameraController2D), "<Instance>k__BackingField", prevCamera);
                SetStaticField(typeof(TouchInputManager), "<Instance>k__BackingField", prevTouch);
                SetStaticField(typeof(ExpansionManager), "<Instance>k__BackingField", prevExpansion);
                SetStaticField(typeof(BuildManager), "<Instance>k__BackingField", prevBuild);
                SetStaticField(typeof(PhoneUIController), "active", prevPhone);
                SetStaticField(typeof(CookStationUI), "_instance", prevCook);
                SetStaticField(typeof(InventoryUI), "_instance", prevInventory);
                SetStaticField(typeof(PauseMenuUI), "instance", prevPause);
            }
        }

        [Test]
        public void R37_SetupInteriorFollowCamera_ConfiguraSeguimientoYZoomPorDefecto()
        {
            var camCtrl = CreateInteriorCamera(16f / 9f);

            Assert.IsTrue(camCtrl.isFollowing);
            Assert.AreEqual(Vector2.zero, camCtrl.followOffset);
            Assert.IsTrue(camCtrl.dynamicRoomBounds);
            Assert.IsTrue(camCtrl.useCustomBounds);
            Assert.AreEqual(5.0f, camCtrl.defaultZoom, 0.001f);
            Assert.AreEqual(5.0f, camCtrl.TargetZoom, 0.001f);
            Assert.AreEqual(5.0f, camCtrl.targetCamera.orthographicSize, 0.001f);
        }

        [Test]
        public void R32_ToqueIniciadoSobreUI_NoMueveCamaraNiDesacoplaSeguimiento()
        {
            var camCtrl = CreateInteriorCamera(9f / 16f);
            var touchGO = Track(new GameObject("QA_Touch"));
            var touch = touchGO.AddComponent<TouchInputManager>();
            SetStaticField(typeof(TouchInputManager), "<Instance>k__BackingField", touch);

            Vector3 posAntes = camCtrl.TargetPosition;
            touch.ProcessSingleTouch(TouchPhase.Began, new Vector2(100f, 100f), Vector2.zero, isOverUI: true);
            touch.ProcessSingleTouch(TouchPhase.Moved, new Vector2(220f, 220f), new Vector2(120f, 120f), isOverUI: false);
            touch.ProcessSingleTouch(TouchPhase.Ended, new Vector2(220f, 220f), Vector2.zero, isOverUI: false);

            Assert.IsTrue(camCtrl.isFollowing);
            Assert.AreEqual(posAntes, camCtrl.TargetPosition);
        }

        [Test]
        [TestCase(9f / 16f)]   // Móvil vertical
        [TestCase(20f / 9f)]  // Móvil horizontal
        [TestCase(16f / 9f)]  // PC 16:9
        public void AspectosMultiples_VistaMasAnchaQueEdificio_CentraSinTemblar(float aspect)
        {
            var camCtrl = CreateInteriorCamera(aspect);
            camCtrl.SetZoom(7.5f);
            camCtrl.targetCamera.orthographicSize = 7.5f;

            var playerGO = Track(new GameObject("QA_Player"));
            playerGO.transform.position = new Vector3(-8.5f, -11.5f, 0f);
            camCtrl.SetTarget(playerGO.transform, snapImmediately: true);

            float horzExtent = 7.5f * aspect;
            if (2f * horzExtent > 18f)
            {
                Assert.AreEqual(0f, camCtrl.TargetPosition.x, 0.001f);
                camCtrl.Pan(new Vector2(-5f, 0f));
                Assert.AreEqual(0f, camCtrl.TargetPosition.x, 0.001f);
                camCtrl.Pan(new Vector2(5f, 0f));
                Assert.AreEqual(0f, camCtrl.TargetPosition.x, 0.001f);
            }
            else
            {
                Assert.GreaterOrEqual(camCtrl.TargetPosition.x - horzExtent, -9f - 0.001f);
                Assert.LessOrEqual(camCtrl.TargetPosition.x + horzExtent, 9f + 0.001f);
            }
        }

        [Test]
        public void Expansiones_AlComprarYAlCargarPartida_AmplianLimitesDeCamara()
        {
            var camCtrl = CreateInteriorCamera(16f / 9f);

            var roomGO = Track(new GameObject("QA_ExpansionRoom"));
            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_terrace";
            room.roomBounds = new Rect(9f, -12f, 12f, 18f);

            // 1. Al comprar expansión (OnExpansionUnlocked)
            var expSO = ScriptableObject.CreateInstance<ExpansionSO>();
            try
            {
                expSO.expansionID = "exp_terrace";
                InvokePrivate(room, "OnEnable");
                GameEvents.TriggerExpansionUnlocked(expSO);

                Assert.IsTrue(room.IsUnlocked);
                Assert.AreEqual(new Vector2(-9f, -12f), camCtrl.minBounds);
                Assert.AreEqual(new Vector2(21f, 6f), camCtrl.maxBounds);
            }
            finally
            {
                InvokePrivate(room, "OnDisable");
                UnityEngine.Object.DestroyImmediate(expSO);
            }

            // 2. Al cargar partida con expansión ya comprada usando SaveManager mock
            room.ApplyLockState(false, notifyCamera: true);
            Assert.AreEqual(new Vector2(9f, 6f), camCtrl.maxBounds);

            var saveGO = Track(new GameObject("QA_MockSave"));
            var mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData();
            mockSave.CurrentSave.unlockedExpansions.Add("exp_terrace");
            SetStaticField(typeof(SaveManager), "_instance", mockSave);

            InvokePrivate(room, "Start");
            Assert.IsTrue(room.IsUnlocked);
            Assert.AreEqual(new Vector2(21f, 6f), camCtrl.maxBounds);
        }

        [Test]
        public void Zoom_RespetaMinMaxYRecalculaLimitesSinQuedarDesplazado()
        {
            var camCtrl = CreateInteriorCamera(16f / 9f);

            camCtrl.Zoom(1000f);
            Assert.AreEqual(camCtrl.minZoom, camCtrl.TargetZoom, 0.001f);

            // Panear al borde izquierdo con zoom mínimo (3.5)
            camCtrl.targetCamera.orthographicSize = camCtrl.minZoom;
            camCtrl.Pan(new Vector2(20f, 0f));
            Assert.Less(camCtrl.TargetPosition.x, -1f);

            // Hacer zoom out hasta maxZoom (7.5): el límite debe recentrar TargetPosition inmediatamente
            camCtrl.Zoom(-1000f);
            Assert.AreEqual(camCtrl.maxZoom, camCtrl.TargetZoom, 0.001f);
            Assert.AreEqual(0f, camCtrl.TargetPosition.x, 0.001f);

            // Verificar que LateUpdate mantiene la posición dentro de límites
            InvokePrivate(camCtrl, "LateUpdate");
            float horzExtent = camCtrl.targetCamera.orthographicSize * camCtrl.targetCamera.aspect;
            if (2f * horzExtent > 18f)
            {
                Assert.AreEqual(0f, camCtrl.transform.position.x, 0.001f);
            }
            else
            {
                Assert.GreaterOrEqual(camCtrl.transform.position.x - horzExtent, camCtrl.minBounds.x - 0.001f);
                Assert.LessOrEqual(camCtrl.transform.position.x + horzExtent, camCtrl.maxBounds.x + 0.001f);
            }
        }

        [Test]
        public void PaneoManualYSeguimiento_NoPeleaAlSoltarYReanudaCoherentemente()
        {
            var camCtrl = CreateInteriorCamera(9f / 16f);
            var playerGO = Track(new GameObject("QA_PlayerFollow"));
            playerGO.transform.position = new Vector3(0f, -3f, 0f);
            camCtrl.SetTarget(playerGO.transform, snapImmediately: true);

            camCtrl.Pan(new Vector2(-2f, 0f));
            Assert.IsFalse(camCtrl.isFollowing);
            Vector3 pannedTarget = camCtrl.TargetPosition;

            // El jugador se mueve mientras isFollowing == false: la cámara no pelea
            playerGO.transform.position = new Vector3(-4f, -3f, 0f);
            InvokePrivate(camCtrl, "LateUpdate");
            Assert.AreEqual(pannedTarget, camCtrl.TargetPosition);

            // Al reanudar seguimiento, vuelve a seguir al jugador
            camCtrl.ResumeFollowing();
            InvokePrivate(camCtrl, "LateUpdate");
            Assert.IsTrue(camCtrl.isFollowing);
            Assert.AreEqual(-4f, camCtrl.TargetPosition.x, 0.001f);
        }

        [Test]
        public void ModalesAbiertos_TelefonoCocinaInventarioYPausa_BloqueanZoomYPaneo()
        {
            var camCtrl = CreateInteriorCamera(16f / 9f);

            // 1. Teléfono
            var phoneGO = Track(new GameObject("QA_Phone"));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phone);
            SetInstanceField(phone, "opened", true);
            AssertPanAndZoomBlocked(camCtrl, "Telefono");
            SetInstanceField(phone, "opened", false);
            SetStaticField(typeof(PhoneUIController), "active", null);

            // 2. Cocina
            var cookGO = Track(new GameObject("QA_Cook"));
            var cook = cookGO.AddComponent<CookStationUI>();
            var cookView = Track(new GameObject("QA_CookView"));
            cookView.SetActive(true);
            SetInstanceField(cook, "view", cookView);
            SetStaticField(typeof(CookStationUI), "_instance", cook);
            AssertPanAndZoomBlocked(camCtrl, "Cocina");
            cookView.SetActive(false);
            SetStaticField(typeof(CookStationUI), "_instance", null);

            // 3. Inventario
            var invGO = Track(new GameObject("QA_Inventory"));
            var inv = invGO.AddComponent<InventoryUI>();
            var invRoot = Track(new GameObject("QA_InventoryRoot"));
            invRoot.SetActive(true);
            inv.panelRoot = invRoot;
            SetStaticField(typeof(InventoryUI), "_instance", inv);
            AssertPanAndZoomBlocked(camCtrl, "Inventario");
            invRoot.SetActive(false);
            SetStaticField(typeof(InventoryUI), "_instance", null);

            // 4. Pausa
            var pauseGO = Track(new GameObject("QA_Pause"));
            var pause = pauseGO.AddComponent<PauseMenuUI>();
            SetInstanceField(pause, "isPaused", true);
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            AssertPanAndZoomBlocked(camCtrl, "Pausa");
            SetInstanceField(pause, "isPaused", false);
            SetStaticField(typeof(PauseMenuUI), "instance", null);
        }

        private void AssertPanAndZoomBlocked(CameraController2D camCtrl, string label)
        {
            camCtrl.isFollowing = true;
            Vector3 posBefore = camCtrl.TargetPosition;
            float zoomBefore = camCtrl.TargetZoom;

            camCtrl.Pan(new Vector2(3f, 2f));
            camCtrl.Zoom(5f);

            Assert.IsTrue(camCtrl.isFollowing, $"{label}: Pan no debe desactivar isFollowing.");
            Assert.AreEqual(posBefore, camCtrl.TargetPosition, $"{label}: Pan no debe mover TargetPosition.");
            Assert.AreEqual(zoomBefore, camCtrl.TargetZoom, 0.001f, $"{label}: Zoom no debe cambiar TargetZoom.");
        }

        private CameraController2D CreateInteriorCamera(float aspect)
        {
            var camGO = Track(new GameObject("QA_Cam"));
            var cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.aspect = aspect;
            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            SetStaticField(typeof(CameraController2D), "<Instance>k__BackingField", camCtrl);
            camCtrl.SetupInteriorFollowCamera(new Vector2(-9f, -12f), new Vector2(9f, 6f), 5.0f, 3.5f, 7.5f);
            return camCtrl;
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            return type.GetField(fieldName, StaticFlags)?.GetValue(null) as T;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var f = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(f, $"Campo estatico no encontrado: {type.Name}.{fieldName}");
            f.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            var f = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(f, $"Campo de instancia no encontrado: {target.GetType().Name}.{fieldName}");
            f.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            var m = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(m, $"Metodo no encontrado: {target.GetType().Name}.{methodName}");
            m.Invoke(target, null);
        }
    }
}
#endif
