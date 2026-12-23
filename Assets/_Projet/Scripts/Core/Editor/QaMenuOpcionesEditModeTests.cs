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
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de QA_MENU_OPCIONES: arranque/menú principal, prólogo vs restaurante,
    /// confirmación de nueva partida, persistencia y aplicación de volumen, pausa y audio,
    /// enrutamiento de Escape/Atrás con EscapeRouter, guardado al salir y ausencia de bloqueadores.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_MENU_OPCIONES")]
    public class QaMenuOpcionesEditModeTests
    {
        private const string MusicPrefsKey = "VDC_MusicVolume";
        private const string SfxPrefsKey = "VDC_SfxVolume";

        private class QaSaveManager : SaveManager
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
        private GameObject mainMenuGO;
        private GameObject pauseGO;
        private GameObject inventoryGO;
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

            tempSaveDir = Path.Combine(Path.GetTempPath(), "VDC_QA_Menu_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
            tempSavePath = Path.Combine(tempSaveDir, SaveManager.SAVE_FILE_NAME);
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            scope = new EditModeStaticScope(typeof(SaveManager), typeof(AudioManager), typeof(PauseMenuUI));

            saveGO = new GameObject("QaMenu_Save");
            saveMgr = saveGO.AddComponent<QaSaveManager>();
            saveMgr.CurrentSave = new SaveData();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, saveMgr);
            typeof(SaveManager).GetField("saveFilePath", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.SetValue(saveMgr, tempSavePath);

            audioGO = new GameObject("QaMenu_Audio");
            audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioMgr);

            canvasGO = new GameObject("QaMenu_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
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
                if (inventoryGO != null) UnityEngine.Object.DestroyImmediate(inventoryGO);
                if (mainMenuGO != null) UnityEngine.Object.DestroyImmediate(mainMenuGO);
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

        private MainMenuController CreateMainMenu()
        {
            mainMenuGO = new GameObject("QaMenu_MainMenu", typeof(RectTransform));
            mainMenuGO.transform.SetParent(canvasGO.transform, false);
            MainMenuController menu = mainMenuGO.AddComponent<MainMenuController>();

            menu.playButton = CreateButton("PlayBtn", mainMenuGO.transform);
            menu.continueButton = CreateButton("ContinueBtn", mainMenuGO.transform);
            menu.optionsButton = CreateButton("OptionsBtn", mainMenuGO.transform);
            menu.creditsButton = CreateButton("CreditsBtn", mainMenuGO.transform);
            menu.quitButton = CreateButton("QuitBtn", mainMenuGO.transform);

            menu.confirmNewGamePanel = CreatePanel("ConfirmNewGamePanel", mainMenuGO.transform);
            menu.confirmNewGameBtn = CreateButton("ConfirmNewBtn", menu.confirmNewGamePanel.transform);
            menu.cancelNewGameBtn = CreateButton("CancelNewBtn", menu.confirmNewGamePanel.transform);

            menu.optionsPanel = CreatePanel("OptionsPanel", mainMenuGO.transform);
            menu.closeOptionsButton = CreateButton("CloseOptionsBtn", menu.optionsPanel.transform);
            menu.musicVolumeSlider = CreateSlider("MusicSlider", menu.optionsPanel.transform);
            menu.sfxVolumeSlider = CreateSlider("SfxSlider", menu.optionsPanel.transform);

            menu.creditsPanel = CreatePanel("CreditsPanel", mainMenuGO.transform);
            menu.closeCreditsButton = CreateButton("CloseCreditsBtn", menu.creditsPanel.transform);

            return menu;
        }

        private PauseMenuUI CreatePauseMenu()
        {
            eventSystemGO = new GameObject("QaMenu_EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            pauseGO = new GameObject("QaMenu_Pause");
            PauseMenuUI pause = pauseGO.AddComponent<PauseMenuUI>();
            typeof(PauseMenuUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            typeof(PauseMenuUI).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            return pause;
        }

        private static Button CreateButton(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }

        private static GameObject CreatePanel(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Slider CreateSlider(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            Slider slider = go.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        [Test]
        public void JugarSinPartida_OcultaContinuar_YTargetInicialEsPrologo()
        {
            saveMgr.CurrentSave.hasStartedGame = false;
            saveMgr.CurrentSave.prologueCompleted = false;

            MainMenuController menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.IsFalse(saveMgr.CanContinueGame(), "Sin partida iniciada no debe habilitar Continuar.");
            Assert.IsFalse(menu.continueButton.gameObject.activeSelf, "El botón Continuar debe ocultarse sin partida.");
            Assert.AreEqual("03_Prologue", saveMgr.GetTargetGameplayScene(),
                "La primera vez debe apuntar a 03_Prologue.");
        }

        [Test]
        public void ContinuarConPartidaYPrologoCompletado_HabilitaContinuar_YTargetEsRestaurante()
        {
            saveMgr.CurrentSave.hasStartedGame = true;
            saveMgr.CurrentSave.prologueCompleted = true;

            MainMenuController menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.IsTrue(saveMgr.CanContinueGame(), "Con partida iniciada debe habilitar Continuar.");
            Assert.IsTrue(menu.continueButton.gameObject.activeSelf, "El botón Continuar debe ser visible.");
            Assert.IsTrue(menu.continueButton.interactable, "El botón Continuar debe ser interactuable.");
            Assert.AreEqual("02_Restaurant", saveMgr.GetTargetGameplayScene(),
                "Con prólogo completado debe abrir 02_Restaurant.");
        }

        [Test]
        public void NuevaPartida_ConPartidaExistente_PideConfirmacionYNoBorraSinConfirmar()
        {
            saveMgr.CurrentSave.hasStartedGame = true;
            saveMgr.CurrentSave.prologueCompleted = true;
            saveMgr.CurrentSave.coins = 777;

            MainMenuController menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            typeof(MainMenuController).GetMethod("OnPlayClicked", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.IsTrue(menu.confirmNewGamePanel.activeSelf, "Debe abrir el modal de confirmación antes de borrar.");
            Assert.AreEqual(777, saveMgr.CurrentSave.coins, "Abrir confirmación no debe borrar el guardado.");
            Assert.IsTrue(saveMgr.CurrentSave.prologueCompleted, "Abrir confirmación no debe reiniciar prologueCompleted.");

            menu.CancelNewGame();
            Assert.IsFalse(menu.confirmNewGamePanel.activeSelf, "Cancelar debe cerrar el modal de confirmación.");
            Assert.AreEqual(777, saveMgr.CurrentSave.coins, "Cancelar no debe borrar el guardado.");
        }

        [Test]
        public void VolumenMusicaYEfectos_SeAplicaAlAbrirYSeGuardaAlCerrarOpciones()
        {
            saveMgr.CurrentSave.musicVolume = 0.35f;
            saveMgr.CurrentSave.sfxVolume = 0.55f;

            typeof(AudioManager).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(audioMgr, null);
            MainMenuController menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.AreEqual(0.35f, audioMgr.musicSource.volume, 0.001f, "Debe aplicar musicVolume al abrir.");
            Assert.AreEqual(0.55f, audioMgr.sfxSource.volume, 0.001f, "Debe aplicar sfxVolume al abrir.");
            Assert.AreEqual(0.35f, menu.musicVolumeSlider.value, 0.001f, "El slider de música debe reflejar SaveData.");
            Assert.AreEqual(0.55f, menu.sfxVolumeSlider.value, 0.001f, "El slider de efectos debe reflejar SaveData.");

            menu.musicVolumeSlider.value = 0.25f;
            menu.sfxVolumeSlider.value = 0.75f;
            typeof(MainMenuController).GetMethod("OnCloseOptionsClicked", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.AreEqual(0.25f, saveMgr.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(0.75f, saveMgr.CurrentSave.sfxVolume, 0.001f);
            Assert.IsTrue(File.Exists(tempSavePath), "Cerrar opciones debe persistir los ajustes en disco.");
        }

        [Test]
        public void Pausa_SilenciaAudioYAlReanudarRestaura_YSinBloqueadoresActivos()
        {
            PauseMenuUI pause = CreatePauseMenu();
            GameObject modalRoot = typeof(PauseMenuUI).GetField("modalRoot", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(pause) as GameObject;
            Assert.IsNotNull(modalRoot);
            Assert.IsFalse(modalRoot.activeSelf, "Al iniciar, el modal de pausa no debe bloquear toques.");

            typeof(PauseMenuUI).GetMethod("Pause", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);
            Assert.IsTrue(AudioManager.MenuPaused, "La pausa debe activar AudioManager.MenuPaused.");
            Assert.IsTrue(AudioListener.pause, "La pausa debe silenciar AudioListener.");
            Assert.IsTrue(modalRoot.activeSelf);

            typeof(PauseMenuUI).GetMethod("Resume", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(pause, null);
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioManager.MenuPaused, "Reanudar debe limpiar AudioManager.MenuPaused.");
            Assert.IsFalse(AudioListener.pause, "Reanudar debe restaurar AudioListener.");
            Assert.IsFalse(modalRoot.activeSelf, "Al reanudar, el fondo bloqueador debe desactivarse.");
        }

        [Test]
        public void EscapeYAtras_RespetanEscapeRouter_NoAbrenPausaSobrePanel()
        {
            PauseMenuUI pause = CreatePauseMenu();

            inventoryGO = new GameObject("QaMenu_Inventory", typeof(RectTransform));
            inventoryGO.transform.SetParent(canvasGO.transform, false);
            GameObject invRoot = new GameObject("PanelRoot", typeof(RectTransform));
            invRoot.transform.SetParent(inventoryGO.transform, false);

            InventoryUI inventory = inventoryGO.AddComponent<InventoryUI>();
            typeof(InventoryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(inventory, null);
            inventory.panelRoot = invRoot;
            inventory.Open();

            bool openedOverPanel = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsFalse(openedOverPanel, "PauseMenuUI no debe abrirse si hay un panel de prioridad superior abierto.");
            Assert.IsFalse(PauseMenuUI.IsPaused);

            bool consumedByPanel = EscapeRouter.TryConsume(EscapePriority.Panel, true);
            Assert.IsTrue(consumedByPanel);
            bool openedSameFrame = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsFalse(openedSameFrame, "PauseMenuUI no debe abrirse en el mismo frame en que otro modal consumió Escape.");

            EscapeRouter.ResetForTests();
            invRoot.SetActive(false);

            bool openedPause = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsTrue(openedPause, "Sin modales superiores, Escape debe abrir pausa.");
            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame, "Abrir pausa debe consumir Escape en EscapeRouter.");

            EscapeRouter.ResetForTests();
            bool closedPause = pause.ProcessEscapeAndBack(escapePressedOverride: true);
            Assert.IsTrue(closedPause, "Con pausa abierta, Escape debe reanudar.");
            Assert.IsFalse(PauseMenuUI.IsPaused);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame, "Cerrar pausa debe consumir Escape en EscapeRouter.");
        }

        [Test]
        public void SalirDelJuego_GuardaAntes()
        {
            saveMgr.CurrentSave.hasStartedGame = true;
            saveMgr.CurrentSave.coins = 999;
            saveMgr.MarkDirty();

            PauseMenuUI pause = CreatePauseMenu();
            bool previous = SaveManager.ForceIgnoreBatchModeForTests;
            try
            {
                SaveManager.ForceIgnoreBatchModeForTests = true;
                typeof(PauseMenuUI).GetMethod("QuitGame", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(pause, null);
            }
            finally
            {
                SaveManager.ForceIgnoreBatchModeForTests = previous;
            }

            Assert.IsTrue(File.Exists(tempSavePath), "Salir desde pausa debe guardar antes de cerrar.");
            string json = File.ReadAllText(tempSavePath);
            Assert.AreEqual(999, JsonUtility.FromJson<SaveData>(json).coins, "El guardado en disco debe contener los cambios recientes.");
        }

        [Test]
        public void MainMenu_SinModalesAbiertos_NoDejaFondosBloqueandoToques()
        {
            MainMenuController menu = CreateMainMenu();
            typeof(MainMenuController).GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(menu, null);

            Assert.IsFalse(menu.optionsPanel.activeSelf);
            Assert.IsFalse(menu.creditsPanel.activeSelf);
            Assert.IsFalse(menu.confirmNewGamePanel.activeSelf);
        }
    }
}
#endif
