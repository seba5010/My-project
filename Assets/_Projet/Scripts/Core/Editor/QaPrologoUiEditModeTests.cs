#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools.Tests
{
    [TestFixture]
    [Category("VDC_QA_PROLOGO_UI")]
    public class QaPrologoUiEditModeTests
    {
        private const BindingFlags InstancePrivate = BindingFlags.NonPublic | BindingFlags.Instance;
        private const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;

        private GameObject testRoot;
        private GameObject tempSaveGO;
        private GameObject eventSystemGO;
        private SaveManager previousManager;
        private readonly List<string> transitions = new List<string>();
        private readonly List<UnityEngine.Object> fixtures = new List<UnityEngine.Object>();
        private Func<string, bool> previousCanLoadForTests;

        private static readonly FieldInfo LoadProbe =
            typeof(SceneAvailability).GetField("CanLoadForTests", StaticPrivate);

        private sealed class InMemoryTestSaveManager : SaveManager
        {
            public override bool SaveGame() => true;
        }

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("Test_QaPrologoUiRoot");
            previousCanLoadForTests = (Func<string, bool>)LoadProbe.GetValue(null);
            transitions.Clear();
            previousManager = SaveManager.ExistingInstance;

            tempSaveGO = new GameObject("Temp_SaveManager_QaPrologoUi");
            var sm = tempSaveGO.AddComponent<InMemoryTestSaveManager>();
            sm.CurrentSave = new SaveData();
            SetStaticProperty(typeof(SaveManager), "Instance", sm);

            eventSystemGO = new GameObject("Temp_EventSystem_QaPrologoUi", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        [TearDown]
        public void TearDown()
        {
            LoadProbe.SetValue(null, previousCanLoadForTests);

            if (eventSystemGO != null) UnityEngine.Object.DestroyImmediate(eventSystemGO);
            if (testRoot != null) UnityEngine.Object.DestroyImmediate(testRoot);

            if (tempSaveGO != null)
            {
                SetStaticProperty(typeof(SaveManager), "Instance", previousManager);
                UnityEngine.Object.DestroyImmediate(tempSaveGO);
            }

            foreach (var fixture in fixtures)
            {
                if (fixture != null) UnityEngine.Object.DestroyImmediate(fixture);
            }
            fixtures.Clear();
        }

        private CharacterSO CreateCharacter(string id, bool withChefBlack = true, bool withPreview = true)
        {
            var character = ScriptableObject.CreateInstance<CharacterSO>();
            fixtures.Add(character);
            character.characterID = character.displayName = id;
            character.selectableAsPlayer = true;

            var animator = new UnityEditor.Animations.AnimatorController();
            fixtures.Add(animator);
            character.normalAnimator = animator;

            if (withPreview)
            {
                var preview = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
                fixtures.Add(preview);
                character.normalPreview = preview;
                if (withChefBlack)
                {
                    character.blackChefPreview = preview;
                    character.blackChefAnimator = animator;
                }
            }
            else if (withChefBlack)
            {
                character.blackChefAnimator = animator;
            }

            return character;
        }

        private (Canvas canvas, PrologueController controller, PrologueVisualController visual) CreateRig()
        {
            var canvasGO = new GameObject("PrologueCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGO.transform.SetParent(testRoot.transform, false);
            var canvas = canvasGO.GetComponent<Canvas>();
            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var bgGO = new GameObject("VillaBackground", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(canvasGO.transform, false);
            var bgImg = bgGO.GetComponent<Image>();
            bgImg.raycastTarget = true;

            var overlayGO = new GameObject("AtmosphericOverlay", typeof(RectTransform), typeof(Image));
            overlayGO.transform.SetParent(canvasGO.transform, false);
            var overlayImg = overlayGO.GetComponent<Image>();
            overlayImg.raycastTarget = true;

            var containerGO = new GameObject("SafeAreaContainer", typeof(RectTransform));
            containerGO.transform.SetParent(canvasGO.transform, false);
            var containerRT = containerGO.GetComponent<RectTransform>();
            containerRT.anchorMin = Vector2.zero;
            containerRT.anchorMax = Vector2.one;
            containerRT.sizeDelta = new Vector2(1920f, 1080f);

            var controller = containerGO.AddComponent<PrologueController>();
            SetField(controller, "transitionForTests", new Action<string>(transitions.Add));
            SetField(controller, "availableCharacters", new List<CharacterSO> { CreateCharacter("chef_qa") });

            var visual = containerGO.AddComponent<PrologueVisualController>();
            visual.prologueController = controller;
            visual.villaBackgroundImage = bgImg;
            visual.atmosphericOverlayImage = overlayImg;
            SetField(controller, "visual", visual);

            controller.nameInputPanel = CreatePanel(containerGO.transform, "Step1_NameInputPanel", 760f, 480f);
            controller.submitNameBtn = CreateButton(controller.nameInputPanel.transform, "SubmitBtn", 200f, 50f);

            controller.characterSelectPanel = CreatePanel(containerGO.transform, "Step2_CharacterSelectPanel", 900f, 640f);
            controller.characterPreviewImage = CreateImage(controller.characterSelectPanel.transform, "CharacterImage");
            controller.characterNameText = CreateText(controller.characterSelectPanel.transform, "CharName", 18);
            controller.characterLoreText = CreateText(controller.characterSelectPanel.transform, "CharLore", 16);
            controller.prevCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "PrevBtn", 70f, 70f);
            controller.nextCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "NextBtn", 70f, 70f);
            controller.selectCharacterBtn = CreateButton(controller.characterSelectPanel.transform, "SelectBtn", 260f, 60f);

            controller.confirmCharacterPanel = CreatePanel(containerGO.transform, "Step3_ConfirmPanel", 760f, 480f);
            controller.confirmPromptText = CreateText(controller.confirmCharacterPanel.transform, "Prompt", 18);
            controller.confirmCharacterBtn = CreateButton(controller.confirmCharacterPanel.transform, "ConfirmBtn", 200f, 60f);
            controller.backToSelectionBtn = CreateButton(controller.confirmCharacterPanel.transform, "BackBtn", 180f, 60f);

            controller.outfitSelectPanel = CreatePanel(containerGO.transform, "Step4_OutfitPanel", 980f, 680f);
            controller.blackUniformPreviewImage = CreateImage(controller.outfitSelectPanel.transform, "BlackImg");
            controller.whiteUniformPreviewImage = CreateImage(controller.outfitSelectPanel.transform, "WhiteImg");
            controller.chooseBlackOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "ChooseBlackBtn", 280f, 50f);
            controller.chooseWhiteOutfitBtn = CreateButton(controller.outfitSelectPanel.transform, "ChooseWhiteBtn", 280f, 50f);

            controller.welcomeStoryPanel = CreatePanel(containerGO.transform, "Step5_WelcomeStoryPanel", 800f, 500f);
            controller.welcomeStoryText = CreateText(controller.welcomeStoryPanel.transform, "Story", 18);
            controller.enterRestaurantBtn = CreateButton(controller.welcomeStoryPanel.transform, "EnterBtn", 300f, 64f);

            return (canvas, controller, visual);
        }

        [TestCase(2400f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void MobileLandscapeAndPC_EnforceMin16PtEffective_AndResponsivePanels(float width, float height)
        {
            var (canvas, controller, visual) = CreateRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");

            float logW = Mathf.Log(width / 1920f, 2f);
            float logH = Mathf.Log(height / 1080f, 2f);
            float expectedScale = Mathf.Pow(2f, 0.5f * (logW + logH));
            canvas.scaleFactor = expectedScale;

            var containerRT = controller.GetComponent<RectTransform>();
            containerRT.sizeDelta = new Vector2(width / expectedScale, height / expectedScale);

            visual.ApplyMobileTypography();
            visual.ApplyResponsiveLayout();

            var texts = controller.GetComponentsInChildren<Text>(true);
            Assert.That(texts.Length, Is.GreaterThan(0));
            foreach (var t in texts)
            {
                float effectivePt = t.fontSize * expectedScale;
                Assert.That(effectivePt, Is.GreaterThanOrEqualTo(15.9f),
                    $"Texto '{t.name}' en {width}x{height} queda bajo 16 pt efectivos ({effectivePt:F1} pt).");
            }

            var outfitRT = controller.outfitSelectPanel.GetComponent<RectTransform>();
            Assert.That(outfitRT.rect.width * outfitRT.localScale.x, Is.LessThanOrEqualTo(containerRT.rect.width + 0.1f));
            Assert.That(outfitRT.rect.height * outfitRT.localScale.y, Is.LessThanOrEqualTo(containerRT.rect.height + 0.1f));
        }

        [Test]
        public void BackgroundAndOverlays_NeverBlockSkipButtonRaycasts_AndSkipIsOnTop()
        {
            var (_, controller, visual) = CreateRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            InvokeMethod(visual, "SetupBackgroundAspectFitter");
            InvokeMethod(visual, "SetupAtmosphericOverlay");
            InvokeMethod(visual, "EnsureTransitionOverlay");
            controller.ShowStep(0);

            Assert.That(visual.villaBackgroundImage.raycastTarget, Is.False);
            Assert.That(visual.atmosphericOverlayImage.raycastTarget, Is.False);
            Assert.That(visual.transitionOverlay.raycastTarget, Is.False);
            Assert.That(controller.skipIntroBtn.gameObject.activeSelf, Is.True);
            Assert.That(controller.skipIntroBtn.transform.GetSiblingIndex(),
                Is.GreaterThan(controller.mentorIntroPanel.transform.GetSiblingIndex()));
        }

        [Test]
        public void DarkStyledButtons_UseLightTextForHighContrast()
        {
            var (_, controller, visual) = CreateRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            visual.ApplyVisualThemeToPanels();

            var skipTxt = controller.skipIntroBtn.GetComponentInChildren<Text>(true);
            var mentorTxt = controller.mentorContinueBtn.GetComponentInChildren<Text>(true);
            var backTxt = controller.backFromCharacterBtn.GetComponentInChildren<Text>(true);

            Assert.That(skipTxt.color, Is.EqualTo(UIDesignTheme.ColorTextLight));
            Assert.That(mentorTxt.color, Is.EqualTo(UIDesignTheme.ColorTextLight));
            Assert.That(backTxt.color, Is.EqualTo(UIDesignTheme.ColorTextLight));
        }

        [Test]
        public void SkipIntro_CannotTriggerDoubleSceneLoad_AndCompletedPrologueSkipsIntroOnReentry()
        {
            var (_, controller, _) = CreateRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");

            controller.SkipIntro();
            controller.SkipIntro();

            Assert.That(transitions, Is.EqualTo(new[] { "02_Restaurant" }));
            Assert.That(controller.skipIntroBtn.interactable, Is.False);
            Assert.That(controller.IsEnteringRestaurant, Is.True);
            Assert.That(SaveManager.Instance.SaveData.prologueCompleted, Is.True);

            transitions.Clear();
            var (_, controller2, _) = CreateRig();
            LoadProbe.SetValue(null, new Func<string, bool>(s => s == "02_Restaurant"));
            InvokeMethod(controller2, "Start");
            Assert.That(transitions, Is.EqualTo(new[] { "02_Restaurant" }));
        }

        [Test]
        public void MissingSprites_DisableImagesWithoutWhitePlaceholder_AndKeepFlowUsable()
        {
            var (_, controller, _) = CreateRig();
            InvokeMethod(controller, "EnsureEnhancedUIElements");
            var noPreviewChar = CreateCharacter("no_preview", withChefBlack: true, withPreview: false);
            SetField(controller, "availableCharacters", new List<CharacterSO> { noPreviewChar });
            SetField(controller, "selectedCharacter", noPreviewChar);

            controller.ShowStep(0);
            if (controller.mentorPortraitImage.sprite == null)
            {
                Assert.That(controller.mentorPortraitImage.enabled, Is.False);
            }

            UnityEngine.TestTools.LogAssert.Expect(
                LogType.Error,
                "[PrologueController] El personaje 'no_preview' no tiene preview Normal visible.");
            controller.ShowStep(2);
            Assert.That(controller.characterPreviewImage.enabled, Is.False);
            Assert.That(controller.selectCharacterBtn.interactable, Is.True);

            UnityEngine.TestTools.LogAssert.Expect(
                LogType.Error,
                new System.Text.RegularExpressions.Regex("no_preview' no posee ning.n uniforme de chef completo"));
            controller.ShowStep(4);
            Assert.That(controller.blackUniformPreviewImage.enabled, Is.False);
            Assert.That(controller.whiteUniformPreviewImage.enabled, Is.False);
            Assert.That(controller.chooseBlackOutfitBtn.interactable, Is.False);
            Assert.That(controller.backFromOutfitBtn.interactable, Is.True);
        }

        private static GameObject CreatePanel(Transform parent, string name, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<RectTransform>().sizeDelta = new Vector2(w, h);
            return go;
        }

        private static Text CreateText(Transform parent, string name, int size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.fontSize = size;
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
            p?.SetValue(null, value);
        }
    }
}
#endif
