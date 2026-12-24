using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Tests.EditMode
{
    [TestFixture]
    public class PrologoFlujoEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            public SaveData MockData = new SaveData();
            public int SaveGameCallCount;

            public override SaveData CurrentSave
            {
                get => MockData;
                set => MockData = value;
            }

            public override SaveData SaveData => MockData;

            public override bool SaveGame()
            {
                SaveGameCallCount++;
                return true;
            }

            public override void MarkDirty() { }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;
        private GameObject saveGo;
        private FieldInfo saveInstanceField;
        private FieldInfo canLoadForTestsField;
        private FieldInfo prologueInstanceField;
        private FieldInfo transitionForTestsField;

        [SetUp]
        public void SetUp()
        {
            CleanupSingletons();

            saveInstanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            canLoadForTestsField = typeof(SceneAvailability).GetField("CanLoadForTests", BindingFlags.Static | BindingFlags.NonPublic);
            prologueInstanceField = typeof(PrologueController).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            transitionForTestsField = typeof(PrologueController).GetField("transitionForTests", BindingFlags.Instance | BindingFlags.NonPublic);

            saveGo = new GameObject("Test_MockSaveManager");
            saveGo.SetActive(true);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            SetFieldInHierarchy(mockSave, "currentSaveData", mockSave.MockData);
            createdObjects.Add(saveGo);

            // Registrar singleton sin invocar Awake() (SaveManager.Awake llama DontDestroyOnLoad).
            saveInstanceField?.SetValue(null, mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (canLoadForTestsField != null)
                {
                    canLoadForTestsField.SetValue(null, null);
                }

                EscapeRouter.ResetForTests();
                ShopTransitionManager.ResetTransitionStateForTests();
                AudioManager.MenuPaused = false;

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    UnityEngine.Object obj = createdObjects[i];
                    if (obj == null) continue;

                    if (obj is GameObject go)
                    {
                        var monoBehaviours = go.GetComponents<MonoBehaviour>();
                        for (int j = 0; j < monoBehaviours.Length; j++)
                        {
                            if (monoBehaviours[j] == null) continue;
                            if (monoBehaviours[j] is SaveManager) continue;
                            InvokeMethodInHierarchy(monoBehaviours[j], "OnDestroy");
                        }
                        UnityEngine.Object.DestroyImmediate(go);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(obj);
                    }
                }
                createdObjects.Clear();

                if (saveInstanceField != null)
                {
                    saveInstanceField.SetValue(null, null);
                }
                if (prologueInstanceField != null)
                {
                    prologueInstanceField.SetValue(null, null);
                }
            }
            finally
            {
                Time.timeScale = 1f;
                AudioManager.MenuPaused = false;
            }
        }

        private void CleanupSingletons()
        {
            var existingSaves = UnityEngine.Object.FindObjectsByType<SaveManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingSaves.Length; i++)
            {
                if (existingSaves[i] == null) continue;
                InvokeMethodInHierarchy(existingSaves[i], "OnDestroy");
                UnityEngine.Object.DestroyImmediate(existingSaves[i].gameObject);
            }

            var existingPrologues = UnityEngine.Object.FindObjectsByType<PrologueController>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingPrologues.Length; i++)
            {
                if (existingPrologues[i] == null) continue;
                InvokeMethodInHierarchy(existingPrologues[i], "OnDestroy");
                UnityEngine.Object.DestroyImmediate(existingPrologues[i].gameObject);
            }

            var existingEvents = UnityEngine.Object.FindObjectsByType<EventSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < existingEvents.Length; i++)
            {
                if (existingEvents[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(existingEvents[i].gameObject);
                }
            }
        }

        private static object InvokeMethodInHierarchy(object target, string methodName, params object[] args)
        {
            if (target == null) return null;
            Type type = target.GetType();
            while (type != null)
            {
                MethodInfo method = type.GetMethod(
                    methodName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (method != null)
                {
                    return method.Invoke(target, args);
                }
                type = type.BaseType;
            }
            return null;
        }

        private static void SetFieldInHierarchy(object target, string fieldName, object value)
        {
            if (target == null) return;
            Type type = target.GetType();
            while (type != null)
            {
                FieldInfo field = type.GetField(
                    fieldName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                type = type.BaseType;
            }
        }

        private CharacterSO CreateCompleteCharacter(string id, string displayName)
        {
            var sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f));
            var normalAnim = new AnimatorOverrideController();
            var blackAnim = new AnimatorOverrideController();
            createdObjects.Add(sprite);
            createdObjects.Add(normalAnim);
            createdObjects.Add(blackAnim);

            var character = ScriptableObject.CreateInstance<CharacterSO>();
            character.characterID = id;
            character.displayName = displayName;
            character.selectableAsPlayer = true;
            character.selectableAsHelper = true;
            character.normalPreview = sprite;
            character.blackChefPreview = sprite;
            character.normalAnimator = normalAnim;
            character.blackChefAnimator = blackAnim;
            createdObjects.Add(character);
            return character;
        }

        private PrologueController CreateActivePrologueController()
        {
            var go = new GameObject("Test_PrologueController", typeof(RectTransform));
            go.SetActive(true);
            var controller = go.AddComponent<PrologueController>();
            createdObjects.Add(go);
            return controller;
        }

        [Test]
        public void PartidaNueva_ConPrologoDisponible_IniciaEnPrologoPaso0()
        {
            Func<string, bool> canLoad = scene =>
                string.Equals(scene, "03_Prologue", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene, "02_Restaurant", StringComparison.OrdinalIgnoreCase);
            canLoadForTestsField.SetValue(null, canLoad);

            mockSave.MockData.hasStartedGame = true;
            mockSave.MockData.prologueCompleted = false;
            mockSave.MockData.prologueStep = 0;

            string initialScene = SceneAvailability.GetInitialGameplayScene();
            int resumeStep = PrologueController.ResolveResumeStep(mockSave.MockData, null);

            Assert.AreEqual("03_Prologue", initialScene);
            Assert.AreEqual(0, resumeStep);
        }

        [Test]
        public void PrologoAusenteEnBuildSettings_CaeARestauranteConAviso()
        {
            Func<string, bool> canLoad = scene =>
                string.Equals(scene, "02_Restaurant", StringComparison.OrdinalIgnoreCase);
            canLoadForTestsField.SetValue(null, canLoad);

            LogAssert.Expect(LogType.Warning, new Regex("03_Prologue"));
            string initialScene = SceneAvailability.GetInitialGameplayScene();

            Assert.AreEqual("02_Restaurant", initialScene);
        }

        [Test]
        public void ContinuarPartidaExistente_ConPrologoCompletado_VaDirectoARestaurante()
        {
            Func<string, bool> canLoad = scene =>
                string.Equals(scene, "03_Prologue", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene, "02_Restaurant", StringComparison.OrdinalIgnoreCase);
            canLoadForTestsField.SetValue(null, canLoad);

            mockSave.MockData.hasStartedGame = true;
            mockSave.MockData.prologueCompleted = true;
            mockSave.MockData.currentSceneName = "02_Restaurant";

            string targetScene = mockSave.GetTargetGameplayScene();

            Assert.AreEqual("02_Restaurant", targetScene);
        }

        [Test]
        public void SaltarIntro_LimpiaTimeScalePausaYFocoDeTextoYGuardaProtagonista()
        {
            Func<string, bool> canLoad = scene =>
                string.Equals(scene, "03_Prologue", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(scene, "02_Restaurant", StringComparison.OrdinalIgnoreCase);
            canLoadForTestsField.SetValue(null, canLoad);

            var esGo = new GameObject("Test_EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            esGo.SetActive(true);
            createdObjects.Add(esGo);

            PrologueController controller = CreateActivePrologueController();
            string transitionedTo = null;
            Action<string> onTransition = scene => transitionedTo = scene;
            transitionForTestsField.SetValue(controller, onTransition);

            var inputGo = new GameObject("Test_NameInput", typeof(RectTransform), typeof(InputField));
            inputGo.transform.SetParent(controller.transform, false);
            var inputField = inputGo.GetComponent<InputField>();
            inputField.text = "Chef Prueba";
            controller.nameInputField = inputField;
            EventSystem.current.SetSelectedGameObject(inputGo);

            CharacterSO hero = CreateCompleteCharacter("conny", "Conny");
            SetFieldInHierarchy(controller, "selectedCharacter", hero);
            SetFieldInHierarchy(controller, "selectedOutfit", CharacterOutfit.ChefBlack);

            Time.timeScale = 0f;
            AudioManager.MenuPaused = true;

            controller.SkipIntro();

            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.IsFalse(UIInputFocusGuard.IsTextInputFocused);
            Assert.IsTrue(mockSave.MockData.prologueCompleted);
            Assert.AreEqual("conny", mockSave.MockData.selectedPlayerCharacterID);
            Assert.AreEqual(CharacterOutfit.ChefBlack, mockSave.MockData.selectedChefOutfit);
            Assert.AreEqual("02_Restaurant", transitionedTo);
            Assert.GreaterOrEqual(mockSave.SaveGameCallCount, 1);
        }

        [Test]
        public void AtrasDesdePaso0_RestauraTimeScaleYPausaAlVolverAlMenu()
        {
            Func<string, bool> canLoad = scene =>
                string.Equals(scene, "01_MainMenu", StringComparison.OrdinalIgnoreCase);
            canLoadForTestsField.SetValue(null, canLoad);

            PrologueController controller = CreateActivePrologueController();
            string transitionedTo = null;
            Action<string> onTransition = scene => transitionedTo = scene;
            transitionForTestsField.SetValue(controller, onTransition);

            SetFieldInHierarchy(controller, "currentStep", 0);
            Time.timeScale = 0f;
            AudioManager.MenuPaused = true;

            controller.HandleBackPressed();

            Assert.AreEqual(1f, Time.timeScale, 0.001f);
            Assert.IsFalse(AudioManager.MenuPaused);
            Assert.AreEqual("01_MainMenu", transitionedTo);
        }

        [Test]
        public void SeleccionDeProtagonistaYAyudante_SePreservaEnSaveDataAlLlegar()
        {
            CharacterSO hero = CreateCompleteCharacter("conny", "Conny");
            CharacterSO helper = CreateCompleteCharacter("lucas", "Lucas");

            mockSave.MockData.hasStartedGame = true;
            mockSave.MockData.prologueCompleted = true;
            mockSave.MockData.selectedPlayerCharacterID = hero.characterID;
            mockSave.MockData.selectedChefOutfit = CharacterOutfit.ChefBlack;
            mockSave.MockData.selectedHelperCharacterID = helper.characterID;
            mockSave.MockData.helperChefOutfit = CharacterOutfit.ChefWhite;

            string reason;
            bool canEnter = PrologueController.CanEnterRestaurant(mockSave.MockData, hero, CharacterOutfit.ChefBlack, out reason);

            Assert.IsTrue(canEnter, reason);
            Assert.AreEqual("conny", mockSave.MockData.selectedPlayerCharacterID);
            Assert.AreEqual("lucas", mockSave.MockData.selectedHelperCharacterID);
            Assert.AreEqual(CharacterOutfit.ChefWhite, mockSave.MockData.helperChefOutfit);
        }
    }
}
