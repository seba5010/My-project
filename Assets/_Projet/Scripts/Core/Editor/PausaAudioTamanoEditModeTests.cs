#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class PausaAudioTamanoEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGo;
        private GameObject audioGo;
        private GameObject radioGo;
        private GameObject pauseGo;
        private GameObject eventSystemGo;
        private bool hadTextScale;
        private float prevTextScale;

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;
            hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);
            UIFontHelper.SetLargeTextEnabled(false);

            saveGo = new GameObject("MockSaveManager");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData { hasStartedGame = true, musicVolume = 0.8f, sfxVolume = 0.8f };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            DestroyIfAlive(pauseGo);
            DestroyIfAlive(radioGo);
            DestroyIfAlive(audioGo);
            DestroyIfAlive(saveGo);
            DestroyIfAlive(eventSystemGo);
            CleanupSingletons();
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;
            Time.timeScale = 1f;
            if (hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, prevTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            PlayerPrefs.Save();
            UIFontHelper.RefreshTrackedTexts();
        }

        [Test]
        public void PauseMenu_TieneSliderEfectos_YLoSincroniza()
        {
            var audio = CreateAudioManagerWithoutAwake();
            var radio = CreateRadioManagerWithoutAwake();
            audio.SetMusicVolume(0.3f);
            audio.SetSFXVolume(0.6f);
            radio.SetVolume(0.4f);

            var pause = CreatePauseMenu();
            InvokePrivateMethod(pause, "Pause");

            Slider sfxSlider = GetInstanceField<Slider>(pause, "sfxVolumeSlider");
            Text sfxLabel = GetInstanceField<Text>(pause, "sfxVolumeLabel");
            Assert.IsNotNull(sfxSlider, "La pausa debe tener slider de Efectos.");
            Assert.IsNotNull(sfxLabel, "La pausa debe mostrar el valor de Efectos.");
            Assert.AreEqual(0.6f, sfxSlider.value, 0.01f);
            StringAssert.Contains("Efectos", sfxLabel.text);

            sfxSlider.value = 0.25f;
            Assert.AreEqual(0.25f, audio.sfxSource.volume, 0.01f);
            Assert.AreEqual(0.25f, SaveManager.Instance.CurrentSave.sfxVolume, 0.01f);
        }

        [Test]
        public void PauseMenu_PerillasTienenTamanoNormal()
        {
            CreateAudioManagerWithoutAwake();
            CreateRadioManagerWithoutAwake();
            var pause = CreatePauseMenu();

            Slider music = GetInstanceField<Slider>(pause, "musicVolumeSlider");
            Slider radio = GetInstanceField<Slider>(pause, "radioVolumeSlider");
            Slider sfx = GetInstanceField<Slider>(pause, "sfxVolumeSlider");
            AssertHandleSize(music, "Música");
            AssertHandleSize(radio, "Radio");
            AssertHandleSize(sfx, "Efectos");
        }

        [Test]
        public void TamanoTexto_AdmiteNormalGrandeMuyGrande_YSeGuarda()
        {
            UIFontHelper.SetLargeTextEnabled(false);
            Assert.IsFalse(UIFontHelper.IsLargeTextEnabled());
            Assert.IsFalse(UIFontHelper.IsVeryLargeTextEnabled());
            Assert.AreEqual(UIFontHelper.NormalTextScale, UIFontHelper.GetTextScale(), 0.001f);

            UIFontHelper.SetLargeTextEnabled(true);
            Assert.IsTrue(UIFontHelper.IsLargeTextEnabled());
            Assert.IsFalse(UIFontHelper.IsVeryLargeTextEnabled());
            Assert.AreEqual(UIFontHelper.LargeTextScale, UIFontHelper.GetTextScale(), 0.001f);

            UIFontHelper.SetVeryLargeTextEnabled(true);
            Assert.IsTrue(UIFontHelper.IsLargeTextEnabled());
            Assert.IsTrue(UIFontHelper.IsVeryLargeTextEnabled());
            Assert.AreEqual(UIFontHelper.VeryLargeTextScale, UIFontHelper.GetTextScale(), 0.001f);
            Assert.AreEqual(UIFontHelper.VeryLargeTextScale, PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, 0f), 0.001f);
        }

        [Test]
        public void BenjaBacaba_MuestraNombreBenjaCaba_IdNoCambia()
        {
            Assert.AreEqual("benja_bacaba", V8IdentityResolver.NormalizeId("benja_bacaba"));
            Assert.AreEqual("benja_bacaba", V8IdentityResolver.NormalizeId("Benja Inacap T"));
            Assert.AreEqual("Benja Caba", V8IdentityResolver.GetDisplayName("benja_bacaba"));
        }

        [Test]
        public void VolumenCero_MuteaMusicaYEfectosDeInmediato()
        {
            var audio = CreateAudioManagerWithoutAwake();
            audio.SetMusicVolume(0.7f);
            audio.SetSFXVolume(0.5f);
            Assert.IsFalse(audio.musicSource.mute);
            Assert.IsFalse(audio.sfxSource.mute);

            audio.SetMusicVolume(0f);
            audio.SetSFXVolume(0f);
            Assert.AreEqual(0f, audio.musicSource.volume, 0.001f);
            Assert.AreEqual(0f, audio.sfxSource.volume, 0.001f);
            Assert.IsTrue(audio.musicSource.mute, "Musica en 0% debe quedar muda al instante.");
            Assert.IsTrue(audio.sfxSource.mute, "Efectos en 0% deben quedar mudos al instante.");

            audio.SetMusicVolume(0.2f);
            audio.SetSFXVolume(0.3f);
            Assert.IsFalse(audio.musicSource.mute);
            Assert.IsFalse(audio.sfxSource.mute);
        }

        private static void AssertHandleSize(Slider slider, string name)
        {
            Assert.IsNotNull(slider, $"Falta slider {name}.");
            Assert.IsNotNull(slider.handleRect, $"Falta perilla de {name}.");
            Vector2 size = slider.handleRect.sizeDelta;
            Assert.LessOrEqual(size.x, 30f, $"La perilla de {name} no debe ser ancha.");
            Assert.LessOrEqual(size.y, 30f, $"La perilla de {name} no debe ser alta.");
            Assert.GreaterOrEqual(size.x, 18f, $"La perilla de {name} es muy chica.");
            Assert.GreaterOrEqual(size.y, 18f, $"La perilla de {name} es muy chica.");
            Assert.LessOrEqual(Mathf.Abs(size.x - size.y), 2f, $"La perilla de {name} debe verse cuadrada, no como barra.");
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

        private static void CleanupSingletons()
        {
            DestroyExisting<PauseMenuUI>();
            DestroyExisting<PhoneUIController>();
            DestroyExisting<CustomRadioManager>();
            DestroyExisting<AudioManager>();
            DestroyExisting<SaveManager>();
            DestroyExisting<EventSystem>();
            SetStaticField(typeof(PauseMenuUI), "instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticProperty(typeof(CustomRadioManager), "Instance", null);
            SetStaticField(typeof(AudioManager), "_instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
        }

        private static void DestroyExisting<T>() where T : Component
        {
            var found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
                if (found[i] != null && found[i].gameObject != null)
                    UnityEngine.Object.DestroyImmediate(found[i].gameObject);
        }

        private static void DestroyIfAlive(GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(null, value); return; }
            }
            Assert.Fail($"Static field '{fieldName}' not found on {type.Name}");
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                var prop = t.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (prop != null) { prop.SetValue(null, value); return; }
            }
            Assert.Fail($"Static property '{propName}' not found on {type.Name}");
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) { field.SetValue(target, value); return; }
            }
            Assert.Fail($"Instance field '{fieldName}' not found on {target.GetType().Name}");
        }

        private static T GetInstanceField<T>(object target, string fieldName)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var field = t.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (field != null) return (T)field.GetValue(target);
            }
            Assert.Fail($"Instance field '{fieldName}' not found on {target.GetType().Name}");
            return default;
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            for (Type t = target.GetType(); t != null; t = t.BaseType)
            {
                var method = t.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
                if (method != null) return method.Invoke(target, args);
            }
            Assert.Fail($"Method '{methodName}' not found on {target.GetType().Name}");
            return null;
        }
    }
}
#endif
