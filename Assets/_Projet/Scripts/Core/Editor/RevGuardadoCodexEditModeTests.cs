#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de revisión cruzada (REV_GUARDADO_CODEX) sobre ciclo de vida
    /// de guardado, audio en pausa, enrutamiento de Escape/Atrás y maestría de recetas.
    /// Ninguna prueba escribe en el save real del jugador.
    /// </summary>
    [Category("L4_12_REV_GUARDADO_CODEX")]
    public sealed class RevGuardadoCodexEditModeTests
    {
        private sealed class FailingFirstSaveManager : SaveManager
        {
            public int SaveAttempts { get; private set; }
            public bool FailNextSave { get; set; }

            public override bool SaveGame()
            {
                SaveAttempts++;
                if (FailNextSave)
                {
                    FailNextSave = false;
                    return false;
                }
                return base.SaveGame();
            }
        }

        private string tempDir;
        private string tempSavePath;
        private string previousSavePathOverride;
        private bool previousForceIgnoreBatchMode;
        private float previousTimeScale;
        private bool previousAudioListenerPause;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "VDC_RevGuardadoCodex_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempSavePath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);

            FieldInfo overrideField = typeof(SaveManager).GetField("saveFilePathOverride", BindingFlags.Static | BindingFlags.NonPublic);
            previousSavePathOverride = overrideField != null ? (string)overrideField.GetValue(null) : null;
            previousForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;

            SaveManager.SetSaveFilePathForTests(tempSavePath);
            SaveManager.ForceIgnoreBatchModeForTests = true;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            previousTimeScale = Time.timeScale;
            previousAudioListenerPause = AudioListener.pause;
            EscapeRouter.ResetForTests();
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.SetSaveFilePathForTests(previousSavePathOverride);
            SaveManager.ForceIgnoreBatchModeForTests = previousForceIgnoreBatchMode;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            AudioManager.MenuPaused = false;
            AudioListener.pause = previousAudioListenerPause;
            Time.timeScale = previousTimeScale;
            EscapeRouter.ResetForTests();

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); }
                catch { /* Limpieza best-effort en temp */ }
            }
        }

        [Test]
        public void SaveManager_PauseTwiceWithChangesBetween_PersistsBoth()
        {
            var go = new GameObject("SaveManager_PauseTwice");
            go.SetActive(false);
            try
            {
                var saveMgr = go.AddComponent<SaveManager>();
                saveMgr.LoadOrCreateData();
                saveMgr.CurrentSave.hasStartedGame = true;
                saveMgr.CurrentSave.coins = 100;

                Invoke(saveMgr, "OnApplicationPause", true);
                Assert.AreEqual(100, JsonUtility.FromJson<SaveData>(File.ReadAllText(tempSavePath)).coins);

                Invoke(saveMgr, "OnApplicationPause", false);
                saveMgr.CurrentSave.coins = 250;
                saveMgr.MarkDirty();

                Invoke(saveMgr, "OnApplicationPause", true);
                Assert.AreEqual(250, JsonUtility.FromJson<SaveData>(File.ReadAllText(tempSavePath)).coins);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FocusPauseQuit_OnlyRewritesAfterDirectChange()
        {
            var go = new GameObject("SaveManager_FocusPauseQuit");
            go.SetActive(false);
            try
            {
                var manager = go.AddComponent<FailingFirstSaveManager>();
                manager.CurrentSave = new SaveData { hasStartedGame = true, coins = 700 };
                Invoke(manager, "OnApplicationFocus", false);
                Invoke(manager, "OnApplicationPause", true);
                Assert.AreEqual(1, manager.SaveAttempts);
                manager.CurrentSave.coins = 701;
                Invoke(manager, "FinishSession", false);
                Assert.AreEqual(2, manager.SaveAttempts);
                Assert.AreEqual(701, JsonUtility.FromJson<SaveData>(File.ReadAllText(tempSavePath)).coins);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SaveManager_FailedBackgroundSave_AllowsRetryOnQuit()
        {
            var go = new GameObject("SaveManager_FailThenQuit");
            go.SetActive(false);
            try
            {
                var saveMgr = go.AddComponent<FailingFirstSaveManager>();
                saveMgr.CurrentSave = new SaveData { hasStartedGame = true, coins = 777 };
                saveMgr.FailNextSave = true;

                Invoke(saveMgr, "OnApplicationPause", true);
                Assert.AreEqual(1, saveMgr.SaveAttempts);
                Assert.IsFalse(File.Exists(tempSavePath), "El primer guardado fallido no debió escribir el archivo.");

                Invoke(saveMgr, "FinishSession", false);
                Assert.AreEqual(2, saveMgr.SaveAttempts);
                Assert.IsTrue(File.Exists(tempSavePath), "El cierre debe reintentar tras un guardado fallido.");
                Assert.AreEqual(777, JsonUtility.FromJson<SaveData>(File.ReadAllText(tempSavePath)).coins);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SaveManager_SaveBeforeQuit_PreventsDuplicateWriteOnFinishSession()
        {
            var go = new GameObject("SaveManager_SaveBeforeQuit");
            go.SetActive(false);
            try
            {
                var saveMgr = go.AddComponent<FailingFirstSaveManager>();
                saveMgr.CurrentSave = new SaveData { hasStartedGame = true, coins = 900 };

                Invoke(saveMgr, "SaveBeforeQuit");
                Assert.AreEqual(1, saveMgr.SaveAttempts);

                Invoke(saveMgr, "FinishSession", false);
                Assert.AreEqual(1, saveMgr.SaveAttempts, "FinishSession no debe duplicar el guardado tras SaveBeforeQuit.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AudioManager_PauseAndResume_RestoresListenerUnlessMenuPaused()
        {
            var go = new GameObject("AudioManager_PauseResume");
            go.SetActive(false);
            try
            {
                var audio = go.AddComponent<AudioManager>();
                SetStaticField(typeof(AudioManager), "_instance", audio);
                AudioManager.MenuPaused = false;

                Invoke(audio, "OnApplicationPause", true);
                Assert.IsTrue(GetStaticProperty<bool>(typeof(AudioManager), "BackgroundSuspended"));
                Assert.IsTrue(AudioListener.pause);

                AudioManager.MenuPaused = true;
                Invoke(audio, "OnApplicationPause", false);
                Assert.IsFalse(GetStaticProperty<bool>(typeof(AudioManager), "BackgroundSuspended"));
                Assert.IsTrue(AudioListener.pause, "Con el menú de pausa abierto no debe reactivarse el audio al volver.");

                AudioManager.MenuPaused = false;
                Assert.IsFalse(AudioListener.pause, "Al cerrar el menú de pausa debe volver el audio.");
            }
            finally
            {
                SetStaticField(typeof(AudioManager), "_instance", null);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void EscapeRouter_StoryPanelBlocksPauseUntilClosed_ThenBackOpensAndClosesPause()
        {
            var pauseGo = new GameObject("PauseMenu_BackTest");
            pauseGo.SetActive(false);
            var storyGo = new GameObject("StoryCampaign_BackTest");
            storyGo.SetActive(false);

            try
            {
                var pause = pauseGo.AddComponent<PauseMenuUI>();
                SetStaticField(typeof(PauseMenuUI), "instance", pause);

                var story = storyGo.AddComponent<StoryCampaignUI>();
                SetStaticProperty(typeof(StoryCampaignUI), "Instance", story);
                SetInstanceField(story, "_isOpen", true);

                Assert.IsTrue(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause));
                Assert.IsFalse(pause.ProcessEscapeAndBack(escapePressedOverride: true, startPressedOverride: false, backPressedOverride: false));
                Assert.IsFalse(PauseMenuUI.IsPaused);
                Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Panel, escapePressedOverride: true));

                SetInstanceField(story, "_isOpen", false);
                EscapeRouter.ResetForTests();

                Assert.IsFalse(EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Pause));
                Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true, startPressedOverride: false, backPressedOverride: false));
                Assert.IsTrue(PauseMenuUI.IsPaused);

                EscapeRouter.ResetForTests();
                Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true, startPressedOverride: false, backPressedOverride: false));
                Assert.IsFalse(PauseMenuUI.IsPaused);
            }
            finally
            {
                SetStaticField(typeof(PauseMenuUI), "instance", null);
                SetStaticProperty(typeof(StoryCampaignUI), "Instance", null);
                UnityEngine.Object.DestroyImmediate(storyGo);
                UnityEngine.Object.DestroyImmediate(pauseGo);
            }
        }

        [Test]
        public void RecipeMastery_RecordProductionBatch_DoesNotDoubleCount()
        {
            var go = new GameObject("Mastery_NoDoubleCount");
            go.SetActive(false);
            try
            {
                var saveMgr = go.AddComponent<SaveManager>();
                SetStaticField(typeof(SaveManager), "_instance", saveMgr);
                saveMgr.CurrentSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION };

                var recipeMgr = go.AddComponent<RecipeManager>();
                SetStaticField(typeof(RecipeManager), "_instance", recipeMgr);

                var masteryMgr = go.AddComponent<RecipeMasteryManager>();
                SetStaticField(typeof(RecipeMasteryManager), "_instance", masteryMgr);

                recipeMgr.RecordProductionBatch("rec_completo");
                recipeMgr.RecordProductionBatch("rec_completo");
                masteryMgr.PopulateSaveData(saveMgr.CurrentSave);

                var entry = saveMgr.CurrentSave.recipeMastery.Find(e => e.recipeID == "rec_completo");
                Assert.IsNotNull(entry);
                Assert.AreEqual(2, entry.completedBatches);
                Assert.AreEqual(2, entry.preparationCount);
                Assert.AreEqual(0, entry.successfulServings);
                Assert.AreEqual(0, masteryMgr.GetServings("rec_completo"));
            }
            finally
            {
                SetStaticField(typeof(RecipeMasteryManager), "_instance", null);
                SetStaticField(typeof(RecipeManager), "_instance", null);
                SetStaticField(typeof(SaveManager), "_instance", null);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = null;
            for (var type = target.GetType(); type != null && method == null; type = type.BaseType)
                method = type.GetMethod(methodName, BindingFlags.DeclaredOnly | BindingFlags.Instance |
                    BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo estático {fieldName} en {type.Name}.");
            field.SetValue(null, value);
        }

        private static T GetStaticProperty<T>(Type type, string propName)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(prop, $"No se encontró la propiedad estática {propName} en {type.Name}.");
            return (T)prop.GetValue(null);
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(prop, $"No se encontró la propiedad estática {propName} en {type.Name}.");
            prop.SetValue(null, value);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }
    }
}
#endif
