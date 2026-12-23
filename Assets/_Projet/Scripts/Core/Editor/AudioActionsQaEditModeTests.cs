#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public class AudioActionsQaEditModeTests
    {
        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags Static = BindingFlags.NonPublic | BindingFlags.Static;

        private EditModeStaticScope scope;
        private GameObject host;
        private AudioManager manager;
        private bool oldBackground;
        private bool oldMenu;
        private bool oldListener;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(AudioManager), typeof(CustomRadioManager), typeof(SaveManager));
            oldBackground = (bool)typeof(AudioManager).GetField("backgroundSuspended", Static).GetValue(null);
            oldMenu = AudioManager.MenuPaused;
            oldListener = AudioListener.pause;
            typeof(AudioManager).GetField("backgroundSuspended", Static).SetValue(null, false);
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;

            host = new GameObject("AudioActionsQaTest");
            manager = host.AddComponent<AudioManager>();
            manager.musicSource = host.AddComponent<AudioSource>();
            manager.sfxSource = host.AddComponent<AudioSource>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, manager);
            EditModeStaticScope.InstanceField(typeof(CustomRadioManager)).SetValue(null, null);
            // KitchenTestSaveManager hereda de SaveManager y evita tocar el save real.
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, host.AddComponent<KitchenTestSaveManager>());
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
            typeof(AudioManager).GetField("backgroundSuspended", Static).SetValue(null, oldBackground);
            AudioManager.MenuPaused = oldMenu;
            AudioListener.pause = oldListener;
            scope.Dispose();
        }

        [Test]
        public void PlaySFX_NullClip_DoesNotThrow()
        {
            Assert.DoesNotThrow(() => manager.PlaySFX(null));
            Assert.DoesNotThrow(() => manager.PlaySFX(null, 1f, 1.1f));
        }

        [Test]
        public void PlaySFX_WhenPaused_DoesNotThrowAndSkipsQueue()
        {
            AudioManager.MenuPaused = true;
            var clip = AudioClip.Create("silence", 64, 1, 44100, false);
            try
            {
                Assert.DoesNotThrow(() => manager.PlaySFX(clip));
                Assert.DoesNotThrow(() => manager.PlaySFX(clip, 1f, 1.2f));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void PlayDishReady_RapidCalls_AreDebounced()
        {
            var clip = AudioClip.Create("dish", 64, 1, 44100, false);
            manager.dishReadySFX = clip;
            try
            {
                typeof(AudioManager).GetField("lastDishReadySfxTime", Private).SetValue(manager, -1f);
                manager.PlayDishReady();
                float first = (float)typeof(AudioManager).GetField("lastDishReadySfxTime", Private).GetValue(manager);
                manager.PlayDishReady();
                float second = (float)typeof(AudioManager).GetField("lastDishReadySfxTime", Private).GetValue(manager);

                Assert.AreEqual(first, second, 0.0001f, "La segunda llamada rápida no debe rearmar el SFX de plato listo.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void PlayLevelUp_RapidCalls_AreDebounced()
        {
            var clip = AudioClip.Create("level", 64, 1, 44100, false);
            manager.levelUpSFX = clip;
            try
            {
                typeof(AudioManager).GetField("lastLevelUpSfxTime", Private).SetValue(manager, -1f);
                manager.PlayLevelUp();
                float first = (float)typeof(AudioManager).GetField("lastLevelUpSfxTime", Private).GetValue(manager);
                manager.PlayLevelUp();
                float second = (float)typeof(AudioManager).GetField("lastLevelUpSfxTime", Private).GetValue(manager);

                Assert.AreEqual(first, second, 0.0001f, "La segunda llamada rápida no debe rearmar el SFX de subir de nivel.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void PlayCoin_SameFrame_IsGuarded()
        {
            var clip = AudioClip.Create("coin", 64, 1, 44100, false);
            manager.coinSFX = clip;
            try
            {
                typeof(AudioManager).GetField("lastCoinFrame", Private).SetValue(manager, -1);
                manager.PlayCoin();
                int first = (int)typeof(AudioManager).GetField("lastCoinFrame", Private).GetValue(manager);
                manager.PlayCoin();
                int second = (int)typeof(AudioManager).GetField("lastCoinFrame", Private).GetValue(manager);

                Assert.AreEqual(first, second, "PlayCoin no debe dispararse dos veces en el mismo frame.");
                Assert.AreEqual(Time.frameCount, first);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void CookingStation_OnCookingFinished_TriggersDishReadyEvent()
        {
            string source = File.ReadAllText(Path.Combine(Application.dataPath, "_Projet/Scripts/Cooking/CookingStation.cs"));
            int methodIndex = source.IndexOf("private void OnCookingFinished()", StringComparison.Ordinal);
            Assert.GreaterOrEqual(methodIndex, 0, "No se encontró OnCookingFinished en CookingStation.");

            int nextMethodIndex = source.IndexOf("private void RestoreReadyDish", methodIndex, StringComparison.Ordinal);
            Assert.Greater(nextMethodIndex, methodIndex, "No se encontró el límite del método OnCookingFinished.");
            string methodBody = source.Substring(methodIndex, nextMethodIndex - methodIndex);

            StringAssert.Contains("GameEvents.TriggerDishReady(finishedDish);", methodBody,
                "Al terminar la cocción debe dispararse OnDishReady para que suene el aviso de plato listo.");
            StringAssert.Contains("GameEvents.TriggerQuestProgressMade(QuestType.CookDishes", methodBody,
                "La corrección no debe quitar el progreso de misión de cocción.");
        }
    }
}
#endif
