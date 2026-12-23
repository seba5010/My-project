#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-03 (pasada móvil 20:9; AGENTS.md reglas 11, 12, 22 y 26 / R14, R28, R32):
    /// 1. Controles táctiles: joystick abajo-izquierda, acción abajo-derecha, ocultos en PC.
    /// 2. Un toque que empieza sobre la UI no desplaza la cámara.
    /// 3. Tipografía del HUD, misiones, modal de nivel y resumen del día &gt;= 14 pt y sin dividir por la escala.
    /// 4. El dock móvil es una única fila inferior que no pisa la pestaña del teléfono, el joystick ni el botón de acción.
    /// 5. El tracker de misiones y el modal de nivel quedan arriba-derecha sin solaparse con el reloj ni con PAUSA.
    /// Simula 2400x1080 (20:9) y 1920x1080 (16:9) en unidades de referencia (canvas.scaleFactor = 1).
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_03_MOBILE_LAYOUT")]
    public class MobileLayoutEditModeTests
    {
        private const float Width20x9 = 2400f;
        private const float Width16x9 = 1920f;
        private const float Height = 1080f;

        private sealed class HudRig
        {
            public Canvas Canvas;
            public RectTransform Root;
            public HUDController Hud;
            public RestaurantHUDPresentation Presentation;
            public QuestHUDTrackerUI Tracker;
            public TableOrderNotesUI Notes;
            public DayNightClockUI Clock;
        }

        private readonly List<GameObject> spawned = new List<GameObject>();
        private bool previousSimulateMobile;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            spawned.Clear();
            DeleteTouchPrefs();
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;

            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            SetStaticProperty(typeof(QuestHUDTrackerUI), "Instance", null);
            SetStaticProperty(typeof(LevelUpModalUI), "Instance", null);
            SetStaticProperty(typeof(DayNightClockUI), "Instance", null);
            SetStaticProperty(typeof(HUDController), "Instance", null);
            SetStaticProperty(typeof(CameraController2D), "Instance", null);
            SetStaticProperty(typeof(TouchInputManager), "Instance", null);
            SetStaticProperty(typeof(TableOrderNotesUI), "Instance", null);

            foreach (GameObject go in spawned)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            spawned.Clear();
            DeleteTouchPrefs();
        }

        // ------------------------------------------------------------------
        // 1. Widgets persistentes de la esquina superior derecha
        // ------------------------------------------------------------------

        [TestCase(Width20x9)]
        [TestCase(Width16x9)]
        public void HUD_PersistentWidgets_StayClearOfTopBarClockAndPause(float width)
        {
            HudRig rig = BuildHud(width, Height);
            RectTransform pause = CreateProxy(rig.Root, "PauseProxy",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(104f, 44f));

            Rect root = GetWorldRect(rig.Root);
            Rect topBar = GetWorldRect((RectTransform)rig.Root.Find("TopBar"));
            Rect tracker = GetWorldRect(rig.Tracker.trackerCard);
            Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
            Rect pauseRect = GetWorldRect(pause);
            Rect notes = GetWorldRect(rig.Notes.rootRect);

            AssertNoOverlap("TopBar", topBar, "Tracker", tracker);
            AssertNoOverlap("Reloj", clock, "Tracker", tracker);
            AssertNoOverlap("PAUSA", pauseRect, "Tracker", tracker);
            AssertNoOverlap("Reloj", clock, "PAUSA", pauseRect);
            AssertNoOverlap("Tracker", tracker, "Comandas", notes);

            // R14: pegado a la esquina superior derecha y dentro de pantalla.
            Assert.AreEqual(root.xMax - 16f, tracker.xMax, 0.5f,
                "El tracker debe quedar a 16 px del borde derecho (R14).");
            Assert.AreEqual(root.xMax - 16f, notes.xMax, 0.5f,
                "Las comandas deben quedar a 16 px del borde derecho (R14).");
            Assert.LessOrEqual(tracker.yMax, topBar.yMin,
                "El tracker debe empezar debajo de la barra superior.");
            Assert.GreaterOrEqual(tracker.xMin, root.xMin, "El tracker no debe salirse por la izquierda.");
            Assert.GreaterOrEqual(tracker.yMin, root.yMin, "El tracker debe caber verticalmente.");
        }

        [TestCase(Width20x9)]
        [TestCase(Width16x9)]
        public void HUD_LevelUpModal_StaysTopRight_ClearOfClockPauseTrackerAndToast(float width)
        {
            HudRig rig = BuildHud(width, Height);
            RectTransform pause = CreateProxy(rig.Root, "PauseProxy",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(104f, 44f));
            LevelUpModalUI modal = CreateLevelUpModal(rig);
            var modalRectTransform = (RectTransform)modal.panelRoot.transform;

            Rect root = GetWorldRect(rig.Root);
            Rect modalRect = GetWorldRect(modalRectTransform);
            Rect tracker = GetWorldRect(rig.Tracker.trackerCard);
            Rect toast = GetWorldRect(rig.Tracker.rewardToastPanel);
            Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
            Rect pauseRect = GetWorldRect(pause);

            Assert.AreEqual(Vector2.one, modalRectTransform.anchorMin,
                "El modal de nivel debe anclarse arriba-derecha, nunca al centro (R14).");
            Assert.AreEqual(Vector2.one, modalRectTransform.anchorMax,
                "El modal de nivel debe anclarse arriba-derecha, nunca al centro (R14).");
            AssertNoOverlap("Modal de nivel", modalRect, "Reloj", clock);
            AssertNoOverlap("Modal de nivel", modalRect, "PAUSA", pauseRect);
            AssertNoOverlap("Modal de nivel", modalRect, "Tracker", tracker);
            AssertNoOverlap("Modal de nivel", modalRect, "Toast de recompensa", toast);
            Assert.LessOrEqual(modalRect.xMax, root.xMax, "El modal de nivel debe caber a la derecha.");
            Assert.GreaterOrEqual(modalRect.yMin, root.yMin, "El modal de nivel debe caber verticalmente.");

            foreach (Text text in modal.panelRoot.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, 14,
                    $"Texto '{text.name}' del modal de nivel debe ser >= 14 pt (R28.4).");
            }
        }

        // ------------------------------------------------------------------
        // 2. Tipografía legible y sin dividir por la escala del canvas
        // ------------------------------------------------------------------

        [TestCase(Width20x9)]
        [TestCase(Width16x9)]
        public void HUD_Fonts_AreAtLeast14_AndDoNotShrinkWithCanvasScale(float width)
        {
            HudRig rig = BuildHud(width, Height);
            List<Text> texts = AuditedTexts(rig);
            Assert.IsNotEmpty(texts, "La jerarquía del HUD debe tener textos auditables.");

            foreach (Text text in texts)
            {
                Assert.GreaterOrEqual(text.fontSize, 14,
                    $"Texto '{text.name}' del HUD debe ser >= 14 pt (R28.4).");
            }

            var sizesBefore = new List<int>(texts.Count);
            foreach (Text text in texts) sizesBefore.Add(text.fontSize);

            rig.Canvas.scaleFactor = 2f;
            InvokeLayout(rig.Presentation, width, Height);

            for (int i = 0; i < texts.Count; i++)
            {
                Assert.IsTrue(texts[i] != null, "Los textos del HUD no deben destruirse al re-layoutar.");
                Assert.AreEqual(sizesBefore[i], texts[i].fontSize,
                    $"R28.4: '{texts[i].name}' no debe cambiar de tamaño al cambiar canvas.scaleFactor.");
            }
        }

        [Test]
        public void Tracker_ProgressBar_RemainsAnchoredAtZero()
        {
            HudRig rig = BuildHud(Width20x9, Height);
            Assert.IsNotNull(rig.Tracker.progressBar, "El tracker debe tener barra de progreso.");
            var bar = (RectTransform)rig.Tracker.progressBar.transform;
            Assert.AreEqual(Vector2.zero, bar.anchorMin, "R28.3: la barra de progreso debe anclarse en Vector2.zero.");
            Assert.AreEqual(Vector2.zero, bar.anchorMax, "R28.3: la barra de progreso debe anclarse en Vector2.zero.");
            Assert.AreEqual(Vector2.zero, bar.pivot, "R28.3: la barra de progreso debe usar pivot cero.");
        }

        [TestCase(Width20x9)]
        [TestCase(Width16x9)]
        public void DaySummary_BottomCenter_AllTextsAtLeast14(float width)
        {
            HudRig rig = BuildHud(width, Height);
            GameObject summaryGo = Track(new GameObject("DaySummary", typeof(RectTransform)));
            summaryGo.transform.SetParent(rig.Root, false);
            DaySummaryUI summary = summaryGo.AddComponent<DaySummaryUI>();
            summary.EnsureUI();
            summary.Show();

            Assert.IsNotNull(summary.PanelRect, "El resumen del día debe construir su panel.");
            Assert.AreEqual(new Vector2(0.5f, 0f), summary.PanelRect.anchorMin,
                "El resumen del día debe anclarse abajo-centro (R14).");
            Assert.AreEqual(new Vector2(0.5f, 0f), summary.PanelRect.anchorMax,
                "El resumen del día debe anclarse abajo-centro (R14).");
            Assert.AreEqual(new Vector2(0.5f, 0f), summary.PanelRect.pivot,
                "El resumen del día debe crecer desde abajo (R14).");

            foreach (Text text in summaryGo.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, DaySummaryUI.MinFontSize,
                    $"Texto '{text.name}' del resumen del día debe ser >= {DaySummaryUI.MinFontSize} pt.");
            }
        }

        // ------------------------------------------------------------------
        // 3. Controles táctiles R28 y dock móvil 20:9
        // ------------------------------------------------------------------

        [Test]
        public void Mobile20x9_Dock_IsSingleBottomRow_ClearOfPhoneTabJoystickAndAction()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            HudRig rig = BuildHud(Width20x9, Height);

            MobileTouchControlsUI controls = MobileTouchControlsUI.EnsureInstalled(rig.Canvas);
            Assert.IsNotNull(controls, "En móvil simulado deben instalarse los controles táctiles.");
            controls.transform.SetParent(rig.Root, false);
            controls.ResetToDefaultPosition();

            RectTransform phoneTab = CreateProxy(rig.Root, "PhoneTabProxy",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 22f), new Vector2(215f, 62f));

            Assert.AreEqual(Vector2.zero, controls.joystickBase.anchorMin, "Joystick abajo-izquierda (R28.1).");
            Assert.AreEqual(Vector2.zero, controls.joystickBase.anchorMax, "Joystick abajo-izquierda (R28.1).");
            Assert.AreEqual(Vector2.zero, controls.joystickBase.pivot, "Joystick abajo-izquierda (R28.1).");
            Assert.AreEqual(new Vector2(1f, 0f), controls.actionButtonRect.anchorMin, "Botón de acción abajo-derecha (R28.1).");
            Assert.AreEqual(new Vector2(1f, 0f), controls.actionButtonRect.anchorMax, "Botón de acción abajo-derecha (R28.1).");
            Assert.AreEqual(new Vector2(1f, 0f), controls.actionButtonRect.pivot, "Botón de acción abajo-derecha (R28.1).");

            RectTransform dock = rig.Root.Find("RestaurantActionDock") as RectTransform;
            Assert.IsNotNull(dock, "El dock de acciones debe existir.");

            Rect root = GetWorldRect(rig.Root);
            Rect dockRect = GetWorldRect(dock);
            Rect joystick = GetWorldRect(controls.joystickBase);
            Rect action = GetWorldRect(controls.actionButtonRect);
            Rect phone = GetWorldRect(phoneTab);

            AssertNoOverlap("Dock", dockRect, "Pestaña del teléfono", phone);
            AssertNoOverlap("Dock", dockRect, "Joystick", joystick);
            AssertNoOverlap("Joystick", joystick, "Pestaña del teléfono", phone);
            AssertNoOverlap("Botón de acción", action, "Pestaña del teléfono", phone);
            AssertNoOverlap("Botón de acción", action, "Dock", dockRect);

            Assert.LessOrEqual(dockRect.yMax, root.yMin + 80f,
                "El dock móvil debe ser una fila inferior de 56 px.");

            Button[] row = { rig.Hud.buildModeButton, rig.Hud.storageButton, rig.Hud.inventoryButton };
            float rowY = ((RectTransform)row[0].transform).anchoredPosition.y;
            float previousX = float.NegativeInfinity;
            foreach (Button button in row)
            {
                Assert.IsNotNull(button, "El dock debe tener sus 3 botones.");
                var rect = (RectTransform)button.transform;
                Assert.AreEqual(rowY, rect.anchoredPosition.y, 0.01f,
                    "Los 3 botones del dock deben compartir la misma fila.");
                Assert.Greater(rect.anchoredPosition.x, previousX,
                    "El orden del dock debe ser CONSTRUIR, ALMACÉN, INVENTARIO.");
                previousX = rect.anchoredPosition.x;
            }
        }

        [Test]
        public void Desktop16x9_Dock_StaysWithinRightMargin_AndClearOfPhoneTab()
        {
            HudRig rig = BuildHud(Width16x9, Height);
            RectTransform phoneTab = CreateProxy(rig.Root, "PhoneTabProxy",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 22f), new Vector2(215f, 62f));
            RectTransform dock = rig.Root.Find("RestaurantActionDock") as RectTransform;
            Assert.IsNotNull(dock, "El dock de acciones debe existir.");

            Rect root = GetWorldRect(rig.Root);
            Rect dockRect = GetWorldRect(dock);
            Rect phone = GetWorldRect(phoneTab);

            AssertNoOverlap("Dock PC", dockRect, "Pestaña del teléfono", phone);
            Assert.LessOrEqual(dockRect.xMax, root.xMax - 12f + 0.5f,
                "El dock de escritorio debe respetar el margen derecho.");
            Assert.Greater(dockRect.yMin, phone.yMax,
                "En escritorio el dock vertical debe quedar por encima de la pestaña del teléfono.");
        }

        [Test]
        public void PC_HidesTouchControls()
        {
            HudRig rig = BuildHud(Width16x9, Height);

            MobileTouchControlsUI.simulateMobileInEditor = true;
            MobileTouchControlsUI controls = MobileTouchControlsUI.EnsureInstalled(rig.Canvas);
            Assert.IsNotNull(controls, "En móvil simulado deben crearse los controles.");

            MobileTouchControlsUI.simulateMobileInEditor = false;
            Assert.IsFalse(MobileTouchControlsUI.IsMobilePlatform(), "En PC no debe considerarse móvil.");
            Assert.IsNull(MobileTouchControlsUI.EnsureInstalled(rig.Canvas),
                "En PC EnsureInstalled no debe devolver controles (R28.1).");
            Assert.IsFalse(controls.gameObject.activeSelf,
                "En PC los controles táctiles deben quedar ocultos (R28.1).");
        }

        // ------------------------------------------------------------------
        // 4. R32: un toque que empieza sobre la UI no mueve la cámara
        // ------------------------------------------------------------------

        [Test]
        public void TouchStartedOnUI_At20x9_DoesNotPanCamera_EvenWhenDraggedOffUI()
        {
            CameraController2D camCtrl = CreateCameraController(out Camera camera);
            TouchInputManager touch = CreateTouchInput(camera);

            Vector3 before = camCtrl.TargetPosition;
            touch.ProcessSingleTouch(TouchPhase.Began, new Vector2(100f, 100f), Vector2.zero, true);
            Assert.IsTrue(touch.TouchStartedOnUI,
                "R32: TouchStartedOnUI debe marcarse cuando el toque comienza sobre la UI.");

            touch.ProcessSingleTouch(TouchPhase.Moved, new Vector2(900f, 800f), new Vector2(800f, 700f), false);
            Assert.IsTrue(camCtrl.isFollowing,
                "R32: un toque iniciado sobre la UI jamás debe desacoplar la cámara.");
            Assert.AreEqual(before, camCtrl.TargetPosition,
                "R32: la cámara no debe desplazarse si el toque empezó sobre la UI.");

            touch.ProcessSingleTouch(TouchPhase.Ended, new Vector2(900f, 800f), Vector2.zero, false);
            Assert.IsFalse(touch.TouchStartedOnUI,
                "R32: TouchStartedOnUI debe reiniciarse al soltar el toque.");
        }

        [Test]
        public void TouchStartedOnWorld_At20x9_PansCamera()
        {
            CameraController2D camCtrl = CreateCameraController(out Camera camera);
            TouchInputManager touch = CreateTouchInput(camera);

            Vector3 before = camCtrl.TargetPosition;
            touch.ProcessSingleTouch(TouchPhase.Began, new Vector2(200f, 200f), Vector2.zero, false);
            Assert.IsFalse(touch.TouchStartedOnUI,
                "R32: un toque nacido en el mundo no debe marcarse como UI.");

            touch.ProcessSingleTouch(TouchPhase.Moved, new Vector2(700f, 700f), new Vector2(500f, 500f), false);
            Assert.IsFalse(camCtrl.isFollowing, "Arrastrar desde el mundo debe activar el paneo.");
            Assert.AreNotEqual(before, camCtrl.TargetPosition,
                "Arrastrar desde el mundo debe desplazar la cámara.");
        }

        // ------------------------------------------------------------------
        // Helpers de construcción
        // ------------------------------------------------------------------

        private HudRig BuildHud(float width, float height)
        {
            var rig = new HudRig();

            GameObject canvasGo = Track(new GameObject("L403_Canvas", typeof(RectTransform), typeof(Canvas)));
            rig.Canvas = canvasGo.GetComponent<Canvas>();
            rig.Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            rig.Canvas.scaleFactor = 1f;
            ((RectTransform)canvasGo.transform).sizeDelta = new Vector2(width, height);

            GameObject hudGo = Track(new GameObject("HUD", typeof(RectTransform)));
            hudGo.transform.SetParent(canvasGo.transform, false);
            rig.Root = (RectTransform)hudGo.transform;
            rig.Root.anchorMin = rig.Root.anchorMax = new Vector2(0f, 1f);
            rig.Root.pivot = new Vector2(0f, 1f);
            rig.Root.anchoredPosition = Vector2.zero;
            rig.Root.sizeDelta = new Vector2(width, height);

            rig.Hud = hudGo.AddComponent<HUDController>();
            rig.Presentation = hudGo.AddComponent<RestaurantHUDPresentation>();

            rig.Hud.levelText = CreateText(hudGo.transform, "LevelText");
            rig.Hud.coinsText = CreateText(hudGo.transform, "CoinsText");
            rig.Hud.reputationText = CreateText(hudGo.transform, "ReputationText");
            rig.Hud.xpText = CreateText(hudGo.transform, "XPText");
            rig.Hud.xpSlider = CreateSlider(hudGo.transform, "XPSlider");

            rig.Hud.buildModeButton = CreateButton(hudGo.transform, "BuildBtn", "CONSTRUIR");
            rig.Hud.storageButton = CreateButton(hudGo.transform, "StorageBtn", "ALMACÉN");
            rig.Hud.inventoryButton = CreateButton(hudGo.transform, "InventoryBtn", "INVENTARIO");
            rig.Hud.openCloseButton = CreateButton(hudGo.transform, "OpenCloseBtn", "CERRADO");
            rig.Hud.staffButton = CreateButton(hudGo.transform, "StaffBtn", "PERSONAL");
            rig.Hud.masteryButton = CreateButton(hudGo.transform, "MasteryBtn", "MAESTRÍA");

            GameObject clockGo = Track(new GameObject("ClockWidget", typeof(RectTransform), typeof(DayNightClockUI)));
            rig.Clock = clockGo.GetComponent<DayNightClockUI>();
            rig.Clock.EnsureLayoutIntegrity();

            rig.Tracker = QuestHUDTrackerUI.EnsureInstalled(rig.Hud);
            rig.Tracker.EnsureLayout();
            rig.Notes = TableOrderNotesUI.EnsureInstalled(rig.Hud);
            rig.Notes.EnsureLayout();

            rig.Presentation.Configure(rig.Hud, rig.Clock);
            InvokeLayout(rig.Presentation, width, height);
            return rig;
        }

        private LevelUpModalUI CreateLevelUpModal(HudRig rig)
        {
            GameObject go = Track(new GameObject("LevelUpModal", typeof(RectTransform)));
            go.transform.SetParent(rig.Tracker.transform, false);
            LevelUpModalUI modal = go.AddComponent<LevelUpModalUI>();
            modal.panelRoot = go;
            modal.levelNumberText = CreateText(go.transform, "LevelNumber");
            modal.rewardText = CreateText(go.transform, "Reward");
            modal.descriptionText = CreateText(go.transform, "Description");
            modal.claimButton = CreateButton(go.transform, "ClaimButton", "Cerrar");
            modal.ConfigureLayout();
            return modal;
        }

        private CameraController2D CreateCameraController(out Camera camera)
        {
            GameObject camGo = Track(new GameObject("L403_Camera", typeof(Camera)));
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            camera = camGo.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 7.5f;
            camera.pixelRect = new Rect(0f, 0f, Width20x9, Height);

            CameraController2D camCtrl = camGo.AddComponent<CameraController2D>();
            camCtrl.targetCamera = camera;
            InvokePrivateMethod(camCtrl, "Awake");
            return camCtrl;
        }

        private TouchInputManager CreateTouchInput(Camera camera)
        {
            GameObject inputGo = Track(new GameObject("L403_TouchInput"));
            TouchInputManager touch = inputGo.AddComponent<TouchInputManager>();
            SetPrivateField(touch, "mainCamera", camera);
            return touch;
        }

        private Text CreateText(Transform parent, string name)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private Button CreateButton(Transform parent, string name, string label)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)));
            go.transform.SetParent(parent, false);
            Text text = CreateText(go.transform, "Label");
            text.text = label;
            return go.GetComponent<Button>();
        }

        private Slider CreateSlider(Transform parent, string name)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform), typeof(Slider)));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Slider>();
        }

        private RectTransform CreateProxy(Transform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = Track(new GameObject(name, typeof(RectTransform)));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        // ------------------------------------------------------------------
        // Helpers de medición y aserción
        // ------------------------------------------------------------------

        private static List<Text> AuditedTexts(HudRig rig)
        {
            var texts = new List<Text>();
            Transform topBar = rig.Root.Find("TopBar");
            if (topBar != null) texts.AddRange(topBar.GetComponentsInChildren<Text>(true));
            if (rig.Tracker != null) texts.AddRange(rig.Tracker.GetComponentsInChildren<Text>(true));

            Button[] dockButtons = { rig.Hud.buildModeButton, rig.Hud.storageButton, rig.Hud.inventoryButton };
            foreach (Button button in dockButtons)
            {
                if (button != null) texts.AddRange(button.GetComponentsInChildren<Text>(true));
            }
            return texts;
        }

        private static Rect GetWorldRect(RectTransform rect)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void AssertNoOverlap(string firstName, Rect first, string secondName, Rect second)
        {
            Assert.IsFalse(first.Overlaps(second),
                $"{firstName} {first} no debe solaparse con {secondName} {second}.");
        }

        private static void InvokeLayout(RestaurantHUDPresentation presentation, float width, float height)
        {
            MethodInfo method = typeof(RestaurantHUDPresentation).GetMethod(
                "ApplyLayoutForSize", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "ApplyLayoutForSize debe existir para simular la resolución.");
            method.Invoke(presentation, new object[] { width, height });
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método '{methodName}' no encontrado en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo '{fieldName}' no encontrado en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            PropertyInfo property = type.GetProperty(propertyName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property != null && property.CanWrite) property.SetValue(null, value);
        }

        private static void DeleteTouchPrefs()
        {
            PlayerPrefs.DeleteKey("TouchPad_Opacity");
            PlayerPrefs.DeleteKey("TouchPad_PosX");
            PlayerPrefs.DeleteKey("TouchPad_PosY");
            PlayerPrefs.DeleteKey("TouchPad_IsFloating");
        }
    }
}
#endif
