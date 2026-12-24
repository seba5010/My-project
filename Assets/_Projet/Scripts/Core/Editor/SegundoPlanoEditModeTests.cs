#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.PlayerInput;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_SEGUNDO_PLANO: pruebas EditMode del ciclo de vida en segundo plano
    /// (OnApplicationPause / OnApplicationFocus) para SaveManager, WorldClockManager,
    /// AudioManager, CustomRadioManager, CustomerController, CookingStation,
    /// PauseMenuUI y TouchInputManager.
    /// </summary>
    [TestFixture]
    [Category("QA_SEGUNDO_PLANO")]
    public sealed class SegundoPlanoEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private sealed class MockSaveManager : SaveManager
        {
            public int SaveCallCount;
            public bool SaveReturnValue = true;
            private SaveData data = new SaveData();

            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }

            public override bool SaveGame()
            {
                SaveCallCount++;
                if (!SaveReturnValue) return false;

                string json = JsonUtility.ToJson(data, true);
                SetField(this, "lastSavedJson", json);
                isSaveDirty = false;
                object interruption = GetField<object>(this, "interruption");
                InvokeMethod(interruption, "RecordSave", Time.frameCount);
                return true;
            }
        }

        private EditModeStaticScope scope;
        private GameObject saveHost;
        private MockSaveManager mockSave;
        private string tempDir;
        private string tempSavePath;

        private bool prevForceIgnoreBatchMode;
        private string prevSavePathOverride;
        private bool prevBackgroundSuspended;
        private bool prevMenuPaused;
        private bool prevListenerPause;
        private float prevTimeScale;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(WorldClockManager),
                typeof(AudioManager),
                typeof(CustomRadioManager),
                typeof(PauseMenuUI),
                typeof(TouchInputManager));

            prevForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;
            FieldInfo overrideField = typeof(SaveManager).GetField("saveFilePathOverride", StaticFlags);
            Assert.IsNotNull(overrideField);
            prevSavePathOverride = (string)overrideField.GetValue(null);

            prevBackgroundSuspended = GetStaticField<bool>(typeof(AudioManager), "backgroundSuspended");
            prevMenuPaused = AudioManager.MenuPaused;
            prevListenerPause = AudioListener.pause;
            prevTimeScale = Time.timeScale;

            SetStaticField(typeof(AudioManager), "backgroundSuspended", false);
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            tempDir = Path.Combine(Path.GetTempPath(), "VDC_SegundoPlano_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempSavePath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);

            SaveManager.SetSaveFilePathForTests(tempSavePath);
            SaveManager.ForceIgnoreBatchModeForTests = true;

            saveHost = new GameObject("SegundoPlano_MockSave");
            saveHost.SetActive(false);
            mockSave = saveHost.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                coins = 250
            };
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            CookingStation.allActiveStations.Clear();

            if (saveHost != null) UnityEngine.Object.DestroyImmediate(saveHost);

            SaveManager.SetSaveFilePathForTests(prevSavePathOverride);
            SaveManager.ForceIgnoreBatchModeForTests = prevForceIgnoreBatchMode;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            SetStaticField(typeof(AudioManager), "backgroundSuspended", prevBackgroundSuspended);
            AudioManager.MenuPaused = prevMenuPaused;
            AudioListener.pause = prevListenerPause;
            Time.timeScale = prevTimeScale;

            scope.Dispose();

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); }
                catch (Exception ex) { Debug.LogWarning($"[SegundoPlanoTests] Cleanup failed: {ex.Message}"); }
            }
        }

        [Test]
        public void SaveManager_PauseAndFocusLost_SavesOnce()
        {
            mockSave.isSaveDirty = true;

            InvokeMethod(mockSave, "OnApplicationPause", true);
            InvokeMethod(mockSave, "OnApplicationFocus", false);
            InvokeMethod(mockSave, "FinishSession", false);

            Assert.AreEqual(1, mockSave.SaveCallCount,
                "OnApplicationPause(true) seguido de OnApplicationFocus(false) debe guardar una sola vez.");
        }

        [Test]
        public void SaveManager_PauseWhileLoadingSession_DoesNotSave()
        {
            mockSave.isSaveDirty = true;
            SetField(mockSave, "loadingData", true);

            InvokeMethod(mockSave, "OnApplicationPause", true);

            Assert.AreEqual(0, mockSave.SaveCallCount,
                "No debe guardar mientras la sesión esté cargando (evita save a medio construir).");
        }

        [Test]
        public void SaveManager_PauseBeforeGameStarted_DoesNotSave()
        {
            mockSave.CurrentSave.hasStartedGame = false;
            mockSave.isSaveDirty = true;

            InvokeMethod(mockSave, "OnApplicationPause", true);

            Assert.AreEqual(0, mockSave.SaveCallCount,
                "No debe guardar si la partida aún no ha comenzado.");
        }

        [Test]
        public void SaveManager_PauseInEditModeWithoutTestIsolation_DoesNotSave()
        {
            SaveManager.ForceIgnoreBatchModeForTests = false;
            SaveManager.SetSaveFilePathForTests(null);
            mockSave.isSaveDirty = true;

            InvokeMethod(mockSave, "OnApplicationPause", true);

            Assert.AreEqual(0, mockSave.SaveCallCount,
                "En EditMode sin aislamiento de pruebas no debe disparar guardado en segundo plano.");
        }

        [Test]
        public void SaveManager_RealInstancePathWinsOverTestOverride_DoesNotSave()
        {
            SetField(mockSave, "saveFilePath", Path.Combine(Application.persistentDataPath, SaveManager.SAVE_FILE_NAME));
            InvokeMethod(mockSave, "OnApplicationFocus", false);
            InvokeMethod(mockSave, "OnApplicationPause", true);
            InvokeMethod(mockSave, "FinishSession", false);
            Assert.AreEqual(0, mockSave.SaveCallCount);
        }

        [Test]
        public void SaveManager_IgnoreBatchAloneDoesNotIsolateSave()
        {
            SaveManager.SetSaveFilePathForTests(null);
            SaveManager.PersistentDataPathProviderForTests = null;
            InvokeMethod(mockSave, "OnApplicationPause", true);
            InvokeMethod(mockSave, "FinishSession", false);
            Assert.AreEqual(0, mockSave.SaveCallCount);
        }

        [Test]
        public void ResumeFromLongBackground_DoesNotAdvanceClockOrBurnReadyDish()
        {
            var clockGo = new GameObject("SegundoPlano_Clock");
            clockGo.SetActive(false);
            var clock = clockGo.AddComponent<WorldClockManager>();
            int minutesBefore = clock.CurrentMinutesOfDay;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_sp_test";
            recipe.recipeName = "Plato Test";
            recipe.cookTimeSeconds = 10f;
            recipe.canSpoilOnStation = true;
            recipe.collectionGraceSeconds = 5f;

            var stationGo = new GameObject("SegundoPlano_Station");
            stationGo.SetActive(false);
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            station.currentState = StationState.DishReady;
            station.currentRecipe = recipe;
            station.totalCookTime = 10f;
            station.currentCookTimer = 10f;
            station.readyElapsed = 0f;
            CookingStation.allActiveStations.Add(station);

            try
            {
                long oneHourAgo = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600;
                SetField(mockSave, "kitchenPauseTimestamp", oneHourAgo);

                InvokeMethod(mockSave, "OnApplicationPause", false);

                Assert.AreEqual(minutesBefore, clock.CurrentMinutesOfDay,
                    "El reloj del juego no debe saltar por tiempo real en segundo plano.");
                Assert.AreEqual(StationState.DishReady, station.currentState,
                    "El plato listo no debe quemarse al volver de segundo plano.");
                Assert.AreEqual(0f, station.readyElapsed, 0.0001f,
                    "readyElapsed no debe avanzar durante segundo plano.");
                Assert.AreEqual(0L, GetField<long>(mockSave, "kitchenPauseTimestamp"),
                    "kitchenPauseTimestamp debe limpiarse al reanudar.");
            }
            finally
            {
                CookingStation.allActiveStations.Remove(station);
                UnityEngine.Object.DestroyImmediate(stationGo);
                UnityEngine.Object.DestroyImmediate(clockGo);
                UnityEngine.Object.DestroyImmediate(recipe);
            }
        }

        [Test]
        public void CustomerPatience_DoesNotExpireWithoutGameplayDeltaTime()
        {
            var customerGo = new GameObject("SegundoPlano_Customer");
            customerGo.SetActive(false);
            var customer = customerGo.AddComponent<CustomerController>();
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = 60f;

            try
            {
                bool timedOutZero = customer.AdvancePatience(0f);
                bool timedOutFrame = customer.AdvancePatience(0.016f);

                Assert.IsFalse(timedOutZero);
                Assert.IsFalse(timedOutFrame);
                Assert.Greater(customer.currentPatience, 59f,
                    "La paciencia del cliente solo debe avanzar con deltaTime de juego acotado.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(customerGo);
            }
        }

        [Test]
        public void AudioAndRadio_PauseOnBackground_AndResumeRespectsPauseMenu()
        {
            var host = new GameObject("SegundoPlano_Audio");
            host.SetActive(false);
            var audioManager = host.AddComponent<AudioManager>();
            audioManager.musicSource = host.AddComponent<AudioSource>();
            audioManager.sfxSource = host.AddComponent<AudioSource>();
            var radio = host.AddComponent<CustomRadioManager>();
            var pauseMenu = host.AddComponent<PauseMenuUI>();

            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioManager);
            EditModeStaticScope.InstanceField(typeof(CustomRadioManager)).SetValue(null, radio);
            SetStaticField(typeof(PauseMenuUI), "instance", pauseMenu);

            try
            {
                InvokeMethod(audioManager, "OnApplicationPause", true);

                Assert.IsTrue(GetStaticField<bool>(typeof(AudioManager), "backgroundSuspended"));
                Assert.IsTrue(AudioListener.pause);
                Assert.IsTrue(GetField<bool>(radio, "appSuspended"));

                // El menú de pausa queda activo mientras está en segundo plano.
                AudioManager.MenuPaused = true;
                InvokeMethod(radio, "SetMenuPaused", true);

                InvokeMethod(audioManager, "OnApplicationPause", false);

                Assert.IsFalse(GetStaticField<bool>(typeof(AudioManager), "backgroundSuspended"));
                Assert.IsFalse(GetField<bool>(radio, "appSuspended"));
                Assert.IsTrue(AudioListener.pause,
                    "Al volver de segundo plano con PauseMenu abierto, el audio debe seguir pausado.");
                Assert.IsTrue(GetField<bool>(radio, "menuPaused"),
                    "La radio debe respetar la pausa del menú al volver de segundo plano.");

                // Al cerrar el menú de pausa se libera el audio y la radio.
                AudioManager.MenuPaused = false;
                InvokeMethod(radio, "SetMenuPaused", false);

                Assert.IsFalse(AudioListener.pause);
                Assert.IsFalse(GetField<bool>(radio, "menuPaused"));
            }
            finally
            {
                InvokeMethod(audioManager, "UnregisterEvents");
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void TouchInputManager_OnApplicationPause_ClearsActiveTouchSoItDoesNotStick()
        {
            var inputGo = new GameObject("SegundoPlano_Touch");
            inputGo.SetActive(false);
            var touchInput = inputGo.AddComponent<TouchInputManager>();

            try
            {
                touchInput.ProcessSingleTouch(TouchPhase.Began, new Vector2(120f, 120f), Vector2.zero, false);
                Assert.IsTrue(GetField<bool>(touchInput, "singleTouchActive"));

                InvokeMethod(touchInput, "OnApplicationPause", true);

                Assert.IsFalse(GetField<bool>(touchInput, "singleTouchActive"),
                    "Al pausar la app, el toque activo debe cancelarse.");
                Assert.IsFalse(GetField<bool>(touchInput, "isDragging"));
                Assert.IsFalse(GetField<bool>(touchInput, "isLongPressTriggered"));
                Assert.IsTrue(GetField<bool>(touchInput, "mousePressConsumed"));

                // Un Moved/Ended residual al volver sin un nuevo Began no debe reactivar ni arrastrar.
                touchInput.ProcessSingleTouch(TouchPhase.Moved, new Vector2(300f, 300f), new Vector2(180f, 180f), false);
                touchInput.ProcessSingleTouch(TouchPhase.Ended, new Vector2(300f, 300f), Vector2.zero, false);

                Assert.IsFalse(GetField<bool>(touchInput, "singleTouchActive"));
                Assert.IsFalse(GetField<bool>(touchInput, "isDragging"));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(inputGo);
            }
        }

        private static object InvokeMethod(object target, string name, params object[] args)
        {
            Type type = target.GetType();
            MethodInfo method = FindMethod(type, name);
            Assert.IsNotNull(method, $"Método '{name}' no encontrado en {type.Name}.");
            return method.Invoke(target, args);
        }

        private static MethodInfo FindMethod(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                MethodInfo method = current.GetMethod(name, InstanceFlags | BindingFlags.DeclaredOnly);
                if (method != null) return method;
            }
            return null;
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = FindField(target.GetType(), name);
            Assert.IsNotNull(field, $"Campo '{name}' no encontrado en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = FindField(target.GetType(), name);
            Assert.IsNotNull(field, $"Campo '{name}' no encontrado en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static FieldInfo FindField(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(name, InstanceFlags | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }

        private static T GetStaticField<T>(Type type, string name)
        {
            FieldInfo field = type.GetField(name, StaticFlags);
            Assert.IsNotNull(field, $"Campo estático '{name}' no encontrado en {type.Name}.");
            return (T)field.GetValue(null);
        }

        private static void SetStaticField(Type type, string name, object value)
        {
            FieldInfo field = type.GetField(name, StaticFlags);
            Assert.IsNotNull(field, $"Campo estático '{name}' no encontrado en {type.Name}.");
            field.SetValue(null, value);
        }
    }
}
#endif
