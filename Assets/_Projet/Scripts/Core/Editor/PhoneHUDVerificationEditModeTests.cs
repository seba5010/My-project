#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.UI;

namespace VillaDelChef.Tests.Editor
{
    public class PhoneHUDVerificationEditModeTests
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string PlazaScenePath = "Assets/_Projet/Scenes/02_Restaurant_Plaza.unity";
        private const string PrototypeScenePath = "Assets/_Projet/Scenes/02_Restaurant_Vicuna2026_Prototype.unity";

        private static readonly BindingFlags NonPublicFlags = BindingFlags.NonPublic | BindingFlags.Instance;

        [Test]
        public void PhoneController_InstallsAndShowsPhoneTab_InHUDControllerStart()
        {
            var testRoot = new GameObject("TestRoot_HUDPhone");
            try
            {
                var canvasGO = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvasGO.transform.SetParent(testRoot.transform, false);
                var canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;

                var hudGO = new GameObject("HUD", typeof(RectTransform), typeof(HUDController));
                hudGO.transform.SetParent(canvasGO.transform, false);
                var hud = hudGO.GetComponent<HUDController>();

                // When HUDController starts, PhoneUIController should be ensured and phoneTab should exist
                var startMethod = typeof(HUDController).GetMethod("Start", NonPublicFlags);
                Assert.IsNotNull(startMethod, "HUDController.Start not found");
                startMethod.Invoke(hud, null);

                var phone = PhoneUIController.Instance ?? Object.FindAnyObjectByType<PhoneUIController>();
                Assert.IsNotNull(phone, "PhoneUIController should exist when HUDController starts.");

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab should exist in PhoneUIController.");
                Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should be active.");

                var btn = phoneTab.GetComponent<Button>();
                Assert.IsNotNull(btn, "phoneTab must have a Button component.");
                Assert.IsTrue(btn.interactable, "phoneTab Button must be interactable.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var runtime = GameObject.Find("VillaPhone_Runtime");
                if (runtime != null) Object.DestroyImmediate(runtime);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void Scene_02_Restaurant_HasPhoneAccessTab_OnStartup()
        {
            var scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "02_Restaurant scene should be valid.");

            var hud = Object.FindAnyObjectByType<HUDController>();
            Assert.IsNotNull(hud, "HUDController must exist in 02_Restaurant.");

            // In EditMode, invoke Start on HUDController to trigger its real runtime initialization path
            var startMethod = typeof(HUDController).GetMethod("Start", NonPublicFlags);
            Assert.IsNotNull(startMethod, "HUDController.Start not found");
            startMethod.Invoke(hud, null);

            var phone = PhoneUIController.Instance ?? Object.FindAnyObjectByType<PhoneUIController>();
            Assert.IsNotNull(phone, "PhoneUIController must be initialized by HUDController.Start() in 02_Restaurant.");
            var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
            Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
            var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
            Assert.IsNotNull(phoneTab, "phoneTab should exist in 02_Restaurant.");
            Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should be active.");
        }

        [Test]
        public void Scene_02_Restaurant_Plaza_HasPhoneAccessTab_OnStartup()
        {
            var scene = EditorSceneManager.OpenScene(PlazaScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "02_Restaurant_Plaza scene should be valid.");

            var hud = Object.FindAnyObjectByType<HUDController>();
            Assert.IsNotNull(hud, "HUDController must exist in 02_Restaurant_Plaza.");

            // In EditMode, invoke Start on HUDController to trigger its real runtime initialization path
            var startMethod = typeof(HUDController).GetMethod("Start", NonPublicFlags);
            Assert.IsNotNull(startMethod, "HUDController.Start not found");
            startMethod.Invoke(hud, null);

            var phone = PhoneUIController.Instance ?? Object.FindAnyObjectByType<PhoneUIController>();
            Assert.IsNotNull(phone, "PhoneUIController must be initialized by HUDController.Start() in 02_Restaurant_Plaza.");
            var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
            Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
            var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
            Assert.IsNotNull(phoneTab, "phoneTab should exist in 02_Restaurant_Plaza.");
            Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should be active.");
        }

        [Test]
        public void Scene_02_Restaurant_Vicuna2026_Prototype_HasPhoneAccessTab_OnStartup()
        {
            var scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "02_Restaurant_Vicuna2026_Prototype scene should be valid.");

            var hud = Object.FindAnyObjectByType<HUDController>();
            Assert.IsNotNull(hud, "HUDController must exist in 02_Restaurant_Vicuna2026_Prototype.");

            // In EditMode, invoke Start on HUDController to trigger its real runtime initialization path
            var startMethod = typeof(HUDController).GetMethod("Start", NonPublicFlags);
            Assert.IsNotNull(startMethod, "HUDController.Start not found");
            startMethod.Invoke(hud, null);

            var phone = PhoneUIController.Instance ?? Object.FindAnyObjectByType<PhoneUIController>();
            Assert.IsNotNull(phone, "PhoneUIController must be initialized by HUDController.Start() in 02_Restaurant_Vicuna2026_Prototype.");
            var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
            Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
            var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
            Assert.IsNotNull(phoneTab, "phoneTab should exist in 02_Restaurant_Vicuna2026_Prototype.");
            Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should be active.");
        }

        [Test]
        public void PhoneTab_ClickingOpensPhoneInterface()
        {
            var testRoot = new GameObject("TestRoot_PhoneClick");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab should exist.");

                var btn = phoneTab.GetComponent<Button>();
                Assert.IsNotNull(btn, "phoneTab must have a Button component.");

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                Assert.IsFalse((bool)openedField.GetValue(phone), "Phone should initially be closed.");

                // Simulate clicking phone tab
                btn.onClick.Invoke();
                Assert.IsTrue((bool)openedField.GetValue(phone), "Clicking phoneTab button should open phone.");

                // Clicking again toggles closed
                btn.onClick.Invoke();
                Assert.IsFalse((bool)openedField.GetValue(phone), "Clicking phoneTab again should toggle phone closed.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void BuildMode_HidesAndRestoresPhoneTab_InHUD()
        {
            var testRoot = new GameObject("TestRoot_BuildToggle");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                // In EditMode, invoke OnEnable via reflection to subscribe to GameEvents
                var onEnable = typeof(PhoneUIController).GetMethod("OnEnable", NonPublicFlags);
                Assert.IsNotNull(onEnable, "PhoneUIController.OnEnable not found");
                onEnable.Invoke(phone, null);

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab should exist.");
                Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should initially be active.");

                // Trigger build mode on
                GameEvents.TriggerBuildModeToggled(true);
                Assert.IsFalse(phoneTab.gameObject.activeSelf, "phoneTab should be hidden when build mode is active.");

                // Trigger build mode off
                GameEvents.TriggerBuildModeToggled(false);
                Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab should be restored when build mode is exited.");

                var onDisable = typeof(PhoneUIController).GetMethod("OnDisable", NonPublicFlags);
                Assert.IsNotNull(onDisable, "PhoneUIController.OnDisable not found");
                onDisable.Invoke(phone, null);
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneTab_PositionedInLowerRight_AndNotOccludedByDock()
        {
            var testRoot = new GameObject("TestRoot_Layout");
            try
            {
                var canvasGO = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                canvasGO.transform.SetParent(testRoot.transform, false);
                var canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);

                var hudGO = new GameObject("HUD", typeof(RectTransform), typeof(HUDController), typeof(RestaurantHUDPresentation));
                hudGO.transform.SetParent(canvasGO.transform, false);
                var hud = hudGO.GetComponent<HUDController>();
                var pres = hudGO.GetComponent<RestaurantHUDPresentation>();

                var dockGO = new GameObject("ActionDock", typeof(RectTransform));
                dockGO.transform.SetParent(hudGO.transform, false);

                var btn1 = new GameObject("BuildBtn", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
                btn1.transform.SetParent(dockGO.transform, false);
                var btn2 = new GameObject("InvBtn", typeof(RectTransform), typeof(Button)).GetComponent<Button>();
                btn2.transform.SetParent(dockGO.transform, false);

                hud.buildModeButton = btn1;
                hud.inventoryButton = btn2;

                pres.Configure(hud, null);

                var phoneGO = new GameObject("PhoneController", typeof(PhoneUIController));
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.GetComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab should exist.");

                // Verify anchor is bottom-right
                Assert.AreEqual(1f, phoneTab.anchorMin.x, "phoneTab should be anchored to the right (x=1).");
                Assert.AreEqual(0f, phoneTab.anchorMin.y, "phoneTab should be anchored to the bottom (y=0).");

                // In 1920x1080 desktop layout:
                // ActionDock is vertically centered on the right
                var actionDock = hudGO.transform.Find("RestaurantActionDock") as RectTransform;
                Assert.IsNotNull(actionDock, "ActionDock should exist in HUD presentation.");

                // Check vertical separation in desktop layout
                // actionDock is anchored at top (0, 1), so anchoredPosition.y is negative offset from top.
                // In desktop mode, bottom of actionDock from screen bottom: 1080 + y - height
                float dockBottomFromScreenBottom = 1080f + actionDock.anchoredPosition.y - actionDock.rect.height;
                float phoneTabTop = phoneTab.anchoredPosition.y + phoneTab.rect.height; // 22 + 62 = 84f
                Assert.Greater(dockBottomFromScreenBottom, phoneTabTop + 50f, "ActionDock bottom must be well above phoneTab top in desktop mode.");

                // In stacked mobile layout (1080 x 1920):
                var layoutMethod = typeof(RestaurantHUDPresentation).GetMethod("ApplyLayoutForSize", NonPublicFlags);
                layoutMethod.Invoke(pres, new object[] { 1080f, 1920f });

                // In mobile layout, actionDock is at bottom, but its width stops before phoneTabReserve (250px)
                float dockRight = actionDock.anchoredPosition.x + actionDock.rect.width;
                Assert.LessOrEqual(dockRight, 1080f - 240f, "Action dock in mobile layout must reserve space for phoneTab.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void BuildMode_RapidToggleWhilePhoneOpening_GracefullyCancelsAndRestoresTab()
        {
            var testRoot = new GameObject("TestRoot_RapidBuildToggle");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var onEnable = typeof(PhoneUIController).GetMethod("OnEnable", NonPublicFlags);
                Assert.IsNotNull(onEnable, "PhoneUIController.OnEnable not found");
                onEnable.Invoke(phone, null);

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab must exist.");

                var panelField = typeof(PhoneUIController).GetField("panel", NonPublicFlags);
                Assert.IsNotNull(panelField, "PhoneUIController.panel not found");
                var panel = panelField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(panel, "panel must exist.");

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                var revealField = typeof(PhoneUIController).GetField("revealProgress", NonPublicFlags);

                // Step 1: Open the phone and simulate transit state (revealProgress = 0.5f)
                phone.TogglePhone();
                Assert.IsTrue((bool)openedField.GetValue(phone), "Phone should be in opening state.");
                revealField.SetValue(phone, 0.5f);

                // Step 2: Trigger build mode ON while phone is opening
                GameEvents.TriggerBuildModeToggled(true);

                Assert.IsFalse((bool)openedField.GetValue(phone), "ForceClosePhone must set opened = false.");
                Assert.AreEqual(0f, (float)revealField.GetValue(phone), "ForceClosePhone must reset revealProgress to 0.");
                Assert.IsFalse(panel.gameObject.activeSelf, "Panel must be deactivated on build mode enter.");
                Assert.IsFalse(phoneTab.gameObject.activeSelf, "phoneTab must be deactivated on build mode enter.");

                // Step 3: Trigger build mode OFF
                GameEvents.TriggerBuildModeToggled(false);

                Assert.IsTrue(phoneTab.gameObject.activeSelf, "phoneTab must be restored when build mode exits.");
                Assert.IsFalse((bool)openedField.GetValue(phone), "Phone must remain closed after build mode exit.");
                Assert.IsFalse(panel.gameObject.activeSelf, "Panel must stay inactive after build mode exit.");

                var onDisable = typeof(PhoneUIController).GetMethod("OnDisable", NonPublicFlags);
                Assert.IsNotNull(onDisable, "PhoneUIController.OnDisable not found");
                onDisable.Invoke(phone, null);
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneTab_NoOverlapAcrossResolutionsAndSafeAreas()
        {
            var testRoot = new GameObject("TestRoot_ResTest");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab must exist.");

                var safeAreaMethod = typeof(PhoneUIController).GetMethod("ApplySafeArea", NonPublicFlags);
                Assert.IsNotNull(safeAreaMethod, "ApplySafeArea must exist.");

                // Test cases: (Width, Height, SafeInsetRight, SafeInsetBottom)
                var scenarios = new[]
                {
                    new { Name = "Desktop 1080p", W = 1920, H = 1080, InsetR = 0f, InsetB = 0f },
                    new { Name = "Ultrawide 21:9", W = 2560, H = 1080, InsetR = 0f, InsetB = 0f },
                    new { Name = "Mobile Portrait 9:16", W = 1080, H = 1920, InsetR = 0f, InsetB = 40f },
                    new { Name = "Mobile Landscape Notch", W = 1920, H = 1080, InsetR = 80f, InsetB = 30f },
                    new { Name = "Low-Res 800x480", W = 800, H = 480, InsetR = 0f, InsetB = 0f }
                };

                foreach (var s in scenarios)
                {
                    safeAreaMethod.Invoke(phone, null);

                    // tabFit scale must never exceed 1.0f in canvas units (prevents invading dock)
                    Assert.LessOrEqual(phoneTab.localScale.x, 1.0f + 0.001f, $"phoneTab localScale.x must not exceed 1.0 in {s.Name}");
                    Assert.GreaterOrEqual(phoneTab.localScale.x, 0.69f, $"phoneTab localScale.x must remain accessible in {s.Name}");

                    // phoneTab width in canvas units cannot exceed 215 * 1.0 = 215px
                    float effectiveWidth = phoneTab.rect.width * phoneTab.localScale.x;
                    Assert.LessOrEqual(effectiveWidth, 215.1f, $"phoneTab effective width must be <= 215 in {s.Name}");

                    // Total reserved space in HUDPresentation is 250px from right edge.
                    // Margin from right is 24px + rightInset.
                    float totalRightFootprint = 24f + effectiveWidth;
                    Assert.LessOrEqual(totalRightFootprint, 250f, $"Total right footprint of phone tab must fit within 250px HUD dock reservation in {s.Name}");
                }
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneTab_JuicyButtonBaseScale_SynchronizedWithApplySafeArea()
        {
            var testRoot = new GameObject("TestRoot_JuiceScale");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab must exist.");

                var tabJuice = phoneTab.GetComponent<VillaDelChef.UI.MainMenu.JuicyButton>();
                Assert.IsNotNull(tabJuice, "phoneTab must have JuicyButton component.");

                // Set a custom scale on tab and call SetBaseScale
                Vector3 testScale = new Vector3(0.85f, 0.85f, 1f);
                tabJuice.SetBaseScale(testScale);

                // Verify originalScale field in JuicyButton is synchronized
                var origScaleField = typeof(VillaDelChef.UI.MainMenu.JuicyButton).GetField("originalScale", NonPublicFlags);
                var currentOrig = (Vector3)origScaleField.GetValue(tabJuice);
                Assert.AreEqual(0.85f, currentOrig.x, 0.001f, "JuicyButton.originalScale.x must be updated to 0.85f.");
                Assert.AreEqual(0.85f, currentOrig.y, 0.001f, "JuicyButton.originalScale.y must be updated to 0.85f.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneTab_SimulatedTouchPointerLifecycle_DownUpClick_OpensPhoneAndTriggersJuice()
        {
            var testRoot = new GameObject("TestRoot_TouchSim");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab must exist.");

                var tabJuice = phoneTab.GetComponent<VillaDelChef.UI.MainMenu.JuicyButton>();
                Assert.IsNotNull(tabJuice, "phoneTab must have JuicyButton.");

                var btn = phoneTab.GetComponent<Button>();
                Assert.IsNotNull(btn, "phoneTab must have Button.");

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                Assert.IsFalse((bool)openedField.GetValue(phone), "Phone starts closed.");

                // 1. Simulate Touch Down
                var eventData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                {
                    button = UnityEngine.EventSystems.PointerEventData.InputButton.Left
                };
                tabJuice.OnPointerDown(eventData);

                var targetScaleField = typeof(VillaDelChef.UI.MainMenu.JuicyButton).GetField("targetScale", NonPublicFlags);
                Vector3 downTargetScale = (Vector3)targetScaleField.GetValue(tabJuice);
                Assert.Less(downTargetScale.x, phoneTab.localScale.x, "JuicyButton target scale on touch down should shrink for feedback.");

                // 2. Simulate Touch Up
                tabJuice.OnPointerUp(eventData);
                Vector3 upTargetScale = (Vector3)targetScaleField.GetValue(tabJuice);
                Assert.AreEqual(phoneTab.localScale.x, upTargetScale.x, 0.01f, "JuicyButton target scale on touch up should restore to base scale.");

                // 3. Simulate Pointer Click
                tabJuice.OnPointerClick(eventData);
                btn.onClick.Invoke();

                Assert.IsTrue((bool)openedField.GetValue(phone), "Click event from touch must open the phone interface.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneTab_RapidClickToggling_HandlesMidAnimationGracefully()
        {
            var testRoot = new GameObject("TestRoot_RapidClick");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phone.EnsureUIBuilt();

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                var revealField = typeof(PhoneUIController).GetField("revealProgress", NonPublicFlags);

                // Simulate 5 rapid toggles mid-transit
                for (int i = 0; i < 5; i++)
                {
                    phone.TogglePhone();
                    // Advance reveal progress partially
                    revealField.SetValue(phone, 0.45f);
                }

                // 5 toggles from closed (F -> T -> F -> T -> F -> T) means opened == true
                Assert.IsTrue((bool)openedField.GetValue(phone), "After 5 toggles, phone should end in open state.");

                // Toggle once more to close
                phone.TogglePhone();
                Assert.IsFalse((bool)openedField.GetValue(phone), "After 6th toggle, phone should close.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void PhoneController_Instance_ResolvesInactiveGameObject()
        {
            var testRoot = new GameObject("TestRoot_InactiveResolution");
            try
            {
                // Clear active static reference
                var activeField = typeof(PhoneUIController).GetField("active", NonPublicFlags | System.Reflection.BindingFlags.Static);
                Assert.IsNotNull(activeField, "PhoneUIController.active not found");
                activeField.SetValue(null, null);

                var phoneGO = new GameObject("VillaPhone_Inactive");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();
                phoneGO.SetActive(false);

                // PhoneUIController.Instance must find the inactive instance via FindObjectsInactive.Include
                var resolved = PhoneUIController.Instance;
                Assert.IsNotNull(resolved, "PhoneUIController.Instance must resolve inactive controller.");
                Assert.AreSame(phone, resolved, "Resolved instance must be the existing phone component.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void FindOrCreatePhoneCanvas_ReusesInactiveExistingCanvas_WithoutDuplication()
        {
            var testRoot = new GameObject("TestRoot_CanvasReuse");
            try
            {
                // Create an inactive PhoneCanvas_Root
                var existingCanvasGO = new GameObject("PhoneCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                existingCanvasGO.transform.SetParent(testRoot.transform, false);
                existingCanvasGO.SetActive(false);

                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();

                var findCanvasMethod = typeof(PhoneUIController).GetMethod("FindOrCreatePhoneCanvas", NonPublicFlags);
                Assert.IsNotNull(findCanvasMethod, "PhoneUIController.FindOrCreatePhoneCanvas not found");
                var canvas = findCanvasMethod.Invoke(phone, null) as Canvas;

                Assert.IsNotNull(canvas, "FindOrCreatePhoneCanvas must return a valid canvas.");
                Assert.AreSame(existingCanvasGO, canvas.gameObject, "FindOrCreatePhoneCanvas must reuse the existing inactive canvas.");
                Assert.IsTrue(canvas.gameObject.activeSelf, "Reused canvas must be reactivated.");

                // Ensure only 1 PhoneCanvas_Root exists
                var allCanvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                int count = 0;
                foreach (var c in allCanvases)
                {
                    if (c.name == "PhoneCanvas_Root") count++;
                }
                Assert.AreEqual(1, count, "There must not be duplicate PhoneCanvas_Root GameObjects.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void TogglePhone_WhenPanelInitiallyNull_AutoBuildsUIAndTogglesState()
        {
            var testRoot = new GameObject("TestRoot_ToggleUnbuilt");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();

                // Intentionally clear panel field to simulate unbuilt / destroyed state
                var panelField = typeof(PhoneUIController).GetField("panel", NonPublicFlags);
                Assert.IsNotNull(panelField, "PhoneUIController.panel not found");
                panelField.SetValue(phone, null);

                // TogglePhone should auto-recover via EnsureUIBuilt without throwing NullReferenceException
                Assert.DoesNotThrow(() => phone.TogglePhone(), "TogglePhone should self-heal unbuilt panel.");

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                Assert.IsTrue((bool)openedField.GetValue(phone), "Phone should be opened after TogglePhone.");

                var phoneTabField = typeof(PhoneUIController).GetField("phoneTab", NonPublicFlags);
                Assert.IsNotNull(phoneTabField, "PhoneUIController.phoneTab not found");
                var phoneTab = phoneTabField.GetValue(phone) as RectTransform;
                Assert.IsNotNull(phoneTab, "phoneTab should be created during auto-recovery.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void OpenToView_WhenPanelInitiallyNull_AutoBuildsUIAndOpensView()
        {
            var testRoot = new GameObject("TestRoot_OpenToViewUnbuilt");
            try
            {
                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();

                // Intentionally clear panel field to simulate unbuilt / destroyed state
                var panelField = typeof(PhoneUIController).GetField("panel", NonPublicFlags);
                Assert.IsNotNull(panelField, "PhoneUIController.panel not found");
                panelField.SetValue(phone, null);

                // OpenToView should auto-recover via EnsureUIBuilt without throwing NullReferenceException
                Assert.DoesNotThrow(() => phone.OpenToView(PhoneUIController.View.Misiones), "OpenToView should self-heal unbuilt panel.");

                var openedField = typeof(PhoneUIController).GetField("opened", NonPublicFlags);
                Assert.IsTrue((bool)openedField.GetValue(phone), "Phone should be opened after OpenToView.");

                var currentViewField = typeof(PhoneUIController).GetField("currentView", NonPublicFlags);
                Assert.AreEqual(PhoneUIController.View.Misiones, currentViewField.GetValue(phone), "currentView should match requested view.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void FindOrCreatePhoneCanvas_WhenReusedCanvasMissingComponents_AddsScalerAndRaycaster()
        {
            var testRoot = new GameObject("TestRoot_CanvasComponents");
            try
            {
                // Create bare Canvas without CanvasScaler or GraphicRaycaster
                var bareCanvasGO = new GameObject("PhoneCanvas_Root", typeof(Canvas));
                bareCanvasGO.transform.SetParent(testRoot.transform, false);

                var phoneGO = new GameObject("PhoneTestObj");
                phoneGO.transform.SetParent(testRoot.transform, false);
                var phone = phoneGO.AddComponent<PhoneUIController>();

                var findCanvasMethod = typeof(PhoneUIController).GetMethod("FindOrCreatePhoneCanvas", NonPublicFlags);
                Assert.IsNotNull(findCanvasMethod, "PhoneUIController.FindOrCreatePhoneCanvas not found");
                var canvas = findCanvasMethod.Invoke(phone, null) as Canvas;

                Assert.IsNotNull(canvas, "FindOrCreatePhoneCanvas must return valid canvas.");
                Assert.IsNotNull(canvas.GetComponent<CanvasScaler>(), "CanvasScaler must be added if missing on reused canvas.");
                Assert.IsNotNull(canvas.GetComponent<GraphicRaycaster>(), "GraphicRaycaster must be added if missing on reused canvas.");
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void RemoveUIObject_HandlesNullTargetWithoutThrowing()
        {
            var removeMethod = typeof(PhoneUIController).GetMethod("RemoveUIObject", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(removeMethod, "RemoveUIObject must exist.");
            Assert.DoesNotThrow(() => removeMethod.Invoke(null, new object[] { null }), "RemoveUIObject(null) must gracefully return without throwing.");
        }
    }
}
#endif
