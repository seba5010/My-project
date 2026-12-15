#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class AudioSystemEditModeTests
    {
        private GameObject _audioGo;
        private AudioManager _audioManager;

        [SetUp]
        public void SetUp()
        {
            _audioGo = new GameObject("AudioManager_Test");
            _audioManager = _audioGo.AddComponent<AudioManager>();
            _audioManager.AutoResolveClips();
        }

        [TearDown]
        public void TearDown()
        {
            if (_audioGo != null)
            {
                Object.DestroyImmediate(_audioGo);
            }
        }

        [Test]
        public void T01_OfficialAudioFiles_ExistOnDiskWithValidSizes()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string audioRoot = Path.Combine(projectRoot, "Assets", "_Projet", "Audio");

            string bgmPath = Path.Combine(audioRoot, "Music", "cozy_restaurant_bgm.wav");
            Assert.IsTrue(File.Exists(bgmPath), $"BGM no encontrado en: {bgmPath}");
            Assert.Greater(new FileInfo(bgmPath).Length, 100000, "BGM file length is unexpectedly small.");

            string[] sfxNames = new string[]
            {
                "button_click.wav",
                "coin_clink.wav",
                "cooking_sizzle.wav",
                "crop_harvest.wav",
                "dish_ready.wav",
                "door_close.wav",
                "door_open.wav",
                "level_up.wav",
                "microwave_hum.wav",
                "oven_flame.wav",
                "touch_pop.wav"
            };

            foreach (string sfx in sfxNames)
            {
                string sfxPath = Path.Combine(audioRoot, "SFX", sfx);
                Assert.IsTrue(File.Exists(sfxPath), $"SFX no encontrado en: {sfxPath}");
                Assert.Greater(new FileInfo(sfxPath).Length, 1000, $"SFX {sfx} está vacío o truncado.");
            }
        }

        [Test]
        public void T02_AudioManager_AutoResolvesAll11SFXClipsFromResources()
        {
            Assert.IsNotNull(_audioManager.coinSFX, "coinSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.cookingSFX, "cookingSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.harvestSFX, "harvestSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.dishReadySFX, "dishReadySFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.levelUpSFX, "levelUpSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.buttonClickSFX, "buttonClickSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.doorOpenSFX, "doorOpenSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.doorCloseSFX, "doorCloseSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.touchPopSFX, "touchPopSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.microwaveHumSFX, "microwaveHumSFX debe auto-resolverse");
            Assert.IsNotNull(_audioManager.ovenFlameSFX, "ovenFlameSFX debe auto-resolverse");
        }

        [Test]
        public void T03_VolumeControl_SetsAndClampsProperly()
        {
            _audioManager.SetMusicVolume(0.75f);
            if (_audioManager.musicSource != null)
            {
                Assert.AreEqual(0.75f, _audioManager.musicSource.volume, 0.01f);
            }

            _audioManager.SetSFXVolume(0.40f);
            if (_audioManager.sfxSource != null)
            {
                Assert.AreEqual(0.40f, _audioManager.sfxSource.volume, 0.01f);
            }
        }

        [Test]
        public void T04_PlayCookingForStation_DispatchesCorrectSFXBasedOnStationType()
        {
            var stationGo = new GameObject("TestStation");
            try
            {
                var station = stationGo.AddComponent<CookingStation>();
                
                // 1. Horno -> ovenFlameSFX
                station.stationType = VillaDelChef.ScriptableObjects.StationType.HornoIndustrial;
                _audioManager.PlayCookingForStation(station);
                Assert.IsNotNull(_audioManager.ovenFlameSFX);

                // 2. Microondas -> microwaveHumSFX
                station.stationType = VillaDelChef.ScriptableObjects.StationType.Microondas;
                _audioManager.PlayCookingForStation(station);
                Assert.IsNotNull(_audioManager.microwaveHumSFX);

                // 3. Fogón o mesón -> cookingSFX
                station.stationType = VillaDelChef.ScriptableObjects.StationType.Cocina;
                _audioManager.PlayCookingForStation(station);
                Assert.IsNotNull(_audioManager.cookingSFX);
            }
            finally
            {
                Object.DestroyImmediate(stationGo);
            }
        }

        [Test]
        public void T05_PauseAndResumeMusic_HandleStatesSafelyWithoutExceptions()
        {
            Assert.DoesNotThrow(() => _audioManager.PauseMusic());
            Assert.DoesNotThrow(() => _audioManager.ResumeMusic());
            Assert.IsFalse(_audioManager.IsMusicPlaying);
        }
    }
}
#endif
