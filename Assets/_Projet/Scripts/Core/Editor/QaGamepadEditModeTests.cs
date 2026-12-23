#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_GAMEPAD")]
    public class QaGamepadEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private float prevTimeScale;
        private EventSystem createdEventSystem;
        private EventSystem prevEventSystem;

        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            prevTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            prevEventSystem = EventSystem.current;
            createdEventSystem = null;
            spawned.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = prevTimeScale;

            if (createdEventSystem != null)
            {
                var registryField = typeof(EventSystem).GetField("m_EventSystems", PrivateStatic);
                if (registryField?.GetValue(null) is List<EventSystem> registry)
                {
                    registry.Remove(createdEventSystem);
                }
                if (EventSystem.current == createdEventSystem)
                {
                    EventSystem.current = prevEventSystem != null ? prevEventSystem : null;
                }
                createdEventSystem = null;
            }

            SetStaticMember(typeof(PauseMenuUI), "instance", null);
            SetStaticMember(typeof(PhoneUIController), "Instance", null);
            SetStaticMember(typeof(InventoryUI), "Instance", null);
            SetStaticMember(typeof(RecipeMasteryUI), "Instance", null);
            SetStaticMember(typeof(OrderBoardUI), "Instance", null);
            SetStaticMember(typeof(StaffMenuUI), "Instance", null);
            SetStaticMember(typeof(HUDController), "Instance", null);
            SetStaticMember(typeof(PlayerController), "Instance", null);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
        }

        [Test]
        public void StickDeadzone_EliminatesDriftAndRescalesActiveRange()
        {
            Assert.AreEqual(Vector2.zero, PlayerController.ApplyStickDeadzone(Vector2.zero));
            Assert.AreEqual(Vector2.zero, PlayerController.ApplyStickDeadzone(new Vector2(0.15f, 0f)));
            Assert.AreEqual(Vector2.zero, PlayerController.ApplyStickDeadzone(new Vector2(0.14f, 0.14f)));

            Vector2 mid = PlayerController.ApplyStickDeadzone(new Vector2(0.6f, 0f));
            Assert.Greater(mid.x, 0.4f);
            Assert.Less(mid.x, 0.6f);
            Assert.AreEqual(0f, mid.y, 0.0001f);

            Vector2 full = PlayerController.ApplyStickDeadzone(new Vector2(1f, 0f));
            Assert.AreEqual(1f, full.x, 0.0001f);
            Assert.AreEqual(0f, full.y, 0.0001f);
        }

        [Test]
        public void PlayerController_OnDisable_ResetsMovementInput_NoStuckWalkOnDisconnect()
        {
            var go = Track(new GameObject("Player_QA"));
            var pc = go.AddComponent<PlayerController>();

            typeof(PlayerController).GetField("moveInput", PrivateInstance).SetValue(pc, new Vector2(0.8f, -0.5f));
            typeof(PlayerController).GetField("isMoving", PrivateInstance).SetValue(pc, true);

            Assert.IsTrue(pc.IsMoving);
            Assert.AreNotEqual(Vector2.zero, pc.MoveInput);

            typeof(PlayerController).GetMethod("OnDisable", PrivateInstance).Invoke(pc, null);

            Assert.IsFalse(pc.IsMoving);
            Assert.AreEqual(Vector2.zero, pc.MoveInput);
        }

        [Test]
        public void PauseMenuUI_PauseAndResume_SetsInitialSelectionAndBlocksWorld()
        {
            EnsureEventSystem();

            var pauseGo = Track(new GameObject("PauseMenuUI_QA"));
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            SetStaticMember(typeof(PauseMenuUI), "instance", pause);
            typeof(PauseMenuUI).GetMethod("BuildUI", PrivateInstance).Invoke(pause, null);

            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.IsFalse(UIInputFocusGuard.IsModalBlockingWorld);

            typeof(PauseMenuUI).GetMethod("Pause", PrivateInstance).Invoke(pause, null);

            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            var modalRoot = typeof(PauseMenuUI).GetField("modalRoot", PrivateInstance).GetValue(pause) as GameObject;
            Assert.IsNotNull(modalRoot);
            Assert.IsTrue(modalRoot.activeInHierarchy);

            GameObject selected = EventSystem.current.currentSelectedGameObject;
            Assert.IsNotNull(selected, "La pausa debe seleccionar un botón inicial al abrirse.");
            Assert.IsTrue(selected.transform.IsChildOf(modalRoot.transform));

            typeof(PauseMenuUI).GetMethod("Resume", PrivateInstance).Invoke(pause, null);
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.IsFalse(UIInputFocusGuard.IsModalBlockingWorld);
        }

        [Test]
        public void UIInputFocusGuard_BlocksWorldAndSelectsInitialButton_ForRestaurantModals()
        {
            Canvas canvas = CreateTestCanvas();
            EnsureEventSystem();

            // 1. InventoryUI
            var invGo = Track(new GameObject("InventoryPanel", typeof(RectTransform)));
            invGo.transform.SetParent(canvas.transform, false);
            var invBtn = CreateTestButton(invGo.transform, "InvFirstBtn");
            var inv = invGo.AddComponent<InventoryUI>();
            inv.panelRoot = invGo;
            SetStaticMember(typeof(InventoryUI), "Instance", inv);
            invGo.SetActive(true);

            Assert.IsTrue(inv.IsOpen());
            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            Assert.AreEqual(invBtn.gameObject, UIInputFocusGuard.EnsureModalSelection(invGo));
            invGo.SetActive(false);
            SetStaticMember(typeof(InventoryUI), "Instance", null);

            // 2. RecipeMasteryUI
            var masteryGo = Track(new GameObject("MasteryPanel", typeof(RectTransform)));
            masteryGo.transform.SetParent(canvas.transform, false);
            var masteryBtn = CreateTestButton(masteryGo.transform, "MasteryFirstBtn");
            var mastery = masteryGo.AddComponent<RecipeMasteryUI>();
            mastery.panelRoot = masteryGo;
            SetStaticMember(typeof(RecipeMasteryUI), "Instance", mastery);
            masteryGo.SetActive(true);

            Assert.IsTrue(mastery.IsOpen);
            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            Assert.AreEqual(masteryBtn.gameObject, UIInputFocusGuard.EnsureModalSelection(masteryGo));
            masteryGo.SetActive(false);
            SetStaticMember(typeof(RecipeMasteryUI), "Instance", null);

            // 3. OrderBoardUI
            var orderGo = Track(new GameObject("OrderBoardPanel", typeof(RectTransform)));
            orderGo.transform.SetParent(canvas.transform, false);
            var orderBtn = CreateTestButton(orderGo.transform, "OrderFirstBtn");
            var order = orderGo.AddComponent<OrderBoardUI>();
            order.panelRoot = orderGo;
            SetStaticMember(typeof(OrderBoardUI), "Instance", order);
            orderGo.SetActive(true);

            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            Assert.AreEqual(orderBtn.gameObject, UIInputFocusGuard.EnsureModalSelection(orderGo));
            orderGo.SetActive(false);
            SetStaticMember(typeof(OrderBoardUI), "Instance", null);

            // 4. StaffMenuUI
            var staffGo = Track(new GameObject("StaffMenuRoot", typeof(RectTransform)));
            staffGo.transform.SetParent(canvas.transform, false);
            var staffBtn = CreateTestButton(staffGo.transform, "StaffFirstBtn");
            var staff = staffGo.AddComponent<StaffMenuUI>();
            typeof(StaffMenuUI).GetField("menuRoot", PrivateInstance).SetValue(staff, staffGo);
            SetStaticMember(typeof(StaffMenuUI), "Instance", staff);
            staffGo.SetActive(true);

            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            Assert.AreEqual(staffBtn.gameObject, UIInputFocusGuard.EnsureModalSelection(UIInputFocusGuard.GetStaffMenuRoot()));
            staffGo.SetActive(false);
            SetStaticMember(typeof(StaffMenuUI), "Instance", null);

            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);
        }

        [Test]
        public void PhoneUIController_TogglePhone_OpensAndCloses_AndBlocksWorldWhenOpen()
        {
            var phoneGo = Track(new GameObject("PhoneUI_QA"));
            var phone = phoneGo.AddComponent<PhoneUIController>();
            SetStaticMember(typeof(PhoneUIController), "Instance", phone);

            Assert.IsFalse(phone.BlocksWorldInput);
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            phone.TogglePhone();
            Assert.IsTrue(phone.IsOpenForTests);
            Assert.IsTrue(phone.BlocksWorldInput);
            Assert.IsTrue(UIInputFocusGuard.IsPhoneBlockingWorld);
            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);

            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests);
            Assert.IsFalse(phone.BlocksWorldInput);
            Assert.IsFalse(UIInputFocusGuard.BlocksWorldMovementAndCamera);
        }

        [Test]
        public void HUDController_HandleGamepadModalInput_SelectsInitialButtonInOpenModal()
        {
            Canvas canvas = CreateTestCanvas();
            EnsureEventSystem();

            var invGo = Track(new GameObject("InventoryPanel_HUD", typeof(RectTransform)));
            invGo.transform.SetParent(canvas.transform, false);
            var invBtn = CreateTestButton(invGo.transform, "InvFirstBtn_HUD");
            var inv = invGo.AddComponent<InventoryUI>();
            inv.panelRoot = invGo;
            SetStaticMember(typeof(InventoryUI), "Instance", inv);
            invGo.SetActive(true);

            EventSystem.current.SetSelectedGameObject(null);
            typeof(HUDController).GetMethod("HandleGamepadModalInput", PrivateStatic).Invoke(null, null);

            Assert.AreEqual(invBtn.gameObject, EventSystem.current.currentSelectedGameObject);
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var esGo = Track(new GameObject("EventSystem_QA", typeof(EventSystem), typeof(StandaloneInputModule)));
            var es = esGo.GetComponent<EventSystem>();
            var registryField = typeof(EventSystem).GetField("m_EventSystems", PrivateStatic);
            if (registryField?.GetValue(null) is List<EventSystem> registry && !registry.Contains(es))
            {
                registry.Add(es);
            }
            createdEventSystem = es;
            EventSystem.current = es;
        }

        private Canvas CreateTestCanvas()
        {
            var go = Track(new GameObject("Canvas_QA", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            return canvas;
        }

        private static Button CreateTestButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = go.GetComponent<Image>();
            return btn;
        }

        private static void SetStaticMember(System.Type type, string memberName, object value)
        {
            if (type == typeof(PhoneUIController) && memberName == "Instance")
            {
                var activeField = type.GetField("active", BindingFlags.Static | BindingFlags.NonPublic);
                activeField?.SetValue(null, value);
                return;
            }
            var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            string lowerCamel = "_" + char.ToLowerInvariant(memberName[0]) + memberName.Substring(1);
            var field = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(lowerCamel, BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName.ToLowerInvariant(), BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            field?.SetValue(null, value);
        }
    }
}
#endif
