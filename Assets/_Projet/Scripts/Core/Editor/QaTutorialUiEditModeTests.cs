#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para QA_TUTORIAL_UI:
    /// higiene de raycasts, fuentes >= 14 pt sin recorte en 2400x1080 / 1280x720 / PC,
    /// reubicación cuando el panel tapa el objetivo, ocultación del indicador si no existe
    /// el objetivo y no superposición de ContextualTutorialManager con tutorial principal,
    /// diálogo de ayudante o teléfono.
    /// </summary>
    [Category("VDC_QA_TUTORIAL_UI")]
    public class QaTutorialUiEditModeTests
    {
        private GameObject canvasGO;
        private GameObject tutorialManagerGO;
        private GameObject indicatorGO;
        private GameObject contextualGO;

        [TearDown]
        public void TearDown()
        {
            if (canvasGO != null) UnityEngine.Object.DestroyImmediate(canvasGO);
            if (tutorialManagerGO != null) UnityEngine.Object.DestroyImmediate(tutorialManagerGO);
            if (indicatorGO != null) UnityEngine.Object.DestroyImmediate(indicatorGO);
            if (contextualGO != null) UnityEngine.Object.DestroyImmediate(contextualGO);

            SetStatic(typeof(TutorialUI), "Instance", null);
            SetStatic(typeof(TutorialManager), "_instance", null);
            SetStatic(typeof(TutorialTargetIndicator), "Instance", null);
            SetStatic(typeof(ContextualTutorialManager), "Instance", null);
            SetStatic(typeof(HelperIntroDialogUI), "Instance", null);
            SetStatic(typeof(PhoneUIController), "Instance", null);
        }

        private TutorialUI CreateTutorialUI(float viewportWidth, float viewportHeight)
        {
            canvasGO = new GameObject("QA_TutorialCanvas", typeof(RectTransform), typeof(Canvas));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(viewportWidth, viewportHeight);

            GameObject panelGO = new GameObject("TutorialPanel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasRT, false);

            TutorialUI ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "Instance", ui);
            ui.EnsureVisualHierarchy();
            return ui;
        }

        [Test]
        public void RaycastHygiene_And_HideDisablesAllRaycasts()
        {
            TutorialUI ui = CreateTutorialUI(1280f, 720f);
            ui.ShowTutorialPanel();

            Assert.IsFalse(ui.panelBackground.raycastTarget, "panelBackground debe tener raycastTarget = false.");
            Assert.IsFalse(ui.innerParchment.raycastTarget, "innerParchment debe tener raycastTarget = false.");
            Assert.IsFalse(ui.avatarImage.raycastTarget, "avatarImage debe tener raycastTarget = false.");
            Assert.IsFalse(ui.speakerNameText.raycastTarget, "speakerNameText debe tener raycastTarget = false.");
            Assert.IsFalse(ui.stepBadgeText.raycastTarget, "stepBadgeText debe tener raycastTarget = false.");
            Assert.IsFalse(ui.instructionText.raycastTarget, "instructionText debe tener raycastTarget = false.");
            Assert.IsTrue(ui.nextButton.GetComponent<Image>().raycastTarget, "NextBtn debe recibir toques.");
            Assert.IsTrue(ui.skipButton.GetComponent<Image>().raycastTarget, "SkipBtn debe recibir toques.");

            ui.HideTutorialPanel();

            Assert.IsFalse(ui.panelRoot.activeSelf, "Al cerrar, panelRoot debe quedar desactivado.");
            Assert.IsFalse(ui.canvasGroup.blocksRaycasts, "Al cerrar, CanvasGroup.blocksRaycasts debe quedar false.");
            Assert.IsFalse(ui.canvasGroup.interactable, "Al cerrar, CanvasGroup.interactable debe quedar false.");
            Assert.IsFalse(ui.tutorialRaycaster.enabled, "Al cerrar, GraphicRaycaster debe quedar deshabilitado.");
        }

        [TestCase(2400f, 1080f)]
        [TestCase(1280f, 720f)]
        [TestCase(1920f, 1080f)]
        public void FontsAtLeast14Pt_AndNoClippedTexts_AcrossResolutions(float width, float height)
        {
            TutorialUI ui = CreateTutorialUI(width, height);

            Assert.GreaterOrEqual(ui.speakerNameText.fontSize, 14);
            Assert.GreaterOrEqual(ui.stepBadgeText.fontSize, 14);
            Assert.GreaterOrEqual(ui.instructionText.fontSize, 14);
            Assert.GreaterOrEqual(ui.nextButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.whereButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.skipButtonText.fontSize, 14);

            tutorialManagerGO = new GameObject("QA_TutorialManager");
            TutorialManager tm = tutorialManagerGO.AddComponent<TutorialManager>();
            SetStatic(typeof(TutorialManager), "_instance", tm);

            for (TutorialStep step = TutorialStep.Bienvenida; step < TutorialStep.Completed; step++)
            {
                ui.ShowStep(step, tm.GetMessageForStep(step));
                Assert.GreaterOrEqual(ui.instructionText.rectTransform.rect.height, ui.instructionText.preferredHeight,
                    $"Texto de instrucción recortado en {width}x{height} paso {step}.");
                Assert.GreaterOrEqual(ui.speakerNameText.rectTransform.rect.height, ui.speakerNameText.preferredHeight,
                    $"Nombre del mentor recortado en {width}x{height} paso {step}.");
                Assert.GreaterOrEqual(ui.stepBadgeText.rectTransform.rect.height, ui.stepBadgeText.preferredHeight,
                    $"Insignia de paso recortada en {width}x{height} paso {step}.");
            }
        }

        [Test]
        public void PanelRelocates_WhenOverlappingUITarget()
        {
            TutorialUI ui = CreateTutorialUI(1280f, 720f);
            indicatorGO = new GameObject("QA_Indicator");
            TutorialTargetIndicator indicator = indicatorGO.AddComponent<TutorialTargetIndicator>();
            InvokePrivate(indicator, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "Instance", indicator);

            GameObject targetBtn = new GameObject("OpenCloseBtn", typeof(RectTransform), typeof(Image));
            targetBtn.transform.SetParent(canvasGO.transform, false);
            RectTransform targetRT = targetBtn.GetComponent<RectTransform>();
            targetRT.anchorMin = targetRT.anchorMax = targetRT.pivot = new Vector2(0.5f, 1f);
            targetRT.anchoredPosition = new Vector2(0f, -180f);
            targetRT.sizeDelta = new Vector2(180f, 60f);

            // ShowStep dispara UpdateTargetForStep y sobreescribiría el objetivo manual;
            // se fija el objetivo UI después y se fuerza relocalización/layout en EditMode.
            ui.ShowStep(TutorialStep.ServeCustomer, "Toca el botón.");
            InvokePrivate(indicator, "PointToUITransform", targetRT, new Vector2(0.5f, 0f), new Vector2(0f, -20f), Vector3.zero);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(ui.panelRoot.GetComponent<RectTransform>());
            InvokePrivate(ui, "RelocateIfOverlappingTarget");

            RectTransform panelRT = ui.panelRoot.GetComponent<RectTransform>();
            Bounds panelBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasGO.transform, panelRT);
            Bounds targetBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasGO.transform, targetRT);

            Assert.IsFalse(panelBounds.Intersects(targetBounds),
                "El panel del tutorial debe reubicarse para no tapar el botón objetivo.");
        }

        [Test]
        public void TargetIndicator_HidesWhenTargetMissingOrDeactivated()
        {
            indicatorGO = new GameObject("QA_Indicator");
            TutorialTargetIndicator indicator = indicatorGO.AddComponent<TutorialTargetIndicator>();
            InvokePrivate(indicator, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "Instance", indicator);

            GameObject target = new GameObject("DummyTarget");
            indicator.PointToTransform(target.transform, "¡TOCA!");
            Assert.IsTrue(indicator.HasActiveTarget);

            target.SetActive(false);
            InvokePrivate(indicator, "Update");
            Assert.IsFalse(indicator.HasActiveTarget, "Debe ocultarse cuando el objetivo se desactiva.");

            indicator.PointToTransform(null, "¡TOCA!");
            Assert.IsFalse(indicator.HasActiveTarget, "No debe activarse con objetivo nulo.");
        }

        [Test]
        public void ContextualTutorial_DoesNotOverlapMainTutorialOrModals()
        {
            contextualGO = new GameObject("QA_Contextual");
            ContextualTutorialManager contextual = contextualGO.AddComponent<ContextualTutorialManager>();
            SetStatic(typeof(ContextualTutorialManager), "Instance", contextual);

            tutorialManagerGO = new GameObject("QA_TutorialManager");
            TutorialManager tm = tutorialManagerGO.AddComponent<TutorialManager>();
            SetStatic(typeof(TutorialManager), "_instance", tm);
            tm.isTutorialActive = true;

            Assert.IsFalse(ContextualTutorialManager.CanShowContextualBanner(),
                "No debe mostrarse banner contextual mientras el tutorial principal está activo.");

            tm.isTutorialActive = false;
            Assert.IsTrue(ContextualTutorialManager.CanShowContextualBanner(),
                "Debe permitir banner contextual cuando no hay tutorial ni modales activos.");

            GameObject helperGO = new GameObject("QA_HelperModal");
            HelperIntroDialogUI helper = helperGO.AddComponent<HelperIntroDialogUI>();
            GameObject modalRoot = new GameObject("ModalRoot");
            modalRoot.transform.SetParent(helperGO.transform, false);
            modalRoot.SetActive(true);
            var modalRootField = typeof(HelperIntroDialogUI).GetField("modalRoot", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(modalRootField, "HelperIntroDialogUI.modalRoot not found");
            modalRootField.SetValue(helper, modalRoot);
            SetStatic(typeof(HelperIntroDialogUI), "Instance", helper);

            try
            {
                Assert.IsFalse(ContextualTutorialManager.CanShowContextualBanner(),
                    "No debe mostrarse banner contextual mientras el diálogo del ayudante está visible.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(helperGO);
            }
        }

        private static void SetStatic(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null) { field.SetValue(null, value); return; }
            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite) prop.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, args);
        }
    }
}
#endif
