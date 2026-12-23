#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools.Tests
{
    [TestFixture]
    [Category("L4_12_PROLOGO")]
    public class PrologoMejorasEditModeTests
    {
        private GameObject testRoot;
        private GameObject tempSaveGO;
        private SaveManager previousManager;
        private readonly List<string> transitions = new List<string>();
        private readonly List<UnityEngine.Object> fixtures = new List<UnityEngine.Object>();
        private Func<string, bool> previousCanLoadForTests;
        private static readonly FieldInfo LoadProbe = typeof(SceneAvailability)
            .GetField("CanLoadForTests", BindingFlags.Static | BindingFlags.NonPublic);

        private sealed class InMemoryTestSaveManager : SaveManager
        {
            public override bool SaveGame() => true;
        }

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("Test_PrologoMejorasRoot");
            previousCanLoadForTests = (Func<string, bool>)LoadProbe.GetValue(null);

            transitions.Clear();
            previousManager = SaveManager.ExistingInstance;

            tempSaveGO = new GameObject("Temp_SaveManager_PrologoMejoras");
            var sm = tempSaveGO.AddComponent<InMemoryTestSaveManager>();
            sm.CurrentSave = new SaveData();
            SetStaticProperty(typeof(SaveManager), "Instance", sm);
        }

        [TearDown]
        public void TearDown()
        {
            LoadProbe.SetValue(null, previousCanLoadForTests);

            if (testRoot != null)
            {
                UnityEngine.Object.DestroyImmediate(testRoot);
            }

            if (tempSaveGO != null)
            {
                SetStaticProperty(typeof(SaveManager), "Instance", previousManager);
                UnityEngine.Object.DestroyImmediate(tempSaveGO);
            }

            foreach (var fixture in fixtures) UnityEngine.Object.DestroyImmediate(fixture);
            fixtures.Clear();
        }

        private CharacterSO CreateCharacter(string id, bool complete = true)
        {
            var character = ScriptableObject.CreateInstance<CharacterSO>();
            fixtures.Add(character);
            character.characterID = character.displayName = id;
            character.selectableAsPlayer = true;
            if (!complete) return character;

            var preview = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            var animator = new UnityEditor.Animations.AnimatorController();
            fixtures.Add(preview);
            fixtures.Add(animator);
            character.normalPreview = character.blackChefPreview = preview;
            character.normalAnimator = character.blackChefAnimator = animator;
            return character;
        }

        private (Canvas canvas, PrologueController controller, PrologueVisualController visual) CreatePrologueRig()
        {
            var canvasGO = new GameObject("TestCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(testRoot.transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var containerGO = new GameObject("SafeAreaContainer", typeof(RectTransform));
            containerGO.transform.SetParent(canvasGO.transform, false);
            var containerRT = containerGO.GetComponent<RectTransform>();
            containerRT.anchorMin = Vector2.zero;
            containerRT.anchorMax = Vector2.one;
            containerRT.sizeDelta = new Vector2(1920f, 1080f);

            var controller = containerGO.AddComponent<PrologueController>();
            SetField(controller, "transitionForTests", new Action<string>(transitions.Add));
            SetField(controller, "availableCharacters", new List<CharacterSO> { CreateCharacter("chef_test") });
            var visual = containerGO.AddComponent<PrologueVisualController>();
            visual.prologueController = controller;
            SetField(controller, "visual", visual);

            controller.nameInputPanel = CreatePanelWithTexts(containerGO.transform, "Step1_NameInputPanel", 760f, 480f, "Title", "Prompt");
            var inputGO = new GameObject("NameInput", typeof(RectTransform), typeof(Image), typeof(InputField));
            inputGO.transform.SetParent(controller.nameInputPanel.transform, false);
            var placeholderGO = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            placeholderGO.transform.SetParent(inputGO.transform, false);
            controller.nameInputField = inputGO.GetComponent<InputField>();
            controller.nameInputField.placeholder = placeholderGO.GetComponent<Text>();
            controller.submitNameBtn = CreateButton(controller.nameInputPanel.transform, "SubmitBtn", 200f, 50f);
            controller.nameErrorText = CreateText(controller.nameInputPanel.transform, "ErrorText", 18);

            controller.characterSelectPanel = CreatePanelWithTexts(containerGO.transform, "Step2_CharacterSelectPanel", 900f, 640f, "Title", "Subtitle");
            controller.characterPreviewImage = CreateImage(controller.characterSelectPanel.transform, "CharacterImage");
            controller.characterNameText = CreateText(controller.characterSelectPanel.transform, "CharName", 28);
            controller.characterLoreText = CreateText(controller.characterSelectPanel.transform, "CharLore", 16);
            controller.prevCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "PrevBtn", 70f, 70f);
            controller.nextCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "NextBtn", 70f, 70f);
            controller.selectCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "SelectBtn", 260f, 60f);

            controller.confirmCharacterPanel = CreatePanelWithTexts(containerGO.transform, "Step3_ConfirmPanel", 760f, 480f, "Title");
            controller.confirmPromptText = CreateText(controller.confirmCharacterPanel.transform, "Prompt", 22);
            controller.confirmCharacterBtn = CreateButton(controller.confirmCharacterPanel.transform, "ConfirmBtn", 200f, 60f);
            controller.backToSelectionBtn = CreateButton(controller.confirmCharacterPanel.transform, "BackBtn", 180f, 60f);

            controller.outfitSelectPanel = CreatePanelWithTexts(containerGO.transform, "Step4_OutfitPanel", 980f, 680f, "Title", "Subtitle");
            controller.blackUniformPreviewImage = CreateImage(controller.outfitSelectPanel.transform, "BlackImg");
            controller.whiteUniformPreviewImage = CreateImage(controller.outfitSelectPanel.transform, "WhiteImg");
            controller.chooseBlackOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "ChooseBlackBtn", 280f, 50f);
            controller.chooseWhiteOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "ChooseWhiteBtn", 280f, 50f);

            controller.welcomeStoryPanel = CreatePanelWithTexts(containerGO.transform, "Step5_WelcomeStoryPanel", 800f, 500f, "Title");
            controller.welcomeStoryText = CreateText(controller.welcomeStoryPanel.transform, "Story", 22);
            controller.enterRestaurantBtn = CreateButton(controller.welcomeStoryPanel.transform, "EnterBtn", 300f, 64f);

            return (canvas, controller, visual);
        }

        [Test]
        public void SkipIntro_UsesDefaultNameAndFirstEligibleCharacter_AndSetsCompletionFlags()
        {
            var (_, controller, _) = CreatePrologueRig();
            var eligible = CreateCharacter("eligible");
            SetField(controller, "availableCharacters", new List<CharacterSO>
            {
                CreateCharacter("incomplete", false), eligible, CreateCharacter("other")
            });
            InvokeMethod(controller, "EnsureEnhancedUIElements");

            controller.SkipIntro();

            var save = SaveManager.Instance.SaveData;
            Assert.That(save.playerName, Is.EqualTo("Chef"));
            Assert.That(controller.SelectedCharacter, Is.SameAs(eligible));
            Assert.That(transitions, Is.EqualTo(new[] { "02_Restaurant" }));
            Assert.That(save.selectedPlayerCharacterID, Is.EqualTo(controller.SelectedCharacter.characterID));
            Assert.That(save.playerCharacterLocked, Is.True);
            Assert.That(save.prologueCompleted, Is.True);
            Assert.That(save.hasStartedGame, Is.True);
            Assert.That(save.restaurantOpen, Is.False);
            Assert.That(save.currentSceneName, Is.EqualTo("02_Restaurant"));
            Assert.That(controller.IsEnteringRestaurant, Is.True);
        }

        [Test]
        public void OnEnterRestaurant_BlocksDoubleLoad_AndDisablesButtons()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            SetField(controller, "selectedCharacter", CreateCharacter("black"));
            SetField(controller, "selectedOutfit", CharacterOutfit.ChefBlack);

            InvokeMethod(controller, "OnEnterRestaurant");
            Assert.That(controller.IsEnteringRestaurant, Is.True);
            Assert.That(controller.enterRestaurantBtn.interactable, Is.False);
            Assert.That(controller.skipIntroBtn.interactable, Is.False);
            Assert.That(controller.backFromWelcomeBtn.interactable, Is.False);

            // Segunda invocación debe salir temprano sin error ni excepción
            Assert.DoesNotThrow(() => InvokeMethod(controller, "OnEnterRestaurant"));
            Assert.That(transitions, Is.EqualTo(new[] { "02_Restaurant" }));
        }

        [Test]
        public void CompletedPrologue_RedirectsOnceWithoutCreatingOverlay()
        {
            var (_, controller, visual) = CreatePrologueRig();
            var save = SaveManager.Instance.SaveData;
            save.prologueCompleted = true;
            save.hasStartedGame = false;
            InvokeMethod(controller, "Start");
            Assert.That(save.hasStartedGame, Is.True);
            Assert.That(visual.transitionOverlay, Is.Null);
            Assert.That(transitions, Is.EqualTo(new[] { "02_Restaurant" }));
        }

        [Test]
        public void Welcome_InvalidIdentity_ShowsReasonAndReturnsToCharacterPicker()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            InvokeMethod(controller, "HookUIEvents");
            var save = SaveManager.Instance.SaveData;
            save.playerCharacterLocked = true;
            save.selectedPlayerCharacterID = "locked";
            save.prologueCompleted = true;
            SetField(controller, "selectedCharacter", CreateCharacter("other"));
            controller.ShowStep(5);
            ExpectEntryError(controller, save, out string reason);
            controller.enterRestaurantBtn.onClick.Invoke();
            Assert.That(controller.CurrentStep, Is.EqualTo(5));
            Assert.That(controller.welcomeStoryText.text, Does.Contain(reason));
            Assert.That(controller.backFromWelcomeBtn.interactable, Is.True);
            controller.backFromWelcomeBtn.onClick.Invoke();
            Assert.That(controller.CurrentStep, Is.EqualTo(2));
            Assert.That(save.playerCharacterLocked, Is.False);
            Assert.That(save.prologueCompleted, Is.False);
            Assert.That(transitions, Is.Empty);
        }

        [Test]
        public void SkipIntro_MissingSave_ShowsReasonDuringMentorIntro()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            controller.ShowStep(0);
            SaveManager.Instance.CurrentSave = null;
            ExpectEntryError(controller, null, out string reason);
            controller.SkipIntro();
            var message = controller.transform.Find("EntryError/Reason").GetComponent<Text>();
            Assert.That(message.isActiveAndEnabled, Is.True);
            Assert.That(message.text, Is.EqualTo(reason));
            Assert.That(controller.CurrentStep, Is.Zero);
            Assert.That(transitions, Is.Empty);
            controller.ShowStep(2);
            Assert.That(message.isActiveAndEnabled, Is.False);
        }

        private static void ExpectEntryError(PrologueController controller, SaveData save, out string reason)
        {
            Assert.That(PrologueController.CanEnterRestaurant(save, controller.SelectedCharacter,
                controller.SelectedOutfit, out reason), Is.False);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Error,
                $"[PrologueController] No se puede ingresar al restaurante: {reason}. Abortando ingreso.");
        }

        [Test]
        public void SkipIntro_NoCompleteOutfit_OffersBackFromStepFour()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            SetField(controller, "availableCharacters", new List<CharacterSO> { CreateCharacter("missing", false) });
            controller.SkipIntro();
            Assert.That(controller.CurrentStep, Is.EqualTo(4));
            Assert.That(controller.chooseBlackOutfitBtn.interactable, Is.False);
            Assert.That(controller.chooseWhiteOutfitBtn.interactable, Is.False);
            Assert.That(controller.backFromOutfitBtn.isActiveAndEnabled, Is.True);
            Assert.That(controller.outfitErrorText.text, Does.Contain("Volver"));
            Assert.That(transitions, Is.Empty);
        }

        [Test]
        public void Step0_MentorIntro_DisplaysDonMateoAndObjective_WithoutForbiddenWords()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            InvokeMethod(controller, "ApplyCanonicalTexts");

            controller.ShowStep(0);

            Assert.That(controller.mentorIntroPanel, Is.Not.Null);
            Assert.That(controller.mentorIntroPanel.activeSelf, Is.True);
            Assert.That(controller.mentorTitleText.text, Does.Contain("Don Mateo"));
            Assert.That(controller.mentorBodyText.text, Does.Contain("abre tu propio restaurante"));
            AssertNoForbiddenWords(controller.mentorTitleText.text);
            AssertNoForbiddenWords(controller.mentorBodyText.text);
        }

        [Test]
        public void CanonicalTexts_AndStepLabels_DoNotContainForbiddenWords()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            InvokeMethod(controller, "ApplyCanonicalTexts");

            controller.ShowStep(0);
            Assert.That(controller.stepIndicatorText.text, Is.EqualTo("Presentación"));

            for (int step = 1; step <= 5; step++)
            {
                controller.ShowStep(step);
                Assert.That(controller.stepIndicatorText.text, Is.EqualTo($"Paso {step} de 5"));
            }

            var allTexts = controller.GetComponentsInChildren<Text>(true);
            foreach (var txt in allTexts)
            {
                AssertNoForbiddenWords(txt.text);
            }
        }

        [Test]
        public void ResolveResumeStep_ReturnsZeroForFreshSave_AndFiveForCompletedPrologue()
        {
            Assert.That(PrologueController.ResolveResumeStep(null, null), Is.EqualTo(0));

            var fresh = new SaveData { prologueStep = 0, prologueCompleted = false };
            Assert.That(PrologueController.ResolveResumeStep(fresh, null), Is.EqualTo(0));

            var completed = new SaveData { prologueStep = 5, prologueCompleted = true };
            Assert.That(PrologueController.ResolveResumeStep(completed, null), Is.EqualTo(5));
        }

        [Test]
        public void SaveManager_GetTargetGameplayScene_NeverReturnsPrologueAfterCompletion()
        {
            LoadProbe.SetValue(null, new Func<string, bool>(_ => true));
            var save = SaveManager.Instance.SaveData;
            save.hasStartedGame = true;
            save.prologueCompleted = true;
            save.currentSceneName = "";

            string target = SaveManager.Instance.GetTargetGameplayScene();
            Assert.That(target, Is.EqualTo("02_Restaurant"));
        }

        [Test]
        public void EnsureEnhancedUIElements_CreatesSkipBackButtons_AndEnforcesTouchSizes()
        {
            var (_, controller, _) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");

            Assert.That(controller.skipIntroBtn, Is.Not.Null);
            Assert.That(controller.skipIntroBtn.gameObject.activeSelf, Is.True);
            Assert.That(controller.backFromCharacterBtn, Is.Not.Null);
            Assert.That(controller.backFromOutfitBtn, Is.Not.Null);

            Assert.That(controller.prevCharacterBtn.GetComponent<RectTransform>().sizeDelta.x, Is.GreaterThanOrEqualTo(96f));
            Assert.That(controller.prevCharacterBtn.GetComponent<RectTransform>().sizeDelta.y, Is.GreaterThanOrEqualTo(96f));
            Assert.That(controller.nextCharacterBtn.GetComponent<RectTransform>().sizeDelta.x, Is.GreaterThanOrEqualTo(96f));
            Assert.That(controller.nextCharacterBtn.GetComponent<RectTransform>().sizeDelta.y, Is.GreaterThanOrEqualTo(96f));
            Assert.That(controller.chooseBlackOutfitBtn.GetComponent<RectTransform>().sizeDelta.y, Is.GreaterThanOrEqualTo(64f));
            Assert.That(controller.chooseWhiteOutfitBtn.GetComponent<RectTransform>().sizeDelta.y, Is.GreaterThanOrEqualTo(64f));
        }

        [Test]
        public void ApplyMobileTypography_AndResponsiveLayout_KeepBaseSizeAndScaleUniformly()
        {
            var (_, controller, visual) = CreatePrologueRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            var container = controller.GetComponent<RectTransform>();
            container.anchorMin = container.anchorMax = Vector2.zero;
            container.sizeDelta = new Vector2(800f, 360f);

            visual.ApplyMobileTypography();
            visual.ApplyResponsiveLayout();

            var texts = controller.GetComponentsInChildren<Text>(true);
            foreach (var txt in texts)
            {
                Assert.That(txt.fontSize, Is.GreaterThanOrEqualTo(24), $"Texto '{txt.name}' bajo el mínimo móvil.");
            }

            var outfitRT = controller.outfitSelectPanel.GetComponent<RectTransform>();
            Assert.That(outfitRT.sizeDelta, Is.EqualTo(new Vector2(980f, 680f)));
            InvokeMethod(visual, "ApplyOpeningScale", outfitRT, 1f);
            Assert.That(outfitRT.localScale.x, Is.EqualTo(outfitRT.localScale.y));
            Assert.That(outfitRT.localScale.y, Is.EqualTo(360f * 0.86f / 680f).Within(0.001f));
            container.sizeDelta = new Vector2(360f, 800f);
            visual.ApplyResponsiveLayout();
            Assert.That(outfitRT.localScale.x, Is.EqualTo(360f * 0.92f / 980f).Within(0.001f));
            container.sizeDelta = new Vector2(1920f, 1080f);
            visual.ApplyResponsiveLayout();
            Assert.That(outfitRT.localScale, Is.EqualTo(Vector3.one));
        }

        [Test]
        public void UpdateOutfitDisplay_DisablesUnavailablePreviewImages_NoWhitePlaceholder()
        {
            var (_, controller, _) = CreatePrologueRig();
            SetField(controller, "selectedCharacter", CreateCharacter("black_only"));
            controller.ShowStep(4);

            Assert.That(controller.blackUniformPreviewImage.enabled, Is.True);
            Assert.That(controller.whiteUniformPreviewImage.enabled, Is.False);
            Assert.That(controller.whiteUniformPreviewImage.sprite, Is.Null);
        }

        private static void AssertNoForbiddenWords(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            string lower = text.ToLowerInvariant();
            Assert.That(lower, Does.Not.Contain("vicuña"));
            Assert.That(lower, Does.Not.Contain("vicuna"));
            Assert.That(lower, Does.Not.Contain("valle"));
            Assert.That(lower, Does.Not.Contain("elqui"));
        }

        private static GameObject CreatePanelWithTexts(Transform parent, string name, float width, float height, params string[] textNames)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(width, height);
            foreach (string tn in textNames)
            {
                CreateText(go.transform, tn, 20);
            }
            return go;
        }

        private static Text CreateText(Transform parent, string name, int fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.fontSize = fontSize;
            return t;
        }

        private static Image CreateImage(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Image>();
        }

        private static Button CreateButton(Transform parent, string name, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            CreateText(go.transform, "Text", 18);
            return go.GetComponent<Button>();
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            var m = target.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(m, Is.Not.Null, $"Método '{methodName}' no encontrado en {target.GetType().Name}.");
            m.Invoke(target, args);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var f = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(f, Is.Not.Null, $"Campo '{fieldName}' no encontrado en {target.GetType().Name}.");
            f.SetValue(target, value);
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            var p = type.GetProperty(propName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(p, $"{type.Name}.{propName} not found");
            p.SetValue(null, value);
        }
    }
}
#endif
