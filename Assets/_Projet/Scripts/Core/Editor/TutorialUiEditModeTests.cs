#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Auditoría EditMode para QA_TUTORIAL_UI:
    /// - Higiene de raycasts (R20 / §4.6.1) en TutorialUI, PhoneUIController y OrderBoardUI.
    /// - No bloqueo de objetivos en móvil vertical/horizontal y reubicación sin tapar reloj, PAUSA ni dock.
    /// - Flujo de NextBtn y SkipBtn (confirmación en 2 toques, ServeCustomer no se salta, Skip completa tutorial y desbloquea salida).
    /// - Tipografía >= 14 pt sin truncamiento en móvil vertical, móvil horizontal y PC.
    /// </summary>
    [Category("QA_TUTORIAL_UI")]
    public class TutorialUiEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override bool SaveGame()
            {
                return true;
            }

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const string TutorialCompletedPrefKey = "VillaDelChef_TutorialCompleted";
        private const string MemorySessionKey = "VDC.FirstSession.Memory";

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private bool previousMemoryMode;
        private bool previousSimulateMobile;
        private bool hadOriginalPref;
        private int originalPrefValue;

        private SaveManager previousSaveManager;
        private TutorialManager previousTutorialManager;
        private TutorialUI previousTutorialUI;
        private TutorialTargetIndicator previousIndicator;
        private PhoneUIController previousPhone;
        private OrderBoardUI previousOrderBoard;

        [SetUp]
        public void SetUp()
        {
            previousMemoryMode = SaveManager.InMemoryFirstSession;
            SessionState.SetBool(MemorySessionKey, true);
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;

            hadOriginalPref = PlayerPrefs.HasKey(TutorialCompletedPrefKey);
            originalPrefValue = PlayerPrefs.GetInt(TutorialCompletedPrefKey, 0);
            PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);

            previousSaveManager = SaveManager.ExistingInstance;
            previousTutorialManager = TutorialManager.Instance;
            previousTutorialUI = TutorialUI.Instance;
            previousIndicator = TutorialTargetIndicator.Instance;
            previousPhone = PhoneUIController.Instance;
            previousOrderBoard = OrderBoardUI.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;
            CityAccessConfig.ClearOverrideForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStatic(typeof(SaveManager), "_instance", previousSaveManager);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", previousTutorialUI);
            SetStatic(typeof(TutorialTargetIndicator), "<Instance>k__BackingField", previousIndicator);
            SetStatic(typeof(PhoneUIController), "active", previousPhone);
            SetStatic(typeof(OrderBoardUI), "<Instance>k__BackingField", previousOrderBoard);

            if (hadOriginalPref) PlayerPrefs.SetInt(TutorialCompletedPrefKey, originalPrefValue);
            else PlayerPrefs.DeleteKey(TutorialCompletedPrefKey);
            PlayerPrefs.Save();
            SessionState.SetBool(MemorySessionKey, previousMemoryMode);
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private MockSaveManager CreateMockSave(bool tutorialCompleted = false, int step = 0)
        {
            GameObject go = Track(new GameObject("MockSaveManager"));
            MockSaveManager mock = go.AddComponent<MockSaveManager>();
            mock.CurrentSave = new SaveData
            {
                hasStartedGame = true,
                prologueCompleted = true,
                tutorialCompleted = tutorialCompleted,
                tutorialStep = step
            };
            SetStatic(typeof(SaveManager), "_instance", mock);
            return mock;
        }

        private TutorialManager CreateTutorialManager(TutorialStep step = TutorialStep.Bienvenida)
        {
            GameObject go = Track(new GameObject("Test_TutorialManager"));
            TutorialManager tm = go.AddComponent<TutorialManager>();
            tm.currentStep = step;
            tm.isTutorialActive = step < TutorialStep.Completed;
            SetStatic(typeof(TutorialManager), "_instance", tm);
            return tm;
        }

        private (Canvas canvas, TutorialUI ui) CreateTutorialUI(float width, float height)
        {
            GameObject canvasGO = Track(new GameObject("Test_TutorialCanvas", typeof(RectTransform), typeof(Canvas)));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(width, height);

            GameObject panelGO = Track(new GameObject("Test_TutorialPanel", typeof(RectTransform)));
            panelGO.transform.SetParent(canvasRT, false);

            TutorialUI ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", ui);
            ui.EnsureVisualHierarchy();
            return (canvas, ui);
        }

        private TutorialTargetIndicator CreateIndicator()
        {
            GameObject go = Track(new GameObject("Test_Indicator"));
            TutorialTargetIndicator indicator = go.AddComponent<TutorialTargetIndicator>();
            InvokePrivate(indicator, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "<Instance>k__BackingField", indicator);
            return indicator;
        }

        [Test]
        public void RaycastHygiene_R20And461_InnerElementsNonBlocking_ButtonsClickable()
        {
            CreateMockSave();
            var (_, ui) = CreateTutorialUI(1280f, 720f);
            ui.ShowTutorialPanel();

            Assert.IsFalse(ui.panelBackground.raycastTarget, "panelBackground debe tener raycastTarget = false.");
            Assert.IsFalse(ui.innerParchment.raycastTarget, "innerParchment debe tener raycastTarget = false (R20).");
            Assert.IsFalse(ui.avatarImage.raycastTarget, "avatarImage debe tener raycastTarget = false (R20).");
            Assert.IsFalse(ui.speakerNameText.raycastTarget, "speakerNameText debe tener raycastTarget = false (R20).");
            Assert.IsFalse(ui.instructionText.raycastTarget, "instructionText debe tener raycastTarget = false (R20).");
            Assert.IsFalse(ui.nextButton.GetComponentInChildren<Text>().raycastTarget, "Texto de NextBtn debe tener raycastTarget = false.");
            Assert.IsFalse(ui.whereButton.GetComponentInChildren<Text>().raycastTarget, "Texto de WhereBtn debe tener raycastTarget = false.");
            Assert.IsFalse(ui.skipButtonText.raycastTarget, "Texto de SkipBtn debe tener raycastTarget = false.");

            Assert.IsTrue(ui.nextButton.GetComponent<Image>().raycastTarget, "NextBtn debe recibir clics.");
            Assert.IsTrue(ui.whereButton.GetComponent<Image>().raycastTarget, "WhereBtn debe recibir clics.");
            Assert.IsTrue(ui.skipButton.GetComponent<Image>().raycastTarget, "SkipBtn debe recibir clics.");
            Assert.Greater(ui.nextButton.transform.GetSiblingIndex(), ui.innerParchment.transform.GetSiblingIndex());
            Assert.Greater(ui.skipButton.transform.GetSiblingIndex(), ui.innerParchment.transform.GetSiblingIndex());

            ui.HideTutorialPanel();
            Assert.IsFalse(ui.panelRoot.activeSelf);
            Assert.IsFalse(ui.canvasGroup.blocksRaycasts);
            Assert.IsFalse(ui.canvasGroup.interactable);
            Assert.IsFalse(ui.tutorialRaycaster.enabled);
        }

        [Test]
        public void SyncPhoneRaycastBlock_DisablesTutorialRaycastsWhilePhoneOpen()
        {
            CreateMockSave();
            var (_, ui) = CreateTutorialUI(1080f, 2400f);
            ui.ShowTutorialPanel();

            GameObject phoneGO = Track(new GameObject("Test_Phone", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            PhoneUIController phone = phoneGO.AddComponent<PhoneUIController>();
            SetStatic(typeof(PhoneUIController), "active", phone);

            SetPrivateField(phone, "opened", true);
            ui.SyncPhoneRaycastBlock();
            Assert.IsFalse(ui.tutorialRaycaster.enabled, "Con el teléfono abierto, TutorialUI no debe interceptar raycasts.");
            Assert.IsFalse(ui.canvasGroup.blocksRaycasts);
            Assert.IsFalse(ui.canvasGroup.interactable);

            SetPrivateField(phone, "opened", false);
            ui.SyncPhoneRaycastBlock();
            Assert.IsTrue(ui.tutorialRaycaster.enabled, "Al cerrar el teléfono, TutorialUI debe recuperar interactividad.");
            Assert.IsTrue(ui.canvasGroup.blocksRaycasts);
            Assert.IsTrue(ui.canvasGroup.interactable);
        }

        [Test]
        public void OrderBoardUI_ClosedByDefault_DoesNotBlockHudOrTutorial()
        {
            GameObject obCanvasGO = Track(new GameObject("Test_OrderBoardCanvas", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            Canvas obCanvas = obCanvasGO.GetComponent<Canvas>();
            obCanvas.sortingOrder = 200;

            GameObject panelRoot = Track(new GameObject("PanelRoot", typeof(RectTransform), typeof(Image), typeof(CanvasGroup)));
            panelRoot.transform.SetParent(obCanvasGO.transform, false);
            GameObject backdropRoot = Track(new GameObject("BackdropRoot", typeof(RectTransform), typeof(Image)));
            backdropRoot.transform.SetParent(obCanvasGO.transform, false);

            OrderBoardUI ob = obCanvasGO.AddComponent<OrderBoardUI>();
            ob.panelRoot = panelRoot;
            ob.backdropRoot = backdropRoot;
            InvokePrivate(ob, "Awake");

            Assert.IsFalse(panelRoot.activeSelf, "OrderBoard panelRoot debe iniciar desactivado (§4.6.1).");
            Assert.IsFalse(backdropRoot.activeSelf, "OrderBoard backdropRoot debe iniciar desactivado (§4.6.1).");
            Assert.IsFalse(obCanvasGO.GetComponent<GraphicRaycaster>().enabled, "GraphicRaycaster de OrderBoard cerrado debe quedar deshabilitado.");
        }

        [Test]
        public void NextAndSkipButtons_ServeCustomerNotSkipped_SkipCompletesAndUnlocksExit()
        {
            MockSaveManager save = CreateMockSave(tutorialCompleted: false, step: 0);
            TutorialManager tm = CreateTutorialManager(TutorialStep.Bienvenida);
            var (_, ui) = CreateTutorialUI(1280f, 720f);
            ui.RefreshTutorialPresentation();

            Assert.IsFalse(RestaurantExitDoorTrigger.IsExitAllowedByTutorial(), "La salida debe estar bloqueada durante el tutorial.");

            // Bienvenida -> Moverse con NextBtn (¡VAMOS!)
            Assert.IsTrue(ui.nextButton.gameObject.activeSelf, "Bienvenida debe mostrar botón principal.");
            ui.nextButton.onClick.Invoke();
            Assert.AreEqual(TutorialStep.Moverse, tm.currentStep);
            Assert.IsFalse(ui.nextButton.gameObject.activeSelf, "En paso de acción no debe mostrarse Siguiente.");
            Assert.IsTrue(ui.whereButton.gameObject.activeSelf, "En paso de acción debe mostrarse ¿DÓNDE?.");

            // En ServeCustomer tampoco se salta con botón
            tm.AdvanceStep(TutorialStep.ServeCustomer);
            tm.NextStepFromButton();
            Assert.AreEqual(TutorialStep.ServeCustomer, tm.currentStep, "ServeCustomer no debe saltarse con Siguiente.");
            Assert.IsTrue(tm.isTutorialActive);
            Assert.IsFalse(RestaurantExitDoorTrigger.IsExitAllowedByTutorial());

            // SkipBtn requiere doble toque de confirmación y completa todo el tutorial sin dejarlo a medias
            ui.skipButton.onClick.Invoke();
            Assert.IsTrue(tm.isTutorialActive, "Primer toque en Saltar solo arma confirmación.");
            ui.skipButton.onClick.Invoke();

            Assert.IsFalse(tm.isTutorialActive, "Segundo toque en Saltar debe finalizar el tutorial.");
            Assert.AreEqual(TutorialStep.Completed, tm.currentStep);
            Assert.IsTrue(save.CurrentSave.tutorialCompleted, "SaveData.tutorialCompleted debe quedar en true tras Saltar.");
            Assert.IsFalse(ui.panelRoot.activeSelf, "La pancarta debe ocultarse tras Saltar.");
            Assert.IsTrue(RestaurantExitDoorTrigger.IsExitAllowedByTutorial(), "La salida debe quedar desbloqueada por tutorial tras Saltar.");
        }

        [TestCase(1080f, 2400f)] // Móvil vertical
        [TestCase(720f, 1280f)]  // Móvil vertical compacto
        [TestCase(2400f, 1080f)] // Móvil horizontal
        [TestCase(1280f, 720f)]  // Móvil horizontal compacto
        public void BannerRelocatesAroundTopAndBottomTargets_WithoutOverlappingClockPauseOrDock(float width, float height)
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;
            CreateMockSave();
            TutorialManager tm = CreateTutorialManager(TutorialStep.ServeCustomer);
            var (canvas, ui) = CreateTutorialUI(width, height);
            TutorialTargetIndicator indicator = CreateIndicator();

            // Objetivo arriba (ej. botón Abrir/Cerrar junto a TopBar/Clock/Pause)
            GameObject topTarget = Track(new GameObject("OpenCloseBtn", typeof(RectTransform), typeof(Image)));
            topTarget.transform.SetParent(canvas.transform, false);
            RectTransform topRT = topTarget.GetComponent<RectTransform>();
            topRT.anchorMin = topRT.anchorMax = topRT.pivot = new Vector2(0.5f, 1f);
            topRT.anchoredPosition = new Vector2(0f, -180f);
            topRT.sizeDelta = new Vector2(180f, 48f);

            ui.ShowStep(TutorialStep.ServeCustomer, tm.GetMessageForStep(TutorialStep.ServeCustomer));
            InvokePrivate(indicator, "PointToUITransform", topRT, new Vector2(0.5f, 0f), new Vector2(0f, -20f), Vector3.zero);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(ui.panelRoot.GetComponent<RectTransform>());
            InvokePrivate(ui, "RelocateIfOverlappingTarget");

            RectTransform panelRT = ui.panelRoot.GetComponent<RectTransform>();
            Bounds panelBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, panelRT);
            Bounds topBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, topRT);
            Assert.IsFalse(panelBounds.Intersects(topBounds), $"En {width}x{height}, la pancarta no debe tapar el objetivo superior.");

            // Verificar que en posición inferior (0f, 96f) no pisa el dock inferior (68px desde abajo)
            float bottomMarginFromEdge = panelBounds.min.y - (-height * 0.5f);
            Assert.GreaterOrEqual(bottomMarginFromEdge, 90f, $"En {width}x{height}, la pancarta inferior debe quedar sobre el dock de 3 botones.");

            // Objetivo abajo (ej. PhoneTab en esquina inferior derecha)
            GameObject phoneTab = Track(new GameObject("PhoneTab", typeof(RectTransform), typeof(Image)));
            phoneTab.transform.SetParent(canvas.transform, false);
            RectTransform phoneRT = phoneTab.GetComponent<RectTransform>();
            phoneRT.anchorMin = phoneRT.anchorMax = phoneRT.pivot = new Vector2(1f, 0f);
            phoneRT.anchoredPosition = new Vector2(-24f, 22f);
            phoneRT.sizeDelta = new Vector2(215f, 62f);

            InvokePrivate(indicator, "PointToUITransform", phoneRT, new Vector2(0.5f, 1f), new Vector2(0f, 20f), Vector3.zero);
            Canvas.ForceUpdateCanvases();
            InvokePrivate(ui, "RelocateIfOverlappingTarget");

            panelBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, panelRT);
            Bounds phoneBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, phoneRT);
            Assert.IsFalse(panelBounds.Intersects(phoneBounds), $"En {width}x{height}, la pancarta no debe tapar PhoneTab.");

            // Verificar que en posición superior (1f, -145f) no pisa TopBar (140px), reloj ni botón PAUSA
            float topMarginFromEdge = (height * 0.5f) - panelBounds.max.y;
            Assert.GreaterOrEqual(topMarginFromEdge, 140f, $"En {width}x{height}, la pancarta superior debe quedar debajo de TopBar, reloj y PAUSA.");
        }

        [Test]
        public void LowScaleFactor_TopAndBottomOffsetsScaleToClearHud()
        {
            CreateMockSave();
            var (canvas, ui) = CreateTutorialUI(720f, 1280f);
            canvas.scaleFactor = 0.666f;

            float topOffset = (float)InvokePrivate(ui, "TopClearOffset");
            float bottomOffset = (float)InvokePrivate(ui, "BottomClearOffset");

            Assert.LessOrEqual(topOffset, -210f, "Con scaleFactor < 1, TopClearOffset debe despejar TopBar escalado (140 / scale).");
            Assert.GreaterOrEqual(bottomOffset, 102f, "Con scaleFactor < 1, BottomClearOffset debe despejar actionDock escalado (68 / scale).");
        }

        [TestCase(1080f, 2400f, true)]
        [TestCase(720f, 1280f, true)]
        [TestCase(2400f, 1080f, true)]
        [TestCase(1280f, 720f, true)]
        [TestCase(1920f, 1080f, false)]
        public void Texts_Min14Pt_AndNotTruncated_AcrossAllSteps(float width, float height, bool mobile)
        {
            MobileTouchControlsUI.simulateMobileInEditor = mobile;
            CreateMockSave();
            TutorialManager tm = CreateTutorialManager(TutorialStep.Bienvenida);
            var (_, ui) = CreateTutorialUI(width, height);

            Assert.GreaterOrEqual(ui.speakerNameText.fontSize, 14);
            Assert.GreaterOrEqual(ui.instructionText.fontSize, 16);
            Assert.GreaterOrEqual(ui.nextButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.whereButton.GetComponentInChildren<Text>().fontSize, 14);
            Assert.GreaterOrEqual(ui.skipButtonText.fontSize, 14);

            for (TutorialStep step = TutorialStep.Bienvenida; step < TutorialStep.Completed; step++)
            {
                ui.ShowStep(step, tm.GetMessageForStep(step));
                Assert.GreaterOrEqual(ui.instructionText.rectTransform.rect.height, ui.instructionText.preferredHeight,
                    $"Texto de instrucción truncado en {width}x{height} paso {step}.");
                Assert.GreaterOrEqual(ui.speakerNameText.rectTransform.rect.height, ui.speakerNameText.preferredHeight,
                    $"SpeakerName truncado en {width}x{height} paso {step}.");
            }
        }

        [Test]
        public void A4_A5_PuntosRedondosNoTapanSaltar_YSaltarSinTeclaEnPantalla()
        {
            CreateMockSave();
            TutorialManager tm = CreateTutorialManager(TutorialStep.Moverse);
            var (canvas, ui) = CreateTutorialUI(1280f, 720f);

            EntradaActual.Fija = TipoEntrada.Pantalla;
            ui.ShowStep(TutorialStep.Moverse, tm.GetMessageForStep(TutorialStep.Moverse));
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual("Saltar", ui.skipButtonText.text, "A5: con Pantalla nunca debe mostrarse la tecla.");

            var dotsTr = ui.panelRoot.transform.Find("ProgressDots") as RectTransform;
            Assert.IsNotNull(dotsTr);
            Bounds dotsB = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.panelRoot.transform, dotsTr);
            Bounds skipB = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.panelRoot.transform, ui.skipButton.transform);
            Bounds spkB = RectTransformUtility.CalculateRelativeRectTransformBounds(ui.panelRoot.transform, ui.speakerNameText.transform);

            Assert.GreaterOrEqual(dotsB.min.x, spkB.max.x - 1f, "A4: puntos no deben pisar Don Mateo.");
            Assert.LessOrEqual(dotsB.max.x, skipB.min.x + 1f, "A4: puntos no deben meterse debajo de Saltar.");

            var dot0Img = dotsTr.Find("Dot_0")?.GetComponent<Image>();
            Assert.IsNotNull(dot0Img);
            Assert.IsNotNull(dot0Img.sprite, "A4: los puntos deben usar sprite redondo, no cuadrado vacío.");

            EntradaActual.Fija = null;
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método no encontrado: {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo no encontrado: {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(fieldName, flags)
                ?? type.GetField($"<{fieldName}>k__BackingField", flags);
            Assert.IsNotNull(field, $"Campo estático no encontrado: {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }
    }
}
#endif
