#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_AUDIO_PAUSA:
    /// - Pausa del menú y suspensión de app silencian música, radio y SFX de servicio.
    /// - Al reanudar, música/radio mantienen volumen y estado previo (sin saltar a 1).
    /// - Al volver a la app estando en pausa de menú, la radio no se reanuda sola.
    /// - Duplicados de AudioManager (p. ej. 03_Prologue -> 02_Restaurant) desarman fuentes duplicadas.
    /// - OnDestroy limpia fuentes de audio (incluyendo pitchedSfxSource).
    /// </summary>
    [TestFixture]
    [Category("QA_AUDIO_PAUSA")]
    public class AudioPausaEditModeTests
    {
        private const BindingFlags InstanceFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;

        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private EditModeStaticScope scope;
        private GameObject host;
        private GameObject saveHost;
        private GameObject duplicateHost;
        private AudioManager audioManager;
        private CustomRadioManager radioManager;
        private PauseMenuUI pauseMenu;
        private MockSaveManager mockSave;
        private AudioClip testClip;

        private bool oldBackgroundSuspended;
        private bool oldMenuPaused;
        private bool oldListenerPause;
        private float oldTimeScale;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(AudioManager), typeof(CustomRadioManager), typeof(SaveManager), typeof(PauseMenuUI));

            oldBackgroundSuspended = (bool)typeof(AudioManager).GetField("backgroundSuspended", StaticFlags).GetValue(null);
            oldMenuPaused = AudioManager.MenuPaused;
            oldListenerPause = AudioListener.pause;
            oldTimeScale = Time.timeScale;

            typeof(AudioManager).GetField("backgroundSuspended", StaticFlags).SetValue(null, false);
            AudioManager.MenuPaused = false;
            Time.timeScale = 1f;

            saveHost = new GameObject("AudioPausaTest_Save");
            mockSave = saveHost.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.musicVolume = 0.35f;
            mockSave.CurrentSave.sfxVolume = 0.45f;
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, mockSave);

            host = new GameObject("AudioPausaTest_Host");
            audioManager = host.AddComponent<AudioManager>();
            audioManager.musicSource = host.AddComponent<AudioSource>();
            audioManager.sfxSource = host.AddComponent<AudioSource>();
            radioManager = host.AddComponent<CustomRadioManager>();
            pauseMenu = host.AddComponent<PauseMenuUI>();

            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioManager);
            EditModeStaticScope.InstanceField(typeof(CustomRadioManager)).SetValue(null, radioManager);
            typeof(PauseMenuUI).GetField("instance", StaticFlags).SetValue(null, pauseMenu);

            testClip = AudioClip.Create("AudioPausa_TestClip", 44100, 1, 44100, false);
        }

        [TearDown]
        public void TearDown()
        {
            if (audioManager != null)
            {
                InvokeMethod(audioManager, "UnregisterEvents");
            }
            if (duplicateHost != null) Object.DestroyImmediate(duplicateHost);
            if (host != null) Object.DestroyImmediate(host);
            if (saveHost != null) Object.DestroyImmediate(saveHost);
            if (testClip != null) Object.DestroyImmediate(testClip);

            typeof(AudioManager).GetField("backgroundSuspended", StaticFlags).SetValue(null, oldBackgroundSuspended);
            AudioManager.MenuPaused = oldMenuPaused;
            AudioListener.pause = oldListenerPause;
            Time.timeScale = oldTimeScale;

            scope.Dispose();
        }

        private static object InvokeMethod(object target, string name, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(name, InstanceFlags);
            Assert.IsNotNull(method, $"Método '{name}' no encontrado en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static T GetField<T>(object target, string name)
        {
            FieldInfo field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Campo '{name}' no encontrado en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            FieldInfo field = target.GetType().GetField(name, InstanceFlags);
            Assert.IsNotNull(field, $"Campo '{name}' no encontrado en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        [Test]
        public void Pause_And_Resume_PreservesMusicVolumeAndBlocksPlaybackWhilePaused()
        {
            audioManager.SetMusicVolume(0.35f);
            audioManager.SetSFXVolume(0.45f);
            audioManager.backgroundMusic = testClip;

            InvokeMethod(pauseMenu, "Pause");

            Assert.IsTrue(AudioManager.MenuPaused);
            Assert.IsTrue(AudioListener.pause);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            // Intentar iniciar música estando en pausa no debe reproducir.
            audioManager.EnsureMusicPlaying();
            audioManager.PlayMusic(testClip);
            Assert.IsFalse(audioManager.IsMusicPlaying);

            InvokeMethod(pauseMenu, "ReleasePause");

            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse(AudioListener.pause);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.AreEqual(0.35f, audioManager.musicSource.volume, 0.001f, "El volumen de música no debe saltar a 1 al reanudar.");
            Assert.AreEqual(0.45f, audioManager.sfxSource.volume, 0.001f, "El volumen de SFX no debe saltar a 1 al reanudar.");
        }

        [Test]
        public void Pause_And_Resume_HardwarePlayback_PreservesPositionAndStopsInPause()
        {
            if (Application.isBatchMode)
                Assert.Ignore("Requiere salida de audio activa fuera de batchmode.");

            audioManager.SetMusicVolume(0.4f);
            audioManager.PlayMusic(testClip);
            Assert.IsTrue(audioManager.IsMusicPlaying);

            InvokeMethod(pauseMenu, "Pause");
            Assert.IsFalse(audioManager.IsMusicPlaying, "La música debe silenciarse durante la pausa.");

            InvokeMethod(pauseMenu, "ReleasePause");
            Assert.AreEqual(0.4f, audioManager.musicSource.volume, 0.001f);
        }

        [Test]
        public void ServiceSfx_DoesNotPlayOrLoadResources_WhenMenuPausedOrAppSuspended()
        {
            audioManager.sfxDishServed = testClip;
            int beforeCount = audioManager.ServiceSfxResourceLoadCount;

            InvokeMethod(pauseMenu, "Pause");
            audioManager.PlayServiceSfx(ServiceSfx.DishServed);
            audioManager.PlayServiceSfx(ServiceSfx.CustomerArrived);
            Assert.AreEqual(beforeCount, audioManager.ServiceSfxResourceLoadCount,
                "En pausa de menú, PlayServiceSfx no debe cargar ni reproducir SFX de servicio.");

            InvokeMethod(pauseMenu, "ReleasePause");

            audioManager.SuspendAudioForBackground();
            audioManager.PlayServiceSfx(ServiceSfx.CustomerSeated);
            Assert.AreEqual(beforeCount, audioManager.ServiceSfxResourceLoadCount,
                "En segundo plano, PlayServiceSfx no debe cargar ni reproducir SFX de servicio.");

            audioManager.ResumeAudioFromBackground();
        }

        [Test]
        public void Radio_DoesNotResumeOnAppReturn_WhileMenuPaused()
        {
            AudioSource radioSource = host.GetComponent<AudioSource>();
            if (radioSource == null) radioSource = host.AddComponent<AudioSource>();
            SetField(radioManager, "radioSource", radioSource);
            SetField(radioManager, "startedClip", true);
            SetField(radioManager, "isPaused", false);
            radioManager.SetVolume(0.55f);

            // 1. Usuario abre el menú de pausa.
            InvokeMethod(pauseMenu, "Pause");
            Assert.IsTrue(GetField<bool>(radioManager, "menuPaused"));
            Assert.IsTrue(GetField<bool>(radioManager, "resumeTrackAfterPause"));

            // 2. Usuario sale de la app y vuelve estando todavía en pausa de menú.
            InvokeMethod(audioManager, "OnApplicationPause", true);
            Assert.IsTrue(GetField<bool>(radioManager, "appSuspended"));
            InvokeMethod(audioManager, "OnApplicationPause", false);

            Assert.IsFalse(GetField<bool>(radioManager, "appSuspended"));
            Assert.IsTrue(GetField<bool>(radioManager, "menuPaused"), "La pausa de menú debe seguir activa al volver.");
            Assert.IsTrue(GetField<bool>(radioManager, "resumeTrackAfterPause"), "La radio debe esperar a que se cierre la pausa del menú.");
            Assert.IsTrue(AudioListener.pause, "AudioListener debe seguir pausado mientras el menú de pausa siga abierto.");

            // 3. Al reanudar el menú, se libera la radio manteniendo su volumen.
            InvokeMethod(pauseMenu, "ReleasePause");
            Assert.IsFalse(GetField<bool>(radioManager, "menuPaused"));
            Assert.IsFalse(GetField<bool>(radioManager, "resumeTrackAfterPause"));
            Assert.AreEqual(0.55f, radioManager.Volume, 0.001f);
        }

        [Test]
        public void AppInterruption_BackgroundFirst_ThenMenuPause_KeepsRadioPausedOnForeground()
        {
            AudioSource radioSource = host.GetComponent<AudioSource>();
            if (radioSource == null) radioSource = host.AddComponent<AudioSource>();
            SetField(radioManager, "radioSource", radioSource);
            SetField(radioManager, "startedClip", true);

            // Orden alternativo en móvil: primero OnApplicationPause(true), luego auto-pausa del menú.
            InvokeMethod(audioManager, "OnApplicationPause", true);
            InvokeMethod(pauseMenu, "Pause");
            InvokeMethod(audioManager, "OnApplicationPause", false);

            Assert.IsTrue(GetField<bool>(radioManager, "menuPaused"));
            Assert.IsFalse(GetField<bool>(radioManager, "appSuspended"));
            Assert.IsTrue(GetField<bool>(radioManager, "resumeTrackAfterPause"));
            Assert.IsTrue(AudioListener.pause);

            InvokeMethod(pauseMenu, "ReleasePause");
            Assert.IsFalse(GetField<bool>(radioManager, "menuPaused"));
            Assert.IsFalse(GetField<bool>(radioManager, "resumeTrackAfterPause"));
            Assert.IsFalse(AudioListener.pause);
        }

        [Test]
        public void DuplicateAudioManager_OnSharedObject_DisarmsDuplicateSources()
        {
            // Simular transición 03_Prologue -> 02_Restaurant con un AudioManager duplicado
            // en un GameObject compartido (más de un MonoBehaviour).
            duplicateHost = new GameObject("DuplicateManagersHost");
            duplicateHost.AddComponent<MockSaveManager>();
            AudioManager duplicateAudio = duplicateHost.AddComponent<AudioManager>();
            AudioSource dupMusic = duplicateHost.AddComponent<AudioSource>();
            dupMusic.clip = testClip;
            dupMusic.playOnAwake = true;
            AudioSource dupSfx = duplicateHost.AddComponent<AudioSource>();
            dupSfx.clip = testClip;
            dupSfx.playOnAwake = true;
            duplicateAudio.musicSource = dupMusic;
            duplicateAudio.sfxSource = dupSfx;

            InvokeMethod(duplicateAudio, "Awake");

            Assert.AreSame(audioManager, AudioManager.ExistingInstance, "El singleton activo debe conservarse.");
            Assert.IsFalse(dupMusic.playOnAwake, "La fuente de música duplicada debe desarmarse.");
            Assert.IsNull(dupMusic.clip, "La fuente de música duplicada debe limpiar su clip.");
            Assert.IsFalse(dupMusic.isPlaying);
            Assert.IsFalse(dupSfx.playOnAwake, "La fuente SFX duplicada debe desarmarse.");
        }

        [Test]
        public void OnDestroy_CleansUpAudioSources_IncludingPitchedSfxSource()
        {
            audioManager.musicSource.clip = testClip;
            audioManager.PlaySFX(testClip, 0.5f, 1.15f);

            AudioSource pitched = GetField<AudioSource>(audioManager, "pitchedSfxSource");
            Assert.IsNotNull(pitched, "PlaySFX con pitch != 1 debe crear pitchedSfxSource.");

            InvokeMethod(audioManager, "OnDestroy");

            Assert.IsNull(audioManager.musicSource.clip, "OnDestroy debe limpiar el clip de musicSource.");
            Assert.IsNull(GetField<AudioSource>(audioManager, "pitchedSfxSource"), "OnDestroy debe limpiar pitchedSfxSource.");
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse(AudioListener.pause);
        }
    }
}
#endif
