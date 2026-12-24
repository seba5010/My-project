#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_MENU_PARTIDAS: Pruebas EditMode para MainMenuController y su relación con SaveManager
    /// (Continuar, Nueva partida con confirmación, reinicio completo de estado/managers estáticos,
    /// anti-doble-pulsación, fuentes >= 14 pt, sin cuadros blancos y botón Atrás coherente).
    /// </summary>
    [Category("QA_MENU_PARTIDAS")]
    public class MenuPartidasEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private string tempSaveDir;
        private string tempSavePath;

        private SaveManager previousSaveInstance;
        private string previousSavePathOverride;
        private bool previousForceIgnoreBatchMode;
        private bool previousApplicationQuitting;
        private Func<string, bool> previousCanLoadForTests;
        private OrderBoardService previousOrderBoardInstance;
        private HUDController previousHudInstance;
        private float previousTimeScale;
        private int previousTargetFrameRate;
        private bool previousPendingInteriorEntry;
        private bool previousMenuPaused;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousSavePathOverride = GetStaticField<string>(typeof(SaveManager), "saveFilePathOverride");
            previousForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;
            previousApplicationQuitting = GetStaticField<bool>(typeof(SaveManager), "_applicationQuitting");
            previousCanLoadForTests = GetStaticField<Func<string, bool>>(typeof(SceneAvailability), "CanLoadForTests");
            previousOrderBoardInstance = GetStaticField<OrderBoardService>(typeof(OrderBoardService), "<Instance>k__BackingField");
            previousHudInstance = GetStaticField<HUDController>(typeof(HUDController), "<Instance>k__BackingField");
            previousTimeScale = Time.timeScale;
            previousTargetFrameRate = Application.targetFrameRate;
            previousPendingInteriorEntry = GetStaticField<bool>(typeof(ShopTransitionManager), "<PendingInteriorEntry>k__BackingField");
            previousMenuPaused = AudioManager.MenuPaused;

            tempSaveDir = Path.Combine(Path.GetTempPath(), "VDC_MenuPartidasTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempSaveDir);
            tempSavePath = Path.Combine(tempSaveDir, SaveManager.SAVE_FILE_NAME);
            SaveManager.SetSaveFilePathForTests(tempSavePath);
            SaveManager.ForceIgnoreBatchModeForTests = true;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SceneAvailability), "CanLoadForTests", new Func<string, bool>(_ => true));

            EscapeRouter.ResetForTests();
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            SetStaticField(typeof(ShopTransitionManager), "<PendingInteriorEntry>k__BackingField", false);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                EscapeRouter.ResetForTests();
                DayStatsTracker.DetachOperatingManager();
                DayStatsTracker.Reset();
                SaveManager.ClearNewGameTutorialPreferences();
                DayStatsTracker.ClearDayHistory();

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();

                if (!string.IsNullOrEmpty(tempSaveDir) && Directory.Exists(tempSaveDir))
                {
                    try { Directory.Delete(tempSaveDir, true); } catch { }
                }
            }
            finally
            {
                SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
                SetStaticField(typeof(SaveManager), "saveFilePathOverride", previousSavePathOverride);
                SaveManager.ForceIgnoreBatchModeForTests = previousForceIgnoreBatchMode;
                SetStaticField(typeof(SaveManager), "_applicationQuitting", previousApplicationQuitting);
                SetStaticField(typeof(SceneAvailability), "CanLoadForTests", previousCanLoadForTests);
                SetStaticField(typeof(OrderBoardService), "<Instance>k__BackingField", previousOrderBoardInstance);
                SetStaticField(typeof(HUDController), "<Instance>k__BackingField", previousHudInstance);
                Time.timeScale = previousTimeScale;
                Application.targetFrameRate = previousTargetFrameRate;
                SetStaticField(typeof(ShopTransitionManager), "<PendingInteriorEntry>k__BackingField", previousPendingInteriorEntry);
                AudioManager.MenuPaused = previousMenuPaused;
            }
        }

        private MockSaveManager CreateMockSave(bool hasStartedGame, bool prologueCompleted = false, string currentSceneName = "02_Restaurant")
        {
            var go = Track(new GameObject("MenuTests_MockSaveManager"));
            var mock = go.AddComponent<MockSaveManager>();
            SetBaseInstanceField(mock, typeof(SaveManager), "saveFilePath", tempSavePath);
            mock.CurrentSave = new SaveData
            {
                hasStartedGame = hasStartedGame,
                prologueCompleted = prologueCompleted,
                currentSceneName = currentSceneName,
                coins = ChileEconomyPrices.InitialWorkingCapital,
                level = 1,
                musicVolume = 1f,
                sfxVolume = 1f
            };
            SetStaticField(typeof(SaveManager), "_instance", mock);
            return mock;
        }

        private MainMenuController CreateMenuController(out List<string> requestedScenes)
        {
            var scenes = new List<string>();
            requestedScenes = scenes;

            var canvasGO = Track(new GameObject("MenuTests_Canvas", typeof(RectTransform), typeof(Canvas)));
            var menuGO = Track(new GameObject("MenuTests_Controller", typeof(RectTransform)));
            menuGO.transform.SetParent(canvasGO.transform, false);

            var controller = menuGO.AddComponent<MainMenuController>();
            controller.playButton = CreateButton(canvasGO.transform, "PlayBtn", "NUEVA PARTIDA", 20);
            controller.continueButton = CreateButton(canvasGO.transform, "ContinueBtn", "CONTINUAR", 21);
            controller.optionsButton = CreateButton(canvasGO.transform, "OptionsBtn", "OPCIONES", 19);
            controller.creditsButton = CreateButton(canvasGO.transform, "CreditsBtn", "CRÉDITOS", 19);
            controller.quitButton = CreateButton(canvasGO.transform, "QuitBtn", "SALIR", 18);

            controller.confirmNewGamePanel = CreatePanel(canvasGO.transform, "ConfirmNewGamePanel");
            controller.confirmNewGameBtn = CreateButton(controller.confirmNewGamePanel.transform, "ConfirmBtn", "CONFIRMAR", 18);
            controller.cancelNewGameBtn = CreateButton(controller.confirmNewGamePanel.transform, "CancelBtn", "CANCELAR", 18);

            controller.optionsPanel = CreatePanel(canvasGO.transform, "OptionsPanel");
            controller.closeOptionsButton = CreateButton(controller.optionsPanel.transform, "CloseOptBtn", "VOLVER", 18);

            controller.creditsPanel = CreatePanel(canvasGO.transform, "CreditsPanel");
            controller.closeCreditsButton = CreateButton(controller.creditsPanel.transform, "CloseCredBtn", "VOLVER", 18);

            SetInstanceField(controller, "transitionForTests", new Action<string>(s => scenes.Add(s)));
            return controller;
        }

        private Button CreateButton(Transform parent, string name, string labelText, int fontSize)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button)));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = UIDesignTheme.ColorWoodBase;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;

            var textGO = Track(new GameObject("Text", typeof(RectTransform), typeof(Text)));
            textGO.transform.SetParent(go.transform, false);
            var txt = textGO.GetComponent<Text>();
            txt.text = labelText;
            txt.fontSize = fontSize;
            return btn;
        }

        private GameObject CreatePanel(Transform parent, string name)
        {
            var go = Track(new GameObject(name, typeof(RectTransform), typeof(Image)));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = UIDesignTheme.ColorParchment;
            return go;
        }

        [Test]
        public void A1_ContinueButton_VisibleAndInteractable_OnlyWhenCanContinueGame()
        {
            CreateMockSave(hasStartedGame: false);
            MainMenuController controllerNoSave = CreateMenuController(out _);
            InvokeMethod(controllerNoSave, "Start");

            Assert.IsFalse(controllerNoSave.continueButton.gameObject.activeSelf, "Sin partida iniciada, Continuar debe estar oculto.");
            Assert.IsFalse(controllerNoSave.continueButton.interactable, "Sin partida iniciada, Continuar no debe ser interactuable.");

            CreateMockSave(hasStartedGame: true, prologueCompleted: true);
            MainMenuController controllerWithSave = CreateMenuController(out _);
            InvokeMethod(controllerWithSave, "Start");

            Assert.IsTrue(controllerWithSave.continueButton.gameObject.activeSelf, "Con partida iniciada, Continuar debe estar visible.");
            Assert.IsTrue(controllerWithSave.continueButton.interactable, "Con partida iniciada, Continuar debe ser interactuable.");
        }

        [Test]
        public void A2_ContinueButton_LoadsPrologueOrRestaurant_AccordingToProgress()
        {
            // Caso 1: partida iniciada sin prólogo completado
            CreateMockSave(hasStartedGame: true, prologueCompleted: false, currentSceneName: "03_Prologue");
            MainMenuController controllerPrologue = CreateMenuController(out List<string> scenes1);
            InvokeMethod(controllerPrologue, "Start");
            controllerPrologue.continueButton.onClick.Invoke();

            string expectedPrologue = SceneAvailability.GetInitialGameplayScene();
            Assert.AreEqual(1, scenes1.Count);
            Assert.AreEqual(expectedPrologue, scenes1[0]);

            // Caso 2: partida con prólogo completado en restaurante
            CreateMockSave(hasStartedGame: true, prologueCompleted: true, currentSceneName: "02_Restaurant");
            MainMenuController controllerRest = CreateMenuController(out List<string> scenes2);
            InvokeMethod(controllerRest, "Start");
            controllerRest.continueButton.onClick.Invoke();

            Assert.AreEqual(1, scenes2.Count);
            Assert.AreEqual("02_Restaurant", scenes2[0]);
            Assert.IsFalse(GetStaticField<bool>(typeof(ShopTransitionManager), "<PendingInteriorEntry>k__BackingField"));

            // Caso 3: guardado urbano (05_Vicuna) redirige a 02_Restaurant por la puerta
            CreateMockSave(hasStartedGame: true, prologueCompleted: true, currentSceneName: ShopTransitionManager.CitySceneName);
            MainMenuController controllerCity = CreateMenuController(out List<string> scenes3);
            InvokeMethod(controllerCity, "Start");
            controllerCity.continueButton.onClick.Invoke();

            Assert.AreEqual(1, scenes3.Count);
            Assert.AreEqual("02_Restaurant", scenes3[0]);
            Assert.IsTrue(GetStaticField<bool>(typeof(ShopTransitionManager), "<PendingInteriorEntry>k__BackingField"));
        }

        [Test]
        public void B_NewGame_WithExistingSave_RequestsConfirmation_AndCancelPreservesSave()
        {
            MockSaveManager save = CreateMockSave(hasStartedGame: true, prologueCompleted: true);
            save.CurrentSave.coins = 888888;
            save.CurrentSave.level = 6;

            MainMenuController controller = CreateMenuController(out List<string> scenes);
            InvokeMethod(controller, "Start");

            controller.playButton.onClick.Invoke();

            Assert.IsTrue(controller.confirmNewGamePanel.activeSelf, "Con partida existente, Nueva partida debe abrir confirmación.");
            Assert.AreEqual(0, scenes.Count, "No debe cargar escena antes de confirmar.");
            Assert.AreEqual(888888, save.CurrentSave.coins, "Abrir confirmación no debe alterar las monedas.");

            controller.cancelNewGameBtn.onClick.Invoke();

            Assert.IsFalse(controller.confirmNewGamePanel.activeSelf, "Cancelar debe cerrar el modal de confirmación.");
            Assert.AreEqual(0, scenes.Count, "Cancelar no debe cargar ninguna escena.");
            Assert.IsTrue(save.CurrentSave.hasStartedGame, "Cancelar debe conservar la partida existente.");
            Assert.IsTrue(save.CurrentSave.prologueCompleted, "Cancelar debe conservar el progreso de prólogo.");
            Assert.AreEqual(888888, save.CurrentSave.coins, "Cancelar no debe borrar monedas.");
            Assert.AreEqual(6, save.CurrentSave.level, "Cancelar no debe borrar el nivel.");
        }

        [Test]
        public void C_NewGame_Confirmed_ResetsSaveDataStaticManagersAndNoticeQueues()
        {
            MockSaveManager save = CreateMockSave(hasStartedGame: true, prologueCompleted: true);
            save.CurrentSave.coins = 999999;
            save.CurrentSave.level = 9;
            save.CurrentSave.musicVolume = 0.2f;
            save.CurrentSave.sfxVolume = 0.3f;

            PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
            PlayerPrefs.SetFloat("VDC_MusicVolume", 0.2f);
            PlayerPrefs.SetFloat("VDC_SfxVolume", 0.3f);
            PlayerPrefs.Save();

            // Ensuciar DayStatsTracker y su historial en PlayerPrefs
            DayStatsTracker.Initialize();
            GameEvents.TriggerCustomerServed(new object(), true);
            DayStatsTracker.RecordCurrentDayToHistory(1);
            Assert.Greater(DayStatsTracker.CustomersServed, 0);
            Assert.Greater(DayStatsTracker.LoadDayHistory().Count, 0);

            // Ensuciar EscapeRouter y UIInputFocusGuard
            EscapeRouter.Register(new object(), () => { });
            EscapeRouter.ConsumeEscape();
            Assert.AreEqual(1, EscapeRouter.BackStackCount);
            Assert.IsTrue(EscapeRouter.WasConsumedThisFrame);

            // Ensuciar OrderBoardService
            var boardGO = Track(new GameObject("MenuTests_OrderBoard"));
            var board = boardGO.AddComponent<OrderBoardService>();
            SetStaticField(typeof(OrderBoardService), "<Instance>k__BackingField", board);
            var activeOrdersField = typeof(OrderBoardService).GetField("_activeOrders", BindingFlags.Instance | BindingFlags.NonPublic);
            var activeOrdersDict = (Dictionary<string, OrderBoardService.ActiveOrderInfo>)activeOrdersField.GetValue(board);
            activeOrdersDict["test_order"] = new OrderBoardService.ActiveOrderInfo { orderId = "test_order" };
            Assert.AreEqual(1, activeOrdersDict.Count);

            // Ensuciar cola de avisos de HUDController
            var hudGO = Track(new GameObject("MenuTests_HUD"));
            var hud = hudGO.AddComponent<HUDController>();
            SetStaticField(typeof(HUDController), "<Instance>k__BackingField", hud);
            hud.ShowNotification("Aviso 1", 4f);
            hud.ShowNotification("Aviso 2", 4f);
            Assert.AreEqual(1, hud.QueuedNotificationCount);

            MainMenuController controller = CreateMenuController(out List<string> scenes);
            InvokeMethod(controller, "Start");
            controller.playButton.onClick.Invoke();
            controller.confirmNewGameBtn.onClick.Invoke();

            Assert.AreEqual(1, scenes.Count);
            Assert.AreEqual(SceneAvailability.GetInitialGameplayScene(), scenes[0]);

            // SaveData reiniciado
            Assert.AreEqual(ChileEconomyPrices.InitialWorkingCapital, save.CurrentSave.coins);
            Assert.AreEqual(250000, save.CurrentSave.coins);
            Assert.AreEqual(1, save.CurrentSave.level);
            Assert.IsTrue(save.CurrentSave.hasStartedGame);
            Assert.IsFalse(save.CurrentSave.prologueCompleted);
            Assert.AreEqual(1f, save.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(1f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0, PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0));
            Assert.IsFalse(PlayerPrefs.HasKey("VDC_MusicVolume"));
            Assert.IsFalse(PlayerPrefs.HasKey("VDC_SfxVolume"));

            // Managers estáticos y colas limpios
            Assert.AreEqual(0, DayStatsTracker.CustomersServed);
            Assert.AreEqual(0, DayStatsTracker.Income);
            Assert.AreEqual(0, DayStatsTracker.LoadDayHistory().Count);
            Assert.AreEqual(0, EscapeRouter.BackStackCount);
            Assert.IsFalse(EscapeRouter.WasConsumedThisFrame);
            Assert.AreEqual(0, board.GetActiveOrders().Count);
            Assert.AreEqual(0, activeOrdersDict.Count);
            Assert.AreEqual(0, hud.QueuedNotificationCount);
            Assert.IsFalse(hud.IsNotificationVisible);
        }

        [Test]
        public void D_DoubleClick_ContinueOrNewGame_LoadsSceneOnlyOnce()
        {
            // Doble clic en Continuar
            CreateMockSave(hasStartedGame: true, prologueCompleted: true);
            MainMenuController controllerContinue = CreateMenuController(out List<string> scenesContinue);
            InvokeMethod(controllerContinue, "Start");

            controllerContinue.continueButton.onClick.Invoke();
            controllerContinue.continueButton.onClick.Invoke();

            Assert.AreEqual(1, scenesContinue.Count, "Pulsar dos veces rápido Continuar solo debe cargar una vez.");

            // Doble clic en Nueva partida sin guardado previo
            CreateMockSave(hasStartedGame: false);
            MainMenuController controllerNew = CreateMenuController(out List<string> scenesNew);
            InvokeMethod(controllerNew, "Start");

            controllerNew.playButton.onClick.Invoke();
            controllerNew.playButton.onClick.Invoke();

            Assert.AreEqual(1, scenesNew.Count, "Pulsar dos veces rápido Nueva partida solo debe cargar una vez.");
        }

        [Test]
        public void E_UI_MinFontSize14_NoWhiteSquares_AndCoherentBackButton()
        {
            CreateMockSave(hasStartedGame: true, prologueCompleted: true);
            MainMenuController controller = CreateMenuController(out List<string> scenes);
            InvokeMethod(controller, "Start");

            // Probar modal de respaldo y modal de error para validar textos >= 14 pt y sin cuadros blancos
            controller.confirmNewGamePanel = null;
            controller.playButton.onClick.Invoke();
            Assert.IsNotNull(controller.confirmNewGamePanel, "Debe crear modal de confirmación de respaldo.");
            AssertPanelTextsAndNoWhiteSquares(controller.confirmNewGamePanel);

            // Botón Atrás coherente sobre opciones, créditos y confirmación
            controller.optionsPanel.SetActive(true);
            InvokeMethod(controller, "HandleBackPressed");
            Assert.IsFalse(controller.optionsPanel.activeSelf, "Atrás debe cerrar el panel de Opciones.");

            controller.creditsPanel.SetActive(true);
            InvokeMethod(controller, "HandleBackPressed");
            Assert.IsFalse(controller.creditsPanel.activeSelf, "Atrás debe cerrar el panel de Créditos.");

            controller.confirmNewGamePanel.SetActive(true);
            InvokeMethod(controller, "HandleBackPressed");
            Assert.IsFalse(controller.confirmNewGamePanel.activeSelf, "Atrás debe cancelar y cerrar el panel de Confirmación.");
            Assert.AreEqual(0, scenes.Count);

            InvokeMethod(controller, "ShowSceneLoadError", "99_MissingScene");
            GameObject errorModal = GetInstanceField<GameObject>(controller, "sceneErrorModal");
            Assert.IsNotNull(errorModal);
            AssertPanelTextsAndNoWhiteSquares(errorModal);
            InvokeMethod(controller, "HandleBackPressed");
            Assert.IsNull(GetInstanceField<GameObject>(controller, "sceneErrorModal"), "Atrás debe cerrar el modal de error.");
        }

        private static void AssertPanelTextsAndNoWhiteSquares(GameObject root)
        {
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            Assert.Greater(texts.Length, 0);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, 14, $"Texto '{texts[i].name}' tiene tamaño < 14 pt ({texts[i].fontSize}).");
            }

            Image[] images = root.GetComponentsInChildren<Image>(true);
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i].sprite == null)
                {
                    Assert.AreNotEqual(Color.white, images[i].color, $"Imagen '{images[i].name}' sin sprite es un cuadro blanco.");
                }
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return fi != null ? (T)fi.GetValue(null) : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            fi?.SetValue(null, value);
        }

        private static T GetInstanceField<T>(object target, string fieldName)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return fi != null ? (T)fi.GetValue(target) : default;
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            fi?.SetValue(target, value);
        }

        private static void SetBaseInstanceField(object target, Type declaringType, string fieldName, object value)
        {
            FieldInfo fi = declaringType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            fi?.SetValue(target, value);
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(mi, $"No se encontró el método {methodName} en {target.GetType().Name}");
            mi.Invoke(target, args);
        }
    }
}
#endif
