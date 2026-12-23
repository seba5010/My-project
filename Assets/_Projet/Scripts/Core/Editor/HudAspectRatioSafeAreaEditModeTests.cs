#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_HUD_RELACIONES (R11, R22, R28):
    /// Verifica que el HUD del restaurante (barra superior ABIERTO/PERSONAL/MAESTRÍA, reloj,
    /// PAUSA, dock de 3 botones de 56 px en móvil, pestaña del teléfono, joystick y botón de
    /// acción táctil, tracker de misiones y comandas) no se solape ni salga de la safe area en
    /// 16:9, 19.5:9, 20:9 (vertical y horizontal con notch) y 4:3 de tablet.
    /// </summary>
    [TestFixture]
    [Category("QA_HUD_RELACIONES")]
    public class HudAspectRatioSafeAreaEditModeTests
    {
        private sealed class HudRig
        {
            public Canvas Canvas;
            public RectTransform ScreenRoot;
            public RectTransform SafeRoot;
            public HUDController Hud;
            public RestaurantHUDPresentation Presentation;
            public DayNightClockUI Clock;
            public QuestHUDTrackerUI Tracker;
            public TableOrderNotesUI Notes;
            public RectTransform PauseRect;
            public RectTransform PhoneTabRect;
            public MobileTouchControlsUI TouchControls;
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
            SetStaticProperty(typeof(DayNightClockUI), "Instance", null);
            SetStaticProperty(typeof(HUDController), "Instance", null);
            SetStaticProperty(typeof(TableOrderNotesUI), "Instance", null);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
            DeleteTouchPrefs();
        }

        [TestCase("16:9 Landscape", 1920f, 1080f, 0f, 0f, 0f, 0f, true)]
        [TestCase("16:9 Portrait", 1080f, 1920f, 0f, 0f, 80f, 40f, true)]
        [TestCase("16:9 Narrow Portrait", 720f, 1280f, 0f, 0f, 56f, 28f, true)]
        [TestCase("19.5:9 Landscape Notch", 2340f, 1080f, 132f, 132f, 0f, 63f, true)]
        [TestCase("19.5:9 Portrait Notch", 1080f, 2340f, 0f, 0f, 140f, 80f, true)]
        [TestCase("20:9 Landscape Notch", 2400f, 1080f, 120f, 0f, 0f, 48f, true)]
        [TestCase("20:9 Portrait Notch", 1080f, 2400f, 0f, 0f, 120f, 60f, true)]
        [TestCase("4:3 Tablet Landscape", 2048f, 1536f, 0f, 0f, 0f, 0f, true)]
        [TestCase("4:3 Tablet Portrait", 1536f, 2048f, 0f, 0f, 40f, 40f, true)]
        [TestCase("4:3 Tablet 1x Landscape", 1024f, 768f, 0f, 0f, 0f, 0f, true)]
        [TestCase("4:3 Tablet 1x Portrait", 768f, 1024f, 0f, 0f, 24f, 24f, true)]
        [TestCase("4:3 Desktop PC", 1152f, 864f, 0f, 0f, 0f, 0f, false)]
        [TestCase("16:9 Desktop PC", 1920f, 1080f, 0f, 0f, 0f, 0f, false)]
        public void HUD_NoOverlap_And_InsideSafeArea_ForAspectRatio(
            string label,
            float screenWidth,
            float screenHeight,
            float notchLeft,
            float notchRight,
            float notchTop,
            float notchBottom,
            bool isMobile)
        {
            MobileTouchControlsUI.simulateMobileInEditor = isMobile;
            HudRig rig = BuildRig(screenWidth, screenHeight, notchLeft, notchRight, notchTop, notchBottom, isMobile);

            Rect safe = GetWorldRect(rig.SafeRoot);
            Rect topBar = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar"));
            Rect level = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar/LevelProgress"));
            Rect wallet = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar/RestaurantWallet"));
            Rect openClose = GetWorldRect((RectTransform)rig.Hud.openCloseButton.transform);
            Rect staff = GetWorldRect((RectTransform)rig.Hud.staffButton.transform);
            Rect mastery = GetWorldRect((RectTransform)rig.Hud.masteryButton.transform);
            Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
            Rect pause = GetWorldRect(rig.PauseRect);
            Rect dock = GetWorldRect((RectTransform)rig.Hud.transform.Find("RestaurantActionDock"));
            Rect phoneTab = GetWorldRect(rig.PhoneTabRect);
            Rect tracker = GetWorldRect(rig.Tracker.trackerCard);
            Rect notes = GetWorldRect(rig.Notes.rootRect);

            // 1. Todo dentro de la Safe Area
            AssertInsideSafeArea(label, "TopBar", topBar, safe);
            AssertInsideSafeArea(label, "LevelProgress", level, safe);
            AssertInsideSafeArea(label, "RestaurantWallet", wallet, safe);
            AssertInsideSafeArea(label, "ABIERTO", openClose, safe);
            AssertInsideSafeArea(label, "PERSONAL", staff, safe);
            AssertInsideSafeArea(label, "MAESTRÍA", mastery, safe);
            AssertInsideSafeArea(label, "Reloj", clock, safe);
            AssertInsideSafeArea(label, "PAUSA", pause, safe);
            AssertInsideSafeArea(label, "Dock", dock, safe);
            AssertInsideSafeArea(label, "Pestaña Teléfono", phoneTab, safe);
            AssertInsideSafeArea(label, "Tracker Misiones", tracker, safe);
            AssertInsideSafeArea(label, "Comandas", notes, safe);

            // 2. Barra superior: sin solapes entre contadores, operaciones, reloj y PAUSA
            AssertNoOverlap(label, "LevelProgress", level, "RestaurantWallet", wallet);
            AssertNoOverlap(label, "RestaurantWallet", wallet, "ABIERTO", openClose);
            AssertNoOverlap(label, "ABIERTO", openClose, "PERSONAL", staff);
            AssertNoOverlap(label, "PERSONAL", staff, "MAESTRÍA", mastery);
            AssertNoOverlap(label, "MAESTRÍA", mastery, "Reloj", clock);
            AssertNoOverlap(label, "Reloj", clock, "PAUSA", pause);

            // 3. Widgets esquina superior derecha debajo de TopBar y sin solaparse
            AssertNoOverlap(label, "TopBar", topBar, "Tracker Misiones", tracker);
            AssertNoOverlap(label, "Reloj", clock, "Tracker Misiones", tracker);
            AssertNoOverlap(label, "PAUSA", pause, "Tracker Misiones", tracker);
            AssertNoOverlap(label, "Tracker Misiones", tracker, "Comandas", notes);

            // 4. Dock de 3 botones (R11: sin TIENDA ni MISIONES en el dock)
            Assert.IsTrue(rig.Hud.marketButton == null || !rig.Hud.marketButton.gameObject.activeSelf,
                $"{label}: el botón TIENDA no debe mostrarse en el HUD (R11).");
            Assert.IsTrue(rig.Hud.questButton == null || !rig.Hud.questButton.gameObject.activeSelf,
                $"{label}: el botón MISIONES no debe mostrarse en el dock (R14).");

            AssertNoOverlap(label, "Dock", dock, "Pestaña Teléfono", phoneTab);

            if (isMobile)
            {
                // R11/R28: dock en una única fila inferior de 56 px en móvil
                Assert.AreEqual(56f, dock.height, 1f, $"{label}: el dock móvil debe medir 56 px de alto.");
                Button[] row = { rig.Hud.buildModeButton, rig.Hud.storageButton, rig.Hud.inventoryButton };
                float rowY = ((RectTransform)row[0].transform).anchoredPosition.y;
                float prevX = float.NegativeInfinity;
                for (int i = 0; i < row.Length; i++)
                {
                    Assert.IsNotNull(row[i], $"{label}: el dock debe tener 3 botones.");
                    var brt = (RectTransform)row[i].transform;
                    Assert.AreEqual(rowY, brt.anchoredPosition.y, 0.01f, $"{label}: fila única en dock móvil.");
                    Assert.Greater(brt.anchoredPosition.x, prevX, $"{label}: orden del dock.");
                    prevX = brt.anchoredPosition.x;
                }

                // R28.1: controles táctiles activos en móvil y dentro de safe area
                Assert.IsNotNull(rig.TouchControls, $"{label}: controles táctiles requeridos en móvil.");
                Assert.IsTrue(rig.TouchControls.gameObject.activeSelf, $"{label}: controles táctiles activos en móvil.");

                Rect joystick = GetWorldRect(rig.TouchControls.joystickBase);
                Rect action = GetWorldRect(rig.TouchControls.actionButtonRect);

                AssertInsideSafeArea(label, "Joystick", joystick, safe);
                AssertInsideSafeArea(label, "Botón Acción", action, safe);
                AssertNoOverlap(label, "Joystick", joystick, "Dock", dock);
                AssertNoOverlap(label, "Joystick", joystick, "Pestaña Teléfono", phoneTab);
                AssertNoOverlap(label, "Botón Acción", action, "Dock", dock);
                AssertNoOverlap(label, "Botón Acción", action, "Pestaña Teléfono", phoneTab);
                AssertNoOverlap(label, "Joystick", joystick, "Botón Acción", action);
            }
            else
            {
                Assert.AreEqual(82f, topBar.height, 1f, label);
                Assert.AreEqual(144f, dock.width, 1f, label);
                Assert.AreEqual(168f, dock.height, 1f, label);
                Assert.AreEqual(safe.xMax - 12f, dock.xMax, 1f, label);
                Assert.IsNull(rig.TouchControls, $"{label}: en PC no deben instalarse controles táctiles (R28.1).");
            }

            // 5. R28.4: fuentes >= 14 pt y sin dividir por la escala del canvas
            List<Text> audited = CollectAuditedTexts(rig);
            Assert.IsNotEmpty(audited, $"{label}: debe haber textos auditables en el HUD.");
            for (int i = 0; i < audited.Count; i++)
            {
                Assert.GreaterOrEqual(audited[i].fontSize, 14,
                    $"{label}: '{audited[i].name}' debe tener >= 14 pt (R28.4).");
            }
        }

        [Test]
        public void HUD_Fonts_DoNotShrink_WhenCanvasScaleChanges()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            HudRig rig = BuildRig(2400f, 1080f, 120f, 0f, 0f, 48f, true);
            List<Text> audited = CollectAuditedTexts(rig);
            Assert.IsNotEmpty(audited);
            var initialSizes = new List<int>(audited.Count);
            for (int i = 0; i < audited.Count; i++) initialSizes.Add(audited[i].fontSize);

            rig.Canvas.scaleFactor = 2.25f;
            InvokeLayout(rig.Presentation, rig.SafeRoot.rect.width * rig.Canvas.scaleFactor,
                rig.SafeRoot.rect.height * rig.Canvas.scaleFactor);

            for (int i = 0; i < audited.Count; i++)
            {
                Assert.AreEqual(initialSizes[i], audited[i].fontSize,
                    $"R28.4: '{audited[i].name}' no debe dividirse por canvas.scaleFactor.");
            }
        }

        private HudRig BuildRig(
            float screenWidth,
            float screenHeight,
            float notchLeft,
            float notchRight,
            float notchTop,
            float notchBottom,
            bool isMobile)
        {
            float scale = Mathf.Sqrt((screenWidth / 1920f) * (screenHeight / 1080f));

            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.scaleFactor = scale;

            var screenRoot = (RectTransform)canvasGo.transform;
            screenRoot.anchorMin = Vector2.zero;
            screenRoot.anchorMax = Vector2.zero;
            screenRoot.pivot = Vector2.zero;
            screenRoot.sizeDelta = new Vector2(screenWidth / scale, screenHeight / scale);

            GameObject safeGo = Track(new GameObject("SafeAreaContainer", typeof(RectTransform)));
            safeGo.transform.SetParent(screenRoot, false);
            var safeRoot = (RectTransform)safeGo.transform;
            safeRoot.anchorMin = new Vector2(notchLeft / screenWidth, notchBottom / screenHeight);
            safeRoot.anchorMax = new Vector2((screenWidth - notchRight) / screenWidth, (screenHeight - notchTop) / screenHeight);
            safeRoot.offsetMin = Vector2.zero;
            safeRoot.offsetMax = Vector2.zero;

            GameObject hudGo = Track(new GameObject("HUD", typeof(RectTransform)));
            hudGo.transform.SetParent(safeRoot, false);
            var hudRoot = (RectTransform)hudGo.transform;
            hudRoot.anchorMin = Vector2.zero;
            hudRoot.anchorMax = Vector2.one;
            hudRoot.offsetMin = Vector2.zero;
            hudRoot.offsetMax = Vector2.zero;

            HUDController hud = hudGo.AddComponent<HUDController>();
            hud.levelText = CreateText(hudRoot, "LevelText", "Nvl 1");
            hud.coinsText = CreateText(hudRoot, "CoinsText", "$ 500");
            hud.reputationText = CreateText(hudRoot, "ReputationText", "10");
            hud.xpText = CreateText(hudRoot, "XPText", "0 / 100");
            hud.xpSlider = CreateSlider(hudRoot, "XPSlider");

            hud.openCloseButton = CreateButton(hudRoot, "Btn_OpenClose", "CERRADO");
            hud.staffButton = CreateButton(hudRoot, "Btn_Staff", "PERSONAL");
            hud.masteryButton = CreateButton(hudRoot, "Btn_Mastery", "MAESTRÍA");
            hud.buildModeButton = CreateButton(hudRoot, "Btn_Build", "CONSTRUIR");
            hud.storageButton = CreateButton(hudRoot, "Btn_Storage", "ALMACÉN");
            hud.inventoryButton = CreateButton(hudRoot, "Btn_Inventory", "INVENTARIO");
            hud.questButton = CreateButton(hudRoot, "Btn_Quest", "MISIONES");
            hud.marketButton = CreateButton(hudRoot, "Btn_Market", "TIENDA");

            GameObject clockGo = Track(new GameObject("ClockWidget_TopRight", typeof(RectTransform), typeof(DayNightClockUI)));
            clockGo.transform.SetParent(hudRoot, false);
            DayNightClockUI clock = clockGo.GetComponent<DayNightClockUI>();
            clock.iconText = CreateText(clockGo.transform, "IconText", "☀");
            clock.timeText = CreateText(clockGo.transform, "TimeText", "12:00 PM");
            clock.dayText = CreateText(clockGo.transform, "DayText", "Día 1 • Almuerzo");

            GameObject trackerGo = Track(new GameObject("QuestHUDTrackerUI", typeof(RectTransform)));
            trackerGo.transform.SetParent(hudRoot, false);
            QuestHUDTrackerUI tracker = trackerGo.AddComponent<QuestHUDTrackerUI>();
            tracker.EnsureLayout();

            GameObject notesGo = Track(new GameObject("TableOrderNotesUI", typeof(RectTransform)));
            notesGo.transform.SetParent(hudRoot, false);
            TableOrderNotesUI notes = notesGo.AddComponent<TableOrderNotesUI>();
            notes.EnsureLayout();

            RestaurantHUDPresentation presentation = hudGo.AddComponent<RestaurantHUDPresentation>();
            presentation.Configure(hud, clock);

            float safeWidthPx = screenWidth - notchLeft - notchRight;
            float safeHeightPx = screenHeight - notchTop - notchBottom;
            InvokeLayout(presentation, safeWidthPx, safeHeightPx);

            // Proxy de PAUSA equivalente a PauseMenuUI (PauseSafeArea + PauseButton)
            RectTransform pause = CreateProxy(safeRoot, "PauseProxy",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(104f, 44f));

            // Proxy de PhoneTab equivalente a PhoneUIController.ApplySafeArea
            float availableWidth = Mathf.Max(1f, safeWidthPx / scale - 48f);
            float tabFit = Mathf.Clamp(availableWidth / 215f, 0.7f, 1f);
            float rightUnits = notchRight / scale;
            float bottomUnits = notchBottom / scale;
            RectTransform phoneTab = CreateProxy(screenRoot, "PhoneTabProxy",
                new Vector2(1f, 0f), new Vector2(1f, 0f),
                new Vector2(-24f - rightUnits, 22f + bottomUnits),
                new Vector2(215f, 62f));
            phoneTab.localScale = new Vector3(tabFit, tabFit, 1f);

            MobileTouchControlsUI touchControls = MobileTouchControlsUI.EnsureInstalled(canvas);
            if (isMobile && touchControls != null)
            {
                touchControls.transform.SetParent(safeRoot, false);
                touchControls.ResetToDefaultPosition();
            }

            return new HudRig
            {
                Canvas = canvas,
                ScreenRoot = screenRoot,
                SafeRoot = safeRoot,
                Hud = hud,
                Presentation = presentation,
                Clock = clock,
                Tracker = tracker,
                Notes = notes,
                PauseRect = pause,
                PhoneTabRect = phoneTab,
                TouchControls = touchControls
            };
        }

        private static List<Text> CollectAuditedTexts(HudRig rig)
        {
            var list = new List<Text>();
            AddTextsFrom(rig.Hud.gameObject, list);
            if (rig.Tracker != null) AddTextsFrom(rig.Tracker.gameObject, list);
            if (rig.Notes != null) AddTextsFrom(rig.Notes.gameObject, list);
            return list;
        }

        private static void AddTextsFrom(GameObject go, List<Text> list)
        {
            foreach (Text text in go.GetComponentsInChildren<Text>(true))
            {
                if (text != null && text.gameObject.activeInHierarchy) list.Add(text);
            }
        }

        private static void InvokeLayout(RestaurantHUDPresentation presentation, float width, float height)
        {
            MethodInfo method = typeof(RestaurantHUDPresentation).GetMethod("ApplyLayoutForSize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "ApplyLayoutForSize no encontrado.");
            method.Invoke(presentation, new object[] { width, height });
        }

        private RectTransform CreateProxy(RectTransform parent, string name, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = Track(new GameObject(name, typeof(RectTransform)));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private Text CreateText(Transform parent, string name, string value)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<Text>();
            text.text = value;
            return text;
        }

        private Button CreateButton(Transform parent, string name, string label)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)));
            go.transform.SetParent(parent, false);
            var text = CreateText(go.transform, "Text", label);
            var rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go.GetComponent<Button>();
        }

        private Slider CreateSlider(Transform parent, string name)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Slider)));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Slider>();
        }

        private static Rect GetWorldRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            float xMin = corners[0].x;
            float yMin = corners[0].y;
            float xMax = corners[2].x;
            float yMax = corners[2].y;
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        private static void AssertInsideSafeArea(string label, string name, Rect item, Rect safe)
        {
            Assert.Greater(item.width, 0f, name);
            Assert.Greater(item.height, 0f, name);
            const float eps = 0.75f;
            Assert.GreaterOrEqual(item.xMin, safe.xMin - eps, $"{label}: '{name}' se sale por la izquierda de la safe area.");
            Assert.LessOrEqual(item.xMax, safe.xMax + eps, $"{label}: '{name}' se sale por la derecha de la safe area.");
            Assert.GreaterOrEqual(item.yMin, safe.yMin - eps, $"{label}: '{name}' se sale por abajo de la safe area.");
            Assert.LessOrEqual(item.yMax, safe.yMax + eps, $"{label}: '{name}' se sale por arriba de la safe area.");
        }

        private static void AssertNoOverlap(string label, string aName, Rect a, string bName, Rect b)
        {
            const float eps = 0.5f;
            bool overlaps =
                a.xMin < b.xMax - eps &&
                a.xMax > b.xMin + eps &&
                a.yMin < b.yMax - eps &&
                a.yMax > b.yMin + eps;
            Assert.IsFalse(overlaps, $"{label}: '{aName}' ({a}) se solapa con '{bName}' ({b}).");
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            PropertyInfo property = type.GetProperty(propertyName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(propertyName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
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
