#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools.Tests
{
    [TestFixture]
    [Category("VDC_QA_PRIMER_ARRANQUE")]
    public class QaPrimerArranqueEditModeTests
    {
        private const BindingFlags InstancePrivate = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;

        private static readonly FieldInfo CanLoadProbeField =
            typeof(SceneAvailability).GetField("CanLoadForTests", StaticPrivate);

        private string tempDir;
        private string tempSavePath;
        private Func<string, bool> previousCanLoadForTests;
        private SaveManager previousSaveManager;
        private const string FirstSessionMemoryKey = "VDC.FirstSession.Memory";
        private const string ServiceMemoryKey = "VDC.Service.Memory";
        private bool previousFirstSessionMemory;
        private bool previousServiceMemory;
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            previousFirstSessionMemory = UnityEditor.SessionState.GetBool(FirstSessionMemoryKey, false);
            previousServiceMemory = UnityEditor.SessionState.GetBool(ServiceMemoryKey, false);
            UnityEditor.SessionState.SetBool(FirstSessionMemoryKey, false);
            UnityEditor.SessionState.SetBool(ServiceMemoryKey, false);

            previousCanLoadForTests = (Func<string, bool>)CanLoadProbeField.GetValue(null);
            previousSaveManager = SaveManager.ExistingInstance;

            tempDir = Path.Combine(Path.GetTempPath(), "VDC_QA_PrimerArranque_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempSavePath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);
            SaveManager.SetSaveFilePathForTests(tempSavePath);
            ShopTransitionManager.ResetTransitionStateForTests();
        }

        [TearDown]
        public void TearDown()
        {
            CanLoadProbeField.SetValue(null, previousCanLoadForTests);
            SaveManager.ClearSaveFilePathForTests();
            UnityEditor.SessionState.SetBool(FirstSessionMemoryKey, previousFirstSessionMemory);
            UnityEditor.SessionState.SetBool(ServiceMemoryKey, previousServiceMemory);
            ShopTransitionManager.ResetTransitionStateForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();

            SetStaticProperty(typeof(SaveManager), "Instance", previousSaveManager);

            if (!string.IsNullOrEmpty(tempDir) && Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); } catch { }
            }
        }

        private SaveManager CreateIsolatedSaveManager()
        {
            var go = new GameObject("Temp_SaveManager_QA");
            createdObjects.Add(go);
            var sm = go.AddComponent<SaveManager>();
            SetStaticProperty(typeof(SaveManager), "Instance", sm);
            sm.LoadOrCreateData();
            return sm;
        }

        private CharacterSO CreatePlayableCharacter(string id)
        {
            var ch = ScriptableObject.CreateInstance<CharacterSO>();
            createdAssets.Add(ch);
            ch.characterID = id;
            ch.displayName = id;
            ch.selectableAsPlayer = true;

            var anim = new UnityEditor.Animations.AnimatorController();
            createdAssets.Add(anim);
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            createdAssets.Add(sprite);

            ch.normalAnimator = anim;
            ch.normalPreview = sprite;
            ch.blackChefAnimator = anim;
            ch.blackChefPreview = sprite;
            ch.whiteChefAnimator = anim;
            ch.whiteChefPreview = sprite;
            return ch;
        }

        private (PrologueController controller, List<string> transitions) CreatePrologueHarness(SaveManager sm)
        {
            var transitions = new List<string>();
            var canvasGO = new GameObject("PrologueCanvas_QA", typeof(Canvas));
            createdObjects.Add(canvasGO);

            var controller = canvasGO.AddComponent<PrologueController>();
            SetField(controller, "transitionForTests", new Action<string>(transitions.Add));
            SetField(controller, "availableCharacters", new List<CharacterSO> { CreatePlayableCharacter("alex_qa") });

            controller.mentorIntroPanel = CreatePanel(canvasGO.transform, "Step0");
            controller.nameInputPanel = CreatePanel(canvasGO.transform, "Step1");
            controller.characterSelectPanel = CreatePanel(canvasGO.transform, "Step2");
            controller.confirmCharacterPanel = CreatePanel(canvasGO.transform, "Step3");
            controller.outfitSelectPanel = CreatePanel(canvasGO.transform, "Step4");
            controller.welcomeStoryPanel = CreatePanel(canvasGO.transform, "Step5");

            var inputGO = new GameObject("NameInput", typeof(RectTransform), typeof(InputField));
            inputGO.transform.SetParent(controller.nameInputPanel.transform, false);
            controller.nameInputField = inputGO.GetComponent<InputField>();

            controller.skipIntroBtn = CreateButton(canvasGO.transform, "SkipIntroBtn");
            controller.enterRestaurantBtn = CreateButton(controller.welcomeStoryPanel.transform, "EnterBtn");
            controller.chooseBlackOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "BlackBtn");
            controller.chooseWhiteOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "WhiteBtn");

            return (controller, transitions);
        }

        private static GameObject CreatePanel(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go;
        }

        private static Button CreateButton(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Button>();
        }

        [Test]
        public void SinSave_MainMenuDeshabilitaContinuar_YJugarIniciaPrologo()
        {
            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "03_Prologue" || s == "02_Restaurant"));
            var sm = CreateIsolatedSaveManager();

            Assert.IsFalse(sm.CanContinueGame(), "Sin partida iniciada, CanContinueGame debe ser false.");
            Assert.AreEqual("03_Prologue", sm.GetTargetGameplayScene(), "Un jugador nuevo debe ir a 03_Prologue.");

            var menuGO = new GameObject("MainMenu_QA");
            createdObjects.Add(menuGO);
            var menu = menuGO.AddComponent<MainMenuController>();
            menu.playButton = CreateButton(menuGO.transform, "PlayBtn");
            menu.continueButton = CreateButton(menuGO.transform, "ContinueBtn");

            InvokeMethod(menu, "Start");

            Assert.IsFalse(menu.continueButton.gameObject.activeSelf, "Continuar debe estar oculto sin save.");
            Assert.IsFalse(menu.continueButton.interactable, "Continuar debe estar deshabilitado sin save.");
            Assert.IsTrue(menu.playButton.interactable, "Jugar debe estar habilitado.");
            var requests = new List<string>();
            SetField(menu, "transitionForTests", new Action<string>(requests.Add));
            menu.playButton.onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "03_Prologue" }, requests);
        }

        [Test]
        public void DobleToqueEnJugar_NoDisparaDobleCarga()
        {
            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "03_Prologue" || s == "02_Restaurant"));
            CreateIsolatedSaveManager();

            var menuGO = new GameObject("MainMenu_DoubleTap_QA");
            createdObjects.Add(menuGO);
            var menu = menuGO.AddComponent<MainMenuController>();
            menu.playButton = CreateButton(menuGO.transform, "PlayBtn");
            menu.continueButton = CreateButton(menuGO.transform, "ContinueBtn");

            InvokeMethod(menu, "Start");
            var requests = new List<string>();
            SetField(menu, "transitionForTests", new Action<string>(requests.Add));
            InvokeMethod(menu, "OnPlayClicked");

            bool transitionRunning = (bool)GetField(menu, "sceneTransitionRunning");
            Assert.IsTrue(transitionRunning, "El primer toque en Jugar debe bloquear nuevas transiciones.");
            Assert.IsFalse(menu.playButton.interactable, "Jugar debe quedar deshabilitado durante la transición.");

            // Un segundo toque no debe lanzar excepciones ni reactivar botones.
            Assert.DoesNotThrow(() => InvokeMethod(menu, "OnPlayClicked"));
            Assert.IsTrue((bool)GetField(menu, "sceneTransitionRunning"));
            Assert.IsFalse(menu.playButton.interactable);
            CollectionAssert.AreEqual(new[] { "03_Prologue" }, requests);
        }

        [Test]
        public void SaltarIntro_NoDejaPersonajeSinElegir_YBloqueaDobleEntrada()
        {
            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant" || s == "03_Prologue"));
            var sm = CreateIsolatedSaveManager();
            sm.StartNewGame();

            var (controller, transitions) = CreatePrologueHarness(sm);
            controller.ShowStep(0);

            Assert.IsNull(controller.SelectedCharacter, "Antes de elegir o saltar no hay personaje seleccionado.");

            controller.SkipIntro();
            int loadingStep = controller.CurrentStep;
            controller.HandleBackPressed();
            Assert.AreEqual(loadingStep, controller.CurrentStep);
            controller.SkipIntro();

            Assert.IsNotNull(controller.SelectedCharacter, "Saltar intro debe asignar un personaje válido.");
            Assert.IsTrue(sm.SaveData.playerCharacterLocked, "Saltar intro debe bloquear la identidad del personaje.");
            Assert.AreEqual("alex_qa", sm.SaveData.selectedPlayerCharacterID);
            Assert.IsTrue(sm.SaveData.prologueCompleted);
            Assert.IsFalse(sm.SaveData.restaurantOpen, "El restaurante debe iniciar cerrado tras el prólogo.");
            CollectionAssert.AreEqual(new[] { "02_Restaurant" }, transitions);
        }

        [Test]
        public void BotonAtrasAndroidEnPrologo_RetrocedePasoAPasoSinSaltarARestaurante()
        {
            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "01_MainMenu" || s == "02_Restaurant" || s == "03_Prologue"));
            var sm = CreateIsolatedSaveManager();
            sm.StartNewGame();

            var (controller, transitions) = CreatePrologueHarness(sm);

            controller.ShowStep(4);
            controller.HandleBackPressed();
            Assert.AreEqual(2, controller.CurrentStep, "Atrás desde Uniforme (4) debe volver a Selección de personaje (2).");

            controller.ShowStep(3);
            controller.HandleBackPressed();
            Assert.AreEqual(2, controller.CurrentStep, "Atrás desde Confirmación (3) debe volver a Selección de personaje (2).");

            controller.HandleBackPressed();
            Assert.AreEqual(1, controller.CurrentStep, "Atrás desde Selección de personaje (2) debe volver a Nombre (1).");

            controller.HandleBackPressed();
            Assert.AreEqual(0, controller.CurrentStep, "Atrás desde Nombre (1) debe volver a Carta de Don Mateo (0).");

            Assert.IsEmpty(transitions, "Retroceder entre pasos no debe cargar ninguna escena.");

            controller.HandleBackPressed();
            controller.HandleBackPressed();
            controller.SkipIntro();
            CollectionAssert.AreEqual(new[] { "01_MainMenu" }, transitions, "Atrás desde paso 0 debe volver a 01_MainMenu.");
            Assert.IsFalse(sm.SaveData.prologueCompleted, "Volver al menú desde paso 0 no debe completar el prólogo.");
        }

        [Test]
        public void SaveCorruptoOVacio_RecuperaSinExcepcion_YContinuarMinimoArrancaEnRestaurante()
        {
            CanLoadProbeField.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant" || s == "03_Prologue"));

            // 1. Archivo vacío
            File.WriteAllText(tempSavePath, string.Empty);
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Error loading primary save data"));
            var smEmpty = CreateIsolatedSaveManager();
            Assert.IsNotNull(smEmpty.CurrentSave);
            Assert.IsFalse(smEmpty.CanContinueGame());

            // 2. Archivo JSON corrupto
            File.WriteAllText(tempSavePath, "{{{corrupto_sin_cierre");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Error loading primary save data"));
            smEmpty.LoadOrCreateData();
            Assert.IsNotNull(smEmpty.CurrentSave);
            Assert.IsFalse(smEmpty.CanContinueGame());

            // 3. Guardado mínimo/vacío con partida iniciada -> arranca en 02_Restaurant sin excepción
            File.WriteAllText(tempSavePath, "{\"hasStartedGame\":true,\"prologueCompleted\":true,\"currentSceneName\":\"\"}");
            smEmpty.LoadOrCreateData();
            Assert.IsTrue(smEmpty.CanContinueGame());
            Assert.AreEqual("02_Restaurant", smEmpty.GetTargetGameplayScene());
        }

        [Test]
        public void ReingresoDesdeMenu_NoDuplicaManagersPersistentes()
        {
            var go1 = new GameObject("FloatingTextManager_1");
            var go2 = new GameObject("FloatingTextManager_2");
            createdObjects.Add(go1);
            createdObjects.Add(go2);

            var ftm1 = go1.AddComponent<FloatingTextManager>();
            var ftm2 = go2.AddComponent<FloatingTextManager>();

            InvokeMethod(ftm1, "Awake");
            InvokeMethod(ftm2, "Awake");

            Assert.AreSame(ftm1, FloatingTextManager.Instance);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<FloatingTextManager>(FindObjectsInactive.Include).Length);

            // También verificar que StartNewGame limpia transiciones pendientes de ShopTransitionManager
            ShopTransitionManager.PrepareTransitionToCity(new Vector3(12f, 34f, 0f));
            Assert.IsTrue(ShopTransitionManager.HasReturnPosition);

            var sm = CreateIsolatedSaveManager();
            sm.StartNewGame();
            Assert.IsFalse(ShopTransitionManager.HasReturnPosition, "StartNewGame debe limpiar posiciones de retorno previas.");
        }

        [Test]
        public void TutorialDonMateo_ArrancaEnPasoInicialSinSave()
        {
            var sm = CreateIsolatedSaveManager();
            sm.StartNewGame();

            var tmGO = new GameObject("TutorialManager_QA");
            createdObjects.Add(tmGO);
            var tm = tmGO.AddComponent<TutorialManager>();

            InvokeMethod(tm, "Start");

            Assert.IsTrue(tm.isTutorialActive);
            Assert.AreEqual(TutorialStep.Bienvenida, tm.currentStep);
            string msg = tm.GetMessageForStep(tm.currentStep);
            Assert.IsFalse(string.IsNullOrWhiteSpace(msg), "Don Mateo debe mostrar instrucción inicial.");
            StringAssert.Contains(TutorialManager.MentorName, msg);
        }

        private static object GetField(object target, string name)
        {
            return target.GetType().GetField(name, InstancePrivate)?.GetValue(target);
        }

        private static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, InstancePrivate);
            Assert.NotNull(field, name);
            field.SetValue(target, value);
        }

        private static void InvokeMethod(object target, string name)
        {
            var method = target.GetType().GetMethod(name, InstancePrivate);
            Assert.NotNull(method, name);
            method.Invoke(target, null);
        }

        private static void SetStaticProperty(Type type, string name, object value)
        {
            var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            prop?.SetValue(null, value);
        }
    }
}
#endif
