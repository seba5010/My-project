#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.Utilities;

namespace VillaDelChef.EditorTests
{
    public class AudioRevisionEditModeTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly FieldInfo Background = typeof(AudioManager).GetField("backgroundSuspended", Static);
        private static bool MusicBlocked => (bool)typeof(AudioManager).GetProperty("MusicBlocked", Static).GetValue(null);

        private EditModeStaticScope scope;
        private GameObject host;
        private AudioManager manager;
        private CustomRadioManager radio;
        private PauseMenuUI menu;
        private AudioClip silence;
        private bool oldBackground, oldMenu, oldListener;
        private float oldScale;
        private Random.State oldRandom;

        private static void Invoke(object target, string method) =>
            target.GetType().GetMethod(method, Private).Invoke(target, null);

        private void SetRadio(string field, bool value) =>
            typeof(CustomRadioManager).GetField(field, Private).SetValue(radio, value);

        private bool RadioFlag(string field) =>
            (bool)typeof(CustomRadioManager).GetField(field, Private).GetValue(radio);

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(AudioManager), typeof(CustomRadioManager), typeof(SaveManager));
            oldBackground = (bool)Background.GetValue(null);
            oldMenu = AudioManager.MenuPaused;
            oldListener = AudioListener.pause;
            oldScale = Time.timeScale;
            oldRandom = Random.state;
            Background.SetValue(null, false);
            AudioManager.MenuPaused = false;

            // EditMode sin Awake, escaneo de música personal ni carga de partidas.
            host = new GameObject("AudioRevisionTest");
            manager = host.AddComponent<AudioManager>();
            manager.musicSource = host.AddComponent<AudioSource>();
            manager.sfxSource = host.AddComponent<AudioSource>();
            radio = host.AddComponent<CustomRadioManager>();
            menu = host.AddComponent<PauseMenuUI>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, manager);
            EditModeStaticScope.InstanceField(typeof(CustomRadioManager)).SetValue(null, radio);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) Object.DestroyImmediate(host);
            if (silence != null) Object.DestroyImmediate(silence);
            Background.SetValue(null, oldBackground);
            AudioManager.MenuPaused = oldMenu;
            AudioListener.pause = oldListener;
            Time.timeScale = oldScale;
            Random.state = oldRandom;
            scope.Dispose();
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReleasePause_StartedRadioKeepsMusicBlocked_EvenWhenSourceIsSilent(bool manualPause)
        {
            SetRadio("startedClip", true);
            SetRadio("isPaused", manualPause);
            Invoke(menu, "Pause");
            Assert.AreEqual(!manualPause, RadioFlag("resumeTrackAfterPause"));
            Invoke(menu, "ReleasePause");
            Assert.IsFalse(RadioFlag("resumeTrackAfterPause"));
            Assert.IsFalse(RadioFlag("menuPaused"));
            Assert.AreEqual(manualPause, RadioFlag("isPaused"));
            Assert.IsTrue(MusicBlocked);
            radio.StopRadio();
            Assert.IsFalse(MusicBlocked);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OverlappingPauses_OnlyLastReleaseUnlocksAudio(bool foregroundFirst)
        {
            SetRadio("startedClip", true);
            Invoke(menu, "Pause");
            manager.SuspendAudioForBackground();
            if (foregroundFirst) manager.ResumeAudioFromBackground();
            else Invoke(menu, "ReleasePause");

            Assert.IsTrue(AudioListener.pause);
            Assert.IsTrue(RadioFlag("resumeTrackAfterPause"));
            Assert.IsTrue(MusicBlocked);
            Assert.AreEqual(foregroundFirst, RadioFlag("menuPaused"));
            Assert.AreEqual(!foregroundFirst, RadioFlag("appSuspended"));

            if (foregroundFirst) Invoke(menu, "ReleasePause");
            else manager.ResumeAudioFromBackground();
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(RadioFlag("resumeTrackAfterPause"));
            Assert.IsTrue(MusicBlocked);
            radio.StopRadio();
            Assert.IsFalse(MusicBlocked);
            Assert.IsFalse(RadioFlag("menuPaused") || RadioFlag("appSuspended"));
        }

        [Test]
        public void PendingDownload_BlocksMusicUntilCancelled()
        {
            SetRadio("isLoading", true);
            Invoke(menu, "Pause");
            Invoke(menu, "ReleasePause");
            Assert.IsTrue(MusicBlocked);
            radio.StopRadio();
            Assert.IsFalse(MusicBlocked);
        }

        [Test]
        public void Destroy_OnlyOwnerClearsGlobalPause()
        {
            AudioManager.MenuPaused = true;
            manager.SuspendAudioForBackground();
            Invoke(host.AddComponent<AudioManager>(), "OnDestroy");
            Assert.IsTrue(AudioListener.pause);
            Assert.IsTrue(AudioManager.MenuPaused);
            Assert.IsTrue((bool)Background.GetValue(null));
            Invoke(manager, "OnDestroy");
            Assert.IsFalse(AudioListener.pause);
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse((bool)Background.GetValue(null));
            Assert.IsFalse(RadioFlag("appSuspended"));
        }

        // Solo se inspeccionan componentes y propiedades. No se espera a que
        // avance el reloj de audio ni se consulta isPlaying para validar un sonido.
        [TestCase("pop")]
        [TestCase("open")]
        [TestCase("close")]
        public void PitchedEffects_KeepMainPitchAndFollowVolumeAndMute(string effect)
        {
            Random.InitState(123);
            silence = AudioClip.Create("silence", 64, 1, 44100, false);
            manager.touchPopSFX = manager.doorOpenSFX = manager.doorCloseSFX = silence;
            manager.sfxSource.pitch = 0.75f;
            manager.sfxSource.mute = true;
            manager.SetSFXVolume(0.3f);
            if (effect == "pop") WorldObjectJuice.PlayPopSound(Vector3.zero);
            else if (effect == "open") host.AddComponent<DoorController>().OpenDoor();
            else host.AddComponent<DoorController>().CloseDoor();

            var aux = (AudioSource)typeof(AudioManager).GetField("pitchedSfxSource", Private).GetValue(manager);
            Assert.IsNotNull(aux);
            Assert.AreNotSame(manager.sfxSource, aux);
            Assert.AreEqual(0.75f, manager.sfxSource.pitch, 0.001f);
            Assert.IsFalse(aux.ignoreListenerPause);
            Assert.IsTrue(aux.mute);
            Assert.AreEqual(0.3f, aux.volume, 0.001f);
            manager.sfxSource.mute = false;
            Invoke(manager, "LateUpdate");
            Assert.IsFalse(aux.mute);
            manager.SetSFXVolume(0f);
            Assert.AreEqual(0f, aux.volume);
            manager.SetSFXVolume(0.6f);
            Assert.AreEqual(0.6f, aux.volume, 0.001f);
        }
    }
}
#endif
