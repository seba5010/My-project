#if UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_GAMEPAD")]
    public class GamepadEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private readonly List<InputDevice> addedDevices = new List<InputDevice>();
        private float prevTimeScale;
        private EventSystem createdEventSystem;
        private EventSystem prevEventSystem;
        private bool prevMenuPaused;
        private bool prevBackgroundSuspended;

        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags PrivateStatic = BindingFlags.Static | BindingFlags.NonPublic;

        [SetUp]
        public void SetUp()
        {
            prevTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            prevEventSystem = EventSystem.current;
            createdEventSystem = null;
            prevMenuPaused = AudioManager.MenuPaused;
            prevBackgroundSuspended = (bool)(typeof(AudioManager).GetField("backgroundSuspended", PrivateStatic)?.GetValue(null) ?? false);
            typeof(AudioManager).GetField("backgroundSuspended", PrivateStatic)?.SetValue(null, false);
            AudioManager.MenuPaused = false;
            spawned.Clear();
            addedDevices.Clear();
            EscapeRouter.ResetForTests();

            if (EventSystem.current == null)
            {
                var esGo = Track(new GameObject("EventSystem_SimGamepad", typeof(EventSystem), typeof(StandaloneInputModule)));
                createdEventSystem = esGo.GetComponent<EventSystem>();
                var registryField = typeof(EventSystem).GetField("m_EventSystems", PrivateStatic);
                if (registryField?.GetValue(null) is List<EventSystem> registry && !registry.Contains(createdEventSystem))
                {
                    registry.Add(createdEventSystem);
                }
                EventSystem.current = createdEventSystem;
            }
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = 0; i < spawned.Count; i++)
                {
                    if (spawned[i] == null) continue;
                    var pc = spawned[i].GetComponent<PlayerController>();
                    if (pc != null)
                    {
                        typeof(PlayerController).GetMethod("OnDisable", PrivateInstance)?.Invoke(pc, null);
                    }
                }

                for (int i = addedDevices.Count - 1; i >= 0; i--)
                {
                    if (addedDevices[i] != null && addedDevices[i].added)
                    {
                        InputSystem.RemoveDevice(addedDevices[i]);
                    }
                }
                addedDevices.Clear();
            }
            finally
            {
                try
                {
                    EscapeRouter.ResetForTests();
                    Time.timeScale = prevTimeScale;
                    typeof(AudioManager).GetField("backgroundSuspended", PrivateStatic)?.SetValue(null, prevBackgroundSuspended);
                    AudioManager.MenuPaused = prevMenuPaused;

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

                    typeof(PauseMenuUI).GetField("instance", PrivateStatic)?.SetValue(null, null);
                    typeof(PhoneUIController).GetField("active", PrivateStatic)?.SetValue(null, null);
                    typeof(InventoryUI).GetField("_instance", PrivateStatic)?.SetValue(null, null);
                    typeof(OrderBoardUI).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
                    typeof(PlayerController).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
                    typeof(HUDController).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
                    typeof(TutorialUI).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, null);
                }
                finally
                {
                    for (int i = 0; i < spawned.Count; i++)
                    {
                        if (spawned[i] != null) UnityEngine.Object.DestroyImmediate(spawned[i]);
                    }
                    spawned.Clear();
                }
            }
        }

        private Gamepad AddVirtualGamepad()
        {
            var pad = InputSystem.AddDevice<Gamepad>();
            addedDevices.Add(pad);
            InputSystem.Update();
            return pad;
        }

        private static void QueueGamepadState(Gamepad pad, Vector2 leftStick = default, GamepadButton? pressedButton = null)
        {
            var state = new GamepadState { leftStick = leftStick };
            if (pressedButton.HasValue)
            {
                state = state.WithButton(pressedButton.Value, true);
            }
            InputSystem.QueueStateEvent(pad, state);
            InputSystem.Update();
        }

        [Test]
        public void SimulatedGamepad_LeftStick_AppliesDeadzoneAndMovesPlayer_UnlessModalBlocks()
        {
            Gamepad pad = AddVirtualGamepad();
            var go = Track(new GameObject("Player_SimGamepad"));
            var pc = go.AddComponent<PlayerController>();

            // Deriva dentro de zona muerta -> sin movimiento
            QueueGamepadState(pad, leftStick: new Vector2(0.12f, -0.10f));
            typeof(PlayerController).GetMethod("ReadMovementInput", PrivateInstance).Invoke(pc, null);
            Assert.AreEqual(Vector2.zero, pc.MoveInput);
            Assert.IsFalse(pc.IsMoving);

            // Stick 360° fuera de zona muerta -> movimiento normalizado/escalado
            QueueGamepadState(pad, leftStick: new Vector2(0.75f, 0.5f));
            typeof(PlayerController).GetMethod("ReadMovementInput", PrivateInstance).Invoke(pc, null);
            Assert.IsTrue(pc.IsMoving);
            Assert.Greater(pc.MoveInput.x, 0f);
            Assert.Greater(pc.MoveInput.y, 0f);

            // Abrir teléfono -> UIInputFocusGuard bloquea movimiento y resetea input
            var phoneGo = Track(new GameObject("Phone_SimGamepad"));
            var phone = phoneGo.AddComponent<PhoneUIController>();
            typeof(PhoneUIController).GetField("active", PrivateStatic)?.SetValue(null, phone);
            phone.TogglePhone();

            Assert.IsTrue(UIInputFocusGuard.BlocksWorldMovementAndCamera);
            typeof(PlayerController).GetMethod("Update", PrivateInstance).Invoke(pc, null);
            Assert.AreEqual(Vector2.zero, pc.MoveInput);
            Assert.IsFalse(pc.IsMoving);
        }

        [Test]
        public void SimulatedGamepad_ButtonB_RoutesBackViaEscapeRouter_AndDoesNotOpenPause()
        {
            bool closed = false;
            var owner = new object();
            EscapeRouter.Register(owner, () => closed = true);

            // En EditMode InputSystem.Update no garantiza wasPressedThisFrame; se prueba el enrutamiento directo.
            bool handled = EscapeRouter.HandleBackPress(escapePressedOverride: true);
            Assert.IsTrue(handled);
            Assert.IsTrue(closed);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame);

            // Sin paneles y tras limpiar el frame: B (backPressedOverride) no debe abrir la pausa
            EscapeRouter.ResetForTests();
            var pauseGo = Track(new GameObject("Pause_SimGamepad"));
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            typeof(PauseMenuUI).GetField("instance", PrivateStatic)?.SetValue(null, pause);
            Assert.IsFalse(pause.ProcessEscapeAndBack(escapePressedOverride: false, startPressedOverride: false, backPressedOverride: true));
            Assert.IsFalse(PauseMenuUI.IsPaused);
        }

        [Test]
        public void SimulatedGamepad_StartAndNorth_OpenPauseAndTogglePhone()
        {
            var phoneGo = Track(new GameObject("Phone_SimGamepad2"));
            var phone = phoneGo.AddComponent<PhoneUIController>();
            typeof(PhoneUIController).GetField("active", PrivateStatic)?.SetValue(null, phone);

            // Alternar teléfono (equivalente a botón North/Y)
            phone.TogglePhone();
            Assert.IsTrue(phone.IsOpenForTests);

            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests);

            // Start abre la pausa mediante enrutamiento directo
            var pauseGo = Track(new GameObject("Pause_SimGamepad2"));
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            typeof(PauseMenuUI).GetField("instance", PrivateStatic)?.SetValue(null, pause);
            typeof(PauseMenuUI).GetMethod("BuildUI", PrivateInstance).Invoke(pause, null);

            Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: false, startPressedOverride: true, backPressedOverride: false));
            Assert.IsTrue(PauseMenuUI.IsPaused);
            EscapeRouter.ResetForTests();
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Panel, true));
            Assert.IsTrue(pause.ProcessEscapeAndBack(false, false, true));
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Phone, true));
        }

        [Test]
        public void SimulatedGamepad_DisconnectMidGameplay_ClearsInputWithoutExceptions()
        {
            Gamepad pad = AddVirtualGamepad();
            var go = Track(new GameObject("Player_Disconnect"));
            var pc = go.AddComponent<PlayerController>();
            typeof(PlayerController).GetMethod("OnEnable", PrivateInstance).Invoke(pc, null);

            QueueGamepadState(pad, leftStick: new Vector2(0.9f, 0f));
            typeof(PlayerController).GetMethod("ReadMovementInput", PrivateInstance).Invoke(pc, null);
            Assert.IsTrue(pc.IsMoving);

            // Desconectar a mitad de partida no lanza excepciones ni deja deriva pegada
            Assert.DoesNotThrow(() =>
            {
                InputSystem.RemoveDevice(pad);
                addedDevices.Remove(pad);
                InputSystem.Update();
                typeof(PlayerController).GetMethod("Update", PrivateInstance).Invoke(pc, null);
            });

            Assert.IsFalse(pc.IsMoving);
            Assert.AreEqual(Vector2.zero, pc.MoveInput);
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }
    }
}
#endif
