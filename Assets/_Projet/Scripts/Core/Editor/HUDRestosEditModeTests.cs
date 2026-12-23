#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-03 seguimiento HUD_RESTOS (AGENTS.md reglas 11, 12, 22 / R14, R28):
    /// 4.2 El banner de avisos del HUD no tapa el tracker de misiones, el reloj ni PAUSA.
    /// 4.3 Las fichas de comandas usan &gt;= 14 pt y el texto cabe en su ficha sin truncarse.
    /// 4.4 El botón de almacén de reserva (fallback) no pisa el joystick ni la pestaña del teléfono.
    /// Simula 2400x1080 (20:9), 1920x1080 (16:9) y 1080x1920 (retrato) con canvas.scaleFactor = 1.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_03_HUD_RESTOS")]
    public class HUDRestosEditModeTests
    {
        private const float Width20x9 = 2400f;
        private const float Width16x9 = 1920f;
        private const float PortraitWidth = 1080f;
        private const float Height1080 = 1080f;
        private const float PortraitHeight = 1920f;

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
        private readonly List<ScriptableObject> createdAssets = new List<ScriptableObject>();
        private bool previousSimulateMobile;
        private bool hadTextScale;
        private float previousTextScale;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            previousTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, 1f);
            PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            spawned.Clear();
            createdAssets.Clear();
            DeleteTouchPrefs();
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;

            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);
            SetStaticProperty(typeof(QuestHUDTrackerUI), "Instance", null);
            SetStaticProperty(typeof(TableOrderNotesUI), "Instance", null);
            SetStaticProperty(typeof(DayNightClockUI), "Instance", null);
            SetStaticProperty(typeof(HUDController), "Instance", null);

            foreach (GameObject go in spawned)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            spawned.Clear();

            foreach (ScriptableObject asset in createdAssets)
            {
                if (asset != null) Object.DestroyImmediate(asset);
            }
            createdAssets.Clear();

            if (hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, previousTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            DeleteTouchPrefs();
        }

        // ------------------------------------------------------------------
        // 4.2 Banner de avisos fuera del tracker, reloj y PAUSA
        // ------------------------------------------------------------------

        [TestCase(Width20x9, Height1080)]
        [TestCase(Width16x9, Height1080)]
        [TestCase(PortraitWidth, PortraitHeight)]
        public void NotificationBanner_StaysClearOfTrackerClockAndPause(float width, float height)
        {
            HudRig rig = BuildHud(width, height);
            rig.Hud.ShowNotification("La sopa está lista en la cocina.");
            RectTransform pause = CreateProxy(rig.Root, "PauseProxy",
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(104f, 44f));
            InvokeLayout(rig.Presentation, width, height);

            RectTransform bannerRect = GetBannerRect(rig);
            Assert.IsNotNull(bannerRect, "El banner de avisos debe existir tras ShowNotification.");
            Assert.AreEqual(new Vector2(0.5f, 1f), bannerRect.anchorMin,
                "El banner debe anclarse arriba al centro, en la zona libre del HUD.");
            Assert.AreEqual(new Vector2(0.5f, 1f), bannerRect.anchorMax,
                "El banner debe anclarse arriba al centro, en la zona libre del HUD.");

            Rect root = GetWorldRect(rig.Root);
            Rect topBar = GetWorldRect((RectTransform)rig.Root.Find("TopBar"));
            Rect banner = GetWorldRect(bannerRect);
            Rect tracker = GetWorldRect(rig.Tracker.trackerCard);
            Rect toast = GetWorldRect(rig.Tracker.rewardToastPanel);
            Rect clock = GetWorldRect((RectTransform)rig.Clock.transform);
            Rect pauseRect = GetWorldRect(pause);
            Rect notes = GetWorldRect(rig.Notes.rootRect);

            Assert.LessOrEqual(banner.yMax, topBar.yMin + 0.5f,
                "El banner debe quedar debajo de la barra superior.");
            AssertNoOverlap("Banner", banner, "Tracker", tracker);
            AssertNoOverlap("Banner", banner, "Toast de recompensa", toast);
            AssertNoOverlap("Banner", banner, "Reloj", clock);
            AssertNoOverlap("Banner", banner, "PAUSA", pauseRect);
            AssertNoOverlap("Banner", banner, "Comandas", notes);
            Assert.GreaterOrEqual(banner.xMin, root.xMin, "El banner no debe salirse por la izquierda.");
            Assert.LessOrEqual(banner.xMax, root.xMax, "El banner no debe salirse por la derecha.");

            Image background = bannerRect.GetComponent<Image>();
            Assert.IsNotNull(background, "El banner debe tener fondo.");
            Assert.IsFalse(background.raycastTarget, "El banner no debe bloquear raycasts.");
            foreach (Text text in bannerRect.GetComponentsInChildren<Text>(true))
            {
                Assert.IsFalse(text.raycastTarget, "Los textos del banner no deben bloquear raycasts.");
            }
        }

        [Test]
        public void NotificationBanner_MovesUp_WhenTrackerIsHidden()
        {
            HudRig rig = BuildHud(Width20x9, Height1080);
            rig.Hud.ShowNotification("Aviso breve.");
            InvokeLayout(rig.Presentation, Width20x9, Height1080);

            RectTransform banner = GetBannerRect(rig);
            float whileVisible = banner.anchoredPosition.y;

            rig.Tracker.trackerCanvasGroup.alpha = 0f;
            InvokeLayout(rig.Presentation, Width20x9, Height1080);
            float whileHidden = banner.anchoredPosition.y;

            Assert.Greater(whileHidden, whileVisible,
                "Sin tracker visible el banner debe subir a la zona inmediata bajo la barra superior.");
            Rect topBar = GetWorldRect((RectTransform)rig.Root.Find("TopBar"));
            Assert.LessOrEqual(GetWorldRect(banner).yMax, topBar.yMin + 0.5f,
                "Incluso sin tracker, el banner debe quedar debajo de la barra superior.");
        }

        // ------------------------------------------------------------------
        // 4.3 Fichas de comandas legibles y sin desbordar
        // ------------------------------------------------------------------

        [Test]
        public void OrderNotes_TextsAreAtLeast14_AndFitInsideTheirSlip()
        {
            HudRig rig = BuildHud(Width20x9, Height1080);
            string longestName = LongestRecipeName();

            TableOrderNotesUI.OrderSlipStatus[] statuses =
            {
                TableOrderNotesUI.OrderSlipStatus.NeedsTaking,
                TableOrderNotesUI.OrderSlipStatus.Cooking,
                TableOrderNotesUI.OrderSlipStatus.WaitingFood
            };

            for (int i = 0; i < statuses.Length; i++)
            {
                int tableNumber = 20 + i;
                var entry = new TableOrderNotesUI.TableOrderEntry
                {
                    table = null,
                    tableNumber = tableNumber,
                    recipe = CreateRecipe(longestName),
                    customer = null,
                    status = statuses[i],
                    patienceRatio = 0.5f
                };
                InvokePrivateMethod(rig.Notes, "CreateSlipItem", entry);

                Transform slip = rig.Notes.notesContainer.Find($"Slip_Table_{tableNumber}");
                Assert.IsNotNull(slip, $"Debe crearse la ficha de la mesa {tableNumber}.");

                Transform badgeTransform = slip.Find("TableBadge/Text");
                Transform titleTransform = slip.Find("TextColumn/RecipeTitle");
                Transform statusTransform = slip.Find("TextColumn/StatusLabel");
                Assert.IsNotNull(badgeTransform, "La ficha debe tener el badge de mesa.");
                Assert.IsNotNull(titleTransform, "La ficha debe tener el título de la receta.");
                Assert.IsNotNull(statusTransform, "La ficha debe tener la etiqueta de estado.");

                Text badge = badgeTransform.GetComponent<Text>();
                Text title = titleTransform.GetComponent<Text>();
                Text status = statusTransform.GetComponent<Text>();

                Assert.GreaterOrEqual(badge.fontSize, TableOrderNotesUI.MinFontSize,
                    "El badge de mesa debe ser >= 14 pt (R28.4).");
                Assert.GreaterOrEqual(title.fontSize, TableOrderNotesUI.MinFontSize,
                    "El título de la receta debe ser >= 14 pt (R28.4).");
                Assert.GreaterOrEqual(status.fontSize, TableOrderNotesUI.MinFontSize,
                    "El estado de la comanda debe ser >= 14 pt (R28.4).");

                AssertTextFits(badge);
                AssertTextFits(title);
                AssertTextFits(status);

                LayoutElement slipLayout = slip.GetComponent<LayoutElement>();
                Assert.IsNotNull(slipLayout, "La ficha debe declarar su LayoutElement.");
                RectTransform slipRect = (RectTransform)slip;
                Assert.AreEqual(slipRect.rect.height, slipLayout.preferredHeight, 0.01f,
                    "El alto declarado de la ficha debe coincidir con su rect.");
                Assert.GreaterOrEqual(slipLayout.minHeight, title.preferredHeight + status.preferredHeight,
                    "La ficha debe reservar alto para el título y el estado a 14 pt.");
            }

            Assert.IsNotNull(rig.Notes.headerTitleText);
            Assert.GreaterOrEqual(rig.Notes.headerTitleText.fontSize, TableOrderNotesUI.MinFontSize,
                "La cabecera de comandas debe ser >= 14 pt (R28.4).");
            AssertTextFits(rig.Notes.headerTitleText);
            Assert.GreaterOrEqual(rig.Notes.notesContainer.rect.height, TableOrderNotesUI.SlipHeight * 5f,
                "El contenedor debe alojar 5 fichas de altura completa sin desbordar.");
        }

        // ------------------------------------------------------------------
        // 4.4 Almacén de reserva lejos del joystick y de la pestaña del teléfono
        // ------------------------------------------------------------------

        [TestCase(Width20x9, Height1080)]
        [TestCase(PortraitWidth, PortraitHeight)]
        public void FallbackStorageButton_AnchorsClearOfJoystickPhoneTabActionAndDock(float width, float height)
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            HudRig rig = BuildHud(width, height, includeStorageButton: false);
            Assert.IsNull(rig.Hud.storageButton, "La escena simulada no trae botón de almacén: debe crearse el de reserva.");

            MobileTouchControlsUI controls = MobileTouchControlsUI.EnsureInstalled(rig.Canvas);
            Assert.IsNotNull(controls, "En móvil simulado deben instalarse los controles táctiles.");
            controls.transform.SetParent(rig.Root, false);
            controls.ResetToDefaultPosition();

            RectTransform phoneTab = CreateProxy(rig.Root, "PhoneTabProxy",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-24f, 22f), new Vector2(215f, 62f));
            RectTransform dock = rig.Root.Find("RestaurantActionDock") as RectTransform;
            Assert.IsNotNull(dock, "El dock de acciones debe existir.");

            InvokePrivateMethod(rig.Hud, "CreateFallbackStorageButton");
            Assert.IsNotNull(rig.Hud.storageButton, "El botón de almacén de reserva debe crearse.");
            RectTransform buttonRect = (RectTransform)rig.Hud.storageButton.transform;
            Assert.AreEqual(new Vector2(0.5f, 0f), buttonRect.anchorMin,
                "El almacén de reserva debe anclarse abajo al centro, lejos del joystick.");
            Assert.AreEqual(new Vector2(0.5f, 0f), buttonRect.anchorMax,
                "El almacén de reserva debe anclarse abajo al centro, lejos del joystick.");

            Rect button = GetWorldRect(buttonRect);
            AssertNoOverlap("Almacén de reserva", button, "Joystick", GetWorldRect(controls.joystickBase));
            AssertNoOverlap("Almacén de reserva", button, "Pestaña del teléfono", GetWorldRect(phoneTab));
            AssertNoOverlap("Almacén de reserva", button, "Botón de acción", GetWorldRect(controls.actionButtonRect));
            AssertNoOverlap("Almacén de reserva", button, "Dock", GetWorldRect(dock));

            foreach (Text text in buttonRect.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(text.fontSize, TableOrderNotesUI.MinFontSize,
                    "La etiqueta del almacén de reserva debe ser legible (>= 14 pt).");
            }
        }

        // ------------------------------------------------------------------
        // Helpers de construcción
        // ------------------------------------------------------------------

        private HudRig BuildHud(float width, float height, bool includeStorageButton = true)
        {
            var rig = new HudRig();

            GameObject canvasGo = Track(new GameObject("L403R_Canvas", typeof(RectTransform), typeof(Canvas)));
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
            if (includeStorageButton)
                rig.Hud.storageButton = CreateButton(hudGo.transform, "StorageBtn", "ALMACÉN");
            rig.Hud.inventoryButton = CreateButton(hudGo.transform, "InventoryBtn", "INVENTARIO");
            rig.Hud.openCloseButton = CreateButton(hudGo.transform, "OpenCloseBtn", "CERRADO");
            rig.Hud.staffButton = CreateButton(hudGo.transform, "StaffBtn", "PERSONAL");
            rig.Hud.masteryButton = CreateButton(hudGo.transform, "MasteryBtn", "MAESTRÍA");

            GameObject clockGo = Track(new GameObject("ClockWidget", typeof(RectTransform), typeof(DayNightClockUI)));
            rig.Clock = clockGo.GetComponent<DayNightClockUI>();
            rig.Clock.EnsureLayoutIntegrity();

            rig.Tracker = QuestHUDTrackerUI.EnsureInstalled(rig.Hud);
            rig.Notes = TableOrderNotesUI.EnsureInstalled(rig.Hud);

            rig.Presentation.Configure(rig.Hud, rig.Clock);
            InvokeLayout(rig.Presentation, width, height);
            return rig;
        }

        private RecipeSO CreateRecipe(string name)
        {
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeName = name;
            createdAssets.Add(recipe);
            return recipe;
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

        private static string LongestRecipeName()
        {
            // Solo platos servibles: las preparaciones intermedias (con outputIngredient)
            // nunca llegan como pedido de mesa, pero igual se cubre un mínimo de respaldo.
            string longest = "Pastel de Choclo de la Abuela";
            RecipeSO[] recipes = Resources.LoadAll<RecipeSO>("Recipes");
            foreach (RecipeSO recipe in recipes)
            {
                if (recipe == null) continue;
                if (string.IsNullOrEmpty(recipe.recipeName)) continue;
                if (recipe.outputIngredient != null) continue;
                if (recipe.recipeName.Length > longest.Length) longest = recipe.recipeName;
            }
            return longest;
        }

        private static void AssertTextFits(Text text)
        {
            Assert.IsNotNull(text, "El texto a medir debe existir.");
            Rect rect = text.rectTransform.rect;
            if (text.horizontalOverflow == HorizontalWrapMode.Wrap)
            {
                float neededHeight = text.preferredHeight;
                Assert.LessOrEqual(neededHeight, rect.height + 0.5f,
                    $"'{text.name}' necesita {neededHeight:0.#} px de alto y su ficha ofrece {rect.height:0.#} px.");
            }
            else
            {
                float neededWidth = text.preferredWidth;
                Assert.LessOrEqual(neededWidth, rect.width + 0.5f,
                    $"'{text.name}' necesita {neededWidth:0.#} px de ancho y su ficha ofrece {rect.width:0.#} px.");
            }
        }

        private static RectTransform GetBannerRect(HudRig rig)
        {
            GameObject banner = GetPrivateField<GameObject>(rig.Hud, "notificationPanel");
            Assert.IsNotNull(banner, "El banner de avisos debe existir.");
            return banner.transform as RectTransform;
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

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo '{fieldName}' no encontrado en {target.GetType().Name}.");
            return field.GetValue(target) as T;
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
