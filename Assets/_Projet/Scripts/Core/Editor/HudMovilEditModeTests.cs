#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_HUD_MOVIL (R11, R12, R14, R28):
    /// Verifica el HUD del restaurante en 1080x2400 vertical, 2400x1080 horizontal y 1920x1080 PC,
    /// incluyendo dock móvil de 56 px, ausencia de TIENDA, phoneTab libre, barra superior centrada,
    /// PAUSA sin solape con el reloj, barras de paciencia ancladas en Vector2.zero, fuentes >= 14 pt
    /// sin división por escala y modal de misiones 440x560 arriba a la derecha.
    /// </summary>
    [TestFixture]
    [Category("QA_HUD_MOVIL")]
    public class HudMovilEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { }
            public override void RequestSaveSoon(string motivo) { }
            public override bool SaveGame() => true;
        }

        private sealed class Rig
        {
            public Canvas Canvas;
            public RectTransform ScreenRoot;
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
            DestroyExistingSingletons();

            GameObject saveGo = Track(new GameObject("MockSaveManager"));
            saveGo.AddComponent<MockSaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
                }
                spawned.Clear();
                DestroyExistingSingletons();
            }
            finally
            {
                MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;
            }
        }

        [TestCase("1080x2400 Vertical (20:9)", 1080f, 2400f, true)]
        [TestCase("2400x1080 Horizontal (20:9)", 2400f, 1080f, true)]
        [TestCase("1920x1080 Mobile (16:9)", 1920f, 1080f, true)]
        [TestCase("1080x1920 Mobile Vertical (16:9)", 1080f, 1920f, true)]
        [TestCase("2340x1080 Mobile Horizontal (19.5:9)", 2340f, 1080f, true)]
        [TestCase("1080x2340 Mobile Vertical (19.5:9)", 1080f, 2340f, true)]
        [TestCase("2048x1536 Tablet Horizontal (4:3)", 2048f, 1536f, true)]
        [TestCase("1536x2048 Tablet Vertical (4:3)", 1536f, 2048f, true)]
        [TestCase("1024x768 Mobile Horizontal (4:3)", 1024f, 768f, true)]
        [TestCase("768x1024 Mobile Vertical (4:3)", 768f, 1024f, true)]
        [TestCase("1920x1080 PC (16:9)", 1920f, 1080f, false)]
        public void HUD_Layout_NoOverlaps_And_RulesCompliance(string label, float screenWidth, float screenHeight, bool isMobile)
        {
            MobileTouchControlsUI.simulateMobileInEditor = isMobile;
            Rig rig = BuildRig(screenWidth, screenHeight, isMobile);

            Rect topBar = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar"));
            Rect level = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar/LevelProgress"));
            Rect wallet = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar/RestaurantWallet"));
            Rect openClose = GetWorldRect((RectTransform)rig.Hud.openCloseButton.transform);
            Rect staff = GetWorldRect((RectTransform)rig.Hud.staffButton.transform);
            Rect mastery = GetWorldRect((RectTransform)rig.Hud.masteryButton.transform);
            Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
            Rect pause = GetWorldRect(rig.PauseRect);
            Rect phoneTab = GetWorldRect(rig.PhoneTabRect);
            Rect tracker = GetWorldRect(rig.Tracker.trackerCard);
            Rect notes = GetWorldRect(rig.Notes.rootRect);

            // 1. Sin botón TIENDA en el HUD (R11)
            Assert.IsTrue(rig.Hud.marketButton == null || !rig.Hud.marketButton.gameObject.activeSelf,
                $"{label}: el botón TIENDA no debe mostrarse en el HUD.");

            // 2. Barra superior centrada (ABIERTO, PERSONAL, MAESTRÍA)
            float opsCenter = (openClose.xMin + mastery.xMax) * 0.5f;
            float topBarCenter = (topBar.xMin + topBar.xMax) * 0.5f;
            Assert.AreEqual(topBarCenter, opsCenter, 2f,
                $"{label}: ABIERTO/PERSONAL/MAESTRÍA deben quedar centrados en la barra superior.");

            // 3. PAUSA sin solaparse con el reloj y sin solapes en barra superior
            AssertNoOverlap(label, "LevelProgress", level, "RestaurantWallet", wallet);
            AssertNoOverlap(label, "RestaurantWallet", wallet, "ABIERTO", openClose);
            AssertNoOverlap(label, "ABIERTO", openClose, "PERSONAL", staff);
            AssertNoOverlap(label, "PERSONAL", staff, "MAESTRÍA", mastery);
            AssertNoOverlap(label, "MAESTRÍA", mastery, "Reloj", clock);
            AssertNoOverlap(label, "Reloj", clock, "PAUSA", pause);
            AssertNoOverlap(label, "TopBar", topBar, "Tracker", tracker);
            AssertNoOverlap(label, "Tracker", tracker, "Comandas", notes);

            // 4. Sin botones al costado
            // Construir, Almacén e Inventario viven en el teléfono: no ocupan pantalla.
            foreach (Button side in new[] { rig.Hud.buildModeButton, rig.Hud.storageButton, rig.Hud.inventoryButton })
                Assert.IsFalse(side.gameObject.activeSelf, $"{label}: '{side.name}' no debe verse en el HUD.");

            if (isMobile)
            {
                Assert.IsNotNull(rig.TouchControls, $"{label}: controles táctiles requeridos en móvil.");
                Assert.IsTrue(rig.TouchControls.gameObject.activeSelf, $"{label}: controles táctiles activos en móvil.");
                Rect joystick = GetWorldRect(rig.TouchControls.joystickBase);
                Rect action = GetWorldRect(rig.TouchControls.actionButtonRect);
                AssertNoOverlap(label, "Joystick", joystick, "PhoneTab", phoneTab);
                AssertNoOverlap(label, "ActionButton", action, "PhoneTab", phoneTab);
            }
            else
            {
                Assert.IsNull(rig.TouchControls, $"{label}: controles táctiles ocultos en PC.");
            }

            // 5. Fuentes >= 14 pt sin división por escala
            foreach (Text txt in rig.Hud.GetComponentsInChildren<Text>(true))
            {
                if (txt != null && txt.gameObject.activeInHierarchy)
                {
                    Assert.GreaterOrEqual(txt.fontSize, 14,
                        $"{label}: '{txt.name}' debe tener >= 14 pt.");
                }
            }
        }

        [Test]
        public void TouchControls_DeactivatedWithSetActiveFalse_OnPC()
        {
            MobileTouchControlsUI.simulateMobileInEditor = false;
            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            GameObject touchGo = Track(new GameObject("MobileTouchControlsUI", typeof(RectTransform), typeof(MobileTouchControlsUI)));
            touchGo.transform.SetParent(canvasGo.transform, false);

            MobileTouchControlsUI result = MobileTouchControlsUI.EnsureInstalled(canvasGo.GetComponent<Canvas>());
            Assert.IsNull(result, "En PC EnsureInstalled debe retornar null.");
            Assert.IsFalse(touchGo.activeSelf, "En PC MobileTouchControlsUI debe quedar desactivado con SetActive(false).");
        }

        [Test]
        public void HUD_OrientationChange_RecomputesLayoutCleanly()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            Rig rig = BuildRig(1080f, 2340f, true);
            MethodInfo layoutMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyLayoutForSize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(layoutMethod);

            // Cambio a horizontal (19.5:9) y retorno a vertical
            (float w, float h, string tag)[] steps =
            {
                (2340f, 1080f, "19.5:9 Horizontal tras rotación"),
                (1080f, 2340f, "19.5:9 Vertical tras retorno")
            };

            foreach (var (w, h, tag) in steps)
            {
                float scale = Mathf.Sqrt((w / 1920f) * (h / 1080f));
                rig.Canvas.scaleFactor = scale;
                rig.ScreenRoot.sizeDelta = new Vector2(w / scale, h / scale);
                layoutMethod.Invoke(rig.Presentation, new object[] { w, h });

                Rect topBar = GetWorldRect((RectTransform)rig.Hud.transform.Find("TopBar"));
                Rect openClose = GetWorldRect((RectTransform)rig.Hud.openCloseButton.transform);
                Rect mastery = GetWorldRect((RectTransform)rig.Hud.masteryButton.transform);
                Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
                Rect pause = GetWorldRect(rig.PauseRect);

                float opsCenter = (openClose.xMin + mastery.xMax) * 0.5f;
                float topBarCenter = (topBar.xMin + topBar.xMax) * 0.5f;
                Assert.AreEqual(topBarCenter, opsCenter, 2f, $"{tag}: operaciones centradas.");
                AssertNoOverlap(tag, "Reloj", clock, "PAUSA", pause);
            }
        }

        [Test]
        public void PatienceBars_AreAnchoredAtVector2Zero()
        {
            // OrderCardUI.patienceFillImage
            GameObject cardGo = Track(new GameObject("OrderCard", typeof(RectTransform)));
            var parentRt = Track(new GameObject("FillBg", typeof(RectTransform))).GetComponent<RectTransform>();
            parentRt.SetParent(cardGo.transform, false);
            parentRt.sizeDelta = new Vector2(120f, 8f);

            var fillGo = Track(new GameObject("PatienceFill", typeof(RectTransform), typeof(Image)));
            fillGo.transform.SetParent(parentRt, false);
            Image fillImg = fillGo.GetComponent<Image>();
            fillImg.type = Image.Type.Simple;

            OrderCardUI card = cardGo.AddComponent<OrderCardUI>();
            card.patienceFillImage = fillImg;

            var orderInfo = new OrderBoardService.ActiveOrderInfo
            {
                patienceRemaining = 30f,
                maxPatience = 60f
            };
            typeof(OrderCardUI).GetField("_orderInfo", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(card, orderInfo);
            typeof(OrderCardUI).GetMethod("UpdatePatienceDisplay", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(card, null);

            RectTransform fillRt = fillImg.rectTransform;
            Assert.AreEqual(Vector2.zero, fillRt.anchorMin, "OrderCardUI patienceFill anchorMin debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillRt.anchorMax, "OrderCardUI patienceFill anchorMax debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillRt.pivot, "OrderCardUI patienceFill pivot debe ser Vector2.zero.");
            Assert.AreEqual(Vector2.zero, fillRt.anchoredPosition, "OrderCardUI patienceFill anchoredPosition debe ser Vector2.zero.");
        }

        [Test]
        public void QuestModal_AnchoredTopRight_440x560_NeverCentered()
        {
            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            GameObject questGo = Track(new GameObject("QuestModal", typeof(RectTransform)));
            questGo.transform.SetParent(canvasGo.transform, false);

            QuestUI questUI = questGo.AddComponent<QuestUI>();
            questUI.panelRoot = questGo;
            questUI.EnsureLayoutIntegrity();

            RectTransform rt = questGo.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(1f, 1f), rt.anchorMin, "QuestUI debe anclarse arriba a la derecha (R14).");
            Assert.AreEqual(new Vector2(1f, 1f), rt.anchorMax, "QuestUI debe anclarse arriba a la derecha (R14).");
            Assert.AreEqual(new Vector2(1f, 1f), rt.pivot, "QuestUI pivot debe ser (1,1).");
            Assert.AreEqual(new Vector2(440f, 560f), rt.sizeDelta, "QuestUI debe medir 440x560.");
            Assert.AreNotEqual(new Vector2(0.5f, 0.5f), rt.anchorMin, "QuestUI nunca debe centrarse.");
        }

        private Rig BuildRig(float screenWidth, float screenHeight, bool isMobile)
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

            GameObject hudGo = Track(new GameObject("HUD", typeof(RectTransform)));
            hudGo.transform.SetParent(screenRoot, false);
            var hudRoot = (RectTransform)hudGo.transform;
            hudRoot.anchorMin = Vector2.zero;
            hudRoot.anchorMax = Vector2.one;
            hudRoot.offsetMin = Vector2.zero;
            hudRoot.offsetMax = Vector2.zero;

            HUDController hud = hudGo.AddComponent<HUDController>();
            hud.levelText = CreateText(hudRoot, "LevelText", "Nivel 1");
            hud.coinsText = CreateText(hudRoot, "CoinsText", "$ 500");
            hud.reputationText = CreateText(hudRoot, "ReputationText", "10");
            hud.xpText = CreateText(hudRoot, "XPText", "0 / 100 XP");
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

            MethodInfo layoutMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyLayoutForSize",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(layoutMethod);
            layoutMethod.Invoke(presentation, new object[] { screenWidth, screenHeight });

            RectTransform pause = CreateProxy(screenRoot, "PauseProxy",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(104f, 44f));

            RectTransform phoneTab = CreateProxy(screenRoot, "PhoneTabProxy",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, PhoneUIController.TabBottom), new Vector2(PhoneUIController.TabWidth, PhoneUIController.TabHeight));

            MobileTouchControlsUI touchControls = MobileTouchControlsUI.EnsureInstalled(canvas);
            if (isMobile && touchControls != null)
            {
                touchControls.ResetToDefaultPosition();
            }

            return new Rig
            {
                Canvas = canvas,
                ScreenRoot = screenRoot,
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

        private Button CreateButton(Transform parent, string name, string label)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)));
            go.transform.SetParent(parent, false);
            CreateText(go.transform, "Label", label);
            return go.GetComponent<Button>();
        }

        private Text CreateText(Transform parent, string name, string content)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Text)));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.text = content;
            t.fontSize = 14;
            return t;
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

        private static void AssertNoOverlap(string label, string nameA, Rect a, string nameB, Rect b)
        {
            bool overlap = a.xMin < b.xMax - 0.5f && a.xMax > b.xMin + 0.5f &&
                           a.yMin < b.yMax - 0.5f && a.yMax > b.yMin + 0.5f;
            Assert.IsFalse(overlap, $"{label}: '{nameA}' ({a}) se solapa con '{nameB}' ({b}).");
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static void DestroyExistingSingletons()
        {
            System.Type[] singletonTypes =
            {
                typeof(SaveManager),
                typeof(MobileTouchControlsUI),
                typeof(QuestHUDTrackerUI),
                typeof(DayNightClockUI),
                typeof(HUDController),
                typeof(TableOrderNotesUI),
                typeof(QuestUI)
            };

            foreach (System.Type type in singletonTypes)
            {
                MonoBehaviour instance = GetStaticInstance(type);
                if (instance != null && instance.gameObject != null)
                {
                    Object.DestroyImmediate(instance.gameObject);
                }

                Object[] found = Object.FindObjectsByType(type, FindObjectsInactive.Include, FindObjectsSortMode.None);
                for (int i = 0; i < found.Length; i++)
                {
                    if (found[i] is Component comp && comp != null && comp.gameObject != null)
                    {
                        Object.DestroyImmediate(comp.gameObject);
                    }
                }

                SetStaticProperty(type, "Instance", null);
            }
        }

        private static MonoBehaviour GetStaticInstance(System.Type type)
        {
            PropertyInfo prop = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(null) as MonoBehaviour;
            FieldInfo field = type.GetField("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (field != null) return field.GetValue(null) as MonoBehaviour;
            return null;
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
            else
            {
                FieldInfo field = type.GetField(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                if (field != null) field.SetValue(null, value);
            }
        }
    }
}
#endif
