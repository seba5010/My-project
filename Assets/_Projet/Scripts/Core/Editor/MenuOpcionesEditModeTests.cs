#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para el flujo 00_Boot -> 01_MainMenu -> 03_Prologue -> 02_Restaurant,
    /// opciones (volumen, FPS, pantalla completa), nueva partida y EditorBuildSettings.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_MENU_OPCIONES")]
    public class MenuOpcionesEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private EditModeStaticScope scope;
        private string tempSaveDir;
        private string tempSavePath;
        private GameObject saveGO;
        private GameObject audioGO;
        private GameObject canvasGO;
        private GameObject menuGO;
        private GameObject bootGO;
        private MockSaveManager saveMgr;
        private AudioManager audioMgr;
        private float prevTimeScale;
        private int prevTargetFps;
        private bool hadMusicPref;
        private float prevMusicPref;
        private bool hadSfxPref;
        private float prevSfxPref;

        [SetUp]
        public void SetUp()
        {
            prevTimeScale = Time.timeScale;
            prevTargetFps = Application.targetFrameRate;
            Time.timeScale = 1f;

            hadMusicPref = PlayerPrefs.HasKey(PhoneUIController.MusicVolumePrefsKey);
            prevMusicPref = PlayerPrefs.GetFloat(PhoneUIController.MusicVolumePrefsKey, 1f);
            hadSfxPref = PlayerPrefs.HasKey(PhoneUIController.SfxVolumePrefsKey);
            prevSfxPref = PlayerPrefs.GetFloat(PhoneUIController.SfxVolumePrefsKey, 1f);
            PlayerPrefs.DeleteKey(PhoneUIController.MusicVolumePrefsKey);
            PlayerPrefs.DeleteKey(PhoneUIController.SfxVolumePrefsKey);
            PlayerPrefs.Save();

            tempSaveDir = Path.Combine(Path.GetTempPath(), "VDC_MenuOpciones_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
            tempSavePath = Path.Combine(tempSaveDir, SaveManager.SAVE_FILE_NAME);
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            scope = new EditModeStaticScope(typeof(SaveManager), typeof(AudioManager));

            saveGO = new GameObject("MockSaveManager");
            saveMgr = saveGO.AddComponent<MockSaveManager>();
            saveMgr.CurrentSave = new SaveData();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, saveMgr);
            typeof(SaveManager).GetField("saveFilePath", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(saveMgr, tempSavePath);

            audioGO = new GameObject("MockAudioManager");
            audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioMgr);

            canvasGO = new GameObject("MenuOpciones_Canvas", typeof(RectTransform), typeof(Canvas));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = prevTimeScale;
            Application.targetFrameRate = prevTargetFps;

            using (scope)
            {
                if (audioMgr != null)
                {
                    typeof(AudioManager).GetMethod("UnregisterEvents", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                        ?.Invoke(audioMgr, null);
                }
                if (bootGO != null) UnityEngine.Object.DestroyImmediate(bootGO);
                if (menuGO != null) UnityEngine.Object.DestroyImmediate(menuGO);
                if (canvasGO != null) UnityEngine.Object.DestroyImmediate(canvasGO);
                if (audioGO != null) UnityEngine.Object.DestroyImmediate(audioGO);
                if (saveGO != null) UnityEngine.Object.DestroyImmediate(saveGO);
            }

            SaveManager.ClearSaveFilePathForTests();
            if (Directory.Exists(tempSaveDir))
            {
                try { Directory.Delete(tempSaveDir, true); } catch { }
            }

            if (hadMusicPref) PlayerPrefs.SetFloat(PhoneUIController.MusicVolumePrefsKey, prevMusicPref);
            else PlayerPrefs.DeleteKey(PhoneUIController.MusicVolumePrefsKey);
            if (hadSfxPref) PlayerPrefs.SetFloat(PhoneUIController.SfxVolumePrefsKey, prevSfxPref);
            else PlayerPrefs.DeleteKey(PhoneUIController.SfxVolumePrefsKey);
            PlayerPrefs.Save();
        }

        private MainMenuController CreateMainMenu()
        {
            menuGO = new GameObject("MainMenuController", typeof(RectTransform));
            menuGO.transform.SetParent(canvasGO.transform, false);
            var menu = menuGO.AddComponent<MainMenuController>();

            menu.playButton = CreateButton("PlayBtn", menuGO.transform);
            menu.continueButton = CreateButton("ContinueBtn", menuGO.transform);
            menu.optionsButton = CreateButton("OptionsBtn", menuGO.transform);
            menu.creditsButton = CreateButton("CreditsBtn", menuGO.transform);
            menu.quitButton = CreateButton("QuitBtn", menuGO.transform);

            menu.confirmNewGamePanel = new GameObject("ConfirmPanel", typeof(RectTransform));
            menu.confirmNewGamePanel.transform.SetParent(menuGO.transform, false);
            menu.confirmNewGameBtn = CreateButton("ConfirmBtn", menu.confirmNewGamePanel.transform);
            menu.cancelNewGameBtn = CreateButton("CancelBtn", menu.confirmNewGamePanel.transform);

            menu.optionsPanel = new GameObject("OptionsPanel", typeof(RectTransform));
            menu.optionsPanel.transform.SetParent(menuGO.transform, false);
            menu.closeOptionsButton = CreateButton("CloseOptionsBtn", menu.optionsPanel.transform);
            menu.fpsToggle30Button = CreateButton("Fps30Btn", menu.optionsPanel.transform);
            menu.fpsToggle60Button = CreateButton("Fps60Btn", menu.optionsPanel.transform);
            menu.musicVolumeSlider = CreateSlider("MusicSlider", menu.optionsPanel.transform);
            menu.sfxVolumeSlider = CreateSlider("SfxSlider", menu.optionsPanel.transform);

            menu.creditsPanel = new GameObject("CreditsPanel", typeof(RectTransform));
            menu.creditsPanel.transform.SetParent(menuGO.transform, false);
            menu.closeCreditsButton = CreateButton("CloseCreditsBtn", menu.creditsPanel.transform);

            return menu;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }

        private static Slider CreateSlider(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var s = go.GetComponent<Slider>();
            s.minValue = 0f;
            s.maxValue = 1f;
            return s;
        }

        [Test]
        public void EditorBuildSettings_IncluyeEscenasDelFlujoPrincipal()
        {
            string[] required = { "00_Boot", "01_MainMenu", "03_Prologue", "02_Restaurant" };
            foreach (string sceneName in required)
            {
                bool found = false;
                foreach (var s in EditorBuildSettings.scenes)
                {
                    if (!s.enabled) continue;
                    if (string.Equals(Path.GetFileNameWithoutExtension(s.path), sceneName, StringComparison.OrdinalIgnoreCase))
                    {
                        found = true;
                        Assert.IsTrue(File.Exists(s.path), $"El archivo de escena '{s.path}' debe existir en disco.");
                        break;
                    }
                }
                Assert.IsTrue(found, $"La escena '{sceneName}' debe estar habilitada en EditorBuildSettings.");
            }
        }

        [Test]
        public void BootManager_ResuelveMainMenuComoSiguienteEscena()
        {
            bootGO = new GameObject("BootManager");
            var boot = bootGO.AddComponent<BootManager>();
            boot.nextSceneName = "01_MainMenu";

            string resolved = typeof(BootManager)
                .GetMethod("ResolveNextSceneName", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(boot, null) as string;

            Assert.AreEqual("01_MainMenu", resolved);
        }

        [Test]
        public void MainMenu_ContinuarReflejaEstadoDePartida()
        {
            saveMgr.CurrentSave.hasStartedGame = false;
            var menuSinPartida = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menuSinPartida, null);

            Assert.IsFalse(menuSinPartida.continueButton.gameObject.activeSelf, "Sin partida no debe mostrarse Continuar.");

            // Segundo caso con instancia fresca para no duplicar listeners/corutinas de Start().
            UnityEngine.Object.DestroyImmediate(menuGO);
            menuGO = null;

            saveMgr.CurrentSave.hasStartedGame = true;
            var menuConPartida = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menuConPartida, null);

            Assert.IsTrue(menuConPartida.continueButton.gameObject.activeSelf, "Con partida iniciada debe mostrarse Continuar.");
            Assert.IsTrue(menuConPartida.continueButton.interactable);
        }

        [Test]
        public void StartNewGame_ReiniciaEstadoYLimpiaPrefsLegadasDeVolumen()
        {
            saveMgr.CurrentSave.hasStartedGame = true;
            saveMgr.CurrentSave.prologueCompleted = true;
            saveMgr.CurrentSave.coins = 500;
            saveMgr.CurrentSave.musicVolume = 0.25f;
            saveMgr.CurrentSave.sfxVolume = 0.35f;
            PlayerPrefs.SetFloat(PhoneUIController.MusicVolumePrefsKey, 0.25f);
            PlayerPrefs.SetFloat(PhoneUIController.SfxVolumePrefsKey, 0.35f);
            PlayerPrefs.Save();

            saveMgr.StartNewGame();

            Assert.IsTrue(saveMgr.CurrentSave.hasStartedGame);
            Assert.IsFalse(saveMgr.CurrentSave.prologueCompleted);
            Assert.AreEqual(1f, saveMgr.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(1f, saveMgr.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(1f, PhoneUIController.GetSavedMusicVolume(), 0.001f,
                "Nueva partida no debe heredar VDC_MusicVolume de PlayerPrefs.");
            Assert.AreEqual(1f, PhoneUIController.GetSavedSfxVolume(), 0.001f,
                "Nueva partida no debe heredar VDC_SfxVolume de PlayerPrefs.");
        }

        [Test]
        public void FpsToggle_MarcaSaveDirtyParaPersistirAlSalir()
        {
            saveMgr.isSaveDirty = false;
            var menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            menu.fpsToggle30Button.onClick.Invoke();
            Assert.AreEqual(30, saveMgr.CurrentSave.targetFrameRate);
            Assert.IsTrue(saveMgr.isSaveDirty, "Cambiar a 30 FPS debe marcar el save como dirty.");

            saveMgr.isSaveDirty = false;
            menu.fpsToggle60Button.onClick.Invoke();
            Assert.AreEqual(60, saveMgr.CurrentSave.targetFrameRate);
            Assert.IsTrue(saveMgr.isSaveDirty, "Cambiar a 60 FPS debe marcar el save como dirty.");
        }

        [Test]
        public void NextFullscreenMode_AlternaEntreVentanaYPantallaCompleta()
        {
            Assert.AreEqual(FullScreenMode.FullScreenWindow,
                MainMenuController.NextFullscreenMode(FullScreenMode.Windowed));
            Assert.AreEqual(FullScreenMode.Windowed,
                MainMenuController.NextFullscreenMode(FullScreenMode.FullScreenWindow));
        }

        [Test]
        public void Prologue_ResolveResumeStepYCanEnterRestaurant_ValidanIdentidad()
        {
            var save = new SaveData { prologueCompleted = false, prologueStep = 0 };
            Assert.AreEqual(0, PrologueController.ResolveResumeStep(save, null));

            var charSO = ScriptableObject.CreateInstance<CharacterSO>();
            try
            {
                charSO.characterID = "alex";
                Assert.IsFalse(PrologueController.CanEnterRestaurant(save, charSO, CharacterOutfit.ChefBlack, out _),
                    "Sin sprites completos de uniforme no debe permitir entrar al restaurante.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(charSO);
            }
        }
    }
}
#endif
