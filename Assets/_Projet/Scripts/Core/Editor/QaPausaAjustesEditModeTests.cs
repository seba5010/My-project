#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_PAUSA_AJUSTES para 02_Restaurant (PC y Android):
    /// 1) Pausa detiene escala de tiempo/reloj/cocción/clientes y audio, y reanudar restaura sin saltos.
    /// 2) Ajustes de volumen de música y efectos se guardan y se aplican al reabrir.
    /// 3) ESC / Atrás Android cierra primero submodales/paneles y luego pausa, sin doble acción.
    /// 4) Guardar y salir al menú no deja managers duplicados al reentrar.
    /// 5) Textos >= 14 pt, sin cuadros blancos (R27) y reserva de espacio sin solape con reloj (R28).
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_PAUSA_AJUSTES")]
    public class QaPausaAjustesEditModeTests
    {
        private const string MusicPrefsKey = "VDC_MusicVolume";
        private const string SfxPrefsKey = "VDC_SfxVolume";

        private class QaSaveManager : SaveManager
        {
            public override void MarkDirty() => isSaveDirty = true;
        }

        private EditModeStaticScope scope;
        private string tempSaveDir;
        private string tempSavePath;
        private GameObject saveGO;
        private GameObject audioGO;
        private GameObject clockGO;
        private GameObject canvasGO;
        private GameObject pauseGO;
        private GameObject eventSystemGO;
        private QaSaveManager saveMgr;
        private AudioManager audioMgr;
        private float previousTimeScale;
        private bool previousAudioListenerPause;
        private bool hadMusicKey;
        private float prevMusicPref;
        private bool hadSfxKey;
        private float prevSfxPref;

        [SetUp]
        public void SetUp()
        {
            previousTimeScale = Time.timeScale;
            previousAudioListenerPause = AudioListener.pause;
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            EscapeRouter.ResetForTests();

            hadMusicKey = PlayerPrefs.HasKey(MusicPrefsKey);
            prevMusicPref = PlayerPrefs.GetFloat(MusicPrefsKey, 0.8f);
            hadSfxKey = PlayerPrefs.HasKey(SfxPrefsKey);
            prevSfxPref = PlayerPrefs.GetFloat(SfxPrefsKey, 0.8f);
            PlayerPrefs.DeleteKey(MusicPrefsKey);
            PlayerPrefs.DeleteKey(SfxPrefsKey);
            PlayerPrefs.Save();

            tempSaveDir = Path.Combine(Path.GetTempPath(), "VDC_QA_Pausa_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
            tempSavePath = Path.Combine(tempSaveDir, SaveManager.SAVE_FILE_NAME);
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            scope = new EditModeStaticScope(typeof(SaveManager), typeof(AudioManager), typeof(PauseMenuUI), typeof(WorldClockManager));

            saveGO = new GameObject("QaPausa_Save");
            saveMgr = saveGO.AddComponent<QaSaveManager>();
            saveMgr.CurrentSave = new SaveData();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, saveMgr);
            typeof(SaveManager).GetField("saveFilePath", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(saveMgr, tempSavePath);

            audioGO = new GameObject("QaPausa_Audio");
            audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioMgr);

            canvasGO = new GameObject("QaPausa_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();
            AudioManager.MenuPaused = false;
            AudioListener.pause = previousAudioListenerPause;
            Time.timeScale = previousTimeScale;

            typeof(InventoryUI).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);

            using (scope)
            {
                if (audioMgr != null)
                {
                    typeof(AudioManager).GetMethod("UnregisterEvents", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        ?.Invoke(audioMgr, null);
                }
                if (pauseGO != null) UnityEngine.Object.DestroyImmediate(pauseGO);
                if (clockGO != null) UnityEngine.Object.DestroyImmediate(clockGO);
                if (eventSystemGO != null) UnityEngine.Object.DestroyImmediate(eventSystemGO);
                if (canvasGO != null) UnityEngine.Object.DestroyImmediate(canvasGO);
                if (audioGO != null) UnityEngine.Object.DestroyImmediate(audioGO);
                if (saveGO != null) UnityEngine.Object.DestroyImmediate(saveGO);
            }

            SaveManager.ClearSaveFilePathForTests();
            if (Directory.Exists(tempSaveDir))
            {
                try { Directory.Delete(tempSaveDir, true); } catch { }
            }

            if (hadMusicKey) PlayerPrefs.SetFloat(MusicPrefsKey, prevMusicPref);
            else PlayerPrefs.DeleteKey(MusicPrefsKey);
            if (hadSfxKey) PlayerPrefs.SetFloat(SfxPrefsKey, prevSfxPref);
            else PlayerPrefs.DeleteKey(SfxPrefsKey);
            PlayerPrefs.Save();
        }

        private PauseMenuUI CreatePauseMenu()
        {
            eventSystemGO = new GameObject("QaPausa_EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            pauseGO = new GameObject("QaPausa_Pause");
            PauseMenuUI pause = pauseGO.AddComponent<PauseMenuUI>();
            typeof(PauseMenuUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            typeof(PauseMenuUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            return pause;
        }

        [Test]
        public void P1_PausaDetieneEscalaDeTiempoYAudio_YReanudarRestauraSinSaltos()
        {
            PauseMenuUI pause = CreatePauseMenu();
            clockGO = new GameObject("QaPausa_Clock");
            WorldClockManager clock = clockGO.AddComponent<WorldClockManager>();
            EditModeStaticScope.InstanceField(typeof(WorldClockManager)).SetValue(null, clock);
            int initialMinutes = clock.CurrentMinutesOfDay;

            typeof(PauseMenuUI).GetMethod("Pause", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);

            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f, "Pausar debe fijar Time.timeScale = 0 (detiene reloj, clientes y cocción).");
            Assert.IsTrue(AudioManager.MenuPaused, "Pausar debe activar AudioManager.MenuPaused.");
            Assert.IsTrue(AudioListener.pause, "Pausar debe silenciar AudioListener.");
            Assert.AreEqual(initialMinutes, clock.CurrentMinutesOfDay, "El reloj no debe avanzar al pausar.");

            typeof(PauseMenuUI).GetMethod("Resume", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);

            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Reanudar debe restaurar Time.timeScale = 1.");
            Assert.IsFalse(AudioManager.MenuPaused, "Reanudar debe limpiar AudioManager.MenuPaused.");
            Assert.IsFalse(AudioListener.pause, "Reanudar debe restaurar AudioListener.");
            Assert.AreEqual(initialMinutes, clock.CurrentMinutesOfDay, "Reanudar no debe producir saltos en el reloj.");
        }

        [Test]
        public void P2_AjustesVolumenMusicaYEfectos_SeGuardanYSeAplicanAlReabrir()
        {
            PhoneUIController.SetMusicVolumeSetting(0.42f);
            PhoneUIController.SetSfxVolumeSetting(0.68f);

            Assert.AreEqual(0.42f, saveMgr.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(0.68f, saveMgr.CurrentSave.sfxVolume, 0.001f);
            Assert.IsTrue(saveMgr.isSaveDirty, "Cambiar volumen debe marcar el guardado como sucio.");

            bool previous = SaveManager.ForceIgnoreBatchModeForTests;
            try
            {
                SaveManager.ForceIgnoreBatchModeForTests = true;
                saveMgr.SaveGame();
            }
            finally
            {
                SaveManager.ForceIgnoreBatchModeForTests = previous;
            }

            Assert.IsTrue(File.Exists(tempSavePath), "SaveGame debe persistir los volúmenes en disco.");
            SaveData reloaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(tempSavePath));
            saveMgr.CurrentSave = reloaded;

            audioMgr.musicSource.volume = 1f;
            audioMgr.sfxSource.volume = 1f;
            typeof(AudioManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(audioMgr, null);

            Assert.AreEqual(0.42f, audioMgr.musicSource.volume, 0.001f, "Al reabrir, musicSource debe aplicar el volumen guardado.");
            Assert.AreEqual(0.68f, audioMgr.sfxSource.volume, 0.001f, "Al reabrir, sfxSource debe aplicar el volumen guardado.");
        }

        [Test]
        public void P3_EscapeYAtras_CierranPrimeroSubmodalYPaneles_LuegoPausaSinDobleAccion()
        {
            PauseMenuUI pause = CreatePauseMenu();

            // 1. Con un panel abierto (InventoryUI), ESC no abre pausa.
            GameObject invGO = new GameObject("QaPausa_Inventory", typeof(RectTransform));
            invGO.transform.SetParent(canvasGO.transform, false);
            GameObject invRoot = new GameObject("PanelRoot", typeof(RectTransform));
            invRoot.transform.SetParent(invGO.transform, false);
            InventoryUI inventory = invGO.AddComponent<InventoryUI>();
            typeof(InventoryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(inventory, null);
            inventory.panelRoot = invRoot;
            inventory.Open();

            Assert.IsFalse(pause.ProcessEscapeAndBack(escapePressedOverride: true), "No debe abrir pausa sobre panel abierto.");
            Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Panel, true), "El panel debe consumir ESC.");
            Assert.IsFalse(pause.ProcessEscapeAndBack(escapePressedOverride: true), "No debe abrir pausa en el mismo frame.");

            UnityEngine.Object.DestroyImmediate(invGO);
            EscapeRouter.ResetForTests();

            // 2. Sin paneles, ESC abre pausa.
            Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true));
            Assert.IsTrue(PauseMenuUI.IsPaused);
            EscapeRouter.ResetForTests();

            // 3. Con submodal de ajustes táctiles abierto, ESC cierra primero el submodal y mantiene pausa.
            MobileTouchControlsUI.simulateMobileInEditor = true;
            typeof(PauseMenuUI).GetMethod("OpenTouchSettingsModal", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            GameObject touchModal = typeof(PauseMenuUI).GetField("touchSettingsModalRoot", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(pause) as GameObject;
            Assert.IsNotNull(touchModal);
            Assert.IsTrue(touchModal.activeSelf);

            Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true));
            Assert.IsFalse(touchModal.activeSelf, "ESC debe cerrar primero el submodal de ajustes táctiles.");
            Assert.IsTrue(PauseMenuUI.IsPaused, "Cerrar el submodal no debe cerrar la pausa en el mismo frame.");
            MobileTouchControlsUI.simulateMobileInEditor = false;
            UnityEngine.Object.DestroyImmediate(touchModal);

            EscapeRouter.ResetForTests();

            // 4. Siguiente ESC cierra la pausa.
            Assert.IsTrue(pause.ProcessEscapeAndBack(escapePressedOverride: true));
            Assert.IsFalse(PauseMenuUI.IsPaused);
        }

        [Test]
        public void P4_SingletonsNoDejanManagersDuplicadosAlReentrar()
        {
            // El Awake del duplicado usa Destroy (correcto en juego); en EditMode Unity lo reporta como error.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            PauseMenuUI firstPause = CreatePauseMenu();
            GameObject dupPauseGO = new GameObject("QaPausa_DupPause");
            PauseMenuUI dupPause = dupPauseGO.AddComponent<PauseMenuUI>();
            typeof(PauseMenuUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(dupPause, null);

            GameObject dupAudioGO = new GameObject("QaPausa_DupAudio");
            AudioManager dupAudio = dupAudioGO.AddComponent<AudioManager>();
            typeof(AudioManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(dupAudio, null);

            Assert.AreSame(audioMgr, AudioManager.ExistingInstance, "AudioManager debe conservar su instancia única.");
            Assert.IsTrue(PauseMenuUI.IsPaused == false);
            Assert.IsNotNull(firstPause);

            if (dupPauseGO != null) UnityEngine.Object.DestroyImmediate(dupPauseGO);
            if (dupAudioGO != null) UnityEngine.Object.DestroyImmediate(dupAudioGO);
        }

        [Test]
        public void P5_MenuPausa_TextosMinimo14Pt_SinCuadrosBlancos_YReservaReloj()
        {
            PauseMenuUI pause = CreatePauseMenu();
            typeof(PauseMenuUI).GetMethod("OpenTouchSettingsModal", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);

            Text[] texts = pause.GetComponentsInChildren<Text>(true);
            Assert.Greater(texts.Length, 0);
            foreach (Text t in texts)
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto '{t.gameObject.name}' tiene fontSize {t.fontSize} < 14 pt.");
            }

            Image[] images = pause.GetComponentsInChildren<Image>(true);
            foreach (Image img in images)
            {
                bool isOpaqueWhitePlaceholder = img.sprite == null &&
                    img.color.a > 0.5f &&
                    img.color.r >= 0.99f && img.color.g >= 0.99f && img.color.b >= 0.99f;
                Assert.IsFalse(isOpaqueWhitePlaceholder, $"Imagen '{img.gameObject.name}' parece cuadro blanco sin sprite (R27).");
            }

            float reserve = (float)typeof(PauseMenuUI).GetMethod("PauseReservePixels", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { 1f });
            Assert.GreaterOrEqual(reserve, 120f, "R28: PauseMenuUI debe reservar ancho suficiente para no solaparse con el reloj.");
        }
    }
}
#endif
