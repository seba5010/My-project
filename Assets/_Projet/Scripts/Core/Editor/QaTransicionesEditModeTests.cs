#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Pruebas EditMode de QA_TRANSICIONES para el flujo de lanzamiento:
    /// 00_Boot -> 01_MainMenu -> 03_Prologue / 02_Restaurant y Pausa -> 01_MainMenu.
    /// </summary>
    [TestFixture]
    [Category("VDC_QA_TRANSICIONES")]
    public class QaTransicionesEditModeTests
    {
        private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private string tempSavePath;
        private float previousTimeScale;
        private bool previousForceIgnoreBatchMode;
        private const string FirstSessionMemoryKey = "VDC.FirstSession.Memory";
        private const string ServiceMemoryKey = "VDC.Service.Memory";
        private bool previousFirstSessionMemory;
        private bool previousServiceMemory;

        [SetUp]
        public void SetUp()
        {
            previousFirstSessionMemory = UnityEditor.SessionState.GetBool(FirstSessionMemoryKey, false);
            previousServiceMemory = UnityEditor.SessionState.GetBool(ServiceMemoryKey, false);
            UnityEditor.SessionState.SetBool(FirstSessionMemoryKey, false);
            UnityEditor.SessionState.SetBool(ServiceMemoryKey, false);

            previousTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            AudioManager.MenuPaused = false;
            SetCanLoadForTests(null);
            SetStaticField(typeof(PauseMenuUI), "instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            previousForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;
            SaveManager.ForceIgnoreBatchModeForTests = true;
            tempSavePath = Path.Combine(Path.GetTempPath(), $"vdc_qa_trans_{Guid.NewGuid():N}.json");
            SaveManager.SetSaveFilePathForTests(tempSavePath);
        }

        [TearDown]
        public void TearDown()
        {
            SetCanLoadForTests(null);
            SetStaticField(typeof(PauseMenuUI), "instance", null);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SaveManager.ForceIgnoreBatchModeForTests = previousForceIgnoreBatchMode;
            AudioManager.MenuPaused = false;
            Time.timeScale = previousTimeScale;

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            var bootError = GameObject.Find("BootErrorCanvas");
            if (bootError != null) UnityEngine.Object.DestroyImmediate(bootError);

            var radioHost = GameObject.Find(CustomRadioManager.PersistentHostName);
            if (radioHost != null) UnityEngine.Object.DestroyImmediate(radioHost);

            SaveManager.ClearSaveFilePathForTests();
            UnityEditor.SessionState.SetBool(FirstSessionMemoryKey, previousFirstSessionMemory);
            UnityEditor.SessionState.SetBool(ServiceMemoryKey, previousServiceMemory);
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            TryDeleteFile(tempSavePath + ".tmp");
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) createdObjects.Add(go);
            return go;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // Ignorar limpieza temporal
            }
        }

        private static void SetCanLoadForTests(Func<string, bool> predicate)
        {
            FieldInfo field = typeof(SceneAvailability).GetField("CanLoadForTests", AnyStatic);
            Assert.IsNotNull(field, "SceneAvailability.CanLoadForTests debe existir.");
            field.SetValue(null, predicate);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, AnyStatic);
            field?.SetValue(null, value);
        }

        [Test]
        public void BootManager_ResolveNextSceneName_FallsBackAndShowsNotice_WhenMissing()
        {
            GameObject go = Track(new GameObject("QA_BootManager"));
            BootManager boot = go.AddComponent<BootManager>();
            boot.nextSceneName = "99_MissingScene";

            SetCanLoadForTests(name => string.Equals(name, "01_MainMenu", StringComparison.OrdinalIgnoreCase));
            MethodInfo resolve = typeof(BootManager).GetMethod("ResolveNextSceneName", PrivateInstance);
            Assert.IsNotNull(resolve);

            string fallback = resolve.Invoke(boot, null) as string;
            Assert.AreEqual("01_MainMenu", fallback, "Si nextSceneName falta pero 01_MainMenu existe, debe hacer fallback al menú.");

            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[BootManager] Scene '99_MissingScene' is unavailable. Check Build Settings.");
            SetCanLoadForTests(_ => false);
            string unavailable = resolve.Invoke(boot, null) as string;
            Assert.IsNull(unavailable, "Si ninguna escena está en Build Settings, no debe intentar LoadScene.");
            Assert.IsNotNull(GameObject.Find("BootErrorCanvas"), "Debe mostrar un aviso visible en pantalla en vez de quedar negro.");
        }

        [Test]
        public void MainMenuController_RequestScene_LocksButtonsAndPreventsDoubleLoad()
        {
            GameObject canvasGO = Track(new GameObject("QA_MenuCanvas", typeof(Canvas)));
            GameObject menuGO = Track(new GameObject("QA_MainMenuController"));
            menuGO.transform.SetParent(canvasGO.transform, false);

            MainMenuController menu = menuGO.AddComponent<MainMenuController>();
            var visual = menuGO.AddComponent<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
            var overlayGO = Track(new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image)));
            overlayGO.transform.SetParent(canvasGO.transform, false);
            visual.transitionOverlay = overlayGO.GetComponent<Image>();
            visual.fadeDuration = 0.25f;
            menu.visualController = visual;
            menu.playButton = CreateButton(canvasGO.transform, "PlayBtn");
            menu.continueButton = CreateButton(canvasGO.transform, "ContinueBtn");
            menu.optionsButton = CreateButton(canvasGO.transform, "OptionsBtn");
            menu.creditsButton = CreateButton(canvasGO.transform, "CreditsBtn");
            menu.quitButton = CreateButton(canvasGO.transform, "QuitBtn");
            menu.confirmNewGameBtn = CreateButton(canvasGO.transform, "ConfirmBtn");
            menu.cancelNewGameBtn = CreateButton(canvasGO.transform, "CancelBtn");

            SetCanLoadForTests(_ => true);

            MethodInfo requestScene = typeof(MainMenuController).GetMethod("RequestScene", PrivateInstance);
            Assert.IsNotNull(requestScene);
            requestScene.Invoke(menu, new object[] { "03_Prologue" });

            FieldInfo runningField = typeof(MainMenuController).GetField("sceneTransitionRunning", PrivateInstance);
            Assert.IsTrue((bool)runningField.GetValue(menu), "sceneTransitionRunning debe quedar activo durante la carga.");

            Assert.IsFalse(menu.playButton.interactable, "playButton debe bloquearse mientras carga.");
            Assert.IsFalse(menu.continueButton.interactable, "continueButton debe bloquearse mientras carga.");
            Assert.IsFalse(menu.optionsButton.interactable, "optionsButton debe bloquearse mientras carga.");
            Assert.IsFalse(menu.creditsButton.interactable, "creditsButton debe bloquearse mientras carga.");
            Assert.IsFalse(menu.quitButton.interactable, "quitButton debe bloquearse mientras carga.");
            Assert.IsFalse(menu.confirmNewGameBtn.interactable, "confirmNewGameBtn debe bloquearse mientras carga.");
            Assert.IsFalse(menu.cancelNewGameBtn.interactable, "cancelNewGameBtn debe bloquearse mientras carga.");

            // Segundo clic en ConfirmNewGame no debe disparar otra transición
            menu.ConfirmNewGame();
            Assert.IsTrue((bool)runningField.GetValue(menu));
        }

        [Test]
        public void MainMenuController_CanLoadScene_ShowsErrorModal_WhenSceneUnavailable()
        {
            GameObject canvasGO = Track(new GameObject("QA_MenuCanvas_Err", typeof(Canvas)));
            GameObject menuGO = Track(new GameObject("QA_MainMenuController_Err"));
            menuGO.transform.SetParent(canvasGO.transform, false);

            MainMenuController menu = menuGO.AddComponent<MainMenuController>();
            var visual = menuGO.AddComponent<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
            var overlayGO = Track(new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image)));
            overlayGO.transform.SetParent(canvasGO.transform, false);
            visual.transitionOverlay = overlayGO.GetComponent<Image>();
            visual.fadeDuration = 0.25f;
            menu.visualController = visual;
            GameObject confirmPanel = Track(new GameObject("ConfirmPanel"));
            confirmPanel.transform.SetParent(canvasGO.transform, false);
            confirmPanel.SetActive(true);
            menu.confirmNewGamePanel = confirmPanel;

            SetCanLoadForTests(_ => false);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[MainMenuController] Scene '03_Prologue' is unavailable. Check Build Settings before starting a game.");

            MethodInfo canLoadScene = typeof(MainMenuController).GetMethod("CanLoadScene", PrivateInstance);
            Assert.IsNotNull(canLoadScene);
            bool result = (bool)canLoadScene.Invoke(menu, new object[] { "03_Prologue" });

            Assert.IsFalse(result);
            Assert.IsFalse(confirmPanel.activeSelf, "El modal de confirmación debe cerrarse al fallar la escena.");

            FieldInfo errorModalField = typeof(MainMenuController).GetField("sceneErrorModal", PrivateInstance);
            GameObject errorModal = errorModalField.GetValue(menu) as GameObject;
            Assert.IsNotNull(errorModal, "Debe mostrarse un modal de error visible si la escena no está en Build Settings.");
            Button okBtn = errorModal.GetComponentInChildren<Button>(true);
            Assert.IsNotNull(okBtn, "El modal de error debe tener botón para volver al menú.");
        }

        [Test]
        public void PauseMenuUI_SaveAndReturnToMenu_ResetsTimeScale_SavesAndHandlesMissingMenu()
        {
            GameObject saveGO = Track(new GameObject("QA_SaveManager"));
            SaveManager saveMgr = saveGO.AddComponent<SaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", saveMgr);
            saveMgr.LoadOrCreateData();
            if (saveMgr.CurrentSave != null) saveMgr.CurrentSave.hasStartedGame = true;

            GameObject pauseGO = Track(new GameObject("QA_PauseMenuUI"));
            PauseMenuUI pause = pauseGO.AddComponent<PauseMenuUI>();
            SetStaticField(typeof(PauseMenuUI), "instance", pause);
            typeof(PauseMenuUI).GetMethod("BuildUI", PrivateInstance).Invoke(pause, null);
            typeof(PauseMenuUI).GetMethod("Pause", PrivateInstance).Invoke(pause, null);

            Assert.IsTrue(PauseMenuUI.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, 0.001f);

            SetCanLoadForTests(_ => false);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error, "[PauseMenuUI] Scene '01_MainMenu' is unavailable. Check Build Settings.");

            typeof(PauseMenuUI).GetMethod("SaveAndReturnToMenu", PrivateInstance).Invoke(pause, null);

            Assert.IsTrue(File.Exists(tempSavePath), "SaveAndReturnToMenu debe guardar la partida antes de intentar volver al menú.");
            FieldInfo returningField = typeof(PauseMenuUI).GetField("isReturningToMenu", PrivateInstance);
            Assert.IsFalse((bool)returningField.GetValue(pause), "Si 01_MainMenu no está disponible, debe liberar el bloqueo para no dejar la UI muerta.");
            Assert.IsTrue(PauseMenuUI.IsPaused, "Si 01_MainMenu no está disponible, el menú de pausa permanece abierto.");

            typeof(PauseMenuUI).GetMethod("Resume", PrivateInstance).Invoke(pause, null);
            Assert.IsFalse(PauseMenuUI.IsPaused, "PauseMenuUI.IsPaused debe quedar en false al salir de la pausa.");
            Assert.AreEqual(1f, Time.timeScale, 0.001f, "Time.timeScale debe restaurarse a 1f.");
            Assert.IsFalse(AudioManager.MenuPaused, "AudioManager.MenuPaused debe limpiarse.");
        }

        [Test]
        public void MainMenuController_Start_ResetsTimeScale_MenuPaused_AndDoesNotDuplicateSaveManager()
        {
            GameObject saveGO = Track(new GameObject("QA_ExistingSaveManager"));
            SaveManager existingSave = saveGO.AddComponent<SaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", existingSave);
            int saveCountBeforeStart = UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include).Length;

            Time.timeScale = 0f;
            AudioManager.MenuPaused = true;

            GameObject canvasGO = Track(new GameObject("QA_MenuCanvas_Start", typeof(Canvas)));
            GameObject menuGO = Track(new GameObject("QA_MainMenuController_Start"));
            menuGO.transform.SetParent(canvasGO.transform, false);
            MainMenuController menu = menuGO.AddComponent<MainMenuController>();
            var visual = menuGO.AddComponent<VillaDelChef.UI.MainMenu.MainMenuVisualController>();
            var overlayGO = Track(new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image)));
            overlayGO.transform.SetParent(canvasGO.transform, false);
            visual.transitionOverlay = overlayGO.GetComponent<Image>();
            visual.fadeDuration = 0.25f;
            menu.visualController = visual;

            typeof(MainMenuController).GetMethod("Start", PrivateInstance).Invoke(menu, null);

            Assert.AreEqual(1f, Time.timeScale, 0.001f, "MainMenuController.Start debe garantizar Time.timeScale == 1f.");
            Assert.IsFalse(AudioManager.MenuPaused, "MainMenuController.Start debe limpiar AudioManager.MenuPaused.");
            Assert.AreSame(existingSave, SaveManager.Instance, "Debe conservar la instancia persistente existente de SaveManager.");
            Assert.AreEqual(saveCountBeforeStart, UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include).Length,
                "No debe duplicar SaveManager cuando ya existe una instancia persistente.");

            SetStaticField(typeof(SaveManager), "_instance", null);
        }

        private static Button CreateButton(Transform parent, string name)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }
    }
}
#endif
