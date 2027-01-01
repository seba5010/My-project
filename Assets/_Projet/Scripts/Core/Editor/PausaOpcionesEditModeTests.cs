#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class PausaOpcionesEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public int DirtyCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                DirtyCallCount++;
                isSaveDirty = true;
            }
        }

        private GameObject saveGo;
        private GameObject audioGo;
        private GameObject radioGo;
        private GameObject pauseGo;
        private GameObject phoneGo;
        private GameObject clockGo;
        private GameObject cookGo;
        private GameObject inventoryGo;
        private GameObject buildMgrGo;
        private GameObject buildUiGo;
        private GameObject eventSystemGo;
        private string isolatedSavePath;

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;
            EscapeRouter.ResetForTests();
            SetStaticField(typeof(SceneAvailability), "CanLoadForTests", null);

            isolatedSavePath = Path.Combine(Path.GetTempPath(), $"vdc_pausa_test_{Guid.NewGuid():N}.json");
            SaveManager.SetSaveFilePathForTests(isolatedSavePath);

            saveGo = new GameObject("MockSaveManager");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                hasStartedGame = true,
                musicVolume = 0.8f,
                sfxVolume = 0.8f
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                SetStaticField(typeof(SceneAvailability), "CanLoadForTests", null);
                SaveManager.ClearSaveFilePathForTests();
                if (!string.IsNullOrEmpty(isolatedSavePath) && File.Exists(isolatedSavePath))
                {
                    try { File.Delete(isolatedSavePath); } catch { }
                }

                DestroyIfAlive(pauseGo);
                DestroyIfAlive(phoneGo);
                DestroyIfAlive(clockGo);
                DestroyIfAlive(cookGo);
                DestroyIfAlive(inventoryGo);
                DestroyIfAlive(buildMgrGo);
                DestroyIfAlive(buildUiGo);
                DestroyIfAlive(radioGo);
                DestroyIfAlive(audioGo);
                DestroyIfAlive(saveGo);
                DestroyIfAlive(eventSystemGo);

                CleanupSingletons();
            }
            finally
            {
                AudioManager.MenuPaused = false;
                AudioListener.pause = false;
                Time.timeScale = 1f;
                EscapeRouter.ResetForTests();
            }
        }

        private static void CleanupSingletons()
        {
            DestroyExisting<PauseMenuUI>();
            DestroyExisting<PhoneUIController>();
            DestroyExisting<CustomRadioManager>();
            DestroyExisting<AudioManager>();
            DestroyExisting<WorldClockManager>();
            DestroyExisting<CookStationUI>();
            DestroyExisting<InventoryUI>();
            DestroyExisting<BuildManager>();
            DestroyExisting<BuildUI>();
            DestroyExisting<SaveManager>();
            DestroyExisting<EventSystem>();

            SetStaticField(typeof(PauseMenuUI), "instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticProperty(typeof(CustomRadioManager), "Instance", null);
            SetStaticField(typeof(AudioManager), "_instance", null);
            SetStaticProperty(typeof(WorldClockManager), "Instance", null);
            SetStaticField(typeof(CookStationUI), "_instance", null);
            SetStaticField(typeof(InventoryUI), "_instance", null);
            SetStaticProperty(typeof(BuildManager), "Instance", null);
            SetStaticField(typeof(BuildUI), "_instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
        }

        private static void DestroyExisting<T>() where T : Component
        {
            var found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(found[i].gameObject);
                }
            }
        }

        private static void DestroyIfAlive(GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private PauseMenuUI CreatePauseMenu()
        {
            eventSystemGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            pauseGo = new GameObject("PauseMenuUI_Test");
            var pause = pauseGo.AddComponent<PauseMenuUI>();
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            InvokePrivateMethod(pause, "BuildUI");
            return pause;
        }

        private AudioManager CreateAudioManagerWithoutAwake()
        {
            audioGo = new GameObject("AudioManager_Test");
            var audio = audioGo.AddComponent<AudioManager>();
            audio.musicSource = audioGo.AddComponent<AudioSource>();
            audio.sfxSource = audioGo.AddComponent<AudioSource>();
            SetStaticField(typeof(AudioManager), "_instance", audio);
            return audio;
        }

        private CustomRadioManager CreateRadioManagerWithoutAwake()
        {
            radioGo = new GameObject("CustomRadioManager_Test");
            var radio = radioGo.AddComponent<CustomRadioManager>();
            var radioSource = radioGo.AddComponent<AudioSource>();
            radioSource.ignoreListenerPause = true;
            SetInstanceField(radio, "radioSource", radioSource);
            SetStaticProperty(typeof(CustomRadioManager), "Instance", radio);
            return radio;
        }

        [Test]
        public void PauseAndResume_RestoresTimeScaleAndAudioMenuPaused()
        {
            var pause = CreatePauseMenu();
            CreateAudioManagerWithoutAwake();
            CreateRadioManagerWithoutAwake();

            InvokePrivateMethod(pause, "Pause");
            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.IsTrue(AudioManager.MenuPaused);
            Assert.IsTrue(AudioListener.pause);

            InvokePrivateMethod(pause, "Resume");
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void Pause_PreservesMusicAndRadioVolumesOnResume()
        {
            var audio = CreateAudioManagerWithoutAwake();
            var radio = CreateRadioManagerWithoutAwake();
            audio.SetMusicVolume(0.35f);
            radio.SetVolume(0.45f);

            var pause = CreatePauseMenu();
            InvokePrivateMethod(pause, "Pause");
            Assert.IsTrue(AudioManager.MenuPaused);
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual(0.35f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0.45f, radio.Volume, 0.001f);

            InvokePrivateMethod(pause, "Resume");
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(0.35f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0.45f, radio.Volume, 0.001f);
        }

        [Test]
        public void PhoneCannotOpenWhilePaused_KeepsTimeScaleZeroAndPhoneClosed()
        {
            var pause = CreatePauseMenu();
            phoneGo = new GameObject("PhoneUI_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phone);
            phone.EnsureUIBuilt();

            InvokePrivateMethod(pause, "Pause");
            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);

            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests);
            Assert.AreEqual(0f, Time.timeScale);

            phone.OpenToView(PhoneUIController.View.Tienda);
            Assert.IsFalse(phone.IsOpenForTests);
            Assert.AreEqual(0f, Time.timeScale);
        }

        [Test]
        public void PauseOverOpenModals_ClosesCookInventoryAndBuildBeforeOpeningPause()
        {
            var pause = CreatePauseMenu();

            cookGo = new GameObject("CookStationUI_Test");
            var cook = cookGo.AddComponent<CookStationUI>();
            SetStaticField(typeof(CookStationUI), "_instance", cook);
            var cookView = new GameObject("CookingReferenceOverlay");
            cookView.transform.SetParent(cookGo.transform, false);
            cookView.SetActive(true);
            SetInstanceField(cook, "view", cookView);

            inventoryGo = new GameObject("InventoryUI_Test");
            var inventory = inventoryGo.AddComponent<InventoryUI>();
            SetStaticField(typeof(InventoryUI), "_instance", inventory);
            inventory.panelRoot = new GameObject("InventoryPanel");
            inventory.panelRoot.transform.SetParent(inventoryGo.transform, false);
            inventory.panelRoot.SetActive(true);

            buildMgrGo = new GameObject("BuildManager_Test");
            var buildMgr = buildMgrGo.AddComponent<BuildManager>();
            SetStaticProperty(typeof(BuildManager), "Instance", buildMgr);
            buildMgr.isBuildMode = true;

            buildUiGo = new GameObject("BuildUI_Test");
            var buildUi = buildUiGo.AddComponent<BuildUI>();
            SetStaticField(typeof(BuildUI), "_instance", buildUi);
            buildUi.panelRoot = new GameObject("BuildPanel");
            buildUi.panelRoot.transform.SetParent(buildUiGo.transform, false);
            buildUi.panelRoot.SetActive(true);

            Assert.IsTrue(GetStaticProperty<bool>(typeof(CookStationUI), "IsVisible"));
            Assert.IsTrue(inventory.IsOpen());
            Assert.IsTrue(buildMgr.isBuildMode);

            InvokePrivateMethod(pause, "Pause");

            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.IsFalse(GetStaticProperty<bool>(typeof(CookStationUI), "IsVisible"));
            Assert.IsFalse(inventory.IsOpen());
            Assert.IsFalse(buildMgr.isBuildMode);
        }

        [Test]
        public void ProcessEscapeAndBack_OpensAndClosesPauseAndRespectsTouchSettingsModal()
        {
            var pause = CreatePauseMenu();

            Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true));
            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);

            EscapeRouter.ResetForTests();
            VillaDelChef.UI.MobileTouchControlsUI.simulateMobileInEditor = true;
            InvokePrivateMethod(pause, "OpenTouchSettingsModal");
            var touchModal = GetInstanceField<GameObject>(pause, "touchSettingsModalRoot");
            Assert.IsNotNull(touchModal);
            Assert.IsTrue(touchModal.activeSelf);

            Assert.IsTrue(pause.ProcessEscapeAndBack(backPressedOverride: true));
            Assert.IsFalse(touchModal.activeSelf);
            Assert.IsTrue(PauseMenuUI.IsPaused);
            VillaDelChef.UI.MobileTouchControlsUI.simulateMobileInEditor = false;
            UnityEngine.Object.DestroyImmediate(touchModal);

            EscapeRouter.ResetForTests();
            Assert.IsTrue(pause.ProcessEscapeAndBack(backPressedOverride: true));
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
        }

        [Test]
        public void WorldClockManager_DoesNotTickDuringPause()
        {
            clockGo = new GameObject("WorldClockManager_Test");
            var clock = clockGo.AddComponent<WorldClockManager>();
            SetStaticProperty(typeof(WorldClockManager), "Instance", clock);

            var pause = CreatePauseMenu();
            Assert.IsTrue(clock.ShouldTickClock());

            InvokePrivateMethod(pause, "Pause");
            Assert.IsFalse(clock.ShouldTickClock());

            InvokePrivateMethod(pause, "Resume");
            Assert.IsTrue(clock.ShouldTickClock());
        }

        [Test]
        public void VolumeSettings_PersistAndApplyToCorrectChannels()
        {
            var audio = CreateAudioManagerWithoutAwake();
            var radio = CreateRadioManagerWithoutAwake();
            audio.SetMusicVolume(0.8f);
            audio.SetSFXVolume(0.8f);
            radio.SetVolume(0.85f);

            PhoneUIController.SetMusicVolumeSetting(0.42f);
            Assert.AreEqual(0.42f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0.42f, SaveManager.Instance.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(0.8f, audio.sfxSource.volume, 0.001f);
            Assert.AreEqual(0.85f, radio.Volume, 0.001f);

            PhoneUIController.SetSfxVolumeSetting(0.63f);
            Assert.AreEqual(0.63f, audio.sfxSource.volume, 0.001f);
            Assert.AreEqual(0.63f, SaveManager.Instance.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.42f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0.85f, radio.Volume, 0.001f);

            radio.SetVolume(0.28f);
            Assert.AreEqual(0.28f, radio.Volume, 0.001f);
            Assert.AreEqual(0.42f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0.63f, audio.sfxSource.volume, 0.001f);
        }

        [Test]
        public void SaveAndReturnToMenu_WhenSceneUnavailable_ResetsStateAndOnDestroyReleasesPause()
        {
            var pause = CreatePauseMenu();
            InvokePrivateMethod(pause, "Pause");

            SetStaticField(typeof(SceneAvailability), "CanLoadForTests", (Func<string, bool>)(_ => false));
            LogAssert.Expect(LogType.Error, "[PauseMenuUI] Scene '01_MainMenu' is unavailable. Check Build Settings.");
            InvokePrivateMethod(pause, "SaveAndReturnToMenu");

            Assert.IsFalse(GetInstanceField<bool>(pause, "isReturningToMenu"));
            Assert.IsTrue(PauseMenuUI.IsPaused);

            InvokePrivateMethod(pause, "OnDestroy");
            UnityEngine.Object.DestroyImmediate(pauseGo);
            pauseGo = null;
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.AreEqual(1f, Time.timeScale);
            Assert.IsFalse(AudioManager.MenuPaused);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(null, value);
                    return;
                }
            }
            Assert.Fail($"Static field '{fieldName}' not found on {type.Name}");
        }

        private static T GetStaticProperty<T>(Type type, string propName)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var prop = t.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (prop != null)
                {
                    return (T)prop.GetValue(null);
                }
            }
            Assert.Fail($"Static property '{propName}' not found on {type.Name}");
            return default;
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var prop = t.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (prop != null)
                {
                    prop.SetValue(null, value);
                    return;
                }
            }
            Assert.Fail($"Static property '{propName}' not found on {type.Name}");
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
            }
            Assert.Fail($"Instance field '{fieldName}' not found on {target.GetType().Name}");
        }

        private static T GetInstanceField<T>(object target, string fieldName)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    return (T)field.GetValue(target);
                }
            }
            Assert.Fail($"Instance field '{fieldName}' not found on {target.GetType().Name}");
            return default;
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var method = t.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    return method.Invoke(target, args);
                }
            }
            Assert.Fail($"Method '{methodName}' not found on {target.GetType().Name}");
            return null;
        }
    }
}
#endif
