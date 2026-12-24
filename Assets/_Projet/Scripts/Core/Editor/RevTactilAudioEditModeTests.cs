#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("REV_TACTIL_AUDIO")]
    public class RevTactilAudioEditModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        const BindingFlags Static = BindingFlags.Static | BindingFlags.NonPublic;
        EditModeStaticScope scope;
        GameObject host;
        AudioManager live;
        bool listenerPause, menuPause, suspended;
        static readonly FieldInfo Background = typeof(AudioManager).GetField("backgroundSuspended", Static);

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(SaveManager), typeof(AudioManager), typeof(PauseMenuUI));
            listenerPause = AudioListener.pause;
            menuPause = AudioManager.MenuPaused;
            suspended = (bool)Background.GetValue(null);
            Background.SetValue(null, false);
            AudioManager.MenuPaused = false;
            host = new GameObject("RevTactilAudio", typeof(RectTransform));
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
            live = host.AddComponent<AudioManager>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, live);
        }

        [TearDown]
        public void TearDown()
        {
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, null);
            Object.DestroyImmediate(host);
            scope.Dispose();
            Background.SetValue(null, suspended);
            AudioManager.MenuPaused = menuPause;
            AudioListener.pause = listenerPause;
        }

        [TestCase("OnApplicationFocus", false)]
        [TestCase("OnApplicationPause", true)]
        public void InterruptionConsumesResidualMouseRelease(string callback, bool interrupted)
        {
            var input = host.AddComponent<TouchInputManager>();
            var method = typeof(TouchInputManager).GetMethod(callback, Private);
            var consumed = typeof(TouchInputManager).GetField("mousePressConsumed", Private);
            method.Invoke(input, new object[] { !interrupted });
            Assert.IsFalse((bool)consumed.GetValue(input));
            method.Invoke(input, new object[] { interrupted });
            method.Invoke(input, new object[] { !interrupted });
            Assert.IsTrue((bool)consumed.GetValue(input));
        }

        [Test]
        public void PhoneTabAloneAllowsWorldAndCamera()
        {
            var active = typeof(PhoneUIController).GetField("active", Static);
            var previous = active.GetValue(null);
            try
            {
                var phone = host.AddComponent<PhoneUIController>();
                active.SetValue(null, phone);
                typeof(PhoneUIController).GetField("phoneTab", Private).SetValue(phone, host.transform);
                var camera = host.AddComponent<CameraController2D>();
                foreach (bool opened in new[] { true, false })
                {
                    typeof(PhoneUIController).GetField("opened", Private).SetValue(phone, opened);
                    Assert.AreEqual(opened, UIInputFocusGuard.BlocksWorldMovementAndCamera);
                    Assert.AreEqual(opened, typeof(TouchInputManager).GetMethod("IsWorldGestureBlocked", Static).Invoke(null, null));
                    Assert.AreEqual(opened, typeof(CameraController2D).GetProperty("IsCameraInputBlocked", Private).GetValue(camera));
                }
            }
            finally { active.SetValue(null, previous); }
        }

        [TestCase("StopOwnedDuplicateSources")]
        [TestCase("CleanupAudioSourcesOnDestroy")]
        public void DuplicatePreservesActiveSourcesAcrossRoles(string method)
        {
            var duplicate = host.AddComponent<AudioManager>();
            var pitched = typeof(AudioManager).GetField("pitchedSfxSource", Private);
            live.musicSource = host.AddComponent<AudioSource>();
            live.sfxSource = host.AddComponent<AudioSource>();
            var pitch = host.AddComponent<AudioSource>();
            pitched.SetValue(live, pitch);
            duplicate.musicSource = live.sfxSource;
            duplicate.sfxSource = pitch;
            pitched.SetValue(duplicate, live.musicSource);
            var clip = AudioClip.Create("RevSilent", 128, 1, 44100, false);
            try
            {
                foreach (var source in new[] { live.musicSource, live.sfxSource, pitch })
                {
                    source.playOnAwake = true;
                    source.clip = clip;
                }
                typeof(AudioManager).GetMethod(method, Private).Invoke(duplicate, null);
                foreach (var source in new[] { live.musicSource, live.sfxSource, pitch })
                {
                    Assert.IsTrue(source != null);
                    Assert.IsTrue(source.playOnAwake);
                    Assert.AreSame(clip, source.clip);
                }
            }
            finally { Object.DestroyImmediate(clip); }
        }

        [Test]
        public void ServiceLookupResumesAfterBothPauseReasonsClear()
        {
            AudioManager.MenuPaused = true;
            live.PlayServiceSfx(ServiceSfx.DishBurnt);
            Background.SetValue(null, true);
            AudioManager.MenuPaused = false;
            live.PlayServiceSfx(ServiceSfx.DishBurnt);
            Assert.AreEqual(0, live.ServiceSfxResourceLoadCount);
            Background.SetValue(null, false);
            AudioManager.MenuPaused = false;
            live.PlayServiceSfx(ServiceSfx.DishBurnt);
            Assert.AreEqual(1, live.ServiceSfxResourceLoadCount);
        }
    }
}
#endif
